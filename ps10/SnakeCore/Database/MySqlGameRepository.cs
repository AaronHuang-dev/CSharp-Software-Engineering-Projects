using MySql.Data.MySqlClient;

namespace SnakeCore.Database;

/// <summary>Executes parameterized SQL using the course database schema.</summary>
public sealed class MySqlGameRepository : IGameRepository
{
    private static MySqlConnection Open()
    {
        var connection = new MySqlConnection(DatabaseSettings.ConnectionString);
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static MySqlCommand Command(MySqlConnection connection, string sql,
        params (string Name, object Value)[] parameters)
    {
        var command = new MySqlCommand(sql, connection);
        foreach (var parameter in parameters)
            command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        return command;
    }

    private static void Execute(string sql, params (string Name, object Value)[] parameters)
    {
        using var connection = Open();
        using var command = Command(connection, sql, parameters);
        command.ExecuteNonQuery();
    }

    /// <inheritdoc/>
    public uint StartGame(DateTime startTime)
    {
        using var connection = Open();
        using var command = Command(connection,
            "INSERT INTO `Games` (`StartTime`) VALUES (@start)", ("@start", startTime));
        command.ExecuteNonQuery();
        return checked((uint)command.LastInsertedId);
    }

    /// <inheritdoc/>
    public void AddPlayer(uint gameId, int playerId, string name, int maxScore, DateTime enterTime) =>
        Execute("INSERT INTO `Players` (`GameID`, `ID`, `Name`, `MaxScore`, `EnterTime`) VALUES (@game, @id, @name, @score, @time)",
            ("@game", gameId), ("@id", playerId), ("@name", name), ("@score", maxScore), ("@time", enterTime));

    /// <inheritdoc/>
    public void UpdateMaxScore(uint gameId, int playerId, int maxScore) =>
        Execute("UPDATE `Players` SET `MaxScore` = GREATEST(`MaxScore`, @score) WHERE `GameID` = @game AND `ID` = @id",
            ("@game", gameId), ("@id", playerId), ("@score", maxScore));

    /// <inheritdoc/>
    public void LeavePlayer(uint gameId, int playerId, DateTime leaveTime) =>
        Execute("UPDATE `Players` SET `LeaveTime` = @time WHERE `GameID` = @game AND `ID` = @id AND `LeaveTime` IS NULL",
            ("@game", gameId), ("@id", playerId), ("@time", leaveTime));

    /// <inheritdoc/>
    public void EndGame(uint gameId, DateTime endTime)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var game = Command(connection,
            "UPDATE `Games` SET `EndTime` = @time WHERE `ID` = @game AND `EndTime` IS NULL",
            ("@game", gameId), ("@time", endTime));
        game.Transaction = transaction;
        game.ExecuteNonQuery();
        using var players = Command(connection,
            "UPDATE `Players` SET `LeaveTime` = @time WHERE `GameID` = @game AND `LeaveTime` IS NULL",
            ("@game", gameId), ("@time", endTime));
        players.Transaction = transaction;
        players.ExecuteNonQuery();
        transaction.Commit();
    }
}
