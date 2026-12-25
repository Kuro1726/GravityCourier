# Gravity Courier (Bưu Tá Trọng Lực)

A 2D physics puzzle game made with Unity. Launch a courier from one planet to another, using gravity to bend the flight path and deliver the mail. The in-game text is in Vietnamese.

**Status:** in development, 3 levels, no public build yet.

## How to play

- Drag with the left mouse button from the courier to aim, then release to launch.
- `A` / `D` or the left / right arrows: fire side thrusters (limited fuel).
- `R`: restart. `N`: next level after a win. `Esc`: pause.
- Reach the target planet to win. Collect all 3 parcels on the way for a perfect delivery.
- You lose if you hit another planet, leave the map, or fly for more than 20 seconds.

## Run

Open the project in Unity `6000.3.14f1`, open `Assets/Scenes/Main.unity`, and press Play.

## Code

| File | Role |
|---|---|
| `Assets/Scripts/GravitySim.cs` | Fixed-step gravity, collision and parcel logic, independent of the scene |
| `Assets/Scripts/Level.cs` | Planet and parcel data for each level |
| `Assets/Scripts/Game.cs` | Input, game states and the flight loop |
| `Assets/Editor/ProjectTools.cs` | Editor tool that tries launch angles and speeds to check each level can be solved |
| `art/` | Python scripts that generate the sprites and audio |

## AI assistance

This project is also an experiment in making a game with AI tools. The log is in [NHAT_KY.md](NHAT_KY.md) (Vietnamese).
