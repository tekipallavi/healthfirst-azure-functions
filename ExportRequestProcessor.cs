using healthfirst_azure_functions.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace healthfirst_azure_functions;

public class ExportRequestProcessor
{
    private const string QueuedStatus = "queued";
    private const string ProcessingStatus = "processing";
    private const string ExportedStatus = "exported";
    private const string ErrorStatus = "error";
    private const string CatalogueServiceClientName = "CatalogueService";

    private readonly ExportOfflineDbContext _dbContext;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<ExportRequestProcessor> _logger;

    public ExportRequestProcessor(
        ExportOfflineDbContext dbContext,
        IHttpClientFactory httpClientFactory,
        ILogger<ExportRequestProcessor> logger)
    {
        _dbContext = dbContext;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    [Function(nameof(ExportRequestProcessor))]
    public async Task Run(
        [TimerTrigger("*/5 * * * * *")] TimerInfo timerInfo,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Export request poller started at {executionTime}.", DateTimeOffset.UtcNow);

        var exportIds = await _dbContext.ExportOfflineRequests
            .Where(request => request.ExportStatus == QueuedStatus)
            .OrderBy(request => request.CreatedTime)
            .Select(request => request.ExportId)
            .ToListAsync(cancellationToken);

        var httpClient = _httpClientFactory.CreateClient(CatalogueServiceClientName);

        foreach (var exportId in exportIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var claimed = await _dbContext.ExportOfflineRequests
                .Where(request =>
                    request.ExportId == exportId &&
                    request.ExportStatus == QueuedStatus)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(request => request.ExportStatus, ProcessingStatus),
                    cancellationToken);

            if (claimed == 0)
            {
                continue;
            }

            await SendExportRequestAsync(httpClient, exportId, cancellationToken);
        }

        if (timerInfo.ScheduleStatus is not null)
        {
            _logger.LogInformation("Next export request poll at {nextSchedule}.", timerInfo.ScheduleStatus.Next);
        }
    }

    private async Task SendExportRequestAsync(
        HttpClient httpClient,
        Guid exportId,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.PostAsync(
                $"https://healthfirst-catalogue-service-ezf9gmbdczd5gvec.southindia-01.azurewebsites.net/api/export/{exportId}/save-export-file",
                content: null,
                cancellationToken);

            var newStatus = response.IsSuccessStatusCode ? ProcessingStatus : ErrorStatus;
            await UpdateStatusAsync(exportId, newStatus, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Export request {exportId} was accepted by the Catalogue service.", exportId);
            }
            else
            {
                _logger.LogError(
                    "Catalogue service returned HTTP {statusCode} for export request {exportId}.",
                    (int)response.StatusCode,
                    exportId);
            }
        }
        catch (HttpRequestException exception)
        {
            await UpdateStatusAsync(exportId, ErrorStatus, cancellationToken);
            _logger.LogError(exception, "Catalogue service call failed for export request {exportId}.", exportId);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            await UpdateStatusAsync(exportId, ErrorStatus, cancellationToken);
            _logger.LogError(exception, "Catalogue service call timed out for export request {exportId}.", exportId);
        }
    }

    private Task<int> UpdateStatusAsync(
        Guid exportId,
        string status,
        CancellationToken cancellationToken) =>
        _dbContext.ExportOfflineRequests
            .Where(request => request.ExportId == exportId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(request => request.ExportStatus, status),
                cancellationToken);
}
