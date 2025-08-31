// server.ts (Node 18+)
import { WebSocketServer, WebSocket } from 'ws';
import http from 'http';
import crypto from 'crypto';

type Json = any;

const HTTP_PORT = 8080;
const WS_PATH = '/mcp';
const AUTH_TOKEN = process.env.MCP_TOKEN || 'dev-token'; // 簡易

const server = http.createServer((req, res) => {
  if (req.url === '/health') { res.writeHead(200); res.end('ok'); return; }
  res.writeHead(404); res.end();
});

const wss = new WebSocketServer({ server, path: WS_PATH });

/** Unity クライアントは 1 台想定（増やすなら管理テーブルに） */
let unitySocket: WebSocket | null = null;

/** state 購読者（AIクライアント等） */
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
  return token === AUTH_TOKEN; // Sec-WebSocket-Protocol にトークンを積む簡易認証
}

wss.on('connection', (ws, req) => {
  // Temporarily disable auth for testing
  // if (!isAuthorized(req)) { ws.close(1008, 'unauthorized'); return; }

  // 役割の申告（"role": "unity" | "client"）
  ws.once('message', (raw) => {
    let hello: Json;
    try { hello = JSON.parse(raw.toString()); } catch { ws.close(1003, 'bad-json'); return; }
    if (hello?.method !== 'hello' || !hello?.params?.role) { ws.close(1003,'bad-hello'); return; }

    const role = hello.params.role;
    if (role === 'unity') {
      // Unity 用
      if (unitySocket && unitySocket !== ws) unitySocket.close(1012, 'replaced');
      unitySocket = ws;
      console.log('Unity connected');

      ws.on('message', (data) => {
        // Unity→サーバーのメッセージ（ack/state_update など）
        let msg: Json;
        try { msg = JSON.parse(data.toString()); } catch { return; }
        if (msg?.method === 'state_update') {
          broadcast(subscribers, msg); // そのまま購読者へ
        } else if (msg?.method === 'ack') {
          // 必要なら保留中IDへルーティング
        }
      });

      ws.on('close', () => { if (unitySocket === ws) unitySocket = null; });

    } else {
      // AI クライアント等（購読者）
      console.log('Client connected');
      subscribers.add(ws);

      ws.on('message', (data) => {
        let msg: Json;
        try { msg = JSON.parse(data.toString()); } catch { return; }

        // Client→Unity のコマンドを中継（Unityがいなければエラー返し）
        if (!unitySocket) {
          if (msg.id) send(ws, { jsonrpc: '2.0', id: msg.id, error: { code: -32000, message: 'unity-offline' }});
          return;
        }
        // そのまま Unity へ転送
        send(unitySocket, msg);
      });

      ws.on('close', () => subscribers.delete(ws));
    }
  });

  // 心拍
  const interval = setInterval(() => {
    if (ws.readyState !== ws.OPEN) return;
    ws.ping();
  }, 15000);
  ws.on('close', () => clearInterval(interval));
});

server.listen(HTTP_PORT, () => {
  console.log(`MCP WebSocket listening ws://localhost:${HTTP_PORT}${WS_PATH}`);
  console.log(`Auth: Sec-WebSocket-Protocol: ${AUTH_TOKEN}`);
});
