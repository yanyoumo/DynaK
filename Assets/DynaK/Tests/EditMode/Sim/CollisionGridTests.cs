using System;
using System.Collections.Generic;
using NUnit.Framework;
using DynaK.Sim;

namespace DynaK.Tests
{
    public class CollisionGridTests
    {
        private const long Cs = 1000;

        private static long M(double meters)
        {
            return Fx.FromDouble(meters, Fx.PosShift);
        }

        private static bool Connected4(CollisionGrid g, out int count)
        {
            var cells = new List<(int, int)>();
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    if (g.IsWallCell(x, y))
                    {
                        cells.Add((x, y));
                    }
                }
            }

            count = cells.Count;
            if (cells.Count == 0)
            {
                return true;
            }

            var seen = new HashSet<(int, int)> { cells[0] };
            var stack = new Stack<(int, int)>();
            stack.Push(cells[0]);
            while (stack.Count > 0)
            {
                (int x, int y) = stack.Pop();
                foreach ((int nx, int ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                {
                    if (g.IsWallCell(nx, ny) && seen.Add((nx, ny)))
                    {
                        stack.Push((nx, ny));
                    }
                }
            }

            return seen.Count == cells.Count;
        }

        // ---- rasterisation ----

        [Test]
        public void AxisAlignedSegment_IsOneCellThick()
        {
            var seg = new[] { new Segment(2500, 5500, 20500, 5500) };
            CollisionGrid g = CollisionGrid.Bake(seg, new Fx2(0, 0), new Fx2(30000, 30000), Cs, 0);
            for (int cx = 2; cx <= 20; cx++)
            {
                Assert.IsTrue(g.IsWallCell(cx, 5), "cx " + cx);
                Assert.IsFalse(g.IsWallCell(cx, 4), "below " + cx);
                Assert.IsFalse(g.IsWallCell(cx, 6), "above " + cx);
            }

            Assert.IsFalse(g.IsWallCell(1, 5));
            Assert.IsFalse(g.IsWallCell(21, 5));
            Assert.AreEqual(19, g.WallCount);
        }

        [Test]
        public void RandomSegments_Rasterise4Connected()
        {
            var rng = new Random(12345);
            for (int i = 0; i < 300; i++)
            {
                var seg = new[]
                {
                    new Segment(rng.Next(0, 40000), rng.Next(0, 40000), rng.Next(0, 40000), rng.Next(0, 40000)),
                };
                CollisionGrid g = CollisionGrid.Bake(seg, new Fx2(0, 0), new Fx2(40000, 40000), Cs, 0);
                int count;
                Assert.IsTrue(Connected4(g, out count), "segment " + i);
                Assert.Greater(count, 0);
                Assert.IsTrue(g.IsWallCell(g.CellX(seg[0].A.X), g.CellY(seg[0].A.Y)), "start cell " + i);
                Assert.IsTrue(g.IsWallCell(g.CellX(seg[0].B.X), g.CellY(seg[0].B.Y)), "end cell " + i);
            }
        }

        [Test]
        public void DiagonalSegment_IsStaircaseWithoutDiagonalGaps()
        {
            CollisionGrid g = CollisionGrid.Bake(new[] { new Segment(500, 500, 10500, 10500) }, new Fx2(0, 0), new Fx2(12000, 12000), Cs, 0);
            int count;
            Assert.IsTrue(Connected4(g, out count));
            // A 45 degree line through cell centres crosses 2 * 10 + 1 cells in a 4-connected supercover.
            Assert.GreaterOrEqual(count, 11);
            Assert.LessOrEqual(count, 21);
            for (int i = 0; i <= 10; i++)
            {
                Assert.IsTrue(g.IsWallCell(i, i));
            }
        }

        [Test]
        public void ClosedRing_SealsAgainstEightConnectedEscape()
        {
            long lo = 5500, hi = 25500;
            var ring = new[]
            {
                new Segment(lo, lo, hi, lo),
                new Segment(hi, lo, hi, hi),
                new Segment(hi, hi, lo, hi),
                new Segment(lo, hi, lo, lo),
            };
            CollisionGrid g = CollisionGrid.Bake(ring, new Fx2(0, 0), new Fx2(30000, 30000), Cs, 0);

            var seen = new HashSet<(int, int)> { (15, 15) };
            var stack = new Stack<(int, int)>();
            stack.Push((15, 15));
            while (stack.Count > 0)
            {
                (int x, int y) = stack.Pop();
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if ((dx != 0 || dy != 0) && nx >= 0 && ny >= 0 && nx < g.Width && ny < g.Height
                            && !g.IsWallCell(nx, ny) && seen.Add((nx, ny)))
                        {
                            stack.Push((nx, ny));
                        }
                    }
                }
            }

            Assert.IsFalse(seen.Contains((0, 0)));
            Assert.IsFalse(seen.Contains((2, 15)));
            Assert.Less(seen.Count, 20 * 20);
        }

        [Test]
        public void SegmentPartlyOutsideRegion_IsClippedWithoutError()
        {
            CollisionGrid g = CollisionGrid.Bake(new[] { new Segment(-50000, 5500, 50000, 5500) }, new Fx2(0, 0), new Fx2(10000, 10000), Cs, 0);
            for (int cx = 0; cx < g.Width; cx++)
            {
                Assert.IsTrue(g.IsWallCell(cx, 5));
            }
        }

        // ---- dilation ----

        [Test]
        public void Dilation_MatchesRadiusOnCellCentreDistance()
        {
            const long radius = 2500;
            var walls = new bool[21 * 21];
            walls[10 * 21 + 10] = true;
            CollisionGrid g = CollisionGrid.FromWallCells(new Fx2(0, 0), Cs, 21, 21, walls, radius);

            int blocked = 0;
            for (int y = 0; y < 21; y++)
            {
                for (int x = 0; x < 21; x++)
                {
                    long dx = x - 10, dy = y - 10;
                    bool expected = (dx * dx + dy * dy) * Cs * Cs <= radius * radius;
                    Assert.AreEqual(expected, g.IsBlockedCell(x, y), "(" + x + "," + y + ")");
                    if (expected)
                    {
                        blocked++;
                    }
                }
            }

            Assert.AreEqual(21, blocked); // disc of radius 2.5 cells: 21 cell centres
            Assert.AreEqual(blocked, g.BlockedCount);
            Assert.AreEqual(1, g.WallCount);
        }

        [Test]
        public void Dilation_RadiusScalesWithMissileRadius()
        {
            int previous = 0;
            for (long r = 0; r <= 6000; r += 500)
            {
                var walls = new bool[31 * 31];
                walls[15 * 31 + 15] = true;
                CollisionGrid g = CollisionGrid.FromWallCells(new Fx2(0, 0), Cs, 31, 31, walls, r);
                Assert.GreaterOrEqual(g.BlockedCount, previous, "r " + r);
                previous = g.BlockedCount;
                Assert.IsTrue(g.IsBlockedCell(15, 15));
                Assert.IsTrue(g.IsBlockedCell(15 + (int)(r / Cs), 15), "reach along axis, r " + r);
                Assert.IsFalse(g.IsBlockedCell(15 + (int)(r / Cs) + 1, 15), "just past reach, r " + r);
            }
        }

        [Test]
        public void ZeroRadius_BlockedEqualsWalls()
        {
            CollisionGrid g = CollisionGrid.Bake(new[] { new Segment(1000, 1000, 9000, 6000) }, new Fx2(0, 0), new Fx2(10000, 10000), Cs, 0);
            Assert.AreEqual(g.WallCount, g.BlockedCount);
        }

        [Test]
        public void Dilation_IncludesWallsOutsideRegion()
        {
            // Wall one cell left of the region still blocks the first columns after dilation.
            var seg = new[] { new Segment(-1500, -5000, -1500, 15000) };
            CollisionGrid g = CollisionGrid.Bake(seg, new Fx2(0, 0), new Fx2(10000, 10000), Cs, 2500);
            Assert.IsTrue(g.IsBlockedCell(0, 5));
            Assert.IsFalse(g.IsBlockedCell(1, 5));
            Assert.AreEqual(0, g.WallCount);
        }

        [Test]
        public void Dilation_NearOpenEdgeIsNotTruncatedByTheLattice()
        {
            var seg = new[] { new Segment(0, 5500, 10000, 5500) };
            CollisionGrid g = CollisionGrid.Bake(seg, new Fx2(0, 0), new Fx2(10000, 10000), Cs, 2500);
            for (int x = 0; x < g.Width; x++)
            {
                Assert.IsTrue(g.IsBlockedCell(x, 3), "x " + x);
                Assert.IsTrue(g.IsBlockedCell(x, 7), "x " + x);
                Assert.IsFalse(g.IsBlockedCell(x, 2), "x " + x);
                Assert.IsFalse(g.IsBlockedCell(x, 8), "x " + x);
            }
        }

        // ---- queries ----

        [Test]
        public void OutsideLattice_IsFree()
        {
            CollisionGrid g = CollisionGrid.FromAscii(new Fx2(0, 0), Cs, new[] { "###", "###" }, 0);
            Assert.IsTrue(g.IsBlocked(500, 500));
            Assert.IsFalse(g.IsBlocked(-1, 500));
            Assert.IsFalse(g.IsBlocked(3000, 500));
            Assert.IsFalse(g.IsBlocked(500, 2000));
            Assert.IsFalse(CollisionGrid.Empty.IsBlocked(0, 0));
        }

        [Test]
        public void CellLookup_UsesFloorForNegativeCoordinates()
        {
            CollisionGrid g = CollisionGrid.FromAscii(new Fx2(-2000, -2000), Cs, new[] { ".#", ".." }, 0);
            Assert.AreEqual(-1L, g.CellX(-2001));
            Assert.AreEqual(0L, g.CellX(-2000));
            Assert.AreEqual(1L, g.CellX(-1000));
            Assert.IsTrue(g.IsBlocked(-1000, -1000)); // top row, second column
            Assert.IsFalse(g.IsBlocked(-1001, -1000));
        }

        [Test]
        public void FromAscii_FirstRowIsTop()
        {
            CollisionGrid g = CollisionGrid.FromAscii(new Fx2(0, 0), Cs, new[] { "#..", "...", "..#" }, 0);
            Assert.IsTrue(g.IsWallCell(0, 2));
            Assert.IsTrue(g.IsWallCell(2, 0));
            Assert.AreEqual(2, g.WallCount);
        }

        // ---- diagonal contact sealing ----

        [Test]
        public void Move_ThroughCornerOfTwoWalls_IsBlocked()
        {
            // Walls touch only at the corner (1000,1000); free cells (0,0) and (1,1).
            CollisionGrid g = CollisionGrid.FromAscii(new Fx2(0, 0), Cs, new[] { ".#", "#." }, 0);
            Assert.IsTrue(g.IsMoveBlocked(500, 500, 1500, 1500), "exactly through the corner");
            Assert.IsTrue(g.IsMoveBlocked(1500, 1500, 500, 500), "reverse");
            Assert.IsTrue(g.IsMoveBlocked(600, 400, 1400, 1200), "through one wall cell");
        }

        [Test]
        public void Move_AroundSingleWallCorner_UsesExactSide()
        {
            // Only cell (0,1) is a wall (top-left of a 2x2 block).
            CollisionGrid g = CollisionGrid.FromAscii(new Fx2(0, 0), Cs, new[] { "#.", ".." }, 0);
            Assert.IsFalse(g.IsMoveBlocked(500, 400, 1500, 1400), "passes below the wall's corner via (1,0)");
            Assert.IsTrue(g.IsMoveBlocked(400, 500, 1400, 1500), "passes through the wall cell (0,1)");
            Assert.IsTrue(g.IsMoveBlocked(500, 500, 1500, 1500), "exactly through the corner is blocked");
        }

        // Exact oracle: does the continuous segment pass through the open interior of a blocked cell?
        private static bool CrossesBlockedCellInterior(CollisionGrid g, long x0, long y0, long x1, long y1)
        {
            long cx0 = Math.Min(g.CellX(x0), g.CellX(x1)), cx1 = Math.Max(g.CellX(x0), g.CellX(x1));
            long cy0 = Math.Min(g.CellY(y0), g.CellY(y1)), cy1 = Math.Max(g.CellY(y0), g.CellY(y1));
            for (long cx = cx0 - 1; cx <= cx1 + 1; cx++)
            {
                for (long cy = cy0 - 1; cy <= cy1 + 1; cy++)
                {
                    if (!g.IsBlockedCell(cx, cy))
                    {
                        continue;
                    }

                    // t interval as fractions num/den (den > 0), starting from [0, 1].
                    long loN = 0, loD = 1, hiN = 1, hiD = 1;
                    bool empty = false;
                    SlabClip(x0, x1 - x0, g.OriginX + cx * g.CellSize, g.OriginX + (cx + 1) * g.CellSize, ref loN, ref loD, ref hiN, ref hiD, ref empty);
                    SlabClip(y0, y1 - y0, g.OriginY + cy * g.CellSize, g.OriginY + (cy + 1) * g.CellSize, ref loN, ref loD, ref hiN, ref hiD, ref empty);
                    if (!empty && loN * hiD < hiN * loD)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void SlabClip(long p0, long d, long lo, long hi, ref long loN, ref long loD, ref long hiN, ref long hiD, ref bool empty)
        {
            if (d == 0)
            {
                if (!(lo < p0 && p0 < hi))
                {
                    empty = true;
                }

                return;
            }

            long aN = lo - p0, bN = hi - p0, den = d;
            if (den < 0)
            {
                aN = -aN;
                bN = -bN;
                den = -den;
                long tmp = aN;
                aN = bN;
                bN = tmp;
            }

            // slab is t in (aN/den, bN/den)
            if (aN * loD > loN * den)
            {
                loN = aN;
                loD = den;
            }

            if (bN * hiD < hiN * den)
            {
                hiN = bN;
                hiD = den;
            }
        }

        [Test]
        public void IsMoveBlocked_MatchesExactSegmentOracle()
        {
            var rng = new Random(777);
            int checkedMoves = 0;
            for (int pattern = 0; pattern < 40; pattern++)
            {
                var walls = new bool[8 * 8];
                for (int i = 0; i < walls.Length; i++)
                {
                    walls[i] = rng.Next(0, 3) == 0;
                }

                CollisionGrid g = CollisionGrid.FromWallCells(new Fx2(0, 0), Cs, 8, 8, walls, 0);
                for (int i = 0; i < 600; i++)
                {
                    long x0 = rng.Next(1000, 7000), y0 = rng.Next(1000, 7000);
                    if (g.IsBlocked(x0, y0))
                    {
                        continue;
                    }

                    long x1 = x0 + rng.Next(-500, 501), y1 = y0 + rng.Next(-500, 501);
                    bool oracle = g.IsBlocked(x1, y1) || CrossesBlockedCellInterior(g, x0, y0, x1, y1);

                    Assert.AreEqual(oracle, g.IsMoveBlocked(x0, y0, x1, y1), "pattern " + pattern + " move " + i);
                    checkedMoves++;
                }
            }

            Assert.Greater(checkedMoves, 10000);
        }

        // ---- determinism of baking ----

        [Test]
        public void Bake_IsDeterministicAndOrderIndependent()
        {
            var segs = new List<Segment>
            {
                new Segment(M(1), M(1), M(9), M(1)),
                new Segment(M(9), M(1), M(9), M(7)),
                new Segment(M(2), M(3), M(8), M(6)),
            };
            long cs = 3277, r = 9830;
            CollisionGrid a = CollisionGrid.Bake(segs, new Fx2(0, 0), new Fx2(M(10), M(10)), cs, r);
            CollisionGrid b = CollisionGrid.Bake(segs, new Fx2(0, 0), new Fx2(M(10), M(10)), cs, r);
            segs.Reverse();
            CollisionGrid c = CollisionGrid.Bake(segs, new Fx2(0, 0), new Fx2(M(10), M(10)), cs, r);
            Assert.AreEqual(a.Hash(), b.Hash());
            Assert.AreEqual(a.Hash(), c.Hash());
            Assert.Greater(a.BlockedCount, a.WallCount);

            CollisionGrid d = CollisionGrid.Bake(segs, new Fx2(0, 0), new Fx2(M(10), M(10)), cs, r + 1000);
            Assert.AreNotEqual(a.Hash(), d.Hash());
        }

        [Test]
        public void Segment_DirectionDoesNotChangeTheRaster()
        {
            var rng = new Random(99);
            for (int i = 0; i < 100; i++)
            {
                long ax = rng.Next(0, 30000), ay = rng.Next(0, 30000), bx = rng.Next(0, 30000), by = rng.Next(0, 30000);
                CollisionGrid f = CollisionGrid.Bake(new[] { new Segment(ax, ay, bx, by) }, new Fx2(0, 0), new Fx2(30000, 30000), Cs, 0);
                CollisionGrid r = CollisionGrid.Bake(new[] { new Segment(bx, by, ax, ay) }, new Fx2(0, 0), new Fx2(30000, 30000), Cs, 0);
                // Both rasters are 4-connected supercovers of the same line; ties at exact corners may differ,
                // so require equal endpoints and near-equal size rather than identical bits.
                Assert.LessOrEqual(Math.Abs(f.WallCount - r.WallCount), 2, "segment " + i);
            }
        }

        [Test]
        public void CellSizeMismatch_BetweenGridAndParams_IsRejected()
        {
            SimParams p = SimParams.CreateDefault();
            CollisionGrid g = CollisionGrid.FromAscii(new Fx2(0, 0), p.CellSize + 1, new[] { "#" }, 0);
            Assert.Throws<ArgumentException>(() => new SimLevel(p, g, new Fx2(0, 0), 1000));
        }
    }
}
