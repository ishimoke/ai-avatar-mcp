// setup-claude-desktop.js - Claude Desktop MCP 設定セットアップ
import fs from 'fs';
import path from 'path';
import os from 'os';

const CONFIG_FILENAME = 'claude_desktop_config.json';

// Claude Desktop の設定ディレクトリを取得
function getClaudeDesktopConfigDir() {
  const platform = os.platform();
  const homeDir = os.homedir();
  
  switch (platform) {
    case 'win32':
      return path.join(homeDir, 'AppData', 'Roaming', 'Claude');
    case 'darwin':
      return path.join(homeDir, 'Library', 'Application Support', 'Claude');
    case 'linux':
      return path.join(homeDir, '.config', 'Claude');
    default:
      throw new Error(`Unsupported platform: ${platform}`);
  }
}

// 現在のディレクトリの絶対パスを取得
function getCurrentAbsolutePath() {
  return process.cwd();
}

// MCP サーバー設定を作成
function createMcpServerConfig() {
  const currentDir = getCurrentAbsolutePath();
  
  return {
    "mcpServers": {
      "avatar-control": {
        "command": "node",
        "args": [path.join(currentDir, "dist", "mcpServer.js")],
        "cwd": currentDir
      }
    }
  };
}

// Claude Desktop の設定ファイルを更新
async function setupClaudeDesktop() {
  try {
    const configDir = getClaudeDesktopConfigDir();
    const configPath = path.join(configDir, CONFIG_FILENAME);
    const mcpConfig = createMcpServerConfig();
    
    console.log('🔧 Claude Desktop 設定をセットアップしています...');
    console.log(`📁 設定ディレクトリ: ${configDir}`);
    console.log(`📄 設定ファイル: ${configPath}`);
    
    // 設定ディレクトリが存在しない場合は作成
    if (!fs.existsSync(configDir)) {
      console.log('📁 設定ディレクトリを作成しています...');
      fs.mkdirSync(configDir, { recursive: true });
    }
    
    let existingConfig = {};
    
    // 既存の設定ファイルがある場合は読み込み
    if (fs.existsSync(configPath)) {
      console.log('📖 既存の設定ファイルを読み込んでいます...');
      const configText = fs.readFileSync(configPath, 'utf-8');
      existingConfig = JSON.parse(configText);
    }
    
    // MCP サーバー設定をマージ
    const updatedConfig = {
      ...existingConfig,
      mcpServers: {
        ...(existingConfig.mcpServers || {}),
        ...mcpConfig.mcpServers
      }
    };
    
    // 設定ファイルを書き込み
    fs.writeFileSync(configPath, JSON.stringify(updatedConfig, null, 2));
    
    console.log('✅ Claude Desktop 設定が完了しました！');
    console.log('\n📋 次の手順:');
    console.log('1. ターミナル 1: MCP WebSocket サーバーを起動');
    console.log('   cd avatar-mcp && npm run dev');
    console.log('2. ターミナル 2: Unity Editor で Play');
    console.log('3. Claude Desktop を再起動');
    console.log('4. Claude Desktop で avatar-control ツールを使用可能');
    console.log('\n🛠️  利用可能なツール:');
    console.log('- avatar_load_vrm: VRM モデルの読み込み');
    console.log('- avatar_walk_to: 指定位置への歩行移動');
    console.log('- avatar_play_waving: 手を振るアニメーション');
    console.log('- avatar_get_state: アバターの現在状態取得');
    console.log('- その他多数のアバター制御ツール');
    
    return true;
    
  } catch (error) {
    console.error('❌ セットアップエラー:', error.message);
    
    // 手動設定の案内
    console.log('\n🔧 手動セットアップ方法:');
    console.log(`1. Claude Desktop 設定ファイルを開く:`);
    console.log(`   ${path.join(getClaudeDesktopConfigDir(), CONFIG_FILENAME)}`);
    console.log('\n2. 以下の設定を追加:');
    console.log(JSON.stringify(createMcpServerConfig(), null, 2));
    
    return false;
  }
}

// メイン実行
if (import.meta.url === `file://${process.argv[1]}`) {
  setupClaudeDesktop().then(success => {
    process.exit(success ? 0 : 1);
  });
}

export { setupClaudeDesktop, createMcpServerConfig };