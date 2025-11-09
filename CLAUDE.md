# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

This is an AI Avatar system with real-time control capabilities, consisting of two main components:

- **avatar-mcp**: Node.js/TypeScript WebSocket server that acts as a bridge between AI clients and Unity
- **unity-avatar**: Unity 3D application that renders and controls the avatar

The system uses a custom MCP (Model Control Protocol) for real-time communication between AI systems and the Unity avatar.

## Architecture

### avatar-mcp (Node.js Server)
- WebSocket server on port 8080 at `/mcp` endpoint
- Handles authentication via `Sec-WebSocket-Protocol` header with token
- Manages connections from Unity clients and AI clients
- Broadcasts state updates from Unity to subscribed AI clients
- Routes commands from AI clients to Unity

### unity-avatar (Unity Client)
- Unity 3D project with avatar control systems
- Connects to MCP server via WebSocket
- Provides real-time avatar state updates (pose, animation, blendshapes)
- Receives and executes avatar control commands

### Key Components

**Unity Avatar Controllers:**
- `PoseController`: Handles avatar position/rotation
- `AnimationController`: Manages animation playback
- `BlendshapeController`: Controls facial expressions
- `McpBridge`: WebSocket communication with MCP server

**Network Layer:**
- JSON-RPC based message protocol
- Real-time state synchronization at 15Hz
- Thread-safe message queuing for Unity main thread

## Common Development Commands

### avatar-mcp (Node.js)
```bash
cd avatar-mcp
npm install          # Install dependencies
npm run build        # Compile TypeScript to JavaScript
npm run dev          # Build and start server
npm start            # Start server (requires prior build)
npm run clean        # Remove build artifacts
```

### unity-avatar
- Open project in Unity Editor (Unity 2022.3+ recommended)
- Build process handled through Unity Editor
- Scene: `Assets/Scenes/SampleScene.unity`

## Development Setup

1. Start the MCP server:
   ```bash
   cd avatar-mcp
   npm run dev
   ```

2. Open Unity project and play the scene
3. Unity will auto-connect to `ws://localhost:8080/mcp` with token `dev-token`

## Key Configuration

### Environment Variables
- `MCP_TOKEN`: Authentication token for WebSocket connections (default: "dev-token")

### Unity Configuration (McpBridge component)
- `serverUrl`: WebSocket server URL (default: "ws://localhost:8080/mcp")
- `authToken`: Authentication token (default: "dev-token") 
- `statePushHz`: State update frequency (default: 15Hz)
- `avatarId`: Identifier for the avatar instance

## Message Protocol

The system uses JSON-RPC 2.0 over WebSockets:

### Avatar Control Commands (AI Client → Unity)
- `set_pose`: Update avatar position/rotation
- `set_rotation`: Set avatar rotation using simple degree angles (yaw/pitch/roll)
- `play_animation`: Play or stop specific animation by name with automatic type detection (Loop/OneShot)
- `set_blendshape`: Control facial expressions (legacy, prefer `set_expression`)
- `set_expression`: Set VRM expression with weight (0.0-1.0 range)
- `set_emotion`: Set exclusive emotion (automatically resets other emotions to 0)
- `load_vrm`: Load VRM model from StreamingAssets/Models directory
- `move_to`: Move avatar to specified position with walking/running animation
- `stop_movement`: Stop current avatar movement

### State Updates (Unity → AI Clients)
- `state_update`: Periodic avatar state broadcast including pose, animation, and blendshape data

### Management Commands
- `get_avatar_state`: Request current avatar state
- `subscribe_state`: Subscribe to state updates
- `list_available_vrms`: List available VRM model files in StreamingAssets/Models directory
- `get_available_animations`: Get list of available animation clips
- `get_available_expressions`: Get list of available expressions and blendshapes
- `get_user_info`: Get current user position, orientation, and relative positioning to avatar

## Animation System

The system includes a sophisticated animation management system with two types of animations:

### AnimationType System
- **Loop Animations**: Continue playing until explicitly stopped (bool parameters in Animator)
  - User-controllable: `Waving`, `Cheering`, `HouseDancing`, `RobotHipHopDance`
  - Internal: `HappyIdle` (default idle state), `Walk` (movement system)
  - Controlled by `Play{AnimationName}` bool parameters
  - Can be stopped with `play: false`

- **OneShot Animations**: Play once and automatically return to idle (trigger parameters in Animator)
  - User-controllable: `Jumping`, `HeadNodYes`, `ShakingHeadNo`, `QuickFormalBow`, `Backflip`, `Disappointed`
  - Internal: `RightTurn`, `LeftTurn` (rotation system)
  - Controlled by `Play{AnimationName}` trigger parameters
  - Cannot be manually stopped (complete automatically)

### Naming Convention
- All animation identifiers use **CamelCase** (e.g., `RobotHipHopDance`, `HeadNodYes`)
- FBX file names may contain spaces (e.g., `Robot Hip Hop Dance.fbx`)
- Animation clip names, Animator states, and parameters use CamelCase
- Internal/automatic animations excluded from `get_available_animations` response:
  - `HappyIdle`, `Walk`, `RightTurn`, `LeftTurn`

### Root Motion Configuration
- **RobotHipHopDance**: Rotation and XZ movement enabled for dynamic dance (Bake Into Pose)
- **Backflip**: Vertical movement enabled for realistic aerial motion (Bake Into Pose Y)
- **Jumping**: Vertical movement enabled for realistic ground clearance
- **HouseDancing**: Rotation and XZ movement enabled for dynamic dance
- **Cheering/Waving**: In-place animations without translation
- **HeadNodYes/ShakingHeadNo/QuickFormalBow**: In-place head/body gestures without translation
- **Disappointed**: In-place animation without translation

### Implementation Details
- Automatic type detection in `AnimationController.cs`
- Mixamo animation integration with proper Root Motion settings
- Root Motion Node set to `<None>` to maintain proper positioning
- JsonUtility-compatible serialization for MCP communication
- Automatic controller detection and setup
- `GetAvailableAnimations()` filters out internal/automatic animations

## User Management System

The system includes a camera-based user tracking system that enables spatial interaction between AI and users.

### Camera-Based User Tracking
- **UserManager Component**: Manages user position and orientation tracking
- **Main Camera Integration**: Uses Unity's Main Camera as user viewpoint
- **Automatic Detection**: UserManager automatically finds and connects to Main Camera
- **VR-Ready Architecture**: Designed for seamless VR HMD integration

### User Movement Control
- **UserMovementController**: Keyboard-based movement for user (Main Camera)
- **Controls**:
  - W: Move forward
  - S: Move backward
  - A: Turn left
  - D: Turn right
  - Q: Strafe left (horizontal movement)
  - E: Strafe right (horizontal movement)
- **Configurable Settings**: Movement speed and rotation speed adjustable in Inspector
- **VR-Ready Design**: Prepared for future VR controller integration

### Relative Position Calculation
- **8-Direction System**: front, back, left, right, front-left, front-right, back-left, back-right
- **Distance Measurement**: Precise 3D distance calculation between user and avatar
- **Angular Calculation**: Angle from avatar's forward direction (0-360°)
- **Vector Information**: Complete directional vectors for spatial understanding

### Implementation Details
- UserManager automatically detects Main Camera at startup
- McpBridge integrates with UserManager for MCP protocol communication
- RelativePositionInfo provides comprehensive spatial relationship data
- JsonUtility-compatible serialization for MCP responses
- Automatic fallback handling when UserManager or Camera is not available

### Usage Examples
```json
{
  "name": "User",
  "position": [0.0, 1.0, -10.0],
  "rotation": [0.0, 0.0, 0.0, 1.0],
  "is_active": true,
  "distance_to_avatar": 10.0,
  "direction_from_avatar": "back",
  "angle_from_avatar_forward": 180.0,
  "detailed_direction": "10.00m away in direction (X:0.00, Y:1.00, Z:-1.00)"
}
```

## Expression System

The system supports VRM 1.0 expressions for facial animations and emotions.

### VRM Expression Support
- **Preset Expressions**: Standard VRM 1.0 expressions supported by all compliant models
  - Emotions: `happy`, `angry`, `sad`, `relaxed`, `surprised`
  - Mouth shapes (visemes): `aa`, `ih`, `ou`, `ee`, `oh`
  - Eye control: `blink`, `blinklist`, `blinkright`, `lookdown`, `lookup`, `lookleft`, `lookright`
- **Custom Expressions**: Model-specific expressions defined in the VRM file
- **Fallback**: Traditional blendshapes for non-VRM models

### Exclusive Emotion Control
- **`set_emotion` command**: Designed for efficient emotion switching
  - Automatically resets all other emotions to 0
  - Only one emotion active at a time: `happy`, `angry`, `sad`, `relaxed`, `surprised`, `neutral`
  - Reduces network calls from 4+ to 1 when switching emotions
  - Default weight: 1.0, default duration: 300ms
- **Additive Expressions**: Other expressions (visemes, eye control, blink) are additive and can be combined
- **Use `set_expression`** for non-emotion expressions (aa, lookLeft, blink, etc.)

### Implementation Details
- BlendshapeController automatically detects VRM expressions on model load
- Expression weights: 0.0 (neutral) to 1.0 (full intensity)
- Supports both VRM Expression API and traditional SkinnedMeshRenderer blendshapes
- Case-insensitive expression name matching
- `get_available_expressions` returns all available expressions for loaded model
- Server-side exclusive emotion group management for efficiency

## Poster Session Demo Scene

The system includes a demo scene configured for AI-powered poster session presentations.

### Scene Setup

**Poster Board Configuration:**
- 3 vertical poster boards positioned in a triangle around the user
- **Left Board**: Position (-5, 1.08, 0), Rotation (90, 0, -90)
- **Back Board**: Position (0, 1.08, 5), Rotation (90, 0, 180)
- **Right Board**: Position (5, 1.08, 0), Rotation (90, 0, 90)
- Board dimensions: 3.84m wide × 2.16m tall (384cm × 216cm)
- All boards oriented vertically with bottom edge at ground level, facing toward origin

### Displaying Poster Images

#### Setup Instructions

1. **Prepare Poster Images:**
   - Create 3 PNG images (any resolution, will be scaled)
   - Place in: `Assets/Resources/Textures/`
   - Name them: `poster-1.png`, `poster-2.png`, `poster-3.png`

2. **PosterDisplay Component:**
   - Each poster board has a `PosterDisplay` component
   - Use Inspector to configure:
     - **imagePath**: Path to image (e.g., `Textures/poster-1`)
     - **useExternalPath**: `false` for project assets, `true` for external files

3. **Material Setup:**
   - Each board uses a dedicated Material (PosterMaterial-1/2/3)
   - Shader: URP/Lit (compatible with VR)

#### Runtime Configuration

**For Project Images:**
```
imagePath: Textures/poster-1
useExternalPath: false
```

**For External Images:**
```
imagePath: C:/path/to/poster-1.png
useExternalPath: true
```

### Lighting Configuration

**Directional Light:**
- Main light source illuminating left and back posters
- Configured for even illumination across the scene

**Spot Light:**
- Supplementary light for right poster board
- Ensures all three posters are equally visible
- Indirect Multiplier set to 0 for clean, focused lighting

### Usage for AI Presentations

1. **Load Avatar**: Use `avatar_load_vrm` to display avatar
2. **Position Avatar**: Avatar automatically positioned at origin
3. **Provide Context to AI**:
   - Include poster descriptions in AI prompt
   - Specify poster locations
   - AI can reference posters while explaining
4. **User Navigation**: Use WASDQE keys to move around scene and view posters from different angles