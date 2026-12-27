# Torpedia Fisheries

Fishing mod for Torpedia. Catch fish without tying up the crew, starting with a fish trap.

## Fish Trap

- Hangs under the hull, tied on like the flotation tanks, and takes up two tiles.
- Costs 4 planks and 2 rope.
- Uses the same bait as the fishing station, one for each catch.
- Works by itself while under water: fish swim in and are filleted. It catches far less often than a crewed
  fishing station. Change how often it lures fish under Settings > Mod settings > Torpedia Fisheries, from
  0.25 to 4 times as often.
- Shows fish inside when there is a catch to collect.
- Right-click it and choose **Collect Catch** to send a sailor to fetch the fillets and stow them. Crew leave
  the catch alone until then, so they do not scare the fish away.

**Drop Bait** empties the whole trap, so any fillets inside end up in the sea.

## Requirements

This is a code mod, so it needs the [TorpediaML](https://github.com/TorpediaML/TorpediaML) mod loader. Install
TorpediaML 0.6.0 or later first and start the game with `TorpediaML.exe`. Started through `Torpedia.exe`
alone, the game cannot load this mod.

## Install

1. Download `TorpediaFisheries-<version>.zip` from the
   [releases page](https://github.com/NitroEvil/Torpedia-Fisheries/releases).
2. Extract the `Fisheries` folder into `Documents\My Games\Torpedia\Mods`, not the game folder. Create the `Mods`
   folder if it is not there. The result must be `Documents\My Games\Torpedia\Mods\Fisheries\mod.toml`.
3. Start the game with `TorpediaML.exe` and enable Torpedia Fisheries in the mod list.

## Licence

[MIT](LICENSE)
