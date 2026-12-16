# Original audio

All twelve WAV files were synthesized locally for Nightmare Rooms by `tools/make-audio.py`. No downloaded recordings, sampled commercial music or copied melodies are used. These project-original assets may be edited and used with this project. Retain third-party notices for the engine and dependencies separately.

- `the-house-remembers.wav`: 48-second stereo musical loop with dissonant bowed chord swells and a sparse glass/piano phrase with echoes. Music bus, enabled by default.
- `room-tone.wav`: 12-second mono air/room drone loop, separate Ambience bus.
- `footstep-1/2/3.wav`: alternating wood impacts for walking/running.
- `door-open.wav`, `door-close.wav`: hinge creak and closing impact/latch.
- `flashlight-click.wav`: short switch click.
- `crawler-scrape.wav`, `crawler-breath.wav`: positional creature movement sounds.
- `encounter.wav`: brief dissonant encounter sting.
- `house-knock.wav`: distant director-triggered knocks.

All assets are 32 kHz, 16-bit PCM. Loops are configured by Soundscape after import; periodic synthesis avoids an abrupt waveform jump at the seam. Sound effects have short endpoint fades. The generator requires NumPy, but playing/building the committed assets does not. Run the generator from any directory using a Python installation with NumPy, then let Godot reimport the WAVs.

Music, ambience and sound effects have independent ON/OFF switches. Master volume applies to all three. Pause freezes world playback; TEST SOUND remains available through the Effects bus. A master limiter provides headroom protection. Tests measure the actual CoreAudio mixer, not physical speaker loudness.
