namespace TorpediaFisheries.InGameTests;

/// <summary>
/// Makes the "Fisheries Trap" world the other tests load: the Rag Tag Crew starter ship, fuelled, with an empty fish
/// trap under its hull in open water and no food in the world.
/// </summary>
[RequiresGame]
[NotInParallel]
[ClassDataSource<GameSession>(Shared = SharedType.PerTestSession)]
public sealed class TestWorld(GameSession game)
{
    /// <summary>
    /// Run it alone: it needs the game at its main menu.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Make_the_Fisheries_Trap_world()
    {
        await game.Ask("new RagTagCrew", "arrived at", 60);
        await game.Ask("fillall", "generators full");
        await game.Ask("fishplace", "place: built");
        await game.Ask("fishnofood", "nofood: ");
        await game.WaitForTrap("working=True bait=0 .*catch=none");
        await game.Ask($"save {GameSession.World}", $"saved game '{GameSession.World.ToLowerInvariant()}'");
    }
}
