using Microsoft.AspNetCore.HttpOverrides;
using Pharma.SharedKernel.Presentation;
#if DEBUG
using Pharma.ServiceDefaults;
#endif
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

#if DEBUG
builder.AddServiceDefaults();
#endif

builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.AddSharedPresentation();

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

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.MapOpenApi();
app.MapScalarApiReference();
app.UseCors("AllowAll");

app.Run();
