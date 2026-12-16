namespace DynaK.Sim
{
    public readonly struct PlanNode
    {
        public readonly int Tick;

        /// <summary>Throttle, Q0.16 in [0, 65536].</summary>
        public readonly int Throttle;

        /// <summary>Lateral command, Q0.16 in [-65536, 65536]; positive turns left (counter-clockwise).</summary>
        public readonly int Lateral;

        public PlanNode(int tick, int throttle, int lateral)
        {
            Tick = tick;
            Throttle = throttle;
            Lateral = lateral;
        }
    }

    public readonly struct ControlSample
    {
        public readonly int Throttle;
        public readonly int Lateral;

        public ControlSample(int throttle, int lateral)
        {
            Throttle = throttle;
            Lateral = lateral;
        }
    }
}
