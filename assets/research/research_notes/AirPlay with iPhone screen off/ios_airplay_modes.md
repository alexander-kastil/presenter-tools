# iOS AirPlay modes when the iPhone screen turns off or locks (as of November 2026)

## What happens to a Screen Mirroring session when the iPhone auto-locks or the side button is pressed

### Takeaway
Screen Mirroring is a live capture of the iPhone's own display; when the display sleeps, iOS stops feeding the mirror stream (older iOS sent black frames, iOS 16/17 stop sending video updates) and the mirrored image disappears, and after a few minutes locked the session itself is dropped. Auto-Lock still applies during mirroring; nothing in the sources says iOS keeps the display awake because mirroring is active.

### Cited Findings
- AirServer (commercial receiver) support: "When your iOS/iPadOS device goes to sleep, it will pause the mirroring and remove the mirrored image from AirServer. This is the default behavior for these devices." The only fix it offers is Settings > Display & Brightness > Auto-Lock > Never. Article last updated 24 June 2020. — [AirServer Support](https://support.airserver.com/support/solutions/articles/43000535927-how-can-i-prevent-my-ios-ipados-device-putting-the-display-to-sleep-)
- UxPlay issue #3 (24 Aug 2021): "When I lock the screen on my iOS device while mirroring the display, in ~3 minutes it disconnects from UxPlay", and the disconnect is not as clean as "Stop Mirroring". (Older iOS, about iOS 14/15.) — [FDH2/UxPlay #3](https://github.com/FDH2/UxPlay/issues/3)
- UxPlay issue #207 (Aug/Sep 2023, iOS 17 beta, reproduced on iOS 16): "IIRC previous behavior was that the phone would send a black screen on shutoff but now I think it stops sending video updates when you press power button." On wake, the receiver's stream lagged by the time the screen was off; another tester found AirPlay "will (sometimes) not send updates if the content on the screen does not change", and that auto-sleep behaves differently from pressing the button. Fixed in UxPlay (changelog: "Fix for #207 ... screen lag in vsync mode after client wakes from sleep"). — [FDH2/UxPlay #207](https://github.com/FDH2/UxPlay/issues/207); [UxPlay README changelog](https://github.com/FDH2/UxPlay)
- UxPlay issue #74 (March 2022, iOS 15.3.1): a crash "shortly after iphone went into sleep and turned off its display"; the backtrace shows `raop_rtp_mirror tcp socket closed`, i.e. the iPhone closed the mirror TCP data socket on sleep. — [FDH2/UxPlay #74](https://github.com/FDH2/UxPlay/issues/74)
- UxPlay changelog 1.70 (2024-10-04): "Fix issue with GStreamer >= 1.24 when client sleeps, then wakes", showing sleep/wake of the client is a normal event the receiver must survive. — [UxPlay README](https://github.com/FDH2/UxPlay)
- Apple Community answer (summarised by search, thread page redirected and not read in full): with Control Center mirroring this is expected behaviour, "If the iPhone screen goes black, so will the AirPlay content". — [Apple Community 255221529](https://discussions.apple.com/thread/255221529)
- Apple's own AirPlay article (published 12 Nov 2026) describes how to start and stop streaming and mirroring but says nothing about Auto-Lock, power or the screen turning off. — [Apple Support 102661](https://support.apple.com/en-us/102661)
- An Apple Support volunteer's advice for mirroring video: connect the iPhone to power and adjust Auto-Lock so it does not lock while mirroring (community answer, not an Apple article). — [search result summary, Apple Community](https://discussions.apple.com/thread/255221529)

### Inferences
- The mirror stream (AirPlay 2 stream type 110 "Screen") is encoded by the iPhone from its framebuffer; a sleeping display has no frames to encode, so the behaviour is a sender-side consequence of the screen being off, not a network or receiver fault.
- The sequence on current iOS is: display off, video updates stop (no black frames on iOS 16+), mirror image freezes or is removed on the receiver, then after minutes the iPhone tears the session down.

### Gaps
- No Apple document states the exact iOS 18/26 behaviour or the teardown delay; the ~3 minute figure comes from one 2021 report.
- I found no source on whether iOS 26 changed this; no 2025/2026 receiver issue reports a difference.

## The distinct AirPlay modes, which continue when the phone is locked, and why

### Takeaway
Every mode except Screen Mirroring keeps running with the screen off because it does not depend on the display: AirPlay video hands the media URL to the receiver, which fetches the stream itself (the phone becomes a remote), and audio modes are fed by an app running in the iOS background-audio mode. YouTube is the URL-handoff case.

### Cited Findings
- AirPlay features bits (from `_airplay._tcp` TXT): 0 Video, 1 Photo, 2 VideoFairPlay, 4 VideoHTTPLiveStreams, 5 Slideshow, 7 Screen, 8 ScreenRotate, 9 Audio, 30 RAOP, 33 SupportsAirPlayVideoPlayQueue, 34 SupportsAirPlayFromCloud, 40 SupportsBufferedAudio, 41 SupportsPTP, 42 SupportsScreenMultiCodec. — [AirPlay spec, Features](https://openairplay.github.io/airplay-spec/features.html)
- AirPlay 2 RTSP SETUP stream types: 96 General audio, real time; 103 General audio, buffered; 110 Screen; 120 Playback; 130 Remote control. — [Emanuele Cozzi, AirPlay 2 RTSP](https://emanuelecozzi.net/docs/airplay2/rtsp/)
- UxPlay README: with `-hls`, "YouTube videos can be streamed directly from YouTube servers to UxPlay (without passing through the client) by clicking on the AirPlay icon in the YouTube app"; this is "non-Mirror AirPlay video streaming (where the client controls a web server on the AirPlay server that directly receives HLS content to avoid it being decoded and re-encoded by the client)". Without `-hls`, the AirPlay icon in apps such as YouTube "will only send audio (in lossless ALAC format) without the accompanying video". Only the YouTube iOS app (m3u8) is supported; AirPlay from a browser window is not yet supported. Added in 1.71 (2024-12-13). — [UxPlay README](https://github.com/FDH2/UxPlay)
- Apple: an app needs the "Audio, AirPlay, and Picture in Picture" background mode; "With this capability enabled, your app's audio continues when people switch to another app or lock their iOS device. Your app also needs this capability to enable advanced playback features like AirPlay streaming." The default audio session behaviour is "Locked device in iOS silences app audio". — [Apple, Configuring your app for media playback](https://developer.apple.com/documentation/avfoundation/configuring-your-app-for-media-playback)
- `AVPlayer.allowsExternalPlayback`: whether the player allows switching to external playback mode, default true. `usesExternalPlaybackWhileExternalScreenIsActive`: whether the player "should automatically switch to external playback mode while the external screen mode is active", switching back once video playback concludes; default false. — [Apple, allowsExternalPlayback](https://developer.apple.com/documentation/avfoundation/avplayer/allowsexternalplayback); [Apple, usesExternalPlaybackWhileExternalScreenIsActive](https://developer.apple.com/documentation/avfoundation/avplayer/usesexternalplaybackwhileexternalscreenisactive)
- Developer notes: with that flag on during mirroring, the video goes to the TV as AirPlay video and the phone shows the AirPlay placeholder (DearPlay commit "Use usesExternalPlaybackWhileExternalScreenIsActive for clean AirPlay video", likened to TikTok); with it on, no overlays or app UI reach the external screen. — [DearPlay](https://gitea.com/filipjevtic/DearPlay); [Bitmovin community](https://community.bitmovin.com/t/what-is-usesexternalplaybackwhileexternalscreenisactive-on-bitmovins-ios-player-sdk/100); [Speaker Deck, toshi0383](https://speakerdeck.com/toshi0383/tafalsesiiairplay)
- UxPlay README: Apple TV app content is FairPlay-protected; UxPlay cannot decrypt it, and in Mirror mode only the unprotected audio (AAC) reaches the receiver. — [UxPlay README](https://github.com/FDH2/UxPlay)
- Reports of app AirPlay where audio continues but video stops after lock (VLC forum 2018; Apple Community) concern apps whose video is sent by the phone, not handed off as a URL. — [VideoLAN forum](https://forum.videolan.org/viewtopic.php?p=466375); [Apple Community 253561126](https://discussions.apple.com/thread/253561126)

| Mode | Who produces the media | Survives lock | Why |
| --- | --- | --- | --- |
| Screen Mirroring (type 110) | iPhone encodes its live screen | No | No display, no frames |
| AirPlay video, URL handoff (`/play`, HLS, bit 0/4) | Receiver fetches from the URL (e.g. YouTube servers) | Yes | Phone is only a remote |
| AirPlay 2 buffered audio (103) / realtime audio (96) | iPhone app sends audio | Yes | App runs in background-audio mode |
| Legacy RAOP audio (bit 30) | iPhone app sends audio | Yes | Same background-audio mode |

### Inferences
- YouTube keeps playing with the screen off because it uses URL handoff, not mirroring; the receiver must implement the video/HLS endpoints for this.
- Photos/Slideshow (bits 1, 5) are sender-pushed images; I found no source on their lock behaviour.

### Gaps
- The openairplay `video.html` page (the `/play`, `/reverse`, `/scrub` description) returned 404; the receiver-fetch claim rests on the UxPlay README.
- No source on Safari AirPlay video specifically; UxPlay says browser AirPlay is not yet supported.

## Receiver-side settings, feature flags or protocol tricks that keep mirroring running with the phone locked

### Takeaway
None found. No features bit relates to lock, sleep or keep-alive, and every receiver project documents sleep as client behaviour it can only tolerate. A receiver can keep its window and session slot open while the phone is dark, but it cannot make a sleeping iPhone send screen frames.

### Cited Findings
- The features bit table has no bit for session keep-alive, background or lock. — [AirPlay spec, Features](https://openairplay.github.io/airplay-spec/features.html)
- UxPlay `-reset n`: the client sends "heartbeat signals" once per second; after n missing signals the client is presumed offline and the connection is reset; default 15, `0` means "no limit". `-nofreeze` closes the window after such a reset (default leaves the frozen frame up for a smoother reconnection). `-nohold` drops the current connection when a new client connects. — [UxPlay README](https://github.com/FDH2/UxPlay)
- UxPlay maintainer: a client that "vanishes" keeps the frozen mirror window "in case the client manages to recover the network connection and reconnect". — [FDH2/UxPlay #181](https://github.com/FDH2/UxPlay/issues/181)
- AirServer: sleep pausing mirroring "is the default behavior for these devices"; its only remedy is on the iPhone (Auto-Lock Never). — [AirServer Support](https://support.airserver.com/support/solutions/articles/43000535927-how-can-i-prevent-my-ios-ipados-device-putting-the-display-to-sleep-)
- I found no Reflector or LonelyScreen FAQ entry on sleep or Auto-Lock; Reflector's troubleshooting index lists black screens and reconnection topics only. — [Reflector troubleshooting](https://help.airsquirrels.com/reflector/troubleshooting-reflector)

### Inferences
- The receiver-side lever that does work with the screen off is supporting URL-handoff video (UxPlay `-hls`), which covers YouTube only; it does not change mirroring.
- `-reset 0` prevents the receiver from resetting on missing heartbeats, but the iPhone's own teardown after minutes asleep still ends the session.

### Gaps
- No RPiPlay or shairport-sync material on this question (shairport-sync is audio-only).

## iPhone-side settings that keep mirroring alive, and their limits

### Takeaway
The one setting that works is keeping the display on: Auto-Lock "Never". Low Power Mode overrides it (forces 30 seconds), so the phone should be on charge with Low Power Mode off.

### Cited Findings
- Auto-Lock Never (Settings > Display & Brightness > Auto-Lock) is AirServer's documented fix. — [AirServer Support](https://support.airserver.com/support/solutions/articles/43000535927-how-can-i-prevent-my-ios-ipados-device-putting-the-display-to-sleep-)
- Apple: Low Power Mode reduces Auto-Lock, defaulting to 30 seconds; Low Power Mode turns off automatically when charged to 80% or higher. — [Apple Support 101604](https://support.apple.com/101604)
- With Low Power Mode on, Auto-Lock is greyed out; turn Low Power Mode off first. — [iMore](https://www.imore.com/how-fix-dimmed-auto-lock-setting-iphone); [MacRumors forum](https://forums.macrumors.com/threads/auto-lock-limited-to-30-seconds-when-in-low-power-mode.2334430)
- Apple Community volunteer advice: connect to power and adjust Auto-Lock while mirroring (from a search summary; the thread redirected and was not read in full). — [Apple Community 255221529](https://discussions.apple.com/thread/255221529)

### Inferences
- Pressing the side button still ends the picture regardless of Auto-Lock; the setting only prevents automatic sleep.
- Auto-Lock Never keeps the screen lit at full drain, hence the advice to keep the phone charging.

### Gaps
- No source found on Guided Access or Focus modes affecting mirroring; neither is documented to keep the display on beyond Auto-Lock.

## Commercial receivers and Apple TV when the iPhone locks: mirroring vs YouTube AirPlay

### Takeaway
AirServer documents that mirroring pauses and the image is removed on sleep; YouTube AirPlay on receivers that implement URL handoff plays on from the receiver's own fetch. No vendor or Apple page describes Apple TV's on-screen behaviour on lock.

### Cited Findings
- AirServer: sleep pauses mirroring and removes the image. — [AirServer Support](https://support.airserver.com/support/solutions/articles/43000535927-how-can-i-prevent-my-ios-ipados-device-putting-the-display-to-sleep-)
- UxPlay #207: the reporter contrasted the lag after sleep with an Apple TV HD on tvOS 16, "where everything works as expected" (wake recovery, not lock persistence). — [FDH2/UxPlay #207](https://github.com/FDH2/UxPlay/issues/207)
- UxPlay with `-hls` plays YouTube "directly from YouTube servers ... (without passing through the client)". — [UxPlay README](https://github.com/FDH2/UxPlay)

### Inferences
- Apple TV behaves like the third-party receivers for mirroring (sender-side cause), and like UxPlay `-hls` for YouTube.

### Gaps
- No primary source on Apple TV's display when the mirroring iPhone locks; no Reflector or LonelyScreen statement on YouTube AirPlay vs mirroring on lock.
