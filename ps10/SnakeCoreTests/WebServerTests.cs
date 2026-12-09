using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Networking;
using WebServer;

namespace SnakeCoreTests;

[TestClass]
public sealed class WebServerTests
{
    private static readonly DateTime Start = new(2024, 11, 23, 10, 38, 52);

    private sealed class FakeData : IScoreDataSource
    {
        public bool Fail { get; set; }
        public int Calls { get; private set; }
        public IReadOnlyList<GameRow> Games()
        {
            Calls++;
            if (Fail) throw new InvalidOperationException("Fake database failure");
            return [new(8, Start, null), new(9, Start, Start.AddMinutes(1))];
        }
        public IReadOnlyList<PlayerRow>? Players(uint gameId)
        {
            Calls++;
            if (Fail) throw new InvalidOperationException("Fake database failure");
            return gameId switch
            {
                8 => [new(12, "O'Brien <script>雪</script>", 7, Start, null)],
                9 => [],
                _ => null
            };
        }
    }

    private static (string Header, string Body) Split(string response)
    {
        int separator = response.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        Assert.IsGreaterThanOrEqualTo(0, separator);
        return (response[..separator], response[(separator + 4)..]);
    }

    private static void CheckLength(string response)
    {
        var (header, body) = Split(response);
        StringAssert.Contains(header, $"Content-Length: {Encoding.UTF8.GetByteCount(body)}");
        StringAssert.Contains(header, "Connection: close\r\nContent-Type: text/html; charset=UTF-8\r\n");
        Assert.DoesNotContain('\n', header.Replace("\r\n", ""));
    }

    [TestMethod]
    public void HomeIsExactly89BytesAndDoesNotQueryDatabase()
    {
        var data = new FakeData { Fail = true };
        string response = new RequestHandler(data).BuildResponse("GET / HTTP/1.1");
        var (header, body) = Split(response);
        Assert.AreEqual(89, Encoding.UTF8.GetByteCount(body));
        Assert.AreEqual("<html><h3>Welcome to the Snake Games Database!</h3><a href=\"/games\">View Games</a></html>", body);
        StringAssert.StartsWith(header, "HTTP/1.1 200 OK\r\n");
        Assert.AreEqual(0, data.Calls);
        CheckLength(response);
    }

    [TestMethod]
    public void GamesAndPlayersUseInvariantDatesAndEncodeNames()
    {
        var oldCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("zh-TW");
            var handler = new RequestHandler(new FakeData());
            string games = handler.BuildResponse("GET /games HTTP/1.1");
            StringAssert.Contains(games, "<table border=\"1\"><thead>");
            StringAssert.Contains(games, "<tbody>");
            StringAssert.Contains(games, "href=\"/games?gid=8\"");
            StringAssert.Contains(games, "11/23/2024 10:38:52 AM</td><td></td>");
            string players = handler.BuildResponse("GET /games?gid=8 HTTP/1.1");
            StringAssert.Contains(players, WebUtility.HtmlEncode("O'Brien <script>雪</script>"));
            Assert.DoesNotContain("<script>", players);
            StringAssert.Contains(players, "11/23/2024 10:38:52 AM</td><td></td>");
            CheckLength(games);
            CheckLength(players);
        }
        finally { CultureInfo.CurrentCulture = oldCulture; }
    }

    [TestMethod]
    [DataRow("/favicon.ico", "404 Not Found")]
    [DataRow("/games?gid=abc", "400 Bad Request")]
    [DataRow("/games?gid=-1", "400 Bad Request")]
    [DataRow("/games?gid=123", "404 Not Found")]
    [DataRow("/games?gid=9", "200 OK")]
    public void RoutesHandleInvalidMissingAndEmptyGames(string path, string status)
    {
        string response = new RequestHandler(new FakeData()).BuildResponse($"GET {path} HTTP/1.1");
        StringAssert.StartsWith(response, $"HTTP/1.1 {status}\r\n");
        CheckLength(response);
    }

    [TestMethod]
    public void DatabaseFailureReturnsErrorAndLaterRequestsStillWork()
    {
        var data = new FakeData { Fail = true };
        var handler = new RequestHandler(data);
        foreach (string path in new[] { "/games", "/games?gid=8" })
        {
            string response = handler.BuildResponse($"GET {path} HTTP/1.1");
            StringAssert.StartsWith(response, "HTTP/1.1 503 Service Unavailable\r\n");
            StringAssert.Contains(response, "Database query failed");
            CheckLength(response);
        }
        data.Fail = false;
        StringAssert.StartsWith(handler.BuildResponse("GET /games HTTP/1.1"), "HTTP/1.1 200 OK\r\n");
    }

    [TestMethod]
    public async Task SocketWaitsForBlankLineAndSendsExactBytes()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port, deadline.Token);
            using var accepted = await listener.AcceptTcpClientAsync(deadline.Token);
            var handler = new RequestHandler(new FakeData());
            using var connection = new NetworkConnection(accepted);
            Task server = Task.Run(() => handler.Handle(connection));
            using var stream = client.GetStream();
            await stream.WriteAsync(Encoding.UTF8.GetBytes("GET / HTTP/1.1\r\nHost: localhost\r\n"), deadline.Token);
            using var output = new MemoryStream();
            Task read = stream.CopyToAsync(output, deadline.Token);
            await Task.Delay(150, deadline.Token);
            Assert.IsFalse(read.IsCompleted);
            Assert.AreEqual(0L, output.Length);
            await stream.WriteAsync(Encoding.UTF8.GetBytes("\r\n"), deadline.Token);
            await read;
            await server.WaitAsync(deadline.Token);
            byte[] expected = Encoding.UTF8.GetBytes(handler.BuildResponse("GET / HTTP/1.1"));
            CollectionAssert.AreEqual(expected, output.ToArray());
        }
        finally { listener.Stop(); }
    }

    [TestMethod]
    public async Task IncompleteRequestTimesOut()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port, deadline.Token);
            using var accepted = await listener.AcceptTcpClientAsync(deadline.Token);
            using var connection = new NetworkConnection(accepted);
            var handler = new RequestHandler(new FakeData());
            await Task.Run(() => handler.Handle(connection, 200)).WaitAsync(deadline.Token);
            Assert.IsFalse(connection.IsConnected);
        }
        finally { listener.Stop(); }
    }
}
