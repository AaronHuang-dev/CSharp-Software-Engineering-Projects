using MySql.Data.MySqlClient;
using SnakeCore.Database;

namespace WebServer;

public sealed class ScoreRepository : IScoreDataSource
{
    public IReadOnlyList<GameRow> Games()
    {
        using var connection = new MySqlConnection(DatabaseSettings.ConnectionString);
        connection.Open();
        using var command = new MySqlCommand("SELECT `ID`, `StartTime`, `EndTime` FROM `Games` ORDER BY `ID` DESC", connection);
        using var reader = command.ExecuteReader();
        var rows = new List<GameRow>();
        while (reader.Read())
            rows.Add(new(reader.GetUInt32(0), reader.GetDateTime(1), reader.IsDBNull(2) ? null : reader.GetDateTime(2)));
        return rows;
    }

    public IReadOnlyList<PlayerRow>? Players(uint gameId)
    {
        using var connection = new MySqlConnection(DatabaseSettings.ConnectionString);
        connection.Open();
        using var exists = new MySqlCommand("SELECT `ID` FROM `Games` WHERE `ID` = @game", connection);
        exists.Parameters.AddWithValue("@game", gameId);
        if (exists.ExecuteScalar() is null) return null;
        using var command = new MySqlCommand("SELECT `ID`, `Name`, `MaxScore`, `EnterTime`, `LeaveTime` FROM `Players` WHERE `GameID` = @game ORDER BY `ID`", connection);
        command.Parameters.AddWithValue("@game", gameId);
        using var reader = command.ExecuteReader();
        var rows = new List<PlayerRow>();
        while (reader.Read())
            rows.Add(new(reader.GetInt32(0), reader.GetString(1), reader.GetInt32(2), reader.GetDateTime(3), reader.IsDBNull(4) ? null : reader.GetDateTime(4)));
        return rows;
    }
}
