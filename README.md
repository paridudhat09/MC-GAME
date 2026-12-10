# Scrap Recycling Factory Tycoon

A 3D idle tycoon mobile game built with **Unity 6 LTS (`6000.6.6f1`)**, **Universal Render Pipeline (URP 17.6.0)**, and **uGUI** for **Android Portrait (`1080x1920`)**. Build and automate your recycling factory across **all 36 Indian States & Union Territories** with zero ads and zero real-money in-app purchases.

---

## Core Gameplay & Features

- **Step-by-Step Factory Building & Interactive Finger Tutorial**
  - Interactive animated pointing-finger onboarding (`TutorialCoachController`) guides players from building the Conveyor Track and Blue Sorter to manual scrap collection and hiring the Collector Bot.
  - Replayable **5-stop Interactive Finger Guide** accessible anytime from **Settings -> HOW TO PLAY -> FINGER GUIDE**.
- **6 Recycling Machines & 3D Conveyor Pipeline**
  - Unlock and upgrade `Sorter`, `Shredder`, `Washer`, `Melter`, `Packer`, and `Packing Station` (`x1 / x10 / x100 / Max` bulk upgrades with 25-level milestones).
  - Live incoming scrap delivery trucks, conveyor item evolution (gears, tires, bottles, drums, shards, ingots, hex pellets), packed crate stacking, and outbound export delivery trucks.
- **5 Automated Eco Bots**
  - Hire and upgrade `Collector Bot`, `Loader Bot`, `Repair Drone`, `Seller AI`, and `Packer Bot` for 24/7 idle coin generation and efficiency boosts.
- **10 Factory Stages & Eco Rebirth**
  - Expand your scrap yard from **Stage 1 to Stage 10**, perform **Eco Rebirth** for permanent **Green Points** income multipliers, and manage buyer orders and Eco City export districts.
- **36 Indian States Expansion & Trophies**
  - Interactive **India Map** (`IndiaMapPanel`) and state selector across all 36 Indian States & Union Territories (`Gujarat` starting state to full **Green India** completion), per-state fresh factory progression with rising upgrade costs, milestone trophies (`10 / 20 / 30 / 36`), and **New Game+ (2x)** mode.
- **Audio, VFX, Cloud Save & Policies**
  - Procedural factory BGM, Green India victory music, 6 mobile SFX cues, 3D particle bursts, daily login rewards, offline earnings calculation, anonymous Unity Cloud Save support, local integrity-checked save backups (`SaveSystem`), Developer Info overlay, and live Privacy Policy / Terms of Use links.

---

## Project Structure

```text
Assets/_Project/
├── Art/             # URP materials, textures, procedural meshes, UI panels & icons
├── Audio/           # Factory BGM, Victory BGM, and SFX clips
├── Resources/       # EconomyCatalog, StateCatalog, and AudioLibrary ScriptableObjects
├── Scenes/          # Boot.unity -> MainMenu.unity -> Game.unity
├── ScriptableObjects/
│   ├── IndianStates/  # 36 IndianStateSO assets
│   ├── Machines/      # 6 MachineDataSO assets
│   ├── Stages/        # 10 StageDataSO assets
│   └── Workers/       # 5 WorkerDataSO assets
└── Scripts/
    ├── Core/          # GameManager, SaveSystem, EventBus, AudioManager, BootLoader
    ├── Economy/       # EconomyManager, OrderManager, OfflineEarningsManager
    ├── Factory/       # ConveyorSystem, FactoryMachine, Trucks, StageManager, VFX
    ├── States/        # StateProgressionManager, TrophyManager, StateCatalogSO
    ├── UI/            # HUDController, Drawers, Popups, IndiaMapPanel, TutorialCoachController
    ├── Utils/         # NumberFormatter, ObjectPool
    └── Workers/       # BotController, BotFleetController
Docs/
├── PRIVACY_POLICY.md
└── TERMS_OF_USE.md
```

---

## Tech Stack

- **Engine:** Unity `6000.6.6f1` (Unity 6)
- **Rendering:** Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.6.0`)
- **UI & Input:** Unity UI (`com.unity.ugui` `2.6.0`), TextMeshPro, Input System (`1.20.0`), Cinemachine (`3.1.8`)
- **Services:** Unity Services Authentication (`3.9.0`), Cloud Save (`3.4.2`)

---

## Getting Started

1. Open the project in **Unity `6000.6.6f1`**.
2. Open `Assets/_Project/Scenes/Boot.unity` (or play directly from `MainMenu.unity` / `Game.unity` via `RuntimeAutoBootstrap`).
3. Switch Game View to portrait (`1080x1920`) and press **Play**.

## Legal

- [Privacy Policy](Docs/PRIVACY_POLICY.md)
- [Terms of Use](Docs/TERMS_OF_USE.md)
