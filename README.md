# CyberSpace

A 2D cybersecurity-themed space game built in Unity where you pilot a ship, discover targets, and hack into them using real-world penetration testing concepts — reconnaissance, enumeration, exploitation, and persistence.

## Gameplay

- **Fly your ship** across a procedurally-generated starfield in map mode
- **Discover target ships** on sensors as you explore
- **Hack targets** through a multi-stage terminal interface:
  - **Recon** — scan with tools like Nmap and Ping
  - **Enumeration** — identify services (HTTP, FTP, SMB, Telnet)
  - **Exploitation** — use SQLi, Hydra, or other attacks
  - **Persistence** — establish SSH backdoors
- **Walk around your ship interior** between missions — a pentagon-shaped hull with station bays

## Requirements

- **Unity 6** (version `6000.3.5f2` or compatible)
- Git with [Git LFS](https://git-lfs.github.com/) (for large binary assets)

## Setup

### 1. Clone the repository

```bash
git clone https://github.com/YOUR_USERNAME/CyberSpace.git
cd CyberSpace
```

### 2. Install Unity

1. Install [Unity Hub](https://unity.com/download)
2. In Unity Hub, go to **Installs > Install Editor**
3. Select **Unity 6** (`6000.3.5f2`) — if the exact version isn't listed, install the closest `6000.x` version
4. Include the **2D URP** template support during installation

### 3. Open the project

1. In Unity Hub, click **Open > Add project from disk**
2. Navigate to the cloned repo and select the `CyberSpace/` subfolder (the one containing `Assets/` and `ProjectSettings/`)
3. Unity will import assets — this may take a few minutes on first open

### 4. Run the game

1. Open the **Tutorial** scene: `Assets/_Project/Scenes/Tutorial.unity`
2. Press the **Play** button in the Unity Editor
3. Use **W** to thrust forward and the **mouse** to steer

## Controls

| Key | Action |
|-----|--------|
| W | Thrust forward (map mode) |
| Mouse | Steer ship toward cursor |
| WASD | Walk around (ship interior) |
| T | Open hacking terminal (when near a target) |
| Tab | Switch between map and interior views |

## Project Structure

```
CyberSpace/
├── Assets/
│   └── _Project/
│       ├── Art/              # Sprites and visual assets
│       ├── Editor/           # Editor-only build tools
│       ├── Machines/         # Machine config definitions (JSON)
│       ├── Prefabs/          # Reusable prefab GameObjects
│       ├── Resources/        # Runtime-loaded assets
│       ├── Scenes/           # Game scenes (Tutorial, etc.)
│       ├── ScriptableObjects/ # Data definitions (ships, tools, tutorials)
│       └── Scripts/          # C# game scripts (~42 files)
│           ├── Audio/        # Procedural SFX and audio management
│           ├── Hacking/      # Hack session, terminal, tool execution
│           ├── Ship/         # Ship control, interior, stations
│           ├── UI/           # HUD, tutorial tracker, overlays
│           ├── Utility/      # Helpers and placeholder generation
│           └── World/        # Discovery system, enemy spawning
└── ProjectSettings/          # Unity project configuration
```

## Tech Stack

- **Unity 6** with **2D Universal Render Pipeline (URP)**
- **Procedural audio** — all SFX generated at runtime via `SynthSFX` (no audio files needed)
- **ScriptableObject-driven data** — ships, hack tools, tutorial steps all defined as SO assets
- **Event-driven architecture** — central `EventBus` decouples systems

## Contributing

This is an educational project exploring cybersecurity concepts through gameplay. Contributions and feedback are welcome — open an issue or submit a pull request.

## License

This project is provided for educational purposes. See [LICENSE](LICENSE) for details.
