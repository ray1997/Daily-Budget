using System.Globalization;
using System.Security.Claims;
using System.Text;
using DailyBudget.Api.Data;
using DailyBudget.Api.Dtos;
using DailyBudget.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

namespace DailyBudget.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/signs")]
public sealed class SignsController(BudgetDbContext db) : ControllerBase
{
    [HttpGet("status")]
    public async Task<ActionResult<InfoStatusDto>> Status(CancellationToken cancellationToken)
    {
        var audits = await db.ImportAudits.ToDictionaryAsync(a => a.ImportType, cancellationToken);
        return Ok(new InfoStatusDto(
            Audit(audits, "Location"),
            Audit(audits, "Price"),
            Audit(audits, "Stock"),
            await db.Products.CountAsync(cancellationToken),
            await db.Signs.CountAsync(s => !s.IsRemovedFromLatestLocationImport && s.SignType != SignType.None, cancellationToken),
            await db.ReprintRequests.CountAsync(r => r.Status == WorkTaskStatus.Open, cancellationToken),
            await db.RepairRequests.CountAsync(r => r.Status == WorkTaskStatus.Open, cancellationToken)));
    }

    [HttpPost("imports/location")]
    [RequestSizeLimit(50_000_000)]
    public async Task<ActionResult<ImportResultDto>> ImportLocations([FromForm] IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length == 0) return BadRequest("Upload a location XLSX file.");
        var rows = ReadWorkbookRows(file, 1).ToList();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var processed = 0;

        foreach (var row in rows)
        {
            var location = row.GetValueOrDefault(1)?.Trim().ToUpperInvariant() ?? string.Empty;
            var sku = NormalizeSku(row.GetValueOrDefault(2));
            if (string.IsNullOrWhiteSpace(location) || string.IsNullOrWhiteSpace(sku)) continue;
            if (!IsSignArea(location)) continue;

            var productName = row.GetValueOrDefault(3)?.Trim();
            var brand = row.GetValueOrDefault(4)?.Trim();
            var model = row.GetValueOrDefault(5)?.Trim();
            var product = await UpsertProduct(sku, productName, brand, model, cancellationToken);
            var existing = await db.Signs.SingleOrDefaultAsync(s => s.Sku == sku && s.Location == location, cancellationToken);
            if (existing is null)
            {
                db.Signs.Add(new Sign { Sku = product.Sku, Location = location, SignType = SignType.None, Quantity = 1, NeedsVerification = true });
            }
            else
            {
                existing.IsRemovedFromLatestLocationImport = false;
            }

            seen.Add($"{location}|{sku}");
            processed++;
        }

        var activeSigns = await db.Signs.ToListAsync(cancellationToken);
        foreach (var sign in activeSigns)
        {
            if (seen.Contains($"{sign.Location}|{sign.Sku}")) continue;
            if (sign.SignType == SignType.None) db.Signs.Remove(sign);
            else sign.IsRemovedFromLatestLocationImport = true;
        }

        var audit = await SaveAudit("Location", processed, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new ImportResultDto("Location", processed, audit.ImportedAt));
    }

    [HttpPost("imports/price")]
    [RequestSizeLimit(50_000_000)]
    public async Task<ActionResult<ImportResultDto>> ImportPrices([FromForm] IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length == 0) return BadRequest("Upload a price CSV file.");
        var processed = 0;
        await foreach (var columns in ReadCsv(file, cancellationToken))
        {
            if (columns.Count < 11) continue;
            var sku = NormalizeSku(columns[0]);
            if (string.IsNullOrWhiteSpace(sku)) continue;
            var name = columns[5].Trim();
            if (!decimal.TryParse(columns[10], NumberStyles.Currency, CultureInfo.InvariantCulture, out var price) &&
                !decimal.TryParse(columns[10], NumberStyles.Currency, CultureInfo.CurrentCulture, out price)) continue;

            await UpsertProduct(sku, name, null, null, cancellationToken);
            var info = await db.PriceInfos.FindAsync([sku], cancellationToken);
            if (info is null) db.PriceInfos.Add(new PriceInfo { Sku = sku, CurrentPrice = price });
            else info.CurrentPrice = price;
            processed++;
        }

        var audit = await SaveAudit("Price", processed, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new ImportResultDto("Price", processed, audit.ImportedAt));
    }

    [HttpPost("imports/stock")]
    [RequestSizeLimit(50_000_000)]
    public async Task<ActionResult<ImportResultDto>> ImportStock([FromForm] IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length == 0) return BadRequest("Upload stock amount info as CSV or XLSX.");
        var rows = file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)
            ? await CollectCsv(file, cancellationToken)
            : ReadWorkbookRows(file, 1).ToList();
        var processed = 0;

        foreach (var row in rows)
        {
            if (row.Count < 20) continue;
            var vendorId = row[5].Trim();
            var vendorName = row[6].Trim();
            var sku = NormalizeSku(row[16]);
            var internalBarcode = CleanBarcode(row[18]);
            var vendorBarcode = CleanBarcode(row[19]);
            if (string.IsNullOrWhiteSpace(sku) || (string.IsNullOrWhiteSpace(internalBarcode) && string.IsNullOrWhiteSpace(vendorBarcode))) continue;

            if (!string.IsNullOrWhiteSpace(vendorId))
            {
                var vendor = await db.Vendors.FindAsync([vendorId], cancellationToken);
                if (vendor is null) db.Vendors.Add(new Vendor { VendorId = vendorId, VendorName = vendorName });
                else if (!string.IsNullOrWhiteSpace(vendorName)) vendor.VendorName = vendorName;
            }

            var product = await UpsertProduct(sku, null, null, null, cancellationToken);
            if (!string.IsNullOrWhiteSpace(vendorId)) product.VendorId = vendorId;
            await UpsertBarcode(sku, internalBarcode, BarcodeType.InternalBarcode, string.IsNullOrWhiteSpace(vendorBarcode), cancellationToken);
            await UpsertBarcode(sku, vendorBarcode, BarcodeType.VendorBarcode, !string.IsNullOrWhiteSpace(vendorBarcode), cancellationToken);
            processed++;
        }

        var audit = await SaveAudit("Stock", processed, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new ImportResultDto("Stock", processed, audit.ImportedAt));
    }

    [HttpGet("verify")]
    public async Task<ActionResult<IReadOnlyList<VerifyItemDto>>> Verify([FromQuery] string? q, [FromQuery] bool includeStockAreas = false, CancellationToken cancellationToken = default)
    {
        q = q?.Trim();
        var query = db.Signs.AsNoTracking()
            .Include(s => s.Product)!.ThenInclude(p => p!.PriceInfo)
            .Include(s => s.Product)!.ThenInclude(p => p!.Barcodes)
            .Where(s => !s.IsRemovedFromLatestLocationImport);
        if (!includeStockAreas) query = query.Where(s => s.Location.StartsWith("D"));
        if (!string.IsNullOrWhiteSpace(q)) query = ApplySearch(query, q);

        var signs = await query.OrderBy(s => s.Location).ThenBy(s => s.Sku).Take(150).ToListAsync(cancellationToken);
        return Ok(signs.Select(ToVerifyDto).ToList());
    }

    [HttpPost("verify/{signId:guid}")]
    public async Task<IActionResult> VerifyAction(Guid signId, VerifyActionRequest request, CancellationToken cancellationToken)
    {
        var sign = await db.Signs.Include(s => s.Product).SingleOrDefaultAsync(s => s.Id == signId, cancellationToken);
        if (sign is null) return NotFound();
        sign.NeedsVerification = false;
        var username = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "authenticated-user";
        db.Verifications.Add(new Verification { Sku = sign.Sku, Location = sign.Location, Status = request.Status, Comment = request.Comment?.Trim() ?? string.Empty, User = username });

        if (request.Status is VerificationStatus.MissingSign or VerificationStatus.WrongPrice or VerificationStatus.WrongPromotionDate)
        {
            db.ReprintRequests.Add(new ReprintRequest { Sku = sign.Sku, Location = sign.Location, SignType = sign.SignType, Quantity = Math.Max(1, sign.Quantity), Reason = request.Status.ToString() });
        }
        else if (request.Status == VerificationStatus.DamagedSign)
        {
            db.RepairRequests.Add(new RepairRequest { Sku = sign.Sku, Location = sign.Location, SignType = sign.SignType, Notes = request.Comment?.Trim() ?? "Damaged sign" });
        }

        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("signs/{signId:guid}")]
    public async Task<IActionResult> UpdateSign(Guid signId, SignUpdateRequest request, CancellationToken cancellationToken)
    {
        var sign = await db.Signs.FindAsync([signId], cancellationToken);
        if (sign is null) return NotFound();
        sign.SignType = request.SignType;
        sign.Quantity = Math.Max(1, request.Quantity);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("products/{sku}/promotion")]
    public async Task<IActionResult> UpdatePromotion(string sku, PromotionRequest request, CancellationToken cancellationToken)
    {
        sku = NormalizeSku(sku);
        var product = await UpsertProduct(sku, null, null, null, cancellationToken);
        var info = await db.PriceInfos.FindAsync([product.Sku], cancellationToken);
        if (info is null)
        {
            info = new PriceInfo { Sku = product.Sku, CurrentPrice = 0 };
            db.PriceInfos.Add(info);
        }
        info.PromotionStartDate = request.PromotionStartDate;
        info.PromotionEndDate = request.PromotionEndDate;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("repairs")]
    public async Task<ActionResult<IReadOnlyList<RepairRequestDto>>> Repairs(CancellationToken cancellationToken)
    {
        var rows = await db.RepairRequests.AsNoTracking().Where(r => r.Status == WorkTaskStatus.Open).OrderBy(r => r.Location).ToListAsync(cancellationToken);
        return Ok(rows.Select(r => new RepairRequestDto(r.Id, r.Sku, r.Location, r.SignType, r.Notes, r.PhotoFileName, r.Status, r.CreatedAt)).ToList());
    }

    [HttpPost("repairs")]
    public async Task<ActionResult<RepairRequestDto>> CreateRepair(RepairCreateRequest request, CancellationToken cancellationToken)
    {
        var repair = new RepairRequest { Sku = NormalizeSku(request.Sku), Location = request.Location.Trim().ToUpperInvariant(), SignType = request.SignType, Notes = request.Notes?.Trim() ?? string.Empty, PhotoFileName = request.PhotoFileName?.Trim() };
        db.RepairRequests.Add(repair);
        await db.SaveChangesAsync(cancellationToken);
        return Created($"/api/signs/repairs/{repair.Id}", new RepairRequestDto(repair.Id, repair.Sku, repair.Location, repair.SignType, repair.Notes, repair.PhotoFileName, repair.Status, repair.CreatedAt));
    }

    [HttpPost("repairs/{id:guid}/done")]
    public async Task<IActionResult> CompleteRepair(Guid id, CancellationToken cancellationToken)
    {
        var repair = await db.RepairRequests.FindAsync([id], cancellationToken);
        if (repair is null) return NotFound();
        repair.Status = WorkTaskStatus.Done;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("reprints")]
    public async Task<ActionResult<IReadOnlyList<ReprintRequestDto>>> Reprints([FromQuery] SignType? signType, CancellationToken cancellationToken)
    {
        var query = db.ReprintRequests.AsNoTracking().Where(r => r.Status == WorkTaskStatus.Open);
        if (signType is not null) query = query.Where(r => r.SignType == signType);
        var rows = await query.OrderBy(r => r.SignType).ThenBy(r => r.Location).ToListAsync(cancellationToken);
        var skus = rows.Select(r => r.Sku).Distinct().ToList();
        var products = await db.Products.AsNoTracking().Include(p => p.Barcodes).Where(p => skus.Contains(p.Sku)).ToDictionaryAsync(p => p.Sku, cancellationToken);
        return Ok(rows.Select(r =>
        {
            products.TryGetValue(r.Sku, out var product);
            return new ReprintRequestDto(r.Id, r.Sku, r.Location, PrimaryBarcode(product), product?.Name ?? r.Sku, r.SignType, r.Quantity, r.Reason, r.Status, r.CreatedAt);
        }).ToList());
    }

    [HttpPost("reprints/{id:guid}/done")]
    public async Task<IActionResult> CompleteReprint(Guid id, CancellationToken cancellationToken)
    {
        var reprint = await db.ReprintRequests.FindAsync([id], cancellationToken);
        if (reprint is null) return NotFound();
        reprint.Status = WorkTaskStatus.Done;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("reprints/export")]
    public async Task<IActionResult> ExportReprints([FromQuery] string? ids, CancellationToken cancellationToken)
    {
        var selectedIds = (ids ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Guid.Parse).ToHashSet();
        var rows = await db.ReprintRequests.AsNoTracking().Where(r => r.Status == WorkTaskStatus.Open && (selectedIds.Count == 0 || selectedIds.Contains(r.Id))).OrderBy(r => r.Location).ToListAsync(cancellationToken);
        var skus = rows.Select(r => r.Sku).Distinct().ToList();
        var products = await db.Products.AsNoTracking().Include(p => p.Barcodes).Where(p => skus.Contains(p.Sku)).ToDictionaryAsync(p => p.Sku, cancellationToken);
        using var workbook = new HSSFWorkbook();
        var fileNo = 1;
        var remainingInFile = 125;
        var sheet = CreateExportSheet(workbook, fileNo);
        var rowIndex = 0;

        foreach (var request in rows)
        {
            products.TryGetValue(request.Sku, out var product);
            var code = PrimaryBarcode(product) ?? SkuExportFormat(request.Sku);
            var qtyLeft = Math.Max(1, request.Quantity);
            while (qtyLeft > 0)
            {
                if (remainingInFile == 0)
                {
                    fileNo++;
                    remainingInFile = 125;
                    sheet = CreateExportSheet(workbook, fileNo);
                    rowIndex = 0;
                }
                var qty = Math.Min(qtyLeft, remainingInFile);
                var row = sheet.CreateRow(rowIndex++);
                row.CreateCell(0, CellType.String).SetCellValue(code);
                row.CreateCell(1, CellType.Numeric).SetCellValue(qty);
                qtyLeft -= qty;
                remainingInFile -= qty;
            }
        }

        using var stream = new MemoryStream();
        workbook.Write(stream, leaveOpen: true);
        return File(stream.ToArray(), "application/vnd.ms-excel", $"reprint-{DateTime.UtcNow:yyyyMMdd-HHmm}.xls");
    }

    private static ImportStatusDto? Audit(IReadOnlyDictionary<string, ImportAudit> audits, string type) =>
        audits.TryGetValue(type, out var audit) ? new ImportStatusDto(audit.ImportedAt, audit.RowsProcessed) : null;

    private async Task<Product> UpsertProduct(string sku, string? name, string? brand, string? model, CancellationToken cancellationToken)
    {
        var product = await db.Products.FindAsync([sku], cancellationToken);
        if (product is null)
        {
            product = new Product { Sku = sku, Name = string.IsNullOrWhiteSpace(name) ? sku : name.Trim(), BrandDisplayName = EmptyToNull(brand), Model = EmptyToNull(model) };
            db.Products.Add(product);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(product.Name) && !string.IsNullOrWhiteSpace(name)) product.Name = name.Trim();
            if (string.IsNullOrWhiteSpace(product.BrandDisplayName) && !string.IsNullOrWhiteSpace(brand)) product.BrandDisplayName = brand.Trim();
            if (string.IsNullOrWhiteSpace(product.Model) && !string.IsNullOrWhiteSpace(model)) product.Model = model.Trim();
        }
        return product;
    }

    private async Task UpsertBarcode(string sku, string? value, BarcodeType type, bool primary, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        var existing = await db.Barcodes.SingleOrDefaultAsync(b => b.BarcodeValue == value, cancellationToken);
        if (existing is null) db.Barcodes.Add(new Barcode { Sku = sku, BarcodeValue = value, BarcodeType = type, IsPrimary = primary });
        else { existing.Sku = sku; existing.BarcodeType = type; existing.IsPrimary = primary; }
        if (primary)
        {
            await db.Barcodes.Where(b => b.Sku == sku && b.BarcodeValue != value).ExecuteUpdateAsync(s => s.SetProperty(b => b.IsPrimary, false), cancellationToken);
        }
    }

    private async Task<ImportAudit> SaveAudit(string type, int rows, CancellationToken cancellationToken)
    {
        var audit = await db.ImportAudits.FindAsync([type], cancellationToken);
        if (audit is null)
        {
            audit = new ImportAudit { ImportType = type };
            db.ImportAudits.Add(audit);
        }
        audit.RowsProcessed = rows;
        audit.ImportedAt = DateTimeOffset.UtcNow;
        return audit;
    }

    private static IQueryable<Sign> ApplySearch(IQueryable<Sign> query, string q)
    {
        var upper = q.ToUpperInvariant();
        if (upper.EndsWith('*'))
        {
            var prefix = upper.TrimEnd('*');
            return query.Where(s => s.Location.StartsWith(prefix));
        }
        if (upper.EndsWith('+') && upper.Length >= 8)
        {
            var start = upper.TrimEnd('+');
            var prefix = start[..5];
            return query.Where(s => s.Location.CompareTo(start) >= 0 && s.Location.StartsWith(prefix));
        }
        return query.Where(s => s.Sku.Contains(q) || s.Location.Contains(upper) || (s.Product != null && (s.Product.Name.Contains(q) || s.Product.Barcodes.Any(b => b.BarcodeValue.Contains(q)))));
    }

    private static VerifyItemDto ToVerifyDto(Sign sign) => new(
        sign.Id,
        sign.Sku,
        PrimaryBarcode(sign.Product),
        sign.Product?.Name ?? sign.Sku,
        sign.Product?.Model,
        sign.Product?.BrandDisplayName,
        sign.Location,
        sign.Product?.PriceInfo?.CurrentPrice,
        sign.Product?.PriceInfo?.PromotionStartDate,
        sign.Product?.PriceInfo?.PromotionEndDate,
        sign.SignType,
        sign.Quantity,
        sign.NeedsVerification);

    private static string? PrimaryBarcode(Product? product) => product?.Barcodes.OrderByDescending(b => b.IsPrimary).ThenBy(b => b.BarcodeType == BarcodeType.VendorBarcode ? 0 : 1).Select(b => b.BarcodeValue).FirstOrDefault();
    private static string SkuExportFormat(string sku) => sku.PadLeft(9, '0');
    private static bool IsSignArea(string location) => location.StartsWith('D');
    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string NormalizeSku(string? value) => CleanCell(value).Trim();
    private static string CleanBarcode(string? value) => CleanCell(value).Trim();
    private static string CleanCell(string? value) => (value ?? string.Empty).Trim().TrimStart('\ufeff');

    private static ISheet CreateExportSheet(HSSFWorkbook workbook, int fileNo)
    {
        var sheet = workbook.CreateSheet($"Print {fileNo}");
        sheet.SetColumnWidth(0, 20 * 256);
        sheet.SetColumnWidth(1, 8 * 256);
        return sheet;
    }

    private static IEnumerable<IReadOnlyList<string>> ReadWorkbookRows(IFormFile file, int skipRows)
    {
        using var stream = file.OpenReadStream();
        IWorkbook workbook = file.FileName.EndsWith(".xls", StringComparison.OrdinalIgnoreCase) ? new HSSFWorkbook(stream) : new XSSFWorkbook(stream);
        var sheet = workbook.GetSheetAt(0);
        for (var i = sheet.FirstRowNum + skipRows; i <= sheet.LastRowNum; i++)
        {
            var row = sheet.GetRow(i);
            if (row is null) continue;
            var values = new List<string>();
            for (var c = 0; c < Math.Max(row.LastCellNum, 20); c++) values.Add(CellText(row.GetCell(c)));
            yield return values;
        }
    }

    private static string CellText(ICell? cell)
    {
        if (cell is null) return string.Empty;
        return cell.CellType switch
        {
            CellType.Numeric => DateUtil.IsCellDateFormatted(cell) ? cell.DateCellValue?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty : cell.NumericCellValue.ToString("0.################", CultureInfo.InvariantCulture),
            CellType.Boolean => cell.BooleanCellValue ? "true" : "false",
            CellType.Formula => cell.ToString() ?? string.Empty,
            _ => cell.ToString() ?? string.Empty
        };
    }

    private static async Task<List<IReadOnlyList<string>>> CollectCsv(IFormFile file, CancellationToken cancellationToken)
    {
        var rows = new List<IReadOnlyList<string>>();
        await foreach (var row in ReadCsv(file, cancellationToken)) rows.Add(row);
        return rows;
    }

    private static async IAsyncEnumerable<IReadOnlyList<string>> ReadCsv(IFormFile file, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var stream = file.OpenReadStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var first = true;
        while (!reader.EndOfStream)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line is null) continue;
            if (first) { first = false; if (line.Contains("SKU", StringComparison.OrdinalIgnoreCase)) continue; }
            yield return ParseCsvLine(line);
        }
    }

    private static IReadOnlyList<string> ParseCsvLine(string line)
    {
        var values = new List<string>();
        var current = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                else quoted = !quoted;
            }
            else if (ch == ',' && !quoted)
            {
                values.Add(current.ToString());
                current.Clear();
            }
            else current.Append(ch);
        }
        values.Add(current.ToString());
        return values;
    }
}
