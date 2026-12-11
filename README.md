# Recall Viewpoint

**Download:** [railroadermods.com/mod/recallviewpoint](https://railroadermods.com/mod/recallviewpoint) (virus-scanned releases), or install and keep it updated with the [Switchyard mod manager](https://github.com/jamesplotts/switchyard).

Source: https://github.com/jamesplotts/recallviewpoint
Download: https://github.com/jamesplotts/recallviewpoint/releases
Mod Catalog: https://jamesplotts.github.io/railroader-mods/#mod=recallviewpoint

A Railroader 0.6 mod. Whenever the camera jumps somewhere, it remembers where you were looking from. **Ctrl+B** takes you back. Press it again to go further back (it remembers the last 20 views).

Jumps it remembers:

- The **Follow** (eye) buttons on the Engine Roster and the car window.
- **Ctrl+click** on the map.
- The car and engine shortcuts in the HotBar mod, and other mods that move the camera through the game.
- Also: search results, links in the console, Locations tab jumps and similar.

Going back puts the camera where it was: following the same car if it was following one, the same spot, distance and angle if it was free, or on foot where you were standing. A view following a car that has since left the railroad is skipped.

## Install

Copy this folder (`RecallViewpoint.dll`, `0Harmony.dll`, `Info.json`) to `Documents\Railroader\Mods\RecallViewpoint\`. It's a DLL mod, so turn on **Preferences > Features > Experimental > Allow Unsafe DLL Mods** and restart, then enable it under **Mods** on the main menu.

## How it works

Harmony prefixes on the camera selector's jump methods (`FollowCar`, `ZoomToCar`, `ZoomToPoint`, `ZoomToTransform`, `JumpToPoint`, `JumpTo`) and on the tracking camera's `JumpToCar` save the view first, using the game's own `StrategyCameraState`. Calls within a second and a half of each other count as one jump. Ctrl+B restores the newest saved view.

## Licence

MIT. Harmony (MIT) is included; see `LICENSE-Harmony.txt`.
