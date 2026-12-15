using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Azure.WebJobs.Extensions.OpenApi.Core.Abstractions;
using Microsoft.Azure.WebJobs.Extensions.OpenApi.Core.Configurations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi.Models;
using OpenTelemetry;
using FlashcardApi.Functions;
using FlashcardApi.Services;

var builder = FunctionsApplication.CreateBuilder(args);
var apimGatewayUrl = Environment.GetEnvironmentVariable("APIM_GATEWAY_URL")?.TrimEnd('/');
var openApiServers = string.IsNullOrWhiteSpace(apimGatewayUrl)
    ? DefaultOpenApiConfigurationOptions.GetHostNames()
    : new List<OpenApiServer>
    {
        new() { Url = $"{apimGatewayUrl}/api" }
    };

builder.ConfigureFunctionsWebApplication();
builder.Services.AddSingleton<IFlashcardRepository, TableFlashcardRepository>();

builder.Services.AddSingleton<IOpenApiConfigurationOptions>(_ => new OpenApiConfigurationOptions
{
    Info = new OpenApiInfo
    {
        Title = "Flashcard API",
        Version = "v1",
        Description = "An API for managing flashcard collections and cards."
    },
    Servers = openApiServers,
    OpenApiVersion = DefaultOpenApiConfigurationOptions.GetOpenApiVersion(),
    IncludeRequestingHostName = string.IsNullOrWhiteSpace(apimGatewayUrl)
        && DefaultOpenApiConfigurationOptions.IsFunctionsRuntimeEnvironmentDevelopment(),
    ForceHttps = DefaultOpenApiConfigurationOptions.IsHttpsForced(),
    ForceHttp = DefaultOpenApiConfigurationOptions.IsHttpForced()
});

builder.Services.AddSingleton<IOpenApiCustomUIOptions>(_ =>
    new OpenApiCustomUIOptions(typeof(ExternalIdAuthorizationCodeFlow).Assembly)
    {
        CustomJavaScriptPath = "swagger-oauth.js"
    });

if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")))
{
    builder.Services.AddOpenTelemetry()
        .UseFunctionsWorkerDefaults()
        .UseAzureMonitorExporter();
}

builder.Build().Run();
