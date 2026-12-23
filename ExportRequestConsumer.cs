using System;
using System.Text.Json;
using System.Threading.Tasks;
using Azure.Messaging.ServiceBus;
using healthfirst_azure_functions.Data;
using healthfirst_azure_functions.Data.Entities;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace healthfirst_azure_functions;

public class ExportRequestConsumer
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ILogger<ExportRequestConsumer> _logger;
    private readonly ExportOfflineDbContext _dbContext;

    public ExportRequestConsumer(
        ILogger<ExportRequestConsumer> logger,
        ExportOfflineDbContext dbContext)
    {
        _logger = logger;
        _dbContext = dbContext;
    }

    [Function(nameof(ExportRequestConsumer))]
    public async Task Run(
        [ServiceBusTrigger("export-offline", Connection = "ServiceBusConnection")]
        ServiceBusReceivedMessage message,
        ServiceBusMessageActions messageActions)
    {
        _logger.LogInformation("Message ID: {id}", message.MessageId);
        _logger.LogInformation("Message Content-Type: {contentType}", message.ContentType);

        var exportMessage = JsonSerializer.Deserialize<ExportRequestedMessage>(
            message.Body.ToString(),
            JsonOptions)
            ?? throw new JsonException("The export request message body was null.");

        if (exportMessage.ExportId == Guid.Empty || string.IsNullOrWhiteSpace(exportMessage.ExportType))
        {
            throw new JsonException("The export request must include a non-empty ExportId and ExportType.");
        }

        var existingRequest = await _dbContext.ExportOfflineRequests
            .SingleOrDefaultAsync(request => request.ExportId == exportMessage.ExportId);

        if (existingRequest is not null)
        {
            EnsureMatchingExportType(existingRequest, exportMessage);
            _logger.LogInformation("Export request {exportId} is already recorded.", exportMessage.ExportId);
        }
        else
        {
            var request = new ExportOfflineRequest
            {
                ExportId = exportMessage.ExportId,
                ExportType = exportMessage.ExportType,
                ExportStatus = "Queued",
            };

            _dbContext.ExportOfflineRequests.Add(request);

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                _dbContext.Entry(request).State = EntityState.Detached;
                var concurrentlyInsertedRequest = await _dbContext.ExportOfflineRequests
                    .SingleOrDefaultAsync(item => item.ExportId == exportMessage.ExportId);

                if (concurrentlyInsertedRequest is null)
                {
                    throw;
                }

                EnsureMatchingExportType(concurrentlyInsertedRequest, exportMessage);
                _logger.LogInformation("Export request {exportId} was concurrently recorded.", exportMessage.ExportId);
            }
        }

        // Complete the message
        await messageActions.CompleteMessageAsync(message);
    }

    private static void EnsureMatchingExportType(
        ExportOfflineRequest existingRequest,
        ExportRequestedMessage exportMessage)
    {
        if (!string.Equals(existingRequest.ExportType, exportMessage.ExportType, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"ExportId '{exportMessage.ExportId}' is already associated with a different ExportType.");
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}