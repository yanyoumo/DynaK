namespace DynaK.Tests
{
    using DynaK.Sim;

    internal static class TestUtil
    {
        public static double Meters(long pos) { return Fx.ToDouble(pos, Fx.PosShift); }
        public static double Mps(long speed) { return Fx.ToDouble(speed, Fx.SpeedShift); }
        public static double Kg(long mass) { return Fx.ToDouble(mass, Fx.MassShift); }
        public static long SpeedQ(double mps) { return Fx.FromDouble(mps, Fx.SpeedShift); }

        public static SimState StartAt(SimParams p, uint heading = 0, long speed = 0)
        {
            return SimState.CreateInitial(p, new Fx2(0, 0), heading, speed);
        }

        public static void Steps(ref SimState s, SimParams p, ControlSample c, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Simulator.Step(ref s, p, c);
            }
        }
    }
}
