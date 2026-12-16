# Claude review record

The user authorized sharing relevant game code with Claude. Only project code and relevant behavioral descriptions were sent. No credentials or unrelated files were included. Project files remain local and outside iCloud.

Completed focused reviews:

- Waypoint dead zone: Claude agreed that advancement at 0.35m and final stopping at 0.15m resolve the prior 0.28/0.30 conflict. Actual pursuit checks pass at the crawler's new speeds.
- Hidden-player knowledge: Claude agreed with removing synthetic player noise at spawn. Patrol now selects adjacent rooms independently; only sight or actual audible events update perceived targets.
- Sight origin and mask: reviewed actual method; Claude agreed head-eye to torso rays against environment mask 1 address opaque hiding. Player collider mask 2 is excluded from occlusion rays.
- Chase direction: Claude flagged a chase-state cone bypass. It was removed; a regression test turns the chasing creature 180degrees and checks that it no longer sees a player behind it.
- Forward normalization: normalized the creature forward vector. Its visual body has independent child transforms.

A follow-up caveat incorrectly described displacement divided by its own length as unnormalized. The actual formula is `direction / direction.Length()`, with a near-zero guard; its length is 1. That mathematical claim does not justify changing the implementation. Claude acknowledged that this caveat was incorrect and withdrew it. The correction and response are retained with the other focused review transcripts in `docs/review-transcripts/` (raw requests remain in `work/reviews/`).

Broader whole-file review requests timed out without a result. They do not count as completed reviews. Agreement on these focused fixes does not establish that every source file was reviewed or that the program has no bugs. Validation remains based on compilation, automated checks and actual packaged-game runs.

## Feedback update: audio and streaming

A focused audio review initially timed out after 40 seconds. A smaller request returned a hypothetical warning about competing viewport listeners. The actual game has one world SubViewport, one current Camera3D, and no 3D camera in the root UI viewport. Restart reuses that same SubViewport. After this clarification, Claude explicitly confirmed that its caveat does not apply to this setup. No change was justified by that hypothetical concern. The real exported-app CoreAudio mixer test verifies positional output, independent mute and a paused preview.

This was a review of the supplied audio architecture/measurements, not a full source audit. Streaming bounds, static geometry batching and the shorter run were verified by local core and real-physics/windowed tests; do not claim Claude independently reviewed every change. The initial and follow-up requests/responses are retained below.

## 2026-10-18: organic model transform review

Claude reviewed the exact limb-transform construction and agreed that rotation * localScale correctly connects a Y-axis limb mesh to its joint endpoints. Its initial explanation incorrectly called Basis.Scaled column/post scaling. The installed Godot API distinguishes ScaledLocal as column/local scaling; a follow-up corrected this terminology, and Claude explicitly acknowledged the mistake. The implementation was not changed to match the erroneous explanation. An actual Godot regression now checks both endpoints of a rotated limb.

This is focused review of the transform fix, not an artistic evaluation or a full source audit. Shadow tuning, material appearance and dark-room visibility were evaluated in actual rendered captures; traversal and creature behavior were checked by the engine tests.


## Music and effects update — 2026-10-18

Claude reviewed Soundscape alone and flagged the loop endpoint and unpaused settings preview. The PCM endpoint was changed to the last valid frame, supported by Godot's mixer limit calculation ([engine source](https://github.com/godotengine/godot/blob/master/scene/resources/audio/audio_stream_wav.cpp), `AudioStreamPlaybackWAV::_mix_internal`). The preview must remain usable while gameplay is paused, so that proposal was rejected and Claude explicitly withdrew it after clarification. Both review responses are retained in review-transcripts/music-review*.txt. Runtime tests verify actual loop wrap, pause/resume, preview and mute behavior. This was a focused review, not a complete game audit or a guarantee of no bugs.
