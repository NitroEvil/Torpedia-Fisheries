using TorpediaML;

namespace TorpediaFisheries;

public sealed class FisheriesMod : ITorpediaMod
{
    public void OnLoad(ModContext context)
    {
        context.RegisterDefTag("FishTrap", typeof(FishTrapDef));
        context.Harmony.PatchAll(typeof(FisheriesMod).Assembly);
    }
}
