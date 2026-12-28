using System.Reflection;
using Brutal.Numerics;
using HarmonyLib;
using Torpedia;
using Torpedia.App;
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

/// <summary>
/// A trap lands one live fish; a crewed fishing station fillets its catch on the spot.
/// </summary>
[HarmonyPatch(typeof(FishingStation), "StoreCatch")]
internal static class TrapLandsLiveFish
{
    private static void Prefix(FishingStation __instance, ref ResourceDef resource, ref int quantity)
    {
        if (__instance is FishTrap)
        {
            resource = (FoodDef)GameBoot.Defs.Find<ThingDef>(FishTank.LiveFishId);
            quantity = 1;
        }
    }
}

/// <summary>
/// A live fish's spoilage is how close it is to dead, at rancid. It stands still in a working trap, which is under
/// water, and in a powered tank it goes back down, unless the fish is already dead.
/// </summary>
[HarmonyPatch(typeof(Food), nameof(Food.AdvanceSpoilage))]
internal static class LiveFishSpoilage
{
    private static bool Prefix(Food __instance, float gameSeconds)
    {
        if (__instance.ThingDef.Id != FishTank.LiveFishId)
        {
            return true;
        }
        switch (__instance.StoredParent)
        {
            case FishTrap { IsWorking: true }:
                return false;
            case FishTank { IsOnAndPowered: true } when !__instance.IsRancid:
                __instance.Spoilage -= gameSeconds / __instance.ShelfLifeSeconds;
                return false;
            default:
                return true;
        }
    }
}

/// <summary>
/// The game leaves food spoilage off, which no live fish may depend on: they run out of time either way.
/// </summary>
[HarmonyPatch(typeof(Food), nameof(Food.EachFrame))]
internal static class LiveFishDieWithSpoilageOff
{
    private static void Postfix(Food __instance, bool __result)
    {
        if (__result && !Food.Spoils && __instance.ThingDef.Id == FishTank.LiveFishId && __instance.OwnedByPlayerVessel)
        {
            __instance.AdvanceSpoilage(GameTime.DeltaTime);
        }
    }
}

/// <summary>
/// Crew never choose a live fish to eat.
/// </summary>
[HarmonyPatch(typeof(FoodMatrix), nameof(FoodMatrix.MayEat))]
internal static class NobodyMayEatLiveFish
{
    private static void Postfix(FoodDef food, ref bool __result) => __result &= food.Id != FishTank.LiveFishId;
}

/// <summary>
/// The same for the food a crew member carries, in case <see cref="FoodMatrix.MayEat"/> is inlined into its caller.
/// </summary>
[HarmonyPatch(typeof(Human), "MayEatOwn")]
internal static class NobodyEatsOwnLiveFish
{
    private static void Postfix(Food food, ref bool __result) => __result &= food.ThingDef.Id != FishTank.LiveFishId;
}

/// <summary>
/// The player's Eat order does not ask <see cref="FoodMatrix.MayEat"/>.
/// </summary>
[HarmonyPatch(typeof(Food), nameof(Food.OnInteraction))]
internal static class NoEatOrderForLiveFish
{
    private static bool Prefix(Food __instance, InteractionObject interaction, ref InteractionResult __result)
    {
        if (interaction.Interaction != Interaction.Eat || __instance.ThingDef.Id != FishTank.LiveFishId)
        {
            return true;
        }
        __result = InteractionResult.Hide;
        return false;
    }
}

/// <summary>
/// A fish butchered by hand makes as many fillets as one slaughtered in a tank. The game copies each hand recipe's
/// yield from its def when it builds the recipes.
/// </summary>
[HarmonyPatch(typeof(HandCrafting), nameof(HandCrafting.Build))]
internal static class ButcheringFollowsTheFilletSetting
{
    private static void Prefix() =>
        ((ItemDef)GameBoot.Defs.Find<ThingDef>(FishTank.FilletId)).Crafting.ItemsMade = FishTankDef.FilletsPerFish.Value;
}

/// <summary>
/// Dead fish are not butchered.
/// </summary>
[HarmonyPatch(typeof(HandCrafting), nameof(HandCrafting.Batches))]
internal static class NoButcheringDeadFish
{
    private static void Postfix(Item item, ref int __result)
    {
        if (item is Food { IsRancid: true } && item.ThingDef.Id == FishTank.LiveFishId)
        {
            __result = 0;
        }
    }
}

/// <summary>
/// The game stows food in the nearest working fridge and bait in storage. A live fish goes to a tank with room first,
/// and so does bait while a tank wants it (see <see cref="FishTank.KeepBait"/>).
/// </summary>
[HarmonyPatch(typeof(StowTask), nameof(StowTask.FindStorageFor))]
internal static class FishAndBaitGoToATank
{
    private static bool Prefix(Item item, ref IStorage? __result)
    {
        if (item.ThingDef.Id is not (FishTank.LiveFishId or FishTank.BaitId))
        {
            return true;
        }
        FishTank? tank = IStorage.Nearest(item, (GameManager.PlayerGridBase ?? item.Parent)!,
            (FishTank candidate) => candidate.IsOnAndPowered && candidate.StorageController.AutoStow
                && (item.ThingDef.Id == FishTank.LiveFishId || candidate.WantsBait));
        __result = tank;
        return tank is null;
    }
}

/// <summary>
/// The game moves only an item's first sprite in front of whoever carries it. A live fish is built from several, so
/// the others follow the first.
/// </summary>
[HarmonyPatch]
internal static class CarriedFishStaysWhole
{
    private static IEnumerable<MethodBase> TargetMethods() =>
    [
        AccessTools.Method(typeof(Item), nameof(Item.SetCarriedSortingOrder)),
        AccessTools.Method(typeof(Item), nameof(Item.ClearCarriedSortingOrder)),
        AccessTools.Method(typeof(Item), "FollowCarrierLayer"),
    ];

    private static void Postfix(Item __instance)
    {
        if (__instance.ThingDef.Id != FishTank.LiveFishId || __instance.Sprites is not { } sprites)
        {
            return;
        }
        for (int i = 1; i < sprites.Length; i++)
        {
            sprites[i].SetSorting(sprites[0].Layer, sprites[0].SortingOrder + i);
        }
    }
}

/// <summary>
/// Every storage window presentation passes through here; a fish tank gets its own window instead.
/// </summary>
[HarmonyPatch(typeof(StorageUi), "Present")]
internal static class TankWindowInPlaceOfStorage
{
    private static void Prefix(ref Thing? subject)
    {
        FishTankWindow.Present(subject as FishTank);
        if (subject is FishTank)
        {
            subject = null;
        }
    }
}
