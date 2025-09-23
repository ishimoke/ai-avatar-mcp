// test-mcp-client.js - Simple MCP client for testing avatar tools
import WebSocket from 'ws';

class McpClient {
  constructor(url) {
    this.url = url;
    this.ws = null;
    this.messageId = 1;
    this.pendingRequests = new Map();
  }

  async connect() {
    return new Promise((resolve, reject) => {
      this.ws = new WebSocket(this.url, 'dev-token');
      
      this.ws.on('open', async () => {
        console.log('Connected to MCP server');
        
        // Initialize MCP connection
        await this.initialize();
        resolve();
      });

      this.ws.on('message', (data) => {
        this.handleMessage(JSON.parse(data.toString()));
      });

      this.ws.on('error', reject);
      this.ws.on('close', () => {
        console.log('Disconnected from MCP server');
      });
    });
  }

  async initialize() {
    const response = await this.sendRequest({
      jsonrpc: '2.0',
      id: this.messageId++,
      method: 'initialize',
      params: {
        protocolVersion: '2024-11-05',
        capabilities: {},
        clientInfo: {
          name: 'avatar-test-client',
          version: '1.0.0'
        }
      }
    });
    
    console.log('MCP initialized:', response.result);
  }

  async listTools() {
    const response = await this.sendRequest({
      jsonrpc: '2.0',
      id: this.messageId++,
      method: 'tools/list'
    });
    
    console.log('Available tools:');
    response.result.tools.forEach(tool => {
      console.log(`  - ${tool.name}: ${tool.description}`);
    });
    
    return response.result.tools;
  }

  async callTool(name, args = {}) {
    console.log(`Calling tool: ${name}`, args);
    
    const response = await this.sendRequest({
      jsonrpc: '2.0',
      id: this.messageId++,
      method: 'tools/call',
      params: {
        name,
        arguments: args
      }
    });
    
    if (response.error) {
      console.error(`Tool error:`, response.error);
      return null;
    }
    
    console.log(`Tool result:`, response.result);
    return response.result;
  }

  sendRequest(request) {
    return new Promise((resolve, reject) => {
      const id = request.id;
      
      this.pendingRequests.set(id, { resolve, reject });
      this.ws.send(JSON.stringify(request));
      
      // Timeout after 15 seconds
      setTimeout(() => {
        if (this.pendingRequests.has(id)) {
          this.pendingRequests.delete(id);
          reject(new Error('Request timeout'));
        }
      }, 15000);
    });
  }

  handleMessage(message) {
    console.log('Received message:', JSON.stringify(message));
    
    if (message.id && this.pendingRequests.has(message.id)) {
      console.log('Resolving pending request:', message.id);
      const { resolve } = this.pendingRequests.get(message.id);
      this.pendingRequests.delete(message.id);
      resolve(message);
    } else if (message.method === 'state_update') {
      console.log('State update:', message.params);
    } else {
      console.log('Unhandled message:', message);
    }
  }

  close() {
    if (this.ws) {
      this.ws.close();
    }
  }
}

// Test script
async function runTests() {
  const client = new McpClient('ws://localhost:8080/mcp');
  
  try {
    await client.connect();
    
    // List available tools
    await client.listTools();
    
    console.log('\nStarting avatar tool tests...\n');
    
    // Test 1: Get avatar state (should work even without Unity)
    await client.callTool('avatar_get_state');
    
    // Test 2: Try to get available animations (will fail without Unity)
    await client.callTool('avatar_get_available_animations');

    // Test 2.5: Test new VRM listing tool
    console.log('\nTesting VRM listing tool...');
    await client.callTool('avatar_list_available_vrms');
    await client.callTool('avatar_list_available_vrms', { showFileInfo: true });

    // Test 3: Try movement command (will fail without Unity)
    console.log('\nTesting walking animation...');
    await client.callTool('avatar_walk_to', {
      x: 5.0,
      y: 0.0,
      z: 3.0,
      speed: 'walk'
    });
    
    // Wait for walking to complete
    console.log('\nWaiting for walking animation to complete...');
    await new Promise(resolve => setTimeout(resolve, 8000));
    
    // Test 4: Play waving animation (requires Unity + VRM loaded)
    console.log('\nTesting waving animation...');
    await client.callTool('avatar_play_waving');
    
    // Wait to see waving animation
    await new Promise(resolve => setTimeout(resolve, 4000));
    
    // Test 5: Stop waving animation
    console.log('\nStopping waving animation...');
    await client.callTool('avatar_stop_waving');
    
    console.log('\nTest completed! Check Unity connection for full functionality.');
    
  } catch (error) {
    console.error('Test failed:', error.message);
  } finally {
    client.close();
    process.exit(0);
  }
}

// Run the tests
runTests();