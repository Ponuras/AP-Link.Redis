using AP_Link.Redis.Application.Services;
using AP_Link.Redis.Application.Interfaces;
using AP_Link.Redis.Domain.Interfaces;
using AP_Link.Redis.Infrastructure.BackgroundServices;
using AP_Link.Redis.Infrastructure.Publishers;
using AP_Link.Redis.Infrastructure.Repositories;
using AP_Link.Redis.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace AP_Link.Redis.Infrastructure.Extensions;

public static class InfrastructureExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var redisSettings = configuration
            .GetSection(RedisSettings.SectionName)
            .Get<RedisSettings>() ?? new RedisSettings();

        services.Configure<RedisSettings>(
            configuration.GetSection(RedisSettings.SectionName));

        // Singleton — jedno połączenie z Redis na cały czas życia aplikacji
        services.AddSingleton<IConnectionMultiplexer>(_ =>
            ConnectionMultiplexer.Connect(redisSettings.ConnectionString));

        // Repozytoria
        services.AddScoped<IMessageStreamRepository, MessageStreamRepository>();
        services.AddScoped<IUserStatusRepository,    UserStatusRepository>();
        services.AddScoped<ITypingRepository,        TypingRepository>();

        // Pub/Sub Publisher
        services.AddScoped<IChatPublisher, ChatPublisher>();

        // Serwisy aplikacji
        services.AddScoped<IChatService, ChatService>();
        services.AddScoped<IUserService, UserService>();

        // Background service nasłuchujący kanałów Pub/Sub
        services.AddHostedService<RedisPubSubListener>();

        return services;
    }
}
