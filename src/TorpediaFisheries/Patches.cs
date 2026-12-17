using Brutal.Numerics;
using HarmonyLib;
using Torpedia;
using Torpedia.Ui;

namespace TorpediaFisheries;

/// <summary>
/// A fishing station counts as operated only while a crew member works it; a trap counts as operated while
/// <see cref="FishTrap.IsWorking"/>, so the base loop takes bait, lures and lands catches with nobody there.
/// </summary>
[HarmonyPatch(typeof(FishingStation), nameof(FishingStation.IsOperated), MethodType.Getter)]
internal static class TrapIsOperated
{
    private static void Postfix(FishingStation __instance, ref bool __result)
    {
        if (__instance is FishTrap trap)
        {
            __result = trap.IsWorking;
        }
    }
}

/// <summary>
/// A rod's bait hangs from the rod tip; a trap's sits in the middle of its two cells, so fish come to the trap itself.
/// </summary>
[HarmonyPatch(typeof(FishingStation), nameof(FishingStation.TipPoint), MethodType.Getter)]
internal static class TrapMouth
{
    private static void Postfix(FishingStation __instance, ref float2 __result)
    {
        if (__instance is FishTrap)
        {
            __result = __instance.Transform.Position + new float2(0.5f, 0f);
        }
    }
}

/// <summary>
/// Every fishing station is a crew station; a trap takes no crew, so it is left out of the stations list.
/// </summary>
[HarmonyPatch(typeof(StationsUi), "IsStation")]
internal static class TrapIsNoStation
{
    private static void Postfix(Device device, ref bool __result) => __result &= device is not FishTrap;
}

/// <summary>
/// The game places a hooked fish on the end of the line each frame. A fish hooked by a trap swims the rest of the
/// way in instead: it faces the trap and moves towards it at the trap's <see cref="FishingStation.ReelSpeed"/>,
/// with its velocity set so its tail beats. A hooked fish senses no threats, so the hull does not turn it away.
/// </summary>
[HarmonyPatch(typeof(Creature), "DragTo")]
internal static class HookedFishSwimsIn
{
    private static void Prefix(Creature __instance, IFishingLure ____lure, ref float2 target)
    {
        if (____lure is not FishTrap trap)
        {
            return;
        }
        float2 position = __instance.Transform.Position;
        float2 toTrap = target - position;
        float distance = toTrap.Length();
        if (distance <= TrapLandsFishOnArrival.ArrivalDistance)
        {
            return;
        }
        float2 direction = toTrap / distance;
        float speed = trap.ReelSpeed;
        __instance.Heading = new float3(direction, 0f);
        __instance.Velocity = direction * speed;
        __instance.UpdateSpriteRotation();
        target = position + direction * MathF.Min(distance, speed * GameTime.DeltaTime);
    }
}

/// <summary>
/// A fishing station lands its catch once the line is in. A trap has next to no line, so it waits until the hooked
/// fish has swum in (see <see cref="HookedFishSwimsIn"/>).
/// </summary>
[HarmonyPatch(typeof(FishingStation), "LandTheCatch")]
internal static class TrapLandsFishOnArrival
{
    internal const float ArrivalDistance = 0.3f;

    private static bool Prefix(FishingStation __instance, Creature ____hooked) =>
        __instance is not FishTrap
        || !____hooked
        || (____hooked.Transform.Position - __instance.LurePoint).Length() <= ArrivalDistance;
}
