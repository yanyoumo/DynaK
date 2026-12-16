namespace DynaK.Sim
{
    /// <summary>Maze wall centre line in position units. Baked into a one-cell-thick, 4-connected raster.</summary>
    public readonly struct Segment
    {
        public readonly Fx2 A;
        public readonly Fx2 B;

        public Segment(Fx2 a, Fx2 b)
        {
            A = a;
            B = b;
        }

        public Segment(long ax, long ay, long bx, long by)
        {
            A = new Fx2(ax, ay);
            B = new Fx2(bx, by);
        }
    }
}
