using Microsoft.Data.Sqlite;

namespace BuggyBoy.Data;

public sealed record HighScoreEntry(int Score, string Name, string Date);

public sealed class HighScoreRepository
{
    private readonly string _connStr;

    public HighScoreRepository()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "BuggyBoy");
        Directory.CreateDirectory(dir);

        string dbPath = Path.Combine(dir, "scores.db");
        _connStr = $"Data Source={dbPath}";
        InitDb();
    }

    private void InitDb()
    {
        using var conn = Open();
        Exec(conn, @"CREATE TABLE IF NOT EXISTS HighScores (
            Id    INTEGER PRIMARY KEY AUTOINCREMENT,
            Score INTEGER NOT NULL,
            Name  TEXT    NOT NULL DEFAULT '---',
            Date  TEXT    NOT NULL
        )");

        // Migrazione: colonna Name
        using var chk = conn.CreateCommand();
        chk.CommandText = "SELECT COUNT(*) FROM pragma_table_info('HighScores') WHERE name='Name'";
        if ((long)(chk.ExecuteScalar() ?? 0L) == 0)
            Exec(conn, "ALTER TABLE HighScores ADD COLUMN Name TEXT NOT NULL DEFAULT '---'");

        // Migrazione: colonna Level
        chk.CommandText = "SELECT COUNT(*) FROM pragma_table_info('HighScores') WHERE name='Level'";
        if ((long)(chk.ExecuteScalar() ?? 0L) == 0)
            Exec(conn, "ALTER TABLE HighScores ADD COLUMN Level INTEGER NOT NULL DEFAULT 1");
    }

    public bool IsTopScore(int score, int level)
    {
        using var conn = Open();
        using var cmd  = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM HighScores WHERE Level=$l";
        cmd.Parameters.AddWithValue("$l", level);
        long total = (long)(cmd.ExecuteScalar() ?? 0L);
        if (total < 10) return true;

        cmd.CommandText = "SELECT MIN(Score) FROM (SELECT Score FROM HighScores WHERE Level=$l ORDER BY Score DESC LIMIT 10)";
        object? raw = cmd.ExecuteScalar();
        if (raw is null or DBNull) return true;
        return score > Convert.ToInt32(raw);
    }

    public void Save(int score, string name, int level)
    {
        using var conn = Open();
        using var cmd  = conn.CreateCommand();
        cmd.CommandText =
            "INSERT INTO HighScores (Score, Name, Date, Level) VALUES ($s, $n, $d, $l)";
        cmd.Parameters.AddWithValue("$s", score);
        cmd.Parameters.AddWithValue("$n", name.Length > 3 ? name[..3] : name.PadRight(3));
        cmd.Parameters.AddWithValue("$d", DateTime.Now.ToString("dd/MM/yyyy"));
        cmd.Parameters.AddWithValue("$l", level);
        cmd.ExecuteNonQuery();

        // Mantiene solo i 10 migliori per livello
        using var del = conn.CreateCommand();
        del.CommandText = @"DELETE FROM HighScores
                            WHERE Level=$l AND Id NOT IN (
                                SELECT Id FROM HighScores WHERE Level=$l ORDER BY Score DESC LIMIT 10
                            )";
        del.Parameters.AddWithValue("$l", level);
        del.ExecuteNonQuery();
    }

    public IReadOnlyList<HighScoreEntry> GetTop(int level, int n = 10)
    {
        using var conn = Open();
        using var cmd  = conn.CreateCommand();
        cmd.CommandText =
            "SELECT Score, Name, Date FROM HighScores WHERE Level=$l ORDER BY Score DESC LIMIT $n";
        cmd.Parameters.AddWithValue("$l", level);
        cmd.Parameters.AddWithValue("$n", n);

        var list = new List<HighScoreEntry>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            string raw  = r.GetString(2);
            string date = raw.Length >= 10 ? raw[..10] : raw;
            list.Add(new HighScoreEntry(r.GetInt32(0), r.GetString(1), date));
        }
        return list;
    }

    public void Reset()
    {
        using var conn = Open();
        Exec(conn, "DELETE FROM HighScores");
    }

    private SqliteConnection Open()
    {
        var conn = new SqliteConnection(_connStr);
        conn.Open();
        return conn;
    }

    private static void Exec(SqliteConnection conn, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }
}
