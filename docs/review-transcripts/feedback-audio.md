# feedback-audio

## Request

Review this narrow Godot C# fix for concrete correctness issues, in under 200 words. A 3D world lives in its own SubViewport (OwnWorld3D=true). Its Camera3D is Current=true. Previously spatial audio was silent: now SubViewport.AudioListenerEnable3D=true. Soundscape is a Node inside that world, creating AudioStreamPlayer3D children on Effects bus sent to Master. A separate AudioStreamPlayer plays ambience on Ambience bus. EnsureBus creates buses only if missing. Effects and Ambience toggle independent bus mutes; Master slider uses LinearToDb. Pausing sets StreamPaused on world players; a separate 2D preview player remains unpaused so Test Sound works in settings, still respecting Effects mute/master volume. _ExitTree stops players and clears Stream. World recreation reuses buses and applies saved settings. Master has one AudioEffectHardLimiter ceiling -1dB. Real CoreAudio test found spatial door -6.6dBFS, ambience -19.6, paused preview -12.1, muted channels -200 on Master. Does this fix the missing-listener issue and honor mute/pause? Identify any concrete defect; do not invent missing requirements. No tools.

## Response

Review timed out after 40 seconds.
