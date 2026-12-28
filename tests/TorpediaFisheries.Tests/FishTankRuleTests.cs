namespace TorpediaFisheries.Tests;

public sealed class FishTankRuleTests
{
    [Test]
    [Arguments(2, 1440f, 1f)]
    [Arguments(20, 144f, 1f)]
    [Arguments(3, 960f, 1f)]
    [Arguments(2, 720f, 0.5f)]
    public async Task BreedShare_takes_a_day_for_two_fish_and_rises_with_the_pairs(int fish, float seconds, float share)
    {
        await Assert.That(FishTank.BreedShare(fish, 24f, 1f, seconds)).IsEqualTo(share).Within(0.0001f);
    }

    [Test]
    [Arguments(0.25f, 0.25f)]
    [Arguments(4f, 4f)]
    public async Task BreedShare_scales_with_the_breeding_speed(float speed, float share)
    {
        await Assert.That(FishTank.BreedShare(2, 24f, speed, 1440f)).IsEqualTo(share).Within(0.0001f);
    }

    [Test]
    [Arguments(2, 10, true, true, (int)TankStep.BreedFish)]
    [Arguments(9, 10, true, false, (int)TankStep.BreedFish)]
    [Arguments(10, 10, true, true, (int)TankStep.BreedFillets)]
    [Arguments(10, 10, true, false, (int)TankStep.Wait)]
    [Arguments(1, 10, true, true, (int)TankStep.Wait)]
    [Arguments(5, 10, false, true, (int)TankStep.Wait)]
    [Arguments(11, 10, false, true, (int)TankStep.Slaughter)]
    [Arguments(11, 10, true, false, (int)TankStep.Wait)]
    public async Task NextStep_breeds_to_the_keep_count_and_slaughters_above_it(int fish, int keep, bool bait, bool room, int step)
    {
        await Assert.That(FishTank.NextStep(fish, keep, bait, room)).IsEqualTo((TankStep)step);
    }

    [Test]
    [Arguments(0f, 720f)]
    [Arguments(0.5f, 240f)]
    [Arguments(0.9f, 0f)]
    public async Task LifeLeft_counts_down_to_rancid(float spoilage, float seconds)
    {
        // The XML's 16 hours of shelf life, of 60 seconds each.
        await Assert.That(FishTank.LifeLeft(spoilage, 0.75f, 960f)).IsEqualTo(seconds).Within(0.001f);
    }

    [Test]
    [Arguments(0f, "0h 00m")]
    [Arguments(65.9f, "1h 05m")]
    [Arguments(720f, "12h 00m")]
    public async Task Clock_reads_a_game_second_as_a_minute(float seconds, string clock)
    {
        await Assert.That(FishTank.Clock(seconds)).IsEqualTo(clock);
    }

    [Test]
    [Arguments(false, 0.5f, true)]
    [Arguments(true, -0.5f, false)]
    [Arguments(false, 0.1f, false)]
    [Arguments(true, -0.1f, true)]
    [Arguments(true, 0f, true)]
    [Arguments(false, 0f, false)]
    public async Task A_fish_turns_only_when_its_heading_leans_clearly_the_other_way(bool facesRight, float headingX, bool turned)
    {
        await Assert.That(TankSchool.FacesRight(facesRight, headingX)).IsEqualTo(turned);
    }
}
