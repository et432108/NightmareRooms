using Godot;
namespace NightmareRooms;

// Original smooth sculpt with articulated anatomy. Reference images are never textures.
public partial class CrawlerVisual : Node3D
{
    public Monster Monster=null!;
    public bool Preview;
    public Vector3 EyePosition=>head.ToGlobal(new Vector3(0,.042f,-.19f));
    private Node3D chest=null!,head=null!;
    private MeshInstance3D neck=null!;
    private readonly List<(MeshInstance3D Upper,MeshInstance3D Lower,Node3D Hand,MeshInstance3D Elbow)> limbs=[];
    private float clock,travel;
    private StandardMaterial3D skin=null!,dark=null!,tooth=null!;
    private static readonly Dictionary<string,Mesh> Sculpts=[];
    public override void _Ready()
    {
        skin=new StandardMaterial3D {AlbedoColor=Colors.White,VertexColorUseAsAlbedo=true,Roughness=.83f,MetallicSpecular=.18f,Uv1Triplanar=true,Uv1Scale=new(4,4,4),NormalEnabled=true,NormalTexture=GD.Load<Texture2D>("res://Assets/Surfaces/plaster-normal.png"),NormalScale=.20f};
        dark=new StandardMaterial3D {AlbedoColor=new(.018f,.009f,.008f),Roughness=1,MetallicSpecular=0};
        tooth=new StandardMaterial3D {AlbedoColor=new(.32f,.28f,.20f),Roughness=.55f};
        chest=new Node3D();AddChild(chest);chest.AddChild(new MeshInstance3D {Mesh=Sculpt("torso"),MaterialOverride=skin});
        head=new Node3D();AddChild(head);head.AddChild(new MeshInstance3D {Mesh=Sculpt("head"),MaterialOverride=skin});
        neck=Bone(this,.075f,.12f);
        // The sockets are carved into the mesh. Small dull eyeballs sit inside them,
        // with dark pupils and no emissive glowing dots or oversized teeth.
        foreach(int sign in new[]{-1,1})
        {
            var eye=new StandardMaterial3D {AlbedoColor=sign<0?new(.035f,.028f,.021f):new(.012f,.010f,.008f),Roughness=.65f,MetallicSpecular=.10f};
            Ellipsoid(head,new(sign*.072f,.042f,-.122f),new(.016f,.011f,.012f),eye);
            Ellipsoid(head,new(sign*.072f,.042f,-.135f),new(.007f,.007f,.003f),dark);
        }
        Ellipsoid(head,new(.004f,-.197f,-.06f),new(.025f,.060f,.015f),dark);
        for(int i=0;i<4;i++)
        {
            float x=-.028f+i*.019f;
            var t=new MeshInstance3D {Mesh=new CylinderMesh {TopRadius=.005f,BottomRadius=.007f,Height=.022f+(i%2)*.008f,RadialSegments=10},MaterialOverride=tooth,Position=new(x,-.17f,-.124f),Rotation=new(.25f,0,(i-1.5f)*.10f)};
            head.AddChild(t);
        }
        for(int i=0;i<4;i++)
        {
            bool front=i<2;var upper=Bone(this,front?.055f:.07f,front?.095f:.13f);
            var lower=Bone(this,.035f,front?.061f:.075f);
            var elbow=Ellipsoid(this,Vector3.Zero,new(.065f,.07f,.064f),skin,true);
            var hand=new Node3D();AddChild(hand);
            Ellipsoid(hand,Vector3.Zero,new(.082f,.042f,front?.13f:.16f),skin,true);
            for(int f=0;f<5;f++)
            {
                float x=(f-2)*.035f;
                float length=(front?.28f:.18f)*(f==0?.63f:f==4?.74f:1);
                Vector3 a=new Vector3(x,0,-.07f),b=new Vector3(x*1.28f,-.012f,-.07f-length*.58f),c=new Vector3(x*1.48f,-.035f,-.07f-length);
                Segment(Bone(hand,.012f,.019f),a,b);Segment(Bone(hand,.008f,.012f),b,c);
                Ellipsoid(hand,c+new Vector3(0,.006f,.009f),new(.008f,.004f,.018f),tooth);
            }
            limbs.Add((upper,lower,hand,elbow));
        }
        Pose(0,0);
    }
    private static Mesh Sculpt(string name)
    {
        if(Sculpts.TryGetValue(name,out var cached))return cached;
        var scene=GD.Load<PackedScene>("res://Assets/Crawler/"+name+".glb").Instantiate();
        Mesh? Find(Node n){if(n is MeshInstance3D m)return m.Mesh;foreach(var c in n.GetChildren()){var found=Find(c);if(found!=null)return found;}return null;}
        var mesh=Find(scene)??throw new InvalidOperationException("Missing sculpt: "+name);Sculpts[name]=mesh;scene.Free();return mesh;
    }
    public override void _Process(double delta)
    {
        if(!Preview && (!Monster.Game.Playing || Monster.Game.Paused))return;
        float dt=(float)delta;clock+=dt;
        float speed=Preview?NightmareRooms.Core.CrawlerMotion.Speed(NightmareRooms.Core.HuntState.Chase,clock):new Vector2(Monster.Velocity.X,Monster.Velocity.Z).Length();
        travel+=dt*speed*1.65f;
        // Smooth movement with occasional abrupt head turns, not whole-body low-FPS jitter.
        Pose(travel,speed);
    }
    private void Pose(float stride,float speed)
    {
        float moving=Math.Clamp(speed/2,0,1),sway=MathF.Sin(stride)*.018f*moving;
        chest.Position=new(sway,1.06f+MathF.Sin(clock*1.7f)*.008f,-.03f);
        chest.Rotation=new(-.06f,0,MathF.Sin(stride)*.022f*moving);
        head.Position=new(sway*.5f,.77f+MathF.Sin(stride*2)*.009f*moving,-.77f);
        float eventTime=clock%6.7f;
        float snap=eventTime>4.7f&&eventTime<5.1f?MathF.Sin((eventTime-4.7f)/.4f*MathF.PI)*.36f:0;
        head.Rotation=new(-.06f,MathF.Sin(clock*.47f)*.07f+snap*.4f,-.09f+snap);
        Segment(neck,chest.Position+new Vector3(0,-.10f,-.52f),head.Position+new Vector3(0,-.03f,.10f));
        for(int i=0;i<4;i++)
        {
            int sign=i%2==0?-1:1;bool front=i<2;
            float phase=(stride+(i==0||i==3?0:MathF.PI))%Mathf.Tau/Mathf.Tau;
            float swing=phase<.68f?1-phase/.68f*2:-MathF.Cos((phase-.68f)/.32f*MathF.PI);
            float lift=phase<.68f?0:MathF.Sin((phase-.68f)/.32f*MathF.PI)*.16f*moving;
            var root=chest.Position+new Vector3(sign*(front?.29f:.20f),front?-.02f:-.08f,front?-.32f:.60f);
            var foot=new Vector3(sign*(front?.52f:.39f),.065f+lift,(front?-.93f:.65f)+swing*.28f*moving);
            var bend=new Vector3(sign*(front?.60f:.48f),front?.54f:.50f,(front?-.32f:1.04f)+swing*.08f*moving);
            Segment(limbs[i].Upper,root,bend);Segment(limbs[i].Lower,bend,foot);
            limbs[i].Elbow.Position=bend;
            limbs[i].Hand.Position=foot;limbs[i].Hand.Rotation=new(0,sign*(front?-.12f:.2f),0);
        }
    }
    private MeshInstance3D Ellipsoid(Node3D parent,Vector3 position,Vector3 scale,Material material,bool colored=false)
    {
        var mesh=new SphereMesh {Radius=1,Height=2,RadialSegments=20,Rings=12};
        var m=new MeshInstance3D {Mesh=mesh,Position=position,Scale=scale,MaterialOverride=material};
        if(colored)m.MaterialOverride=new StandardMaterial3D {AlbedoColor=new Color(.59f,.54f,.48f).SrgbToLinear(),Roughness=.79f,MetallicSpecular=.24f};
        parent.AddChild(m);return m;
    }
    private MeshInstance3D Bone(Node3D parent,float end,float start)
    {
        using var surface=new SurfaceTool();surface.Begin(Mesh.PrimitiveType.Triangles);
        const int rings=12,sides=16;
        Vector3 Point(int y,int x)
        {
            float t=y/(float)rings,a=x*Mathf.Tau/sides;
            float r=Mathf.Lerp(start,end,t)*(1+.14f*MathF.Sin(t*MathF.PI*2)-.12f*MathF.Exp(-MathF.Pow((t-.8f)*8,2)));
            return new(MathF.Cos(a)*r,t-.5f,MathF.Sin(a)*r*.85f);
        }
        void Vertex(Vector3 p)
        {
            float shade=.96f+.04f*MathF.Sin(p.Y*41+p.X*83);
            surface.SetColor(new Color(.59f*shade,.54f*shade,.48f*shade).SrgbToLinear());
            surface.SetSmoothGroup(0);surface.AddVertex(p);
        }
        for(int y=0;y<rings;y++)for(int x=0;x<sides;x++)
        {
            var a=Point(y,x);var b=Point(y,x+1);var c=Point(y+1,x);var d=Point(y+1,x+1);
            Vertex(a);Vertex(b);Vertex(c);Vertex(b);Vertex(d);Vertex(c);
        }
        surface.GenerateNormals();surface.Index();var m=new MeshInstance3D {Mesh=surface.Commit(),MaterialOverride=skin};parent.AddChild(m);return m;
    }
    internal static Transform3D SegmentTransform(Vector3 a,Vector3 b)
    {
        var delta=b-a;float length=delta.Length();
        return new Transform3D(new Basis(new Quaternion(Vector3.Up,delta.Normalized()))*Basis.FromScale(new Vector3(1,length,1)),(a+b)*.5f);
    }
    private static void Segment(MeshInstance3D bone,Vector3 a,Vector3 b)=>bone.Transform=SegmentTransform(a,b);
}
