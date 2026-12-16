# organic-transform

## Request

Review this Godot C# mesh-transform bug fix in under 100 words. A limb mesh lies along local Y from -0.5 to +0.5. To connect points a and b: delta=b-a; length=delta.Length(); basis=new Basis(new Quaternion(Vector3.Up,delta.Normalized())) * Basis.FromScale(new Vector3(1,length,1)); transform=new Transform3D(basis,(a+b)*0.5f). This replaces rotationBasis.Scaled(new Vector3(1,length,1)), which applies global-axis scale and distorted rotated arms/fingers. Endpoints are always distinct. An in-engine regression checks transformed local endpoints equal a/b for a non-axis-aligned limb. Any concrete flaw? No tools.

## Response

The fix is correct. The key insight: `rotationBasis.Scaled(v)` scales columns (post-multiply), stretching along global axes after rotation — causing shear on non-axis-aligned limbs. The replacement `new Basis(quaternion) * Basis.FromScale(v)` scales local Y *before* rotation (right-to-left evaluation), so the mesh stretches along its own axis first, then rotates cleanly. The `Quaternion(Vector3.Up, delta.Normalized())` constructor is valid for this purpose. No concrete flaw — the regression test described would correctly validate it.

