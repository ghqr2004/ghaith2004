using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using CyberPortal.Api.Authorization;
using CyberPortal.Api.Hubs;
using CyberPortal.Api.Middleware;
using CyberPortal.Api.Options;
using CyberPortal.Api.Services;
using CyberPortal.Application;
using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Domain.Constants;
using CyberPortal.Infrastructure;
using CyberPortal.Infrastructure.Persistence;
using CyberPortal.Infrastructure.Persistence.Seeding;
using CyberPortal.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Bind dynamically to $PORT when hosted on Render / Railway / Fly.io
var portEnv = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(portEnv))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{portEnv}");
}

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// Layer registrations
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

// Controllers, SignalR & RFC 7807 ProblemDetails
builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddProblemDetails();

// JWT Bearer Authentication
var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
var signingKeyRaw = jwtOptions.SigningKey;
var hasRealSigningKey = !string.IsNullOrWhiteSpace(signingKeyRaw) &&
                        !signingKeyRaw.Contains("SET_VIA_USER_SECRETS", StringComparison.OrdinalIgnoreCase) &&
                        signingKeyRaw.Length >= 32;

if (!hasRealSigningKey)
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("Jwt:SigningKey must be configured (>= 32 chars) in non-Development environments.");
    }
    signingKeyRaw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Cloud hosts (Render/Railway) terminate TLS at the reverse proxy before forwarding internally.
        options.RequireHttpsMetadata = false;
        options.SaveToken = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKeyRaw)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        // Allow SignalR WebSocket connections to pass JWT via ?access_token=...
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/chat"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

// RBAC Authorization Policies (Roles + 12 Fine-Grained Permission Claims)
builder.Services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
builder.Services.AddAuthorization(options =>
{
    foreach (var (code, _, _) in PermissionCodes.All)
    {
        options.AddPolicy(
            $"{HasPermissionAttribute.PolicyPrefix}{code}",
            policy => policy.Requirements.Add(new PermissionRequirement(code)));
    }
});

// Rate Limiting (brute-force protection on Auth endpoints)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth-strict", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 120,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsync(
            """{"success":false,"message":"Too many requests. Please wait a minute and try again.","messageAr":"تم تجاوز حد الطلبات المسموح. يرجى الانتظار دقيقة والمحاولة مرة أخرى."}""",
            cancellationToken);
    };
});

// CORS (strict whitelist from appsettings)
var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new CorsOptions();
builder.Services.AddCors(options =>
{
    options.AddPolicy("PortalFrontend", policy =>
    {
        if (corsOptions.AllowedOrigins.Length > 0)
        {
            policy.WithOrigins(corsOptions.AllowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        }
    });
});

// Built-in ASP.NET Core Health Checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("postgresql");

// Swagger / OpenAPI (JWT Bearer enabled)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "University Cybersecurity Portal API",
        Version = "v1",
        Description = "ASP.NET Core 8 Clean Architecture API backed by PostgreSQL (Supabase). Zero-knowledge password analysis remains 100% client-side."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter JWT Bearer token in the format: Bearer {your_token}",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

if (!hasRealSigningKey)
{
    app.Logger.LogWarning("Jwt:SigningKey is not configured in user-secrets! Using an ephemeral dev key (tokens reset on restart). Run scripts/setup-secrets.ps1.");
}

// Middleware pipeline (order matters!)
app.UseForwardedHeaders();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

var swaggerEnabled = app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled");
if (swaggerEnabled)
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "CyberPortal API v1");
        c.DocumentTitle = "CyberPortal API — Swagger UI";
    });
}

if (!app.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(portEnv))
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseCors("PortalFrontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapHub<ChatHub>("/hubs/chat");
app.MapControllers();

// Auto-apply pending migrations & idempotent seeds (including SuperAdmin from secrets) when DB is configured.
var configuredConn = app.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrWhiteSpace(configuredConn) &&
    !configuredConn.Contains("SET_VIA_USER_SECRETS", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    try
    {
        if ((await db.Database.GetPendingMigrationsAsync()).Any())
        {
            await db.Database.MigrateAsync();
        }
        await DatabaseSeeder.SeedAsync(db, logger);
        await SuperAdminSeeder.SeedSuperAdminAsync(db, app.Configuration, hasher, logger);
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Skipped automatic migration/seeding on startup. Run 'dotnet ef database update' or check /api/v1/health/db.");
    }
}

app.Run();
