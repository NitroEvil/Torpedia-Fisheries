#if DEBUG
using System.Linq.Expressions;
using System.Reflection;
using Brutal.ImGuiApi.Abstractions;
using Torpedia;
using Torpedia.App;
using Torpedia.Commands;

namespace TorpediaFisheries;

/// <summary>
/// Console commands the in-game tests drive the game with.
/// </summary>
internal static class TestCommands
{
    private static GridBase Vessel => GameManager.PlayerGridBase;

    private static FishTrap? Trap => Vessel.Devices.OfType<FishTrap>().FirstOrDefault();

    internal static void Say(string text) => Brutal.Logging.DefaultCategory.Log.Info("fisheries test: " + text, nameof(Say), nameof(TestCommands), 0);

    internal static void Register(object owner)
    {
        foreach (MethodInfo method in typeof(TestCommands).GetMethods(BindingFlags.Static | BindingFlags.NonPublic))
        {
            if (method.GetCustomAttribute<TerminalActionAttribute>() is not null)
            {
                Type type = Expression.GetDelegateType([.. method.GetParameters().Select(parameter => parameter.ParameterType), typeof(void)]);
                GameConsole.Terminal.Register(method.CreateDelegate(type), owner);
            }
        }
    }

    [TerminalAction("fishplace", "put a finished fish trap in the lowest cell the build tool accepts")]
    private static void Place()
    {
        FishTrapDef def = Find<FishTrapDef>("Fisheries.FishTrap");
        for (int y = 0; y < (int)Vessel.GridSize.Y; y++)
        {
            for (int x = 0; x < (int)Vessel.GridSize.X; x++)
            {
                LocalGridCoord cell = new(x, y);
                if (CursorManager.CanBuildAt(def, Vessel, cell).CanBuild && ThingCreator.Create(Vessel, cell, def) is FishTrap trap)
                {
                    Say("place: built " + Describe(trap));
                    return;
                }
            }
        }
        Say("place: refused, no cell takes a trap");
    }

    [TerminalAction("fishnofood", "delete all food in the world, whoever holds it")]
    private static void NoFood()
    {
        List<Item> food = [];
        ReadOnlySpan<int> slots = Items.DensePool.ActiveSlots;
        for (int i = 0; i < slots.Length; i++)
        {
            if (Items.DensePool.AtSlot(slots[i]) is Food item)
            {
                food.Add(item);
            }
        }
        food.ForEach(item => item.OnDestroy());
        Say($"nofood: {food.Count} deleted");
    }

    [TerminalAction("fishbait", "put bait straight into the trap: fishbait <count>")]
    private static void Bait(int count)
    {
        if (Trap is not { } trap)
        {
            Say("bait: no trap");
            return;
        }
        Item bait = ThingCreator.Create(Vessel, trap.LocalGridCoord, Find<ItemDef>("Bait"));
        bait.Quantity = count;
        Say($"bait: {trap.SetInStorage(bait)} " + Describe(trap));
    }

    [TerminalAction("fishlure", "set the lure speed past what the mod setting allows: fishlure <speed>")]
    private static void Lure(float speed)
    {
        FishTrapDef.Loaded!.SetLureSpeed(speed);
        Say($"lure: {speed}");
    }

    [TerminalAction("fishcollect", "order the catch collected, as Collect Catch does")]
    private static void Collect()
    {
        Trap?.CollectCatch();
        State("collect");
    }

    [TerminalAction("fishstate", "print the trap's state")]
    private static void State() => State("state");

    private static void State(string label) => Say($"{label}: " + (Trap is { } trap ? Describe(trap) : "no trap"));

    private static string Describe(FishTrap trap)
    {
        Item? caught = trap.OutputItem(0);
        int bait = trap.StoredItems.Where(item => !trap.IsOutput(item)).Sum(item => item.Quantity);
        return $"trap id={trap.ReferenceId} at={trap.Transform.Position.X:0.0},{trap.Transform.Position.Y:0.0} working={trap.IsWorking} bait={bait} catch={(caught is null ? "none" : $"{caught.Quantity}x{caught.ThingDef.Id}")} order={caught?.Task?.GetType().Name ?? "none"}";
    }

    private static T Find<T>(string id) where T : ThingDef => (T)GameBoot.Defs.Find<ThingDef>(id);
}
#endif
