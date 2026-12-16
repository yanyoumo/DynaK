using System;

namespace DynaK.Sim
{
    /// <summary>
    /// Single deterministic entry point. Rule order inside a tick is part of the contract:
    /// sample controls, turn (heading only), thrust and burn (speed and propellant only),
    /// displace in substeps (wall, then target, then bounds), advance tick, check timeout.
    /// Integer arithmetic only.
    /// </summary>
    public static class Simulator
    {
        /// <summary>Open field (no walls, no target): only bounds and timeout end the run.</summary>
        public static Trajectory Run(SimState initial, Plan plan, SimParams p)
        {
            return Run(initial, plan, SimLevel.Open(p));
        }

        /// <summary>The one simulation entry point, used by planning preview and execution playback alike.</summary>
        public static Trajectory Run(SimState initial, Plan plan, SimLevel level)
        {
            SimParams p = level.Params;
            var traj = new Trajectory(Math.Max(16, Math.Min(p.MaxTicks - initial.Tick + 1, 1 << 16)));
            SimState s = initial;
            while (true)
            {
                ControlSample c = plan.Sample(s.Tick);
                traj.Samples.Add(new TrajectorySample(in s, in c));
                if (s.Status != SimStatus.Flying)
                {
                    break;
                }

                StepCore(ref s, p, level, c);
            }

            traj.Complete(in s);
            return traj;
        }

        /// <summary>One tick in an open field (no walls, no target).</summary>
        public static void Step(ref SimState s, SimParams p, ControlSample control)
        {
            StepCore(ref s, p, null, control);
        }

        public static void Step(ref SimState s, SimLevel level, ControlSample control)
        {
            StepCore(ref s, level.Params, level, control);
        }

        private static void StepCore(ref SimState s, SimParams p, SimLevel level, ControlSample control)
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

            long dx = 0;
            long dy = 0;
            if (s.Speed != 0)
            {
                long denom = (1L << 26) * tps;
                dx = Fx.MulDiv(s.Speed, Bam.Cos(s.Heading), denom);
                dy = Fx.MulDiv(s.Speed, Bam.Sin(s.Heading), denom);
            }

            GridMarch.Advance(ref s, p, level, dx, dy);
            s.Tick++;

            if (s.Status == SimStatus.Flying && s.Tick >= p.MaxTicks)
            {
                s.Status = SimStatus.Timeout;
                s.FailReason = FailReason.Timeout;
            }
        }
    }
}
