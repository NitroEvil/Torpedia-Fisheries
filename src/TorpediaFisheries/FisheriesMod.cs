using Torpedia;
using TorpediaML;

namespace TorpediaFisheries;

public sealed class FisheriesMod : ITorpediaMod
{
    public void OnLoad(ModContext context)
    {
        context.RegisterDefTag("FishTrap", typeof(FishTrapDef));
        FishTrapDef.LureSpeed = context.Settings.Slider("lureSpeed", "Fish trap lure speed", defaultValue: 1f, min: 0.25f, max: 4f);
        FishTrapDef.LureSpeed.Changed += speed => FishTrapDef.Loaded?.SetLureSpeed(speed);
        context.RegisterDefTag("FishTank", typeof(FishTankDef));
        FishTankDef.SaveData = context.SaveData;
        FishTankDef.BreedSpeed = context.Settings.Slider("breedSpeed", "Fish tank breeding speed", defaultValue: 1f, min: 0.25f, max: 4f);
        FishTankDef.FilletsPerFish = context.Settings.Slider("filletsPerFish", "Fillets per fish", defaultValue: 2, min: 1, max: 6);
        FishTankDef.FilletsPerFish.Changed += _ => HandCrafting.Build();
        context.Harmony.PatchAll(typeof(FisheriesMod).Assembly);
#if DEBUG
        TestCommands.Register(this);
#endif
    }
}
