using Microsoft.Data.Sqlite;
using System.Diagnostics;
using System.Globalization;

namespace Tetris.Core;

public sealed record ScoreEntry(string RoundId, GameMode Mode, int Player, long Score, DateTimeOffset FinishedAt);
public sealed record HistoryResult(IReadOnlyList<ScoreEntry> Entries, string Message, int PendingCount);

public sealed class ScoreHistory(string path)
{
    // All instances in this process share the gate, including schema creation and reads.
    private static readonly object gate = new();
    private readonly Dictionary<string, ScoreEntry[]> pending = new();

    public HistoryResult Complete(Guid roundId, GameMode mode, long playerScore, long opponentScore = 0)
    {
        Validate(mode);
        if (playerScore < 0 || opponentScore < 0) throw new ArgumentOutOfRangeException(nameof(playerScore));
        lock (gate)
        {
            var id = roundId.ToString("N");
            var now = DateTimeOffset.UtcNow;
            pending.TryAdd(id, mode == GameMode.Double
                ? [new(id, mode, 1, playerScore, now), new(id, mode, 2, opponentScore, now)]
                : [new(id, mode, 1, playerScore, now)]);
            return Query(mode);
        }
    }

    public HistoryResult Query(GameMode mode, bool latest = false, int limit = 20)
    {
        Validate(mode);
        if (limit is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(limit));
        lock (gate)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
                using var db = new SqliteConnection(new SqliteConnectionStringBuilder
                {
                    DataSource = path, Pooling = false, DefaultTimeout = 1
                }.ToString());
                db.Open();
                using (var schema = db.CreateCommand())
                {
                    schema.CommandText = """
                        CREATE TABLE IF NOT EXISTS Scores (
                            RoundId TEXT NOT NULL, Mode INTEGER NOT NULL CHECK(Mode BETWEEN 0 AND 2),
                            Player INTEGER NOT NULL CHECK(Player IN (1,2)), Score INTEGER NOT NULL CHECK(Score >= 0),
                            FinishedAt TEXT NOT NULL, PRIMARY KEY(RoundId, Player));
                        CREATE INDEX IF NOT EXISTS IX_Scores_Rank ON Scores(Mode, Score DESC, FinishedAt, RoundId, Player);
                        CREATE INDEX IF NOT EXISTS IX_Scores_Time ON Scores(Mode, FinishedAt DESC);
                        """;
                    schema.ExecuteNonQuery();
                }
                if (pending.Count > 0)
                {
                    using var tx = db.BeginTransaction();
                    foreach (var entry in pending.Values.SelectMany(x => x))
                    {
                        using var insert = db.CreateCommand();
                        insert.Transaction = tx;
                        insert.CommandText = """
                            INSERT INTO Scores(RoundId,Mode,Player,Score,FinishedAt) VALUES($id,$mode,$player,$score,$time)
                            ON CONFLICT(RoundId,Player) DO NOTHING;
                            """;
                        insert.Parameters.AddWithValue("$id", entry.RoundId);
                        insert.Parameters.AddWithValue("$mode", (int)entry.Mode);
                        insert.Parameters.AddWithValue("$player", entry.Player);
                        insert.Parameters.AddWithValue("$score", entry.Score);
                        insert.Parameters.AddWithValue("$time", entry.FinishedAt.ToString("O", CultureInfo.InvariantCulture));
                        insert.ExecuteNonQuery();
                    }
                    tx.Commit();
                    pending.Clear();
                }
                using var query = db.CreateCommand();
                var order = latest ? "FinishedAt DESC, RoundId, Player" : "Score DESC, FinishedAt, RoundId, Player";
                query.CommandText = $"SELECT RoundId,Mode,Player,Score,FinishedAt FROM Scores WHERE Mode=$mode ORDER BY {order} LIMIT $limit";
                query.Parameters.AddWithValue("$mode", (int)mode);
                query.Parameters.AddWithValue("$limit", limit);
                using var reader = query.ExecuteReader();
                var rows = new List<ScoreEntry>();
                while (reader.Read()) rows.Add(new(reader.GetString(0), (GameMode)reader.GetInt32(1), reader.GetInt32(2),
                    reader.GetInt64(3), DateTimeOffset.Parse(reader.GetString(4), CultureInfo.InvariantCulture)));
                return new(rows, "", 0);
            }
            catch (Exception e) when (e is SqliteException or IOException or UnauthorizedAccessException or FormatException)
            {
                Trace.TraceError("Score database: {0}", e);
                var count = pending.Values.Sum(x => x.Length);
                return new(Array.Empty<ScoreEntry>(),
                    "暂时无法访问成绩数据库，游戏可继续。请恢复文件权限或解除占用后点击刷新重试。" +
                    (count > 0 ? $" 有 {count} 条成绩尚未保存；关闭程序将丢失这些成绩。" : ""), count);
            }
        }
    }

    private static void Validate(GameMode mode)
    {
        if (!Enum.IsDefined(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
    }
}
