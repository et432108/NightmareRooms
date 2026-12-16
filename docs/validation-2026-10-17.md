# Validation — feedback update, 2026-10-17

Environment: Apple M1, macOS 26.5.2, Godot 4.7.2 .NET (GL Compatibility), SDK 8.0.425 / .NET 8.0.31. Universal export contains arm64 and x86_64; only arm64 was executed here.

## Changes checked

The user requested a shorter run, fewer simultaneously loaded rooms, stable walls/PSX rendering, and working sound. Generator version 2 defaults to 10 main rooms and up to 2 side rooms. Rooms 1–3 and the escape are safe. Player/creature neighborhoods have graph radius 1, a single distant dormant-spawn candidate is preloaded, grace retention is 0.75 seconds, and live room count is capped at 8.

Wall panel depth and crossing rug separation were corrected. Textures now have mipmaps. Static box visuals are grouped into MultiMeshes without removing colliders or interaction parents. LOW graphics disables flashlight shadows and uses half internal resolution. PSX defaults off and its overlay node is not drawn when off; enabled grain is static. Settings were rendered and visually inspected.

The game SubViewport now enables its 3D audio listener. Sound synthesis includes midrange transients and stronger levels. Separate Ambience/Effects buses have independent mute buttons, Master volume and a peak limiter. A separate preview player lets TEST SOUND work while paused without bypassing mute. Existing brightness, volume, FOV and sensitivity settings remain intact.

## Verification

- Solution build passed with zero warnings and errors.
- Core suite: 16 tests passed, including 1,000 deterministic connected layouts, bounded resident sets across every player/monster pair, forced fallback, stamina, perception, director gates and crawling speed limits.
- Source headless integration: 37 checks passed in 3,387 physics ticks.
- Source graphical integration: 38 checks passed in 3,387 physics ticks, including mouse capture.
- Exported application graphical integration: 38 checks passed in 3,387 physics ticks at 1280×720, with SDK-related environment variables removed and system-only PATH.
- Native code-signature verification: valid on disk and satisfies its designated requirement.

Integration traverses all 10 main rooms against real generated collision, asserts the eight-room bound on every tick, checks a distant encounter candidate remains resident, verifies batched geometry is present, exercises settings-button bindings, hiding/occlusion/exit, door persistence, restart, flashlight/pause input, a three-boundary creature pursuit with a turn and closed doors, directional sight, capture and escape. Movement/input is automated, not a completed human playtest.

Generation timing: 1,000 seeds, median 0.061 ms, p95 0.069 ms, maximum 0.557 ms, no incidental fallbacks. This measures topology generation only; forced fallback has a separate test.

## Real audio measurement

The final exported app was run with DOTNET_ROOT, DOTNET_CLI_HOME and NUGET_PACKAGES removed and system-only PATH, using its bundled runtime and CoreAudio. AudioProbe reads the Master mixer output after a settling interval. No macOS volume or saved settings were changed.

| Case | Peak Master output |
| --- | --- |
| Ambience only | -19.6 dBFS |
| Positional door, ambience muted | -6.6 dBFS |
| Effects muted, positional door triggered | -200 dBFS (meter floor) |
| Paused world, settings sound test | -12.1 dBFS |
| Both channels muted | -200 dBFS (meter floor) |
| Ambience restored | -29.7 dBFS |

All signal, silence and non-clipping checks passed. These measurements establish mixer output, not the user's physical speaker volume. The user can check their output device with TEST SOUND.

During that brief stationary two-room LOW/PSX-OFF sample at 1280×720, engine frame deltas had a median of 2.08 ms and p95 of 2.38 ms, with at most 67 draw calls. This is not a chase benchmark, a before/after comparison or a promise of frame rate on other Macs.

## Evidence and limits

Local logs: work/logs/feedback-build.log, feedback-tests.log, feedback-graphics.log, feedback-export.log, feedback-export-audio.log, feedback-export-graphics.log. Test tools and this report are included in the source archive; machine-specific logs/caches remain in work/.

Claude's focused review and any resolved caveats are recorded in CLAUDE_REVIEW.md. Automated checks and AI review cannot establish zero bugs. Human pacing/feel, prolonged sessions, physical speaker quality, arbitrary side-room play and Intel hardware remain outside this verification. The local development app is ad-hoc signed and not notarized for public distribution.
