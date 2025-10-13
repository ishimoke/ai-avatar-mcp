// avatarTools.ts - MCP Avatar Control Tools

export interface McpTool {
  name: string;
  description: string;
  inputSchema: any;
}

// Emotion group - exclusive expressions (only one can be active at a time)
const EMOTION_GROUP = ['happy', 'angry', 'sad', 'relaxed', 'surprised', 'neutral'];

// Avatar control tool definitions
export const AVATAR_TOOLS: McpTool[] = [
  {
    name: 'avatar_list_available_vrms',
    description: 'List available VRM model files in StreamingAssets/Models directory',
    inputSchema: {
      type: 'object',
      properties: {
        includeSubdirectories: {
          type: 'boolean',
          default: true,
          description: 'Search in subdirectories as well'
        },
        showFileInfo: {
          type: 'boolean',
          default: false,
          description: 'Include file size and modification date'
        }
      }
    }
  },
  {
    name: 'avatar_load_vrm',
    description: 'Load a VRM model file into the avatar system',
    inputSchema: {
      type: 'object',
      properties: {
        filePath: {
          type: 'string',
          description: 'Path to the VRM file (relative to StreamingAssets/Models/ or absolute path)'
        }
      },
      required: ['filePath']
    }
  },
  {
    name: 'avatar_walk_to',
    description: 'Make the avatar walk to a specified position with walking animation',
    inputSchema: {
      type: 'object',
      properties: {
        x: {
          type: 'number',
          description: 'Target X coordinate in world space'
        },
        y: {
          type: 'number',
          description: 'Target Y coordinate in world space (height)'
        },
        z: {
          type: 'number',
          description: 'Target Z coordinate in world space'
        },
        speed: {
          type: 'string',
          enum: ['walk', 'run'],
          default: 'walk',
          description: 'Movement speed type'
        }
      },
      required: ['x', 'y', 'z']
    }
  },
  {
    name: 'avatar_teleport_to',
    description: 'Instantly teleport the avatar to a specified position',
    inputSchema: {
      type: 'object',
      properties: {
        x: {
          type: 'number',
          description: 'Target X coordinate in world space'
        },
        y: {
          type: 'number',
          description: 'Target Y coordinate in world space (height)'
        },
        z: {
          type: 'number',
          description: 'Target Z coordinate in world space'
        }
      },
      required: ['x', 'y', 'z']
    }
  },
  {
    name: 'avatar_set_pose',
    description: 'Set the avatar pose including rotation and bone rotations',
    inputSchema: {
      type: 'object',
      properties: {
        rotation: {
          type: 'array',
          items: { type: 'number' },
          minItems: 4,
          maxItems: 4,
          description: 'Avatar rotation quaternion [x, y, z, w]'
        },
        bone_rotations: {
          type: 'object',
          additionalProperties: {
            type: 'array',
            items: { type: 'number' },
            minItems: 4,
            maxItems: 4
          },
          description: 'Bone rotations as quaternions [x, y, z, w]. Keys: head, neck, spine, chest, leftupperarm, leftlowerarm, lefthand, rightupperarm, rightlowerarm, righthand, etc.'
        }
      }
    }
  },
  {
    name: 'avatar_set_rotation',
    description: 'Set avatar rotation using simple degree angles',
    inputSchema: {
      type: 'object',
      properties: {
        yaw: {
          type: 'number',
          description: 'Horizontal rotation in degrees (0=North, 90=East, 180=South, 270=West)',
          minimum: -180,
          maximum: 180
        },
        pitch: {
          type: 'number',
          description: 'Vertical rotation in degrees (optional)',
          minimum: -90,
          maximum: 90
        },
        roll: {
          type: 'number',
          description: 'Roll rotation in degrees (optional)',
          minimum: -180,
          maximum: 180
        }
      },
      required: ['yaw']
    }
  },
  {
    name: 'avatar_play_animation',
    description: 'Play an animation clip on the avatar',
    inputSchema: {
      type: 'object',
      properties: {
        clipName: {
          type: 'string',
          description: 'Name of the animation clip to play'
        },
        layer: {
          type: 'integer',
          default: 0,
          description: 'Animation layer (0 = base layer)'
        },
        crossfadeDuration: {
          type: 'integer',
          default: 0,
          description: 'Crossfade duration in milliseconds'
        }
      },
      required: ['clipName']
    }
  },
  {
    name: 'avatar_set_expression',
    description: 'Set facial expression or blendshape on the avatar',
    inputSchema: {
      type: 'object',
      properties: {
        expressionName: {
          type: 'string',
          description: 'Expression name (happy, sad, angry, surprised, blink, etc.) or blendshape name'
        },
        weight: {
          type: 'number',
          minimum: 0,
          maximum: 1,
          description: 'Expression weight/intensity (0.0 to 1.0)'
        },
        duration: {
          type: 'integer',
          default: 0,
          description: 'Transition duration in milliseconds'
        }
      },
      required: ['expressionName', 'weight']
    }
  },
  {
    name: 'avatar_set_emotion',
    description: 'Set exclusive emotion expression (automatically resets other emotions to 0)',
    inputSchema: {
      type: 'object',
      properties: {
        emotion: {
          type: 'string',
          enum: ['happy', 'angry', 'sad', 'relaxed', 'surprised', 'neutral'],
          description: 'Emotion to set (only one emotion can be active at a time)'
        },
        weight: {
          type: 'number',
          minimum: 0,
          maximum: 1,
          default: 1,
          description: 'Emotion intensity (0.0 to 1.0)'
        },
        duration: {
          type: 'integer',
          default: 300,
          description: 'Transition duration in milliseconds'
        }
      },
      required: ['emotion']
    }
  },
  {
    name: 'avatar_get_state',
    description: 'Get the current state of the avatar including position, pose, active animations, and expressions',
    inputSchema: {
      type: 'object',
      properties: {}
    }
  },
  {
    name: 'avatar_get_available_animations',
    description: 'Get list of available animation clips',
    inputSchema: {
      type: 'object',
      properties: {}
    }
  },
  {
    name: 'avatar_get_available_expressions',
    description: 'Get list of available expressions and blendshapes',
    inputSchema: {
      type: 'object',
      properties: {}
    }
  },
  {
    name: 'avatar_stop_movement',
    description: 'Stop current avatar movement and return to idle',
    inputSchema: {
      type: 'object',
      properties: {}
    }
  },
  {
    name: 'avatar_stop_animation',
    description: 'Stop current animation and return to idle',
    inputSchema: {
      type: 'object',
      properties: {
        layer: {
          type: 'integer',
          default: 0,
          description: 'Animation layer to stop (0 = base layer)'
        }
      }
    }
  },
  {
    name: 'avatar_play_waving',
    description: 'Play waving animation (greeting gesture)',
    inputSchema: {
      type: 'object',
      properties: {}
    }
  },
  {
    name: 'avatar_stop_waving',
    description: 'Stop waving animation',
    inputSchema: {
      type: 'object',
      properties: {}
    }
  },
  {
    name: 'avatar_play_animation',
    description: 'Play or stop a specific animation by name. Supports both loop-type (Waving, Cheering, HouseDancing) and one-shot animations (Jumping).',
    inputSchema: {
      type: 'object',
      properties: {
        name: {
          type: 'string',
          description: 'Animation name (Waving, Cheering, HouseDancing, Jumping)'
        },
        play: {
          type: 'boolean',
          default: true,
          description: 'true to start animation, false to stop (only effective for loop-type animations)'
        }
      },
      required: ['name']
    }
  },
  {
    name: 'avatar_get_user_info',
    description: 'Get current user position and orientation from camera viewpoint',
    inputSchema: {
      type: 'object',
      properties: {}
    }
  }
];

// Tool execution result interface
export interface ToolExecutionResult {
  success: boolean;
  content?: any[];
  error?: string;
}

export class AvatarToolExecutor {
  constructor(private unitySocket: any) {}

  async executeTool(toolName: string, args: any): Promise<ToolExecutionResult> {
    if (!this.unitySocket || this.unitySocket.readyState !== this.unitySocket.OPEN) {
      return {
        success: false,
        error: 'Unity client is not connected'
      };
    }

    try {
      switch (toolName) {
        case 'avatar_list_available_vrms':
          return await this.listAvailableVrms(args);

        case 'avatar_load_vrm':
          return await this.loadVrm(args.filePath);
        
        case 'avatar_walk_to':
          return await this.walkTo(args);
        
        case 'avatar_teleport_to':
          return await this.teleportTo(args);
        
        case 'avatar_set_pose':
          return await this.setPose(args);

        case 'avatar_set_rotation':
          return await this.setRotation(args);
        
        case 'avatar_play_animation':
          return await this.playAnimation(args.name, args.play !== false);
        
        case 'avatar_set_expression':
          return await this.setExpression(args);

        case 'avatar_set_emotion':
          return await this.setEmotion(args);

        case 'avatar_get_state':
          return await this.getState();
        
        case 'avatar_get_available_animations':
          return await this.getAvailableAnimations();
        
        case 'avatar_get_available_expressions':
          return await this.getAvailableExpressions();
        
        case 'avatar_stop_movement':
          return await this.stopMovement();
        
        case 'avatar_stop_animation':
          return await this.stopAnimation(args.layer || 0);
        
        case 'avatar_play_waving':
          return await this.playWaving();
        
        case 'avatar_stop_waving':
          return await this.stopWaving();

        case 'avatar_play_animation':
          return await this.playAnimation(args.name, args.play !== false);

        case 'avatar_get_user_info':
          return await this.getUserInfo();

        default:
          return {
            success: false,
            error: `Unknown tool: ${toolName}`
          };
      }
    } catch (error) {
      return {
        success: false,
        error: error instanceof Error ? error.message : String(error)
      };
    }
  }

  private async loadVrm(filePath: string): Promise<ToolExecutionResult> {
    const response = await this.sendUnityCommand('load_vrm', { filePath });
    
    if (response.error) {
      return {
        success: false,
        error: response.error.message || 'Failed to load VRM'
      };
    }

    return {
      success: true,
      content: [{
        type: 'text',
        text: `VRM model loaded successfully: ${filePath}`
      }]
    };
  }

  private async walkTo(args: any): Promise<ToolExecutionResult> {
    // Fix Y coordinate to ground level (0) to prevent avatar from floating
    // This ensures walking on flat terrain works correctly
    const targetY = 0;

    const moveData = {
      position: [args.x, targetY, args.z],
      movementType: args.speed === 'run' ? 'run' : 'walk'
    };

    const response = await this.sendUnityCommand('move_to', moveData);

    if (response.error) {
      return {
        success: false,
        error: response.error.message || 'Failed to start movement'
      };
    }

    return {
      success: true,
      content: [{
        type: 'text',
        text: `Avatar is ${args.speed || 'walking'} to position (${args.x}, ${targetY}, ${args.z})`
      }]
    };
  }

  private async teleportTo(args: any): Promise<ToolExecutionResult> {
    const teleportData = {
      position: [args.x, args.y, args.z],
      movementType: 'teleport'
    };

    const response = await this.sendUnityCommand('move_to', teleportData);
    
    if (response.error) {
      return {
        success: false,
        error: response.error.message || 'Failed to teleport'
      };
    }

    return {
      success: true,
      content: [{
        type: 'text',
        text: `Avatar teleported to position (${args.x}, ${args.y}, ${args.z})`
      }]
    };
  }

  private async setPose(args: any): Promise<ToolExecutionResult> {
    const poseData: any = {};
    
    if (args.rotation) poseData.rotation_q = args.rotation;
    if (args.bone_rotations) poseData.bone_rotations = args.bone_rotations;

    const response = await this.sendUnityCommand('set_pose', poseData);
    
    if (response.error) {
      return {
        success: false,
        error: response.error.message || 'Failed to set pose'
      };
    }

    return {
      success: true,
      content: [{
        type: 'text',
        text: 'Avatar pose updated successfully'
      }]
    };
  }

  private async setRotation(args: any): Promise<ToolExecutionResult> {
    const rotationData = {
      yaw: args.yaw,
      pitch: args.pitch || 0,
      roll: args.roll || 0
    };

    const response = await this.sendUnityCommand('set_rotation', rotationData);

    if (response.error) {
      return {
        success: false,
        error: response.error.message || 'Failed to set rotation'
      };
    }

    return {
      success: true,
      content: [{
        type: 'text',
        text: `Avatar rotation set to Yaw: ${rotationData.yaw}°, Pitch: ${rotationData.pitch}°, Roll: ${rotationData.roll}°`
      }]
    };
  }


  private async setExpression(args: any): Promise<ToolExecutionResult> {
    const expressionData = {
      expressionName: args.expressionName,
      weight: args.weight,
      duration: args.duration || 0
    };

    const response = await this.sendUnityCommand('set_expression', expressionData);

    if (response.error) {
      return {
        success: false,
        error: response.error.message || 'Failed to set expression'
      };
    }

    return {
      success: true,
      content: [{
        type: 'text',
        text: `Expression '${args.expressionName}' set to ${args.weight}`
      }]
    };
  }

  private async setEmotion(args: any): Promise<ToolExecutionResult> {
    const emotion = args.emotion;
    const weight = args.weight !== undefined ? args.weight : 1;
    const duration = args.duration || 300;

    console.log(`[AvatarToolExecutor] setEmotion: ${emotion}, weight: ${weight}, duration: ${duration}`);

    // Reset all other emotions to 0
    const resetPromises = EMOTION_GROUP
      .filter(e => e !== emotion)
      .map(e => this.sendUnityCommand('set_expression', {
        expressionName: e,
        weight: 0,
        duration: duration
      }));

    // Set the target emotion
    const setEmotionPromise = this.sendUnityCommand('set_expression', {
      expressionName: emotion,
      weight: weight,
      duration: duration
    });

    // Wait for all operations to complete
    const results = await Promise.all([...resetPromises, setEmotionPromise]);

    // Check for any errors
    const errors = results.filter(r => r.error);
    if (errors.length > 0) {
      return {
        success: false,
        error: errors[0].error.message || 'Failed to set emotion'
      };
    }

    return {
      success: true,
      content: [{
        type: 'text',
        text: `Emotion '${emotion}' set to ${weight} (other emotions reset to 0)`
      }]
    };
  }

  private async getState(): Promise<ToolExecutionResult> {
    const response = await this.sendUnityCommand('get_avatar_state', {});
    
    if (response.error) {
      // If Unity is not connected or not responding, return default state
      if (response.error.message === 'Request timeout') {
        return {
          success: true,
          content: [{
            type: 'text',
            text: `Avatar State (Unity not connected):\n{
  "avatar_id": "hero01",
  "status": "offline",
  "connection": "Unity client not connected or not responding",
  "note": "Please start Unity Editor and play the scene to get real avatar state"
}`
          }]
        };
      }
      
      return {
        success: false,
        error: response.error.message || 'Failed to get avatar state'
      };
    }

    return {
      success: true,
      content: [{
        type: 'text',
        text: `Avatar State:\n${JSON.stringify(response.result, null, 2)}`
      }]
    };
  }

  private async getAvailableAnimations(): Promise<ToolExecutionResult> {
    const response = await this.sendUnityCommand('get_available_animations', {});
    
    if (response.error) {
      if (response.error.message === 'Request timeout') {
        return {
          success: true,
          content: [{
            type: 'text',
            text: `Available Animations (Unity not connected):\n- idle\n- walk\n- run\n- jump\n\nNote: Start Unity Editor and play the scene to get actual available animations`
          }]
        };
      }
      
      return {
        success: false,
        error: response.error.message || 'Failed to get available animations'
      };
    }

    const animations = response.result?.animations || [];
    return {
      success: true,
      content: [{
        type: 'text',
        text: `Available Animations:\n${animations.join('\n')}`
      }]
    };
  }

  private async getAvailableExpressions(): Promise<ToolExecutionResult> {
    const response = await this.sendUnityCommand('get_available_expressions', {});
    
    if (response.error) {
      return {
        success: false,
        error: response.error.message || 'Failed to get available expressions'
      };
    }

    const expressions = response.result?.expressions || [];
    return {
      success: true,
      content: [{
        type: 'text',
        text: `Available Expressions:\n${expressions.join('\n')}`
      }]
    };
  }

  private async stopMovement(): Promise<ToolExecutionResult> {
    const response = await this.sendUnityCommand('stop_movement', {});
    
    if (response.error) {
      return {
        success: false,
        error: response.error.message || 'Failed to stop movement'
      };
    }

    return {
      success: true,
      content: [{
        type: 'text',
        text: 'Avatar movement stopped'
      }]
    };
  }

  private async stopAnimation(layer: number): Promise<ToolExecutionResult> {
    const response = await this.sendUnityCommand('stop_animation', { layer });
    
    if (response.error) {
      return {
        success: false,
        error: response.error.message || 'Failed to stop animation'
      };
    }

    return {
      success: true,
      content: [{
        type: 'text',
        text: `Animation stopped on layer ${layer}`
      }]
    };
  }

  private async playWaving(): Promise<ToolExecutionResult> {
    const response = await this.sendUnityCommand('play_waving', {});
    
    if (response.error) {
      return {
        success: false,
        error: response.error.message || 'Failed to start waving animation'
      };
    }

    return {
      success: true,
      content: [{
        type: 'text',
        text: 'Waving animation started'
      }]
    };
  }

  private async stopWaving(): Promise<ToolExecutionResult> {
    const response = await this.sendUnityCommand('stop_waving', {});

    if (response.error) {
      return {
        success: false,
        error: response.error.message || 'Failed to stop waving animation'
      };
    }

    return {
      success: true,
      content: [{
        type: 'text',
        text: 'Waving animation stopped'
      }]
    };
  }

  private async playAnimation(animationName: string, play: boolean): Promise<ToolExecutionResult> {
    const response = await this.sendUnityCommand('play_animation', {
      animationName: animationName,
      play: play
    });

    if (response.error) {
      return {
        success: false,
        error: response.error.message || `Failed to ${play ? 'start' : 'stop'} ${animationName} animation`
      };
    }

    const actionText = play ? 'started' : 'stopped';
    return {
      success: true,
      content: [{
        type: 'text',
        text: `${animationName} animation ${actionText}`
      }]
    };
  }

  private async listAvailableVrms(args: any): Promise<ToolExecutionResult> {
    const response = await this.sendUnityCommand('list_available_vrms', {
      includeSubdirectories: args.includeSubdirectories !== false,
      showFileInfo: args.showFileInfo === true
    });

    if (response.error) {
      if (response.error.message === 'Request timeout') {
        return {
          success: true,
          content: [{
            type: 'text',
            text: `Available VRM Models (Unity not connected):\nNote: Start Unity Editor and play the scene to scan actual VRM files in StreamingAssets/Models/`
          }]
        };
      }

      return {
        success: false,
        error: response.error.message || 'Failed to list available VRM models'
      };
    }

    const vrmFiles = response.result?.vrmFiles || [];
    if (vrmFiles.length === 0) {
      return {
        success: true,
        content: [{
          type: 'text',
          text: 'No VRM files found in StreamingAssets/Models/ directory'
        }]
      };
    }

    let output = 'Available VRM Models:\n';
    vrmFiles.forEach((file: any) => {
      if (args.showFileInfo && file.size && file.lastModified) {
        output += `- ${file.path} (${file.size}, ${file.lastModified})\n`;
      } else {
        output += `- ${file.path}\n`;
      }
    });

    return {
      success: true,
      content: [{
        type: 'text',
        text: output.trim()
      }]
    };
  }

  private async getUserInfo(): Promise<ToolExecutionResult> {
    const response = await this.sendUnityCommand('get_user_info', {});

    if (response.error) {
      return {
        success: false,
        error: response.error.message || 'Failed to get user information'
      };
    }

    const userInfo = response.result;
    if (!userInfo) {
      return {
        success: false,
        error: 'No user information received from Unity'
      };
    }

    const position = userInfo.position || [0, 0, 0];
    const rotation = userInfo.rotation || [0, 0, 0, 1];

    // Convert quaternion to Euler angles for readability
    const euler = this.quaternionToEuler(rotation[0], rotation[1], rotation[2], rotation[3]);

    // Build response text with relative position information
    let responseText = `User Information:
Name: ${userInfo.name || 'User'}
Position: (${position[0].toFixed(2)}, ${position[1].toFixed(2)}, ${position[2].toFixed(2)})
Rotation: Yaw=${euler.yaw.toFixed(1)}°, Pitch=${euler.pitch.toFixed(1)}°, Roll=${euler.roll.toFixed(1)}°
Active: ${userInfo.is_active ? 'Yes' : 'No'}`;

    // Add relative position information if available
    if (userInfo.distance_to_avatar !== undefined && userInfo.direction_from_avatar) {
      responseText += `

Relative to Avatar:
Distance: ${userInfo.distance_to_avatar.toFixed(2)}m
Direction: ${userInfo.direction_from_avatar}
Angle from Avatar's Forward: ${userInfo.angle_from_avatar_forward?.toFixed(1)}°
Detail: ${userInfo.detailed_direction || 'N/A'}`;
    }

    return {
      success: true,
      content: [{
        type: 'text',
        text: responseText
      }]
    };
  }

  private quaternionToEuler(x: number, y: number, z: number, w: number) {
    // Convert quaternion to Euler angles (in degrees)
    const sinr_cosp = 2 * (w * x + y * z);
    const cosr_cosp = 1 - 2 * (x * x + y * y);
    const roll = Math.atan2(sinr_cosp, cosr_cosp) * 180 / Math.PI;

    const sinp = 2 * (w * y - z * x);
    const pitch = Math.abs(sinp) >= 1 ? Math.sign(sinp) * 90 : Math.asin(sinp) * 180 / Math.PI;

    const siny_cosp = 2 * (w * z + x * y);
    const cosy_cosp = 1 - 2 * (y * y + z * z);
    const yaw = Math.atan2(siny_cosp, cosy_cosp) * 180 / Math.PI;

    return { yaw, pitch, roll };
  }

  private async sendUnityCommand(method: string, params: any): Promise<any> {
    return new Promise((resolve) => {
      const id = Math.random().toString(36).substr(2, 9);
      const message = {
        jsonrpc: '2.0',
        id,
        method,
        params
      };

      console.log(`[AvatarToolExecutor] Sending to Unity: ${JSON.stringify(message)}`);

      // Set up response handler with timeout
      const timeout = setTimeout(() => {
        console.log(`[AvatarToolExecutor] Request timeout for id: ${id}`);
        resolve({ error: { message: 'Request timeout' } });
      }, 10000);

      const messageHandler = (data: Buffer) => {
        try {
          const response = JSON.parse(data.toString());
          console.log(`[AvatarToolExecutor] Received from Unity: ${JSON.stringify(response)}`);
          if (response.id === id) {
            console.log(`[AvatarToolExecutor] Response matched id: ${id}`);
            clearTimeout(timeout);
            this.unitySocket.off('message', messageHandler);
            resolve(response);
          }
        } catch (e) {
          // Ignore parse errors for other messages
        }
      };

      this.unitySocket.on('message', messageHandler);
      this.unitySocket.send(JSON.stringify(message));
    });
  }
}