/* using System;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace healthfirst_azure_functions;

public class ExportRequestProcessor
{
    private readonly ILogger _logger;

    public ExportRequestProcessor(ILoggerFactory loggerFactory)
    {
        _logger = loggerFactory.CreateLogger<ExportRequestProcessor>();
    }

    [Function("ExportRequestProcessor")]
    public void Run([TimerTrigger("0 * * * *")] TimerInfo myTimer)
    {
        _logger.LogInformation("C# Timer trigger function executed at: {executionTime}", DateTime.Now);
        
        if (myTimer.ScheduleStatus is not null)
        {
            _logger.LogInformation("Next timer schedule at: {nextSchedule}", myTimer.ScheduleStatus.Next);
        }
    }
} */