namespace Infrastructure.Export;


public record ExportRequestDto(DateOnly StartDate, DateOnly EndDate, string Currency, string Format);
public record ExportCreatedDto(Guid? Id, string FileName);
public record ExportRow(DateOnly Date, string Shop, string Category, string? SubCategory, string? Description, decimal Amount);
public record StoredExport(byte[] Content, string ContentType, string FileName);