# feedback-audio-short

## Request

Godot C# review, 80 words max: a world lives in SubViewport OwnWorld3D=true with Current Camera3D. Spatial AudioStreamPlayer3D was silent. Setting AudioListenerEnable3D=true fixes it: a real CoreAudio test now shows Master -6.6dBFS for door and -200 when Effects bus muted. Independent Ambience and Effects buses feed Master. Paused world players use StreamPaused; separate 2D Effects preview stays unpaused, respects mute. Any concrete flaw in this fix? No tools.

## Response

One concrete flaw: `AudioListenerEnable3D=true` on the SubViewport makes its Camera3D the **global** audio listener — Godot's AudioServer is process-wide. If any other SubViewport or the main viewport also sets this flag (or gets a Camera3D marked current later), listener ownership silently transfers, breaking your spatialization without an obvious error. Guard against this by ensuring only one viewport holds the flag at a time, especially if you instantiate multiple SubViewport worlds.

