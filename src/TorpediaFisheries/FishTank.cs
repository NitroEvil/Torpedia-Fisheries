using Brutal.Numerics;
using Torpedia;
using Torpedia.App;
using Torpedia.Ui;

namespace TorpediaFisheries;

/// <summary>
/// A fridge that takes only live fish and bait. While on and powered, two or more living fish with bait breed, faster
/// the more there are. A fish born above <see cref="KeepCount"/> becomes fillets, and so does any the tank holds above
/// it. Living fish in a powered tank recover rather than spoil (see <see cref="LiveFishSpoilage"/>).
/// </summary>
public sealed class FishTank : Refrigerator
{
    internal const string LiveFishId = "Fisheries.LiveFish";

    internal const string BaitId = "Bait";

    internal const string FilletId = "FishFillet";

    internal const int MinKeep = 2;

    private const int _defaultKeep = 10;

    private const int _defaultKeepBait = 10;

    private const int _bubbleCount = 12;

    // Cells from the tank's origin.
    private const float _surfaceX = 0.496f;

    private const float _surfaceY = 1.016f;

    private const float _bubblesPopAt = 1f;

    // The air stone and the mouth of the pipe.
    private static readonly (float X, float Y)[] _vents = [(-0.08f, 0.08f), (1.17f, 0.3f)];

    private readonly int[] _bubbles = new int[_bubbleCount];

    private int _surface = -1;

    private float _breedProgress;

    private TankSchool? _school;

    public FishTank(FishTankDef def)
        : base(def)
    {
        FishTankDef = def;
        KeepCount = Math.Min(_defaultKeep, def.MaxFish);
    }

    public FishTankDef FishTankDef { get; }

    internal int KeepCount { get; private set; }

    /// <summary>
    /// While the tank holds less bait than this, bait is stowed here before storage and crew fetch more unasked.
    /// </summary>
    internal int KeepBait { get; private set; } = _defaultKeepBait;

    internal int MaxBait => Bait?.MaxQuantity ?? ((StackableDef)BaitDef).ResolvedMaxQuantity;

    internal bool WantsBait => IsOnAndPowered && (Bait?.Quantity ?? 0) < KeepBait;

    internal bool CanRefillBait => Bait is not { FreeQuantity: <= 0 };

    internal float BreedProgress => _breedProgress;

    internal TankSchool School => _school!;

    internal Food? Fish => Stored(LiveFishId) as Food;

    internal Stackable? Bait => Stored(BaitId) as Stackable;

    internal Stackable? Fillets => Stored(FilletId) as Stackable;

    private static ItemDef BaitDef => (ItemDef)GameBoot.Defs.Find<ThingDef>(BaitId);

    private bool HasFilletRoom => FilletRoom >= FishTankDef.FilletsPerFish.Value;

    private int FilletRoom => Fillets is { } fillets ? fillets.FreeQuantity
        : StoredItems.Count < MaxStorableAmount ? ((StackableDef)GameBoot.Defs.Find<ThingDef>(FilletId)).ResolvedMaxQuantity
        : 0;

    internal int LivingFish => Fish is { IsRancid: false } fish ? fish.Quantity : 0;

    public override void Initialise()
    {
        base.Initialise();
        ResolveHandleTransforms();
        _school = new TankSchool(this);
        for (int i = 0; i < _bubbles.Length; i++)
        {
            _bubbles[i] = FindHandleIndex($"Bubble{i}");
        }
        _surface = FindHandleIndex("Surface");
        ShowContents();
    }

    /// <summary>
    /// A fridge lists every food; a tank lists what it takes.
    /// </summary>
    public override void OnVesselRegistered(GridBase vessel)
    {
        base.OnVesselRegistered(vessel);
        StorageController.StorageTypes.RemoveAll(element => element.Item.Id is not (LiveFishId or BaitId));
        StorageController.Register(BaitDef);
        StorageController.Sort();
        StorageController.Deserialize();
    }

    public override bool CanTakeItem(Item item) =>
        item && item.ThingDef.Id is LiveFishId or BaitId && StorageController.IsEnabled(item.DefHash) && RoomFor(item) > 0
        // Dead fish merged with living ones would average out as alive.
        && item is not Food { IsRancid: true } && !(item.ThingDef.Id == LiveFishId && Fish is { IsRancid: true });

    /// <summary>
    /// Crew and other devices do not help themselves to a tank's bait, or two tanks would fetch it from each other.
    /// </summary>
    public override bool CanGive(Item item) => item.ThingDef.Id != BaitId && base.CanGive(item);

    public override void OnSelected()
    {
        base.OnSelected();
        FishTankWindow.OnTankSelected();
    }

    /// <summary>
    /// Splits off what does not fit before the game stores the item: it would put the rest of a stack in another slot,
    /// which is the one for the fillets.
    /// </summary>
    public override bool SetInStorage(Item item)
    {
        if (item is Stackable stackable && stackable.ThingDef.Id is LiveFishId or BaitId && !ReferenceEquals(stackable.StoredParent, this))
        {
            int room = RoomFor(stackable);
            if (room > 0 && stackable.Quantity > room)
            {
                stackable.Split(stackable.Quantity - room);
            }
        }
        return base.SetInStorage(item);
    }

    public override bool OnDeviceTick()
    {
        if (!base.OnDeviceTick())
        {
            Logistics.Report(this, []);
            return false;
        }
        if (WantsBait)
        {
            Logistics.Report(this, [new NeedRequest(BaitDef.Hash, KeepBait - (Bait?.Quantity ?? 0))]);
        }
        else
        {
            Logistics.Report(this, []);
        }
        if (IsOnAndPowered)
        {
            Breed(GameConstants.TICK_TIME);
        }
        return true;
    }

    public override bool EachFrame()
    {
        bool running = base.EachFrame();
        ShowContents();
        return running;
    }

    public override ThingData SerializeSave(bool onlyMakeDataObject = false)
    {
        FishTankDef.SaveData.Set(this, new FishTankData { KeepCount = KeepCount, KeepBait = KeepBait, BreedProgress = _breedProgress });
        return base.SerializeSave(onlyMakeDataObject);
    }

    public override void DeserializeSave(ThingData saveData)
    {
        base.DeserializeSave(saveData);
        if (FishTankDef.SaveData.Get<FishTankData>(this) is { } data)
        {
            KeepCount = Math.Clamp(data.KeepCount, MinKeep, FishTankDef.MaxFish);
            KeepBait = Math.Clamp(data.KeepBait, 0, MaxBait);
            _breedProgress = data.BreedProgress;
        }
    }

    public override void DrawTooltip()
    {
        base.DrawTooltip();
        Food? fish = Fish;
        ValueWidgets.Row("Live fish", fish is { IsRancid: true } ? $"{fish.Quantity} dead" : $"{LivingFish}");
        ValueWidgets.Row("Keeps", $"{KeepCount}");
        ValueWidgets.Row("Bait", $"{Bait?.Quantity ?? 0}");
        if (IsOnAndPowered)
        {
            ValueWidgets.Row("Breeding", $"{_breedProgress:P0}");
        }
        else if (fish is { IsRancid: false })
        {
            ValueWidgets.Row("No power", $"fish die in {Clock(LifeLeft(fish))}");
        }
    }

    internal void ChangeKeepCount(int delta)
    {
        KeepCount = Math.Clamp(KeepCount + delta, MinKeep, FishTankDef.MaxFish);
    }

    internal void SetKeepBait(int amount)
    {
        KeepBait = Math.Clamp(amount, 0, MaxBait);
    }

    /// <summary>
    /// Sends for bait to fill the tank's stack, as "Refill Bait" on a fishing station does.
    /// </summary>
    internal void RefillBait()
    {
        if (Items.Nearest<Resource>(this, BaitDef.Hash) is { } found)
        {
            Logistics.OrderByPlayer(this, found, Bait?.FreeQuantity ?? found.MaxQuantity);
        }
        else
        {
            GameToasts.NoBaitFound(this);
        }
    }

    internal int MostToSlaughter => Math.Min(LivingFish, FilletRoom / FishTankDef.FilletsPerFish.Value);

    internal void Slaughter(int count)
    {
        for (int left = Math.Min(count, MostToSlaughter); left > 0; left--)
        {
            Fish!.Quantity--;
            AddFillets();
        }
    }

    /// <summary>
    /// How long the living fish last without power, or null while they are safe.
    /// </summary>
    internal float? SecondsToDeath => !IsOnAndPowered && Fish is { IsRancid: false } fish ? LifeLeft(fish) : null;

    internal bool BirthsBecomeFillets => LivingFish >= KeepCount;

    internal float SecondsToBirth => (1f - _breedProgress) / BreedShare(LivingFish, FishTankDef.BreedHours, FishTankDef.BreedSpeed.Value, 1f);

    /// <summary>
    /// What stops the tank from breeding, for the player, or null while it breeds.
    /// </summary>
    internal string? WhyNotBreeding()
    {
        Food? fish = Fish;
        if (fish is { IsRancid: true })
        {
            return "Remove dead fish";
        }
        if (!IsOnAndPowered)
        {
            return IsOn ? "No power" : "Switched off";
        }
        if (LivingFish < 2)
        {
            return "Needs 2 fish";
        }
        return NextStep(LivingFish, KeepCount, Bait is not null, HasFilletRoom) switch
        {
            TankStep.BreedFish or TankStep.BreedFillets => null,
            TankStep.Slaughter => "Too many fish",
            _ => HasFilletRoom ? "Needs bait" : "Remove fillets",
        };
    }

    /// <summary>
    /// Game seconds as the hours and minutes the game's clock shows for them: a second reads as a minute.
    /// </summary>
    internal static string Clock(float seconds)
    {
        int minutes = (int)seconds;
        return $"{minutes / 60}h {minutes % 60:00}m";
    }

    /// <summary>
    /// What the tank does next. A tank above its keep count slaughters before it breeds, and one with nowhere to put
    /// fillets does neither.
    /// </summary>
    internal static TankStep NextStep(int fish, int keep, bool hasBait, bool hasFilletRoom) =>
        fish > keep ? (hasFilletRoom ? TankStep.Slaughter : TankStep.Wait)
        : fish < 2 || !hasBait ? TankStep.Wait
        : fish < keep ? TankStep.BreedFish
        : hasFilletRoom ? TankStep.BreedFillets
        : TankStep.Wait;

    /// <summary>
    /// The part of a birth that <paramref name="seconds"/> adds: one birth takes <paramref name="breedHours"/> game
    /// hours of 60 seconds with two fish at a <paramref name="speed"/> of 1, and the rate rises with the pairs and the
    /// speed.
    /// </summary>
    internal static float BreedShare(int fish, float breedHours, float speed, float seconds) =>
        seconds * speed * (fish / 2f) / (breedHours * 60f);

    internal static float LifeLeft(float spoilage, float rancidAt, float shelfLifeSeconds) =>
        Math.Max(0f, (rancidAt - spoilage) * shelfLifeSeconds);

    private static float LifeLeft(Food fish) => LifeLeft(fish.Spoilage, FoodFreshnessDef.Current.RancidAt, fish.ShelfLifeSeconds);

    private void Breed(float seconds)
    {
        if (Fish is not { IsRancid: false } fish)
        {
            return;
        }
        Stackable? bait = Bait;
        TankStep step = NextStep(fish.Quantity, KeepCount, bait is not null, HasFilletRoom);
        if (step == TankStep.Wait)
        {
            return;
        }
        if (step == TankStep.Slaughter)
        {
            fish.Quantity--;
            AddFillets();
            return;
        }
        _breedProgress += BreedShare(fish.Quantity, FishTankDef.BreedHours, FishTankDef.BreedSpeed.Value, seconds);
        if (_breedProgress >= 1f)
        {
            _breedProgress -= 1f;
            bait!.Quantity--;
            if (step == TankStep.BreedFish)
            {
                fish.AddNew(1);
            }
            else
            {
                AddFillets();
            }
        }
    }

    private void AddFillets()
    {
        if (Fillets is { } fillets)
        {
            fillets.AddNew(FishTankDef.FilletsPerFish.Value);
        }
        else if (ThingCreator.Create(Parent!, (WorldPosition)Transform.Position, (ItemDef)GameBoot.Defs.Find<ThingDef>(FilletId)) is Stackable created)
        {
            created.Quantity = FishTankDef.FilletsPerFish.Value;
            created.SetParentGridBase(Parent!);
            SetInStorage(created);
        }
    }

    /// <summary>
    /// One stack of fish and one of bait.
    /// </summary>
    private int RoomFor(Item item)
    {
        Stackable? stored = Stored(item.ThingDef.Id) as Stackable;
        if (item.ThingDef.Id == LiveFishId)
        {
            return Math.Min(FishTankDef.MaxFish, (stored ?? (Stackable)item).MaxQuantity) - (stored?.Quantity ?? 0);
        }
        return stored?.FreeQuantity ?? ((Stackable)item).MaxQuantity;
    }

    private Item? Stored(string id)
    {
        foreach (Item item in StoredItems)
        {
            if (item && !item.IsDestroying && item.ThingDef.Id == id)
            {
                return item;
            }
        }
        return null;
    }

    private void ShowContents()
    {
        bool running = IsOnAndPowered;
        Food? fish = Fish;
        _school!.Show(fish?.Quantity ?? 0, fish is { IsRancid: true }, running, GameTime.DeltaTime);
        float time = (float)GameTime.ElapsedTime;
        if (running && _surface >= 0 && Sprites![_surface].CachedTransform is { } surface)
        {
            surface.LocalPosition = new float2(_surfaceX, _surfaceY + 0.008f * MathF.Sin(time * 1.3f));
            surface.LocalRotation = 0.008f * MathF.Sin(time * 0.9f);
        }
        for (int i = 0; i < _bubbles.Length; i++)
        {
            if (_bubbles[i] < 0)
            {
                continue;
            }
            Sprites![_bubbles[i]].Enabled = running;
            if (!running || Sprites[_bubbles[i]].CachedTransform is not { } bubble)
            {
                continue;
            }
            // Steps of the golden ratio spread the bubbles' sizes, speeds and starts with no state to keep.
            float size = i * 0.618f % 1f;
            float pace = i * 0.382f % 1f;
            (float x, float y) = _vents[i % 3 == 0 ? 1 : 0];
            float risen = (time / (3.5f + 2.5f * pace) + size) % 1f;
            float wobble = (0.01f + 0.02f * risen) * MathF.Sin(time * 4f + i);
            bubble.LocalPosition = new float2(x + wobble, y + (_bubblesPopAt - y) * risen);
            bubble.LocalScale = float2.One * ((0.06f + 0.06f * size) * (0.6f + 0.4f * risen));
        }
    }
}

internal enum TankStep
{
    Wait,
    Slaughter,
    BreedFish,
    BreedFillets,
}
