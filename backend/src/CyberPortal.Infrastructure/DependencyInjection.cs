using CyberPortal.Application.Admin;
using CyberPortal.Application.Auth;
using CyberPortal.Application.ChatAi;
using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Application.Core;
using CyberPortal.Infrastructure.Persistence;
using CyberPortal.Infrastructure.Security;
using CyberPortal.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CyberPortal.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<AuthOptions>(configuration.GetSection(AuthOptions.SectionName));
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));

        services.AddDbContext<AppDbContext>(options =>
        {
            if (!string.IsNullOrWhiteSpace(connectionString) &&
                !connectionString.Contains("SET_VIA_USER_SECRETS", StringComparison.OrdinalIgnoreCase))
            {
                options.UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorCodesToAdd: null);
                    npgsql.CommandTimeout(30);
                });
            }
            else
            {
                options.UseNpgsql("Host=localhost;Database=unconfigured;Username=unconfigured;Password=unconfigured");
            }
        });

        services.AddScoped<IDbHealthService, DbHealthService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IEmailSender, EmailSender>();
        services.AddScoped<IAuditLogger, AuditLogger>();
        services.AddScoped<IAuthService, AuthService>();

        // Phase 3 Core Services
        services.AddScoped<IUserProfileService, UserProfileService>();
        services.AddScoped<IChecklistService, ChecklistService>();
        services.AddScoped<IScamService, ScamService>();
        services.AddScoped<IQuizService, QuizService>();
        services.AddScoped<IPasswordStatsService, PasswordStatsService>();

        // Phase 4 Chat & AI Services
        services.AddScoped<IConversationService, ConversationService>();
        services.AddScoped<IAiAssistantService, AiAssistantService>();

        // Phase 5 Admin Governance Service
        services.AddScoped<IAdminService, AdminService>();

        return services;
    }
}
