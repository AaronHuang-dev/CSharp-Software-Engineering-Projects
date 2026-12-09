namespace SnakeCore.Database;

/// <summary>Database operations executed only by the recording worker.</summary>
public interface IGameRepository
{
    /// <summary>Creates a game and returns its generated ID.</summary>
    uint StartGame(DateTime startTime);
    /// <summary>Inserts a newly observed player.</summary>
    void AddPlayer(uint gameId, int playerId, string name, int maxScore, DateTime enterTime);
    /// <summary>Records a new maximum score.</summary>
    void UpdateMaxScore(uint gameId, int playerId, int maxScore);
    /// <summary>Records a player's first departure.</summary>
    void LeavePlayer(uint gameId, int playerId, DateTime leaveTime);
    /// <summary>Ends the game and remaining player records atomically.</summary>
    void EndGame(uint gameId, DateTime endTime);
}
