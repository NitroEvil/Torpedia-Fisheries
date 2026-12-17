using Torpedia;

namespace TorpediaFisheries;

/// <summary>
/// The XML tag &lt;FishTrap&gt;: a fishing station that works with no crew, fixed to the outside of the hull.
/// </summary>
public sealed class FishTrapDef : FishingStationDef
{
    public override Thing ToInstance() => new FishTrap(this);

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
