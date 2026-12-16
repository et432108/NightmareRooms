# Architecture and extension notes

## Scene and responsibilities

`Main.tscn` creates `Game`, which owns a SubViewport world (native resolution by default, reduced only with LOW + PSX ON) and a full-resolution UI. The world contains a Player, Monster, Soundscape, and RoomStreamer. Root viewport input is forwarded explicitly to Player to avoid SubViewport input filtering. Pause is a shared gameplay flag; physics actors, director, visual animation and audio honor it. The scene tree itself continues servicing menu buttons and streaming readiness bookkeeping.

`MansionGenerator` produces immutable room/passages records using an explicit integer PRNG. Runtime Game.Plan is authoritative. Physics nodes are disposable views of those records. `DoorState` is independent of node lifetime, so unloading cannot close or reset a previously opened door. Starting a run creates a new plan, state store and world; the old world is removed and queued for free.

Navigation is a graph of room centers and door centers. Room walls and props reserve a clear axial cross. The monster keeps a waypoint cursor and only skips the starting room center if it is already aligned with the next segment. Waypoint advancement (0.35m) is wider than final stop distance (0.15m), avoiding a dead zone. A boundary must have both endpoints registered by the physics engine before it becomes passable. Capsule motion supplies real collision, not just position interpolation.

Creature eye rays originate at the articulated head. Perception has a directional cone in every state, a range limit, and geometry occlusion. Sound combines Euclidean distance with a graph/closed-door penalty. Patrol destinations come from adjacent rooms, not from the player's unobserved position. Hiding records whether entry was witnessed for that occupancy episode; leaving or entering unwitnessed clears it. Close-range capture requires sight, or a witnessed hiding place reached through a clear approach. The crawling silhouette has a 1.3m visible capture range matching its forward-reaching head and hands.

Streaming loads one room per frame. The desired set is graph radius 1 around the player and radius 1 around an active monster, plus the occupied hiding room. When the creature is dormant and encounters are eligible by progression, one non-safe candidate at graph distance 2 is also preloaded. Spawn still requires offscreen position, occlusion, distance and registered physics. Old rooms linger 0.75 seconds. A hard eight-room cap evicts only rooms outside the desired set. Connection shells remain while either endpoint is loaded; their door blocks traversal until both endpoints are ready. Desired sets were exhaustively checked across all player/monster pairs for 1,000 seeds (maximum eight active desired rooms; at most five while preparing a dormant encounter).

## Graphics and sound

Ten main rooms plus at most two side rooms form generator version 2. Rooms 1–3 and the exit are safe. PSX OFF uses full internal resolution in both quality modes. HIGH enables 4x MSAA and softer shadows; LOW avoids MSAA. Only LOW + PSX ON uses half resolution. One shadow-casting flashlight is retained in both modes. Its 32-bit shadow atlas and tuned bias reduce striped self-shadow artifacts. Most overhead lamps are off; the entrance, exit and occasional numbered rooms retain warm local light. Ambient energy is 0.32 times brightness so surfaces remain readable outside the wider flashlight beam. PSX is optional and defaults off; its grain is static. Original 512px color/normal textures use anisotropic mipmap filtering. Wainscoting extends beyond both wall faces, and crossed rugs have clear depth separation.

RoomView batches only static BoxMesh visuals by material after construction. It preserves local transforms, dimensions, collision bodies and interaction parents. Moving doors and the crawler are outside this batch. Do not introduce animated props into this batching pass without excluding them.

SubViewport.AudioListenerEnable3D is explicitly true; the current Camera3D is the listener. Soundscape pools positional effects on an Effects bus and plays original room tone on an Ambience bus and a 48-second stereo score on a Music bus. All twelve original PCM WAV assets are authored offline by tools/make-audio.py. Master volume and a single hard limiter apply to all three buses. Settings use independent bus mutes. Pause freezes world playback; a dedicated 2D test player stays usable while paused and still honors Effects mute and master volume. World recreation reuses the buses and reapplies settings. Headless tests disable playback. AudioProbe measures real CoreAudio master-bus output for every effect type, the music loop seam, three-channel isolation, master silence, pause/resume and paused preview; it does not measure physical speaker volume.

## Add a room type

1. Add the core RoomKind and a deterministic selection rule; retain the guaranteed entrance/escape and route.
2. Add visual construction to RoomView using the record's DecorSeed. Never consume topology RNG from visual code.
3. Keep collision outside the reserved central cross except for floors, ceilings and intended door gates.
4. Build colliders and visuals together; keep materials cached and room nodes owned by the RoomView.
5. Test generated layouts and physical traversal. If a prop crosses the reserved navigation area, add an explicit waypoint/route rather than relying on the creature to pass through it.

## Add an event or creature

Events must check safe rooms, encounter cooldown, current stamina and streaming readiness. A new creature should use independent state and perception rather than reading the player's location as an unconditional navigation target. Keep physical speed, anticipated capture distance, telegraph time and escape opportunities explicit and testable. Do not spawn in view or on the player's next doorway.

## Limits

This is a code-generated vertical slice, not a finished commercial game. Room furniture is deliberately simple. Sound is original synthesized music and effects, not recorded Foley or live instruments. The head and torso are original smooth implicit-surface GLB sculpts with vertex colors/normals and imported mesh LODs; limbs and hands are articulated procedurally. Animation is smooth with occasional head snaps and intentional pursuit pauses. It is not a photogrammetry scan or a production character rig. The first creature has no wall/ceiling crawling and its erratic motion never teleports. There are no keys, combat, inventory, multiplayer, checkpoints, mid-run saves or 100-room campaign. No jump or crouch is implemented. Settings are local; runs use permadeath.

The generation seed reproduces layout and decoration, not identical outcomes under different player input or frame timing. The functional checks cover two scene seeds and 1,000 logical layouts; they do not prove every emergent play path or hardware configuration. Physical side-branch entry, prolonged stress play and Intel Macs still benefit from human/hardware testing.

## Creature geometry and tooling

`tools/sculpt-crawler.py` creates original head/torso GLBs using NumPy and marching tetrahedra. No reference pixels or downloaded geometry are used. `tools/make-surfaces.py` creates seamless worn surface/normal textures using NumPy and Pillow. These tools run offline once dependencies are available; the included assets are enough for normal Godot builds. Python is not a runtime dependency.

CrawlerVisual caches imported meshes between world restarts. Fingers, limbs and joint geometry use smooth normals. A limb spans local Y = -0.5 to +0.5 and uses rotation * localScale, followed by midpoint translation. Using Basis.Scaled after rotation distorted limbs along global axes; the engine test checks both transformed endpoints. The head eye point still drives perception, independent of appearance.

The motion preview samples one image per four physics frames, with an explicit duplicate-frame guard; its GIF is 15fps while gameplay animation updates each rendered frame.


### Visibility tuning

Ambient energy is now 0.32 multiplied by the saved Brightness setting, with a neutral cool ambient color. The flashlight has a 46-degree half-angle and 20m range, while sparse room lamps use slightly stronger local pools. This replaces the previous nearly black baseline after user feedback. It adds no lights, shadow maps, or resident rooms.
