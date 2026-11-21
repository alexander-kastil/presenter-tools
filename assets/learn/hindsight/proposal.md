# Hindsight proposal (presenter-tools, 2026-11-21)

## .claude/rules/desktop.md

1. **Kind:** contradicted
   **Current:** "- Receiver: `Receiver.cs` runs `engine/uxplay.exe` and logs it to `uxplay.log` in `%LOCALAPPDATA%\PresenterTools`; read that log first for a dropped session. iOS ends Screen Mirroring when the iPhone locks, and no receiver option changes that. AirPlay video (YouTube) runs with `-hls`, which needs `LANGUAGE` in the engine environment and `engine/lib/gio/modules/libgiognutls.dll` (staged by `stage-engine.sh`) for HTTPS."
   **Proposed:** "- Receiver: `Receiver.cs` runs `engine/uxplay.exe` and logs it to `uxplay.log` in `%LOCALAPPDATA%\PresenterTools`; read that log first for a dropped session. The receiver never ends an AirPlay session on its own; only the owner's disconnect ends it (owner, 2026-11-21: "stay connected until i disconnect. that it is"). AirPlay video (YouTube) runs with `-hls`, which needs `LANGUAGE` in the engine environment and `engine/lib/gio/modules/libgiognutls.dll` (staged by `stage-engine.sh`) for HTTPS."
   **Evidence:** 9e242497, 10:49:21 owner: "why the fuck airplay is stopping when my phone goes to screensave ... i did not ask for this"; 11:03:54 main reply: "Until now it dropped the phone after 15 seconds of silence", with a change that "never ends an AirPlay session on its own" (built as 1.3.5, not yet confirmed on a device in the session).

2. **Kind:** new
   **Current:** none
   **Proposed:** "- Stay connected: the AirPlay session stays up while the phone is locked or away, for any length of time, until the owner disconnects it (owner, 2026-11-21: "sometimes i give the phone aways for 5 minutes and the want to continue without re-connecting all the time"; "could be also 10 or 15"; "stay connected until i disconnect. that it is"). The 5, 10 and 15 minute figures were replaced by the last sentence."
   **Evidence:** 9e242497, 10:50:09 to 10:50:52, owner's three messages in that order; the last one replaces the figures.

3. **Kind:** new
   **Current:** none
   **Proposed:** "- MCP: `PresenterTools.exe` runs an MCP server for the mirror (`McpServer.cs`) on `http://127.0.0.1:47615/mcp` with the view-only tools `mirror_status` and `mirror_capture`. `PresenterTools.exe --mcp` is a stdio bridge to the running app, so Claude Desktop, which starts only stdio servers, can use the same tools (owner, 2026-11-21: "the claude desktop app is not yet there")."
   **Evidence:** 9e242497, 10:03:28 owner: "Is it possible to expose this air view screen to coding agents like Claude?"; 10:48:00 owner: "the claude desktop app is not yet there:"; 10:48:49 main brief for the stdio mode; wpf-expert report 10:55:34 that `--mcp` works as a stdio bridge.

## tasks/lessons.md

4. **Kind:** contradicted
   **Current:** "**Rule:** Read `uxplay.log` in `%LOCALAPPDATA%\PresenterTools` first. iOS stops Screen Mirroring when the iPhone locks and no receiver option changes that (Auto-Lock Never on the phone is the only fix). Video that must keep playing with the phone dark is AirPlay video (YouTube), which needs `-hls`, a `LANGUAGE` in the engine environment (UxPlay #642) and glib-networking's `libgiognutls.dll` staged in `engine/lib/gio/modules`."
   **Proposed:** "**Rule:** Read `uxplay.log` in `%LOCALAPPDATA%\PresenterTools` first. An iPhone that locks used to drop the mirror after 15 seconds of silence; the receiver now never ends a session on its own (owner, 2026-11-21: "stay connected until i disconnect. that it is"), so check the device before calling a lock drop unfixable. Video that must keep playing with the phone dark is AirPlay video (YouTube), which needs `-hls`, a `LANGUAGE` in the engine environment (UxPlay #642) and glib-networking's `libgiognutls.dll` staged in `engine/lib/gio/modules`."
   **Evidence:** 9e242497, 10:49:53 agent guess "the AirPlay engine's own built-in timeout: if the phone goes silent for 15 seconds, the engine drops the connection"; 11:03:54 main reply on the 1.3.5 change (device test not in the session). The lock-drop claim in the line is the one the session disputes.
