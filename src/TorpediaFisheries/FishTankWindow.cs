using Brutal.ImGuiApi;
using Brutal.Numerics;
using HarmonyLib;
using Torpedia;
using Torpedia.App;
using Torpedia.Rendering;
using Torpedia.Ui;

namespace TorpediaFisheries;

/// <summary>
/// Shown for a selected tank in place of the storage window (see <see cref="TankWindowInPlaceOfStorage"/>): what the
/// tank holds, how many fish and how much bait it keeps, how far the next birth is, and an order to slaughter fish.
/// </summary>
internal sealed partial class FishTankWindow : HudWindow, IStaticWindow
{
    // The storage window's own slots, with their menus.
    private static readonly Func<StorageController, int, InventorySlot?> _slotOf =
        AccessTools.MethodDelegate<Func<StorageController, int, InventorySlot?>>(AccessTools.Method(typeof(StorageUi), "SlotPresenter"));

    // The dotted line from a window to its device.
    private static readonly Action<float2> _drawDeviceLink =
        AccessTools.MethodDelegate<Action<float2>>(AccessTools.Method(typeof(ManufacturingUi), "DrawStationLink"));

    private static FishTankWindow? _window;

    private FishTank? _tank;

    private int _slaughter = 1;

    // Keep numbers the player is still entering. A low one slaughters fish, so neither counts until it is finished.
    private int? _keep;

    private int? _keepBait;

    private float _drawnHeight;

    private FishTankWindow()
        : base("TorpediaFisheries.FishTankWindow", string.Empty, new float2(360f, 380f), resizable: false, HudDock.Left, bottomDockAllowed: false, 4, defaultOpen: true)
    {
        Scrollbar = false;
    }

    public override bool IsShown => Show && _tank is not null && _tank;

    internal static bool IsOpen => _window?.IsShown ?? false;

    protected override bool TitleChrome => true;

    protected override bool RemembersOpen => false;

    protected override float2 DesignSize => new(base.DesignSize.X, MeasuredDesignHeight > 0f ? MeasuredDesignHeight : base.DesignSize.Y);

    /// <summary>
    /// Shows the window for <paramref name="tank"/>, or hides it for null. Called every frame.
    /// </summary>
    internal static void Present(FishTank? tank)
    {
        if (tank is null && _window is null)
        {
            return;
        }
        _window ??= new FishTankWindow();
        if ((object?)tank != _window._tank)
        {
            _window.ApplyKeep();
        }
        if (tank is not null && (object)tank != _window._tank)
        {
            _window.SetWindowTitle(tank.DisplayName);
            _window._slaughter = 1;
            _window.Show = true;
        }
        _window._tank = tank;
        HudDocks.Register(_window);
    }

    /// <summary>
    /// Reopens the window the player closed when they select the tank again.
    /// </summary>
    internal static void OnTankSelected() => _window?.Reopen();

    // The height drawn last frame, so the window fits its content.
    protected override float MeasureDesignHeight() =>
        _drawnHeight > 0f ? MathF.Ceiling(_drawnHeight / UiMetrics.UiScale) : 0f;

    protected override void DrawBody(in HudFrame frame)
    {
        if (_tank is not { } tank || !tank)
        {
            return;
        }
        float width = ImGui.GetContentRegionAvail().X;
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, (width - 3f * SlotWidgets.Size.X - 2f * ImGui.GetStyle().ItemSpacing.X) * 0.5f));
        DrawSlot(tank, 0, FishTank.LiveFishId, tank.Fish);
        ImGui.SameLine();
        DrawSlot(tank, 1, FishTank.BaitId, tank.Bait);
        ImGui.SameLine();
        DrawSlot(tank, 2, FishTank.FilletId, tank.Fillets);

        string next = tank.BirthsBecomeFillets ? "Next fillets" : "Next fish";
        float widest = 0f;
        foreach (string label in (ReadOnlySpan<string>)["Fish", "Bait", next, "Breeding", "Fish die in"])
        {
            widest = ValueWidgets.Widest(widest, label);
        }
        float column = ValueWidgets.LabelColumn(widest);

        int bait = tank.Bait?.Quantity ?? 0;
        DrawBar("Fish", (float)tank.LivingFish / tank.FishTankDef.MaxFish, $"{tank.LivingFish} / {tank.FishTankDef.MaxFish}", column, width);
        DrawBar("Bait", (float)bait / tank.MaxBait, $"{bait} / {tank.MaxBait}", column, width);
        if (tank.WhyNotBreeding() is { } why)
        {
            ValueWidgets.Row("Breeding", why, DataKind.Plain, ValueWidgets.Tone(ValueTone.Bad), column, fill: true);
            if (tank.SecondsToDeath is { } left)
            {
                ValueWidgets.Row("Fish die in", FishTank.Clock(left), DataKind.Plain, ValueWidgets.Tone(ValueTone.Bad), column, fill: true);
            }
        }
        else
        {
            DrawBar(next, tank.BreedProgress, FishTank.Clock(tank.SecondsToBirth), column, width);
        }

        HeadingWidgets.Heading("Keep");
        int keep = _keep ?? tank.KeepCount;
        if (DrawStepper("KeepFish", "Fish", ref keep, FishTank.MinKeep, tank.FishTankDef.MaxFish))
        {
            _keep = keep;
        }
        int keepBait = _keepBait ?? tank.KeepBait;
        if (DrawStepper("KeepBait", "Bait", ref keepBait, 0, tank.MaxBait))
        {
            _keepBait = keepBait;
        }
        if (!ImGui.IsMouseDown(ImGuiMouseButton.Left) && !ImGui.IsMouseDown(ImGuiMouseButton.Right))
        {
            ApplyKeep();
        }

        HeadingWidgets.Heading("Slaughter");
        int most = tank.MostToSlaughter;
        _slaughter = Math.Clamp(_slaughter, 1, Math.Max(1, most));
        ImGui.BeginDisabled(most == 0);
        DrawStepper("Slaughter", "Fish", ref _slaughter, 1, Math.Max(1, most));
        ImGui.EndDisabled();

        float half = (width - ImGui.GetStyle().ItemSpacing.X) * 0.5f;
        if (ButtonWidgets.DestructiveButton("SlaughterNow", "Slaughter", new float2(half, 0f), most > 0))
        {
            tank.Slaughter(_slaughter);
        }
        Mark("SlaughterButton");
        ImGui.SameLine();
        bool coming = Logistics.IsInbound(tank);
        if (ButtonWidgets.Button("RefillBait", coming ? "Bait on its way" : "Refill bait", new float2(half, 0f), !coming && tank.CanRefillBait))
        {
            tank.RefillBait();
        }
        Mark("RefillBait");

        _drawnHeight = ImGui.GetCursorPosY() + ImGui.GetStyle().WindowPadding.Y;
        _drawDeviceLink(WorldDraw.WorldToScreen(tank.Transform.Position + new float2(0.5f, 0.5f)));
        PumpPress();
    }

    // Debug builds record where each control is and press it for the in-game tests (see TestCommands.cs).
    static partial void Mark(string control);

    static partial void PumpPress();

    /// <summary>
    /// Each slot belongs to one kind of item, whose faint picture it shows while empty. Nothing can be dragged onto it.
    /// </summary>
    private static void DrawSlot(FishTank tank, int slot, string itemId, Item? item)
    {
        if (_slotOf(tank.StorageController, slot) is { } presenter)
        {
            presenter.Bind(tank, slot, null, SpriteIcon.Of(GameBoot.Defs.Find<ThingDef>(itemId)));
            presenter.Draw(item);
        }
    }

    private void ApplyKeep()
    {
        if (_tank is { } tank && tank)
        {
            if (_keep is { } keep)
            {
                tank.ChangeKeepCount(keep - tank.KeepCount);
            }
            if (_keepBait is { } keepBait)
            {
                tank.SetKeepBait(keepBait);
            }
        }
        _keep = null;
        _keepBait = null;
    }

    private static void DrawBar(string label, float fraction, string reading, float column, float width)
    {
        float offset = ValueWidgets.Label(label, column);
        BarWidgets.Bar(fraction, new float2(width - offset, 0f), reading);
    }

    /// <summary>
    /// A label, its leader, and a number box between two arrows at the right edge. True when the player changes it.
    /// </summary>
    private static bool DrawStepper(string id, string label, ref int value, int minimum, int maximum)
    {
        int before = value;
        ImGui.PushID(id);
        float2 arrow = new float2(ImGui.GetFrameHeight());
        float2 box = new float2(2f * arrow.X, 0f);
        // A value row with no value draws the label and leader. It ends one item spacing before the width it reserves,
        // so reserving that much less than the controls take, with no gap after the row, runs the leader up to them.
        ValueWidgets.Row(label, string.Empty, reserveWidth: 2f * arrow.X + box.X + ImGui.GetStyle().ItemSpacing.X, fill: true);
        ImGui.SameLine(0f, 0f);
        if (IconButtonWidgets.IconButton("left", new IconSource(GlyphKind.Arrow, ImGuiDir.Left), arrow))
        {
            value--;
        }
        Mark($"{id}.left");
        ImGui.SameLine();
        value += ButtonWidgets.NumberBox("number", value, minimum, maximum, size: box);
        Mark($"{id}.number");
        ImGui.SameLine();
        if (IconButtonWidgets.IconButton("right", new IconSource(GlyphKind.Arrow), arrow))
        {
            value++;
        }
        Mark($"{id}.right");
        ImGui.PopID();
        value = Math.Clamp(value, minimum, maximum);
        return value != before;
    }
}
