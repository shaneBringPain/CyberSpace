# CyberSpace - Setup Guide

## Step 0: Create Unity Project

1. Open **Unity Hub** → New Project
2. Template: **2D (URP)**
3. Name: `CyberSpace`, Location: `/home/shane/`
4. Create — Unity creates its structure around the existing scripts

## Step 1: Install Packages

Window → Package Manager → Unity Registry:
- **Input System** (required for WASD + mouse)
- **Cinemachine** (2D camera follow)
- **TextMeshPro** (auto-imported, import essentials when prompted)

## Step 2: Build Tutorial Assets

After Unity compiles the scripts:

**CyberSpace menu → Build Tutorial Assets**

This creates all ScriptableObject assets under:
```
Assets/_Project/ScriptableObjects/Definitions/
  Tools/          (nmap, dirb, hydra, ssh-backdoor)
  Ships/          (Ship_BeginnerHydra)
  HackBlueprints/ (Blueprint_BeginnerShip_Hydra + all nodes/stages)
  TutorialSteps/  (Step01..Step08)
```

## Step 3: Setup Tutorial Scene

**CyberSpace menu → Setup Tutorial Scene**

Creates `Assets/_Project/Scenes/Tutorial.unity` with:
- PlayerShip + Rigidbody2D + PlayerShipController
- TutorialShip_Hydra (enemy)
- All Manager GameObjects
- UI Canvas with TerminalPanel + TutorialHighlightPanel

## Step 4: Manual Inspector Wiring

After scene creation, wire these in Inspector:

### TutorialShip_Hydra (ShipInstance)
- `Data` → `Ship_BeginnerHydra`

### PlayerShip (PlayerShipController + PlayerInput)
- Create Input Actions: `Assets/_Project/Scripts/Core/CyberSpaceInputActions.inputactions`
  → Already exists, just assign it to the **PlayerInput** component
- Set PlayerInput **Behavior** to `Invoke Unity Events` or `Send Messages`

### HackSessionManager
- `Terminal` → drag `TerminalPanel` object

### FleetManager
- `Player Stats` → drag `PlayerShip`

### DiscoverySystem
- `Player Transform` → drag `PlayerShip`
- `Player Stats` → drag `PlayerShip`

### WorldChunkManager
- `Player Transform` → drag `PlayerShip`
- `Player Stats` → drag `PlayerShip`
- `Spawn Manager` → drag `SpawnManager`

### TutorialManager
- `Steps[]` → drag Step01 through Step08 (in order)
- `Highlight` → drag `TutorialHighlightPanel`
- `Terminal` → drag `TerminalPanel`
- `Tutorial Target Ship` → drag `TutorialShip_Hydra`

### GameManager
- `Fleet Manager` → drag `FleetManager`
- `Hack Session Manager` → drag `HackSessionManager`
- `Discovery System` → drag `DiscoverySystem`
- `Tutorial Manager` → drag `TutorialManager`

## Step 5: Cinemachine Camera

1. Hierarchy → right-click → Cinemachine → **2D Camera**
2. Set `Follow` → `PlayerShip`
3. Set `Lens > Orthographic Size` = 15
4. Adjust `Body > Dead Zone` for comfortable feel

## Step 6: Terminal UI Prefab

The TerminalPanel needs child objects:
- `ScrollRect` (for scrolling output)
  - `Viewport` → `LineContainer` (Vertical Layout Group)
  - `Scrollbar Vertical`
- `ChoiceContainer` (Vertical Layout Group, at bottom)
- `ProgressBar` (UI Slider, hidden by default)
- `ProgressLabel` (TextMeshPro)

Assign `TerminalUIController` references in Inspector.

## Step 7: TerminalLine Prefab

Create a prefab:
- `TerminalLine` component
- `TextMeshProUGUI` child
  - Font: monospace (e.g. Liberation Mono or similar)
  - Font size: 12
  - Color: #00FF41 (green)

## Verify Phases

| Phase | Test |
|-------|------|
| 2 | WASD moves ship, rotates toward mouse |
| 3 | Fly to TutorialShip, press T → terminal opens |
| 4 | Tutorial choices appear, Hydra runs 8s timer |
| 5 | Complete hack → ship turns cyan, discovery range grows |
| 7 | Full tutorial plays step by step |

## Adding New Enemy Ships (Zero Code)

1. Solve a CTF challenge
2. **CyberSpace → Build Tutorial Assets** as reference, or manually:
   - Create `DecisionNodeData` assets for each choice point
   - Create `HackStageData` for each phase (Recon/Enum/Exploit/Persist)
   - Create `HackBlueprint` → drag stages in order
   - Create `ShipData` → assign blueprint
3. Spawn weight > 0 = appears in random world spawning
4. Spawn weight = 0 = manually placed in scene only
