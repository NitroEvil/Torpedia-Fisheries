using Torpedia;

namespace TorpediaFisheries.Tests;

public sealed class LureSpeedTests
{
    [Test]
    public async Task SetLureSpeed_divides_the_xml_ping_interval_each_time()
    {
        FishTrapDef def = new() { Balance = new FishingStationBalanceData { PingInterval = 4f } };

        def.SetLureSpeed(2f);
        await Assert.That(def.Balance.PingInterval).IsEqualTo(2f);

        def.SetLureSpeed(0.5f);
        await Assert.That(def.Balance.PingInterval).IsEqualTo(8f);
    }
}
