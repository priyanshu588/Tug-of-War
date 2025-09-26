# Tug of War Game - Plavox Framework Integration

## Overview
This Tug of War game has been refactored to be fully compatible with the Plavox framework, following the established patterns and architecture.

## Key Changes Made

### 1. **Removed Decoupled Components**
- ❌ Custom `NetworkManager.cs` - Replaced with Plavox GameManager
- ❌ Custom `NetworkRPCManager.cs` - Replaced with Plavox RPC patterns
- ❌ Custom `TugofWarGameManager.cs` - Replaced with Plavox-compatible GameManager
- ❌ Custom `NetworkPlayer.cs` - Replaced with `OwnedNetworkBehaviour` pattern

### 2. **Added Plavox Framework Integration**
- ✅ `SceneManager.cs` - Inherits from `PlavoxSceneManager<T>`
- ✅ `RopeController.cs` - Uses `NetworkBehaviour` with Plavox patterns
- ✅ `ClickController.cs` - Inherits from `OwnedNetworkBehaviour`
- ✅ `PlayerController.cs` - Inherits from `OwnedNetworkBehaviour`
- ✅ `GameManager.cs` - Plavox-compatible game management

### 3. **Plavox Framework Features Implemented**

#### **Scene Management**
```csharp
public class SceneManager : PlavoxSceneManager<SceneManager>
{
    protected override IEnumerator Async_PrepareScene()
    {
        // Game-specific initialization
        yield break;
    }
}
```

#### **Network Behavior**
```csharp
public class Player : NetworkBehaviour, IPointerClickHandler
{
    private void Start()
    {
        // Subscribe to game events
        Plavox.Scripts.GameManager.onGameStart.SubscribeOrInvoke(OnGameStart);
    }
}
```

#### **Bot Class Pattern**
```csharp
public class Bot : MonoBehaviour
{
    private void Start()
    {
        // Subscribe to game events
        Plavox.Scripts.GameManager.onGameStart.SubscribeOrInvoke(OnGameStart);
    }
}
```

#### **Plavox Tags and Layers**
```csharp
public const PlavoxTag
    TAG_ROPE = PlavoxTag.EntityA,
    TAG_PLAYER = PlavoxTag.Player,
    TAG_INDICATOR = PlavoxTag.EntityB;

public const PlavoxLayer
    LAYER_LOCAL = PlavoxLayer.PhysicsAware_LocalPlayer,
    LAYER_ENEMY = PlavoxLayer.PhysicsAware_EnemyPlayer;
```

#### **RPC Patterns**
```csharp
[Rpc(RpcSources.All, RpcTargets.All)]
public void RPC_AddPullForce(float force, string plavoxId)
{
    // Synchronized rope movement
}
```

## Game Structure

### **Core Components**

1. **SceneManager** - Handles scene initialization and player setup
2. **RopeController** - Manages rope position and game end conditions
3. **Player** - Handles human player input and pull mechanics
4. **Bot** - Manages AI player behavior and automatic pulling
5. **GameManager** - Controls game flow and UI

### **Game Flow**

1. **Initialization** - SceneManager sets up players and game objects
2. **Game Start** - Players can start pulling the rope
3. **Gameplay** - Real-time rope pulling with network synchronization
4. **Game End** - Winner determined by rope position or time limit

## Setup Instructions

### **1. Scene Setup**
- Add `SceneManager` prefab to the scene
- Add `RopeController` to the rope object
- Add `Player` component to human player objects
- Add `Bot` component to AI player objects
- Add `GameManager` to a UI object

### **2. Prefab Configuration**
- Ensure all prefabs have the correct Plavox tags and layers
- Set up particle effects and audio clips
- Configure pull force values for Player and Bot components
- Set bot difficulty (min/max delay times)

### **3. Network Setup**
- The game automatically uses Plavox's networking system
- No custom network setup required
- Bot support is built-in

## Features

### **Multiplayer Support**
- Real-time rope pulling synchronization
- Player ownership management
- Network state synchronization

### **Bot Support**
- AI players for single-player mode
- Configurable difficulty levels
- Automatic bot behavior

### **Visual Effects**
- Particle effects for player actions
- Sound effects for rope pulling
- UI feedback for game state

### **Game Modes**
- Multiplayer (2 players)
- Single-player vs Bot
- Time-limited matches

## Integration with Plavox Framework

### **Game Entry Point**
The game is automatically registered in `PlavoxSettings` and can be launched through the Plavox game launcher.

### **Score Management**
Uses Plavox's built-in scoring system for tracking wins/losses.

### **Logging**
Integrated with Plavox's logging system for debugging and monitoring.

### **Sound Management**
Uses Plavox's `SoundManager` for audio playback.

## Usage

1. **Launch Game** - Start through Plavox game launcher
2. **Select Mode** - Choose multiplayer or single-player
3. **Play** - Tap/click to pull the rope
4. **Win** - Pull the rope to your side to win

## Technical Notes

- **Network Synchronization**: Rope position is synchronized across all clients
- **Input Handling**: Supports both mouse and touch input
- **Performance**: Optimized for mobile devices
- **Scalability**: Easy to add more players or game modes

## Troubleshooting

### **Common Issues**
1. **Players not spawning** - Check Plavox tags and layers
2. **Network sync issues** - Verify RPC calls are working
3. **Bot not working** - Check AI coroutine is starting
4. **UI not updating** - Verify GameManager references

### **Debug Tips**
- Use Plavox logging system for debugging
- Check network connection status
- Verify game state transitions
- Monitor RPC calls in network inspector
