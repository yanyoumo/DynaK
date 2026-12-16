namespace DynaK.Sim
{
    /// <summary>Why a run is not a win. <see cref="None"/> with status Hit means the target was hit fast enough.</summary>
    public enum FailReason
    {
        None = 0,
        Crashed = 1,
        HitTooSlow = 2,
        OutOfBounds = 3,
        Timeout = 4,
    }
}
