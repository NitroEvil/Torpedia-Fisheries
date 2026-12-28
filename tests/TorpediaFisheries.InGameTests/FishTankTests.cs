using System.Text.RegularExpressions;

namespace TorpediaFisheries.InGameTests;

[RequiresGame]
[NotInParallel]
[ClassDataSource<GameSession>(Shared = SharedType.PerTestSession)]
public sealed class FishTankTests(GameSession game)
{
    private const string _saved = "Fisheries Tank";

    private const int _watchMs = 8000;

    [Test]
    public async Task A_tank_takes_only_fish_and_bait_up_to_its_cap()
    {
        await Start();
        await game.WaitForTank("powered=True .*filters=Bait,Fisheries.LiveFish ");

        // Keeps every fish, so none is slaughtered between the commands.
        await game.Ask("fishtankkeep 10", "tankkeep: tank .*keep=20 ");
        await game.Ask("fishtankput Potatoes 3", "tankput: False");
        await game.Ask("fishtankput Fisheries.LiveFish 15", "tankput: True .*fish=15 ");
        await game.Ask("fishtankput Fisheries.LiveFish 10", "tankput: True .*fish=20 .*stacks=1 ");
        await game.Ask("fishtankput Fisheries.LiveFish 1", "tankput: False");
        await game.Ask("fishtankput Bait 4", "tankput: True .*bait=4 .*stacks=2 ");
    }

    [Test]
    public async Task Fish_with_bait_breed_one_fish_for_each_bait()
    {
        await Start();
        await game.Ask("fishtankput Fisheries.LiveFish 2", "tankput: True");
        await game.Ask("fishtankbreed 0.05", "tankbreed: ");
        await game.Ask("fishtankput Bait 3", "tankput: True");

        await game.WaitForTank("fish=5 .*bait=0 ");
    }

    [Test]
    public async Task Fish_without_bait_do_not_breed()
    {
        await Start();
        await game.Ask("fishtankbreed 0.05", "tankbreed: ");
        await game.Ask("fishtankput Fisheries.LiveFish 2", "tankput: True");

        await Task.Delay(_watchMs);
        await game.WaitForTank("fish=2 .*bait=0 .*progress=0.000 ");
    }

    [Test]
    public async Task Fish_above_the_keep_count_become_fillets()
    {
        await Start();
        await game.Ask("fishtankput Fisheries.LiveFish 5", "tankput: True .*fish=5 .*keep=10 ");

        await game.Ask("fishtankkeep -8", "tankkeep: tank .*keep=2 ");

        await game.WaitForTank("fish=2 .*fillets=6 ");
    }

    [Test]
    public async Task A_fish_born_at_the_keep_count_becomes_fillets()
    {
        await Start();
        await game.Ask("fishtankkeep -8", "tankkeep: ");
        await game.Ask("fishtankput Fisheries.LiveFish 2", "tankput: True");
        await game.Ask("fishtankbreed 0.05", "tankbreed: ");
        await game.Ask("fishtankput Bait 2", "tankput: True");

        await game.WaitForTank("fish=2 .*bait=0 .*fillets=[1-9]");
    }

    [Test]
    public async Task A_powered_tank_shows_swimming_fish_and_bubbles()
    {
        await Start();
        await game.Ask("fishtankput Fisheries.LiveFish 3", "tankput: True");

        await game.WaitForTank("bubbles=12 drawn=3 bellyup=False turns=[1-9]", 90);
        await game.Ask("fishtankput Fisheries.LiveFish 15", "tankput: True");
        await game.WaitForTank("bubbles=12 drawn=5 ");
        await game.Ask("fishtankpower 0", "tankpower: ");
        await game.WaitForTank("bubbles=0 drawn=5 bellyup=False ");
    }

    /// <summary>
    /// The game shows a device's sprites at the size they stand at, so one left at full size fills the room.
    /// </summary>
    [Test]
    public async Task No_fish_or_bubble_is_ever_full_size()
    {
        await Start();

        await game.WaitForTank(@"fish=0 .*widest=0\.[01]");
        await game.Ask("fishtankput Fisheries.LiveFish 10", "tankput: True");
        await game.WaitForTank(@"fish=10 .*widest=0\.[01]");
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    public async Task Fish_recover_in_a_powered_tank_and_die_in_one_without_power(int foodSpoils)
    {
        await Start();
        await game.Ask($"fishspoils {foodSpoils}", "spoils: ");
        await game.Ask("fishtankput Fisheries.LiveFish 2", "tankput: True");
        await game.Ask("fishtankage 0.5", "tankage: ");
        await game.WaitForTank("powered=True .*dead=False spoil=0.49");

        await game.Ask("fishtankpower 0", "tankpower: tank .*powered=False");
        await game.Ask("fishtankage 0.745", "tankage: ");

        await game.WaitForTank("dead=True .*drawn=2 bellyup=True ");
        // Dead fish stay dead with the power back, and nothing joins them.
        await game.Ask("fishtankpower 1", "tankpower: ");
        await game.Ask("fishtankput Fisheries.LiveFish 1", "tankput: False");
        await game.Ask("fishtankput Bait 2", "tankput: True");
        await game.Ask("fishtankbreed 0.05", "tankbreed: ");
        await Task.Delay(_watchMs);
        await game.WaitForTank("fish=2 dead=True .*bait=2 ");
    }

    [Test]
    public async Task The_keep_count_and_breeding_progress_are_saved()
    {
        await Start();
        await game.Ask("fishtankbreed 1", "tankbreed: ");
        await game.Ask("fishtankput Fisheries.LiveFish 4", "tankput: True");
        await game.Ask("fishtankkeep 2", "tankkeep: tank .*keep=12 ");
        await game.Ask("fishtankkeepbait 3", "tankkeepbait: tank .*wanted=3 ");
        await game.Ask("fishtankput Bait 5", "tankput: True");
        await game.WaitForTank(@"progress=0\.[1-8]");
        // Holds the progress still for the save.
        string progress = (await game.Ask("fishtankpower 0", @"tankpower: tank .*progress=(\S+) ")).Groups[1].Value;
        await game.Ask($"save {_saved}", $"saved game '{_saved.ToLowerInvariant()}'");
        await game.Ask("fishtankkeep -5", "tankkeep: tank .*keep=7 ");
        await game.Ask("fishtankkeepbait 9", "tankkeepbait: tank .*wanted=9 ");

        await game.Load(_saved);

        await game.WaitForTank($"fish=4 .*bait=5 keep=12 wanted=3 .*progress={Regex.Escape(progress)} ");
    }

    [Test]
    public async Task Collected_fish_and_ordered_bait_are_stowed_in_the_tank()
    {
        await Start();
        await game.Ask("fishfridge", "fridge: built");
        await game.WaitForFridge();

        await game.Ask("fishstow Fisheries.LiveFish 3", "stow: Fisheries.LiveFish to FishTank");
        await game.WaitForTank("inhand=whole ", 60);
        await game.WaitForTank("fish=3 ", 90);
        await game.Ask("fishstow Bait 5", "stow: Bait to FishTank");
        await game.WaitForTank("bait=5 ", 90);
    }

    [Test]
    public async Task A_crew_member_butchers_a_live_fish_into_two_fillets_but_not_a_dead_one()
    {
        await Start();

        await game.Ask("fishbutcher 0.9", "butcher: batches=0 ");
        await game.Ask("fishbutcher 0", "butcher: batches=1 ");

        await game.WaitForCount("FishFillet", 2, 60);
    }

    [Test]
    public async Task Crew_fetch_bait_until_the_tank_has_what_it_keeps()
    {
        await Start();
        await game.Ask("fishtankkeepbait 4", "tankkeepbait: tank .*wanted=4 ");

        await game.Ask("fishdrop Bait 10", "drop: Bait would go to FishTank");

        await game.WaitForTank("bait=(4|10) ", 60);
        await game.Ask("fishdrop Bait 3", "drop: Bait would go to (?!FishTank)");
    }

    [Test]
    public async Task Slaughtering_turns_only_the_ordered_fish_into_fillets()
    {
        await Start();
        await game.Ask("fishtankput Fisheries.LiveFish 5", "tankput: True");

        await game.Ask("fishtankslaughter 2", "tankslaughter: tank .*fish=3 .*fillets=4 ");
        await game.Ask("fishtankslaughter 9", "tankslaughter: tank .*fish=0 .*fillets=10 .*stacks=1 ");
    }

    [Test]
    public async Task The_fillet_setting_counts_for_slaughtering_and_butchering()
    {
        await Start();
        // The game keeps a mod setting between runs, so it goes back to its default.
        try
        {
            await game.Ask("fishfillets 3", "fillets: 3");
            await game.Ask("fishtankput Fisheries.LiveFish 1", "tankput: True");
            await game.Ask("fishtankslaughter 1", "tankslaughter: tank .*fish=0 .*fillets=3 ");
            await game.Ask("fishbutcher 0", "butcher: batches=1 ");

            await game.WaitForCount("FishFillet", 6, 60);
        }
        finally
        {
            await game.Ask("fishfillets 2", "fillets: 2");
        }
    }

    [Test]
    public async Task A_selected_tank_opens_its_window_and_says_why_it_does_not_breed()
    {
        await Start();
        await game.Ask("fishtankkeepbait 0", "tankkeepbait: ");
        await game.WaitForTank("window=False why=\\[Needs 2 fish");

        await game.Ask("fishtankselect", "tankselect: ");
        await game.WaitForTank("window=True ");
        await game.Ask("fishtankput Fisheries.LiveFish 2", "tankput: True");
        await game.WaitForTank("why=\\[Needs bait");
        await game.Ask("fishtankput Bait 5", "tankput: True");
        await game.WaitForTank("why=\\[\\]");
        await game.Ask("fishtankpower 0", "tankpower: ");
        await game.WaitForTank("why=\\[Switched off\\] dies=1[12]h");
    }

    [Test]
    public async Task The_keep_arrows_and_number_boxes_change_what_the_tank_keeps()
    {
        await Start();
        await OpenWindow();

        await Press("KeepFish.right", "keep=11 ");
        await Press("KeepFish.left", "keep=10 ");
        await Press("KeepFish.number", "keep=11 ");
        await Press("KeepFish.number right", "keep=10 ");
        await Press("KeepBait.right", "wanted=11 ");
        await Press("KeepBait.left", "wanted=10 ");
        await Press("KeepBait.left", "wanted=9 ");
    }

    [Test]
    public async Task Lowering_keep_fish_below_the_stock_slaughters_one_fish_a_press()
    {
        await Start();
        await game.Ask("fishtankkeep -4", "tankkeep: tank .*keep=6 ");
        await game.Ask("fishtankput Fisheries.LiveFish 6", "tankput: True .*fish=6 ");
        await OpenWindow();

        await Press("KeepFish.left", "fish=5 .*keep=5 .*fillets=2 ");
        await Press("KeepFish.left", "fish=4 .*keep=4 .*fillets=4 ");
    }

    [Test]
    public async Task The_slaughter_button_slaughters_the_number_its_arrows_set()
    {
        await Start();
        await game.Ask("fishtankput Fisheries.LiveFish 6", "tankput: True .*fish=6 ");
        await OpenWindow();

        await Press("Slaughter.right");
        await Press("Slaughter.right");
        await Press("Slaughter.left");
        await Press("SlaughterButton", "fish=4 .*fillets=4 ");
    }

    [Test]
    public async Task The_refill_bait_button_orders_bait_to_the_tank()
    {
        await Start();
        // A tank that keeps no bait gets none unasked.
        await game.Ask("fishtankkeepbait 0", "tankkeepbait: tank .*wanted=0 ");
        await game.Ask("fishdrop Bait 5", "drop: Bait would go to (?!FishTank)");
        await OpenWindow();
        await Task.Delay(_watchMs);
        await game.WaitForTank("bait=0 ");

        await Press("RefillBait");

        await game.WaitForTank("bait=[1-9]", 90);
    }

    [Test]
    public async Task Nobody_eats_a_live_fish()
    {
        await Start();

        await game.Ask("fisheat", "eat: willing=0");
    }

    /// <summary>
    /// Leaves a powered tank with six fish and bait to whoever is at the screen. Ends when they close the game's window.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Watch_a_stocked_tank()
    {
        await Start();
        await game.Ask("fishtankput Fisheries.LiveFish 6", "tankput: True");
        await game.Ask("fishtankput Bait 10", "tankput: True");
        string tank = (await game.Ask("fishtankstate", @"tankstate: tank id=(\d+)")).Groups[1].Value;
        await game.Ask($"find {tank}", "found");
        await game.Ask("fishtankselect", "tankselect: done");
        await game.Closed;
    }

    private async Task OpenWindow()
    {
        await game.Ask("fishtankselect", "tankselect: ");
        await game.WaitForTank("window=True ");
    }

    /// <summary>
    /// Clicks a control of the tank's window, then waits for the tank to reach the state.
    /// </summary>
    private async Task Press(string control, string? state = null)
    {
        await game.Ask($"fishtankpress {control}", $"press: {control.Split(' ')[0]} done");
        if (state is not null)
        {
            await game.WaitForTank(state);
        }
    }

    private async Task Start()
    {
        await game.Load(GameSession.World);
        await game.Ask("fishtankplace", "tankplace: built");
        await game.WaitForTank("powered=True");
    }
}
