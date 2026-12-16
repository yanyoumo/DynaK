using System;

namespace DynaK.Sim
{
    /// <summary>
    /// Continuous playhead sampling over a discrete <see cref="Trajectory"/>. Position and scalar fields are
    /// linearly interpolated between adjacent tick samples; heading uses the shortest BAM arc.
    /// Presentation only — never fed back into <see cref="Simulator"/>.
    /// </summary>
    public static class TrajectorySampler
    {
        public readonly struct Pose
        {
            public readonly Fx2 Pos;
            public readonly uint Heading;
            public readonly long Speed;
            public readonly int Propellant;
            public readonly int Throttle;
            public readonly int Lateral;
            public readonly int TickLo;
            public readonly int TickHi;
            public readonly int FracQ16; // blend weight toward TickHi, 0..65536

            public Pose(Fx2 pos, uint heading, long speed, int propellant, int throttle, int lateral, int tickLo, int tickHi, int fracQ16)
            {
                Pos = pos;
                Heading = heading;
                Speed = speed;
                Propellant = propellant;
                Throttle = throttle;
                Lateral = lateral;
                TickLo = tickLo;
                TickHi = tickHi;
                FracQ16 = fracQ16;
            }
        }

        /// <summary>
        /// <paramref name="playhead"/> is in ticks (may be fractional). Clamped to the sample range.
        /// An empty trajectory throws; a single sample returns that sample with frac 0.
        /// </summary>
        public static Pose At(Trajectory traj, double playhead)
        {
            if (traj == null) throw new ArgumentNullException("traj");
            var samples = traj.Samples;
            if (samples.Count == 0) throw new ArgumentException("trajectory has no samples");
            if (samples.Count == 1)
            {
                TrajectorySample s = samples[0];
                return new Pose(s.Pos, s.Heading, s.Speed, s.Propellant, s.Throttle, s.Lateral, s.Tick, s.Tick, 0);
            }

            double first = samples[0].Tick;
            double last = samples[samples.Count - 1].Tick;
            if (playhead <= first)
            {
                TrajectorySample s = samples[0];
                return new Pose(s.Pos, s.Heading, s.Speed, s.Propellant, s.Throttle, s.Lateral, s.Tick, s.Tick, 0);
            }

            if (playhead >= last)
            {
                TrajectorySample s = samples[samples.Count - 1];
                return new Pose(s.Pos, s.Heading, s.Speed, s.Propellant, s.Throttle, s.Lateral, s.Tick, s.Tick, 0);
            }

            // Samples are contiguous ticks starting at samples[0].Tick.
            int baseTick = samples[0].Tick;
            int index = (int)Math.Floor(playhead) - baseTick;
            if (index < 0) index = 0;
            if (index >= samples.Count - 1) index = samples.Count - 2;

            TrajectorySample a = samples[index];
            TrajectorySample b = samples[index + 1];
            double span = b.Tick - a.Tick;
            double t = span <= 0 ? 0 : (playhead - a.Tick) / span;
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            int frac = (int)Math.Round(t * Fx.ControlOne, MidpointRounding.AwayFromZero);
            if (frac < 0) frac = 0;
            if (frac > Fx.ControlOne) frac = Fx.ControlOne;

            return new Pose(
                Lerp(a.Pos, b.Pos, frac),
                LerpHeading(a.Heading, b.Heading, frac),
                a.Speed + Fx.RoundDiv((b.Speed - a.Speed) * frac, Fx.ControlOne),
                a.Propellant + (int)Fx.RoundDiv((long)(b.Propellant - a.Propellant) * frac, Fx.ControlOne),
                a.Throttle + (int)Fx.RoundDiv((long)(b.Throttle - a.Throttle) * frac, Fx.ControlOne),
                a.Lateral + (int)Fx.RoundDiv((long)(b.Lateral - a.Lateral) * frac, Fx.ControlOne),
                a.Tick,
                b.Tick,
                frac);
        }

        public static Fx2 Lerp(Fx2 a, Fx2 b, int fracQ16)
        {
            return new Fx2(
                a.X + Fx.RoundDiv((b.X - a.X) * fracQ16, Fx.ControlOne),
                a.Y + Fx.RoundDiv((b.Y - a.Y) * fracQ16, Fx.ControlOne));
        }

        /// <summary>Shortest-arc BAM lerp. fracQ16 in 0..65536.</summary>
        public static uint LerpHeading(uint a, uint b, int fracQ16)
        {
            int delta = unchecked((int)(b - a));
            long step = Fx.RoundDiv((long)delta * fracQ16, Fx.ControlOne);
            return unchecked(a + (uint)(int)step);
        }
    }
}
