namespace Tetris.Core;

/// <summary>
/// 俄罗斯方块 AI：启发式评估 + 下一方块前瞻搜索。
/// 对当前方块枚举「所有旋转 × 所有列」的落点，用启发式评分，
/// 再对每个落点前瞻下一个方块的局部最优，取综合分最高的落点。
/// </summary>
public static class AiSolver
{
    // —— 启发式权重（可调）——
    public const double LineWeight = 100.0;      // 每消一行奖励
    public const double HoleWeight = -60.0;      // 每个空洞（上方有方块的空格）惩罚
    public const double BumpWeight = -15.0;      // 凹凸度（相邻列高度差之和）惩罚
    public const double HeightWeight = -8.0;     // 总堆叠高度惩罚
    public const double MaxHeightWeight = -15.0; // 最高列惩罚，避免堆到顶
    public const double TransWeight = -8.0;      // 行转变（同行内空↔实切换）惩罚
    public const double LookaheadWeight = 1.0;   // 下一方块前瞻的权重（0~1，越大越重未来）

    // 从 Game 中抽取已锁定方块的棋盘（true=已占用）
    public static bool[,] BoardOf(Game game)
    {
        var b = new bool[Game.Height, Game.Width];
        for (int y = 0; y < Game.Height; y++)
            for (int x = 0; x < Game.Width; x++)
                b[y, x] = game.Cell(x, y).HasValue;
        return b;
    }

    public static (int Rotation, int X) BestMove(Game game)
        => BestMove(BoardOf(game), game.Active.Shape, game.Next);

    public static (int Rotation, int X) BestMove(bool[,] board, Shape shape, Shape? next)
    {
        int bestRotation = 0, bestX = 0;
        double best = double.NegativeInfinity;

        foreach (var (rotation, x, b1, cleared) in Placements(board, shape))
        {
            double score = Score(b1, cleared);
            if (next is Shape n)
            {
                double future = double.NegativeInfinity;
                foreach (var (_, _, b2, cleared2) in Placements(b1, n))
                    future = Math.Max(future, Score(b2, cleared2));
                score += LookaheadWeight * future;
            }
            if (score > best)
            {
                best = score;
                bestRotation = rotation;
                bestX = x;
            }
        }
        return (bestRotation, bestX);
    }

    // 枚举某方块的所有落点（旋转 × 列），产出落点后的棋盘与消行数
    private static IEnumerable<(int Rotation, int X, bool[,] Board, int Cleared)>
        Placements(bool[,] board, Shape shape)
    {
        for (int r = 0; r < 4; r++)
        {
            var offsets = Offsets(shape, r);
            for (int x = 0; x < Game.Width; x++)
            {
                int ty = DropY(board, offsets, x);
                if (ty < 0) continue; // 该列从顶部就放不下，跳过
                yield return (r, x, Place(board, offsets, x, ty, out int cleared), cleared);
            }
        }
    }

    // 方块在指定旋转下，相对 (0,0) 的各占位格偏移
    private static (int X, int Y)[] Offsets(Shape shape, int rotation)
        => new Piece(shape, 0, 0, rotation).Cells().Select(c => (c.X, c.Y)).ToArray();

    // 从顶部逐行下落到不能继续，返回最终顶行 y；连顶部都放不下返回 -1
    private static int DropY(bool[,] board, (int X, int Y)[] offsets, int x)
    {
        int ty = -1;
        while (CanPlace(board, offsets, x, ty + 1)) ty++;
        return ty;
    }

    private static bool CanPlace(bool[,] board, (int X, int Y)[] offsets, int x, int ty)
    {
        foreach (var (ox, oy) in offsets)
        {
            int cx = x + ox, cy = ty + oy;
            if (cx < 0 || cx >= Game.Width || cy >= Game.Height) return false;
            if (board[cy, cx]) return false;
        }
        return true;
    }

    // 把方块锁入 (x, ty) 并消除满行，返回新棋盘
    private static bool[,] Place(bool[,] board, (int X, int Y)[] offsets, int x, int ty, out int cleared)
    {
        var nb = (bool[,])board.Clone();
        foreach (var (ox, oy) in offsets) nb[ty + oy, x + ox] = true;

        var rows = new List<int>();
        for (int y = 0; y < Game.Height; y++)
        {
            bool full = true;
            for (int xx = 0; xx < Game.Width; xx++)
                if (!nb[y, xx]) { full = false; break; }
            if (full) rows.Add(y);
        }

        if (rows.Count > 0)
        {
            int dest = Game.Height - 1;
            for (int y = Game.Height - 1; y >= 0; y--)
            {
                if (rows.Contains(y)) continue;
                for (int xx = 0; xx < Game.Width; xx++) nb[dest, xx] = nb[y, xx];
                dest--;
            }
            for (int y = 0; y <= dest; y++)
                for (int xx = 0; xx < Game.Width; xx++) nb[y, xx] = false;
        }

        cleared = rows.Count;
        return nb;
    }

    // 启发式评分：消行越多越好，堆越高/空洞/凹凸/行转变越多越差
    public static double Score(bool[,] board, int cleared)
    {
        var heights = ColumnHeights(board);
        int agg = heights.Sum();
        int holes = CountHoles(board);
        int bump = 0, max = 0;
        for (int x = 0; x < Game.Width; x++)
        {
            max = Math.Max(max, heights[x]);
            if (x < Game.Width - 1) bump += Math.Abs(heights[x] - heights[x + 1]);
        }
        int trans = RowTransitions(board);
        return cleared * LineWeight
             + agg * HeightWeight
             + holes * HoleWeight
             + bump * BumpWeight
             + max * MaxHeightWeight
             + trans * TransWeight;
    }

    // 每列堆叠高度（自底部到最高方块的行数）
    private static int[] ColumnHeights(bool[,] board)
    {
        var h = new int[Game.Width];
        for (int x = 0; x < Game.Width; x++)
        {
            int y = 0;
            while (y < Game.Height && !board[y, x]) y++;
            h[x] = Game.Height - y;
        }
        return h;
    }

    // 空洞：空格上方（同一列更高处）存在方块
    private static int CountHoles(bool[,] board)
    {
        int holes = 0;
        for (int x = 0; x < Game.Width; x++)
        {
            bool seen = false;
            for (int y = 0; y < Game.Height; y++)
            {
                if (board[y, x]) seen = true;
                else if (seen) holes++;
            }
        }
        return holes;
    }

    // 行转变：同一行内相邻格空↔实的切换次数，衡量表面是否平整
    private static int RowTransitions(bool[,] board)
    {
        int trans = 0;
        for (int y = 0; y < Game.Height; y++)
            for (int x = 0; x < Game.Width - 1; x++)
                if (board[y, x] != board[y, x + 1]) trans++;
        return trans;
    }
}
