using Torpedia;

namespace TorpediaFisheries;

/// <summary>
/// A fishing station that fishes by itself while under water (see <see cref="TrapIsOperated"/>): the base cast,
/// lure, hook and land loop runs with the bait at the trap (see <see cref="TrapMouth"/>). A lured fish swims to
/// the trap, is hooked a little way out, swims the rest of the way in (see <see cref="HookedFishSwimsIn"/>) and is
/// landed as a live fish in the output slots (see <see cref="TrapLandsLiveFish"/>). One bait per catch. Bait is loaded by hand, by stowing or "Refill bait",
/// as on the fishing station.
/// </summary>
public sealed class FishTrap : FishingStation
{
    private static readonly GameString _collectCatch = GameString.GetOrCreate("Fisheries.CollectCatch", "Collect Catch");

    private int _fullIndex = -1;

    public FishTrap(FishTrapDef def)
        : base(def)
    {
    }

    /// <summary>
    /// Intact and in open water. Out of the water the trap holds its bait and does nothing.
    /// </summary>
    public bool IsWorking => !IsDestroying && !IsDisabledByDamage && IsBodyInOpenSea;

    public override void Initialise()
    {
        base.Initialise();
        _fullIndex = FindHandleIndex("Full");
        ShowCatch();
    }

    public override bool EachFrame()
    {
        bool running = base.EachFrame();
        ShowCatch();
        return running;
    }

    /// <summary>
    /// Crew fetch free food and ingredients unasked, and a swimmer at the trap scares the fish away. Collect Catch does
    /// not ask this.
    /// </summary>
    public override bool CanGive(Item item) => false;

    /// <summary>
    /// Hides the operator entries, since nobody works a trap.
    /// </summary>
    public override InteractionResult OnInteraction(InteractionObject interaction, bool doInteraction = false) =>
        interaction.Interaction is Interaction.Operate or Interaction.Assign or Interaction.Unassign
            ? InteractionResult.Hide
            : base.OnInteraction(interaction, doInteraction);

    /// <summary>
    /// Adds "Collect Catch" beside "Refill Bait": a one-time order for a hauler to take what is in the output slots
    /// now and stow it aboard. The bait stays in the trap. Greyed out while that order is under way.
    /// </summary>
    public override void DrawContextMenu(InteractionSection section)
    {
        base.DrawContextMenu(section);
        if (IsWrecked || !Interactions.DrawsIn(ContextRow.RefillBait, this, section))
        {
            return;
        }
        bool hasCatch = false;
        bool canOrder = false;
        for (int i = 0; i < OutputSlotCount; i++)
        {
            if (OutputItem(i) is { } item)
            {
                hasCatch = true;
                canOrder |= item.Task == null;
            }
        }
        DisabledReasonKind blocked = canOrder ? DisabledReasonKind.None : hasCatch ? DisabledReasonKind.TargetBusy : DisabledReasonKind.StorageEmpty;
        if (!Interactions.ReasonedRow(_collectCatch, selected: false, new DisabledReason(blocked, this)))
        {
            return;
        }
        InteractionPanel.Clear();
        CollectCatch();
    }

    internal void CollectCatch()
    {
        for (int i = 0; i < OutputSlotCount; i++)
        {
            if (OutputItem(i) is { Task: null } item)
            {
                StowTask.Create(item);
            }
        }
    }

    private void ShowCatch()
    {
        if (_fullIndex < 0)
        {
            return;
        }
        bool full = false;
        for (int i = 0; i < OutputSlotCount && !full; i++)
        {
            full = OutputItem(i) is not null;
        }
        // One or the other: the two drawings share an outline, so drawing both would thicken its edges.
        Sprites![_fullIndex].Enabled = full;
        Sprites[0].Enabled = !full;
    }
}
