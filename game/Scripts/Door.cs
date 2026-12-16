using Godot;
using NightmareRooms.Core;
namespace NightmareRooms;
public sealed class DoorState { public bool Open; public float Angle; }
public partial class Door : Node3D,IInteractable
{
    public Game Game=null!;
    public Passage Edge=null!;
    public DoorState State=null!;
    private Node3D hinge=null!;
    private CollisionShape3D collision=null!;
    public bool ReadyToPass=>Game.Streamer.IsReady(Edge.A)&&Game.Streamer.IsReady(Edge.B);
    public bool Passable=>ReadyToPass && State.Angle>.85f;
    public string Prompt=>!ReadyToPass?"THE HOUSE IS SETTLING…":State.Open?"E  ·  CLOSE DOOR":"E  ·  OPEN DOOR";
    public override void _Ready()
    {
        hinge=new Node3D {Position=new(-1.6f,0,0)};AddChild(hinge);
        Art.Box(hinge,new(1.6f,1.55f,0),new(3.15f,3.1f,.16f),Art.Wood,false);
        Art.Box(hinge,new(1.6f,2.1f,-.095f),new(2.7f,1.35f,.06f),Art.Material("doorpanel",new(.13f,.16f,.13f),2),false);
        Art.Box(hinge,new(2.85f,1.35f,-.18f),new(.08f,.1f,.22f),Art.Brass,false);
        Art.Box(hinge,new(2.85f,1.35f,.18f),new(.08f,.1f,.22f),Art.Brass,false);
        var body=new StaticBody3D {Position=new(0,1.55f,0),CollisionLayer=1,CollisionMask=0};collision=new CollisionShape3D {Shape=new BoxShape3D {Size=new(3.2f,3.1f,.22f)}};body.AddChild(collision);AddChild(body);
        Art.Box(this,new(-1.75f,1.6f,0),new(.22f,3.4f,.3f),Art.Wood,false);Art.Box(this,new(1.75f,1.6f,0),new(.22f,3.4f,.3f),Art.Wood,false);
        Art.Box(this,new(0,3.25f,0),new(3.7f,.22f,.3f),Art.Wood,false);
        var room=Game.Plan.Rooms[Edge.B];Art.Sign(this,new(0,2.85f,.23f),room.Number>0?$"{room.Number:00}":"ANNEX",24);
        Apply();
    }
    public void Interact(Player player)
    {
        if(!ReadyToPass){Game.ShowMessage("A moment. The house is settling.");return;}
        if(State.Open && Occupied()){Game.ShowMessage("Step clear of the doorway.");return;}
        State.Open=!State.Open;Game.Noise(GlobalPosition,15);Game.Audio.Door(GlobalPosition,State.Open);
    }
    public void MonsterOpen()=>State.Open=true;
    private bool Occupied()=>Game.Player.GlobalPosition.DistanceTo(GlobalPosition)<2.3f || Game.Monster.Active && Game.Monster.GlobalPosition.DistanceTo(GlobalPosition)<2.3f;
    public override void _PhysicsProcess(double delta)
    {
        if(!Game.Playing || Game.Paused)return;
        if(!State.Open && Occupied() && State.Angle>0.1f)State.Open=true;
        float target=State.Open&&ReadyToPass?1:0;State.Angle=Mathf.MoveToward(State.Angle,target,(float)delta*1.3f);Apply();
    }
    private void Apply(){hinge.Rotation=new(0,-State.Angle*1.48f,0);collision.SetDeferred(CollisionShape3D.PropertyName.Disabled,Passable);}
}
public partial class HideSpot : Node3D,IInteractable
{
    public Game Game=null!;
    public bool Alcove;
    private Vector3 returnPosition;
    public Vector3 Approach=>ToGlobal(new(0,0,2));
    public Vector3 Inside=>ToGlobal(new(0,.02f,.1f));
    public string Prompt=>Alcove?"E  ·  HIDE BEHIND DRAPES":"E  ·  HIDE IN WARDROBE";
    public override void _Ready()
    {
        var material=Alcove?Art.Material("drape",new(.16f,.08f,.075f),2):Art.Wood;
        Art.Box(this,new(0,1.3f,-.65f),new(1.9f,2.6f,.14f),material);
        Art.Box(this,new(-.95f,1.3f,0),new(.12f,2.6f,1.4f),material);
        Art.Box(this,new(.95f,1.3f,0),new(.12f,2.6f,1.4f),material);
        Art.Box(this,new(0,2.6f,0),new(2, .12f,1.4f),material);
        // Closed front panel really blocks perception rays. Interaction animates entry as a short transition.
        Art.Box(this,new(0,1.3f,.7f),new(1.9f,2.6f,.12f),material);
        if(!Alcove)Art.Box(this,new(.25f,1.3f,.8f),new(.07f,.2f,.08f),Art.Brass,false);
    }
    public void Interact(Player player)
    {
        returnPosition=player.GlobalPosition;
        bool witnessed=Game.Monster.Active&&Game.Monster.CanSeePlayer();
        player.GlobalPosition=Inside;player.Hiding=this;player.Velocity=Vector3.Zero;
        Game.Monster.WitnessedHiding=witnessed?this:null;
        Game.Audio.Door(GlobalPosition);Game.ShowMessage("Stay quiet.  E to leave.");
    }
    public void Exit(Player player)
    {
        using var shape=new CapsuleShape3D {Radius=.3f,Height=1.8f};
        using var query=new PhysicsShapeQueryParameters3D {Shape=shape,Transform=new Transform3D(Basis.Identity,returnPosition+Vector3.Up*.98f),CollisionMask=1,Margin=.001f};
        if(GetWorld3D().DirectSpaceState.IntersectShape(query).Count>0){Game.ShowMessage("The way out is blocked.");return;}
        player.GlobalPosition=returnPosition;player.Hiding=null;Game.Monster.WitnessedHiding=null;player.Velocity=Vector3.Zero;Game.Noise(returnPosition,6);
    }
}
