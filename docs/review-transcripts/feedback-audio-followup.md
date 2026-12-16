# feedback-audio-followup

## Request

Follow-up to your global-listener caveat: this game has exactly one SubViewport, one World3D and one current Camera3D. Root viewport only renders UI and has no Camera3D. Restart removes the old world and creates a new camera inside the SAME SubViewport. No other 3D listener exists. Real CoreAudio mixer, mute and pause-preview checks pass. Does your hypothetical multiple-world caveat identify a defect in this actual single-world setup? Answer under 60 words; no tools.

## Response

No. With a single SubViewport, single World3D, and no competing listener, that caveat doesn't apply. Your setup avoids the multi-world listener ambiguity entirely. If audio is misbehaving, the cause lies elsewhere—listener transform, bus routing, or stream state across restart—not multiple worlds.

