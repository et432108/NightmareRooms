using Godot;
using NightmareRooms.Core;
namespace NightmareRooms;
public interface IInteractable { string Prompt {get;} void Interact(Player player); }
public partial class Player : CharacterBody3D
{
    public Game Game=null!;
    public Camera3D Camera=null!;
    public SpotLight3D Flashlight=null!;
    public Stamina Stamina=new();
    public HideSpot? Hiding;
    public float Sensitivity=0.0022f;
    public bool Invert;
    private float pitch,steps;
    public IInteractable? Focus {get;private set;}
    public override void _Ready()
    {
        CollisionLayer=2;CollisionMask=1;
        AddChild(new CollisionShape3D {Position=new(0,.9f,0),Shape=new CapsuleShape3D {Radius=.28f,Height=1.8f}});
        Camera=new Camera3D {Position=new(0,1.58f,0),Current=true,Fov=76,Near=.12f,Far=75};AddChild(Camera);
        Flashlight=new SpotLight3D {Position=new(.16f,-.13f,-.12f),LightColor=new(.87f,.91f,1),LightEnergy=8f,SpotRange=20,SpotAngle=46,SpotAttenuation=.65f,ShadowEnabled=true,ShadowBias=.2f,ShadowNormalBias=2f};Camera.AddChild(Flashlight);
    }
    public void HandleInput(InputEvent e)
    {
        if(!Game.Playing || Game.Paused)return;
        if(e is InputEventMouseMotion m && Input.MouseMode==Input.MouseModeEnum.Captured)
        {
            RotateY(-m.Relative.X*Sensitivity);pitch=Math.Clamp(pitch-m.Relative.Y*Sensitivity*(Invert?-1:1),-1.3f,1.3f);Camera.Rotation=new(pitch,0,0);
        }
        if(e.IsActionPressed("flashlight")){Flashlight.Visible=!Flashlight.Visible;Game.Audio.Flashlight(Camera.GlobalPosition);}
        if(e.IsActionPressed("interact")) {if(Hiding!=null)Hiding.Exit(this); else Focus?.Interact(this);}
    }
    public override void _PhysicsProcess(double delta)
    {
        if(!Game.Playing || Game.Paused){Velocity=Vector3.Zero;return;}
        float dt=(float)delta;
        var input=Input.GetVector("left","right","forward","back");
        bool moving=input.LengthSquared()>.01f && Hiding==null;
        Stamina.Tick(dt,Input.IsActionPressed("sprint"),moving);
        if(Hiding==null)
        {
            var dir=GlobalBasis*new Vector3(input.X,0,input.Y);dir.Y=0;dir=dir.Normalized();
            float speed=Stamina.Sprinting?5.5f:3;
            Velocity=new(dir.X*speed,IsOnFloor()?-.1f:Velocity.Y-20*dt,dir.Z*speed);MoveAndSlide();
            if(moving && IsOnFloor()) {steps+=dt*speed;if(steps>1.65f){steps=0;Game.Audio.Step(GlobalPosition,Stamina.Sprinting);if(Stamina.Sprinting)Game.Noise(GlobalPosition,12);}}
            if(GlobalPosition.Y < -4) Game.End(false,"The house swallowed you.");
        }
        else Velocity=Vector3.Zero;
        Focus=null;
        var query=PhysicsRayQueryParameters3D.Create(Camera.GlobalPosition,Camera.GlobalPosition-Camera.GlobalBasis.Z*2.6f,1);
        var hit=GetWorld3D().DirectSpaceState.IntersectRay(query);
        if(hit.Count>0 && hit["collider"].AsGodotObject() is Node node)
        {
            while(node!=null) {if(node is IInteractable interact){Focus=interact;break;}node=node.GetParent();}
        }
    }
}
