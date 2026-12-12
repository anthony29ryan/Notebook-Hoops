# Notebook Hoops

A hand-drawn, paper-notebook basketball game built in Unity 6 (2D, URP). Drag back and let go to shoot hoops across six levels, or chain baskets in Endless mode.

## Download
Grab the latest Windows build from the [Releases page](https://github.com/anthony29ryan/Notebook-Hoops/releases/latest), unzip it, and run `NotebookHoops.exe`.

## Screenshots
| | |
|---|---|
| ![Title](docs/screenshots/title.png) | ![Level select](docs/screenshots/levels.png) |
| ![Aiming](docs/screenshots/aiming.png) | ![Swish](docs/screenshots/swish.png) |
| ![Paused](docs/screenshots/pause.png) | ![Level cleared](docs/screenshots/cleared.png) |
| ![Out of shots](docs/screenshots/out-of-shots.png) | |

## Features
- Drag-to-shoot ball with aim dots and custom physics (gravity, rim and backboard hits, depth scaling)
- 6 levels: warm-up, moving hoop, speed-up, eraser block, wind, tiny hoop
- Endless mode with multipliers, speed tiers and page turns
- Star ratings, saved progress, volume and mute controls
- Notebook-paper UI: sticky notes, index cards, tape, confetti

## Controls
| Action | Input |
|---|---|
| Shoot | Drag back from the ball, release |
| Pause | `P` |
| Mute | `M` |
| Continue after a level | `Space` |

## Run it
1. Open the project in **Unity 6000.6.0f1**.
2. Open `Assets/Scenes/SampleScene.unity` and press Play.

All UI is built at runtime from `Assets/Scripts/Game.cs` and `UIKit.cs`; art, fonts and audio live in `Assets/Resources/NotebookHoops`. Large binary assets are stored with Git LFS.

## Project docs
- [Scene hierarchy](docs/HIERARCHY.md): how the Hierarchy is organized and which asset each object uses
- [Assets used](AssetsUsed/ASSETS_USED.md): every sprite, sound and font in the game (also as [AssetsUsed.zip](AssetsUsed.zip))

## Notes
- The project uses Gamma color space and 4x MSAA to match the original design's look.
- Design source: the "Notebook Hoops" design handoff (960x540 design space, scaled to a 1920x1080 canvas).
