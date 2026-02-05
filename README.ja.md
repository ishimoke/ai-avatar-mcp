# AI Avatar MCP

[![License](https://img.shields.io/badge/License-Apache%202.0-blue.svg)](https://opensource.org/licenses/Apache-2.0)

[English README](README.md)

AI アシスタント（Claude Desktop など）が、
カスタム実装された MCP（Model Context Protocol）を通じて
Unity ベースの 3D アバターとリアルタイムにインタラクションできるシステムです。

## 機能

- **リアルタイムアバター制御**: AI アシスタントから Unity アバターを直接制御
- **VRM モデルサポート**: VRM アバターモデルの読み込みと管理
- **アニメーションシステム**: アニメーション再生、動作制御、表情制御
- **ライブ状態同期**: 15Hz でのリアルタイムアバター状態更新
- **Claude Desktop 連携**: シームレスな AI 統合のためのネイティブ MCP ツール

## なぜ Model Context Protocol (MCP) なのか

本プロジェクトでは、AI によるアバター操作を
単なるコマンド実行ではなく、「コンテキスト駆動のインタラクション」として設計しています。

MCP を通じて、以下のような情報を AI のコンテキストとして提供します：

- アバターの状態や現在の動作
- ユーザーの位置・向き・距離
- ユーザーとアバター間の空間的関係

これにより、AI は空間や身体性を考慮した判断が可能になり、
より自然で文脈を理解したアバターインタラクションを実現できます。

## システム構成

```
AI クライアント (Claude Desktop) ←→ MCP サーバー (Node.js) ←→ Unity アバター
```
MCP サーバーは、アバターの状態や空間情報を AI にとっての「コンテキスト」として提供し、
AI からの行動意図を Unity 側に伝達します。

### コンポーネント

1. **avatar-mcp**: Node.js/TypeScript WebSocket サーバー
   - MCP プロトコル実装
   - AI クライアントと Unity 間のブリッジ
   - リアルタイムメッセージルーティング

2. **unity-avatar**: Unity 3D アプリケーション
   - アバターレンダリングと制御
   - VRM モデル読み込み
   - アニメーションとポーズ管理

## クイックスタート

### 前提条件

- Node.js 18+
- Unity 2022.3+
- Claude Desktop（AI 統合用）

### インストール

1. **リポジトリのクローン**
   ```bash
   git clone https://github.com/ishimoke/ai-avatar-mcp.git
   cd ai-avatar-mcp
   ```

2. **MCP サーバーの起動**
   ```bash
   cd avatar-mcp
   npm install
   npm run dev
   ```

3. **Unity の起動**
   - Unity Editor で `unity-avatar` プロジェクトを開く
   - シーン `Assets/Scenes/SampleScene.unity` を再生
   - Unity が自動的に MCP サーバーに接続

4. **Claude Desktop の設定**（オプション）
   - Claude Desktop に MCP サーバー設定を追加
   - 会話内でアバター制御ツールを直接使用

## 利用可能な MCP ツール（コンテキスト & インタラクション API）

### アバター管理
- `avatar_list_available_vrms` - StreamingAssets/Models 内の VRM モデル一覧
- `avatar_load_vrm` - 特定の VRM モデルを読み込み
- `avatar_get_state` - 現在のアバター状態を取得

### 動作・アニメーション
- `avatar_walk_to` / `avatar_teleport_to` - アバターを指定位置に移動
- `avatar_set_rotation` - 度数法でアバターの向きを設定（ターンアニメーションが自動再生）
- `avatar_play_animation` - 名前でアニメーションを再生・停止（利用可能なアニメーションセクション参照）
- `avatar_stop_movement` / `avatar_stop_animation` - 動作を停止
- `avatar_play_waving` / `avatar_stop_waving` - ジェスチャー制御（レガシー）

### 表情
- `avatar_set_emotion` - 排他的な感情を設定（他の感情を自動的にリセット）
- `avatar_set_expression` - 表情を制御（視線・口形などの加算的な表情に使用）
- `avatar_get_available_expressions` - 利用可能な表情一覧

### 情報取得
- `avatar_get_available_animations` - 利用可能なアニメーション一覧
- `avatar_get_user_info` - ユーザーの現在位置・向きとアバターとの相対位置情報を取得

## 利用可能なアニメーション

システムには異なる動作パターンを持つ組み込みアニメーションが含まれています。実行時に `avatar_get_available_animations` で確認するか、以下の一覧を参照してください。

### ループアニメーション（停止するまで継続）
これらのアニメーションは、`avatar_play_animation` で `play: false` を指定して呼び出すまで繰り返されます：
- **Waving** - 挨拶ジェスチャーアニメーション
- **Cheering** - 腕を振る祝福アニメーション
- **HouseDancing** - 回転と移動を含むダイナミックなダンス
- **RobotHipHopDance** - フルボディの動きを伴うヒップホップスタイルのロボットダンス

### ワンショットアニメーション（一度再生してアイドルに戻る）
これらのアニメーションは一度再生されると自動的にアイドル状態に戻ります：
- **Jumping** - 地面から離れる垂直ジャンプアニメーション
- **HeadNodYes** - 肯定的なうなずきジェスチャー
- **ShakingHeadNo** - 否定的な首振りジェスチャー
- **QuickFormalBow** - フォーマルなお辞儀アニメーション
- **Backflip** - バク宙/宙返りアニメーション（空中での高さを含む）
- **Disappointed** - がっかり/落胆した表情のポーズ

### 自動的なターンアニメーション
`avatar_set_rotation` を使用する場合、回転方向に基づいてターンアニメーションが自動的に再生されます：
- **RightTurn** - 右回転（時計回り）で自動トリガー
- **LeftTurn** - 左回転（反時計回り）で自動トリガー

ユーザー向けのアニメーションは `avatar_play_animation` でアニメーション名を指定して制御します。ループアニメーションは `play: false` で停止できます。ワンショットアニメーションは手動では停止できず、自動的に完了します。

## ユーザーインタラクションシステム

システムには、自然なAIアバターインタラクションを可能にするカメラベースのユーザー追跡システムが含まれています：

### カメラベースユーザー追跡
- **メインカメラをユーザー視点として使用**: UnityのMain Cameraの位置と回転をユーザーの視点として扱います
- **リアルタイム位置追跡**: ユーザーの位置と向きを継続的に追跡
- **VR対応アーキテクチャ**: 将来のVR HMD統合に向けて設計

### ユーザー移動操作
キーボードでシーン内を移動できます:
- **W** - 前進
- **S** - 後退
- **A** - 左ターン
- **D** - 右ターン
- **Q** - 左へストライフ
- **E** - 右へストライフ

移動速度と回転速度はUnity Inspectorで調整可能です（UserMovementControllerコンポーネント）。

### 相対位置情報
`avatar_get_user_info`ツールは包括的な空間関係データを提供します：
- **絶対位置**: ユーザーのワールド座標 (X, Y, Z)
- **アバターまでの距離**: 正確な距離測定
- **方向関係**: 8方向システム (前、後、左、右など)
- **角度情報**: アバターの前方方向からの角度
- **詳細ベクトル**: 正確な位置決めのための完全な方向ベクトル

### インタラクション例
このシステムにより、AIは空間的なコマンドを理解し、適切に応答できます：
```
「ユーザーの方を向いて」
「ユーザーに近づいて」
「ユーザーから3メートル離れて立って」
「ユーザーの右側に移動して」
```

## VRM モデルセットアップ

VRM ファイルを `unity-avatar/Assets/StreamingAssets/Models/` に配置：

```
StreamingAssets/Models/
├── character01.vrm
├── character02.vrm
└── subfolder/
    └── special-avatar.vrm
```

`avatar_list_available_vrms` を使用して利用可能なモデルを確認できます。

## 開発

### MCP サーバー (avatar-mcp)
```bash
cd avatar-mcp
npm run build     # TypeScript コンパイル
npm run dev       # 自動リロード付き開発
npm start         # 本番環境での起動
npm run clean     # ビルド成果物のクリーンアップ
```

### Unity プロジェクト (unity-avatar)
- Unity Editor 2022.3+ で開く（6.2.10f1 でテスト）
- メインシーン: `Assets/Scenes/SampleScene.unity`
- 主要スクリプト: `Assets/Scripts/`

### ポスターセッションデモ

サンプルシーンは AI によるポスター発表デモ用に設定されています：

**ポスター設定:**
1. ポスター画像を `Assets/Resources/Textures/` に配置：
   - `poster-1.png` （左ボード）
   - `poster-2.png` （奥ボード）
   - `poster-3.png` （右ボード）

2. 各ボードを Inspector で設定：
   - PosterBoard-1, PosterBoard-2, または PosterBoard-3 を選択
   - `PosterDisplay` コンポーネントの **imagePath** を `Textures/poster-1` 等に設定
   - **useExternalPath** をプロジェクト内の画像の場合は `false`、外部ファイルの場合は `true` に設定

3. ライティングは最適な見やすさるように事前設定済み

### 設定

**MCP サーバー:**
- ポート: 8080
- WebSocket エンドポイント: `/mcp`
- 認証: `dev-token`（`MCP_TOKEN` で設定可能）

**Unity:**
- 自動的に `ws://localhost:8080/mcp` に接続
- `McpBridge` コンポーネントで設定可能

## メッセージプロトコル

WebSocket 上の JSON-RPC 2.0 を使用した通信：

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

## 使用例

### VRM モデルの読み込み
```javascript
// Claude Desktop MCP 経由
avatar_load_vrm({ filePath: "Rabbit.vrm" })

// 直接 WebSocket
{
  "method": "load_vrm",
  "params": { "filePath": "Rabbit.vrm" }
}
```

### アバターの移動
```javascript
// 歩行で移動
avatar_walk_to({ x: 5, y: 0, z: 3, speed: "walk" })

// 瞬間移動
avatar_teleport_to({ x: 10, y: 0, z: 5 })
```

### アバターの回転
```javascript
// 東向き（90度）に向ける
avatar_set_rotation({ yaw: 90 })

// 南向き（180度）で少し上を向く
avatar_set_rotation({ yaw: 180, pitch: 15 })

// 完全な回転制御
avatar_set_rotation({ yaw: 45, pitch: -10, roll: 5 })
```

## トラブルシューティング

**接続の問題:**
- MCP サーバーがポート 8080 で実行されていることを確認
- WebSocket 接続ログを Unity Console で確認
- `dev-token` 認証を確認

**VRM 読み込み:**
- VRM ファイルを `StreamingAssets/Models/` に配置
- ファイルパスでは前方スラッシュを使用
- 読み込みエラーを Unity Console で確認

**パフォーマンス:**
- 状態更新はデフォルトで 15Hz で実行
- Unity `McpBridge` コンポーネントの `statePushHz` で調整可能

## コントリビュート

1. リポジトリをフォーク
2. フィーチャーブランチを作成（`git checkout -b feature/amazing-feature`）
3. 変更をコミット（`git commit -m 'Add amazing feature'`）
4. ブランチにプッシュ（`git push origin feature/amazing-feature`）
5. プルリクエストを作成

## ライセンス

このプロジェクトは Apache License 2.0 の下でライセンスされています。詳細は [LICENSE](LICENSE) ファイルをご覧ください。

## 謝辞

- [VRM コンソーシアム](https://vrm.dev/) による VRM 形式仕様
- [UniVRM](https://github.com/vrm-c/UniVRM) による Unity VRM サポート
- [Anthropic](https://www.anthropic.com) による Claude Desktop と MCP プロトコル

本プロジェクトの一部は Claude Code をはじめとする AI ツールの支援により実装されましたが、最終的なレビューおよび統合は作者が行っています。
