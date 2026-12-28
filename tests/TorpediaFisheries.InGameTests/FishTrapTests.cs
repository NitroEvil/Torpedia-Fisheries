using System.Text.RegularExpressions;

namespace TorpediaFisheries.InGameTests;

[RequiresGame]
[NotInParallel]
[ClassDataSource<GameSession>(Shared = SharedType.PerTestSession)]
public sealed class FishTrapTests(GameSession game)
{
    // Idle crew look for food at least every five game seconds.
    private const int _watchMs = 15000;

    [Test]
    public async Task A_baited_trap_lands_a_live_fish_for_one_bait()
    {
        await Start();

        await Catch();

        // Of the five, one more bait is always out for the next fish, and more fish may have followed the first in.
        await game.WaitForTrap("(bait=3 .*catch=1x|bait=2 .*catch=2x|bait=1 .*catch=3x)Fisheries.LiveFish");
    }

    [Test]
    public async Task Crew_without_food_leave_the_catch_alone_and_it_stays_alive()
    {
        await Start();
        await Catch();

        int landed = game.Mark();
        await Task.Delay(_watchMs);
        await Assert.That(game.Count("trace: order on catch", landed)).IsEqualTo(0);
        // A fish in a working trap is under water, so its time does not run.
        await game.WaitForTrap(@"catch=\d+xFisheries.LiveFish order=none spoil=0.000");
    }

    [Test]
    public async Task Collect_Catch_empties_the_trap()
    {
        await Start();
        await Catch();

        int ordered = game.Mark();
        await game.Ask("fishcollect", "collect: ");
        await game.WaitFor("trace: order on catch StowTask", ordered, 5);
        await game.WaitForTrap("catch=none", 90);
    }

    /// <summary>
    /// Leaves a trap with a catch, full of bait and with forty fish around it, to whoever is at the screen. Ends when they close the game's window.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Watch_a_trap_with_a_catch()
    {
        // More than a stack is cut down to one, so this fills both bait slots.
        await Start(bait: 1000);
        await game.Ask("fishbait 1000", "bait: True");
        (float x, float y) = await Catch(lureSpeedAfter: 4f);
        foreach ((float right, float down) in new[] { (-6f, 6f), (-3f, 8f), (3f, 8f), (6f, 6f) })
        {
            await game.Ask($"spawnat SilverFish {x + right} {y - down} 10", "spawnat: @last");
        }
        await game.Closed;
    }

    private async Task Start(int bait = 5)
    {
        await game.Load(GameSession.World);
        string trap = (await game.Ask("fishstate", @"state: trap id=(\d+)")).Groups[1].Value;
        await game.Ask($"find {trap}", "found");
        // At its own speed a trap can take over a minute to lure a fish. Set before the bait: a trap keeps the wait it started.
        await game.Ask("fishlure 40", "lure: ");
        await game.Ask($"fishbait {bait}", "bait: True");
        await game.WaitForTrap("working=True");
    }

    private async Task<(float X, float Y)> Catch(float lureSpeedAfter = 0.01f)
    {
        Match at = await game.Ask("fishstate", @"state: trap .*at=(\S+),(\S+) ");
        float x = float.Parse(at.Groups[1].Value);
        float y = float.Parse(at.Groups[2].Value);
        await game.SpawnFishUntilCaught(x, y - 7f);
        await game.Ask($"fishlure {lureSpeedAfter}", "lure: ");
        return (x, y);
    }
}
