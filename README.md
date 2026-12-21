# Beasts & Banners — native Android Unity development source
**Working source checkpoint, not a finished or tested APK.** Original medieval animal strategy game. Unity native 3D, native uGUI, local save. No browser or WebView.

## Implemented source systems
- Eight original authored FBX city buildings with milestone-based visual upgrades with touch selection, paths, lighting, lanterns, wheat fields, wheel animation, an alpine stream and bridge, and animated animal settlers.
- Six original articulated Wolf hero meshes with corresponding reduced-detail variants and six star states, five fragment steps per star, four mutually exclusive elements, XP and a dedicated hero showcase.
- Economy, buildings, construction, selectable training of Infantry/Cavalry/Archers/Siege, healing with casualty type preservation, selectable research, stamina and daily chests.
- Fifteen original clickable sites on a separate 3D frontier map with animated class-specific march markers and selected/active route indications: hunts, resource deposits and six gated campaign camps.
- Guarded expedition state machine with departure snapshots, troop allocation, outbound/return timers, outbound recall, arrival combat and safe return of surviving and wounded units; gathering, campaign progression and rewards applied at return.
- Original four-class simultaneous deterministic combat; persistent round reports and native 3D replay with four authored animated troop classes, faction colors, bounded formations, directed projectiles, casualty animation, textured alpine clearing, pause, finish and return. Exact recorded counts are separate from illustrative units. Playback validates conservation and never applies gameplay rewards.
- Seven native mobile tabs, safe-area layout, pan/pinch camera, 16 one-time milestone quests.
- Original synthesized theme and UI/battle sounds, persistent sound switch.
- Versioned local persistence, backup, old save migration, report serialization.
- Authenticated online Realm alpha: the same native 3D city, army, hero, research, map and quest interface now projects server-owned state when the player selects Online kingdom. All eight buildings, three technologies, Wolf evolution, 15 PvE sites, 16 quests, shared PvE/PvP expedition slot, alliances, chat, rankings and replayable reports use server actions. Offline campaign remains isolated and playable without a server. See Backend/README.md.
- A separate native 3D shared-realm view shows nearby persistent player cities and alliance outposts, with original miniature landmark meshes, faction colors, selectable nodes, distance-based raid/capture routes, class-specific moving armies, territory protection, daily alliance supplies, and server-recorded outpost battle replays. The geographically bounded view can switch back to the PvE frontier.
- Alliance outpost rallies: 120-second muster at a leader beacon, 2–5 members, individual contribution marches, one group battle, deterministic per-class loss and reward allocation, individual return journeys, withdrawal/cancellation before departure, persistent aggregate replay with personal losses, and 3D rally beacons. Server snapshots are the only authority.
- Editor regression checks and repeatable Android build entry point.

## Build steps (on a machine with Unity Android support)
Unity 6000.0.40f1 with Android Build Support, Android SDK/NDK, OpenJDK, activated license. Use the Unity menu **Beasts & Banners → Build Android APK**, or set UNITY_EDITOR and run Tools/build_android.sh. Build command executes deterministic editor checks, prepares the scene and references the shader material, then requests APK (not App Bundle), ARM64, portrait.
The optional GitHub Actions workflow runs backend regressions and static preflight, calls the Unity build method with explicit error exit, verifies the signed ARM64 APK, then uploads only the APK. Unity activation secrets must be configured by the repository owner for their license type. Nothing has been uploaded to GitHub or compiled here. The app itself does not require GitHub.

Output expected only after a successful Unity compilation: Builds/Android/BeastsAndBanners.apk.
Tools/verify_apk.py checks CRCs, native ELF architecture, required Unity data and, in the build workflows, a valid APK signature. Tools/android_smoke.sh optionally installs and launches the actual APK over adb and captures a startup screenshot/log; it does not wipe existing app data. Manual Android gameplay/performance testing is still required. Version name is 0.0.1, version code 7. Test builds require consistent signing keys to update in place; ephemeral CI debug keys may require uninstall/reinstall, which erases local saves.

## Development APK acceptance checklist
- Unity/CI completes with zero build errors, original assets import, editor regression and actual backend JSON contract checks pass.
- Verify native ARM64 archive and signature, then install on a real device.
- Test first boot, all seven tabs, pan/pinch, city upgrades, troop training, hero evolution, PvE marches, recall, report replay, save/relaunch, audio and touch targets.
- For online/rally tests, separately start and configure a reachable TLS realm and two or more test accounts. No public realm endpoint is included.

## Verification status
- Source-only checks: structural delimiters, project metadata, map/quest ID uniqueness, playable audio file format, original model files and validation manifest checked. All 29 original FBX exports were independently reimported in Blender and checked for geometry, material, anchor and mesh budget requirements.
- Backend: nineteen automated test cases passed (HTTP/SQLite integration, catalog parity and pure regressions), including 1,000 deterministic battle conservation cases. Synthetic actual API fixtures include a progressed city, an in-flight PvE march, and a geographically routed outpost march, four rally lifecycle/replay wire fixtures.
- A separate native 3D shared-realm view shows nearby persistent player cities and alliance outposts, with original miniature landmark meshes, faction colors, selectable nodes, distance-based raid/capture routes, class-specific moving armies, territory protection, daily alliance supplies, and server-recorded outpost battle replays. The geographically bounded view can switch back to the PvE frontier.
- Alliance outpost rallies: 120-second muster at a leader beacon, 2–5 members, individual contribution marches, one group battle, deterministic per-class loss and reward allocation, individual return journeys, withdrawal/cancellation before departure, persistent aggregate replay with personal losses, and 3D rally beacons. Server snapshots are the only authority.
- Editor regression checks included (not run): troop/loss conservation, determinism, campaign gates, gathering and recall, arrival/reward idempotence, one-time quest claims, save round trip and Unity model import checks, replay validity and representative unit counts, and online DTO/replay contract checks.
- **Unity compilation, actual APK build, in-engine visual inspection and physical-device testing have NOT been performed.** Required Unity editor, Android SDK and device are unavailable in this environment.
- Graphics now use original authored FBX assets and procedural supporting details, but are not yet at the production quality depicted in the art concepts. Production character rigs, high-quality assets, larger campaign content, a seamless large-scale shared world beyond the bounded nearby view, larger alliance PvP systems and event seasons, scalable hosting and production account/security/abuse review, performance and release/device QA remain unfinished. The alpha backend was tested locally but has not been deployed. Do not distribute as a finished game.

Art concepts, offline model review renders and FBX round-trip validation: Docs/Art. Original model creation scripts: Tools/art. Original generated audio recipe: Tools/generate_original_audio.py.
Unity revision and build API references: Docs/Unity_Build_References.md.
