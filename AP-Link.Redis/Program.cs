using AP_Link.Redis.Application.Interfaces;
using AP_Link.Redis.Hubs;
using AP_Link.Redis.Infrastructure.Extensions;
using AP_Link.Redis.Notifications;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("WebClient", policy =>
        policy.SetIsOriginAllowed(_ => true)   // dowolny localhost w dev; na prod zastąp WithOrigins(...)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());             // wymagane przez SignalR WebSocket
});

builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title   = "AP-Link Chat API",
        Version = "v1",
        Description =
            "Mini backend czatu oparty na Redis.\n\n" +
            "Mechanizmy Redis:\n" +
            "- Pub/Sub: real-time wiadomości (chat:channel:*)\n" +
            "- Streams: trwała historia (XADD/XRANGE)\n" +
            "- TTL keys: status online/offline (chat:online:*)\n" +
            "- Short TTL: wskaźnik 'pisze...' (chat:typing:*, wygasa po 5s)\n\n" +
            "Real-time: SignalR WebSocket pod /chat-hub"
    });
});

builder.Services.AddInfrastructure(builder.Configuration);

// SignalRNotifier implementuje IRealtimeNotifier — łączy Redis Pub/Sub z SignalR
builder.Services.AddScoped<IRealtimeNotifier, SignalRNotifier>();

var app = builder.Build();

app.UseCors("WebClient");
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "AP-Link Chat API v1");
    options.RoutePrefix = string.Empty;
});

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapHub<ChatHub>("/chat-hub");

app.Run();
