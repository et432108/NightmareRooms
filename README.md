# Nightmare Rooms

A local, playable Godot .NET horror prototype with dark rooms, focused flashlight lighting and an organic 3D crawler: 10 connected main mansion rooms, one crawling pursuer, limited sprint stamina, hiding, doors, an escape, and a new layout on each run. Everything in this project lives under `~/Projects/NightmareRooms`, outside iCloud. The game has no network, analytics, multiplayer, or cloud-save code.

## Play

Open `outputs/Nightmare Rooms.app`. This universal Mac application includes its .NET runtime; playing it does not require installing Unity, Unreal, Godot, or a separate .NET SDK. It is a local ad-hoc signed development build, not an App Store release. Both processor architectures are packaged; gameplay was tested on this Apple M1 Mac.

Select **ENTER THE HOUSE**. Leave the seed field empty for a new house, or enter an integer to repeat a layout. Survive to room 10 and interact with the door marked **OUTSIDE**. Rooms 1–3 introduce movement and doors before encounters become eligible. Side rooms are optional dead ends.

| Control | Action |
| --- | --- |
| WASD | Walk |
| Mouse | Look |
| Shift | Sprint; uses breath/stamina |
| E | Open/close a door, hide, leave hiding, or escape |
| F | Toggle flashlight |
| Esc | Pause and release the mouse |
| F3 | Show seed, room, streaming and creature diagnostics |

Face the object and get within interaction range to see the E prompt. You must step out of a doorway before closing it. Wardrobes and draped alcoves block sight, but a creature that sees you enter can investigate that exact hiding place. Flashlight power is unlimited in this first version. There is no combat or jumping. Death ends the run; retry the same seed or choose another house.

Settings include LOW/HIGH graphics, PSX filter ON/OFF, separate MUSIC, AMBIENCE and SOUND EFFECTS switches, a TEST SOUND button, brightness, sensitivity, field of view, master volume and scare intensity. LOW graphics and PSX OFF are the defaults; existing brightness, volume and mouse preferences are preserved. PSX OFF renders at full internal resolution in both quality modes. HIGH adds 4× antialiasing and softer shadows; LOW omits antialiasing. The single flashlight casts shadows in both modes to keep walls and the creature grounded. LOW plus PSX ON uses half resolution. The sound test works while paused and respects the Effects switch and master volume. Scare intensity reduces environmental visual effects; it does not remove pursuit. There is no forced head bob or camera shake. Settings and logs are local in `~/Library/Application Support/NightmareRooms`.

Audio includes an original 48-second looping eerie score (bowed dissonant chords and sparse glass/piano notes), a separate room-tone layer, three wood footsteps, opening/closing doors, flashlight clicks, creature scrapes/breaths, distant knocks and an encounter sting. Music is ON by default; saved master volume and existing mute choices are preserved. All twelve sounds are generated locally and ship with the app. `game/Assets/Audio/README.md` lists their provenance and optional regeneration steps.

## Current creature

The original crawler now uses smooth sculpted head/torso meshes, a gaunt human face with recessed eyes, worn skin, elongated articulated limbs and five-fingered hands. Smooth motion and occasional abrupt head turns accompany stop-start pursuit. The head/torso are original locally generated GLB assets, not image billboards or downloaded characters. It is a more naturalistic game model; it remains a prototype rather than a finished cinematic asset. Bursts reach 5.25 m/s, below the player's 5.5 m/s sprint. Stillness is intentional; it does not teleport. Source: `game/Scripts/CrawlerVisual.cs`; behavior: `Monster.cs` and `src/NightmareRooms.Core/Rules.cs`.

Four crawling references are saved in `references/crawler/`, and two later face references in `references/face/`, for private design review. They are not bundled into the game or used as textures. The seven images mentioned in the older ChatGPT conversation remain unavailable; the older handoff ZIP is explicitly marked images-missing.

## Develop

Use **Godot 4.7.2 .NET**, not the standard Godot download, and **.NET SDK 8.0.425**. This project pins those versions. Unity is not required. Godot .NET fits this small C# project well: one editor, a small scene tree, fast iteration and no paid engine license. Unity is a reasonable alternative if you specifically need its ecosystem, existing assets or prior Unity experience. Unreal would mean switching the main gameplay language toward C++/Blueprints and is unnecessary for this scope.

1. Keep this folder in a local Projects directory, not an iCloud-managed Documents/Desktop directory.
2. Open `game/project.godot` with Godot .NET.
3. Build with the editor's Build button, then press F6/F5 to run the main scene/project.
4. Or run `./tools/build.sh` and `./tools/play.sh` from this folder.

The default scripts use `/Applications/Godot_mono.app` and `~/.dotnet`. Set `GODOT` to another Godot executable and `DOTNET_ROOT` to another SDK location when necessary. `game/NightmareRooms.Game.sln` is the editor/export solution; the root solution also includes tests and the engine-independent core library.

`NuGet.Config` uses `work/package-feed`, which contains locally cached Godot SDK packages and the verified NuGet downloads used for this build. `./tools/setup-packages.py` restores those caches on a fresh source checkout using official package hosts. No package cache or SDK is copied into the source ZIP. Setup/build needs downloads on a new machine; the finished app runs offline.

## Validate and export

- `./tools/build.sh`: compile the solution.
- `./tools/test.sh`: run core tests and the headless Godot collision/gameplay test.
- `./tools/test-graphics.sh`: run the same game test with real graphics, mouse capture and audio. It moves through the house automatically and closes the window afterward.
- `./tools/test-audio.sh`: real-time CoreAudio/mixer verification of the music loop, every effect type, ambience, three-channel mute isolation, master mute, pause/resume and paused preview. Does not change macOS volume or saved settings.
- `./tools/export-mac.sh`: export a universal macOS app using the matching .NET template cached at `work/export-templates/macos.zip`. The setup script can download this template on a fresh checkout.

Tests exercise topology across 1,000 seeds, deterministic fallback, RNG independence, stamina, director fairness, perception memory, crawling speed limits, actual player floor collision through all 10 main rooms, streaming, persistent doors, input routing, hiding, restart, escape and monster pursuit across several room boundaries including a turn. Mouse capture requires the graphical test; a headless test cannot validate it. Test results are evidence, not a guarantee of no bugs. See `docs/VALIDATION.md` for results and limits of this build.

## How it is built

Topology is generated once from a seed. A bounded self-avoiding grid walk guarantees a 10-room main route; up to two single-exit branches add optional exploration. A straight connected fallback is available if the attempt budget is exhausted. Room dimensions, types and decorative seeds are recorded separately. Eight room types share reserved clear navigation crosses and matching corridor openings.

Streaming instantiates one room per frame around the player and creature. The player and creature each retain their current room plus immediate neighbors. One two-edge-away encounter candidate is preloaded when needed, preserving fair spawns without loading the whole second ring. Occupied neighborhoods remain resident. Room readiness waits for physics registration; doors stay blocked until both endpoints are ready. Door state lives outside streamed nodes. A 0.75-second unloading delay avoids churn, with an absolute eight-room retention cap. AStar waypoints follow room and doorway centers; the creature uses a retained path cursor and real capsule collision.

The creature has patrol, investigate, stalk, chase, search and retreat states. Sight uses range, facing and occlusion; sound loses strength with distance, room boundaries and shut doors. Its target is its last perceived location, not the hidden player's current position. The director respects an introductory safe area, recovery time, stamina and loading readiness, and chooses occluded spawn positions outside view. Ambient sounds and small lighting changes build tension between encounters.

All room geometry, detailed surface textures, monster meshes, original music and sound effects are generated locally by code. Most overhead lights are out. Sparse warm lamps and moderate ambient fill make doors, furniture and floors readable; the wider flashlight reveals additional detail and casts shadows. Normal-map detail and anisotropic texture filtering replace the coarse pixel materials. The PSX filter is optional and off by default. Static box meshes are grouped by material to reduce draw calls. Animated grain is removed; wall panels and crossing rugs no longer share near-identical surfaces. The world viewport explicitly enables its 3D audio listener. Original synthesized music, midrange creaks, impacts, creature scrapes/breaths and ambience feed separate audio buses with a master peak limiter. The current direction is naturalistic 3D horror; the retro option is retained as an optional preference. There is no forced vertex jitter or affine distortion.

## Next phases

1. Current vertical slice: complete a short run, verify generation, controls, hiding, chase, death and escape.
2. Playtest pacing and improve the crawler's silhouette and animation with user feedback; add richer sound and additional room furniture.
3. Expand authored modular room kits, stronger horror events, accessibility/input remapping and wider hardware testing.
4. Only then consider longer runs, new enemies, keys/objectives, more advanced graphics and a signed public release.

## Originality and inventory

Do not copy Spooky's Jump Scare Mansion, Puppet Combo, or the supplied references' characters, names, maps, textures, music or distinctive designs into the game. Use broad genre ideas and create original assets. New externally sourced assets must have documented rights and attribution. Reference rights are not established; keep references out of public distributions.

- `game/`: Godot project, main scene, runtime scripts and retro shader.
- `src/NightmareRooms.Core/`: pure C# generation and gameplay rules.
- `tests/`: core tests; `game/Scripts/SmokeRunner.cs` supplies in-engine checks.
- `tools/`: setup, build, play, test and export entry points.
- `docs/`: validation, technical notes and dependency notices.
- `references/`: four crawling and two face references, private review only.
- `game/Assets/`: original head/torso GLB meshes, 512px surface/normal textures and twelve original WAV music/effect assets. Optional regeneration scripts in `tools/` require NumPy and Pillow; normal builds use the included assets.
- `outputs/`: playable app, source ZIP, AI handoff, screenshots and animation preview.
- `work/`: downloaded packages/templates, intermediate build files, logs and Claude review requests/results.

Official documentation: [Godot C# basics](https://docs.godotengine.org/en/4.7/tutorials/scripting/c_sharp/c_sharp_basics.html), [macOS export](https://docs.godotengine.org/en/4.7/tutorials/export/exporting_for_macos.html), [Godot licensing](https://godotengine.org/license/).


The latest lighting pass raises the ambient visibility floor, widens the flashlight beam, and strengthens the occasional warm lamps. Doors, furniture and the walking path remain visible outside the beam. Most ceiling lamps still remain off. Brightness preferences are preserved; no additional lights or loaded rooms were added.
