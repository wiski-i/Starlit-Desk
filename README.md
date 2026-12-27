<div align="center">
  <img src="branding/StarlitDesk.png" alt="Starlit Desk logo" width="92" height="92">
  <h1>Starlit Desk</h1>
  <p><strong>Snow, blossoms, rain, falling leaves, a night sky or a tiny factory on your Windows desktop.</strong></p>
  <p><a href="README.md">English</a> · <a href="README.tr.md">Türkçe</a> · <a href="#quick-start">Quick start</a> · <a href="#build-from-source">Build</a></p>
  <p><code>Windows 10 / 11</code> <code>.NET Framework 4.8+</code> <code>6 themes</code> <a href="LICENSE">GPL-3.0</a></p>
</div>

## Windows interface

<p align="center"><img src="docs/images/windows-en.png" alt="Starlit Desk in English with the Winter preview, frame rate and effect launcher" width="800"></p>

**Themes** lets you preview the selected scene, set the frame rate and run an effect. **Displays and rules** holds per-monitor settings, the season schedule, battery saver and app-specific rules. The interface supports Turkish and English. Restart the app after changing the language.

## Quick start

1. Build the app on Windows 10 or 11 with .NET Framework 4.8 or later, then open **StarlitDesk.exe** in the `build` folder. Close older SnowDesk instances before launching.
2. Open **Themes** to choose a scene. Switch the interface to English under **Dil / Language** if needed. Settings are saved locally.
3. Click the Starlit Desk icon beside the clock to reopen the panel. Windows may place it under **^**. Right-click for quick settings, pause or **Exit**.
4. Enable **Start with Windows** to start in the tray when you sign in. Turn it off before moving the executable.

## Features

| Area | Behavior |
| --- | --- |
| **Winter** | Snow settles on window edges and at the bottom of each screen. Moving windows can dislodge the snow. |
| **Spring** | Cherry blossom petals drift and settle. Flowers grow in small beds while butterflies, bees and swallows move around them. A cherry tree drops in with a hive. A car can crush the fallen hive, the angry swarm chases it, and a beekeeper hangs a new hive. |
| **Summer** | Rain collects on window tops and runs off their edges. Puddles form on the taskbar edge, and a drainage truck pumps them dry. A bather floats in a swim ring, and a rainbow follows the shower. |
| **Autumn** | Leaves tumble down and pile up. An autumn tree sheds leaves and acorns, and a squirrel snatches the acorns. A gardener rakes a heap for a child to jump into, and a street sweeper fills his bin. Occasional gales strip the tree and blow it away. |
| **Space** | A Milky Way band with a crescent planet. A satellite, meteors and an aurora pass by. Occasional events include a supernova and its remnant, a ringed gas giant, an asteroid collision, a comet and an astronaut on a spacewalk. The sky stays behind windows by default. |
| **Factory** | Turbines, a conveyor and freight cars respond to CPU, disk and network activity. Click a machine to see the reading. The preview uses sample data. |
| **Interaction** | Sweep the pointer to scatter snow, leaves, petals or cosmic dust. Shake a window to throw off what has settled on it. Drag and release a winter tree to drop or toss it. |
| **Decorations** | Toggle icicles, trees, Santa, the sleigh, the snowplow and the gondola. Launch them on demand, send a gust or clear the trees. |
| **Displays** | Turn the effect on or off for each monitor from the panel or the tray menu. |
| **Performance** | Choose 20, 30 or 60 FPS. The panel shows the target and the measured desktop render rate while in focus. Battery saver caps it at 20 FPS on battery. Fully covered Factory and Space scenes stop rendering. When all displays are inactive, the frame clock stops and the shared render surface is released. |
| **Tray** | Close the panel to keep the current effect running. Choose **Exit** to quit. |
| **Privacy** | The app runs offline and places effects using window geometry from Windows APIs. |

Starlit Desk keeps existing preferences in `%LOCALAPPDATA%\SnowDeskWindows\settings.ini`.

## Build from source

```powershell
git clone https://github.com/wiski-i/Starlit-Desk.git
cd Starlit-Desk
.\build.ps1
.\build\StarlitDesk.exe
```

Run `.\build.ps1 -Check` to compile and run the off-screen rendering and frame clock tests.

The build uses the 64-bit C# compiler included with .NET Framework on Windows. The logo is embedded in the executable for the panel, title bar and notification area.

## Adding a desktop theme

Create a `DesktopScene` implementation and give it a catalog entry in [src/DesktopTheme.cs](src/DesktopTheme.cs). Each entry uses a stable ID, a display name, a description and a factory that creates one scene per monitor. Include the entry in `DesktopTheme.All` to show it in the selector. Keep the ID stable to preserve saved selections. Missing or older theme selections resolve to Winter.

To add a live preview, supply an optional `ThemePreview` factory in the catalog entry. The Winter preview runs the snowfall simulation over two miniature windows and reflects the current density, wind and accumulation settings. The card animates while the control panel is in the foreground and the effect is running.

| Path | Purpose |
| --- | --- |
| [src/DeskWindow.cs](src/DeskWindow.cs) | Control panel and settings |
| [src/DeskStyle.cs](src/DeskStyle.cs) | Burgundy palette and themed controls |
| [src/SnowField.cs](src/SnowField.cs) | Winter scene and snow simulation |
| [src/SeasonScene.cs](src/SeasonScene.cs) | Spring and autumn scene: falling and settling pieces |
| [src/SummerScene.cs](src/SummerScene.cs) | Summer scene, rain and puddles |
| [src/SpaceScene.cs](src/SpaceScene.cs), [src/SpaceEvents.cs](src/SpaceEvents.cs) | Space sky and its events |
| [src/FactoryScene.cs](src/FactoryScene.cs) | Factory scene and machine interactions |
| [branding/](branding/) | PNG logo and multi-size Windows icon |

## Credits

The Windows snowfall implementation started in this repository as SnowDesk for Windows. DADA Creative's *Snowdesk 1.3* and its bundled guide were the original behavior reference.
