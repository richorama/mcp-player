# 🎧 MCP Player — AI Playlist Agent

An AI-powered music player that resolves tracks via YouTube, manages a play queue, and controls playback through MCP tools and a web-based player with real-time sync via SignalR.

## Architecture

```
[ LLM / Copilot / VS Code Chat ]
              ↓
      MCP Server (stdio / SSE)
              ↓
      Music Orchestrator
              ↓
     Queue Service (server)
              ↓
      SignalR (realtime)
              ↓
    Web Player (YouTube IFrame API)
              ↓
       YouTube Playback
```

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- A [YouTube Data API v3](https://console.cloud.google.com/apis/library/youtube.googleapis.com) key (for track search)

## Quick Start

```bash
cd src/McpPlayer.Server
dotnet run
```

The server starts at `http://localhost:5050`:
- **Web Player**: `http://localhost:5050`
- **SignalR Hub**: `http://localhost:5050/hub`
- **MCP SSE endpoint**: `http://localhost:5050/mcp`

## Configuration

Create `appsettings.local.json` (gitignored) with your YouTube API key:

```json
{
  "YouTube": {
    "ApiKey": "your-youtube-api-key"
  }
}
```

## MCP Tools

| Tool | Description |
|------|-------------|
| `QueueTrack` | Add a single track to the play queue by name |
| `QueueBatch` | Add multiple tracks in one call via an array of names |
| `GetQueue` | Get current queue state (now playing, upcoming, history) |
| `Skip` | Skip to the next track |
| `Play` | Start/resume playback |
| `Pause` | Pause playback |
| `GenerateAndQueue` | Generate tracks from a descriptive prompt |

### VS Code MCP Integration (stdio)

The project includes `.vscode/mcp.json` for native VS Code chat integration. The MCP server launches automatically via stdio when you use MCP tools from Copilot chat.

### SSE Transport

For other MCP clients, start the server normally and connect to the SSE endpoint:

```json
{
  "mcpServers": {
    "mcp-player": {
      "url": "http://localhost:5050/mcp"
    }
  }
}
```

## Web Player Features

- YouTube video playback with progress bar
- Real-time queue sync via SignalR
- Click-to-jump on queued tracks
- Re-queue tracks from history
- Clear queue / clear history buttons
- Auto-advance to next track

## Usage

1. Start the server: `dotnet run`
2. Open `http://localhost:5050` in a browser
3. Use MCP tools from your AI agent to queue tracks and control playback

### Example prompts
- "Queue So What by Miles Davis"
- "Add these songs: Take Five, Blue in Green, Autumn Leaves"
- "Skip to the next track"
- "What's in the queue?"
