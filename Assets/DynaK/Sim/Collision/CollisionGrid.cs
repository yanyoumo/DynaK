using System;
using System.Collections.Generic;

namespace DynaK.Sim
{
    /// <summary>
    /// Baked maze collision bitmap. Two layers share one lattice (cell edge <see cref="CellSize"/>, lower-left corner
    /// of cell (0,0) at <see cref="OriginX"/>/<see cref="OriginY"/>):
    /// the raw wall raster, and the same raster dilated by the missile radius. The missile is a point, and
    /// <see cref="IsBlocked"/> on the dilated layer is the only collision query used at run time.
    ///
    /// Dilation: a cell is blocked when its centre is within the missile radius of the centre of some wall cell
    /// (exact integer Euclidean test on cell offsets). Walls are one cell thick, so the effective clearance between the
    /// missile centre and a wall surface is the radius plus at most half a cell.
    ///
    /// Positions outside the lattice are free; out-of-bounds is decided by <see cref="SimParams.BoundsMin"/>/<see cref="SimParams.BoundsMax"/>,
    /// so the lattice should cover the bounds that matter.
    /// </summary>
    public sealed class CollisionGrid
    {
        public const long MaxCells = 1L << 28;

        public static readonly CollisionGrid Empty = new CollisionGrid(0, 0, 1, 0, 0, new BitGrid(0, 0), new BitGrid(0, 0));

        public readonly long OriginX;
        public readonly long OriginY;
        public readonly long CellSize;
        public readonly int Width;
        public readonly int Height;

        private readonly BitGrid _walls;
        private readonly BitGrid _blocked;

        private CollisionGrid(long originX, long originY, long cellSize, int width, int height, BitGrid walls, BitGrid blocked)
        {
            OriginX = originX;
            OriginY = originY;
            CellSize = cellSize;
            Width = width;
            Height = height;
            _walls = walls;
            _blocked = blocked;
        }

        public bool IsEmpty
        {
            get { return Width == 0 || Height == 0; }
        }

        // ---- baking ----

        /// <summary>
        /// Rasterises <paramref name="segments"/> over the region [min, max] (inclusive of the cell containing max)
        /// and dilates by <paramref name="missileRadius"/>. Walls outside the region still dilate into it.
        /// </summary>
        public static CollisionGrid Bake(IReadOnlyList<Segment> segments, Fx2 min, Fx2 max, long cellSize, long missileRadius)
        {
            if (cellSize <= 0) throw new ArgumentException("cellSize must be > 0");
            if (missileRadius < 0) throw new ArgumentException("missileRadius must be >= 0");
            if (max.X < min.X || max.Y < min.Y) throw new ArgumentException("max must be >= min");

            int pad = (int)(missileRadius / cellSize) + 1;
            long w = Fx.FloorDiv(max.X - min.X, cellSize) + 1;
            long h = Fx.FloorDiv(max.Y - min.Y, cellSize) + 1;
            long dw = w + 2L * pad;
            long dh = h + 2L * pad;
            CheckSize(dw, dh);

            long ox = min.X - (long)pad * cellSize;
            long oy = min.Y - (long)pad * cellSize;
            var raw = new BitGrid((int)dw, (int)dh);
            for (int i = 0; i < segments.Count; i++)
            {
                Rasterize(raw, ox, oy, cellSize, segments[i]);
            }

            BitGrid blocked = Dilate(raw, cellSize, missileRadius);
            return new CollisionGrid(min.X, min.Y, cellSize, (int)w, (int)h,
                raw.Crop(pad, pad, (int)w, (int)h), blocked.Crop(pad, pad, (int)w, (int)h));
        }

        /// <summary>Builds a grid from a row-major wall mask (index = cy * width + cx) and dilates it by the missile radius.</summary>
        public static CollisionGrid FromWallCells(Fx2 origin, long cellSize, int width, int height, bool[] walls, long missileRadius)
        {
            if (cellSize <= 0) throw new ArgumentException("cellSize must be > 0");
            if (missileRadius < 0) throw new ArgumentException("missileRadius must be >= 0");
            if (width < 0 || height < 0) throw new ArgumentException("width/height must be >= 0");
            if (walls.Length != (long)width * height) throw new ArgumentException("walls length must be width * height");
            CheckSize(width, height);

            var raw = new BitGrid(width, height);
            for (int cy = 0; cy < height; cy++)
            {
                for (int cx = 0; cx < width; cx++)
                {
                    if (walls[cy * width + cx])
                    {
                        raw.Set(cx, cy);
                    }
                }
            }

            return new CollisionGrid(origin.X, origin.Y, cellSize, width, height, raw, Dilate(raw, cellSize, missileRadius));
        }

        /// <summary>
        /// Test/authoring helper: '#' is a wall, anything else is free. The first string is the top row (highest y).
        /// All rows must have the same length.
        /// </summary>
        public static CollisionGrid FromAscii(Fx2 origin, long cellSize, string[] rows, long missileRadius)
        {
            int height = rows.Length;
            int width = height == 0 ? 0 : rows[0].Length;
            var walls = new bool[width * height];
            for (int r = 0; r < height; r++)
            {
                if (rows[r].Length != width) throw new ArgumentException("rows must have equal length");
                int cy = height - 1 - r;
                for (int cx = 0; cx < width; cx++)
                {
                    walls[cy * width + cx] = rows[r][cx] == '#';
                }
            }

            return FromWallCells(origin, cellSize, width, height, walls, missileRadius);
        }

        private static void CheckSize(long w, long h)
        {
            if (w * h > MaxCells || w > int.MaxValue || h > int.MaxValue)
            {
                throw new ArgumentException("collision grid too large");
            }
        }

        /// <summary>
        /// 4-connected supercover of the segment: visits exactly the cells the ideal line passes through,
        /// stepping one axis at a time (ties resolve x before y), so consecutive cells share an edge.
        /// Exact integer arithmetic, no floating point.
        /// </summary>
        private static void Rasterize(BitGrid g, long ox, long oy, long cs, Segment seg)
        {
            long x0 = seg.A.X - ox, y0 = seg.A.Y - oy;
            long x1 = seg.B.X - ox, y1 = seg.B.Y - oy;
            long cx = Fx.FloorDiv(x0, cs), cy = Fx.FloorDiv(y0, cs);
            long ex = Fx.FloorDiv(x1, cs), ey = Fx.FloorDiv(y1, cs);
            long dx = x1 - x0, dy = y1 - y0;
            int sx = dx > 0 ? 1 : -1;
            int sy = dy > 0 ? 1 : -1;
            long adx = dx < 0 ? -dx : dx;
            long ady = dy < 0 ? -dy : dy;
            long remX = ex > cx ? ex - cx : cx - ex;
            long remY = ey > cy ? ey - cy : cy - ey;

            g.SetIfInside(cx, cy);
            while (remX > 0 || remY > 0)
            {
                bool stepX;
                if (remX == 0)
                {
                    stepX = false;
                }
                else if (remY == 0)
                {
                    stepX = true;
                }
                else
                {
                    long bx = (sx > 0 ? (cx + 1) * cs : cx * cs) - x0;
                    long by = (sy > 0 ? (cy + 1) * cs : cy * cs) - y0;
                    long abx = bx < 0 ? -bx : bx;
                    long aby = by < 0 ? -by : by;
                    // tx = abx / adx, ty = aby / ady; compare without dividing. adx, ady > 0 here.
                    stepX = abx * ady <= aby * adx;
                }

                if (stepX)
                {
                    cx += sx;
                    remX--;
                }
                else
                {
                    cy += sy;
                    remY--;
                }

                g.SetIfInside(cx, cy);
            }
        }

        private static BitGrid Dilate(BitGrid src, long cs, long radius)
        {
            if (radius == 0 || src.Width == 0 || src.Height == 0)
            {
                return src.Clone();
            }

            int rmax = (int)(radius / cs);
            long r2 = radius * radius;
            long cs2 = cs * cs;
            var halfWidth = new int[2 * rmax + 1];
            for (int dj = -rmax; dj <= rmax; dj++)
            {
                long rest = r2 - (long)dj * dj * cs2;
                int di = 0;
                if (rest >= 0)
                {
                    while ((long)(di + 1) * (di + 1) * cs2 <= rest)
                    {
                        di++;
                    }

                    halfWidth[dj + rmax] = di;
                }
                else
                {
                    halfWidth[dj + rmax] = -1;
                }
            }

            BitGrid dst = src.Clone();
            for (int cy = 0; cy < src.Height; cy++)
            {
                for (int cx = 0; cx < src.Width; cx++)
                {
                    if (!src.Get(cx, cy))
                    {
                        continue;
                    }

                    for (int dj = -rmax; dj <= rmax; dj++)
                    {
                        int hw = halfWidth[dj + rmax];
                        int y = cy + dj;
                        if (hw < 0 || y < 0 || y >= src.Height)
                        {
                            continue;
                        }

                        int xa = Math.Max(0, cx - hw);
                        int xb = Math.Min(src.Width - 1, cx + hw);
                        for (int x = xa; x <= xb; x++)
                        {
                            dst.Set(x, y);
                        }
                    }
                }
            }

            return dst;
        }

        // ---- queries ----

        public long CellX(long x)
        {
            return Fx.FloorDiv(x - OriginX, CellSize);
        }

        public long CellY(long y)
        {
            return Fx.FloorDiv(y - OriginY, CellSize);
        }

        /// <summary>Dilated layer: true if a missile centre in this cell collides. Cells outside the lattice are free.</summary>
        public bool IsBlockedCell(long cx, long cy)
        {
            return cx >= 0 && cy >= 0 && cx < Width && cy < Height && _blocked.Get((int)cx, (int)cy);
        }

        /// <summary>Raw layer (before dilation), for tests and debug overlays.</summary>
        public bool IsWallCell(long cx, long cy)
        {
            return cx >= 0 && cy >= 0 && cx < Width && cy < Height && _walls.Get((int)cx, (int)cy);
        }

        public bool IsBlocked(long x, long y)
        {
            return IsBlockedCell(CellX(x), CellY(y));
        }

        /// <summary>
        /// True if moving from a free point (x0,y0) to (x1,y1) collides. The move must be short enough to change
        /// each cell coordinate by at most one (substeps are at most half a cell). Besides the destination cell, a
        /// diagonal cell change is checked against the two cells sharing the crossed corner: the one the straight
        /// move passes through, and both when it passes exactly through the corner. This keeps diagonal
        /// cell-corner contacts of 4-connected walls sealed.
        /// </summary>
        public bool IsMoveBlocked(long x0, long y0, long x1, long y1)
        {
            long cx0 = CellX(x0), cy0 = CellY(y0);
            long cx1 = CellX(x1), cy1 = CellY(y1);
            if (IsBlockedCell(cx1, cy1))
            {
                return true;
            }

            if (cx0 == cx1 || cy0 == cy1)
            {
                return false;
            }

            long cornerX = OriginX + (cx1 > cx0 ? cx1 : cx0) * CellSize;
            long cornerY = OriginY + (cy1 > cy0 ? cy1 : cy0) * CellSize;
            long cross = (x1 - x0) * (cornerY - y0) - (y1 - y0) * (cornerX - x0);
            if ((cx1 < cx0) != (cy1 < cy0))
            {
                cross = -cross;
            }

            // After normalising for direction, cross > 0 means the move crosses the vertical cell edge first,
            // i.e. it passes through the x-neighbour of the origin cell; cross < 0 the y-neighbour.
            bool sideX = IsBlockedCell(cx1, cy0); // x-neighbour of the origin cell
            bool sideY = IsBlockedCell(cx0, cy1); // y-neighbour of the origin cell
            if (cross > 0)
            {
                return sideX;
            }

            if (cross < 0)
            {
                return sideY;
            }

            return sideX || sideY;
        }

        public int BlockedCount
        {
            get { return _blocked.Count(); }
        }

        public int WallCount
        {
            get { return _walls.Count(); }
        }

        /// <summary>Deterministic FNV-1a hash of the lattice geometry and both layers (for baking regression tests).</summary>
        public ulong Hash()
        {
            ulong h = Fnv64.Offset;
            h = Fnv64.Mix(h, OriginX);
            h = Fnv64.Mix(h, OriginY);
            h = Fnv64.Mix(h, CellSize);
            h = Fnv64.Mix(h, Width);
            h = Fnv64.Mix(h, Height);
            h = _walls.MixInto(h);
            h = _blocked.MixInto(h);
            return h;
        }

        internal sealed class BitGrid
        {
            public readonly int Width;
            public readonly int Height;
            private readonly ulong[] _bits;

            public BitGrid(int width, int height)
            {
                Width = width;
                Height = height;
                _bits = new ulong[(int)(((long)width * height + 63) >> 6)];
            }

            public bool Get(int x, int y)
            {
                long i = (long)y * Width + x;
                return (_bits[(int)(i >> 6)] >> (int)(i & 63) & 1UL) != 0;
            }

            public void Set(int x, int y)
            {
                long i = (long)y * Width + x;
                _bits[(int)(i >> 6)] |= 1UL << (int)(i & 63);
            }

            public void SetIfInside(long x, long y)
            {
                if (x >= 0 && y >= 0 && x < Width && y < Height)
                {
                    Set((int)x, (int)y);
                }
            }

            public BitGrid Clone()
            {
                var c = new BitGrid(Width, Height);
                Array.Copy(_bits, c._bits, _bits.Length);
                return c;
            }

            public BitGrid Crop(int x0, int y0, int w, int h)
            {
                var c = new BitGrid(w, h);
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        if (Get(x0 + x, y0 + y))
                        {
                            c.Set(x, y);
                        }
                    }
                }

                return c;
            }

            public int Count()
            {
                int n = 0;
                for (int i = 0; i < _bits.Length; i++)
                {
                    ulong v = _bits[i];
                    while (v != 0)
                    {
                        v &= v - 1;
                        n++;
                    }
                }

                return n;
            }

            public ulong MixInto(ulong h)
            {
                for (int i = 0; i < _bits.Length; i++)
                {
                    h = Fnv64.Mix(h, _bits[i]);
                }

                return h;
            }
        }
    }
}
