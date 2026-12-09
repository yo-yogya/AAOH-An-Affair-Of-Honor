## AAOH v1.1.0 — 1v1 Online & LAN Turn-Based Multiplayer

Adds host-referee 1v1 Turn-Based PvP over **Online (Unity Sessions + Relay Join Codes)** and **LAN (Direct Wi-Fi IP)** on top of An Affair of Honor without altering combat rules, ScriptableObject balance assets, `AAOH_Battle.unity`, or prefabs. Play vs AI (Turn-Based and Real-Time) behaves identically to `v1.0` (`f14ca0c`).

### What's New
- **Minimal UI Authority Hooks (`IMatchAuthority`):**
  - Added `Assets/_AAOH/Scripts/UI/IMatchAuthority.cs` and wired `BattleSessionController.MatchAuthority`, `ApplyOrderedCast`, `EndOnlineMatch`, `BattleHUDController.PacingToggleLocked`, and read-only `Guilds`/`Terrains`/`GetPath` accessors on `PreBattleSetupUI`.
- **Deterministic Simulation & Protocol (`AAOH.Net`):**
  - `NetDeterminism` (`CountingRandom` draw counter + host-first FNV-1a `NetChecksum`) verifying turn-by-turn and end-of-match parity.
  - Reliable sequenced custom-messaging protocol (`HELLO`, `START`, `CAST_REQ`, `CMD`, `READY`, `REMATCH`, `ABORT`) using code-only `NetworkManager` + `UnityTransport` (`EnableSceneManagement = false`, `ConnectionApproval` max 1 guest, zero `NetworkObject`s).
  - `NetMatchAuthority` host referee enforcing Beat-3 presentation gates, same-frame double-tap rejection, held future `CAST_REQ` queueing, unscaled turn timers with synced host timeout, mutual rematch alternating starter, `"Match out of sync"` abort handling, graceful `DisconnectAfterFlush`, and leave/quit/mobile-pause cleanup.
- **Online Sessions + Relay & Code-Only Mobile Overlay:**
  - `UnityOnlineSessionService` + `NetRelayNetworkHandler` (`INetworkHandler`) supporting Unity Cloud initialization, anonymous sign-in, private 2-player `.WithRelayNetwork()` session creation, join code normalization, and error formatting.
  - `NetBootstrap` (`RuntimeInitializeOnLoadMethod`) and SafeArea/portrait+landscape responsive `NetLobbyOverlay` (`MobileCanvasScalerAdapter` + `SafeAreaFitter`) featuring Online (`HOST ONLINE`, copyable Session Code, `JOIN ONLINE`), LAN (`HOST LAN` with Wi-Fi IPv4 discovery, `JOIN LAN`), Rematch waiting screen, and error/abort banners.
- **Android Build Updates:**
  - Added `Assets/_AAOH/Scripts/Net/link.xml` for IL2CPP assembly preservation and `AAOH/Net/Build Android APK (AAOH.apk)` (`NetAndroidBuildHelper`).
  - Rebuilt ARM64 IL2CPP `Builds/Android/AAOH.apk` (`63,075,504` bytes; `INTERNET`, `ACCESS_NETWORK_STATE`, `CAMERA` permissions; ARCore & IL2CPP libs packaged).

### Packages Added (`Packages/manifest.json`)
- `com.unity.netcode.gameobjects`: `2.14.0`
- `com.unity.services.multiplayer`: `2.5.1`
- `com.unity.multiplayer.playmode`: `3.0.0`

### Verification & Known Manual Checks
- **Automated Unity Batchmode Tests:**
  - **EditMode:** `59 / 59` passed (`AAOH.Tests.Editor` + `NetDeterminismTests` running 250 mirrored randomized matches).
  - **PlayMode:** `19 / 19` passed (`6` existing playability tests, `9` real UDP LAN loopback & scene bootstrap tests, `4` Online loopback/UI/error-handling tests).
- **Requires Manual Two-Device Verification:**
  - Live **Unity Cloud Services + Relay** matches require linking/enabling Authentication, Sessions, and Relay in the Unity Cloud Dashboard for project `aaoh` and testing across two devices or Multiplayer Play Mode.
  - On-device **Android APK** install (`adb install -r Builds/Android/AAOH.apk`), ARCore runtime, mobile soft-keyboard input, and two-phone Wi-Fi/cellular tests were not executed here (no Android device or AVD attached during build verification).
