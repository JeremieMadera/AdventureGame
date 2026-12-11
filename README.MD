# Adventure Game (COMP2400 Capstone)

A text-based object-oriented dungeon exploration game built incrementally in C# (.NET 10) with an xUnit test suite.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (verified with SDK `10.0.200`)
- [Git](https://git-scm.com/)

## Clone, Build, Test, and Run

Run the following commands from a terminal to reproduce the full setup and execution:

```bash
git clone https://github.com/JeremieMadera/AdventureGame.git
cd AdventureGame
dotnet restore
dotnet build
dotnet test
dotnet run --project src/AdventureGame
```

> **Note:** The default branch on GitHub (`lesson-01`) merges every incremental lesson (`lesson-01` through `lesson-10`) and contains the complete final solution.

## Repository Structure

```text
AdventureGame/
├── AdventureGame.slnx
├── .gitignore
├── README.MD
├── RTM.MD
├── src/
│   └── AdventureGame/
│       ├── AdventureGame.csproj
│       ├── Program.cs              # World setup, command loop, central Grue & Victory checks
│       ├── Room.cs                 # Room graph, items, doors, interactables, goblins, chest
│       ├── Player.cs               # Location, return route, health, inventory, movement/transfers
│       ├── PlayerHealth.cs         # Healthy / Wounded / Defeated state enum
│       ├── Item.cs                 # Base collectible item with virtual TryUse
│       ├── Lamp.cs                 # Light source item (illuminates room while switched on)
│       ├── Potion.cs               # Restorative item (heals Wounded -> Healthy and is consumed)
│       ├── Weapon.cs               # Combat item (defeats and removes named Goblin in current room)
│       ├── Door.cs                 # Bidirectional passage blocker (locked or unlocked)
│       ├── Lever.cs                # Interactive mechanism enabling Storage NORTH <-> Workshop SOUTH
│       ├── Goblin.cs               # Guard creature blocking Workshop EAST
│       ├── TreasureChest.cs        # Locked container releasing the designated Treasure item
│       ├── ICommand.cs             # Gameplay command contract
│       ├── IOpenable.cs            # Shared openable capability (Door, TreasureChest)
│       ├── IInteractable.cs        # Shared interactive capability (Lever)
│       ├── GoCommand.cs
│       ├── LookCommand.cs
│       ├── TakeCommand.cs
│       ├── DropCommand.cs
│       ├── InventoryCommand.cs
│       ├── UseCommand.cs
│       ├── OpenCommand.cs
│       ├── InteractCommand.cs
│       └── MapCommand.cs           # Bonus: live ASCII dungeon map command
└── tests/
    └── AdventureGame.Tests/
        ├── AdventureGame.Tests.csproj
        ├── RoomTests.cs
        ├── RoomConnectionTests.cs
        ├── PlayerTests.cs
        ├── InputTests.cs
        ├── ItemTests.cs
        ├── TakeTests.cs
        ├── DarknessStateTests.cs
        ├── CommandDispatchTests.cs
        ├── LampTests.cs
        ├── DoorTests.cs
        ├── LeverTests.cs
        ├── GoblinTests.cs
        ├── ItemUseTests.cs
        ├── InteractableTests.cs
        ├── TreasureChestTests.cs
        ├── GrueCommandTests.cs
        └── MapCommandTests.cs
```

## Supported Commands

All commands are case-insensitive:

| Command | Description |
|---|---|
| `GO <direction>` | Move `NORTH`, `SOUTH`, `EAST`, or `WEST` through available exits. |
| `LOOK` | Inspect the current room's description, exits, items, doors, mechanisms, creatures, and chest. |
| `TAKE <object>` | Pick up a collectible item from the current room. |
| `DROP <object>` | Drop a carried item into the current room. |
| `USE <object> [ON <target>]` | Use a carried item (e.g., `USE LAMP`, `USE POTION`, `USE WEAPON ON GOBLIN`). |
| `OPEN <object>` | Open a door or container (e.g., `OPEN WOODEN DOOR`, `OPEN IRON DOOR`, `OPEN TREASURE CHEST`). |
| `INTERACT <object>` | Activate an interactive mechanism in the room (e.g., `INTERACT LEVER`). |
| `INVENTORY` | List all carried items and their descriptions. |
| `MAP` | **(Bonus)** Display the live ASCII dungeon map showing your position, dark rooms, doors, and unlocked passages. |
| `QUIT` | Exit the game voluntarily. |

## Dungeon Layout & Winning Route

- **Entrance** (`lit`): Connected `SOUTH` to **Cellar** (via unlocked closed **Wooden Door**) and `EAST` to **Gallery**.
- **Gallery** (`lit`): Contains **Old Coin**, **Copper Ring**, and **Lamp**; connected `NORTH` to **Archive** and `EAST` to **Storage** (via locked **Iron Door**).
- **Archive** (`dark`): Contains **Brass Token** and **Iron Key**. Requires active light (`Lamp`) or safe immediate retreat (`GO SOUTH`).
- **Storage** (`lit`): Contains **Weapon** and **Lever** (`INTERACT LEVER` opens `NORTH` to **Workshop**).
- **Workshop** (`lit`): Contains **Potion** and **Goblin** (guards `EAST` to **Inner Hall**).
- **Inner Hall** (`lit`): Contains **Chest Key** and locked **Treasure Chest** (holds **Treasure**).

Quick winning sequence from **Entrance**:

```text
GO EAST -> TAKE LAMP -> USE LAMP -> GO NORTH -> TAKE IRON KEY -> GO SOUTH ->
OPEN IRON DOOR -> GO EAST -> TAKE WEAPON -> INTERACT LEVER -> GO NORTH ->
GO EAST -> TAKE POTION -> USE POTION -> USE WEAPON ON GOBLIN -> GO EAST ->
TAKE CHEST KEY -> OPEN TREASURE CHEST -> TAKE TREASURE
```

## Verification Summary

- `dotnet build`: 0 warnings, 0 errors
- `dotnet test`: 102/102 xUnit tests passing
- See [RTM.MD](RTM.MD) for the complete GDD Requirement Traceability Matrix.
