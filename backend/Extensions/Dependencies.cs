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
using Qdrant.Client;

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
        services.AddScoped<IDocumentRepository, DocumentRepository>();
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
        services.AddScoped<IDocumentEmbeddingService, DocumentEmbeddingService>();
        services.AddScoped<IDocumentProcessingService, DocumentProcessingService>();
        services.AddScoped<IDocumentSearchService, DocumentSearchService>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IGymChatDataService, GymChatDataService>();
        services.AddScoped<IMembershipService, MembershipService>();
        services.AddScoped<IPlayerService, PlayerService>();
        services.AddScoped<IQdrantVectorService, QdrantVectorService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<ISidebarService, SidebarService>();
        services.AddScoped<IUserService, UserService>();


        

        // Services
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

        services.AddHttpClient<IOllamaEmbeddingService, OllamaEmbeddingService>(
        (provider, client) =>
        {
            var configuration =
                provider.GetRequiredService<IConfiguration>();

            var baseUrl =
                configuration["Rag:Ollama:BaseUrl"]
                ?? "http://localhost:11434";

            client.BaseAddress = new Uri(
                baseUrl.TrimEnd('/') + "/");

            client.Timeout = TimeSpan.FromMinutes(2);
        });



        services.AddSingleton<QdrantClient>(provider =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();

            var qdrantUrl = configuration["Rag:Qdrant:Url"]
                ?? throw new InvalidOperationException("Qdrant URL is missing.");

            var apiKey = configuration["Rag:Qdrant:ApiKey"]
                ?? throw new InvalidOperationException("Qdrant API key is missing.");

            var uri = new Uri(qdrantUrl);

            return new QdrantClient(
                host: uri.Host,
                port: 6334,
                https: true,
                apiKey: apiKey
            );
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
