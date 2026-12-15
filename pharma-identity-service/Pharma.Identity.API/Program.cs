using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Pharma.Identity.Application;
using Pharma.Identity.Infrastructure;
using Pharma.Identity.Infrastructure.Persistence;
#if DEBUG
using Pharma.ServiceDefaults;
#endif
using Pharma.SharedKernel.Presentation;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

#if DEBUG
builder.AddServiceDefaults();
#endif

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddProblemDetails();

builder.Services.AddSharedPresentation();
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

builder.Services.AddOpenApi();

builder.Services.Configure<ForwardedHeadersOptions>(builder.Configuration.GetSection("ForwardedHeaders"));

var app = builder.Build();

#if DEBUG
app.MapDefaultEndpoints();
#endif

app.ApplyMigrations();
app.UseForwardedHeaders(); 

app.UseExceptionHandler();

app.MapOpenApi();
app.MapScalarApiReference();

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();