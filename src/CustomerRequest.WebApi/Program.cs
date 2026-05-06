using CustomerRequest.WebApi.CustomerRequests;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.Configure<DataverseOptions>(
    builder.Configuration.GetSection(DataverseOptions.SectionName));
builder.Services.AddScoped<ICustomerRequestService, DataverseCustomerRequestService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapHealthChecks("/healthz");
app.MapGet("/readyz", (IOptions<DataverseOptions> options) =>
    string.IsNullOrWhiteSpace(options.Value.ConnectionString)
        ? Results.Problem(
            title: "Dataverse connection is not configured.",
            statusCode: StatusCodes.Status503ServiceUnavailable)
        : Results.Ok(new { status = "ready" }));

app.MapCustomerRequestEndpoints();

app.Run();
