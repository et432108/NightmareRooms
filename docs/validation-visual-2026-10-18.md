# Validation — dark 3D visual update, 2026-10-18

Environment: Apple M1 / macOS 26.5.2 / Godot 4.7.2 .NET GL Compatibility / SDK 8.0.425. Both Mac architectures are packaged; only arm64 is executed here.

## Scope

Most room lamps are off. Ambient lighting is reduced, with a usable focused flashlight and real shadows. Original 512px worn material/normal textures replace the coarse pixel surfaces. Native internal resolution is the default with PSX OFF. HIGH adds antialiasing; LOW preserves the single flashlight shadow while omitting MSAA. Shadow depth precision/bias were adjusted after inspecting and removing diagonal self-shadow stripes.

The crawler has original smooth head/torso GLB meshes, a gaunt face, recessed non-emissive eyes, muted skin coloration, elongated articulated limbs and five-fingered hands. Whole-body 12Hz held poses were removed; motion is smooth with occasional head snaps, while the existing stop-start pursuit behavior remains. A discovered global-axis limb-scaling defect was corrected and regression-tested. Body sculpts total 82,612 triangles before Godot's imported LODs; limb geometry is additional. This is a procedurally authored game model, not a photogrammetry scan or a finished cinematic character.

The 10-main-room run, up to two optional rooms, maximum eight loaded rooms, working audio controls, stamina, doors, hiding and chase rules remain in place.

## Checks completed

- Build: zero warnings/errors.
- Core: 16 tests passed, including the 1,000-seed topology sweep.
- Source headless integration: 38 checks passed in 3,387 physics ticks.
- Source real-window integration: 39 checks passed in 3,387 physics ticks.
- New regression verifies a rotated limb's transformed local endpoints equal both intended joint positions.
- Actual game captures inspected: full creature, dark room with flashlight on and off; animated preview refreshed. Preview includes a weak rim light for silhouette inspection, while room comparison uses normal gameplay lighting.

The integration checks traverse the full route with real collision, verify loading bounds, controls and settings, hiding, persistent doors, restart, directional creature sight, a three-boundary pursuit with turns, capture and escape. A headless test does not establish render or speaker output. See the final exported-app results below.

## Limits

The artwork and fear response need the user's judgment. Automated testing does not guarantee bug-free behavior or ideal pacing. Long sessions, arbitrary side-room paths and Intel Macs have not been comprehensively tested. Physical speaker loudness is not measured by mixer tests. The local app is ad-hoc signed, not notarized for public distribution. All project files and outputs remain in the local Projects folder outside iCloud.

Evidence: work/logs/organic-build.log, organic-tests.log, organic-graphics.log, organic-preview.log, organic-dark.log, organic-unlit.log, organic-export.log and exported-test logs. Review details are in CLAUDE_REVIEW.md. Previous build results are retained separately in validation-2026-10-17.md.

## Final exported-app results

- Exported app, real window at 1280×720: **39 checks passed**, 3,387 physics ticks, with DOTNET_ROOT/DOTNET_CLI_HOME/NUGET_PACKAGES removed and system-only PATH.
- CoreAudio mixer checks passed with the final animated crawler visible: ambience -19.6 dBFS, spatial door -6.6 dBFS, paused test -12.1 dBFS, restored ambience -27.3 dBFS. Effects-muted and both-muted cases reached the -200 dBFS meter floor.
- In this brief stationary preview scene with the animated crawler, two resident rooms, native internal resolution, LOW quality and a shadow-casting flashlight, engine frame deltas measured median 8.33 ms and p95 8.33 ms, maximum 189 draw calls. This is a scene-specific sample, not a full-run performance guarantee or a before/after benchmark.
- Native macOS signature is valid on disk and satisfies its designated requirement.
- Final build, packaged tests, audio and export logs contain no game errors or leak warnings. The exporter reports the expected ad-hoc .NET entitlement notice.

Final evidence: work/logs/organic-export-smoke.log, organic-export-audio.log, organic-codesign.log. The app uses its bundled runtime; Godot/.NET installation is unnecessary to play.
