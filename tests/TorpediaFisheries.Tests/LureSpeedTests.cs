using Torpedia;

namespace TorpediaFisheries.Tests;

public sealed class LureSpeedTests
{
    [Fact]
    public void SetLureSpeed_divides_the_xml_ping_interval_each_time()
    {
        FishTrapDef def = new() { Balance = new FishingStationBalanceData { PingInterval = 4f } };

        def.SetLureSpeed(2f);
        Assert.Equal(2f, def.Balance.PingInterval);

        def.SetLureSpeed(0.5f);
        Assert.Equal(8f, def.Balance.PingInterval);
    }
}
