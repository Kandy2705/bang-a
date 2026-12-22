// Server nhỏ của Bằng Á: mở WebSocket ở ws://<máy>:5080/ws.
// Chạy: dotnet run   (hoặc chạy file đã đóng gói: ./BangA.Server --port 5080)
using System.Runtime.InteropServices;
using BangA.Server;
using Game.Features.Online.Shared;

int port = NetConst.DefaultPort;
// Chạy trên mạng (Render...): nơi đặt server cho biết cổng qua biến PORT.
bool hosted = int.TryParse(Environment.GetEnvironmentVariable("PORT"), out var envPort);
if (hosted) port = envPort;
for (int i = 0; i < args.Length - 1; i++) if (args[i] == "--port") int.TryParse(args[i + 1], out port);

var builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
if (hosted) builder.Services.AddSingleton<IHostLifetime, NoSignalLifetime>();
var app = builder.Build();
app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(15) });

var hub = new Hub();
app.MapGet("/", () => $"Bằng Á server đang chạy. Phòng đang mở: {hub.RoomCount}");
app.MapGet("/health", () => new { ok = true, protocol = NetConst.Protocol, rooms = hub.RoomCount, commit = Environment.GetEnvironmentVariable("RENDER_GIT_COMMIT") ?? "" });
app.Map("/ws", async ctx =>
{
    if (!ctx.WebSockets.IsWebSocketRequest) { ctx.Response.StatusCode = 400; return; }
    using var ws = await ctx.WebSockets.AcceptWebSocketAsync();
    await hub.Serve(ws, ctx.RequestAborted);
});

Console.WriteLine($"Bằng Á server: ws://0.0.0.0:{port}/ws  (Ctrl+C để tắt)");
if (!hosted) foreach (var ip in Net.LocalAddresses()) Console.WriteLine($"  Người cùng mạng nhập địa chỉ: {ip}:{port}");

// Có bản mới thì nơi đặt server gửi SIGTERM cho bản cũ. Bản cũ chờ các ván đang chơi xong (tối đa 280 giây) rồi mới tắt.
using var term = !hosted ? null : PosixSignalRegistration.Create(PosixSignal.SIGTERM, ctx =>
{
    ctx.Cancel = true;
    _ = Task.Run(async () =>
    {
        Hub.Log("Sắp tắt: chờ ván đang chơi xong");
        for (int i = 0; i < 280; i++) { hub.Drain(); if (hub.RoomCount == 0) break; await Task.Delay(1000); }
        await app.StopAsync(TimeSpan.FromSeconds(3));
    });
});
app.Run();

/// <summary>Bỏ cách tắt mặc định (tắt ngay khi có SIGTERM) để tự chờ ván chơi xong.</summary>
class NoSignalLifetime : IHostLifetime
{
    public Task WaitForStartAsync(CancellationToken ct) => Task.CompletedTask;
    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
