using System;
using System.Collections.Generic;

namespace HamsterHoard
{
    public enum Snack { Empty, Seed, Cookie, Jelly, Walnut, SwapBox }

    public readonly struct Tile : IEquatable<Tile>
    {
        internal const int MaxLevel = 3;
        public readonly Snack Kind;
        public readonly int Level;
        internal readonly bool FacesLeft;
        public Tile(Snack kind, int level = 0) : this(kind, level, false) { }
        internal Tile(Snack kind, int level, bool facesLeft)
        { Kind = kind; Level = level; FacesLeft = facesLeft; }
        public bool CanMatch => Kind != Snack.Empty && Level < MaxLevel;
        internal bool IsCookieLauncher => Kind == Snack.Cookie && Level > 0;
        internal int CookieSide => FacesLeft ? -1 : 1;
        internal bool IsFinalChest => Kind == Snack.SwapBox && Level == MaxLevel;
        internal bool IsSlowDevice => Kind == Snack.Jelly && Level > 0;
        internal bool Stashes => Level == 0 || Kind == Snack.SwapBox;
        internal int ChestMoves => Kind != Snack.SwapBox ? 0 : Level switch
        {
            1 => 2,
            2 => 8,
            MaxLevel => 28,
            _ => 0
        };
        // Matching depends on the ingredient and level.
        public bool Equals(Tile other) => Kind == other.Kind && Level == other.Level;
        public override string ToString() => $"{Kind}:{Level}";
    }

    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int Row, Col;
        public Cell(int row, int col) { Row = row; Col = col; }
        public bool Valid => Row >= 0 && Row < HoardBoard.Rows && Col >= 0 && Col < HoardBoard.Cols;
        public int Index => Row * HoardBoard.Cols + Col;
        public static Cell FromIndex(int index) => new Cell(index / HoardBoard.Cols, index % HoardBoard.Cols);
        public bool NextTo(Cell other) => Math.Abs(Row - other.Row) + Math.Abs(Col - other.Col) == 1;
        public bool Equals(Cell other) => Row == other.Row && Col == other.Col;
    }

    public sealed class Merge
    {
        public readonly List<Cell> Cells;
        public readonly Cell Origin;
        public readonly Tile Ingredient;
        internal int BonusMoves => Math.Min(2, Cells.Count - 3);
        public Merge(List<Cell> cells, Cell origin, Tile ingredient)
        { Cells = cells; Origin = origin; Ingredient = ingredient; }
    }

    public sealed class HoardBoard
    {
        public const int Rows = 8, Cols = 8, Count = Rows * Cols;
        public static readonly Cell GuideSource = new Cell(4, 2), GuideTarget = new Cell(3, 2);
        public static readonly Cell GuideMove = new Cell(3, 3);
        readonly Tile[,] cells = new Tile[Rows, Cols];
        readonly Random random;
        internal int Seed { get; }
        internal int Draws { get; private set; }
        public HoardBoard(int seed) { Seed = seed; random = new Random(seed); }

        internal SavedTile[] Capture()
        {
            var copy = new SavedTile[Count];
            for (int i = 0; i < Count; i++) copy[i] = new SavedTile(this[Cell.FromIndex(i)]);
            return copy;
        }

        internal static HoardBoard Restore(int seed, int draws, SavedTile[] tiles)
        {
            var board = new HoardBoard(seed);
            for (int i = 0; i < draws; i++) board.random.Next(5);
            board.Draws = draws;
            for (int i = 0; i < Count; i++)
            {
                SavedTile tile = tiles[i];
                board[Cell.FromIndex(i)] = new Tile(tile.Kind, tile.Level, tile.FacesLeft);
            }
            return board;
        }

        public Tile this[Cell cell]
        {
            get => cells[cell.Row, cell.Col];
            set => cells[cell.Row, cell.Col] = value;
        }

        public void FillOpening()
        {
            Array.Clear(cells, 0, cells.Length);
            this[new Cell(3, 1)] = new Tile(Snack.Seed);
            this[GuideTarget] = new Tile(Snack.Cookie);
            this[GuideMove] = new Tile(Snack.Seed);
            this[GuideSource] = new Tile(Snack.Seed);
            Refill(true);
        }

        public bool CanSwap(Cell a, Cell b)
        {
            if (!a.Valid || !b.Valid || !a.NextTo(b)) return false;
            Tile first = this[a], second = this[b];
            return first.Kind != Snack.Empty && second.Kind != Snack.Empty &&
                !first.IsFinalChest && !second.IsFinalChest && !first.Equals(second);
        }

        public bool TrySwap(Cell a, Cell b)
        {
            if (!CanSwap(a, b)) return false;
            Tile old = this[a];
            this[a] = this[b];
            this[b] = old;
            return true;
        }

        // Join intersecting strokes before looking up ingredients or choosing a product cell.
        public List<Merge> FindMatches(Cell? target = null, Cell? source = null)
        {
            int[] components = new int[Count];
            for (int i = 0; i < Count; i++) components[i] = -1;
            Scan(components, true);
            Scan(components, false);
            var groups = new Dictionary<int, List<Cell>>();
            var ordered = new List<List<Cell>>();
            for (int i = 0; i < Count; i++)
            {
                if (components[i] < 0) continue;
                int root = Root(components, i);
                if (!groups.TryGetValue(root, out var group))
                {
                    group = new List<Cell>();
                    groups.Add(root, group);
                    ordered.Add(group);
                }
                group.Add(Cell.FromIndex(i));
            }

            var result = new List<Merge>(ordered.Count);
            foreach (var group in ordered)
            {
                Cell origin = group[0];
                if (target.HasValue && group.Contains(target.Value)) origin = target.Value;
                else if (source.HasValue && group.Contains(source.Value)) origin = source.Value;
                result.Add(new Merge(group, origin, this[origin]));
            }
            return result;
        }

        void Scan(int[] components, bool horizontal)
        {
            int lines = horizontal ? Rows : Cols;
            int length = horizontal ? Cols : Rows;
            for (int line = 0; line < lines; line++)
            {
                for (int start = 0; start < length;)
                {
                    Cell first = horizontal ? new Cell(line, start) : new Cell(start, line);
                    Tile tile = this[first];
                    int end = start + 1;
                    if (tile.CanMatch)
                    {
                        for (; end < length; end++)
                        {
                            Cell next = horizontal ? new Cell(line, end) : new Cell(end, line);
                            if (!tile.Equals(this[next])) break;
                        }
                    }
                    if (end - start >= 3)
                    {
                        if (components[first.Index] < 0) components[first.Index] = first.Index;
                        for (int p = start + 1; p < end; p++)
                        {
                            int index = (horizontal ? new Cell(line, p) : new Cell(p, line)).Index;
                            if (components[index] < 0) components[index] = index;
                            components[Root(components, index)] = Root(components, first.Index);
                        }
                    }
                    start = end;
                }
            }
        }

        static int Root(int[] components, int index)
        {
            while (index != components[index]) index = components[index];
            return index;
        }

        public void Commit(List<Merge> matches)
        {
            foreach (var match in matches)
            {
                foreach (Cell cell in match.Cells) this[cell] = default;
                this[match.Origin] = new Tile(match.Ingredient.Kind, match.Ingredient.Level + 1, match.Ingredient.FacesLeft);
            }
        }

        public List<Cell> Refill(bool constrained)
        {
            var filled = new List<Cell>();
            for (int i = 0; i < Count; i++)
            {
                Cell cell = Cell.FromIndex(i);
                if (this[cell].Kind != Snack.Empty) continue;
                int start = random.Next(5);
                Draws++;
                for (int n = 0; n < 5; n++)
                {
                    this[cell] = new Tile((Snack)(1 + (start + n) % 5));
                    if (!constrained || !MakesRun(cell)) break;
                }
                // Three overlapping windows per axis can forbid at most two kinds per axis.
                filled.Add(cell);
            }
            return filled;
        }

        bool MakesRun(Cell cell)
        {
            Tile tile = this[cell];
            return CountAlong(cell, tile, 0, 1) + CountAlong(cell, tile, 0, -1) >= 2 ||
                   CountAlong(cell, tile, 1, 0) + CountAlong(cell, tile, -1, 0) >= 2;
        }

        int CountAlong(Cell cell, Tile tile, int dr, int dc)
        {
            int count = 0;
            for (int step = 1; step <= 2; step++)
            {
                var next = new Cell(cell.Row + step * dr, cell.Col + step * dc);
                if (!next.Valid || !this[next].Equals(tile)) break;
                count++;
            }
            return count;
        }
    }
}
