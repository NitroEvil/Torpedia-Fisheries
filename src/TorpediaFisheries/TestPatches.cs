#if DEBUG
using HarmonyLib;
using Torpedia;

namespace TorpediaFisheries;

[HarmonyPatch(typeof(SubmarineThing), nameof(SubmarineThing.Assign))]
internal static class TraceCatchOrder
{
    private static void Postfix(SubmarineThing __instance)
    {
        if (__instance is Item { StoredParent: FishTrap trap } item && trap.IsOutput(item))
        {
            TestCommands.Say("trace: order on catch " + (item.Task?.GetType().Name ?? "none"));
        }
    }
}

[HarmonyPatch(typeof(FishingStation), "StoreCatch")]
internal static class TraceLanded
{
    private static void Postfix(FishingStation __instance)
    {
        if (__instance is FishTrap)
        {
            TestCommands.Say("trace: landed");
        }
    }
}

// The popup would block every load after a rebuild.
[HarmonyPatch("Torpedia.Ui.ModsChangedPopup", "OpenIfChanged")]
internal static class LoadPastChangedMods
{
    private static bool Prefix(ref bool __result)
    {
        __result = false;
        return false;
    }
}
#endif
