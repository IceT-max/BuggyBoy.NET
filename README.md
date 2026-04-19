# Buggy Boy .NET

A recreation of the classic 1985 Buggy Boy arcade game, built with **MonoGame** and **.NET 8**.

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4) ![MonoGame](https://img.shields.io/badge/MonoGame-3.8.1-E73C00) ![Platform](https://img.shields.io/badge/platform-Windows-0078D6)

## About

Buggy Boy is a top-down racing game where you drive a dune buggy through an obstacle course, collecting flags for points and avoiding crashes. This .NET port faithfully recreates the gameplay feel of the original arcade cabinet.

## Features

- Procedurally generated road with obstacles, flags and bumpers
- Bonus flags for extra points
- Multiple difficulty levels
- Crash and game over animations
- Persistent high score table (SQLite)
- Name entry screen
- Procedural sound effects (no audio files required)

## Architecture

```
BuggyBoy/
├── Core/          # GameEngine — main game loop and state machine
├── Entities/      # Player, Obstacle, Flag, Bumper, BonusFlag
├── World/         # Road generation and scrolling
├── Rendering/     # DrawBatch and Renderer (procedural pixel graphics)
├── Audio/         # SoundManager + SoundGenerator (NAudio, no asset files)
├── Data/          # HighScoreRepository (SQLite via Microsoft.Data.Sqlite)
├── Screens/       # HighScoreScreen, NameEntryScreen
└── BuggyBoyGame.cs  # MonoGame Game subclass, app state machine
```

## Requirements

- Windows 10/11
- [.NET 8 Runtime](https://dotnet.microsoft.com/download/dotnet/8)

## Build & Run

```bash
git clone https://github.com/IceT-max/BuggyBoy.NET.git
cd BuggyBoy.NET
dotnet run --project BuggyBoy
```

## Controls

| Key | Action |
|-----|--------|
| ← / → | Steer |
| ↑ | Accelerate |
| ↓ | Brake |
| 1 / 2 / 3 | Select difficulty |
| Enter | Start / Confirm |
| Escape | Quit |

## Dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| MonoGame.Framework.WindowsDX | 3.8.1.303 | Game framework |
| FontStashSharp.MonoGame | 1.3.3 | Text rendering |
| NAudio | 2.2.1 | Audio playback |
| Microsoft.Data.Sqlite | 9.0.0 | High score persistence |

## License

MIT
