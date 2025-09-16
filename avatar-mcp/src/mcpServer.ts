// mcpServer.ts - MCP Server for Claude Desktop integration
import WebSocket from 'ws';
import { AVATAR_TOOLS } from './avatarTools.js';

interface McpRequest {
  jsonrpc: '2.0';
  id?: string | number;
  method: string;
  params?: any;
}

interface McpResponse {
  jsonrpc: '2.0';
  id?: string | number | null;
  result?: any;
  error?: {
    code: number;
    message: string;
  };
}

class McpAvatarServer {
  private wsClient: WebSocket | null = null;
  private messageId = 1;
  private pendingRequests = new Map();
  private isConnected = false;

  constructor() {
    this.setupStdio();
    this.connectToWebSocketServer();
  }

  private setupStdio() {
    process.stdin.setEncoding('utf-8');
    process.stdin.on('data', (data) => {
      const lines = data.toString().trim().split('\n');
      for (const line of lines) {
        if (line.trim()) {
          this.handleRequest(line.trim());
        }
      }
    });

    process.on('SIGINT', () => this.cleanup());
    process.on('SIGTERM', () => this.cleanup());
  }

  private async connectToWebSocketServer() {
    const wsUrl = 'ws://localhost:8080/mcp';
    
    try {
      this.wsClient = new WebSocket(wsUrl, 'dev-token');
      
      this.wsClient.on('open', async () => {
        console.error('✅ Connected to WebSocket server');
        
        // Initialize MCP connection with WebSocket server
        await this.initializeWebSocketConnection();
        this.isConnected = true;
      });

      this.wsClient.on('message', (data) => {
        this.handleWebSocketMessage(JSON.parse(data.toString()));
      });

      this.wsClient.on('error', (error) => {
        console.error('❌ WebSocket error:', error);
        this.isConnected = false;
      });

      this.wsClient.on('close', () => {
        console.error('❌ WebSocket connection closed');
        this.isConnected = false;
        // Try to reconnect after 5 seconds
        setTimeout(() => this.connectToWebSocketServer(), 5000);
      });

    } catch (error) {
      console.error('❌ Failed to connect to WebSocket server:', error);
      this.isConnected = false;
    }
  }

  private async initializeWebSocketConnection() {
    if (!this.wsClient) return;

    const initMessage = {
      jsonrpc: '2.0',
      id: this.messageId++,
      method: 'initialize',
      params: {
        protocolVersion: '2025-06-18',
        capabilities: {},
        clientInfo: {
          name: 'claude-desktop-mcp-bridge',
          version: '1.0.0'
        }
      }
    };

    this.wsClient.send(JSON.stringify(initMessage));
  }

  private async handleRequest(requestLine: string) {
    console.error(`📥 Raw input: ${requestLine}`);
    try {
      const request: McpRequest = JSON.parse(requestLine);

      console.error(`📨 MCP Request: ${request.method}`, request.params || '');

      switch (request.method) {
        case 'initialize':
          this.handleInitialize(request);
          break;

        case 'notifications/initialized':
          // Notification - no response needed
          console.error('📋 Received initialization notification');
          break;

        case 'tools/list':
          this.handleListTools(request);
          break;

        case 'tools/call':
          await this.handleCallTool(request);
          break;

        default:
          this.sendResponse({
            jsonrpc: '2.0',
            id: request.id,
            error: {
              code: -32601,
              message: `Method not found: ${request.method}`
            }
          });
      }
    } catch (error) {
      console.error('❌ Request parsing error:', error);
      console.error('❌ Failed to parse:', requestLine);
      this.sendResponse({
        jsonrpc: '2.0',
        id: null,
        error: {
          code: -32700,
          message: 'Parse error'
        }
      });
    }
  }

  private handleInitialize(request: McpRequest) {
    const response: McpResponse = {
      jsonrpc: '2.0',
      id: request.id,
      result: {
        protocolVersion: '2025-06-18',
        capabilities: {
          tools: {}
        },
        serverInfo: {
          name: 'avatar-mcp-server',
          version: '1.0.0'
        }
      }
    };

    this.sendResponse(response);
  }

  private handleListTools(request: McpRequest) {
    const response: McpResponse = {
      jsonrpc: '2.0',
      id: request.id,
      result: {
        tools: AVATAR_TOOLS
      }
    };

    this.sendResponse(response);
  }

  private async handleCallTool(request: McpRequest) {
    const { name, arguments: args } = request.params;
    
    console.error(`🚀 Tool call: ${name}`, args);

    if (!this.isConnected || !this.wsClient) {
      this.sendResponse({
        jsonrpc: '2.0',
        id: request.id,
        error: {
          code: -32000,
          message: 'WebSocket server is not connected. Please ensure the avatar-mcp WebSocket server is running on localhost:8080'
        }
      });
      return;
    }

    try {
      // Forward the tool call to the WebSocket server
      const wsRequest = {
        jsonrpc: '2.0',
        id: request.id,
        method: 'tools/call',
        params: {
          name,
          arguments: args
        }
      };

      // Store the request for response mapping
      this.pendingRequests.set(request.id, request);
      
      this.wsClient.send(JSON.stringify(wsRequest));

    } catch (error) {
      this.sendResponse({
        jsonrpc: '2.0',
        id: request.id,
        error: {
          code: -32002,
          message: error instanceof Error ? error.message : 'Unknown error'
        }
      });
    }
  }

  private handleWebSocketMessage(message: any) {
    console.error('📡 WebSocket message:', JSON.stringify(message));
    
    // If this is a response to a tool call, forward it to Claude Desktop
    if (message.id && this.pendingRequests.has(message.id)) {
      this.pendingRequests.delete(message.id);
      
      // Forward the response as-is
      this.sendResponse(message);
    } else if (message.method === 'state_update') {
      // State updates can be logged but not forwarded to Claude Desktop
      console.error('📊 Avatar state update received');
    }
  }

  private sendResponse(response: McpResponse) {
    const responseText = JSON.stringify(response);
    console.error(`📤 MCP Response: ${responseText}`);
    process.stdout.write(responseText + '\n');
  }

  private cleanup() {
    console.error('🔄 Cleaning up MCP server...');
    if (this.wsClient) {
      this.wsClient.close();
    }
    process.exit(0);
  }
}

// Start the MCP server
console.error('🚀 Starting MCP Avatar Server for Claude Desktop...');
console.error('📡 Will connect to WebSocket server at ws://localhost:8080/mcp');
console.error('💡 Make sure to start the WebSocket server with: npm run dev');

new McpAvatarServer();