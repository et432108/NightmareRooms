using Godot;
using NightmareRooms.Core;
namespace NightmareRooms;
public partial class Monster : CharacterBody3D
{
    public Game Game=null!;
    public HuntBrain Brain=new();
    public bool Active=>Brain.State!=HuntState.Dormant;
    public HideSpot? WitnessedHiding;
    public CrawlerVisual Body=null!;
    private Vector3? noise;
    private float step,stuck,doorWait;
    private Vector3[] waypoints=[];
    private int waypointIndex,routeTarget=-1,retreatRoom=-1;
    private Vector3 previous;
    private SeedRandom patrolRandom=new(1);
    public override void _Ready()
    {
        CollisionLayer=4;CollisionMask=1;
        AddChild(new CollisionShape3D {Position=new(0,.8f,0),Shape=new CapsuleShape3D {Radius=.58f,Height=1.6f}});
        Body=new CrawlerVisual {Monster=this};AddChild(Body);
        Visible=false;GlobalPosition=new(0,-100,0);
    }
    public bool CanSeePlayer()
    {
        if(!Active)return false;
        var eye=Body.EyePosition;var aim=Game.Player.GlobalPosition+Vector3.Up*1.35f;var direction=aim-eye;
        float range=direction.Length();if(range>20 || range<.01f)return false;
        if((-GlobalBasis.Z.Normalized()).Dot(direction/range)<.08f)return false;
        using var q=PhysicsRayQueryParameters3D.Create(eye,aim,1);
        return GetWorld3D().DirectSpaceState.IntersectRay(q).Count==0;
    }
    public void Hear(Vector3 where,float loudness)
    {
        if(!Active)return;
        int from=Game.RoomAt(where),to=Game.RoomAt(GlobalPosition);var route=Game.Plan.Route(from,to);
        float loss=Math.Max(0,route.Count-1)*2;
        for(int i=1;i<route.Count;i++){var e=Game.Plan.Exits(route[i-1]).First(e=>e.Other(route[i-1])==route[i]);if(!Game.Streamer.DoorStates[e.Id].Open)loss+=4;}
        if(GlobalPosition.DistanceTo(where)+loss<loudness)noise=where;
    }
    public bool TryAppear()
    {
        int current=Game.RoomAt(Game.Player.GlobalPosition);
        var candidates=Game.Streamer.Loaded.Keys.Where(id=>Game.Streamer.IsReady(id)&&!Game.Plan.Rooms[id].Safe&&Game.Plan.Route(current,id).Count>=3)
            .OrderByDescending(id=>Game.Plan.Rooms[id].Number).ToList();
        foreach(int id in candidates)
        {
            var pos=Art.Center(Game.Plan.Rooms[id]);if(pos.DistanceTo(Game.Player.GlobalPosition)<8)continue;
            if(Game.Player.Camera.IsPositionInFrustum(pos+Vector3.Up*1.5f))continue;
            using var q=PhysicsRayQueryParameters3D.Create(Game.Player.Camera.GlobalPosition,pos+Vector3.Up*1.5f,1);
            if(GetWorld3D().DirectSpaceState.IntersectRay(q).Count==0)continue;
            ActivateAt(pos);
            // The arrival cue belongs to the creature, not to an invented player noise.
            Game.Audio.Sting(pos);return true;
        }
        return false;
    }
    // Testable activation; the director uses TryAppear's visibility and distance checks.
    public void ActivateAt(Vector3 pos)
    {
        GlobalPosition=pos+Vector3.Up*.05f;previous=GlobalPosition;Velocity=Vector3.Zero;
        Visible=true;WitnessedHiding=null;stuck=0;doorWait=0;routeTarget=-1;retreatRoom=-1;
        waypoints=[];waypointIndex=0;noise=null;Face(Game.Player.GlobalPosition);
        patrolRandom=new(SeedRandom.Derive(Game.Plan.Seed,Game.RoomAt(pos),73));
        Brain=new();Brain.Activate(new(pos.X,pos.Z));
    }
    private bool OccludedFromPlayer()
    {
        using var ray=PhysicsRayQueryParameters3D.Create(Game.Player.Camera.GlobalPosition,GlobalPosition+Vector3.Up,1);
        return GetWorld3D().DirectSpaceState.IntersectRay(ray).Count>0;
    }
    public void HideAway()
    {
        Brain.Enter(HuntState.Dormant,"Recovery");Visible=false;GlobalPosition=new(0,-100,0);Velocity=Vector3.Zero;WitnessedHiding=null;
        Game.Director.End(Game.CurrentRoom);
    }
    private static float FlatDistance(Vector3 a,Vector3 b)=>new Vector2(a.X-b.X,a.Z-b.Z).Length();
    private void Face(Vector3 target)
    {
        var flat=new Vector3(target.X,GlobalPosition.Y,target.Z);if(flat.DistanceSquaredTo(GlobalPosition)>.01f)LookAt(flat,Vector3.Up);
    }
    public override void _PhysicsProcess(double delta)
    {
        if(!Game.Playing || Game.Paused || !Active)return;
        float dt=(float)delta;int myRoom=Game.RoomAt(GlobalPosition);
        if(!Game.Streamer.IsReady(myRoom))return;
        var intended=noise??new Vector3(Brain.Target.X,GlobalPosition.Y,Brain.Target.Z);
        var pendingRoute=Game.Plan.Route(myRoom,Game.RoomAt(intended));
        // Do not age perception or encounters while the next physics boundary is loading.
        if(pendingRoute.Count>1 && !Game.Streamer.BoundaryReady(myRoom,pendingRoute[1])){Velocity=Vector3.Zero;return;}
        bool sees=CanSeePlayer() && !Game.Plan.Rooms[Game.CurrentRoom].Safe;
        Point? heard=noise.HasValue?new Point(noise.Value.X,noise.Value.Z):null;noise=null;
        var player=Game.Player.GlobalPosition;
        var target=new Vector3(Brain.Target.X,GlobalPosition.Y,Brain.Target.Z);
        if(Brain.State==HuntState.Patrol && target.DistanceTo(GlobalPosition)<.65f && !heard.HasValue)
        {
            var destinations=Game.Plan.Exits(myRoom).Select(e=>e.Other(myRoom)).Where(id=>!Game.Plan.Rooms[id].Safe).ToArray();
            if(destinations.Length==0){Brain.Enter(HuntState.Retreat,"No safe patrol route");}
            else {var next=Art.Center(Game.Plan.Rooms[destinations[patrolRandom.Int(destinations.Length)]]);Brain.PatrolTo(new(next.X,next.Z));}
        }
        Brain.Tick(dt,sees,new(player.X,player.Z),heard,target.DistanceTo(GlobalPosition)<.65f);
        if(Brain.State==HuntState.Retreat)
        {
            if(!Game.Player.Camera.IsPositionInFrustum(GlobalPosition+Vector3.Up) || OccludedFromPlayer()){HideAway();return;}
            if(retreatRoom<0)retreatRoom=Game.Plan.Rooms.Where(r=>!r.Safe && r.Id!=myRoom)
                .OrderByDescending(r=>Game.Plan.Route(Game.CurrentRoom,r.Id).Count).First().Id;
            target=Art.Center(Game.Plan.Rooms[retreatRoom]);
        }
        else target=new(Brain.Target.X,GlobalPosition.Y,Brain.Target.Z);
        if(WitnessedHiding!=null && GodotObject.IsInstanceValid(WitnessedHiding) && Game.Player.Hiding==WitnessedHiding && Brain.State!=HuntState.Retreat)
        {
            target=WitnessedHiding.Approach;
            using var approachRay=PhysicsRayQueryParameters3D.Create(GlobalPosition+Vector3.Up,target+Vector3.Up,1);
            if(GlobalPosition.DistanceTo(target)<1.1f && Brain.Age>3 && GetWorld3D().DirectSpaceState.IntersectRay(approachRay).Count==0)
            {Game.End(false,"It saw where you hid.");return;}
        }
        if(sees && player.DistanceTo(GlobalPosition)<1.3f && Brain.Age>3 && Brain.State!=HuntState.Retreat){Game.End(false,"You let it get too close.");return;}
        int targetRoom=Game.RoomAt(target);
        if(Game.Plan.Rooms[targetRoom].Safe){Brain.Enter(HuntState.Retreat,"Safe threshold");return;}
        var path=Game.Plan.Route(myRoom,targetRoom);
        if(path.Count>1 && !Game.Streamer.BoundaryReady(myRoom,path[1])){Velocity=Vector3.Zero;return;}
        if(routeTarget!=targetRoom)
        {
            // Retain a cursor through room centres and door centres, so turns cannot cut walls.
            waypoints=Game.Streamer.Navigation.GetPointPath(myRoom,targetRoom);
            waypointIndex=0;routeTarget=targetRoom;
            if(waypoints.Length>1)
            {
                var segment=waypoints[1]-waypoints[0];segment.Y=0;
                var offset=GlobalPosition-waypoints[0];offset.Y=0;
                float along=offset.Dot(segment.Normalized());
                if(along>0 && along<segment.Length() && (offset-segment.Normalized()*along).Length()<.3f)waypointIndex=1;
            }
        }
        while(waypointIndex<waypoints.Length && FlatDistance(GlobalPosition,waypoints[waypointIndex])<.35f)waypointIndex++;
        Vector3 waypoint=waypointIndex<waypoints.Length?waypoints[waypointIndex]:target;
        waypoint.Y=GlobalPosition.Y;
        foreach(var door in Game.Streamer.Doors.Values)
        {
            // Operate only a door lying immediately along this segment of the route.
            var toward=waypoint-GlobalPosition;toward.Y=0;
            var toDoor=door.GlobalPosition-GlobalPosition;toDoor.Y=0;
            if(toDoor.Length()<2.1f && toward.Length()>.01f && toDoor.Dot(toward.Normalized())>0 && !door.Passable)
            {
                if(!door.ReadyToPass){Velocity=Vector3.Zero;return;}
                doorWait+=dt;if(doorWait>.8f&&!door.State.Open){door.MonsterOpen();Game.Audio.Door(door.GlobalPosition);}
                Velocity=Vector3.Zero;return;
            }
        }
        doorWait=0;
        var direction=waypoint-GlobalPosition;direction.Y=0;
        if(direction.Length()<.15f){Velocity=Vector3.Zero;return;}
        Face(waypoint);direction=direction.Normalized();float speed=CrawlerMotion.Speed(Brain.State,Brain.Age);
        Velocity=new(direction.X*speed,IsOnFloor()?-.1f:Velocity.Y-20*dt,direction.Z*speed);MoveAndSlide();
        stuck=speed>.1f && GlobalPosition.DistanceSquaredTo(previous)<.00001f?stuck+dt:0;previous=GlobalPosition;
        if(stuck>5)Brain.Enter(HuntState.Retreat,"Could not find a clear route");
        step+=dt*speed;
        if(step>2){step=0;Game.Audio.Crawler(GlobalPosition);}
    }
}
