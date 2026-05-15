# 🎧 AI Playlist Agent — **v2 Spec (Queue + Playback Aware)**

## 1. Goal

Build an AI-powered system that:

1. Converts **setlists → playlists (Apple Music)**
2. Maintains a **central play queue**
3. Allows an agent to **push tracks to the queue (live control)**
4. Controls playback via a **web-based Apple Music player**

---

## 2. Core Architecture

```
[ LLM / Copilot / Chat UI ]
              ↓
          MCP Server
              ↓
     Music Orchestrator
              ↓
        Queue (server)
              ↓
   Realtime Channel (WebSocket / SignalR)
              ↓
     Web Player (MusicKit JS)
              ↓
      Apple Music Web Playback
```

---

## 3. Key Principle ⚠️

👉 Audio **only plays in the browser (MusicKit JS)**
👉 Backend = **state + orchestration only**

---

## 4. Core Data Models

```ts
type Track = {
  title: string
  artist?: string
}

type ResolvedTrack = {
  id: string
  title: string
  artist: string
  source: "apple" | "youtube"
  confidence: number
}

type Queue = {
  current?: ResolvedTrack
  upcoming: ResolvedTrack[]
  history: ResolvedTrack[]
}
```

---

## 5. MCP Server Tools

---

### 🎵 `create_playlist_from_setlist`

```json
{
  "name": "string",
  "setlist": "string",
  "autoApprove": true
}
```

**Behavior:**

* Parse setlist
* Resolve tracks (Apple → YouTube fallback)
* Create Apple Music playlist
* Add tracks

---

### ➕ `queue_track`

```json
{
  "track": "string",
  "position": "next | end"
}
```

**Behavior:**

* Resolve track
* Insert into **server queue**
* Emit realtime event to client

---

### 📜 `get_queue`

Returns current queue state

---

### ⏭️ `skip`

Moves to next track

---

### ▶️ `play`

Starts playback (via client)

---

### ⏸️ `pause`

---

### 🎷 `generate_and_queue`

```json
{
  "prompt": "string",
  "count": 20
}
```

**Behavior:**

* LLM generates tracks
* Resolve
* Push to queue

---

## 6. Queue Behaviour

### Rules:

* `queue_track(next)` → insert at front of `upcoming`
* `queue_track(end)` → append
* `skip`:

  * move `current → history`
  * pop next → current

---

## 7. Realtime Event Contract

### Server → Client

```json
{
  "type": "QUEUE_UPDATED",
  "queue": { ... }
}
```

```json
{
  "type": "PLAY_COMMAND",
  "trackId": "appleTrackId"
}
```

```json
{
  "type": "PAUSE_COMMAND"
}
```

```json
{
  "type": "SKIP_COMMAND"
}
```

---

### Client → Server (optional but recommended)

```json
{
  "type": "NOW_PLAYING",
  "trackId": "string",
  "positionMs": 12345
}
```

---

## 8. Web Player (MusicKit JS)

## Responsibilities:

* Authenticate Apple Music user
* Initialise MusicKit
* Listen to server events
* Execute playback commands

---

## 9. Playback Mapping

| Server Intent | MusicKit פעולה          |
| ------------- | ----------------------- |
| play track    | `setQueue()` + `play()` |
| queue next    | `playNext()`            |
| queue end     | `playLater()`           |
| pause         | `pause()`               |
| skip          | `skipToNextItem()`      |

---

## 10. Track Resolution Strategy

### Priority:

1. Apple Music
2. YouTube fallback

### Matching:

* Prefer exact title + artist
* Prefer studio versions
* Return confidence score

---

## 11. Apple Music Adapter

### Capabilities:

* Search catalog
* Create playlist
* Add tracks
* Provide **track IDs for playback**

### Auth:

* Developer Token (server)
* User Token (client)

---

## 12. YouTube Adapter

### Capabilities:

* Search
* Optional playlist creation

### Usage:

* Fallback only
* Not used for playback (unless extended later)

---

## 13. Setlist Parsing

Input:

```
1. So What - Miles Davis
Take Five
```

Output:

```ts
[
  { title: "So What", artist: "Miles Davis" },
  { title: "Take Five" }
]
```

---

## 14. Tech Stack (Recommended)

### Backend:

* C# (.NET 8)
* ASP.NET Minimal API
* SignalR (realtime)

### Frontend:

* Simple web app
* MusicKit JS

---

## 15. Example Flow 🎬

### User:

> “Queue So What and Take Five”

### System:

1. Resolve tracks
2. Update queue
3. Emit event

### Browser:

```js
music.playNext(...)
```

---

## 16. Definition of Done ✅

* Queue persists server-side
* MCP tools manipulate queue
* Browser reflects queue in realtime
* Apple Music plays tracks
* Setlist → playlist works
* “Queue songs via chat” works

---

## 17. Stretch Goals 🚀

* 🎚️ Smart transitions (BPM/key)
* 🧠 Learn preferred versions
* 📱 Mobile controller UI
* 🔁 Sync queue ↔ playlist
* 🎤 “Gig mode” (step through songs live)

---

## 18. Mental Model

👉 Server = **DJ brain** 🧠
👉 Queue = **setlist** 📜
👉 Browser = **decks + speakers** 🎛️🔊

---

If you want next step, I can:

* generate a **.NET + SignalR starter repo structure**
* or a **MusicKit JS client implementation**
* or the **exact MCP JSON schema definitions**
Here’s your **updated, agent-ready spec** with a proper **queue + browser playback model** baked in 🎧⚙️

---

# 🎧 AI Playlist Agent — **v2 Spec (Queue + Playback Aware)**

## 1. Goal

Build an AI-powered system that:

1. Converts **setlists → playlists (Apple Music)**
2. Maintains a **central play queue**
3. Allows an agent to **push tracks to the queue (live control)**
4. Controls playback via a **web-based Apple Music player**

---

## 2. Core Architecture

```
[ LLM / Copilot / Chat UI ]
              ↓
          MCP Server
              ↓
     Music Orchestrator
              ↓
        Queue (server)
              ↓
   Realtime Channel (WebSocket / SignalR)
              ↓
     Web Player (MusicKit JS)
              ↓
      Apple Music Web Playback
```

---

## 3. Key Principle ⚠️

👉 Audio **only plays in the browser (MusicKit JS)**
👉 Backend = **state + orchestration only**

---

## 4. Core Data Models

```ts
type Track = {
  title: string
  artist?: string
}

type ResolvedTrack = {
  id: string
  title: string
  artist: string
  source: "apple" | "youtube"
  confidence: number
}

type Queue = {
  current?: ResolvedTrack
  upcoming: ResolvedTrack[]
  history: ResolvedTrack[]
}
```

---

## 5. MCP Server Tools

---

### 🎵 `create_playlist_from_setlist`

```json
{
  "name": "string",
  "setlist": "string",
  "autoApprove": true
}
```

**Behavior:**

* Parse setlist
* Resolve tracks (Apple → YouTube fallback)
* Create Apple Music playlist
* Add tracks

---

### ➕ `queue_track`

```json
{
  "track": "string",
  "position": "next | end"
}
```

**Behavior:**

* Resolve track
* Insert into **server queue**
* Emit realtime event to client

---

### 📜 `get_queue`

Returns current queue state

---

### ⏭️ `skip`

Moves to next track

---

### ▶️ `play`

Starts playback (via client)

---

### ⏸️ `pause`

---

### 🎷 `generate_and_queue`

```json
{
  "prompt": "string",
  "count": 20
}
```

**Behavior:**

* LLM generates tracks
* Resolve
* Push to queue

---

## 6. Queue Behaviour

### Rules:

* `queue_track(next)` → insert at front of `upcoming`
* `queue_track(end)` → append
* `skip`:

  * move `current → history`
  * pop next → current

---

## 7. Realtime Event Contract

### Server → Client

```json
{
  "type": "QUEUE_UPDATED",
  "queue": { ... }
}
```

```json
{
  "type": "PLAY_COMMAND",
  "trackId": "appleTrackId"
}
```

```json
{
  "type": "PAUSE_COMMAND"
}
```

```json
{
  "type": "SKIP_COMMAND"
}
```

---

### Client → Server (optional but recommended)

```json
{
  "type": "NOW_PLAYING",
  "trackId": "string",
  "positionMs": 12345
}
```

---

## 8. Web Player (MusicKit JS)

## Responsibilities:

* Authenticate Apple Music user
* Initialise MusicKit
* Listen to server events
* Execute playback commands

---

## 9. Playback Mapping

| Server Intent | MusicKit פעולה          |
| ------------- | ----------------------- |
| play track    | `setQueue()` + `play()` |
| queue next    | `playNext()`            |
| queue end     | `playLater()`           |
| pause         | `pause()`               |
| skip          | `skipToNextItem()`      |

---

## 10. Track Resolution Strategy

### Priority:

1. Apple Music
2. YouTube fallback

### Matching:

* Prefer exact title + artist
* Prefer studio versions
* Return confidence score

---

## 11. Apple Music Adapter

### Capabilities:

* Search catalog
* Create playlist
* Add tracks
* Provide **track IDs for playback**

### Auth:

* Developer Token (server)
* User Token (client)

---

## 12. YouTube Adapter

### Capabilities:

* Search
* Optional playlist creation

### Usage:

* Fallback only
* Not used for playback (unless extended later)

---

## 13. Setlist Parsing

Input:

```
1. So What - Miles Davis
Take Five
```

Output:

```ts
[
  { title: "So What", artist: "Miles Davis" },
  { title: "Take Five" }
]
```

---

## 14. Tech Stack (Recommended)

### Backend:

* C# (.NET 8)
* ASP.NET Minimal API
* SignalR (realtime)

### Frontend:

* Simple web app
* MusicKit JS

---

## 15. Example Flow 🎬

### User:

> “Queue So What and Take Five”

### System:

1. Resolve tracks
2. Update queue
3. Emit event

### Browser:

```js
music.playNext(...)
```

---

## 16. Definition of Done ✅

* Queue persists server-side
* MCP tools manipulate queue
* Browser reflects queue in realtime
* Apple Music plays tracks
* Setlist → playlist works
* “Queue songs via chat” works

