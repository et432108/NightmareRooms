using Godot;
using NightmareRooms.Core;
namespace NightmareRooms;
public partial class RoomView : Node3D
{
    public Game Game=null!;
    public Room Room=null!;
    public readonly List<HideSpot> Hides=[];
    public OmniLight3D Lamp=null!;
    public float BaseLightEnergy;
    public override void _Ready()
    {
        var r=Room;Position=Art.Center(r);
        BaseLightEnergy=r.Kind==RoomKind.Entrance?.65f:r.Kind==RoomKind.Escape?.8f:r.Number>0&&r.Number%4==0?.45f:0;
        var rng=new SeedRandom(r.DecorSeed);
        float w=r.Width,d=r.Depth,h=3.8f;
        var wall=Art.Material("wall"+(int)r.Kind,r.Kind switch {
            RoomKind.Cellar=>new(.22f,.24f,.23f),RoomKind.Bedroom=>new(.30f,.24f,.25f),RoomKind.Dining=>new(.26f,.30f,.21f),RoomKind.Study=>new(.21f,.25f,.23f),_=>new(.32f,.31f,.23f)},2);
        var floor=Art.Material("floor",new(.30f,.21f,.13f),1);
        Art.Box(this,new(0,-.12f,0),new(w,.24f,d),floor);
        Art.Box(this,new(0,h+.1f,0),new(w,.2f,d),Art.Material("ceiling",new(.19f,.18f,.145f)));
        var directions=Game.Plan.Exits(r.Id).Select(e=>Game.Plan.Rooms[e.Other(r.Id)].Cell-r.Cell).ToHashSet();
        foreach(var dir in Cell.Directions)
        {
            bool side=dir.X!=0;float span=side?d:w;float depth=side?w:d;
            var wallRoot=new Node3D {Position=new(dir.X*depth/2,0,dir.Z*depth/2),Rotation=new(0,side?Mathf.Pi/2:0,0)};AddChild(wallRoot);
            if(directions.Contains(dir))
            {
                float segment=(span-3.2f)/2;
                foreach(int sign in new[]{-1,1})
                {Art.Box(wallRoot,new(sign*(1.6f+segment/2),h/2,0),new(segment,h,.22f),wall);Art.Box(wallRoot,new(sign*(1.6f+segment/2),.5f,0),new(segment,1,.30f),Art.Wood);}
                Art.Box(wallRoot,new(0,3.5f,0),new(3.2f,.6f,.22f),wall);
            }
            else {Art.Box(wallRoot,new(0,h/2,0),new(span,h,.22f),wall);Art.Box(wallRoot,new(0,.5f,0),new(span,1,.30f),Art.Wood);}
            Art.Box(wallRoot,new(0,3.6f,0),new(span,.18f,.32f),Art.Wood,false);
        }
        Art.Box(this,new(0,.015f,0),new(2.6f,.025f,d-.3f),Art.Carpet,false);
        if(directions.Any(c=>c.X!=0))Art.Box(this,new(0,.045f,0),new(w-.3f,.026f,2.6f),Art.Carpet,false);
        // Every prop is in a corner, leaving the entire axial navigation cross clear.
        float x=w/2-1.7f,z=d/2-1.7f;
        switch(r.Kind)
        {
            case RoomKind.Bedroom:
                Art.Box(this,new(x,.3f,-z),new(2.3f,.6f,2.6f),Art.Wood);
                Art.Box(this,new(x,.7f,-z),new(2.15f,.25f,2.5f),Art.Material("sheets",new(.43f,.41f,.33f),3));
                Art.Box(this,new(x,1.1f,-z-1.2f),new(2.4f,1.8f,.16f),Art.Wood);break;
            case RoomKind.Study:
                Bookcase(new(x,0,-z),rng);Bookcase(new(-x,0,-z),rng);break;
            case RoomKind.Dining:
                Table(new(x,0,-z),true);Table(new(-x,0,-z),false);break;
            case RoomKind.Storage:
                for(int i=0;i<4;i++)Art.Box(this,new(x+(i%2)*.55f,.45f+(i/2)*.8f,-z),new(.75f,.8f,.9f),Art.Material("crate",new(.32f,.25f,.15f),3));break;
            case RoomKind.Cellar:
                for(int i=0;i<3;i++) {Art.Cylinder(this,new(x,.65f,-z+i*.85f),.4f,1.3f,Art.Wood);Art.Box(this,new(-x,1.5f,-z),new(.24f,3,.24f),Art.Material("pipe",new(.21f,.23f,.21f)));}break;
            case RoomKind.Corridor:
                Table(new(x,0,-z),false);Art.Box(this,new(-x,1.1f,-z),new(1.7f,2.2f,.18f),Art.Brass);Art.Box(this,new(-x,1.1f,-z+.12f),new(1.4f,1.9f,.07f),Art.Dark,false);break;
            case RoomKind.Entrance:
                Table(new(x,0,-z),false);Art.Sign(this,new(0,2.8f,-d/2+.3f),"EVERY DOOR LEADS DEEPER",26);break;
            case RoomKind.Escape:
                var escape=new EscapeDoor {Game=Game,Position=new(x,0,-z)};AddChild(escape);break;
        }
        var hide=new HideSpot {Game=Game,Alcove=r.Id%2==0,Position=new(-x,0,z-.1f),Rotation=new(0,Mathf.Pi,0)};AddChild(hide);Hides.Add(hide);
        // Wall portrait: original abstract silhouette, never an external image.
        Art.Box(this,new(x,2.1f,d/2-.2f),new(1.4f,1.7f,.12f),Art.Brass,false);
        Art.Box(this,new(x,2.1f,d/2-.28f),new(1.2f,1.5f,.05f),Art.Material("portrait",new(.08f,.09f,.065f)),false);
        Art.Box(this,new(x,2.1f,d/2-.33f),new(.35f,.8f,.05f),Art.Solid("portraitfigure",new(.20f,.18f,.13f)),false);
        Art.Cylinder(this,new(0,3.25f,0),.035f,1.1f,Art.Brass);
        Art.Cylinder(this,new(0,2.8f,0),.65f,.11f,Art.Brass);
        for(int i=0;i<5;i++) {float a=i*Mathf.Tau/5;var pos=new Vector3(Mathf.Cos(a)*.55f,2.95f,Mathf.Sin(a)*.55f);Art.Cylinder(this,pos,.05f,.28f,Art.Solid("wax",new(.7f,.6f,.4f)));if(BaseLightEnergy>0)Art.Box(this,pos+Vector3.Up*.2f,new(.035f,.09f,.035f),Art.Solid("flame",new(.75f,.38f,.10f),true),false);}
        Lamp=new OmniLight3D {Position=new(0,2.7f,0),OmniRange=6f,LightColor=r.Kind==RoomKind.Cellar?new(.48f,.67f,.58f):new(1,.71f,.38f),LightEnergy=BaseLightEnergy,ShadowEnabled=false};AddChild(Lamp);
        Art.BatchStaticBoxes(this);
    }
    private void Table(Vector3 at,bool dining)
    {
        Art.Box(this,at+new Vector3(0,.9f,0),new(2,.14f,1.4f),Art.Wood);
        foreach(float dx in new[]{-.8f,.8f})foreach(float dz in new[]{-.5f,.5f})Art.Box(this,at+new Vector3(dx,.45f,dz),new(.12f,.9f,.12f),Art.Wood);
        Art.Cylinder(this,at+new Vector3(0,1.15f,0),.09f,.35f,Art.Brass);
        if(dining)for(int i=0;i<2;i++)Art.Cylinder(this,at+new Vector3(-.5f+i,1,0),.25f,.04f,Art.Solid("plate",new(.65f,.6f,.47f)));
    }
    private void Bookcase(Vector3 at,SeedRandom rng)
    {
        Art.Box(this,at+new Vector3(0,1.2f,0),new(2.2f,2.4f,.55f),Art.Wood);
        for(int row=0;row<3;row++)for(int i=0;i<9;i++)Art.Box(this,at+new Vector3(-.9f+i*.22f,.5f+row*.7f,.33f),new(.16f,.42f+rng.Unit()*.16f,.2f),Art.Solid("book"+i,new(.1f+i*.028f,.13f+i*.012f,.09f)),false);
    }
}
public partial class EscapeDoor : Node3D,IInteractable
{
    public Game Game=null!;
    public string Prompt=>"E  ·  LEAVE THE HOUSE";
    public override void _Ready(){Art.Box(this,new(0,1.5f,0),new(2.4f,3,.3f),Art.Material("exit",new(.26f,.38f,.29f),2));Art.Sign(this,new(0,2.4f,.3f),"OUTSIDE",35);var lamp=new OmniLight3D {Position=new(0,2,.4f),LightColor=new(.5f,.9f,.65f),LightEnergy=.35f,OmniRange=3};AddChild(lamp);}
    public void Interact(Player p)=>Game.End(true,"You found the morning.");
}
public partial class RoomStreamer : Node3D
{
    public Game Game=null!;
    public readonly Dictionary<int,RoomView> Loaded=[];
    public readonly Dictionary<int,Door> Doors=[];
    public readonly Dictionary<int,DoorState> DoorStates=[];
    private readonly Dictionary<int,ulong> born=[];
    private readonly Dictionary<int,double> lastWanted=[];
    private double clock;
    private int spawnForRoom=-1,spawnCandidate=-1;
    public int PeakResident {get;private set;}
    public int Pending {get;private set;}
    public AStar3D Navigation=new();
    public override void _ExitTree()=>Navigation.Dispose();
    public bool IsReady(int room)=>born.TryGetValue(room,out var frame)&&Engine.GetPhysicsFrames()>=frame+2;
    public override void _Ready()
    {
        foreach(var r in Game.Plan.Rooms)Navigation.AddPoint(r.Id,Art.Center(r));
        foreach(var e in Game.Plan.Passages){long id=1000+e.Id;Navigation.AddPoint(id,(Art.Center(Game.Plan.Rooms[e.A])+Art.Center(Game.Plan.Rooms[e.B]))/2);Navigation.ConnectPoints(e.A,id);Navigation.ConnectPoints(id,e.B);DoorStates[e.Id]=new();}
        Load(0);
    }
    public override void _PhysicsProcess(double delta)
    {
        if(Game.Paused)return;clock+=delta;
        int player=Game.RoomAt(Game.Player.GlobalPosition);int? monster=Game.Monster.Active?Game.RoomAt(Game.Monster.GlobalPosition):null;
        var wanted=Game.Plan.ResidentSet(player,monster);
        // Keep one distant candidate ready without loading the entire second ring.
        if(monster.HasValue){spawnForRoom=-1;spawnCandidate=-1;}
        else if(Game.Progress>=4 && !Game.Plan.Rooms[player].Safe)
        {
            if(spawnForRoom!=player)
            {
                spawnForRoom=player;
                spawnCandidate=Game.Plan.Nearby(player,2).Where(id=>!wanted.Contains(id)&&!Game.Plan.Rooms[id].Safe)
                    .OrderBy(id=>Game.Player.Camera.IsPositionInFrustum(Art.Center(Game.Plan.Rooms[id])+Vector3.Up)?1:0)
                    .ThenBy(id=>id).DefaultIfEmpty(-1).First();
            }
            if(spawnCandidate>=0)wanted.Add(spawnCandidate);
        }
        else {spawnForRoom=-1;spawnCandidate=-1;}
        if(Game.Player.Hiding!=null)wanted.Add(Game.Player.Hiding.GetParent<RoomView>().Room.Id);
        foreach(int id in wanted)lastWanted[id]=clock;
        var queue=wanted.Where(i=>!Loaded.ContainsKey(i)).OrderBy(i=>Art.Center(Game.Plan.Rooms[i]).DistanceSquaredTo(Game.Player.GlobalPosition)).ToList();Pending=queue.Count;
        if(queue.Count>0)Load(queue[0]);
        foreach(int id in Loaded.Keys.ToArray())if(!wanted.Contains(id)&&clock-lastWanted.GetValueOrDefault(id)>.75)
        Unload(id);
        while(Loaded.Count>8)
        {
            int oldest=Loaded.Keys.Where(id=>!wanted.Contains(id)).OrderBy(id=>lastWanted.GetValueOrDefault(id)).First();
            Unload(oldest);
        }
        PeakResident=Math.Max(PeakResident,Loaded.Count);
        foreach(var e in Game.Plan.Passages)
        {
            bool need=Loaded.ContainsKey(e.A)||Loaded.ContainsKey(e.B);
            if(need&&!Doors.ContainsKey(e.Id))BuildPassage(e);
            if(!need&&Doors.Remove(e.Id,out var door)){var root=door.GetParent();RemoveChild(root);root.QueueFree();}
        }
    }
    private void Unload(int id)
    {
        var node=Loaded[id];RemoveChild(node);node.QueueFree();Loaded.Remove(id);born.Remove(id);lastWanted.Remove(id);
    }
    private void Load(int id)
    {
        var room=new RoomView {Name="Room_"+id,Game=Game,Room=Game.Plan.Rooms[id]};AddChild(room);Loaded[id]=room;born[id]=Engine.GetPhysicsFrames();lastWanted[id]=clock;
    }
    private void BuildPassage(Passage edge)
    {
        var a=Game.Plan.Rooms[edge.A];var b=Game.Plan.Rooms[edge.B];var dir=b.Cell-a.Cell;bool horizontal=dir.X!=0;
        float halfA=(horizontal?a.Width:a.Depth)/2,halfB=(horizontal?b.Width:b.Depth)/2;
        var start=Art.Center(a)+new Vector3(dir.X,0,dir.Z)*halfA;
        var end=Art.Center(b)-new Vector3(dir.X,0,dir.Z)*halfB;
        float length=start.DistanceTo(end);
        var root=new Node3D {Name="Passage_"+edge.Id,Position=(start+end)/2,Rotation=new(0,horizontal?Mathf.Pi/2:0,0)};AddChild(root);
        Art.Box(root,new(0,-.12f,0),new(3.6f,.24f,length+.3f),Art.Wood);
        Art.Box(root,new(0,3.9f,0),new(3.6f,.2f,length+.3f),Art.Dark);
        foreach(int sign in new[]{-1,1})Art.Box(root,new(sign*1.7f,1.9f,0),new(.2f,3.8f,length+.3f),Art.Material("passage",new(.25f,.25f,.18f),2));
        var midpoint=(Art.Center(a)+Art.Center(b))/2;
        var door=new Door {Game=Game,Edge=edge,State=DoorStates[edge.Id],Position=root.ToLocal(midpoint)};root.AddChild(door);Doors[edge.Id]=door;
    }
    public Vector3[] Route(Vector3 from,int room)
    {
        long nearest=Navigation.GetClosestPoint(from);
        return Navigation.GetPointPath(nearest,room);
    }
    public bool BoundaryReady(int a,int b)=>IsReady(a)&&IsReady(b);
}
