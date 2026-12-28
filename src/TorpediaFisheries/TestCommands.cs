#if DEBUG
using System.Linq.Expressions;
using System.Reflection;
using Brutal.ImGuiApi;
using Brutal.ImGuiApi.Abstractions;
using Brutal.Numerics;
using Torpedia;
using Torpedia.App;
using Torpedia.Commands;
using Torpedia.Rendering;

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

    private static Refrigerator? Fridge => Vessel.Devices.OfType<Refrigerator>().FirstOrDefault(device => device is not FishTank);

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

    [TerminalAction("fishfillets", "set the Fillets per fish mod setting: fishfillets <1..6>")]
    private static void Fillets(int count)
    {
        FishTankDef.FilletsPerFish.Value = count;
        Say($"fillets: {count}");
    }

    [TerminalAction("fishcollect", "order the catch collected, as Collect Catch does")]
    private static void Collect()
    {
        Trap?.CollectCatch();
        State("collect");
    }

    [TerminalAction("fishstate", "print the trap's state")]
    private static void State() => State("state");

    private static FishTank? Tank => Vessel.Devices.OfType<FishTank>().FirstOrDefault();

    [TerminalAction("fishtankplace", "clear a space, put a finished fish tank in it and run cable to it")]
    private static void PlaceTank()
    {
        FishTankDef def = Find<FishTankDef>("Fisheries.FishTank");
        if (Build(def, _ => true, Clear) is not FishTank tank)
        {
            Say("tankplace: refused, no cell takes a tank");
            return;
        }
        Wire(tank.LocalGridCoord);
        Say($"tankplace: built at {tank.LocalGridCoord}");
    }

    [TerminalAction("fishfridge", "put a finished refrigerator on the tank's deck and run cable from it to the tank")]
    private static void PlaceFridge()
    {
        if (Build(Find<StructureDef>("Refrigerator"), built => built.LocalGridCoord.Y == Tank?.LocalGridCoord.Y, Clear) is not { } fridge)
        {
            Say("fridge: refused");
            return;
        }
        Wire(fridge.LocalGridCoord, Tank!.LocalGridCoord.X - fridge.LocalGridCoord.X);
        Say($"fridge: built at {fridge.LocalGridCoord}");
    }

    [TerminalAction("fishfridgestate", "print whether the refrigerator has power")]
    private static void FridgeState() => Say($"fridgestate: powered={Fridge?.IsOnAndPowered ?? false}");

    [TerminalAction("fishtankput", "put items straight into the tank: fishtankput <def id> <count>")]
    private static void Put(string defId, int count)
    {
        if (Tank is not { } tank)
        {
            Say("tankput: no tank");
            return;
        }
        Item item = ThingCreator.Create(Vessel, tank.LocalGridCoord, Find<ItemDef>(defId));
        ((Stackable)item).Quantity = count;
        bool takes = tank.CanTakeItem(item);
        if (takes)
        {
            tank.SetInStorage(item);
        }
        Say($"tankput: {takes} " + Describe(tank));
    }

    [TerminalAction("fishtankkeep", "change the tank's keep count: fishtankkeep <delta>")]
    private static void Keep(int delta)
    {
        Tank?.ChangeKeepCount(delta);
        TankState("tankkeep");
    }

    [TerminalAction("fishtankkeepbait", "set how much bait the tank keeps: fishtankkeepbait <amount>")]
    private static void KeepBait(int amount)
    {
        Tank?.SetKeepBait(amount);
        TankState("tankkeepbait");
    }

    [TerminalAction("fishtankslaughter", "slaughter fish in the tank: fishtankslaughter <count>")]
    private static void Slaughter(int count)
    {
        Tank?.Slaughter(count);
        TankState("tankslaughter");
    }

    [TerminalAction("fishtankselect", "click the tank")]
    private static void SelectTank()
    {
        CursorManager.Instance.ClearSelectedStructure();
        CursorManager.Instance.SelectStructure(Tank!);
        Say("tankselect: done");
    }

    [TerminalAction("fishtankpress", "click a control of the tank's window: fishtankpress <name> [right]")]
    private static void Press(string name, string button = "left") => FishTankWindow.Press(name, button == "right" ? ImGuiMouseButton.Right : ImGuiMouseButton.Left);

    [TerminalAction("fishdrop", "drop items beside the refrigerator, or the tank, with no order: fishdrop <def id> <count>")]
    private static void Drop(string defId, int count)
    {
        Item item = ThingCreator.Create(Vessel, Fridge?.LocalGridCoord ?? Tank!.LocalGridCoord, Find<ItemDef>(defId));
        ((Stackable)item).Quantity = count;
        Say($"drop: {defId} would go to {StowTask.FindStorageFor(item)?.GetType().Name ?? "nothing"}");
    }

    [TerminalAction("fishtankpower", "switch the tank on or off: fishtankpower <0|1>")]
    private static void Power(int on)
    {
        if (Tank is { } tank)
        {
            tank.IsOn = on != 0;
        }
        TankState("tankpower");
    }

    [TerminalAction("fishtankbreed", "set the hours a birth takes with two fish: fishtankbreed <hours>")]
    private static void BreedHours(float hours)
    {
        Find<FishTankDef>("Fisheries.FishTank").BreedHours = hours;
        Say($"tankbreed: {hours}");
    }

    [TerminalAction("fishtankage", "set the spoilage of the tank's fish: fishtankage <0..1>")]
    private static void Age(float spoilage)
    {
        if (Tank?.Fish is { } fish)
        {
            fish.Spoilage = spoilage;
        }
        TankState("tankage");
    }

    [TerminalAction("fishspoils", "turn the game's food spoilage on or off: fishspoils <0|1>")]
    private static void Spoils(int on)
    {
        Food.Spoils = on != 0;
        Say($"spoils: {Food.Spoils}");
    }

    [TerminalAction("fishstow", "drop items beside the refrigerator, or the tank, and order them stowed: fishstow <def id> <count>")]
    private static void Stow(string defId, int count)
    {
        if (Tank is not { } tank)
        {
            Say("stow: no tank");
            return;
        }
        Item item = ThingCreator.Create(Vessel, Fridge?.LocalGridCoord ?? tank.LocalGridCoord, Find<ItemDef>(defId));
        ((Stackable)item).Quantity = count;
        // Food has a storage search of its own; bait is ordered into the tank, as the Stow row does.
        StowTask.Create(item, storage: item is Food ? null! : tank);
        Say($"stow: {defId} to {(item is Food ? StowTask.FindStorageFor(item)?.GetType().Name ?? "nothing" : "FishTank")}");
    }

    [TerminalAction("fishbutcher", "give a crew member a live fish of the given spoilage and order it butchered: fishbutcher <0..1>")]
    private static void Butcher(float spoilage)
    {
        Human crew = Vessel.CrewView.ToArray().First(human => !human.IsDead);
        Food fish = (Food)ThingCreator.Create(Vessel, crew.LocalGridCoord, Find<ItemDef>(FishTank.LiveFishId));
        fish.Spoilage = spoilage;
        HandRecipe recipe = HandCrafting.Recipes.ToArray().First(r => r.Ingredient?.Id == FishTank.LiveFishId);
        int batches = HandCrafting.Batches(in recipe, fish);
        if (batches > 0)
        {
            CraftTask.Create(fish, in recipe, batches, crew);
        }
        Say($"butcher: batches={batches} fillets={Total(FishTank.FilletId)}");
    }

    [TerminalAction("fisheat", "give every crew member a live fish and print whether any would eat it")]
    private static void Eat()
    {
        FoodDef def = Find<FoodDef>(FishTank.LiveFishId);
        int willing = 0;
        foreach (Human human in Vessel.CrewView.ToArray())
        {
            Food fish = (Food)ThingCreator.Create(Vessel, human.LocalGridCoord, def);
            human.PutInHand(fish);
            willing += FoodMatrix.MayEat(human, def) || human.OwnMeal() == fish || Items.BestEdible(new SpacialGrid(human), human) is { ThingDef.Id: FishTank.LiveFishId } ? 1 : 0;
        }
        Say($"eat: willing={willing}");
    }

    [TerminalAction("fishcount", "count an item in the world: fishcount <def id>")]
    private static void Count(string defId) => Say($"count: {defId}={Total(defId)}");

    [TerminalAction("fishtankstate", "print the tank's state")]
    private static void TankState() => TankState("tankstate");

    private static void TankState(string label) => Say($"{label}: " + (Tank is { } tank ? Describe(tank) : "no tank"));

    private static string Describe(FishTank tank)
    {
        Food? fish = tank.Fish;
        int bubbles = Enumerable.Range(0, 12).Count(i => tank.Sprites![tank.FindHandleIndex($"Bubble{i}")].Enabled);
        TankSchool school = tank.School;
        // The tank's own picture and the water's surface come first.
        float widest = tank.Sprites!.Skip(2).Max(sprite => MathF.Abs(sprite.CachedTransform.LocalScale.X));
        return $"tank id={tank.ReferenceId} powered={tank.IsOnAndPowered} fish={fish?.Quantity ?? 0} dead={fish?.IsRancid ?? false} spoil={fish?.Spoilage ?? 0:0.000} bait={tank.Bait?.Quantity ?? 0} keep={tank.KeepCount} wanted={tank.KeepBait} fillets={tank.Fillets?.Quantity ?? 0} stacks={tank.StoredItems.Count} progress={tank.BreedProgress:0.000} filters={string.Join(',', tank.StorageController.StorageTypes.Select(element => element.Item.Id))} window={FishTankWindow.IsOpen} why=[{tank.WhyNotBreeding()}] dies={(tank.SecondsToDeath is { } left ? FishTank.Clock(left) : "never")} widest={widest:0.000} inhand={InHand()} bubbles={bubbles} drawn={school.Drawn} bellyup={school.BellyUp} turns={school.Turns} x={school.FirstX:0.000}";
    }

    /// <summary>
    /// Whether every part of a carried live fish is drawn at the same depth as its body.
    /// </summary>
    private static string InHand()
    {
        ReadOnlySpan<int> slots = Items.DensePool.ActiveSlots;
        for (int i = 0; i < slots.Length; i++)
        {
            if (Items.DensePool.AtSlot(slots[i]) is Food { StoredParent: Human } fish && fish.ThingDef.Id == FishTank.LiveFishId)
            {
                SpriteVisual[] parts = fish.Sprites!;
                return Enumerable.Range(1, parts.Length - 1).All(part => parts[part].Layer == parts[0].Layer && parts[part].SortingOrder == parts[0].SortingOrder + part) ? "whole" : "split";
            }
        }
        return "none";
    }

    private static int Total(string defId)
    {
        int total = 0;
        ReadOnlySpan<int> slots = Items.DensePool.ActiveSlots;
        for (int i = 0; i < slots.Length; i++)
        {
            if (Items.DensePool.AtSlot(slots[i]) is Stackable item && item.ThingDef.Id == defId)
            {
                total += item.Quantity;
            }
        }
        return total;
    }

    // The ship's own cables are up to three cells to either side.
    private static void Wire(LocalGridCoord cell, int reach = 4)
    {
        StructureDef cable = Find<StructureDef>("Cable");
        for (int x = -3; x <= reach; x++)
        {
            Grid2 grid = (Grid2)cell + new Grid2(x, 0);
            if (!Vessel.GetAllStructures(grid).Any(structure => structure is Cable))
            {
                ThingCreator.Create(Vessel, (LocalGridCoord)grid, cable);
            }
        }
    }

    /// <summary>
    /// The starter ship has no free space two cells square, so the beds and stores in the way go.
    /// </summary>
    private static void Clear(LocalGridCoord cell)
    {
        foreach (Grid2 offset in new Grid2[] { new(0, 0), new(1, 0), new(0, 1), new(1, 1) })
        {
            foreach (Structure structure in Vessel.GetAllStructures((Grid2)cell + offset).Where(structure => structure is Bed or Storage or StowPoint).ToArray())
            {
                structure.OnDestroy();
            }
        }
    }

    private static Structure? Build(StructureDef def, Func<Structure, bool> accept, Action<LocalGridCoord>? clear = null)
    {
        for (int y = 0; y < (int)Vessel.GridSize.Y; y++)
        {
            for (int x = 0; x < (int)Vessel.GridSize.X; x++)
            {
                LocalGridCoord cell = new(x, y);
                clear?.Invoke(cell);
                if (!CursorManager.CanBuildAt(def, Vessel, cell).CanBuild || ThingCreator.Create(Vessel, cell, def) is not Structure built)
                {
                    continue;
                }
                if (accept(built))
                {
                    return built;
                }
                built.OnDestroy();
            }
        }
        return null;
    }

    private static void State(string label) => Say($"{label}: " + (Trap is { } trap ? Describe(trap) : "no trap"));

    private static string Describe(FishTrap trap)
    {
        Item? caught = trap.OutputItem(0);
        int bait = trap.StoredItems.Where(item => !trap.IsOutput(item)).Sum(item => item.Quantity);
        return $"trap id={trap.ReferenceId} at={trap.Transform.Position.X:0.0},{trap.Transform.Position.Y:0.0} working={trap.IsWorking} bait={bait} catch={(caught is null ? "none" : $"{caught.Quantity}x{caught.ThingDef.Id}")} order={caught?.Task?.GetType().Name ?? "none"} spoil={(caught as Food)?.Spoilage ?? 0:0.000}";
    }

    private static T Find<T>(string id) where T : ThingDef => (T)GameBoot.Defs.Find<ThingDef>(id);
}

/// <summary>
/// Clicks a control by feeding ImGui's input queue, with the move, button down and button up on separate frames.
/// </summary>
internal sealed partial class FishTankWindow
{
    // The screen position of each control's centre, as last drawn.
    private static readonly Dictionary<string, float2> _controls = [];

    private static (string Name, ImGuiMouseButton Button)? _press;

    private static int _pressFrame;

    internal static void Press(string name, ImGuiMouseButton button)
    {
        if (!IsOpen || !_controls.ContainsKey(name))
        {
            TestCommands.Say($"press: {name} not shown");
            return;
        }
        _press = (name, button);
        _pressFrame = 0;
    }

    static partial void Mark(string control) => _controls[control] = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) * 0.5f;

    static partial void PumpPress()
    {
        if (_press is not var (name, button))
        {
            return;
        }
        ImGuiIOPtr io = ImGui.GetIO();
        float2 at = _controls[name];
        // Sent every frame, so the real cursor does not take the press elsewhere.
        io.AddMousePosEvent(at.X, at.Y);
        switch (_pressFrame++)
        {
            case 1:
                io.AddMouseButtonEvent((int)button, true);
                break;
            case 2:
                io.AddMouseButtonEvent((int)button, false);
                break;
            // A frame after the release, so the window has acted on it.
            case 4:
                _press = null;
                TestCommands.Say($"press: {name} done");
                break;
        }
    }
}
#endif
