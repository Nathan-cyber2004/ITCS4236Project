# The Doll

An exploratory first-person horror game built in Unity. The player wakes up in an abandoned house while a killer doll searches for them. Find three keys, avoid the doll, and use the exit door to escape.

## Run the project

- Unity Editor version: **6000.0.37f1**
- Open this repository as a Unity project and let Unity resolve the packages in `Packages/manifest.json`.
- Open `Assets/Scenes/MainMenu.unity` and press Play. The main menu loads `Assets/Scenes/FinalScene.unity`.
- `FinalScene` is the playable level. `Sandbox` is disabled in Build Settings.

## Controls

| Input | Action |
| --- | --- |
| WASD | Move |
| Mouse | Look around |
| Left Shift | Sprint while stamina is available |
| Space | Jump |
| E | Interact with doors, drawers, and keys |
| Esc | Quit the game |

Find all three keys, then interact with the exit door. The exit door is marked with **Is Exit Door** in its `DoorScript` component.

## Main project systems

- `PlayerMovement`, `PlayerCam`, and `PlayerInteraction` implement first-person movement, looking, and interaction.
- `KeyManager` chooses three distinct `PossibleKeySpawn` transforms, places the keys, tracks collection, and updates the key counter.
- `DoorScript` supports hinged doors and the exit-door condition. `InteractableObject` handles animated drawers.
- `GameManager` handles victory and game-over screens and restarting the level.
- The killer doll AI and navigation are implemented in the scripts under `Assets/Scripts`.

## Unity packages

The packages declared in `Packages/manifest.json` are installed through Unity Package Manager. Registry packages resolve from [Unity's package registry](https://packages.unity.com); packages marked built-in ship with the Unity Editor.

| Package | Version | Project role / status |
| --- | ---: | --- |
| AI Navigation | 2.0.5 | NavMesh support for the killer doll. |
| Universal Render Pipeline | 17.0.3 | Active rendering pipeline and render-pipeline assets. |
| ProBuilder | 6.0.9 | Included for in-editor level geometry and modeling. |
| UGUI | 2.0.0 | Canvas-based menus and HUD. Text uses TextMesh Pro assets. |
| Input System | 1.12.0 | Installed, with an input actions asset in Build Settings. Current gameplay scripts read input through `UnityEngine.Input` and the legacy axes/key API. |
| Timeline | 1.8.7 | Installed through Package Manager. |
| Visual Scripting | 1.9.5 | Installed through Package Manager; gameplay logic is primarily in C# scripts. |
| Test Framework | 1.4.5 | Unity test runner support. |
| Collaboration Proxy | 2.13.6 | Unity Editor collaboration integration. |
| Rider Editor | 3.0.31 | IDE integration. |
| Visual Studio Editor | 2.0.28 | IDE integration. |
| Multiplayer Center | 1.0.0 | Built-in Unity package; no multiplayer gameplay system is currently present. |

Unity modules and transitive dependencies are resolved by Unity and recorded in `Packages/packages-lock.json`.

## Art, fonts, and audio credits

| Asset | Use in the project | Source / license information |
| --- | --- | --- |
| Furniture Mega Pack - OneSquareFoot | Furniture and room props. Files are under `Assets/Furniture Mega Pack`. | [Unity Asset Store listing](https://marketplace.unity.com/packages/3d/furniture/furniture-mega-pack-68913). Distributed under the Standard Unity Asset Store EULA. |
| Free Doll Character - RamsterZ | Killer doll character. Files are under `Assets/RamsterZ_FreeDoll`. | [Unity Asset Store listing](https://assetstore.unity.com/packages/3d/characters/humanoids/free-doll-character-356430). Distributed under the Standard Unity Asset Store EULA. |
| 500 Stylized Materials - CaptainCatSparrow | Environment materials. Files are under `Assets/CaptainCatSparrow/PBR_Materials`. | [Unity Asset Store listing](https://marketplace.unity.com/packages/2d/textures-materials/500-stylized-materials-242761). Distributed under the Standard Unity Asset Store EULA. |
| Jolly Lodger, Regular - Font Diner | Main-menu and in-game display text. Font and TextMesh Pro SDF files are under `Assets/Fonts`. | [Google Fonts](https://fonts.google.com/specimen/Jolly+Lodger); licensed under the [SIL Open Font License 1.1](https://github.com/google/fonts/blob/main/ofl/jollylodger/OFL.txt). |
| Liberation Sans SDF - TextMesh Pro | Default/fallback UI font. | Included with the project's TextMesh Pro resources. The included license is `Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt`. |
| Scary Music - Sub_Clair | Main-menu music (`Assets/Music/sub_clair-scary-music-641498.mp3`). | [Pixabay track page](https://pixabay.com/music/horror-scene-scary-music-641498/); the page lists the Pixabay Content License. |
| `Background Music.mp3` | Gameplay scene audio (`Assets/Audio/Background Music.mp3`). | The original download/source attribution is not recorded in the repository. Add the creator and source URL here when known. |
| `Horror Scream.mp3` | Horror sound effect (`Assets/Audio/Horror Scream.mp3`). | The original download/source attribution is not recorded in the repository. Add the creator and source URL here when known. |

The repository contains imported asset files, but each pack retains its own license terms. Check the linked license or original download page before redistributing the source assets separately from the game.

## Repository layout

- `Assets/Scenes` - main menu, playable level, and sandbox scenes
- `Assets/Scripts` - gameplay and UI scripts
- `Assets/Prefabs` - player and reusable prefabs
- `Assets/Animations` - drawer and character animations/controllers
- `Assets/Audio`, `Assets/Music` - sound effects and music
- `Packages` - Unity Package Manager manifest and resolved package lock
- `ProjectSettings` - Unity editor and project configuration
