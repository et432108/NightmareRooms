# Original crawler sculpt

Head and torso are original smooth implicit surfaces generated locally by `tools/sculpt-crawler.py`; no downloaded model, reference pixels or third-party mesh is used. Head: 21,720 vertices / 43,436 triangles. Torso: 19,594 vertices / 39,176 triangles. glTF includes outward normals and linear vertex colors. Godot imports mesh LODs. The runtime adds articulated arms, legs and fingers in CrawlerVisual.cs. This is a procedurally authored game model, not a photogrammetry scan or a finished cinematic character.

The offline generator requires NumPy. Existing GLB files suffice for normal builds; Python is not required to play. Asset regeneration can use a local Python environment with NumPy installed. Keep all generated assets and caches in this project folder.
