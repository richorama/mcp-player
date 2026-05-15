(() => {
    "use strict";

    // ── State ──────────────────────────────────────────────
    let player = null;     // YouTube IFrame player
    let connection = null;  // SignalR connection
    let queue = { current: null, upcoming: [], history: [] };
    let progressTimer = null;
    const DEFAULT_TITLE = "MCP Player — AI Playlist Agent";

    // ── DOM refs ───────────────────────────────────────────
    const $ = (sel) => document.querySelector(sel);
    const authStatus = $("#auth-status");
    const trackTitle = $("#track-title");
    const trackArtist = $("#track-artist");
    const btnPlay = $("#btn-play");
    const btnNext = $("#btn-next");
    const btnPrev = $("#btn-prev");
    const progressBar = $("#progress-bar");
    const timeCurrent = $("#time-current");
    const timeTotal = $("#time-total");
    const queueList = $("#queue-list");
    const historyList = $("#history-list");
    const btnClear = $("#btn-clear");

    // ── YouTube Player ─────────────────────────────────────
    window.onYouTubeIframeAPIReady = function () {
        player = new YT.Player("youtube-player", {
            height: "100%",
            width: "100%",
            playerVars: {
                autoplay: 0,
                controls: 0,
                disablekb: 1,
                modestbranding: 1,
                rel: 0,
                iv_load_policy: 3
            },
            events: {
                onReady: onPlayerReady,
                onStateChange: onPlayerStateChange,
                onError: onPlayerError
            }
        });
    };

    function onPlayerReady() {
        console.log("YouTube player ready");
    }

    function onPlayerStateChange(event) {
        switch (event.data) {
            case YT.PlayerState.PLAYING:
                btnPlay.textContent = "⏸︎";
                startProgressTimer();
                reportNowPlaying();
                break;

            case YT.PlayerState.PAUSED:
                btnPlay.textContent = "▶";
                stopProgressTimer();
                break;

            case YT.PlayerState.ENDED:
                btnPlay.textContent = "▶";
                stopProgressTimer();
                // Track ended — tell server to advance queue
                connection?.invoke("TrackEnded");
                break;

            case YT.PlayerState.BUFFERING:
                break;
        }
    }

    function onPlayerError(event) {
        console.error("YouTube player error:", event.data);
        // Auto-skip on error (e.g. video unavailable)
        connection?.invoke("TrackEnded");
    }

    // ── Playback Controls ──────────────────────────────────
    function playTrack(videoId) {
        if (!player || !player.loadVideoById) {
            console.warn("YouTube player not ready");
            return;
        }
        player.loadVideoById(videoId);
    }

    function pausePlayback() {
        if (player && player.pauseVideo) {
            player.pauseVideo();
        }
    }

    function resumePlayback() {
        if (player && player.playVideo) {
            player.playVideo();
        }
    }

    // ── Progress Tracking ──────────────────────────────────
    function startProgressTimer() {
        stopProgressTimer();
        progressTimer = setInterval(updateProgress, 500);
    }

    function stopProgressTimer() {
        if (progressTimer) {
            clearInterval(progressTimer);
            progressTimer = null;
        }
    }

    function updateProgress() {
        if (!player || !player.getCurrentTime || !player.getDuration) return;

        const current = player.getCurrentTime() || 0;
        const total = player.getDuration() || 0;

        timeCurrent.textContent = formatTime(current);
        timeTotal.textContent = formatTime(total);

        if (total > 0) {
            progressBar.value = (current / total) * 100;
        }
    }

    function reportNowPlaying() {
        if (!player || !player.getVideoData) return;
        const data = player.getVideoData();
        if (data && data.video_id) {
            connection?.invoke("NowPlaying", {
                trackId: data.video_id,
                positionMs: Math.floor((player.getCurrentTime() || 0) * 1000)
            });
        }
    }

    // ── SignalR Connection ─────────────────────────────────
    function initSignalR() {
        connection = new signalR.HubConnectionBuilder()
            .withUrl("/hub")
            .withAutomaticReconnect()
            .build();

        connection.on("PlayerEvent", handlePlayerEvent);

        connection.onclose(() => {
            authStatus.textContent = "Disconnected";
            authStatus.className = "status disconnected";
        });

        connection.onreconnected(() => {
            authStatus.textContent = "Connected";
            authStatus.className = "status connected";
        });

        connection.start().then(() => {
            console.log("SignalR connected");
            authStatus.textContent = "Connected";
            authStatus.className = "status connected";
        }).catch(err => {
            console.error("SignalR connection failed:", err);
            authStatus.textContent = "Connection Failed";
            authStatus.className = "status disconnected";
        });
    }

    // ── Event Handling ─────────────────────────────────────
    function handlePlayerEvent(event) {
        console.log("PlayerEvent:", event);

        switch (event.type) {
            case "QUEUE_UPDATED":
                queue = event.queue;
                renderQueue();
                renderNowPlaying();
                break;

            case "PLAY_COMMAND":
                playTrack(event.trackId);
                break;

            case "PAUSE_COMMAND":
                pausePlayback();
                break;

            case "SKIP_COMMAND":
                connection?.invoke("TrackEnded");
                break;
        }
    }

    // ── Rendering ──────────────────────────────────────────
    function renderNowPlaying() {
        if (queue.current) {
            trackTitle.textContent = queue.current.title;
            trackArtist.textContent = queue.current.artist;
            document.title = `♪ ${queue.current.title} — ${queue.current.artist}`;
        } else {
            trackTitle.textContent = "No track loaded";
            trackArtist.textContent = "";
            document.title = DEFAULT_TITLE;
        }
    }

    function renderQueue() {
        if (queue.upcoming.length === 0) {
            queueList.innerHTML = '<p class="empty-state">Queue is empty. Use the AI agent to add tracks.</p>';
        } else {
            queueList.innerHTML = queue.upcoming.map((track, i) => `
                <div class="track-item clickable" data-index="${i}">
                    <span class="track-num">${i + 1}</span>
                    <div class="track-details">
                        <div class="name">${escapeHtml(track.title)}</div>
                        <div class="artist">${escapeHtml(track.artist)}</div>
                    </div>
                    <span class="track-play-btn" title="Play now">▶</span>
                </div>
            `).join("");

            // Attach click handlers for jump-to-track
            queueList.querySelectorAll(".track-item.clickable").forEach(el => {
                el.addEventListener("click", () => {
                    const index = parseInt(el.dataset.index, 10);
                    fetch(`/api/queue/jump/${index}`, { method: "POST" });
                });
            });
        }

        if (queue.history.length === 0) {
            historyList.innerHTML = '<p class="empty-state">No tracks played yet.</p>';
        } else {
            historyList.innerHTML = queue.history.slice().reverse().map(track => `
                <div class="track-item">
                    <span class="track-num">✓</span>
                    <div class="track-details">
                        <div class="name">${escapeHtml(track.title)}</div>
                        <div class="artist">${escapeHtml(track.artist)}</div>
                    </div>
                    <span class="track-requeue-btn" title="Add to queue" data-title="${escapeHtml(track.title)}" data-artist="${escapeHtml(track.artist)}">+</span>
                </div>
            `).join("");

            historyList.querySelectorAll(".track-requeue-btn").forEach(btn => {
                btn.addEventListener("click", async (e) => {
                    e.stopPropagation();
                    const title = btn.dataset.title;
                    const artist = btn.dataset.artist;
                    const query = artist ? `${title} - ${artist}` : title;
                    btn.textContent = "…";
                    btn.style.pointerEvents = "none";
                    try {
                        await fetch("/api/queue", {
                            method: "POST",
                            headers: { "Content-Type": "application/json" },
                            body: JSON.stringify({ track: query, position: "end" })
                        });
                    } finally {
                        btn.textContent = "+";
                        btn.style.pointerEvents = "";
                    }
                });
            });
        }
    }

    // ── UI Event Handlers ──────────────────────────────────
    btnPlay.addEventListener("click", () => {
        if (!player) return;
        const state = player.getPlayerState?.();
        if (state === YT.PlayerState.PLAYING) {
            pausePlayback();
        } else if (queue.current) {
            if (state === YT.PlayerState.PAUSED) {
                resumePlayback();
            } else {
                playTrack(queue.current.id);
            }
        }
    });

    btnNext.addEventListener("click", () => {
        connection?.invoke("TrackEnded");
    });

    btnPrev.addEventListener("click", () => {
        if (player && player.getCurrentTime && player.getCurrentTime() > 3) {
            player.seekTo(0, true);
        }
    });

    btnClear.addEventListener("click", () => {
        fetch("/api/queue", { method: "DELETE" });
    });

    $("#btn-clear-history").addEventListener("click", () => {
        fetch("/api/history", { method: "DELETE" });
    });

    progressBar.addEventListener("input", (e) => {
        if (!player || !player.getDuration) return;
        const total = player.getDuration() || 0;
        if (total > 0) {
            player.seekTo((e.target.value / 100) * total, true);
        }
    });

    // ── Utilities ──────────────────────────────────────────
    function formatTime(seconds) {
        const m = Math.floor(seconds / 60);
        const s = Math.floor(seconds % 60);
        return `${m}:${s.toString().padStart(2, "0")}`;
    }

    function escapeHtml(str) {
        const div = document.createElement("div");
        div.textContent = str || "";
        return div.innerHTML;
    }

    // ── Init ───────────────────────────────────────────────
    initSignalR();
    renderQueue();
})();
