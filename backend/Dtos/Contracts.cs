using DailyBudget.Api.Models;

namespace DailyBudget.Api.Dtos;

public sealed record OidcLoginRequest(string Code, string RedirectUri, string CodeVerifier);
public sealed record AuthResponse(string Token, DateTimeOffset ExpiresAt, UserDto User);
public sealed record UserDto(Guid Id, string Email, string DisplayName);

public sealed record UpsertCycleRequest(
    decimal StartingBalance,
    DateOnly StartDate,
    DateOnly? NextSalaryDate,
    SalaryCycleMode SalaryCycleMode,
    int? FixedSalaryDay,
    DateOnly? BiweeklyAnchorDate,
    DayOfWeek? LastWeekday,
    string CurrencySymbol);

public sealed record TransactionRequest(decimal Amount, string? Note, DateOnly TransactionDate, TransactionType Type);
public sealed record TransactionDto(Guid Id, decimal Amount, string Note, DateTimeOffset Timestamp, DateOnly TransactionDate, TransactionType Type);
public sealed record CycleDto(Guid Id, decimal StartingBalance, DateOnly StartDate, DateOnly NextSalaryDate, SalaryCycleMode SalaryCycleMode, int? FixedSalaryDay, DateOnly? BiweeklyAnchorDate, DayOfWeek? LastWeekday, string CurrencySymbol);
public sealed record AllowancePointDto(DateOnly Date, decimal DailyAllowance);

public sealed record DashboardDto(
    CycleDto? Cycle,
    decimal RemainingMoney,
    int DaysUntilSalary,
    decimal DailyBudget,
    decimal SpentToday,
    decimal TodayProgressPercent,
    decimal ProjectedRemaining,
    IReadOnlyList<AllowancePointDto> AllowanceHistory,
    IReadOnlyList<TransactionDto> Transactions);

public sealed record ImportStatusDto(DateTimeOffset? ImportedAt, int RowsProcessed);
public sealed record InfoStatusDto(
    ImportStatusDto? LocationImport,
    ImportStatusDto? PriceImport,
    ImportStatusDto? StockImport,
    int ProductCount,
    int SignCount,
    int OpenReprintCount,
    int OpenRepairCount);

public sealed record ImportResultDto(string ImportType, int RowsProcessed, DateTimeOffset ImportedAt);

public sealed record VerifyItemDto(
    Guid SignId,
    string Sku,
    string? PrimaryBarcode,
    string ProductName,
    string? ProductModel,
    string? Brand,
    string Location,
    decimal? CurrentPrice,
    DateOnly? PromotionStartDate,
    DateOnly? PromotionEndDate,
    SignType SignType,
    int SignQuantity,
    bool NeedsVerification);

public sealed record VerifyActionRequest(VerificationStatus Status, string? Comment);
public sealed record PromotionRequest(DateOnly? PromotionStartDate, DateOnly? PromotionEndDate);
public sealed record SignUpdateRequest(SignType SignType, int Quantity);

public sealed record RepairRequestDto(Guid Id, string Sku, string Location, SignType SignType, string Notes, string? PhotoFileName, WorkTaskStatus Status, DateTimeOffset CreatedAt);
public sealed record RepairCreateRequest(string Sku, string Location, SignType SignType, string? Notes, string? PhotoFileName);

public sealed record ReprintRequestDto(
    Guid Id,
    string Sku,
    string Location,
    string? PrimaryBarcode,
    string ProductName,
    SignType SignType,
    int Quantity,
    string Reason,
    WorkTaskStatus Status,
    DateTimeOffset CreatedAt);

public sealed record ExportJobDto(int FileNumber, int TotalQuantity, string DownloadUrl);
