using Pharma.SharedKernel.Infrastructure.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddServiceDiscovery();

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver()
    .AddTransforms(ctx => ctx.UseDefaultForwarders = false);

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(builder.Configuration["AllowedOrigins"]!.Split(','))
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()));

builder.Services.AddPharmaJwtAuthentication();
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseCors();

app.UseAuthentication();

// Rejects a bad/expired token here instead of forwarding it to a downstream
// service. A request with no Authorization header at all passes through
// untouched — deciding which routes require auth stays with each service's
// own [Authorize] attributes, not duplicated here.
app.Use(async (context, next) =>
{
    var sentAToken = context.Request.Headers.ContainsKey("Authorization");

    if (sentAToken && context.User.Identity?.IsAuthenticated != true)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(new { error = "Invalid or expired token" });
        return;
    }

    await next();
});

app.UseAuthorization();

app.MapReverseProxy();

app.Run();
