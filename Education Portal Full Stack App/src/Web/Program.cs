using EducationPortal.Web.Mcp;
﻿using System.Reflection;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Web.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.AddServiceDefaults();

// Logs, metrics and traces over OTLP to Observability:OtlpEndpoint (ADR-007).
builder.Services.AddObservability(builder.Configuration, builder.Environment);

// Platform secrets (such as the database connection string) come from the secret store chosen by Secrets:Provider,
// before the DbContext is registered. Without a provider, normal configuration is used (ADR-006).
await builder.AddPlatformSecretsAsync();
builder.AddApplicationServices();
builder.AddInfrastructureServices();
builder.AddWebServices();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // Applies the migrations, imports the location data and seeds the demo tenants (nothing is dropped).
    await app.MigrateAndSeedDevelopmentDatabaseAsync();
}
else
{
    // Countries, states and cities for the address dropdowns, on every start-up (safe to run again). Not while the build
    // runs this program to write the OpenAPI document (GetDocument.Insider), which has no database.
    if (Assembly.GetEntryAssembly()?.GetName().Name != "GetDocument.Insider")
    {
        await app.ImportLocationDataAsync();
    }

    // HSTS for one year, including subdomains (SEC-WEB-01). Development keeps plain HTTP for local tools.
    app.UseHsts();
}

// Country packs for every environment: the missing ones are added and unbound schools are bound (EDP-5). Not while the build
// runs this program to write the OpenAPI document (GetDocument.Insider), which has no database.
if (Assembly.GetEntryAssembly()?.GetName().Name != "GetDocument.Insider")
{
    await app.SeedCountryPacksAsync();
}

app.UseHttpsRedirection();
app.UseExceptionHandler(options => { });
app.UseSecurityHeaders(app.Environment.IsDevelopment());

// Every request belongs to the school that owns its host; unknown hosts get 404 and nothing else (SEC-AUTHZ-10).
app.UseTenantResolution();

// tenant.id on the request's span and log scope, once the tenant is known (ADR-007).
app.UseTenantTelemetry();

app.UseRateLimiter();

// The Angular files are static and anonymous (SEC-AUTHN-01).
app.UseFileServer();

// Authentication and authorization run after the security headers, so a 401 or 403 carries them too. Without these
// calls, WebApplication inserts both middlewares straight after routing, which is before the headers and the token.
app.UseMcpRequestGate();
app.UseAuthentication();
app.UseTenantSessionCheck();

// The language comes from the user's saved choice, this browser's choice or its languages, limited to the school's
// languages, so it runs once the tenant and the user are known. Server messages (validation, problem details) are then
// in that language.
app.UseTenantRequestLocalization();

app.UseAntiforgeryTokenCookie();
app.UseAuthorization();
app.UseMcpAccessGate();
app.UseAntiforgery();

if (app.Environment.IsDevelopment())
{
    // The OpenAPI document and the API reference exist only in Development (SEC-WEB-05).
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapDefaultEndpoints();
app.MapEndpoints(typeof(Program).Assembly);
app.MapControllers();
app.MapMcpServer();

// compliance-exception: SEC-AUTHN-01 serves the Angular shell, a static page without data
app.MapFallbackToFile("index.html").AllowAnonymous();

app.Run();
