# Validation — music, sound effects and readable lighting, 2026-10-18

Environment: Apple M1, macOS 26.5.2, Godot 4.7.2 .NET GL Compatibility, SDK 8.0.425. Both Mac architectures are packaged; only arm64 is executed here.

## Delivered changes

Twelve original, locally generated PCM assets include a 48-second stereo score, separate room tone, three footsteps, opening/closing doors, flashlight click, crawler scrape/breath, house knocks and encounter sting. Music, Ambience and Effects use separate buses and ON/OFF switches. Master volume and the limiter cover all three. Pause freezes world playback, while the settings sound test remains usable. Existing saved preferences are preserved; new Music defaults ON.

Following feedback that the rooms were too dark, ambient energy increased from 0.035 to 0.32 times saved brightness, with a more neutral fill color. The flashlight cone widened from 32 to 46 degrees and its range increased from 18 to 20m. Sparse room lamps are stronger. Most ceiling lamps remain off. No additional lights, shadow maps or resident rooms were added. Actual room captures with the flashlight both on and off were inspected; floor, doorway and furniture are readable outside the beam. Captures use the user's saved Brightness 1.8 and FOV 100.

## Verification

- Final build: zero warnings and errors.
- Core rules: 16 tests passed, including the 1,000-seed generation sweep.
- Source headless integration after audio/settings wiring: 39 checks passed in 3,387 physics ticks.
- Final exported app with a real window at 1280×720: **40 checks passed**, 3,387 physics ticks. This includes music/ambience/effects buttons, graphics and PSX controls, door physics, route traversal, streaming bounds, hiding, creature perception/chase/capture, restart and escape.
- Exported-app tests ran with DOTNET_ROOT, DOTNET_CLI_HOME and NUGET_PACKAGES removed and system-only PATH; the app used its bundled runtime.
- All twelve original audio files validated: 32kHz PCM16, nonzero signal, no clipped samples; both loop endpoints have less than 0.04 normalized amplitude discontinuity. Exact results in audio-asset-validation.json.
- Final exported CoreAudio test: **17 phases passed**, including actual music loop wrap, independent channels, each effect type, master mute, paused world, paused preview and resumed music.
- Native macOS app signature is valid on disk and satisfies its designated requirement.
- Final build, exported gameplay and audio logs contain no game exceptions, errors or leak warnings. The exporter reports the expected ad-hoc .NET entitlement notice.

## Final exported mixer measurements

| Signal | Peak dBFS |
|---|---:|
| Music | -13.4 |
| Room tone | -25.1 |
| Opening door | -7.6 |
| Paused settings preview | -11.7 |
| Flashlight | -9.1 |
| Crawler scrape | -6.1 |
| Closing door | -6.1 |
| Footstep | -6.2 |
| Crawler breath | -6.2 |
| Distant knocks | -7.6 |
| Encounter sting | -6.2 |
| Music loop seam | -19.6 |
| Resumed music | -13.4 |
| Master volume zero | -84.4 |
| Muted effects / all muted / paused world | -200 meter floor |

This brief stationary two-room menu scene recorded median and p95 frame deltas of 8.33ms and at most 66 draw calls. It is not a full-run benchmark or a performance guarantee. Mixer readings establish signal output, not physical speaker volume or a listener's artistic judgment.

## Review and evidence

Claude performed a focused Soundscape review. Its loop endpoint finding was corrected to the last valid PCM frame. It withdrew its preview-pause finding after clarification that the sound test intentionally works while paused. See CLAUDE_REVIEW.md and the two retained music review transcripts. Review agreement and tests do not guarantee zero bugs.

Evidence: work/logs/music-build.log, music-tests.log, music-assets.json, music-export.log, music-export-smoke-console.log, music-export-audio-console.log, music-codesign.log, readability-dark.log and readability-unlit.log. Previous visual pass results are archived in validation-visual-2026-10-18.md.

## Remaining limits

The character, audio quality, fear response and pacing need user playtesting. This is original synthesized audio rather than recorded Foley/live instruments. Long sessions, arbitrary paths and Intel hardware have not been comprehensively tested. The app is ad-hoc signed, not notarized for public distribution. Everything remains under the local Projects folder outside iCloud. The source and Mac ZIPs are refreshed with inventories, hashes and CRC checks by tools/package.py.
