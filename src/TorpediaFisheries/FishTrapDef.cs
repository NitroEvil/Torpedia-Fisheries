using Torpedia;
using TorpediaML;

namespace TorpediaFisheries;

/// <summary>
/// The XML tag &lt;FishTrap&gt;: a fishing station that works with no crew, fixed to the outside of the hull.
/// </summary>
public sealed class FishTrapDef : FishingStationDef
{
    internal static ModSetting<float> LureSpeed = null!;

    // The def the game loaded last, for applying a change to LureSpeed.
    internal static FishTrapDef? Loaded;

    // The XML's PingInterval, which a lure speed of 1 keeps.
    private float _xmlPingInterval;

    public override Thing ToInstance() => new FishTrap(this);

    public override void Normalize()
    {
        base.Normalize();
        Loaded = this;
        SetLureSpeed(LureSpeed.Value);
    }

    /// <summary>
    /// Divides the XML's PingInterval by <paramref name="speed"/>, so fish are lured that many times as often. Traps
    /// read the def's balance at each ping, so placed traps take the new speed from their next ping.
    /// </summary>
    internal void SetLureSpeed(float speed)
    {
        if (_xmlPingInterval == 0f)
        {
            _xmlPingInterval = Balance.PingInterval;
        }
        Balance.PingInterval = _xmlPingInterval / speed;
    }

    /// <summary>
    /// The trap hangs under the hull: it needs a solid hull block above the cursor cell, as the flotation tank
    /// does. Water is not checked here; the trap only works once it is under water.
    /// </summary>
    public override BuildResult CanBuild(GridBase gridBase)
    {
        if (!gridBase.Exists<Block>(CursorManager.LocalCursorGridCoord + Grid2.Up, out var block) || block.IsHollow)
        {
            return BuildResult.Fail(GameStrings.FailRequiresMountableHull);
        }
        return base.CanBuild(gridBase);
    }
}
