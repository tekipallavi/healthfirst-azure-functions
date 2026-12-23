using System;
using System.Collections.Generic;

namespace healthfirst_azure_functions.Data.Entities;

public partial class ExportOfflineRequest
{
    public Guid ExportId { get; set; }

    public string ExportType { get; set; } = null!;

    public DateTime CreatedTime { get; set; }

    public string ExportStatus { get; set; } = null!;
}
