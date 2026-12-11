using Microsoft.Data.Sqlite;
using Tetris.Core;
using Xunit;

public class ScoreHistoryTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory().FullName;
    private string Db => Path.Combine(folder, "scores.db");
    public void Dispose() => Directory.Delete(folder, true);

    [Fact]
    public void StoresEveryFinishedRoundAndRanksAfterRestart()
    {
        var history = new ScoreHistory(Db);
        foreach (long score in new long[] { 200, 0, 500, 100, 500 })
            Assert.Empty(history.Complete(Guid.NewGuid(), GameMode.Single, score).Message);
        var restarted = new ScoreHistory(Db);
        Assert.Equal(new long[] { 500, 500, 200, 100, 0 }, restarted.Query(GameMode.Single).Entries.Select(x => x.Score));
        Assert.Equal(new long[] { 500, 100, 500, 0, 200 }, restarted.Query(GameMode.Single, latest: true).Entries.Select(x => x.Score));
        Assert.Equal(2, restarted.Query(GameMode.Single, limit: 2).Entries.Count);
    }

    [Fact]
    public void DoubleSavesBothPlayersAndAiSavesOnlyHuman()
    {
        var history = new ScoreHistory(Db);
        history.Complete(Guid.NewGuid(), GameMode.Single, 900);
        history.Complete(Guid.NewGuid(), GameMode.Double, 100, 400);
        history.Complete(Guid.NewGuid(), GameMode.Ai, 200, 9999);
        var rows = history.Query(GameMode.Double).Entries;
        Assert.Equal(new long[] { 400, 100 }, rows.Select(x => x.Score));
        Assert.Equal(new int[] { 2, 1 }, rows.Select(x => x.Player));
        Assert.Equal(200, Assert.Single(history.Query(GameMode.Ai).Entries).Score);
        Assert.Equal(900, Assert.Single(history.Query(GameMode.Single).Entries).Score);
    }

    [Fact]
    public void RepeatedCompletionDoesNotDuplicateOrReplaceResults()
    {
        var id = Guid.NewGuid();
        new ScoreHistory(Db).Complete(id, GameMode.Double, 100, 200);
        var result = new ScoreHistory(Db).Complete(id, GameMode.Double, 999, 999);
        Assert.Equal(new long[] { 200, 100 }, result.Entries.Select(x => x.Score));
    }

    [Fact]
    public void InvalidDirectoryKeepsPendingScoresUntilRecovery()
    {
        var blocked = Path.Combine(folder, "blocked");
        File.WriteAllText(blocked, "file");
        var history = new ScoreHistory(Path.Combine(blocked, "scores.db"));
        var id = Guid.NewGuid();
        var failure = history.Complete(id, GameMode.Double, 100, 200);
        Assert.NotEmpty(failure.Message);
        Assert.Equal(2, failure.PendingCount);
        history.Complete(id, GameMode.Double, 900, 900);
        history.Complete(Guid.NewGuid(), GameMode.Ai, 300, 900);
        File.Delete(blocked);
        var recovered = history.Query(GameMode.Double);
        Assert.Empty(recovered.Message);
        Assert.Equal(0, recovered.PendingCount);
        Assert.Equal(new long[] { 200, 100 }, recovered.Entries.Select(x => x.Score));
        Assert.Equal(300, Assert.Single(history.Query(GameMode.Ai).Entries).Score);
    }

    [Fact]
    public void CorruptDatabaseIsNotOverwrittenAndCanRetryAfterManualRecovery()
    {
        File.WriteAllText(Db, "broken database");
        var history = new ScoreHistory(Db);
        var failed = history.Complete(Guid.NewGuid(), GameMode.Single, 300);
        Assert.NotEmpty(failed.Message);
        Assert.Equal(1, failed.PendingCount);
        Assert.Equal("broken database", File.ReadAllText(Db));
        File.Move(Db, Db + ".backup");
        Assert.Equal(300, Assert.Single(history.Query(GameMode.Single).Entries).Score);
    }

    [Fact]
    public void LockedDatabaseQueuesWholeDuelAndRetriesWithoutDuplicates()
    {
        var history = new ScoreHistory(Db);
        Assert.Empty(history.Query(GameMode.Double).Message);
        using (var db = new SqliteConnection($"Data Source={Db};Pooling=False"))
        {
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "BEGIN EXCLUSIVE";
            cmd.ExecuteNonQuery();
            var failed = history.Complete(Guid.NewGuid(), GameMode.Double, 300, 400);
            Assert.NotEmpty(failed.Message);
            Assert.Equal(2, failed.PendingCount);
            cmd.CommandText = "ROLLBACK";
            cmd.ExecuteNonQuery();
        }
        Assert.Equal(2, history.Query(GameMode.Double).Entries.Count);
        Assert.Equal(2, new ScoreHistory(Db).Query(GameMode.Double).Entries.Count);
    }

    [Fact]
    public void ConcurrentRoundsAllPersist()
    {
        Parallel.For(0, 25, i => Assert.Empty(new ScoreHistory(Db).Complete(Guid.NewGuid(), GameMode.Single, i).Message));
        Assert.Equal(25, new ScoreHistory(Db).Query(GameMode.Single, limit: 100).Entries.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConcurrentReadersAndWritersPreserveAllScores(bool sharedInstance)
    {
        var shared = new ScoreHistory(Db);
        Parallel.For(0, 100, new ParallelOptions { MaxDegreeOfParallelism = 16 }, i =>
        {
            var history = sharedInstance ? shared : new ScoreHistory(Db);
            Assert.Empty(history.Query(GameMode.Single).Message);
            var result = history.Complete(Guid.NewGuid(), GameMode.Single, i);
            Assert.Empty(result.Message);
            Assert.Equal(0, result.PendingCount);
        });
        var scores = new ScoreHistory(Db).Query(GameMode.Single, limit: 100).Entries;
        Assert.Equal(Enumerable.Range(0, 100).Reverse().Select(i => (long)i), scores.Select(x => x.Score));
    }

    [Fact]
    public void RejectsInvalidInput()
    {
        var history = new ScoreHistory(Db);
        Assert.Throws<ArgumentOutOfRangeException>(() => history.Query((GameMode)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => history.Query(GameMode.Single, limit: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => history.Complete(Guid.NewGuid(), GameMode.Single, -1));
    }
}
