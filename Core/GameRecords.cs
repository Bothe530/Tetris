namespace Tetris.Core;

public enum GameMode { Single, Double, Ai }

public sealed class GameRecords
{
    private readonly Records single;
    private readonly Records doubles;
    private readonly Records ai;

    public GameRecords(string directory)
    {
        single = new Records(Path.Combine(directory, "highscore.xml"));
        doubles = new Records(Path.Combine(directory, "highscore-double.xml"));
        ai = new Records(Path.Combine(directory, "highscore-ai.xml"));
    }

    public (long Score, string Message) Update(GameMode mode, long playerScore, long opponentScore = 0)
        => mode switch
        {
            GameMode.Single => single.Update(playerScore),
            GameMode.Double => doubles.Update(Math.Max(playerScore, opponentScore)),
            GameMode.Ai => ai.Update(playerScore),
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
}
