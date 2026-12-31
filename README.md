# Torpedia Fisheries

Fishing mod for Torpedia. Catch fish without tying up the crew with a fish trap, and breed them in a fish tank.

## Fish Trap

- Hangs under the hull, tied on like the flotation tanks, and takes up two tiles.
- Costs 4 planks and 2 rope.
- Uses the same bait as the fishing station, one for each catch.
- Works by itself while under water: fish swim in and are kept alive in the trap. It catches far less often than
  a crewed fishing station. Change how often it lures fish under Settings > Mod settings > Torpedia Fisheries, from
  0.25 to 4 times as often.
- Shows fish inside when there is a catch to collect.
- Right-click it and choose **Collect Catch** to send a sailor to fetch the live fish and stow them. Crew leave
  the catch alone until then, so they do not scare the fish away.

**Drop Bait** empties the whole trap, so any fish inside end up in the sea.

## Live Fish

- A crew member butchers one by hand into 2 raw fish fillets. Nobody eats it alive. Change how many fillets a fish
  makes, here and in the tank, under Settings > Mod settings > Torpedia Fisheries, from 1 to 6.
- It lasts 12 hours out of water, then it is dead and can only be thrown away. It does not spoil in a trap under
  water or in a powered tank, and a powered tank revives one that has not died yet.
- Collected fish are stowed in a fish tank with room, otherwise in ordinary food storage.

## Fish Tank

- Stands indoors, two tiles wide and two high. Costs 6 glass, 2 alloys and 4 copper wire, and needs power.
- Holds up to 20 live fish, one stack of bait and the fillets it makes.
- With two or more fish and bait inside it breeds them: one birth a day with two fish, ten times as fast with 20.
  Each birth uses one bait. Change how fast it breeds under Settings > Mod settings > Torpedia Fisheries, from 0.25
  to 4 times as fast.
- Click it to open its window. It shows how far the next birth is, or what the tank is waiting for.
- Under **Keep**, each number has an arrow either side. Click the number to go up, right click to go down.
- **Fish** sets how many fish it keeps, from 2 to 20, starting at 10. A fish born at that number becomes 2 fillets,
  and so does any above it.
- **Bait** sets how much bait the tank should have, starting at 10. Below that, stowed bait goes to the tank before
  storage and crew fetch more on their own. Set it to 0 to stop both. **Refill bait** fills the tank up at any time.
- Under **Slaughter**, choose a number of fish and press the red **Slaughter** button to turn them into fillets at
  once.
- Without power nothing breeds and the fish start to die.
- Crew do not take bait out of a tank for other uses.

## Requirements

This is a code mod, so it needs the [TorpediaML](https://github.com/TorpediaML/TorpediaML) mod loader. Install
TorpediaML 0.7.0-preview.3 or later first and start the game with `TorpediaML.exe`. Started through
`Torpedia.exe` alone, the game cannot load this mod.

## Install

1. Download `fisheries-<version>.zip` from the
   [releases page](https://github.com/NitroEvil/Torpedia-Fisheries/releases).
2. Extract the `Fisheries` folder into `Documents\My Games\Torpedia\Mods`, not the game folder. Create the `Mods`
   folder if it is not there. The result must be `Documents\My Games\Torpedia\Mods\Fisheries\mod.toml`.
3. Start the game with `TorpediaML.exe` and enable Torpedia Fisheries in the mod list.

## Licence

[MIT](LICENSE)
