# Presenter Tools receiver: how UxPlay is configured and shipped today, and the gap to HLS (YouTube) streaming

Local sources are read from disk on 2026-11-21 (working tree, uncommitted changes included). Line numbers are `file:line`. UxPlay is the vendored submodule, version 1.74 (`src/UxPlay/uxplay.cpp:78`).

## 1. Which arguments does Receiver.cs pass to uxplay, and is -hls or any video-streaming option passed or exposed?

### Takeaway
`BuildArguments` passes `-n <name> -nh -nohold -reset 0 -key <pem>`, then `-pin<4 digits> -reg <file>` or `-pw <pw>` by access mode, then `-fs` when ticked. No `-hls`, `-lang`, `-slang`, `-vs`, `-scrsv` or any other video-streaming option is passed, and no setting exposes one. The installed app's own log confirms the same command line.

### Cited Findings
- `BuildArguments` is `Receiver.cs:169-188`. Base list at `:171`: `-n settings.Name -nh -nohold -reset 0`. `:172` adds `-key %LOCALAPPDATA%\PresenterTools\uxplay.pem`. `:175-178` PIN mode adds `"-pin" + Pin` as one token and `-reg %LOCALAPPDATA%\PresenterTools\uxplay.register`. `:179-181` Password mode adds `-pw <password>` only when the password is non-empty. `:183-186` adds `-fs` when `FullScreen` is true. Nothing else. ([Receiver.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/Receiver.cs))
- Launch environment, `Receiver.cs:120-137`: `CreateNoWindow = true`, stdout/stderr redirected; `PATH` = engine folder first; `GST_PLUGIN_SYSTEM_PATH` = `engine\lib\gstreamer-1.0`; `GST_PLUGIN_PATH` = empty; `GST_PLUGIN_SCANNER` = `engine\libexec\gstreamer-1.0\gst-plugin-scanner.exe`; `GST_REGISTRY` = `%LOCALAPPDATA%\PresenterTools\gst-registry.bin`. No `GIO_MODULE_DIR`, no `LANGUAGE`/`LC_ALL`. ([Receiver.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/Receiver.cs))
- The argument list is joined with `|` and stored in `_launchedWith` (`Receiver.cs:128`) so a settings change restarts only when the arguments differ (`:101-107`). ([Receiver.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/Receiver.cs))
- Settings model: `ReceiverSettings(string Name, Access Access, string Pin, string Password, bool FullScreen)` at `AppSettings.cs:18`; `LoadReceiver` `:81-93` (name defaults to `Environment.MachineName`, invalid or missing PIN gets a generated one, `FullScreen` defaults false); `SaveReceiver` `:95-105` writes `Receiver.Name/Access/Pin/Password/FullScreen` to `settings.json`, PIN and password DPAPI-protected. ([AppSettings.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/AppSettings.cs))
- Settings UI: receiver name box `SettingsWindow.cs:21`, checkbox "Show mirrored screens full screen" `:27`; AirPlay tab built `:149-176` (name, Open/PIN/Password, PIN, Password, full screen; nothing else); `OnSave` `:207-246` validates PIN/password, saves `ReceiverSettings` `:229-235`, then calls `App.Instance.ApplySettings()` `:245`. ([SettingsWindow.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/SettingsWindow.cs))
- Installed app log, first line, 2026-11-21T12:09:11: `starting C:\Program Files\Presenter Tools\engine\uxplay.exe -n I9DEV -nh -nohold -reset 0 -key C:\Users\...\PresenterTools\uxplay.pem` (Open access, no `-fs`, no `-hls`). ([uxplay.log](file:///C:/Users/AlexanderKastil/AppData/Local/PresenterTools/uxplay.log))
- UxPlay option semantics (vendored 1.74): `-hls [v]` parsed at `uxplay.cpp:2117-2126`, sets `hls_support = true`, optional `v` = playbin version 2 or 3 (default 3); help text `:1027-1028` "Support HTTP Live Streaming (HLS), Youtube app video only". `-lang` `:2127-2132`, `-slang` `:2133-2138`. With `-hls`, language defaults are read from `LANGUAGE`, `LC_ALL`, ... at `:3357-3365` and passed via `raop_set_lang` `:3649-3651`. ([uxplay.cpp](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp))
- `-hls` also changes what the receiver advertises: `dnssd_set_airplay_features(dnssd, 0, hls_support)` and `(dnssd, 4, hls_support)` at `uxplay.cpp:2474-2476` (bit 4 commented "http live streaming (HLS) supported", `:2398`), and `raop_set_plist(raop, "hls", 1)` at `:3153`. ([uxplay.cpp](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp))
- `-reset n` (`uxplay.cpp:1806-1814`): resets n seconds after the client goes offline; `0` = never. `-nohold` (`:1952-1953`): a new client takes over the current one. ([uxplay.cpp](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp))
- UxPlay README: "Without the -hls option, using the icon for AirPlay video in apps such as the YouTube app will only send audio (in lossless ALAC format) without the accompanying video" (`README.md:271-277`); with `-hls`, "YouTube videos can be streamed directly from YouTube servers to UxPlay (without passing through the client) by clicking on the AirPlay icon in the YouTube app" (`README.md:1243-1246`); only the YouTube iOS app is supported, not the AirPlay icon in a browser (`README.md:66-70`). ([UxPlay README.md](file:///D:/git-projects/presenter-tools/src/UxPlay/README.md))
- Accepted client process names for m3u8 HLS: `char supported_hls_proc_names[] = "YouTube;"` (`lib/http_handlers.h:697`); a direct `http://` or `https://` Content-Location (e.g. Safari) is handed straight to the player (`:852-858`). ([http_handlers.h](file:///D:/git-projects/presenter-tools/src/UxPlay/lib/http_handlers.h))

### Inferences
- Today the YouTube app's AirPlay video button against this receiver gives audio only; only Screen Mirroring gives a picture.
- Because `RestartIfSettingsChanged` compares the argument list, any new argument (such as `-hls`) wired through `BuildArguments` would restart a running engine on Save with no extra code.

### Gaps
- None for this question.

## 2. Which GStreamer plugins and DLLs does stage-engine.sh stage, and is everything HLS needs present?

### Takeaway
Every GStreamer plugin HLS playback needs is already in the PLUGINS list and on disk, both in the repo's staged `engine/` and in the installed `C:\Program Files\Presenter Tools\engine`. The missing piece is the GIO TLS backend: glib-networking's `libgiognutls.dll` / `libgioopenssl.dll` under `lib/gio/modules` is not staged anywhere, so `souphttpsrc` cannot open `https://` URLs. Also, the staged engine predates the working-tree httpd timeout patch.

### Cited Findings
- PLUGINS list, `stage-engine.sh:12-14`: `coreelements app playback typefindfunctions autodetect videoconvertscale videoparsersbad libav d3d11 d3d12 audioconvert audioresample audioparsers volume wasapi wasapi2 directsound jpeg imagefreeze debugutilsbad hls adaptivedemux2 soup isomp4 mpegtsdemux id3demux videorate level rtp pango videofilter`. ([stage-engine.sh](file:///D:/git-projects/presenter-tools/src/PresenterTools.Setup/stage-engine.sh))
- Staging steps: `:25` copies `uxplay.exe`; `:26` copies `gst-plugin-scanner.exe`; `:27-29` copies each `libgst<p>.dll` to `lib/gstreamer-1.0`; `:32-35` one `ldd` pass over every `.exe`/`.dll` under `$OUT` (recursive `find`), copying only DLLs from `/ucrt64/bin/` to the engine root; `:37-42` repeats `ldd` over top-level `$OUT/*.dll` only until the count is stable; `:45-59` collects licenses per owning pacman package (`:46` maps `a/b.dll` to `$PREFIX/a/b.dll`, so a subfolder DLL is attributed correctly); `:62-73` writes `THIRD-PARTY.txt`. No line copies anything from `$PREFIX/lib/gio/modules`. ([stage-engine.sh](file:///D:/git-projects/presenter-tools/src/PresenterTools.Setup/stage-engine.sh))
- `stage-engine.sh:16` patches the submodule before building: `sed -i 's/int timeout_limit = 60;.*/int timeout_limit = 2147483647;/' "$UXPLAY/lib/httpd.c"`. The target is UxPlay's httpd dead-connection timer: `int timeout_limit = 60; //drop connection after 60 secs of silence` (`lib/httpd.c:377`), used at `:473-477` ("httpd closing dead connection ... after timeout_limit = %d seconds of inactivity"). On disk `httpd.c` still reads `60` (mtime 2026-10-11 18:39), `stage-engine.sh` mtime is 2026-11-21 12:13, `engine/uxplay.exe` and `src/UxPlay/build/uxplay.exe` are 11:57. ([stage-engine.sh](file:///D:/git-projects/presenter-tools/src/PresenterTools.Setup/stage-engine.sh); [httpd.c](file:///D:/git-projects/presenter-tools/src/UxPlay/lib/httpd.c))
- Staged on disk, `src/PresenterTools/engine/lib/gstreamer-1.0` (31 files): `libgstadaptivedemux2, app, audioconvert, audioparsers, audioresample, autodetect, coreelements, d3d11, d3d12, debugutilsbad, directsound, hls, id3demux, imagefreeze, isomp4, jpeg, level, libav, mpegtsdemux, pango, playback, rtp, soup, typefindfunctions, videoconvertscale, videofilter, videoparsersbad, videorate, volume, wasapi, wasapi2`. The installed `C:\Program Files\Presenter Tools\engine\lib\gstreamer-1.0` has the identical 31. Neither engine has a `lib/gio` folder. ([engine folder](file:///D:/git-projects/presenter-tools/src/PresenterTools/engine/))
- Engine root DLLs relevant to HLS/HTTPS that are present: `libsoup-3.0-0.dll`, `libgio-2.0-0.dll`, `libgnutls-30.dll`, `libssl-4-x64.dll`, `libcrypto-4-x64.dll`, `libnghttp2-14.dll`, `libpsl-5.dll`, `libsqlite3-0.dll`, `libgstadaptivedemux-1.0-0.dll`, `libgsturidownloader-1.0-0.dll`, `libgstmpegts-1.0-0.dll`, `libgsttag-1.0-0.dll`, `libgstpbutils-1.0-0.dll`, `libgstvideo-1.0-0.dll`, plus ffmpeg (`avcodec-63.dll` etc.). ([engine folder](file:///D:/git-projects/presenter-tools/src/PresenterTools/engine/))
- `engine/THIRD-PARTY.txt`: UxPlay commit `ec203121355220dd90278a369eeabb0b8ba4f14a`; GStreamer and plugins 1.28.9, glib2 2.90.1, libsoup3 3.8.1-1, gnutls 3.8.14, ffmpeg 9.1; no glib-networking package listed. ([THIRD-PARTY.txt](file:///D:/git-projects/presenter-tools/src/PresenterTools/engine/THIRD-PARTY.txt))
- MSYS2 `mingw-w64-ucrt-x86_64-glib-networking` 2.90.1-2 installs `/ucrt64/lib/gio/modules/libgiognutls.dll`, `libgioopenssl.dll`, `libgiolibproxy.dll`, `libgiognomeproxy.dll`; depends on glib2, gnutls, openssl, libproxy, gsettings-desktop-schemas. ([MSYS2 glib-networking](https://packages.msys2.org/packages/mingw-w64-ucrt-x86_64-glib-networking))
- MSYS2 `mingw-w64-ucrt-x86_64-libsoup3` 3.8.1-1 lists `glib-networking` as a runtime dependency. ([MSYS2 libsoup3](https://packages.msys2.org/packages/mingw-w64-ucrt-x86_64-libsoup3))
- `souphttpsrc` on Win32 fails with "TLS/SSL support not available" unless the GIO TLS module (`libgiognutls.dll` or an OpenSSL alternative) is in the GIO module directory. ([GNOME Bugzilla 794425](https://bugzilla.gnome.org/show_bug.cgi?id=794425); [cerbero issue 190](https://gitlab.freedesktop.org/gstreamer/cerbero/issues/190); [gstreamer-devel 2020-01](https://lists.freedesktop.org/archives/gstreamer-devel/2020-January/073852.html)) (from search-result summaries, pages not fetched)
- GIO checks the `GIO_MODULE_DIR` environment variable first, else the built-in path; on Windows the module directory is built at run time from the GIO DLL's installation location (`lib/gio/modules`). ([GNOME commits 2015-10](https://mail.gnome.org/archives/commits-list/2015-October/msg05803.html); [GNOME commits 2020-02](https://mail.gnome.org/archives/commits-list/2020-February/msg14924.html)) (from search-result summaries)
- How UxPlay plays YouTube HLS: it gets the master playlist URL from the iPhone (`mlhls://localhost/.../master.m3u8`), fetches the master and media playlists from the iPhone over the reverse HTTP channel ("FCUP Request", `lib/http_handlers.h:393-396, 686, 890`), rewrites them to `http://localhost:<port>` (`lib/airplay_video.c:79-99, 1308-1320`) and serves them from its own httpd; playbin then pulls the media "directly from YouTube servers" (`README.md:1243-1246`). ([http_handlers.h](file:///D:/git-projects/presenter-tools/src/UxPlay/lib/http_handlers.h); [airplay_video.c](file:///D:/git-projects/presenter-tools/src/UxPlay/lib/airplay_video.c))
- CI MSYS2 package list (`.github/workflows/release.yml:41-58`): git, gcc, cmake, ninja, pkgconf, openssl, libplist, gstreamer, gst-plugins-base, gst-plugins-good, gst-plugins-bad, gst-libav. No explicit glib-networking. ([release.yml](file:///D:/git-projects/presenter-tools/.github/workflows/release.yml))
- MSYS2 is not at the wixproj default `C:\msys64` on this PC (`PresenterTools.Setup.wixproj:8`); `C:\msys64`, `D:\msys64`, `C:\tools\msys64` do not exist. ([PresenterTools.Setup.wixproj](file:///D:/git-projects/presenter-tools/src/PresenterTools.Setup/PresenterTools.Setup.wixproj))

### Inferences
- The localhost playlists are plain `http://`, but the segment URLs inside them point at YouTube's CDN, which serves HTTPS; with no GIO TLS module, playbin would fail on the first segment.
- Any MSYS2 that built this engine has libsoup3, so glib-networking is already installed there (`/ucrt64/lib/gio/modules/libgiognutls.dll`); the script just never copies it.
- Because `libgio-2.0-0.dll` sits in the engine root (not in a `bin` folder), GIO's run-time default would be `engine\lib\gio\modules`. Copying the module there, or setting `GIO_MODULE_DIR` in `Receiver.Launch` beside the `GST_*` variables, should both work.
- If the module is copied before the `ldd` pass at `stage-engine.sh:32`, its dependencies are picked up, because that pass uses a recursive `find`. The repeat loop at `:37-42` only walks top-level DLLs.
- `subparse` (WebVTT subtitle parsing) is not in PLUGINS. It is only relevant if `-slang` subtitles are used. Unverified.
- Re-staging the engine is needed anyway: the engine on disk was built before the httpd timeout patch existed, and running `stage-engine.sh` edits the submodule's `lib/httpd.c` in place.

### Gaps
- Whether glib-networking's GnuTLS backend on Windows trusts the Windows certificate store, or needs a CA bundle file, for YouTube's certificates. Not confirmed from a primary source.
- Whether GStreamer 1.28.9's playbin3 on Windows plays YouTube's HLS renditions (codec and container) with only the staged plugins. Needs a live test; no `gst-inspect-1.0` is staged and MSYS2 is not on this PC.

## 3. How does the app show the mirrored video, and would an HLS playback window be handled the same way?

### Takeaway
The picture is UxPlay's own top-level GStreamer window. Presenter Tools embeds nothing: it starts uxplay.exe with no console, then finds that process's visible windows by PID to retitle them and to locate the picture for scripts and MCP. An HLS playbin window is created inside the same uxplay.exe process, so the same by-PID lookup would find it.

### Cited Findings
- `Receiver.cs:124` `CreateNoWindow = true`. No `-vs` is passed, so UxPlay uses its default `videosink = "autovideosink"` (`uxplay.cpp:110`). ([Receiver.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/Receiver.cs); [uxplay.cpp](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp))
- Retitle: `Receiver.OnOutput` (`:233-255`) matches `connection request from (?<name>.+) \((?<model>[^)]*)\) with deviceID` (`:343`), sets `ClientName`/`ClientModel`/`LastClient` and calls `RetitleWindow` (`:257-271`) → `MirrorTitle.ApplyAsync`. ([Receiver.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/Receiver.cs))
- `MirrorTitle.ApplyAsync` (`MirrorTitle.cs:31-60`) polls every 500 ms for up to 60 s and sets the title on every visible top-level window owned by the PID until 3 checks in a row are stable; `FindWindows` (`:62-75`) uses `EnumWindows` + `GetWindowThreadProcessId` + `IsWindowVisible`. ([MirrorTitle.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/MirrorTitle.cs))
- UxPlay logs that line for every client connection request in `report_client_request` (`uxplay.cpp:2673-2674`). ([uxplay.cpp](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp))
- `Mirror.Find(receiver)` (`Mirror.cs:23-24`) needs `EngineProcessId`, `ClientModel` and a window from `MirrorTitle.FindWindows(pid)` with a non-empty client rect (`:30-37`); it feeds `ScriptCommand` and `McpServer` (`App.xaml.cs:65, 67`). ([Mirror.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/Mirror.cs); [App.xaml.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/App.xaml.cs))
- HLS renderer: `video_renderer.c:335-366` builds `playbin3` (`"hls-playbin3"`) or `playbin` (`"hls-playbin2"`); a custom video-sink is set only when not using autovideosink (`:352-361`); flags DOWNLOAD and BUFFERING; volume set; URI applied at `:539`. Log line on start: "Will use GStreamer playbin version %u to play HLS streamed video" (`:349`). ([video_renderer.c](file:///D:/git-projects/presenter-tools/src/UxPlay/renderers/video_renderer.c))
- Full screen on Windows: `uxplay.cpp:3487-3501` adds `fullscreen=TRUE` only when the videosink is named `d3d11videosink` or `d3d12videosink` (via `-vs`); otherwise `-fs` goes through `set_fullscreen(renderer->gst_window, ...)` (`video_renderer.c:580-581, 686-688`), which the code comments tie to X11 windows (`:561, 686`). ([uxplay.cpp](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp); [video_renderer.c](file:///D:/git-projects/presenter-tools/src/UxPlay/renderers/video_renderer.c))
- Keep-awake: `Receiver.UpdateKeepAwake` (`:204-210`) holds `ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED` while the state is Starting or Running, cleared on Stop/Dispose (`:324`). This is the PC side only. ([Receiver.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/Receiver.cs); [NativeMethods.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/NativeMethods.cs))

### Inferences
- An HLS session still begins with a client connection request, so retitling and `Mirror.Find` should work unchanged for the playbin window, because both key on the PID.
- With the default autovideosink on Windows, `-fs` may not make the HLS window full screen. Unverified; it needs a live test.

### Gaps
- Whether UxPlay closes and recreates the window when switching between mirror mode and HLS (`RESET_TYPE_RTP_TO_HLS_TEARDOWN`, `uxplay.cpp:2542`). That would restart the 60 s retitle poll only on a new "connection request" line. Not tested.

## 4. What do readme.md and docs/*.md say about the receiver, screen lock, YouTube or video streaming?

### Takeaway
The docs describe screen mirroring only. They say nothing about the phone's screen lock, YouTube, AirPlay video streaming or HLS. The only "lock screen" is the alt text of the hero image.

### Cited Findings
- `readme.md:3` "receive AirPlay screen mirroring on Windows 10/11"; `:10` "Click **AirPlay** to receive screen mirroring"; `:26` "Receives AirPlay screen mirroring from devices on your local network"; `:34` UxPlay licensed separately under GPL-3.0. ([readme.md](file:///D:/git-projects/presenter-tools/readme.md))
- `docs/airplay-receiver.md:11` "lets devices on your local network mirror their screen ... restarts it if it stops"; `:13` image alt "An iPhone lock screen mirrored into the Presenter Tools receiver window"; `:34` restarts on Settings save; `:52-54` full screen applies when the receiver starts; `:75-80` engine exit → restart after 3 seconds, log rewritten each start, engine stops when the app exits; `:82-84` firewall rules for `uxplay.exe` on TCP and UDP, local subnet only. ([airplay-receiver.md](file:///D:/git-projects/presenter-tools/docs/airplay-receiver.md))
- `docs/settings.md:16, 34-44` AirPlay tab: receiver name, access, PIN, password, full screen. `docs/tray-icon.md:11, 27-31` start/stop receiver from the tray. `docs/start-with-windows.md:11` the receiver does not start on its own. ([settings.md](file:///D:/git-projects/presenter-tools/docs/settings.md); [tray-icon.md](file:///D:/git-projects/presenter-tools/docs/tray-icon.md); [start-with-windows.md](file:///D:/git-projects/presenter-tools/docs/start-with-windows.md))

### Inferences
- Adding HLS changes what a documented feature does. Under the repo's CLAUDE.md that change is reported to the owner rather than written into `docs/airplay-receiver.md` or `docs/settings.md`.

### Gaps
- None.

## 5. Which code paths restart or stop the engine as of now?

### Takeaway
The engine restarts in three cases: it exits unexpectedly (after 3 s), Settings are saved with different arguments, or the PC's IPv4 addresses change completely (after 5 s). It stops on the Stop buttons, on app exit, and through the kill-on-close job. Nothing in the app reacts to the client dropping a session. In today's log the iPhone stopped sending feedback and the mirror session ended while uxplay.exe kept running.

### Cited Findings
- `Start` `Receiver.cs:78-85` (`_wanted = true`, launches when no process); `Stop` `:87-93` (`_wanted = false`, stops restart timer, `Kill`, state Stopped); `Restart` `:95-99` = Stop + Start; `Kill` `:290-311` kills the process tree and waits 3 s. ([Receiver.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/Receiver.cs))
- User callers: `StatusWindow.xaml.cs:139/143`, `ToolbarWindow.xaml.cs:434/439`, `TrayIcon.cs:94/99` (Start/Stop). ([StatusWindow.xaml.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/StatusWindow.xaml.cs); [ToolbarWindow.xaml.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/ToolbarWindow.xaml.cs); [TrayIcon.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/TrayIcon.cs))
- Settings: `SettingsWindow.cs:245` → `App.ApplySettings` (`App.xaml.cs:85-93`) → `RestartIfSettingsChanged` (`Receiver.cs:101-107`) when the receiver is not Stopped, restarting only if the joined argument list differs from `_launchedWith`. ([App.xaml.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/App.xaml.cs))
- Unexpected exit: `Process.Exited` (`Receiver.cs:150`) → `OnExited` (`:273-288`) logs the exit code; if `_wanted`, state Failed "The AirPlay engine stopped (exit code N). Restarting..." and the 3 s restart timer (`:21, 38-46`) calls `Launch`. ([Receiver.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/Receiver.cs))
- Network: `NetworkChange.NetworkAddressChanged` (`:57`) → `OnNetworkChanged` (`:190-195`) debounces 5 s (`:22, 48-56`) → `Restart()` only if the engine runs and the old and new signatures share no IPv4 address (`SharesAddress` `:197-202`; `NetworkSignature` `:212-223` counts interfaces that are up, non-loopback, with a gateway, excluding names containing Hyper-V, Virtual or WSL). ([Receiver.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/Receiver.cs))
- App exit: `App.OnExit` → `_receiver.Dispose()` (`App.xaml.cs:100`) → `Receiver.Dispose` (`:321-335`) clears keep-awake, unhooks the network event, kills the engine. `KillOnCloseJob` (`NativeMethods.cs:73-100`, JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE) ends uxplay.exe even if the app crashes; the process is assigned at `Receiver.cs:154`. ([NativeMethods.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/NativeMethods.cs))
- Today's disconnect, `uxplay.log:14-40`: `connection request from ProPhone (iPhone17,1)`, `raop_rtp_mirror starting mirroring`, then 17 lines `*** ERROR: 3 seconds since last client feedback request (expected every two seconds); client may be offline` (some 4 s), then `raop_rtp_mirror->running is no longer true` and `Connection closed on socket 4108`. No engine exit and no restart are logged. ([uxplay.log](file:///C:/Users/AlexanderKastil/AppData/Local/PresenterTools/uxplay.log))

### Inferences
- With `-reset 0` UxPlay itself never resets for missed feedback. The session in the log ended from the phone's side (the mirror stream stopped), not from a receiver timeout or an app restart.
- A network-triggered or settings-triggered restart would also cut an HLS session, because both kill uxplay.exe.

### Gaps
- Why the phone ended the session (screen lock or something else) cannot be read from this log alone; the log has no timestamps per line.

## 6. Concretely, what would change to enable HLS?

### Takeaway
Five changes: add `-hls` to `BuildArguments`, optionally behind a setting; stage glib-networking's GIO TLS module (or point `GIO_MODULE_DIR` at it); re-stage the engine; optionally list glib-networking in CI; and report the doc change. No WiX change is needed, because the installer already harvests the whole engine folder.

### Cited Findings
- Argument: `BuildArguments` (`Receiver.cs:169-188`) has no `-hls`; UxPlay accepts `-hls` or `-hls 2`/`-hls 3` (`uxplay.cpp:2117-2126`), with optional `-lang`/`-slang` (`:2127-2138`). ([Receiver.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/Receiver.cs); [uxplay.cpp](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp))
- Setting (if exposed): a new field on `ReceiverSettings` (`AppSettings.cs:18`), read and written in `LoadReceiver`/`SaveReceiver` (`:81-105`), a checkbox on the AirPlay tab (`SettingsWindow.cs:149-176`), passed in `OnSave` (`:229-235`). `RestartIfSettingsChanged` then restarts on toggle with no further code (`Receiver.cs:101-107`). ([AppSettings.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/AppSettings.cs); [SettingsWindow.cs](file:///D:/git-projects/presenter-tools/src/PresenterTools/SettingsWindow.cs))
- Staging: copy `$PREFIX/lib/gio/modules/libgiognutls.dll` (or `libgioopenssl.dll`) to `$OUT/lib/gio/modules/` before the `ldd` pass at `stage-engine.sh:32`; license attribution at `:45-47` already maps subfolder DLLs to their package. Alternative or addition: `info.Environment["GIO_MODULE_DIR"] = engine\lib\gio\modules` beside `Receiver.cs:133-137`. ([stage-engine.sh](file:///D:/git-projects/presenter-tools/src/PresenterTools.Setup/stage-engine.sh); [MSYS2 glib-networking](https://packages.msys2.org/packages/mingw-w64-ucrt-x86_64-glib-networking); [GNOME commits 2015-10](https://mail.gnome.org/archives/commits-list/2015-October/msg05803.html))
- CI: `release.yml:46-58` could list `mingw-w64-ucrt-x86_64-glib-networking` explicitly; today it arrives only as a libsoup3 dependency. ([release.yml](file:///D:/git-projects/presenter-tools/.github/workflows/release.yml); [MSYS2 libsoup3](https://packages.msys2.org/packages/mingw-w64-ucrt-x86_64-libsoup3))
- Installer: `PresenterTools.csproj:37-39` `<Content Include="engine\**" CopyToOutputDirectory/CopyToPublishDirectory="PreserveNewest">` and `Package.wxs:21` `<Files Include="$(PublishDir)**">` ship any new `engine\lib\gio\modules` file automatically; `wixproj:23-30` runs `stage-engine.sh` into `..\PresenterTools\engine` before publish. ([PresenterTools.csproj](file:///D:/git-projects/presenter-tools/src/PresenterTools/PresenterTools.csproj); [Package.wxs](file:///D:/git-projects/presenter-tools/src/PresenterTools.Setup/Package.wxs); [PresenterTools.Setup.wixproj](file:///D:/git-projects/presenter-tools/src/PresenterTools.Setup/PresenterTools.Setup.wixproj))
- Firewall: existing inbound exceptions on `[INSTALLFOLDER]engine\uxplay.exe`, TCP and UDP, `Scope="localSubnet"` (`Package.wxs:28-31`). ([Package.wxs](file:///D:/git-projects/presenter-tools/src/PresenterTools.Setup/Package.wxs))
- Version: `PresenterTools.csproj:20` and `wixproj:9` are both `1.3.7`. ([PresenterTools.csproj](file:///D:/git-projects/presenter-tools/src/PresenterTools/PresenterTools.csproj))
- Check after the change: the log should show `Will use GStreamer playbin version 3 to play HLS streamed video` (`video_renderer.c:349`). The failure to watch for is `Unsupported HLS streaming source` (`uxplay.cpp:2659`) or a souphttpsrc "TLS/SSL support not available" error. ([video_renderer.c](file:///D:/git-projects/presenter-tools/src/UxPlay/renderers/video_renderer.c); [GNOME Bugzilla 794425](https://bugzilla.gnome.org/show_bug.cgi?id=794425))

### Inferences
- No new firewall rule should be needed. The iPhone's HLS control and the reverse FCUP channel use uxplay's existing AirPlay sockets, playbin reaches uxplay's playlist server over loopback, and the segment downloads are outbound, which the inbound-only rules do not block.
- The plugin list needs no change for the main path. The only plugin-level open item is `subparse` for subtitles.
- The owner's goal (playback that survives the iPhone screen turning off) relies on HLS mode, where the receiver pulls media itself instead of the phone encoding its screen. Whether iOS keeps the YouTube AirPlay session alive with the screen locked is outside this repo's code and is covered by the other researchers.

### Gaps
- No live HLS test was run (read-only brief; the owner's app and uxplay were not touched).
- Whether TLS certificate validation succeeds out of the box with the GnuTLS GIO backend on Windows.
