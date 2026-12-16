using Godot;
using NightmareRooms.Core;
namespace NightmareRooms;

public static class Art
{
    private static readonly Dictionary<string,StandardMaterial3D> Materials=[];
    public static StandardMaterial3D Material(string name, Color color, int pattern=0)
    {
        if(Materials.TryGetValue(name,out var found))return found;
        string surface=pattern switch {1=>"wood",2=>"wallpaper",3=>"fabric",_=>"plaster"};
        var mat=new StandardMaterial3D {
            AlbedoColor=color,AlbedoTexture=GD.Load<Texture2D>("res://Assets/Surfaces/"+surface+".png"),
            NormalEnabled=true,NormalTexture=GD.Load<Texture2D>("res://Assets/Surfaces/"+surface+"-normal.png"),NormalScale=.55f,
            Roughness=.88f,MetallicSpecular=.18f,TextureFilter=BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,Uv1Scale=new(2,2,2)};
        Materials[name]=mat; return mat;
    }
    public static StandardMaterial3D Solid(string name,Color color,bool glow=false)
    {
        if(Materials.TryGetValue(name,out var found))return found;
        var m=new StandardMaterial3D {AlbedoColor=color,Roughness=.95f};
        if(glow) {m.ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded;m.EmissionEnabled=true;m.Emission=color;}
        Materials[name]=m;return m;
    }
    public static MeshInstance3D Box(Node3D parent,Vector3 position,Vector3 size,Material material,bool collision=true)
    {
        var mesh=new MeshInstance3D {Mesh=new BoxMesh {Size=size},MaterialOverride=material,Position=position};parent.AddChild(mesh);
        if(collision) {var body=new StaticBody3D {Position=position,CollisionLayer=1,CollisionMask=0};body.AddChild(new CollisionShape3D {Shape=new BoxShape3D {Size=size}});parent.AddChild(body);}
        return mesh;
    }
    public static MeshInstance3D Cylinder(Node3D parent,Vector3 position,float radius,float height,Material mat)
    {
        var mesh=new MeshInstance3D {Mesh=new CylinderMesh {TopRadius=radius,BottomRadius=radius,Height=height,RadialSegments=6},MaterialOverride=mat,Position=position}; parent.AddChild(mesh);return mesh;
    }
    public static Label3D Sign(Node3D parent,Vector3 position,string text,int size=44)
    {
        var label=new Label3D {Text=text,Position=position,FontSize=size,PixelSize=.009f,Modulate=new Color(.9f,.78f,.55f),OutlineModulate=new Color(.06f,.04f,.03f),Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,NoDepthTest=false};parent.AddChild(label);return label;
    }
    // Only call on a static room after its children are ready. Collider/interaction
    // nodes remain in place; moving door hinges and the creature never enter here.
    public static void BatchStaticBoxes(Node3D root)
    {
        var meshes=new List<MeshInstance3D>();
        void Visit(Node node){foreach(var child in node.GetChildren()){if(child is MeshInstance3D m && m.Mesh is BoxMesh)meshes.Add(m);else Visit(child);}}
        Visit(root);
        foreach(var group in meshes.GroupBy(m=>m.MaterialOverride))
        {
            var boxes=group.ToArray();
            var multi=new MultiMesh {TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=new BoxMesh {Size=Vector3.One},InstanceCount=boxes.Length};
            var inverse=root.GlobalTransform.AffineInverse();
            for(int i=0;i<boxes.Length;i++)
            {
                var mesh=boxes[i];var box=(BoxMesh)mesh.Mesh;
                multi.SetInstanceTransform(i,inverse*mesh.GlobalTransform*new Transform3D(Basis.FromScale(box.Size),Vector3.Zero));
                mesh.GetParent().RemoveChild(mesh);mesh.QueueFree();
            }
            root.AddChild(new MultiMeshInstance3D {Multimesh=multi,MaterialOverride=group.Key});
        }
    }
    public static StandardMaterial3D Wood => Material("wood",new(.23f,.13f,.075f),1);
    public static StandardMaterial3D Brass => Solid("brass",new(.48f,.33f,.13f));
    public static StandardMaterial3D Dark => Solid("dark",new(.025f,.028f,.025f));
    public static StandardMaterial3D Carpet => Material("carpet",new(.28f,.07f,.055f),3);
    public static Vector3 Center(Room room)=>new(room.Cell.X*Mansion.Pitch,0,room.Cell.Z*Mansion.Pitch);
}
