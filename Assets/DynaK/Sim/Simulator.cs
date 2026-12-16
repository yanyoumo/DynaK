using System;

namespace DynaK.Sim
{
    /// <summary>
    /// Single deterministic entry point. Rule order inside a tick is part of the contract:
    /// sample controls, turn (heading only), thrust and burn (speed and propellant only),
    /// displace, advance tick, check bounds and timeout. Integer arithmetic only.
    /// </summary>
    public static class Simulator
    {
        public static Trajectory Run(SimState initial, Plan plan, SimParams p)
        {
            var traj = new Trajectory();
            SimState s = initial;
            while (true)
            {
                ControlSample c = plan.Sample(s.Tick);
                traj.Samples.Add(new TrajectorySample(in s, in c));
                if (s.Status != SimStatus.Flying)
                {
                    break;
                }

                Step(ref s, p, c);
            }

            traj.FinalStatus = s.Status;
            return traj;
        }

        public static void Step(ref SimState s, SimParams p, ControlSample control)
        {
            if (s.Status != SimStatus.Flying)
            {
                return;
            }

            int u = Fx.Clamp(control.Throttle, 0, Fx.ControlOne);
            int l = Fx.Clamp(control.Lateral, -Fx.ControlOne, Fx.ControlOne);
            long tps = p.TicksPerSecond;
            long mass = p.DryMass + s.Propellant;

            if (l != 0)
            {
                // dTheta[bam] = l * maxLat / (m * tps * max(speed, floor)); unit factors cancel exactly.
                long vEff = Math.Max(s.Speed, p.TurnSpeedFloor);
                long dBam = Fx.MulDiv((long)l * p.MaxLateralForce, Bam.PerRadian, mass * tps * vEff);
                s.Heading = unchecked(s.Heading + (uint)dBam);
            }

            if (u > 0 && s.Propellant > 0)
            {
                long wanted = Fx.CeilDiv((long)u * p.MassFlowAtMax, (long)Fx.ControlOne * tps);
                long burn = wanted == 0 ? 0 : Math.Min((long)s.Propellant, wanted);
                long num = (long)u * p.MaxThrust;
                long dv = wanted == 0
                    ? Fx.MulDiv(num, 1, mass * tps)
                    : Fx.MulDiv(num, burn, mass * tps * wanted);
                s.Speed += dv;
                s.Propellant -= (int)burn;
            }

            if (s.Speed != 0)
            {
                long denom = (1L << 26) * tps;
                long dx = Fx.MulDiv(s.Speed, Bam.Cos(s.Heading), denom);
                long dy = Fx.MulDiv(s.Speed, Bam.Sin(s.Heading), denom);
                s.Pos = new Fx2(s.Pos.X + dx, s.Pos.Y + dy);
            }

            s.Tick++;

            if (s.Pos.X < p.BoundsMin.X || s.Pos.X > p.BoundsMax.X || s.Pos.Y < p.BoundsMin.Y || s.Pos.Y > p.BoundsMax.Y)
            {
                s.Status = SimStatus.OutOfBounds;
            }
            else if (s.Tick >= p.MaxTicks)
            {
                s.Status = SimStatus.Timeout;
            }
        }
    }
}
