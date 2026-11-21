# UxPlay AirPlay video streaming (HLS / URL handoff) beyond screen mirroring, Windows emphasis, as of November 2026

Local paths below are relative to `D:/git-projects/presenter-tools/`. Sources marked "(search snippet)" were seen only in a search result summary, the page itself was not fetched.

## 1. Which version added -hls, and what the related options do now

### Takeaway
HLS (AirPlay video URL handoff) arrived in UxPlay 1.71 (2024-12-13), was improved with scrub in 1.72 (2025-05-07), got `-lang` in 1.73 (2026-01-25) and a reworked `-lang`/`-slang` in 1.74 (experimental, master). The newest tagged release is 1.73.7 (Sep 4, 2026); 1.74 lives only on master. The vendored copy is master at 1.74, commit `ec203121` of 2026-10-11, and it has `-hls [2|3]`, `-lang`, `-slang`, `-custom`, `-rpi`, `-reset`, `-nohold`, `-nofreeze`, `-vsync`, `-async`, `-ca`; `-scrsv` exists but exits with an error on Windows.

### Cited Findings
- Changelog: "1.71 2024-12-13 Add support for HTTP Live Streaming (HLS), initially only for YouTube movies. Fix issue with NTP timeout on Windows." [README.txt:2366](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- Changelog: "1.72 2025-05-07. Improved HLS Live Streaming (YouTube) support, including "scrub"." [README.txt:2358](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt); same wording in the 1.72.1 release notes. [Releases](https://github.com/FDH2/UxPlay/releases)
- Changelog: 1.73 2026-01-25 added `-lang fr:es:en` for YouTube HLS language choice, `-scrsv`, `-pw`, `-vrtp`/`-artp`, `-mp4` ("Mirror and Audio mode, not HLS"). [README.txt:2333-2343](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt); [Releases](https://github.com/FDH2/UxPlay/releases)
- Changelog: 1.74 2026-09-14 "Optional minimal internal mDNSResponder ... Reworked language selection for HLS video ... rebuilt NTP subsystem." README title line says "UxPlay 1.74 (Experimental)", NEW entry dated June 2026. [README.txt:1-35, 2321](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt); [GitHub README](https://github.com/FDH2/UxPlay/blob/master/README.md)
- Latest tagged release is UxPlay 1.73.7 (Sep 4, 2026): fixes a stack buffer overflow and NULL dereference and "adjusts to a TEARDOWN behavior change in iOS 27". 1.73.2 (Feb 11, 2026) fixed segfaults in "transition from mirror-mode to HLS streaming video; connection loss timeout". 1.73.1 was withdrawn. [Releases](https://github.com/FDH2/UxPlay/releases)
- 1.69 (2024-08-09) added `-nofreeze` and reworked `-nohold` "in anticipation of future HLS video support"; 1.70 fixed "issue with GStreamer >= 1.24 when client sleeps, then wakes". [README.txt:2369-2376](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- Vendored version string: `#define VERSION "1.74"`. [uxplay.cpp:78](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp). Vendored commit `ec203121355220dd90278a369eeabb0b8ba4f14a`, 2026-10-11, recorded in `src/PresenterTools/engine/THIRD-PARTY.txt`.
- `-hls [v]`: sets `hls_support`; optional v = 2 or 3 picks GStreamer `playbin` (v2) or `playbin3` (default 3). [uxplay.cpp:2117-2126](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp); playbin creation [video_renderer.c:334-349](file:///D:/git-projects/presenter-tools/src/UxPlay/renderers/video_renderer.c); doc "Playbin v3 is the recommended player, but if some videos fail to play, you can try with version 2." [README.txt:1309-1315](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- `-lang [list]` / `-slang [list]`: ranked audio and subtitle language preferences (`fr:en-US:en`); without `-lang`, taken from `$LANGUAGE`, `$LC_ALL`, `$LC_MESSAGES`, `$LANG`; bare `-lang` clears. [uxplay.cpp:2127-2138](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp); [README.txt:1317-1331](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- `-custom s` / `-rpi n`: restrict HLS resolutions per codec (AVC, HEVC, VP9, AV1); default cap 2160p60. Help text "-custom s Restrict HLS resolutions by codec (useful on low-power hosts)". [uxplay.cpp:1535, 1578-1606, 1031-1034](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp)
- `-scrsv n` (0 off, 1 during video, 2 always): D-Bus only; on a non-DBUS build (Windows) the parser prints "option "-scrsv" is currently only implemented for Linux/*BSD systems with D-Bus service" and exits. [uxplay.cpp:1627-1639](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp)
- `-reset n`: reset the connection after n consecutive missed once-per-second client feedback requests; default 15 s (`MISSED_FEEDBACK_LIMIT 15`), 0 = never. [uxplay.cpp:86, 1806-1814, 1094](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp); watchdog logs "client may be offline" after 2 missed, resets past the limit [uxplay.cpp:577-595](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp); doc [README.txt:1632-1637](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- `-nofreeze`: close the video window after a reset due to client going offline (default leaves it open for smoother reconnection). [uxplay.cpp:2141](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp); [README.txt:1639-1641](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- `-nohold`: drop the current connection when a new client connects. [uxplay.cpp:1952](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp); [README.txt:1650-1652](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- `-vsync [x|no]`: mirror mode, timestamp A/V sync (now default) with optional audio delay in ms. `-async [x|no]`: audio-only (ALAC) mode, sync server audio to client video; default off. [uxplay.cpp:1607-1658](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp); [README.txt:1404-1432](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- `-ca [fn]`: audio-only mode cover art, rendered inside UxPlay (no fn) or written to file. [uxplay.cpp:1890-1903](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp); [README.txt:1611-1628](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- `-vs 0`: no video display; in mirror mode the client still mirrors at 1 frame/s; audio is AAC in mirror mode, ALAC in audio-only mode. `-as 0` suppresses audio. `-al x` audio latency reported to the client, "seems non-functional". [README.txt:1527-1534, 1601-1609](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- `-nc`: keep the window open on "Stop Mirroring" (default on macOS). [README.txt:1643-1648](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- httpd idle cutoff: `int timeout_limit = 60; //drop connection after 60 secs of silence`. [lib/httpd.c:377, 473-476](file:///D:/git-projects/presenter-tools/src/UxPlay/lib/httpd.c). This repo's build script rewrites it to `2147483647` before compiling. [stage-engine.sh:16](file:///D:/git-projects/presenter-tools/src/PresenterTools.Setup/stage-engine.sh)
- This repo launches uxplay.exe with `-n <name> -nh -nohold -reset 0 -key ...` plus optional `-pin`/`-reg`, `-pw`, `-fs`; no `-hls`, no `-lang`. [Receiver.cs:169-187](file:///D:/git-projects/presenter-tools/src/PresenterTools/Receiver.cs)

### Inferences
- Because Receiver.cs never passes `-hls`, tapping AirPlay in the YouTube app against Presenter Tools today yields audio only (README.txt:305-311, see section 2).
- `-scrsv` cannot be used on Windows; screen-saver or display-sleep inhibition on the Windows side must come from the host app.
- `-reset 0` plus the httpd patch already remove both UxPlay-side silence cutoffs (feedback watchdog and 60 s httpd idle), so a disconnect with those settings comes from the client side or the network, not a UxPlay timer.

### Gaps
- No release notes or issues found that state 1.74 will become a tagged release, or when.
- Master after 2026-10-11 has merged HLS PRs (see section 3); whether the vendored commit includes PRs #572, #581, #583, #588-#591 was not checked commit by commit.

## 2. Which iOS apps work with -hls, why FairPlay streams fail, and lock behaviour

### Takeaway
Official docs still say only the YouTube iOS app (m3u8 via FCUP) is supported; the vendored 1.74 master also passes plain `http(s)://` Content-Location URLs (Safari web video, Vimeo) straight to playbin, and open issues show Safari and Vimeo playing on master. Apple TV app and other FairPlay Streaming content cannot be decrypted. With URL handoff the receiver fetches media from the content servers itself, so the phone is only a remote; whether YouTube keeps the session alive with the phone locked is reported both ways and depends on the iOS app, not UxPlay.

### Cited Findings
- "Only streaming from the YouTube iOS app (in "m3u8" protocol) is currently supported: (streaming using the AirPlay icon in a browser window is not yet supported)." [README.txt:92-97](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt); same sentence on the [GitHub README](https://github.com/FDH2/UxPlay/blob/master/README.md)
- "With the new "-hls" option, UxPlay now also supports non-Mirror AirPlay video streaming (where the client controls a web server on the AirPlay server that directly receives HLS content ...). This currently only supports streaming of YouTube videos. Without the -hls option, using the icon for AirPlay video in apps such as the YouTube app will only send audio (in lossless ALAC format) without the accompanying video." [README.txt:305-311](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- "-hls ... YouTube videos can be streamed directly from YouTube servers to UxPlay (without passing through the client)". [README.txt:1309-1312](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- Vendored play handler: `supported_hls_proc_names[] = "YouTube;"`; a `/master.m3u8` location from another app logs "Unsupported m3u8 HLS streaming format: clientProcName %s not found". [lib/http_handlers.h:697, 839-866](file:///D:/git-projects/presenter-tools/src/UxPlay/lib/http_handlers.h)
- Vendored play handler: "we now also support playing video from direct Content-Location sources (such as Safari on iOS/macOS via airplay button)"; any `http://` or `https://` location is handed to the player. [lib/http_handlers.h:852-858](file:///D:/git-projects/presenter-tools/src/UxPlay/lib/http_handlers.h)
- YouTube path: master and media playlists are requested from the client by "FCUP Request" on the reverse HTTP channel, then served to playbin from a `http://localhost:` prefix. [lib/http_handlers.h:393-396, 686-690, 885-890](file:///D:/git-projects/presenter-tools/src/UxPlay/lib/http_handlers.h); [lib/airplay_video.c:79, 245](file:///D:/git-projects/presenter-tools/src/UxPlay/lib/airplay_video.c)
- Issue #578 (open, Sep 23, 2026): "Apps that hand over a plain `https://` URL instead, like Vimeo, Safari and most others" have their master playlist fetched by GStreamer itself, bypassing the HLS filter; a Vimeo test on a Pi 5 picked 2160p H.264 and stuttered. Maintainer fduncanh: "that sounds great! Please do this!" [Issue #578](https://github.com/FDH2/UxPlay/issues/578)
- Issue #601 (open, Oct 13, 2026): YouTube web manifests from Safari play an AI-dubbed audio language and `-lang` is ignored; PR #602 targets it. Issue #629 (open, Oct 30, 2026): `playlistInsert` unimplemented, VK Video iOS app cannot switch videos. [Issues ?q=hls](https://github.com/FDH2/UxPlay/issues?q=hls)
- "Note that Apple video-DRM (as found in "Apple TV app" content on the client) cannot be decrypted by UxPlay, and the Apple TV app cannot be watched using UxPlay's AirPlay Mirror mode (only the unprotected audio will be streamed, in AAC format)." [README.txt:299-302](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt); [GitHub README](https://github.com/FDH2/UxPlay/blob/master/README.md)
- Vendored `/server-info` advertises features `0x27F`, whose bit 2 is commented "video protected with FairPlay DRM", but `POST fp-setup2` (FairPlay variant) is answered `421 Misdirected Request` with "only FairPlay version 0x03 is implemented". [lib/http_handlers.h:60-71, 224-236](file:///D:/git-projects/presenter-tools/src/UxPlay/lib/http_handlers.h)
- FairPlay content can go only through AirPlay streaming, not mirroring, and both devices need FairPlay support (search snippet). [DoveRunner](https://support.doverunner.com/hc/en-us/articles/47901621920025-I-can-t-play-FairPlay-content-with-AirPlay); Apple TV key requests for FPS content over AirPlay (search snippet) [Apple Developer Forums 27405](https://developer.apple.com/forums/thread/27405)
- Disney+ AirPlay blocked or erroring is the app developer's choice per forum replies (search snippet, dated). [Apple Community](https://discussions.apple.com/thread/250867785?page=2)
- Lock, YouTube app: users report YouTube AirPlay stopping when the iPhone locks; an Apple Community moderator says lock should not stop it. [Apple Community 253561126](https://discussions.apple.com/thread/253561126) (search snippet); a MacRumors user on iOS 14 says locking stops it to some receivers while an Apple TV on tvOS 14 keeps playing. [MacRumors](https://forums.macrumors.com/threads/lock-screen-interrupts-airplay-from-youtube-ios-app-to-apple-tv.2256640) (search snippet)
- Lock, developer side: AirPlay video pausing when an app backgrounds or the device locks is a known app-side problem; Apple's HIG says not to stop playback on background or lock (search snippets). [Apple Developer Forums 129775](https://developer.apple.com/forums/thread/129775); [Apple HIG AirPlay](https://developer-rno.apple.com/design/human-interface-guidelines/technologies/airplay/introduction)
- Issue #542 (closed Aug 1, 2026, UxPlay 1.74 on Debian 12): reporter says during YouTube AirPlay the iPhone stopped sending `/feedback` and only polled `/playback-info`, so the default `-reset 15` dropped a working session. Maintainer: "you can disable the uxplay feedback check with uxplay -reset 0". Reporter closed it: "It seems like the new update for the iOS Youtube app fixed this!" [Issue #542](https://github.com/FDH2/UxPlay/issues/542)
- Mirroring and lock: issue #3 (2021) reports the mirror connection dropping about three minutes after locking the iPhone, followed by TEARDOWN; no maintainer fix recorded. [Issue #3](https://github.com/FDH2/UxPlay/issues/3)

### Inferences
- For the owner's goal (keep watching with the iPhone screen off), the YouTube AirPlay button with `-hls` is the only UxPlay path where the stream does not depend on the phone encoding its screen: the PC pulls segments from YouTube. Screen mirroring has no such path; iOS ends it on lock.
- Safari and Vimeo plain-URL handoff works on the vendored master by code (http_handlers.h:852), even though the README still says browsers are unsupported; treat it as working but unfiltered (full resolution) and undocumented.
- Netflix, Disney+, Apple TV app, Amazon: expect failure or audio only, because their HLS is FairPlay Streaming encrypted and UxPlay answers the FPS setup with 421. No UxPlay source names Netflix, Disney+ or Amazon specifically.
- Photos app video: no source found; it is local media, not a URL, so the URL-handoff path likely does not apply.

### Gaps
- No primary Apple statement fetched on whether AirPlay video handoff continues with the device locked (the Apple media playback doc returned no body).
- No UxPlay issue or doc tests YouTube `-hls` with the phone locked; behaviour on current iOS (26/27) is unverified.
- No source on Photos, Netflix, Disney+ or Amazon against UxPlay specifically.

## 3. GStreamer plugins and Windows runtime pieces for HLS, and known Windows HLS issues

### Takeaway
HLS uses `playbin3` (playback plugin) with `hlsdemux2` (adaptivedemux2), `souphttpsrc` (soup, libsoup3), demuxers (isomp4, mpegtsdemux), parsers and decoders (videoparsersbad, audioparsers, libav, d3d11/d3d12). HTTPS needs a GIO TLS module from glib-networking plus CA certificates; on Windows a missing module gives "TLS/SSL support not available; install glib-networking". This repo's staged engine has the HLS plugins and libsoup but no `lib/gio/modules`. No Windows-specific HLS issue was found on UxPlay's tracker; the open HLS issues are platform-neutral crashes and buffering.

### Cited Findings
- Windows runtime per README: install `mingw-w64-ucrt-x86_64-gst-libav`, `-gst-plugins-good`, `-gst-plugins-bad` (plus gstreamer and gst-plugins-base for the build). [README.txt:1110-1112, 1146-1153](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- Windows videosink: README recommends `-vs d3d12videosink` (Direct3D options). [README.txt:1212-1217](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- HLS player elements: `gst_element_factory_make("playbin3", "hls-playbin3")` or `"playbin"`; sets `GST_PLAY_FLAG_BUFFERING`, video-sink and volume. [video_renderer.c:334-367](file:///D:/git-projects/presenter-tools/src/UxPlay/renderers/video_renderer.c)
- This repo stages these plugins: coreelements app playback typefindfunctions autodetect videoconvertscale videoparsersbad libav d3d11 d3d12 audioconvert audioresample audioparsers volume wasapi wasapi2 directsound jpeg imagefreeze debugutilsbad hls adaptivedemux2 soup isomp4 mpegtsdemux id3demux videorate level rtp pango videofilter. [stage-engine.sh:12-14](file:///D:/git-projects/presenter-tools/src/PresenterTools.Setup/stage-engine.sh). The staged folder holds 31 plugin DLLs including libgsthls, libgstadaptivedemux2, libgstsoup, libgstplayback, and root DLLs libsoup-3.0-0, libgio-2.0-0, libgnutls-30, libssl-4-x64, libcrypto-4-x64, libnghttp2-14, libpsl-5; it has no `lib/gio/modules` folder and no `libgiognutls.dll`/`libgioopenssl.dll` (directory listing of `src/PresenterTools/engine`).
- Staged versions: gstreamer and plugins 1.28.9, glib2 2.90.1, libsoup3 3.8.1 (MSYS2 UCRT64). [engine/THIRD-PARTY.txt](file:///D:/git-projects/presenter-tools/src/PresenterTools/engine/THIRD-PARTY.txt)
- DLL staging is by `ldd` closure only. [stage-engine.sh:31-42](file:///D:/git-projects/presenter-tools/src/PresenterTools.Setup/stage-engine.sh)
- Windows souphttpsrc HTTPS failure: log "TLS/SSL support not available; install glib-networking (6)". Sebastian Droege: you need "libgiognutls.dll (or an alternative around OpenSSL or SChannel)" in the GIO module directory; the directory can be set with `GIO_MODULE_DIR`. After loading a module the next error was "Unacceptable TLS certificate (6)", fixed by providing `ca-certificates.crt` under `etc\ssl\certs`; GnuTLS/OpenSSL have no built-in CA fallback on Windows. [GNOME Bugzilla 794425](https://bugzilla.gnome.org/show_bug.cgi?id=794425) (migrated to gst-plugins-good #451)
- A 2020 gstreamer-devel thread reports the same error on Windows even with glib-networking copied in (search snippet). [gstreamer-devel 2020-01](https://lists.freedesktop.org/archives/gstreamer-devel/2020-January/073852.html)
- UxPlay HLS issues, open as of Nov 2026: #642 `-hls` asserts and aborts when no locale variable is set (Nov 18); #641 playbin3 buffering never reaches 100% so playback stays paused (Nov 18); #640 macOS loads two GLib copies and segfaults on HLS (Nov 18); #596 YouTube HLS playlist state lost when the client re-pairs mid-session on 1.74/master (Oct 8); #550 SIGSEGV when a video ends or on seek during YouTube (Aug 4); #545 assertion `airplay_video` when repeatedly opening YouTube settings (Aug 2). Closed: #616 `-custom`/`-rpi` HLS filter had no effect because a callback was never registered (closed Nov 5); #563 heap overflow in `adjust_yt_condensed_playlist()` at YouTube start (closed Aug 29). [Issues ?q=hls](https://github.com/FDH2/UxPlay/issues?q=hls); [page 2](https://github.com/FDH2/UxPlay/issues?page=2&q=hls)
- Merged HLS PRs Sep 2026: #591 play the client-selected audio track, #590 seek new pipeline to start position, #588/#577 client-announced volume, #583 option to restrict HLS resolutions, #581 filter playlists GStreamer fetches itself, #579 follow audio track changes mid-video, #576 fix seek past 35:47, #572 codec preferences and limits. [Issues ?page=2&q=hls](https://github.com/FDH2/UxPlay/issues?page=2&q=hls)
- Older HLS/mirror transition crashes: #496 segfault starting YouTube in mirror mode with `-hls` (closed Feb 11, 2026); #452 switching HLS to mirroring crashes (closed Oct 20, 2025). Windows-only issue found: #609 Windows 11 mirror mode no audio, wasapisink "stream is in the wrong format" and segfault (closed Oct 16, 2026), not HLS. [Issues ?q=windows hls](https://github.com/FDH2/UxPlay/issues?q=windows%20hls)

### Inferences
- With the staged engine as it is, HLS will most likely fail on Windows at the first HTTPS fetch (YouTube media segments and every Safari/Vimeo URL are HTTPS), because there is no GIO TLS module and `ldd` cannot find it (GIO loads modules at runtime). Staging needs `mingw-w64-ucrt-x86_64-glib-networking` (`lib/gio/modules/libgiognutls.dll` or `libgioopenssl.dll`) plus a CA bundle, or `GIO_MODULE_DIR` and a CA file path set in the child process environment.
- #642 matters on Windows: a child process started from a .NET app usually has no `LANG`/`LC_ALL`/`LANGUAGE`, so `-hls` on the vendored build may abort unless `-lang <list>` is passed or `LANG` is set. Based on the issue title only.
- #616 was closed after the vendored commit (2026-10-11), so `-custom`/`-rpi` probably have no effect in the vendored copy.
- If playbin3 stalls (#641), `-hls 2` is the documented fallback.
- WebVTT subtitles in playbin may need the subparse plugin, which is not staged (unverified).

### Gaps
- Could not fetch gst-plugins-good #451 (bot block) or GStreamer plugin pages for hlsdemux2/souphttpsrc; plugin roles above come from the UxPlay code and the GNOME bug.
- Exact GIO module search path for DLLs placed outside a `bin` folder on Windows was not confirmed by a source.
- No UxPlay issue found that reports HLS tested on a Windows MSYS2 build.

## 4. Does audio-only AirPlay (RAOP / AirPlay 2 audio) continue with the phone locked

### Takeaway
No UxPlay source states it. UxPlay treats audio-only (ALAC) as its own mode that the sending app drives; continuation with the phone locked depends on the sending iOS app having background audio, which music and podcast apps have. Unverified for UxPlay specifically.

### Cited Findings
- UxPlay supports "AirPlay Audio-only (Apple Lossless ALAC) streaming from current iOS/iPadOS clients"; switching between Mirror and Audio modes is by stopping one and starting the other. [README.txt:112-116, 295-298](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- Without `-hls`, the YouTube app's AirPlay icon sends "only ... audio (in lossless ALAC format) without the accompanying video." [README.txt:309-311](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt)
- iOS apps keep AirPlay streaming in the background only with the "Audio, AirPlay, and Picture in Picture" background mode; the default audio session is silenced on lock (search snippet). [Apple Developer: Configuring your app for media playback](https://developer.apple.com/documentation/avfoundation/configuring-your-app-for-media-playback)
- The same UxPlay feedback watchdog (`-reset`) applies across modes; "client may be offline" is logged after 2 missed feedback requests. [uxplay.cpp:577-595](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp)

### Inferences
- Audio from Music or Podcasts to UxPlay should keep playing with the phone locked, since those apps hold a background playback session; YouTube audio-only (no `-hls`) depends on YouTube's background play rules.
- With this repo's `-reset 0`, UxPlay itself will not end an audio session for silence.

### Gaps
- No UxPlay issue, doc or test confirming audio-only continues with the iPhone locked.
- The Apple documentation page body could not be fetched; the background-mode statement rests on a search snippet.

## 5. Local check: the vendored UxPlay and what it supports for HLS, screen lock, client silence and session reset

### Takeaway
`src/UxPlay` is UxPlay 1.74 (experimental master) at commit `ec203121` (2026-10-11). It supports `-hls`, YouTube FCUP playlists and direct `http(s)` URLs, `-lang`/`-slang`, `-custom`/`-rpi`, `-reset n` (0 = never), `-nohold`, `-nofreeze`, `-nc`; it has no screen-lock option and `-scrsv` is Linux-only. Presenter Tools runs it without `-hls`.

### Cited Findings
- Version: [uxplay.cpp:78](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp) `"1.74"`; README title [README.txt:1](file:///D:/git-projects/presenter-tools/src/UxPlay/README.txt); commit in [engine/THIRD-PARTY.txt](file:///D:/git-projects/presenter-tools/src/PresenterTools/engine/THIRD-PARTY.txt) and written by [stage-engine.sh:64](file:///D:/git-projects/presenter-tools/src/PresenterTools.Setup/stage-engine.sh).
- HLS: `-hls` [uxplay.cpp:2117](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp), `-lang` 2127, `-slang` 2133, `-custom` 1578, `-rpi` 1535, help lines 1027-1034; play handler [http_handlers.h:690-895](file:///D:/git-projects/presenter-tools/src/UxPlay/lib/http_handlers.h); `/playback-info` routed at [raop.c:354, 468](file:///D:/git-projects/presenter-tools/src/UxPlay/lib/raop.c).
- Client silence and reset: `MISSED_FEEDBACK_LIMIT 15` [uxplay.cpp:86](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp), watchdog 577-595, `-reset` 1806, `/feedback` handler [raop.c:408](file:///D:/git-projects/presenter-tools/src/UxPlay/lib/raop.c) and [raop_handlers.h:1207-1214](file:///D:/git-projects/presenter-tools/src/UxPlay/lib/raop_handlers.h), httpd 60 s idle drop [httpd.c:377](file:///D:/git-projects/presenter-tools/src/UxPlay/lib/httpd.c).
- Session ownership: `-nohold` [uxplay.cpp:1952](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp); `-nofreeze` 2141; `-nc` 1781; `-restrict`/`-allow`/`-block` 1500-1516.
- Screen lock: no option; `-scrsv` refused on non-DBUS builds [uxplay.cpp:1627-1639](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp).
- Audio-only: `-async` [uxplay.cpp:1607](file:///D:/git-projects/presenter-tools/src/UxPlay/uxplay.cpp), `-ca` 1890, `-al` 1954, `-vol` 2087.
- Presenter Tools launch args: [Receiver.cs:171](file:///D:/git-projects/presenter-tools/src/PresenterTools/Receiver.cs) `-n, name, -nh, -nohold, -reset, 0`; httpd patch [stage-engine.sh:16](file:///D:/git-projects/presenter-tools/src/PresenterTools.Setup/stage-engine.sh).

### Inferences
- To give the owner video with the phone locked, the launch needs `-hls` (and likely `-lang <list>` for #642), and the engine needs a GIO TLS module and CA bundle staged; mirroring itself cannot survive an iPhone lock.

### Gaps
- Did not build or run the vendored engine with `-hls`; Windows HLS behaviour of this exact build is untested.
