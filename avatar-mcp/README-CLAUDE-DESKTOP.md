# Claude Desktop での AI Avatar 制御

Claude Desktop から MCP (Model Context Protocol) 経由で Unity 上のアバターを制御する方法です。

## セットアップ手順

### 1. 前提条件
- Node.js (18以上)
- Unity Editor (2022.3以上)
- Claude Desktop アプリ

### 2. MCP サーバーのビルドとセットアップ

```bash
cd avatar-mcp
npm install
npm run build
npm run setup-claude
```

### 3. システム起動

#### ターミナル 1: MCP WebSocket サーバー起動
```bash
cd avatar-mcp
npm run dev
```

#### ターミナル 2: Unity Editor
- Unity Editor で `unity-avatar` プロジェクトを開く
- `SampleScene` を開いて Play ボタンを押す
- Unity が MCP サーバーに接続することを確認

#### Claude Desktop
- Claude Desktop を再起動
- MCP サーバーが自動的に利用可能になります

## 使用方法

Claude Desktop で以下のようなメッセージを送信してアバターを制御できます：

### VRM モデルの読み込み
```
VRMアバターを読み込んでください。ファイルパス: "hero01.vrm"
```

### アバターの移動
```
アバターを座標 (5, 0, 3) に歩かせてください
```

### アニメーション再生
```
アバターに手を振るアニメーションを再生してください
```

### アバター状態の確認
```
現在のアバターの状態を教えてください
```

## 利用可能なツール

| ツール名 | 説明 | パラメータ |
|---------|------|-----------|
| `avatar_load_vrm` | VRM モデルの読み込み | `filePath` (string) |
| `avatar_walk_to` | 指定位置への歩行移動 | `x`, `y`, `z` (number), `speed` (walk/run) |
| `avatar_teleport_to` | 瞬間移動 | `x`, `y`, `z` (number) |
| `avatar_play_waving` | 手を振るアニメーション | なし |
| `avatar_stop_waving` | 手を振るアニメーション停止 | なし |
| `avatar_play_animation` | アニメーション再生 | `clipName` (string), `layer`, `crossfadeDuration` |
| `avatar_set_expression` | 表情設定 | `expressionName`, `weight`, `duration` |
| `avatar_get_state` | アバター状態取得 | なし |
| `avatar_get_available_animations` | 利用可能アニメーション一覧 | なし |
| `avatar_get_available_expressions` | 利用可能表情一覧 | なし |

## トラブルシューティング

### Claude Desktop に MCP サーバーが認識されない場合
1. Claude Desktop を完全に終了
2. 設定ファイルの場所を確認:
   - Windows: `%APPDATA%\Claude\claude_desktop_config.json`
   - macOS: `~/Library/Application Support/Claude/claude_desktop_config.json`
   - Linux: `~/.config/Claude/claude_desktop_config.json`
3. Claude Desktop を再起動

### Unity が接続されない場合
1. MCP WebSocket サーバー (`npm run dev`) が起動していることを確認
2. Unity Console でエラーメッセージを確認
3. McpBridge の設定 (serverUrl, authToken) を確認

### アバター制御が動作しない場合
1. Unity で VRM アバターが正しく読み込まれていることを確認
2. Unity Console でコマンドが受信されていることを確認
3. MCP サーバーのログで応答が返されていることを確認

## 設定ファイル例

Claude Desktop 設定ファイル (`claude_desktop_config.json`):
```json
{
  "mcpServers": {
    "avatar-control": {
      "command": "node",
      "args": ["D:/workAI/AI_avatar/ai-avatar-2025/avatar-mcp/dist/mcpServer.js"],
      "cwd": "D:/workAI/AI_avatar/ai-avatar-2025/avatar-mcp"
    }
  }
}
```

## システム構成

```
Claude Desktop
    ↕ (stdin/stdout MCP Protocol)
mcpServer.js
    ↕ (WebSocket)
server.js (port 8080)
    ↕ (WebSocket /mcp endpoint) 
Unity Avatar Client
```