using Tetris.Core;
using Xunit;

public class RecordTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory().FullName;
    private string PathName => Path.Combine(folder,"best.xml");
    public void Dispose() => Directory.Delete(folder,true);

    [Fact] public void MissingFileStartsAtZeroAndBestSurvivesRestart()
    {
        var records = new Records(PathName);
        Assert.Equal(0,records.Update(0).Score);
        records.Update(200);
        Assert.Equal(200,new Records(PathName).Update(100).Score);
    }
    [Fact] public void DamagedFileAllowsPlayAndNextSaveRepairsIt()
    {
        File.WriteAllText(PathName,"<broken");
        var records = new Records(PathName);
        Assert.NotEmpty(records.Update(0).Message);
        records.Update(100);
        Assert.Equal((100L,""),new Records(PathName).Update(0));
    }
    [Fact] public void LockedFileKeepsPendingHighScore()
    {
        var records = new Records(PathName);
        records.Update(100);
        using (File.Open(PathName,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
            Assert.NotEmpty(records.Update(200).Message);
        records.Update(0);
        Assert.Equal(200,new Records(PathName).Update(0).Score);
    }
    [Fact] public void UnwritableDestinationPreservesSessionScore()
    {
        var records = new Records(folder);
        var result = records.Update(100);
        Assert.Equal(100,result.Score);
        Assert.NotEmpty(result.Message);
    }
}
