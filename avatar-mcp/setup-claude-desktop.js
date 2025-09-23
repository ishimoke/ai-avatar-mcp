// setup-claude-desktop.js - Claude Desktop MCP Configuration Setup
import fs from 'fs';
import path from 'path';
import os from 'os';

const CONFIG_FILENAME = 'claude_desktop_config.json';

// Get Claude Desktop configuration directory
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

// Get absolute path of current directory
function getCurrentAbsolutePath() {
  return process.cwd();
}

// Create MCP server configuration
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

// Update Claude Desktop configuration file
async function setupClaudeDesktop() {
  try {
    const configDir = getClaudeDesktopConfigDir();
    const configPath = path.join(configDir, CONFIG_FILENAME);
    const mcpConfig = createMcpServerConfig();
    
    console.log('Setting up Claude Desktop configuration...');
    console.log(`Configuration directory: ${configDir}`);
    console.log(`Configuration file: ${configPath}`);
    
    // Create configuration directory if it doesn't exist
    if (!fs.existsSync(configDir)) {
      console.log('Creating configuration directory...');
      fs.mkdirSync(configDir, { recursive: true });
    }
    
    let existingConfig = {};
    
    // Load existing configuration file if it exists
    if (fs.existsSync(configPath)) {
      console.log('Loading existing configuration file...');
      const configText = fs.readFileSync(configPath, 'utf-8');
      existingConfig = JSON.parse(configText);
    }
    
    // Merge MCP server configuration
    const updatedConfig = {
      ...existingConfig,
      mcpServers: {
        ...(existingConfig.mcpServers || {}),
        ...mcpConfig.mcpServers
      }
    };
    
    // Write configuration file
    fs.writeFileSync(configPath, JSON.stringify(updatedConfig, null, 2));
    
    console.log('Claude Desktop configuration completed!');
    console.log('\nNext steps:');
    console.log('1. Terminal 1: Start MCP WebSocket server');
    console.log('   cd avatar-mcp && npm run dev');
    console.log('2. Terminal 2: Play in Unity Editor');
    console.log('3. Restart Claude Desktop');
    console.log('4. avatar-control tools are now available in Claude Desktop');
    console.log('\nAvailable tools:');
    console.log('- avatar_load_vrm: Load VRM model');
    console.log('- avatar_walk_to: Walk to specified position');
    console.log('- avatar_play_waving: Play waving animation');
    console.log('- avatar_get_state: Get current avatar state');
    console.log('- And many other avatar control tools');
    
    return true;
    
  } catch (error) {
    console.error('Setup error:', error.message);
    
    // Manual setup instructions
    console.log('\nManual setup method:');
    console.log(`1. Open Claude Desktop configuration file:`);
    console.log(`   ${path.join(getClaudeDesktopConfigDir(), CONFIG_FILENAME)}`);
    console.log('\n2. Add the following configuration:');
    console.log(JSON.stringify(createMcpServerConfig(), null, 2));
    
    return false;
  }
}

// Main execution
if (import.meta.url === `file://${process.argv[1]}`) {
  setupClaudeDesktop().then(success => {
    process.exit(success ? 0 : 1);
  });
}

export { setupClaudeDesktop, createMcpServerConfig };