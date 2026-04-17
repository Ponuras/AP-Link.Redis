namespace AP_Link.Redis.Infrastructure.Settings;

public class RedisSettings
{
    public const string SectionName = "Redis";

    public string ConnectionString { get; set; } = "localhost:6379";
    public string InstanceName { get; set; } = "chat:";

    /// <summary>Czas życia klucza online — wygaśnie jeśli brak heartbeatu (sekundy)</summary>
    public int OnlineTtlSeconds { get; set; } = 30;

    /// <summary>Czas życia wskaźnika "pisze..." — ultra krótki TTL (sekundy)</summary>
    public int TypingTtlSeconds { get; set; } = 5;
}
