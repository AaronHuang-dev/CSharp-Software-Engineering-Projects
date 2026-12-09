using System.Net;
using System.Net.Sockets;
using Networking;
using WebServer;

int port = 8080;
if (args.Length > 0 && (!int.TryParse(args[0], out port) || port is < 1 or > 65535))
{
    Console.Error.WriteLine("Usage: WebServer [port 1-65535]");
    return;
}
var listener = new TcpListener(IPAddress.Loopback, port);
listener.Start();
var handler = new RequestHandler(new ScoreRepository());
using var shutdown = new CancellationTokenSource();
var acceptTask = Task.Run(async () =>
{
    try
    {
        while (!shutdown.IsCancellationRequested)
        {
            TcpClient client = await listener.AcceptTcpClientAsync(shutdown.Token);
            _ = Task.Run(() =>
            {
                using (client)
                {
                    try
                    {
                        using var connection = new NetworkConnection(client);
                        handler.Handle(connection);
                    }
                    catch (Exception ex)
                    {
                        Console.Error.WriteLine($"Connection error: {ex.GetType().Name}");
                    }
                }
            });
        }
    }
    catch (OperationCanceledException) when (shutdown.IsCancellationRequested) { }
});
Console.WriteLine($"Score Server: http://localhost:{port}/");
Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
shutdown.Cancel();
try { await acceptTask; }
finally { listener.Stop(); }
