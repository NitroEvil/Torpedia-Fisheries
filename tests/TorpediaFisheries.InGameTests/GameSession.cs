using System.Text.RegularExpressions;
using TUnit.Core.Interfaces;

namespace TorpediaFisheries.InGameTests;

/// <summary>
/// One run of the game with Fisheries installed, driven through its console. Its output is also kept in run/ingame.log
/// beside the tests.
/// </summary>
public sealed partial class GameSession : IAsyncInitializer, IAsyncDisposable
{
    public const string World = "Fisheries Trap";

    /// <summary>
    /// Ends when the game has closed, whoever closed it.
    /// </summary>
    public Task Closed => _output;

    public async Task InitializeAsync()
    {
        Deploy();
        Start();
        await WaitFor("menu on screen", 0, 60);
        await Send("autosave off");
    }

    /// <summary>
    /// Loads and unpauses a world. The game refuses either command while it is busy, so each is repeated until it works.
    /// </summary>
    public async Task Load(string world)
    {
        await SendUntil($"load {world} head", "loaded game", 10, 12);
        await SendUntil("paused off", "unpaused", 1, 30);
    }

    public async Task<Match> Ask(string command, string pattern, int seconds = 10)
    {
        int from = Mark();
        await Send(command);
        return await WaitFor(pattern, from, seconds);
    }

    public Task WaitForTrap(string state, int seconds = 30) => SendUntil("fishstate", $"state: trap .*{state}", 1, seconds);

    public Task WaitForTank(string state, int seconds = 30) => SendUntil("fishtankstate", $"tankstate: tank .*{state}", 1, seconds);

    public Task WaitForFridge() => SendUntil("fishfridgestate", "fridgestate: powered=True", 1, 30);

    public Task WaitForCount(string defId, int count, int seconds) => SendUntil($"fishcount {defId}", $"count: {defId}={count}$", 1, seconds);

    /// <summary>
    /// Sends a new shoal every ten seconds, because one that is startled by the hull or a swimmer flees without biting.
    /// </summary>
    public Task SpawnFishUntilCaught(float x, float y) => SendUntil($"spawnat SilverFish {x} {y} 5", "trace: landed", 10, 9);

    public async ValueTask DisposeAsync()
    {
        if (_game is null)
        {
            return;
        }
        if (!_output.IsCompleted)
        {
            await Send("quit");
            await _output.WaitAsync(TimeSpan.FromSeconds(30));
        }
        _game.Dispose();
    }
}
