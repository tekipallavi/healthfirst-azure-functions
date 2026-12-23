using System;
using System.Threading.Tasks;
using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace healthfirst_azure_functions;

public class ExportRequestConsumer
{
    private readonly ILogger<ExportRequestConsumer> _logger;

    public ExportRequestConsumer(ILogger<ExportRequestConsumer> logger)
    {
        _logger = logger;
    }

    [Function(nameof(ExportRequestConsumer))]
    public async Task Run(
        [ServiceBusTrigger("export-offline", Connection = "ServiceBusConnection")]
        ServiceBusReceivedMessage message,
        ServiceBusMessageActions messageActions)
    {
        _logger.LogInformation("Message ID: {id}", message.MessageId);
        _logger.LogInformation("Message Body: {body}", message.Body);
        _logger.LogInformation("Message Content-Type: {contentType}", message.ContentType);

        // Complete the message
        await messageActions.CompleteMessageAsync(message);
    }
}