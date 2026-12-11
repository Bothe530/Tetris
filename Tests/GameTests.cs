using Tetris.Core;
using Xunit;

public class GameTests
{
    private sealed class Fixed(Shape shape) : IPieceSource
    {
        public Shape Next() => shape;
        public IPieceSource Copy() => new Fixed(shape);
    }
    private static Game Start(Shape shape = Shape.O) => new(new Fixed(shape), new StandardScore());
    private static void FillPair(Game game)
    {
        for (int x = 0; x < Game.Width; x += 2)
        {
            int distance = Math.Abs(game.Active.X - x);
            for (int step = 0; step < distance; step++)
                game.Apply(game.Active.X < x ? Move.Right : Move.Left);
            Assert.Equal(x, game.Active.X);
            game.Apply(Move.Drop);
        }
        game.ClearLines();
    }

    [Fact] public void CannotMoveThroughWall()
    {
        var game = Start();
        for (int i = 0; i < 20; i++) game.Apply(Move.Left);
        Assert.Equal(0, game.Active.X);
    }
    [Fact] public void FourTurnsRestoreShape()
    {
        var game = Start(Shape.T);
        var original = game.Active.Cells().ToHashSet();
        game.Apply(Move.Rotate);
        Assert.False(original.SetEquals(game.Active.Cells()));
        for (int i = 0; i < 3; i++) game.Apply(Move.Rotate);
        Assert.True(original.SetEquals(game.Active.Cells()));
    }
    [Fact] public void RotationCannotCrossFloor()
    {
        var game = Start(Shape.I);
        for (int i = 0; i < 14; i++) game.Apply(Move.Down);
        var before = game.Active;
        game.Apply(Move.Rotate);
        Assert.Equal(before, game.Active);
    }
    [Fact] public void DropStacksOnOccupiedCells()
    {
        var game = Start();
        game.Apply(Move.Drop);
        game.Apply(Move.Drop);
        Assert.Equal(Shape.O, game.Cell(5,12));
        Assert.Null(game.Cell(5,11));
    }
    [Fact] public void TwoCompleteRowsClearTogether()
    {
        var game = Start();
        FillPair(game);
        Assert.Equal(2, game.Lines);
        Assert.Equal(300, game.Score);
        for (int y = 0; y < Game.Height; y++)
        for (int x = 0; x < Game.Width; x++) Assert.Null(game.Cell(x,y));
    }
    [Fact] public void RowsAboveClearedPairMoveDownIntact()
    {
        var game = Start();
        for (int i = 0; i < Game.Width; i++) game.Apply(Move.Left);
        game.Apply(Move.Drop);
        FillPair(game);
        Assert.Equal(2, game.Lines);
        for (int y = 0; y < Game.Height; y++)
        for (int x = 0; x < Game.Width; x++)
            Assert.Equal(x < 2 && y >= 14 ? Shape.O : (Shape?)null, game.Cell(x,y));
    }
    [Fact] public void TenLinesIncreaseSpeed()
    {
        var game = Start();
        int initial = game.IntervalMs;
        for (int i = 0; i < 5; i++) FillPair(game);
        Assert.Equal(2, game.Level);
        Assert.True(game.IntervalMs < initial);
    }
    [Fact] public void ScoringUsesLevelBeforeClearAndSettlesOnlyOnce()
    {
        var game = Start();
        for (int i = 0; i < 5; i++) FillPair(game);
        Assert.Equal(10, game.Lines);
        Assert.Equal(2, game.Level);
        Assert.Equal(1500, game.Score);
        FillPair(game);
        Assert.Equal(2100, game.Score);
        game.ClearLines();
        Assert.Equal(2100, game.Score);
        var copy = game.Copy();
        FillPair(copy);
        Assert.Equal(2700, copy.Score);
        Assert.Equal(2100, game.Score);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 100)]
    [InlineData(2, 300)]
    [InlineData(3, 500)]
    [InlineData(4, 800)]
    public void StandardScoreRewardsMultipleRows(int rows, int expected)
        => Assert.Equal(expected, new StandardScore().Points(rows));

    [Fact] public void PauseFreezesGravityAndInput()
    {
        var game = Start();
        var before = game.Active;
        game.Apply(Move.Pause);
        foreach (var move in new[]{ Move.Down,Move.Rotate,Move.Left,Move.Drop }) game.Apply(move);
        Assert.Equal(before, game.Active);
        game.Apply(Move.Pause);
        game.Apply(Move.Down);
        Assert.Equal(before.Y + 1, game.Active.Y);
    }
    [Fact] public void BlockedSpawnEndsGame()
    {
        var game = Start();
        for (int i = 0; i < 8; i++) game.Apply(Move.Drop);
        Assert.Equal(Phase.Over, game.Phase);
        game.Apply(Move.Pause);
        Assert.Equal(Phase.Over, game.Phase);
    }
    [Fact] public void CopyOwnsBoardAndGenerator()
    {
        var game = new Game(new RandomPieces(42), new StandardScore());
        var copy = game.Copy();
        copy.Apply(Move.Drop);
        Assert.All(Enumerable.Range(0,Game.Width), x => Assert.Null(game.Cell(x,15)));
        for (int i = 0; i < 3; i++)
        {
            game.Apply(Move.Drop);
            Assert.Equal(game.Active,copy.Active);
            Assert.Equal(game.Next,copy.Next);
            copy.Apply(Move.Drop);
        }
    }

    [Fact] public void FullRowsWaitForClearLines()
    {
        var game = Start();
        for (int x = 0; x < Game.Width; x += 2)
        {
            while (game.Active.X != x) game.Apply(game.Active.X < x ? Move.Right : Move.Left);
            game.Apply(Move.Drop);
        }
        Assert.True(game.IsClearing);
        Assert.Equal(2, game.ClearingRows.Count);
        Assert.Equal(0, game.Lines);
        game.ClearLines();
        Assert.False(game.IsClearing);
        Assert.Equal(2, game.Lines);
        Assert.Equal(300, game.Score);
    }

    [Fact] public void SevenBagDealsEveryShapeOncePerRound()
    {
        var source = new RandomPieces(42);
        for (int round = 0; round < 3; round++)
        {
            var seen = new HashSet<Shape>();
            for (int i = 0; i < 7; i++) seen.Add(source.Next());
            Assert.Equal(7, seen.Count);
        }
    }
}
