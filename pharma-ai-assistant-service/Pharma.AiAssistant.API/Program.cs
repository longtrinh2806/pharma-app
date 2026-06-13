using Microsoft.AspNetCore.HttpOverrides;
using Pharma.AiAssistant.Application;
using Pharma.AiAssistant.Infrastructure;
using Pharma.AiAssistant.Infrastructure.Persistence;
#if DEBUG
using Pharma.ServiceDefaults;
#endif
using Pharma.SharedKernel.Presentation;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

#if DEBUG
builder.AddServiceDefaults();
#endif

builder.Services.AddControllers();
builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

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

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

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
