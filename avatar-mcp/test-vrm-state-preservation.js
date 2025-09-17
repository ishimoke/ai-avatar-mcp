// test-vrm-state-preservation.js - Test VRM model loading with state preservation
import WebSocket from 'ws';

const ws = new WebSocket('ws://localhost:8080/mcp', 'dev-token');
let messageId = 1;
const pendingRequests = new Map();

function sendToolCall(name, params) {
    return new Promise((resolve, reject) => {
        const id = messageId++;
        const message = {
            jsonrpc: '2.0',
            id: id.toString(),
            method: 'tools/call',
            params: {
                name,
                arguments: params
            }
        };

        console.log(`\n🔄 Calling tool: ${name}`, params);

        pendingRequests.set(id.toString(), { resolve, reject });
        setTimeout(() => {
            if (pendingRequests.has(id.toString())) {
                pendingRequests.delete(id.toString());
                reject(new Error('Request timeout'));
            }
        }, 10000);

        ws.send(JSON.stringify(message));
    });
}

async function runTest() {
    console.log('🧪 Testing VRM State Preservation...\n');

    try {
        // 1. Get initial state
        console.log('📍 Step 1: Get initial avatar state');
        const initialState = await sendToolCall('avatar_get_state', {});
        console.log('✅ Initial state:', JSON.stringify(initialState, null, 2));

        // 2. Move avatar to a specific position
        console.log('\n📍 Step 2: Move avatar to position (3, 0, 2)');
        await sendToolCall('avatar_teleport_to', { x: 3, y: 0, z: 2 });

        // Wait a moment
        await new Promise(resolve => setTimeout(resolve, 1000));

        // 3. Get state after movement
        console.log('\n📍 Step 3: Get state after movement');
        const stateAfterMove = await sendToolCall('avatar_get_state', {});
        console.log('✅ State after move:', JSON.stringify(stateAfterMove, null, 2));

        // 4. Load VRM model - should preserve position
        console.log('\n📍 Step 4: Load VRM (should preserve position)');
        await sendToolCall('avatar_load_vrm', { filePath: 'in3D-Kenya.vrm' });

        // Wait for VRM to load
        await new Promise(resolve => setTimeout(resolve, 3000));

        // 5. Check final state
        console.log('\n📍 Step 5: Get state after VRM loading');
        const finalState = await sendToolCall('avatar_get_state', {});
        console.log('✅ Final state:', JSON.stringify(finalState, null, 2));

        console.log('\n🎉 Test completed!');

    } catch (error) {
        console.error('\n❌ Test failed:', error.message);
    }

    ws.close();
}

ws.on('open', async () => {
    console.log('✅ Connected to MCP server');

    // Initialize MCP
    try {
        const initResult = await new Promise((resolve, reject) => {
            const id = messageId++;
            const message = {
                jsonrpc: '2.0',
                id: id.toString(),
                method: 'initialize',
                params: {
                    protocolVersion: '2024-11-05',
                    capabilities: {},
                    clientInfo: { name: 'vrm-test-client', version: '1.0.0' }
                }
            };

            pendingRequests.set(id.toString(), { resolve, reject });
            setTimeout(() => {
                if (pendingRequests.has(id.toString())) {
                    pendingRequests.delete(id.toString());
                    reject(new Error('Init timeout'));
                }
            }, 5000);

            ws.send(JSON.stringify(message));
        });

        console.log('🔧 MCP initialized');

        // Get available tools
        await new Promise((resolve, reject) => {
            const id = messageId++;
            const message = {
                jsonrpc: '2.0',
                id: id.toString(),
                method: 'tools/list',
                params: {}
            };

            pendingRequests.set(id.toString(), { resolve, reject });
            setTimeout(() => {
                if (pendingRequests.has(id.toString())) {
                    pendingRequests.delete(id.toString());
                    reject(new Error('Tools timeout'));
                }
            }, 5000);

            ws.send(JSON.stringify(message));
        });

        console.log('🛠️ Tools loaded');

        // Run the test
        await runTest();

    } catch (error) {
        console.error('❌ Initialization failed:', error);
        ws.close();
    }
});

ws.on('message', (data) => {
    try {
        const message = JSON.parse(data.toString());

        if (message.id && pendingRequests.has(message.id)) {
            const { resolve, reject } = pendingRequests.get(message.id);
            pendingRequests.delete(message.id);

            if (message.error) {
                reject(new Error(message.error.message || 'Unknown error'));
            } else {
                resolve(message.result);
            }
        }
    } catch (e) {
        console.error('Failed to parse message:', e);
    }
});

ws.on('error', (error) => {
    console.error('❌ WebSocket error:', error);
});

ws.on('close', () => {
    console.log('🔌 Disconnected from MCP server');
    process.exit();
});