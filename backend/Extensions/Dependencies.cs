using backend.Authorization;
using backend.Helper;
using backend.Interface;
using backend.Interfaces;
using backend.Jwt;
using backend.Repo_Interface;
using backend.Repository;
using backend.Service;
using backend.Services;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;

namespace backend.Extensions;

public static class Dependencies
{
    public static IServiceCollection AddApplicationDependencies(
        this IServiceCollection services)
    {
        //Repositries
        services.AddScoped<IAttendanceRepository, AttendanceRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<ICashRepository, CashRepository>();
        services.AddScoped<IChatConversationRepository, ChatConversationRepository>();
        services.AddScoped<IChatMessageRepository, ChatMessageRepository>();
        services.AddScoped<IGymChatDataRepository, GymChatDataRepository>();
        services.AddScoped<IMembershipRepository, MembershipRepository>();
        services.AddScoped<IPlayerRepository, PlayerRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<ISidebarRepository, SidebarRepository>();
        services.AddScoped<IUserRepository, UserRepository>();

        //Services
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICashService, CashService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IGymChatDataService, GymChatDataService>();
        services.AddScoped<IMembershipService, MembershipService>();
        services.AddScoped<IPlayerService, PlayerService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<ISidebarService, SidebarService>();
        services.AddScoped<IUserService, UserService>();

        
        //builder.Services.AddScoped<IGymChatDataRepository, GymChatDataRepository>();


        services.AddHttpClient<IChatService, ChatService>(
            (serviceProvider, client) =>
        {
            //client.BaseAddress = new Uri(
            //    builder.Configuration["Groq:BaseUrl"]
            //    ?? throw new InvalidOperationException(
            //        "Groq BaseUrl is not configured."));

            var configuration = serviceProvider.GetRequiredService<IConfiguration>();

            var baseUrl = configuration["Groq:BaseUrl"];

            client.BaseAddress = new Uri(baseUrl!);

            client.Timeout = TimeSpan.FromSeconds(60);
        });


        //JWT
        services.AddScoped<IJwtService, JwtService>();

        //Helper
        services.AddScoped<CurrentUserService>();
        services.AddHttpContextAccessor();

        // Dynamic sidebar authorization
        services.AddAuthorization();

        services.AddSingleton<IAuthorizationPolicyProvider, SidebarMenuPolicyProvider>();

        services.AddScoped<IAuthorizationHandler, SidebarMenuAuthorizationHandler>();

        return services;
    }
}
