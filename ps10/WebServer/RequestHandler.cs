using System.Globalization;
using System.Text;
using Networking;

namespace WebServer;

public sealed class RequestHandler(IScoreDataSource source)
{
    public void Handle(NetworkConnection connection, int readTimeoutMilliseconds = 5000)
    {
        using (connection)
        {
            try
            {
                connection.SetReadTimeout(readTimeoutMilliseconds);
                string request = connection.ReadLine();
                // Consume every request header through the empty line before responding.
                while (connection.ReadLine().Length != 0) { }
                connection.SendRaw(BuildResponse(request));
            }
            catch (InvalidOperationException) { /* Client disconnected or read timed out. */ }
            catch (IOException) { /* Client disconnected. */ }
        }
    }

    public string BuildResponse(string requestLine)
    {
        string[] request = requestLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        (string status, string html) response;
        if (request.Length != 3 || !request[2].StartsWith("HTTP/", StringComparison.Ordinal))
            response = ("400 Bad Request", HtmlBuilder.Error("Invalid HTTP request."));
        else if (request[0] != "GET")
            response = ("405 Method Not Allowed", HtmlBuilder.Error("Only GET is supported."));
        else
            response = Route(request[1]);

        int bytes = Encoding.UTF8.GetByteCount(response.html);
        string allow = response.status == "405 Method Not Allowed" ? "Allow: GET\r\n" : "";
        return FormattableString.Invariant($"HTTP/1.1 {response.status}\r\nConnection: close\r\nContent-Type: text/html; charset=UTF-8\r\nContent-Length: {bytes}\r\n{allow}\r\n{response.html}");
    }

    private (string, string) Route(string target)
    {
        if (target == "/") return ("200 OK", HtmlBuilder.Home());
        const string prefix = "/games?gid=";
        bool allGames = target == "/games";
        int gameId = 0;
        if (!allGames)
        {
            if (!target.StartsWith(prefix, StringComparison.Ordinal))
                return ("404 Not Found", HtmlBuilder.Error("Page not found."));
            if (!int.TryParse(target[prefix.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out gameId) || gameId <= 0)
                return ("400 Bad Request", HtmlBuilder.Error("Invalid game ID."));
        }
        try
        {
            if (allGames) return ("200 OK", HtmlBuilder.Games(source.Games()));
            var players = source.Players((uint)gameId);
            return players is null
                ? ("404 Not Found", HtmlBuilder.Error("Game not found."))
                : ("200 OK", HtmlBuilder.Players((uint)gameId, players));
        }
        catch (Exception ex)
        {
            // Do not expose potentially sensitive connection details in HTML or logs.
            Console.Error.WriteLine($"Score query failed: {ex.GetType().Name}");
            return ("503 Service Unavailable", HtmlBuilder.Error("Database query failed. Check the VPN and database settings."));
        }
    }
}
