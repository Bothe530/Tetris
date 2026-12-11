using System.Xml.Linq;
using Tetris.Core;
using Xunit;

public class GameRecordTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory().FullName;
    public void Dispose() => Directory.Delete(folder, true);

    [Fact]
    public void ModesPersistIndependentlyAcrossRestart()
    {
        var records = new GameRecords(folder);
        records.Update(GameMode.Single, 200);
        records.Update(GameMode.Double, 100, 400);
        records.Update(GameMode.Ai, 300, 9999);

        var restarted = new GameRecords(folder);
        Assert.Equal(200L, restarted.Update(GameMode.Single, 0).Score);
        Assert.Equal(400L, restarted.Update(GameMode.Double, 0).Score);
        Assert.Equal(300L, restarted.Update(GameMode.Ai, 0).Score);
        Assert.Equal("200", XElement.Load(Path.Combine(folder, "highscore.xml")).Value);
        Assert.Equal("400", XElement.Load(Path.Combine(folder, "highscore-double.xml")).Value);
        Assert.Equal("300", XElement.Load(Path.Combine(folder, "highscore-ai.xml")).Value);
    }

    [Fact]
    public void ExistingRecordIsPreservedOnlyForSingleMode()
    {
        new Records(Path.Combine(folder, "highscore.xml")).Update(800);
        var records = new GameRecords(folder);
        Assert.Equal(800L, records.Update(GameMode.Single, 0).Score);
        Assert.Equal(0L, records.Update(GameMode.Double, 0).Score);
        Assert.Equal(0L, records.Update(GameMode.Ai, 0).Score);
    }

    [Fact]
    public void DoubleModeAcceptsEitherPlayerWithoutLoweringRecord()
    {
        var records = new GameRecords(folder);
        Assert.Equal(400L, records.Update(GameMode.Double, 100, 400).Score);
        Assert.Equal(600L, records.Update(GameMode.Double, 600, 200).Score);
        Assert.Equal(600L, records.Update(GameMode.Double, 0, 0).Score);
        Assert.Equal(600L, new GameRecords(folder).Update(GameMode.Double, 0).Score);
    }

    [Fact]
    public void AiScoreNeverBecomesHumanRecord()
    {
        var records = new GameRecords(folder);
        Assert.Equal(0L, records.Update(GameMode.Ai, 0, 9000).Score);
        Assert.Equal(200L, records.Update(GameMode.Ai, 200, 9000).Score);
        Assert.Equal(200L, records.Update(GameMode.Ai, 100, 20000).Score);
        Assert.Equal(200L, new GameRecords(folder).Update(GameMode.Ai, 0).Score);
    }

    [Fact]
    public void DamagedModeDoesNotAffectOtherRecordsAndCanRecover()
    {
        var records = new GameRecords(folder);
        records.Update(GameMode.Single, 200);
        records.Update(GameMode.Ai, 300);
        File.WriteAllText(Path.Combine(folder, "highscore-double.xml"), "<broken");
        var restarted = new GameRecords(folder);
        Assert.NotEmpty(restarted.Update(GameMode.Double, 0).Message);
        Assert.Equal(200L, restarted.Update(GameMode.Single, 0).Score);
        Assert.Equal(300L, restarted.Update(GameMode.Ai, 0).Score);
        restarted.Update(GameMode.Double, 100, 400);
        Assert.Equal((400L, ""), new GameRecords(folder).Update(GameMode.Double, 0));
    }

    [Fact]
    public void WriteFailureRetainsRecordAndRetriesAfterRecovery()
    {
        var blocked = Path.Combine(folder, "blocked");
        File.WriteAllText(blocked, "not a directory");
        var records = new GameRecords(blocked);
        var result = records.Update(GameMode.Ai, 500, 9000);
        Assert.Equal(500L, result.Score);
        Assert.NotEmpty(result.Message);
        File.Delete(blocked);
        Assert.Equal((500L, ""), records.Update(GameMode.Ai, 0));
        Assert.Equal(500L, new GameRecords(blocked).Update(GameMode.Ai, 0).Score);
    }
}
