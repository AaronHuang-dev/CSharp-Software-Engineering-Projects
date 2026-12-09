namespace WebServer;

public sealed record GameRow(uint ID, DateTime Start, DateTime? End);
public sealed record PlayerRow(int ID, string Name, int MaxScore, DateTime Enter, DateTime? Leave);

public interface IScoreDataSource
{
    IReadOnlyList<GameRow> Games();
    // Null means no such game; an empty list means an existing game with no players.
    IReadOnlyList<PlayerRow>? Players(uint gameId);
}
