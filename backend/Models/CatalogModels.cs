namespace DailyBudget.Api.Models;

public enum BarcodeType
{
    VendorBarcode,
    InternalBarcode,
    Other
}

public enum SignType
{
    None,
    A3Full,
    A4FullLandscape,
    A4QuarterLandscape,
    A4QuarterPortrait,
    A416SplitPortrait,
    A432SplitPortrait
}

public enum VerificationStatus
{
    Correct,
    WrongPrice,
    WrongPromotionDate,
    MissingSign,
    DamagedSign
}

public enum WorkTaskStatus
{
    Open,
    Done
}

public sealed class Product
{
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Model { get; set; }
    public string? BrandDisplayName { get; set; }
    public string? VendorId { get; set; }
    public string? DepartmentId { get; set; }
    public string? SubDepartmentId { get; set; }
    public Vendor? Vendor { get; set; }
    public PriceInfo? PriceInfo { get; set; }
    public ICollection<Barcode> Barcodes { get; set; } = [];
    public ICollection<Sign> Signs { get; set; } = [];
}

public sealed class Vendor
{
    public string VendorId { get; set; } = string.Empty;
    public string VendorName { get; set; } = string.Empty;
    public ICollection<Product> Products { get; set; } = [];
}

public sealed class Barcode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Sku { get; set; } = string.Empty;
    public string BarcodeValue { get; set; } = string.Empty;
    public BarcodeType BarcodeType { get; set; }
    public bool IsPrimary { get; set; }
    public Product? Product { get; set; }
}

public sealed class PriceInfo
{
    public string Sku { get; set; } = string.Empty;
    public decimal CurrentPrice { get; set; }
    public DateOnly? PromotionStartDate { get; set; }
    public DateOnly? PromotionEndDate { get; set; }
    public Product? Product { get; set; }
}

public sealed class Sign
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Sku { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public SignType SignType { get; set; } = SignType.None;
    public int Quantity { get; set; } = 1;
    public bool NeedsVerification { get; set; } = true;
    public bool IsRemovedFromLatestLocationImport { get; set; }
    public Product? Product { get; set; }
}

public sealed class Verification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset DateTime { get; set; } = DateTimeOffset.UtcNow;
    public string User { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public VerificationStatus Status { get; set; }
    public string Comment { get; set; } = string.Empty;
}

public sealed class ReprintRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Sku { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public SignType SignType { get; set; } = SignType.None;
    public int Quantity { get; set; } = 1;
    public string Reason { get; set; } = string.Empty;
    public WorkTaskStatus Status { get; set; } = WorkTaskStatus.Open;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class RepairRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Sku { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public SignType SignType { get; set; } = SignType.None;
    public string Notes { get; set; } = string.Empty;
    public string? PhotoFileName { get; set; }
    public WorkTaskStatus Status { get; set; } = WorkTaskStatus.Open;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ImportAudit
{
    public string ImportType { get; set; } = string.Empty;
    public DateTimeOffset ImportedAt { get; set; } = DateTimeOffset.UtcNow;
    public int RowsProcessed { get; set; }
}
