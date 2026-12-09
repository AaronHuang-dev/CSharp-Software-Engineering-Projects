using System.Globalization;
using System.Net;
using System.Text;

namespace WebServer;

internal static class HtmlBuilder
{
    private static string Time(DateTime? time) => time?.ToString("M/d/yyyy h:mm:ss tt", CultureInfo.InvariantCulture) ?? "";
    internal static string Home() => "<html><h3>Welcome to the Snake Games Database!</h3><a href=\"/games\">View Games</a></html>";
    internal static string Error(string message) => $"<html><h3>{WebUtility.HtmlEncode(message)}</h3><a href=\"/\">Home</a></html>";
    internal static string Games(IEnumerable<GameRow> games)
    {
        var html = new StringBuilder("<html><table border=\"1\"><thead><tr><td>ID</td><td>Start</td><td>End</td></tr></thead><tbody>");
        foreach (var game in games)
            html.Append(FormattableString.Invariant($"<tr><td><a href=\"/games?gid={game.ID}\">{game.ID}</a></td><td>{Time(game.Start)}</td><td>{Time(game.End)}</td></tr>"));
        return html.Append("</tbody></table></html>").ToString();
    }
    internal static string Players(uint gameId, IEnumerable<PlayerRow> players)
    {
        var html = new StringBuilder(FormattableString.Invariant($"<html><h3>Stats for Game {gameId}</h3><table border=\"1\"><thead><tr><td>Player ID</td><td>Player Name</td><td>Max Score</td><td>Enter Time</td><td>Leave Time</td></tr></thead><tbody>"));
        foreach (var player in players)
            html.Append(FormattableString.Invariant($"<tr><td>{player.ID}</td><td>{WebUtility.HtmlEncode(player.Name)}</td><td>{player.MaxScore}</td><td>{Time(player.Enter)}</td><td>{Time(player.Leave)}</td></tr>"));
        return html.Append("</tbody></table></html>").ToString();
    }
}
