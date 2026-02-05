# AI Avatar MCP

[![License](https://img.shields.io/badge/License-Apache%202.0-blue.svg)](https://opensource.org/licenses/Apache-2.0)

[日本語版 README](README.ja.md)

A real-time AI-controlled avatar system that enables AI assistants
to interact with Unity-based 3D avatars via a custom implementation
of the Model Context Protocol (MCP).

## Features

- **Real-time Avatar Control**: Direct control of Unity avatars from AI assistants
- **VRM Model Support**: Load and manage VRM avatar models
- **Animation System**: Play animations, control movements, and facial expressions
- **Live State Synchronization**: Real-time avatar state updates at 15Hz
- **Claude Desktop Integration**: Native MCP tools for seamless AI interaction

## Why Model Context Protocol (MCP)?

This project is built around the idea that an AI-controlled avatar should be driven by
**context**, not just commands.

Through MCP, the system provides AI models with rich contextual information such as:

- Avatar state and current actions
- User position, orientation, and distance
- Spatial relationships between the user and the avatar

This allows AI assistants to reason about space, embodiment, and interaction,
rather than issuing simple animation or movement commands.

## System Architecture

```
AI Client (e.g. Claude Desktop) ←→ MCP Server (Node.js) ←→ Unity Avatar
```
The MCP server exposes avatar state and spatial information as contextual data for AI models, and receives action intents in return.

### Components

1. **avatar-mcp**: Node.js/TypeScript WebSocket server
   - MCP protocol implementation
   - Bridge between AI clients and Unity
   - Real-time message routing

2. **unity-avatar**: Unity 3D application
   - Avatar rendering and control
   - VRM model loading
   - Animation and pose management

## Quick Start

### Prerequisites

- Node.js 18+
- Unity 2022.3+
- Claude Desktop (for AI integration)

### Installation

1. **Clone the repository**
   ```bash
   git clone https://github.com/ishimoke/ai-avatar-mcp.git
   cd ai-avatar-mcp
   ```

2. **Start the MCP server**
   ```bash
   cd avatar-mcp
   npm install
   npm run dev
   ```

3. **Launch Unity**
   - Open `unity-avatar` project in Unity Editor
   - Play the scene `Assets/Scenes/SampleScene.unity`
   - Unity will auto-connect to the MCP server

4. **Configure Claude Desktop** (Optional)
   - Add MCP server configuration to Claude Desktop
   - Use avatar control tools directly in conversations

## Available MCP Tools (Context & Interaction APIs)

### Avatar Management
- `avatar_list_available_vrms` - List VRM models in StreamingAssets/Models
- `avatar_load_vrm` - Load specific VRM model
- `avatar_get_state` - Get current avatar state

### Movement & Animation
- `avatar_walk_to` / `avatar_teleport_to` - Move avatar to position
- `avatar_set_rotation` - Set avatar rotation using degree angles (Turn animations auto-trigger)
- `avatar_play_animation` - Play or stop animations by name (see Available Animations section)
- `avatar_stop_movement` / `avatar_stop_animation` - Stop actions
- `avatar_play_waving` / `avatar_stop_waving` - Gesture controls (legacy)

### Expressions
- `avatar_set_emotion` - Set exclusive emotion (automatically resets other emotions)
- `avatar_set_expression` - Control facial expressions (for additive expressions like visemes, eye control)
- `avatar_get_available_expressions` - List available expressions

### Information
- `avatar_get_available_animations` - List available animations
- `avatar_get_user_info` - Get current user position and orientation with relative positioning to avatar

## Available Animations

The system includes built-in animations with different behavior types. Use `avatar_get_available_animations` to discover animations at runtime or consult the list below.

### Loop Animations (Continue until stopped)
These animations repeat until explicitly stopped by calling `avatar_play_animation` with `play: false`:
- **Waving** - Greeting gesture animation
- **Cheering** - Celebratory animation with arm movements
- **HouseDancing** - Dynamic dance with rotation and movement
- **RobotHipHopDance** - Hip-hop style robot dance with full-body movement

### One-Shot Animations (Play once and return to idle)
These animations play once and automatically return to idle:
- **Jumping** - Vertical jump animation with ground clearance
- **HeadNodYes** - Affirmative head nod gesture
- **ShakingHeadNo** - Negative head shake gesture
- **QuickFormalBow** - Formal bow animation
- **Backflip** - Full backflip/somersault with aerial height
- **Disappointed** - Disappointed/discouraged pose

### Automatic Turn Animations
When using `avatar_set_rotation`, turn animations automatically play based on rotation direction:
- **RightTurn** - Auto-triggered when rotating right (clockwise)
- **LeftTurn** - Auto-triggered when rotating left (counter-clockwise)

Use `avatar_play_animation` with the animation name to control user-facing animations. Loop animations can be stopped by calling the same command with `play: false`. OneShot animations cannot be stopped manually and will complete automatically.

## User Interaction System

The system includes a camera-based user tracking system that enables natural AI-avatar interactions:

### Camera-Based User Tracking
- **Main Camera as User Viewpoint**: The system treats Unity's Main Camera position and rotation as the user's viewpoint
- **Real-time Position Tracking**: Continuous tracking of user position and orientation
- **VR-Ready Architecture**: Designed for future VR HMD integration

### User Movement Controls
Navigate the scene using keyboard controls:
- **W** - Move forward
- **S** - Move backward
- **A** - Turn left
- **D** - Turn right
- **Q** - Strafe left
- **E** - Strafe right

Movement speed and rotation speed are adjustable in the Unity Inspector (UserMovementController component).

### Relative Position Information
The `avatar_get_user_info` tool provides comprehensive spatial relationship data:
- **Absolute Position**: User's world coordinates (X, Y, Z)
- **Distance to Avatar**: Precise distance measurement
- **Directional Relationship**: 8-direction system (front, back, left, right, etc.)
- **Angular Information**: Angle from avatar's forward direction
- **Detailed Vectors**: Complete directional vectors for precise positioning

### Example Interactions
With this system, AI can understand and respond to spatial commands:
```
"Turn toward the user"
"Move closer to the user"
"Stand 3 meters away from the user"
"Move to the user's right side"
```

## VRM Model Setup

Place VRM files in `unity-avatar/Assets/StreamingAssets/Models/`:

```
StreamingAssets/Models/
├── character01.vrm
├── character02.vrm
└── subfolder/
    └── special-avatar.vrm
```

Use `avatar_list_available_vrms` to discover available models.

## Development

### MCP Server (avatar-mcp)
```bash
cd avatar-mcp
npm run build     # Compile TypeScript
npm run dev       # Development with auto-reload
npm start         # Production start
npm run clean     # Clean build artifacts
```

### Unity Project (unity-avatar)
- Open in Unity Editor 2022.3+ (tested with 6.2.10f1)
- Main scene: `Assets/Scenes/SampleScene.unity`
- Key scripts in `Assets/Scripts/`

### Poster Session Demo

The sample scene is configured for AI-powered poster presentation demos:

**Poster Setup:**
1. Place poster images in `Assets/Resources/Textures/`:
   - `poster-1.png` (left board)
   - `poster-2.png` (back board)
   - `poster-3.png` (right board)

2. Configure each board via Inspector:
   - Select PosterBoard-1, PosterBoard-2, or PosterBoard-3
   - Set `PosterDisplay` component **imagePath** to `Textures/poster-1` (etc.)
   - Set **useExternalPath** to `false` for project images, `true` for external files

3. Lighting is pre-configured for optimal poster visibility

### Configuration

**MCP Server:**
- Port: 8080
- WebSocket endpoint: `/mcp`
- Authentication: `dev-token` (configurable via `MCP_TOKEN`)

**Unity:**
- Auto-connects to `ws://localhost:8080/mcp`
- Configurable in `McpBridge` component

## Message Protocol

The system uses JSON-RPC 2.0 over WebSockets for communication:

```json
{
  "jsonrpc": "2.0",
  "id": "request-id",
  "method": "avatar_load_vrm",
  "params": {
    "filePath": "character01.vrm"
  }
}
```

## Examples

### Loading a VRM Model
```javascript
// Through Claude Desktop MCP
avatar_load_vrm({ filePath: "Rabbit.vrm" })

// Direct WebSocket
{
  "method": "load_vrm",
  "params": { "filePath": "Rabbit.vrm" }
}
```

### Moving Avatar
```javascript
// Walk to position
avatar_walk_to({ x: 5, y: 0, z: 3, speed: "walk" })

// Teleport instantly
avatar_teleport_to({ x: 10, y: 0, z: 5 })
```

### Rotating Avatar
```javascript
// Turn to face East (90 degrees)
avatar_set_rotation({ yaw: 90 })

// Face South with slight upward tilt
avatar_set_rotation({ yaw: 180, pitch: 15 })

// Complete rotation control
avatar_set_rotation({ yaw: 45, pitch: -10, roll: 5 })
```

## Troubleshooting

**Connection Issues:**
- Ensure MCP server is running on port 8080
- Check Unity Console for WebSocket connection logs
- Verify `dev-token` authentication

**VRM Loading:**
- Place VRM files in `StreamingAssets/Models/`
- Use forward slashes in file paths
- Check Unity Console for loading errors

**Performance:**
- State updates run at 15Hz by default
- Adjust `statePushHz` in Unity `McpBridge` component

## Contributing

1. Fork the repository
2. Create feature branch (`git checkout -b feature/amazing-feature`)
3. Commit changes (`git commit -m 'Add amazing feature'`)
4. Push to branch (`git push origin feature/amazing-feature`)
5. Open Pull Request

## License

This project is licensed under the Apache License 2.0 - see the [LICENSE](LICENSE) file for details.

## Acknowledgments

- [VRM Consortium](https://vrm.dev/) for VRM format specification
- [UniVRM](https://github.com/vrm-c/UniVRM) for Unity VRM support
- [Anthropic](https://www.anthropic.com) for Claude Desktop and MCP protocol

This project was developed with the assistance of AI tools, including Claude Code. All design decisions, code review, and final integration were performed by the author.
