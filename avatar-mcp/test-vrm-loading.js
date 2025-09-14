// test-vrm-loading.js - Simple test for VRM loading via MCP
import WebSocket from 'ws';

class VrmLoadTester {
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
        console.log('✅ Connected to MCP server');

        // Initialize MCP connection
        await this.initialize();
        resolve();
      });

      this.ws.on('message', (data) => {
        this.handleMessage(JSON.parse(data.toString()));
      });

      this.ws.on('error', reject);
      this.ws.on('close', () => {
        console.log('❌ Disconnected from MCP server');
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
          name: 'vrm-load-tester',
          version: '1.0.0'
        }
      }
    });

    console.log('🔧 MCP initialized:', response.result);
  }

  async callTool(name, args = {}) {
    console.log(`🚀 Calling tool: ${name}`, args);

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
      console.error(`❌ Tool error:`, response.error);
      return null;
    }

    console.log(`✅ Tool result:`, response.result);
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
    console.log('📨 Received message:', JSON.stringify(message));

    if (message.id && this.pendingRequests.has(message.id)) {
      console.log('✅ Resolving pending request:', message.id);
      const { resolve } = this.pendingRequests.get(message.id);
      this.pendingRequests.delete(message.id);
      resolve(message);
    } else if (message.method === 'state_update') {
      console.log('📡 State update:', message.params);
    } else {
      console.log('❓ Unhandled message:', message);
    }
  }

  close() {
    if (this.ws) {
      this.ws.close();
    }
  }
}

// Test script for VRM loading
async function runVrmLoadTests() {
  const client = new VrmLoadTester('ws://localhost:8080/mcp');

  try {
    await client.connect();

    console.log('\n🧪 Testing VRM loading functionality...\n');

    // Test 1: Check initial state
    console.log('1️⃣ Getting initial avatar state...');
    await client.callTool('avatar_get_state');

    // Test 2: Load VRM by filename (this should now work with our fix)
    console.log('\n2️⃣ Loading VRM by filename: Rabbit.vrm');
    const result1 = await client.callTool('avatar_load_vrm', {
      filePath: 'Rabbit.vrm'
    });

    if (result1?.content?.[0]?.text?.includes('loaded successfully')) {
      console.log('🎉 SUCCESS: VRM loaded by filename!');
    } else {
      console.log('⚠️ VRM loading by filename may have failed');
    }

    // Wait a bit for loading to complete
    await new Promise(resolve => setTimeout(resolve, 3000));

    // Test 3: Check state after loading
    console.log('\n3️⃣ Checking avatar state after loading...');
    await client.callTool('avatar_get_state');

    // Test 4: Try loading another VRM
    console.log('\n4️⃣ Loading another VRM: in3D-Kenya.vrm');
    const result2 = await client.callTool('avatar_load_vrm', {
      filePath: 'in3D-Kenya.vrm'
    });

    if (result2?.content?.[0]?.text?.includes('loaded successfully')) {
      console.log('🎉 SUCCESS: Second VRM loaded!');
    } else {
      console.log('⚠️ Second VRM loading may have failed');
    }

    // Wait a bit for loading to complete
    await new Promise(resolve => setTimeout(resolve, 3000));

    // Test 5: Final state check
    console.log('\n5️⃣ Final avatar state check...');
    await client.callTool('avatar_get_state');

    console.log('\n🎯 VRM loading tests completed!');
    console.log('🔍 Check Unity console for detailed loading logs.');

  } catch (error) {
    console.error('❌ Test failed:', error.message);
  } finally {
    client.close();
    process.exit(0);
  }
}

// Run the VRM loading tests
console.log('🧪 VRM Loading Test Suite');
console.log('📋 Make sure Unity is running and MCP server is started');
console.log('📂 VRM files should be in Unity StreamingAssets/Models/ folder');
console.log('');

runVrmLoadTests();