using Azure.Monitor.OpenTelemetry.Exporter;
using healthfirst_azure_functions.Data;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

var exportDatabaseConnectionString = builder.Configuration.GetConnectionString("ExportDatabase")
    ?? throw new InvalidOperationException("Connection string 'ExportDatabase' is not configured.");

builder.Services.AddDbContext<ExportOfflineDbContext>(options =>
    options.UseSqlServer(exportDatabaseConnectionString));

builder.Services.AddHttpClient("CatalogueService", client =>
{
    client.BaseAddress = new Uri(
        "https://healthfirst-catalogue-service-ezf9gmbdczd5gvec.southindia-01.azurewebsites.net/");
});

if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")))
{
    builder.Services.AddOpenTelemetry()
        .UseFunctionsWorkerDefaults()
        .UseAzureMonitorExporter();
}

builder.Build().Run();
