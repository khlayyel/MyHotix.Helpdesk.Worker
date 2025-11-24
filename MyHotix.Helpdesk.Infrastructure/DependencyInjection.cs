using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyHotix.Helpdesk.Domain.Interfaces;
using MyHotix.Helpdesk.Infrastructure.Configuration;
using MyHotix.Helpdesk.Infrastructure.Repositories;
using MyHotix.Helpdesk.Infrastructure.Services;

namespace MyHotix.Helpdesk.Infrastructure;

/// <summary>
/// Dependency injection configuration for infrastructure layer
/// Follows Dependency Inversion Principle (SOLID)
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Configuration
        services.Configure<EmailSettings>(configuration.GetSection("EmailSettings"));
        services.Configure<SmtpSettings>(configuration.GetSection("SmtpSettings"));

        // Repositories - Following Dependency Inversion Principle
        services.AddScoped<IEmailRepository, EmailRepository>();
        services.AddScoped<IHelpdeskRepository, HelpdeskRepository>();

        // Services
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IEmailParser, EmailParser>();
        services.AddScoped<IHelpdeskDispatcher, HelpdeskDispatcher>();
        services.AddScoped<IUnknownReclamationReconciler, UnknownReclamationReconciler>();
        
        // Email template services
        services.AddScoped<IEmailTemplateService, EmailTemplateService>();
        services.AddScoped<IEmailResponseService, EmailResponseService>();

        return services;
    }
}
