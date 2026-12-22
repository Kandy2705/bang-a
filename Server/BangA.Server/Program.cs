// Server nhỏ của Bằng Á: mở WebSocket ở ws://<máy>:5080/ws.
// Chạy: dotnet run   (hoặc chạy file đã đóng gói: ./BangA.Server --port 5080)
using BangA.Server;
using Game.Features.Online.Shared;

int port = NetConst.DefaultPort;
for (int i = 0; i < args.Length - 1; i++) if (args[i] == "--port") int.TryParse(args[i + 1], out port);

var builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
var app = builder.Build();
app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(15) });

var hub = new Hub();
app.MapGet("/", () => $"Bằng Á server đang chạy. Phòng đang mở: {hub.RoomCount}");
app.Map("/ws", async ctx =>
{
    if (!ctx.WebSockets.IsWebSocketRequest) { ctx.Response.StatusCode = 400; return; }
    using var ws = await ctx.WebSockets.AcceptWebSocketAsync();
    await hub.Serve(ws, ctx.RequestAborted);
});

Console.WriteLine($"Bằng Á server: ws://0.0.0.0:{port}/ws  (Ctrl+C để tắt)");
foreach (var ip in Net.LocalAddresses()) Console.WriteLine($"  Người cùng mạng nhập địa chỉ: {ip}:{port}");
app.Run();
