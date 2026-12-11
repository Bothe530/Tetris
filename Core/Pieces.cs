namespace Tetris.Core;

public enum Shape { I, O, T, S, Z, J, L }

public interface IPieceSource
{
    Shape Next();
    IPieceSource Copy();
}

// Store the generator state explicitly so a copied game has the same future pieces.
public sealed class RandomPieces : IPieceSource
{
    private static readonly Shape[] AllShapes = [Shape.I, Shape.O, Shape.T, Shape.S, Shape.Z, Shape.J, Shape.L];
    private uint state;
    private Shape[] bag;
    private int index;

    public RandomPieces(uint seed)
    {
        state = seed == 0 ? 1 : seed;
        bag = AllShapes;
        index = bag.Length;
    }
    private RandomPieces(uint state, Shape[] bag, int index)
    {
        this.state = state;
        this.bag = bag;
        this.index = index;
    }

    public Shape Next()
    {
        if (index >= bag.Length)
        {
            bag = (Shape[])AllShapes.Clone();
            for (int i = bag.Length - 1; i > 0; i--)
            {
                int j = (int)(Step() % (uint)(i + 1));
                (bag[i], bag[j]) = (bag[j], bag[i]);
            }
            index = 0;
        }
        return bag[index++];
    }

    public IPieceSource Copy() => new RandomPieces(state, (Shape[])bag.Clone(), index);

    private uint Step()
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return state;
    }
}

public interface IScoreRule
{
    int Points(int rows);
}
public sealed class StandardScore : IScoreRule
{
    public int Points(int rows) => rows switch
    {
        0 => 0,
        1 => 100,
        2 => 300,
        3 => 500,
        4 => 800,
        _ => throw new ArgumentOutOfRangeException(nameof(rows))
    };
}

public readonly record struct Piece(Shape Shape, int X, int Y, int Rotation = 0)
{
    private static readonly string[][] Patterns = [
        ["....","IIII","....","...."], ["OO","OO"], [".T.","TTT","..."],
        [".SS","SS.","..."], ["ZZ.",".ZZ","..."], ["J..","JJJ","..."], ["..L","LLL","..."]
    ];
    public IEnumerable<(int X, int Y)> Cells()
    {
        var pattern = Patterns[(int)Shape];
        for (int row = 0; row < pattern.Length; row++)
        for (int col = 0; col < pattern.Length; col++)
        {
            if (pattern[row][col] == '.') continue;
            int x = col, y = row;
            for (int turn = 0; turn < Rotation; turn++)
                (x, y) = (pattern.Length - 1 - y, x);
            yield return (X + x, Y + y);
        }
    }
}
