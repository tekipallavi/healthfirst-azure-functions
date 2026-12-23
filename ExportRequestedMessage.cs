namespace healthfirst_azure_functions;

public sealed record ExportRequestedMessage(Guid ExportId, string ExportType, string? SearchTerm);
