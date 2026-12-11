namespace Tetris.Core;

public enum Phase { Playing, Paused, Over }
public enum Move { Left, Right, Rotate, Down, Drop, Pause }

public sealed class Game
{
    public const int Width = 12, Height = 16;
    private readonly Shape?[,] board;
    private readonly IPieceSource source;
    private readonly IScoreRule scoring;
    public Piece Active { get; private set; }
    public Shape Next { get; private set; }
    public Phase Phase { get; private set; }
    public long Score { get; private set; }
    public int Lines { get; private set; }
    public IReadOnlyList<int> ClearingRows { get; private set; } = Array.Empty<int>();
    public bool IsClearing => ClearingRows.Count > 0;
    public int Level => 1 + Lines / 10;
    public int IntervalMs => Math.Max(100, 700 - Math.Min(Level - 1, 10) * 60);
    public Shape? Cell(int x, int y) => board[y,x];

    public Game(IPieceSource source, IScoreRule scoring)
    {
        this.source = source;
        this.scoring = scoring;
        board = new Shape?[Height, Width];
        Next = source.Next();
        Spawn();
    }
    private Game(Game original)
    {
        board = (Shape?[,])original.board.Clone();
        source = original.source.Copy();
        scoring = original.scoring; // Score policies must be stateless.
        Active = original.Active;
        Next = original.Next;
        Phase = original.Phase;
        Score = original.Score;
        Lines = original.Lines;
        ClearingRows = original.ClearingRows.ToArray();
    }
    public Game Copy() => new(this);

    private void Spawn()
    {
        Active = new Piece(Next, (Width - (Next == Shape.O ? 2 : Next == Shape.I ? 4 : 3)) / 2, 0);
        Next = source.Next();
        if (!Fits(Active)) Phase = Phase.Over;
    }
    private bool Fits(Piece candidate) => candidate.Cells().All(p =>
        p.X >= 0 && p.X < Width && p.Y >= 0 && p.Y < Height && board[p.Y,p.X] == null);

    private bool TryPlace(Piece candidate)
    {
        if (!Fits(candidate)) return false;
        Active = candidate;
        return true;
    }
    private bool Descend() => TryPlace(Active with { Y = Active.Y + 1 });

    public void Apply(Move move)
    {
        if (IsClearing) return;
        if (Phase == Phase.Over) return;
        if (move == Move.Pause)
        {
            Phase = Phase == Phase.Playing ? Phase.Paused : Phase.Playing;
            return;
        }
        if (Phase != Phase.Playing) return;
        switch (move)
        {
            case Move.Left: TryPlace(Active with { X = Active.X - 1 }); break;
            case Move.Right: TryPlace(Active with { X = Active.X + 1 }); break;
            case Move.Rotate: TryPlace(Active with { Rotation = (Active.Rotation + 1) % 4 }); break;
            case Move.Down: if (!Descend()) Lock(); break;
            case Move.Drop:
                while (Descend()) { }
                Lock();
                break;
        }
    }
    private void Lock()
    {
        foreach (var (x,y) in Active.Cells()) board[y,x] = Active.Shape;
        ClearingRows = FullRows();
        if (IsClearing) return;
        Spawn();
    }
    public void ClearLines()
    {
        if (!IsClearing) return;
        var clear = ClearingRows.ToHashSet();
        int dest = Height - 1;
        for (int row = Height - 1; row >= 0; row--)
        {
            if (clear.Contains(row)) continue;
            for (int x = 0; x < Width; x++) board[dest,x] = board[row,x];
            dest--;
        }
        int cleared = ClearingRows.Count;
        for (int row = 0; row <= dest; row++)
        {
            for (int x = 0; x < Width; x++) 
            {
                board[row,x] = null;
            }
        }
        Score += (long)scoring.Points(cleared) * Level;
        Lines += cleared;
        ClearingRows = Array.Empty<int>();
        Spawn();
    }
    private int[] FullRows()
    {
        var rows = new List<int>();
        for (int row = 0; row < Height; row++)
        {
            bool full = true;
            for (int x = 0; x < Width; x++) full &= board[row,x].HasValue;
            if (full) rows.Add(row);
        }
        return rows.ToArray();
    }
}
