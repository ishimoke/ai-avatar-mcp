// server.ts (Node 18+) - MCP Avatar Control Server
import { WebSocketServer, WebSocket } from 'ws';
import http from 'http';
import { AVATAR_TOOLS, AvatarToolExecutor } from './avatarTools.js';
import type { ToolExecutionResult } from './avatarTools.js';

type Json = any;

const HTTP_PORT = 8080;
const WS_PATH = '/mcp';
const AUTH_TOKEN = process.env.MCP_TOKEN || 'dev-token';

const server = http.createServer((req, res) => {
  if (req.url === '/health') { res.writeHead(200); res.end('ok'); return; }
  res.writeHead(404); res.end();
});

const wss = new WebSocketServer({ server, path: WS_PATH });

/** Assuming one Unity client */
let unitySocket: WebSocket | null = null;

/** MCP clients */
const mcpClients = new Set<WebSocket>();

/** State subscribers (non-MCP clients, etc.) */
const subscribers = new Set<WebSocket>();

function send(ws: WebSocket | null, msg: Json) {
  if (!ws || ws.readyState !== ws.OPEN) return;
  ws.send(JSON.stringify(msg));
}

function broadcast(to: Set<WebSocket>, msg: Json) {
  const s = JSON.stringify(msg);
  for (const ws of to) if (ws.readyState === ws.OPEN) ws.send(s);
}

function isAuthorized(req: http.IncomingMessage) {
  const token = (req.headers['sec-websocket-protocol'] || '').toString();
  return token === AUTH_TOKEN;
}

// MCP Protocol handlers
function handleMcpInitialize(ws: WebSocket, msg: Json) {
  const response = {
    jsonrpc: '2.0',
    id: msg.id,
    result: {
      protocolVersion: '2024-11-05',
      capabilities: {
        tools: {}
      },
      serverInfo: {
        name: 'avatar-mcp-server',
        version: '1.0.0'
      }
    }
  };
  send(ws, response);
}

function handleMcpListTools(ws: WebSocket, msg: Json) {
  const response = {
    jsonrpc: '2.0',
    id: msg.id,
    result: {
      tools: AVATAR_TOOLS
    }
  };
  send(ws, response);
}

async function handleMcpCallTool(ws: WebSocket, msg: Json) {
  const { name, arguments: args } = msg.params;
  
  console.log(`MCP tools/call: ${name}`, args, `ID: ${msg.id}`);
  
  if (!unitySocket) {
    const response = {
      jsonrpc: '2.0',
      id: msg.id,
      error: {
        code: -32000,
        message: 'Unity client is not connected'
      }
    };
    send(ws, response);
    return;
  }

  try {
    const executor = new AvatarToolExecutor(unitySocket);
    const result = await executor.executeTool(name, args);
    
    if (result.success) {
      const response = {
        jsonrpc: '2.0',
        id: msg.id,
        result: {
          content: result.content || []
        }
      };
      send(ws, response);
    } else {
      const response = {
        jsonrpc: '2.0',
        id: msg.id,
        error: {
          code: -32001,
          message: result.error || 'Tool execution failed'
        }
      };
      send(ws, response);
    }
  } catch (error) {
    const response = {
      jsonrpc: '2.0',
      id: msg.id,
      error: {
        code: -32002,
        message: error instanceof Error ? error.message : 'Unknown error'
      }
    };
    send(ws, response);
  }
}

wss.on('connection', (ws, req) => {
  // Temporarily disable auth for testing
  // if (!isAuthorized(req)) { ws.close(1008, 'unauthorized'); return; }

  let clientType: 'unity' | 'mcp' | 'legacy' | null = null;

  // Handle first message to determine client type
  ws.once('message', (raw) => {
    let msg: Json;
    try { 
      msg = JSON.parse(raw.toString()); 
    } catch { 
      ws.close(1003, 'bad-json'); 
      return; 
    }

    // Check if this is an MCP initialize request
    if (msg.method === 'initialize' && msg.jsonrpc === '2.0') {
      clientType = 'mcp';
      console.log('MCP client connected');
      mcpClients.add(ws);
      
      handleMcpInitialize(ws, msg);
      
      // Handle subsequent MCP messages
      ws.on('message', async (data) => {
        let mcpMsg: Json;
        try { 
          mcpMsg = JSON.parse(data.toString()); 
        } catch { 
          return; 
        }

        switch (mcpMsg.method) {
          case 'tools/list':
            handleMcpListTools(ws, mcpMsg);
            break;
          case 'tools/call':
            await handleMcpCallTool(ws, mcpMsg);
            break;
          default:
            const errorResponse = {
              jsonrpc: '2.0',
              id: mcpMsg.id,
              error: {
                code: -32601,
                message: `Method not found: ${mcpMsg.method}`
              }
            };
            send(ws, errorResponse);
        }
      });

      ws.on('close', () => mcpClients.delete(ws));
      
    } else if (msg.method === 'hello' && msg.params?.role) {
      // Legacy protocol - Unity or subscriber
      const role = msg.params.role;
      
      if (role === 'unity') {
        clientType = 'unity';
        if (unitySocket && unitySocket !== ws) unitySocket.close(1012, 'replaced');
        unitySocket = ws;
        console.log('Unity connected');

        ws.on('message', (data) => {
          let unityMsg: Json;
          try { unityMsg = JSON.parse(data.toString()); } catch { return; }

          // Only log meaningful messages (with method, jsonrpc, or id)
          if (unityMsg?.method || unityMsg?.jsonrpc || unityMsg?.id) {
            console.log('Unity message:', JSON.stringify(unityMsg));
          }

          if (unityMsg?.method === 'state_update') {
            broadcast(subscribers, unityMsg);
            broadcast(mcpClients, unityMsg);
          } else if (unityMsg?.jsonrpc === '2.0' && unityMsg?.id) {
            // Forward JSON-RPC responses to MCP clients
            broadcast(mcpClients, unityMsg);
          }
        });

        ws.on('close', () => { 
          if (unitySocket === ws) unitySocket = null; 
        });

      } else {
        clientType = 'legacy';
        console.log('Legacy client connected');
        subscribers.add(ws);

        ws.on('message', (data) => {
          let clientMsg: Json;
          try { clientMsg = JSON.parse(data.toString()); } catch { return; }

          if (!unitySocket) {
            if (clientMsg.id) {
              send(ws, { 
                jsonrpc: '2.0', 
                id: clientMsg.id, 
                error: { code: -32000, message: 'unity-offline' }
              });
            }
            return;
          }
          send(unitySocket, clientMsg);
        });

        ws.on('close', () => subscribers.delete(ws));
      }
    } else {
      ws.close(1003, 'invalid-hello');
      return;
    }
  });

  // Heartbeat
  const interval = setInterval(() => {
    if (ws.readyState !== ws.OPEN) return;
    ws.ping();
  }, 15000);
  
  ws.on('close', () => {
    clearInterval(interval);
    // Cleanup based on client type
    if (clientType === 'mcp') mcpClients.delete(ws);
    if (clientType === 'legacy') subscribers.delete(ws);
    if (clientType === 'unity' && unitySocket === ws) unitySocket = null;
  });
});

server.listen(HTTP_PORT, () => {
  console.log(`MCP WebSocket listening ws://localhost:${HTTP_PORT}${WS_PATH}`);
  console.log(`Auth: Sec-WebSocket-Protocol: ${AUTH_TOKEN}`);
});
