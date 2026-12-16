using Godot;
namespace NightmareRooms;
// Runs real CharacterBody3D motion against generated colliders, not just graph assertions.
public partial class SmokeRunner : Node
{
    public Game Game=null!;
    private int ticks,target=1,phase;
    private int passed;
    private int pursuitStart,pursuitEnd;
    private float stepTime;
    private readonly HashSet<int> visited=[];
    public override void _Ready(){Game.Player.SetPhysicsProcess(false);Game.Player.SetProcessInput(false);}
    private static Button FindButton(Node root,string prefix)
    {
        foreach(var child in root.GetChildren())
        {if(child is Button b&&b.Text.StartsWith(prefix,StringComparison.Ordinal))return b;var found=FindButtonOrNull(child,prefix);if(found!=null)return found;}
        throw new Exception("Missing button: "+prefix);
    }
    private static Button? FindButtonOrNull(Node root,string prefix)
    {foreach(var child in root.GetChildren()){if(child is Button b&&b.Text.StartsWith(prefix,StringComparison.Ordinal))return b;var found=FindButtonOrNull(child,prefix);if(found!=null)return found;}return null;}
    private void CheckResidentBound(){if(Game.Streamer.Loaded.Count>8)throw new Exception("More than eight resident rooms");}
    private void Check(bool condition,string what){if(!condition)throw new Exception(what);GD.Print("PASS: "+what);passed++;}
    public override void _PhysicsProcess(double delta)
    {
        try
        {
            ticks++;if(ticks>18000)throw new Exception("Smoke test timeout");
            var p=Game.Player;
            CheckResidentBound();
            if(phase==0)
            {
                if(!Game.Streamer.IsReady(1))return;
                Check(Game.Plan.Validate().Count==0,"scene uses valid connected generation");
                Check(Game.HasAudioListener,"3D viewport listens for positional sound");
                var jointA=new Vector3(.3f,1.1f,-.4f);var jointB=new Vector3(.6f,.07f,-1.2f);
                var boneTransform=CrawlerVisual.SegmentTransform(jointA,jointB);
                Check((boneTransform*(Vector3.Up*.5f)).DistanceTo(jointB)<.0001f&&(boneTransform*(Vector3.Down*.5f)).DistanceTo(jointA)<.0001f,"rotated limb reaches both joints without world-axis stretching");
                Check(Game.Streamer.Loaded[0].GetChildren().OfType<MultiMeshInstance3D>().Any(),"static room meshes are batched");
                var graphics=FindButton(Game,"GRAPHICS:");float blur=p.Flashlight.ShadowBlur;
                graphics.EmitSignal(BaseButton.SignalName.Pressed);Check(p.Flashlight.ShadowBlur!=blur,"graphics button changes shadow quality");graphics.EmitSignal(BaseButton.SignalName.Pressed);
                var retro=FindButton(Game,"PSX FILTER:");var container=Game.GetChildren().OfType<SubViewportContainer>().Single();var filter=container.TextureFilter;
                retro.EmitSignal(BaseButton.SignalName.Pressed);Check(container.TextureFilter!=filter,"PSX button changes render filtering");retro.EmitSignal(BaseButton.SignalName.Pressed);
                foreach(var channel in new[]{("MUSIC:",Soundscape.MusicBus),("AMBIENCE:",Soundscape.AmbienceBus),("SOUND EFFECTS:",Soundscape.SfxBus)})
                {var button=FindButton(Game,channel.Item1);int bus=AudioServer.GetBusIndex(channel.Item2);bool muted=AudioServer.IsBusMute(bus);button.EmitSignal(BaseButton.SignalName.Pressed);Check(AudioServer.IsBusMute(bus)!=muted,channel.Item1+" button changes its audio bus");button.EmitSignal(BaseButton.SignalName.Pressed);}
                var e=Game.Plan.Passages[0];var door=Game.Streamer.Doors[e.Id];
                var direction=(Art.Center(Game.Plan.Rooms[1])-Art.Center(Game.Plan.Rooms[0])).Normalized();
                var hit=p.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(door.GlobalPosition-direction*1.2f+Vector3.Up,door.GlobalPosition+direction*1.2f+Vector3.Up,1));
                Check(hit.Count>0,"closed door blocks a physics ray");
                phase=1;
            }
            if(phase==1)
            {
                foreach(var door in Game.Streamer.Doors.Values)door.State.Open=true;
                if(!Game.Streamer.IsReady(target))return;
                var dest=Art.Center(Game.Plan.Rooms[target]);var flat=dest-p.GlobalPosition;flat.Y=0;
                if(flat.Length()<.35f)
                {
                    Check(p.GlobalPosition.Y>-.1f,"floor holds player in room "+(target+1));
                    if(target<Game.Plan.ExitId){target++;return;}
                    phase=2;stepTime=0;return;
                }
                flat=flat.Normalized();p.Velocity=new(flat.X*5.5f,p.IsOnFloor()?-.1f:p.Velocity.Y-20*(float)delta,flat.Z*5.5f);p.MoveAndSlide();
                if(p.GlobalPosition.Y< -2)throw new Exception("Fell through generated floor");
            }
            else if(phase==2)
            {
                stepTime+=(float)delta;if(stepTime<4)return;
                Check(Game.Streamer.Loaded.Count<=8,"streaming residency stays bounded");
                Check(!Game.Streamer.Loaded.ContainsKey(0),"distant room unloads");
                p.GlobalPosition=Art.Center(Game.Plan.Rooms[5])+Vector3.Up*.05f;phase=3;stepTime=0;
            }
            else if(phase==3)
            {
                if(!Game.Streamer.IsReady(5)||Game.Streamer.Pending>0||Game.Streamer.Loaded.Keys.Any(id=>!Game.Streamer.IsReady(id)))return;
                Check(Game.Streamer.Loaded.Keys.Any(id=>!Game.Plan.Rooms[id].Safe&&Game.Plan.Route(5,id).Count==3),"one distant encounter candidate remains available with reduced streaming");
                var hide=Game.Streamer.Loaded[5].Hides[0];p.GlobalPosition=hide.ToGlobal(new Vector3(0,0,2));
                hide.Interact(p);Check(p.Hiding==hide,"hide interaction enters enclosure");
                var hit=p.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(hide.ToGlobal(new Vector3(0,1.4f,2)),p.GlobalPosition+Vector3.Up*1.4f,1));
                Check(hit.Count>0,"hiding geometry occludes sight");hide.Exit(p);Check(p.Hiding==null,"hiding can be exited");
                p.GlobalPosition=Art.Center(Game.Plan.Rooms[0])+Vector3.Up*.05f;phase=4;
            }
            else if(phase==4)
            {
                if(!Game.Streamer.IsReady(0))return;
                Check(Game.Streamer.DoorStates[0].Open,"door state persists after unload and reload");
                Game.Start(91234);Game.Player.SetPhysicsProcess(false);Game.Player.SetProcessInput(false);phase=5;
            }
            else if(phase==5)
            {
                if(!Game.Streamer.IsReady(0))return;
                Check(Game.Plan.Seed==91234,"restart replaces the run safely");
                Check(Game.Streamer.DoorStates.Values.All(d=>!d.Open),"new run resets door states");
                bool light=p.Flashlight.Visible;
                GetViewport().PushInput(new InputEventAction {Action="flashlight",Pressed=true});
                Check(p.Flashlight.Visible!=light,"root input reaches flashlight exactly once");
                GetViewport().PushInput(new InputEventAction {Action="pause",Pressed=true});
                Check(Game.Paused,"escape pauses game");
                bool pausedLight=p.Flashlight.Visible;
                GetViewport().PushInput(new InputEventAction {Action="flashlight",Pressed=true});
                Check(p.Flashlight.Visible==pausedLight,"paused input does not toggle flashlight");
                GetViewport().PushInput(new InputEventAction {Action="pause",Pressed=true});
                Input.MouseMode=Input.MouseModeEnum.Captured;float yaw=p.Rotation.Y;
                GetViewport().PushInput(new InputEventMouseMotion {Relative=new Vector2(20,0)});
                if(DisplayServer.GetName()!="headless")Check(Math.Abs(p.Rotation.Y-yaw)>.001f,"root input reaches mouse look");
                else GD.Print("SKIP: mouse capture needs graphical display; covered by graphics smoke run");
                Input.MouseMode=Input.MouseModeEnum.Visible;
                pursuitStart=Enumerable.Range(3,Game.Plan.ExitId-6).First(start=>Enumerable.Range(start,3).Select(i=>Game.Plan.Rooms[i+1].Cell-Game.Plan.Rooms[i].Cell).Distinct().Count()>1);
                pursuitEnd=pursuitStart+3;
                Game.Monster.ActivateAt(Art.Center(Game.Plan.Rooms[pursuitStart]));phase=6;stepTime=0;
            }
            else if(phase==6)
            {
                if(!Game.Streamer.IsReady(pursuitStart)||!Game.Streamer.IsReady(pursuitStart+1))return;
                Game.Monster.Hear(Art.Center(Game.Plan.Rooms[pursuitEnd]),1000);phase=7;
            }
            else if(phase==7)
            {
                stepTime+=(float)delta;
                var m=Game.Monster;visited.Add(Game.RoomAt(m.GlobalPosition));
                if(ticks%120==0)GD.Print($"PURSUIT {stepTime:F1}s room {Game.RoomAt(m.GlobalPosition)} pos {m.GlobalPosition} {m.Brain.State} age {m.Brain.Age:F1}: {m.Brain.Reason}");
                if(stepTime>36)throw new Exception($"Monster pursuit stalled: {m.GlobalPosition}, state {m.Brain.State}, room {Game.RoomAt(m.GlobalPosition)}");
                if(m.GlobalPosition.DistanceTo(Art.Center(Game.Plan.Rooms[pursuitEnd]))>.6f)return;
                Check(Enumerable.Range(pursuitStart,4).All(visited.Contains),"monster navigates three room boundaries including a turn through real collision");
                Check(Game.Plan.Route(pursuitStart,pursuitEnd).Zip(Game.Plan.Route(pursuitStart,pursuitEnd).Skip(1)).All(pair=>Game.Streamer.DoorStates[Game.Plan.Exits(pair.First).First(e=>e.Other(pair.First)==pair.Second).Id].Open),"monster opens every closed door along pursuit route");
                var age=m.Brain.Age;Game.Paused=true;stepTime=age;phase=8;
            }
            else if(phase==8)
            {
                Check(Game.Monster.Brain.Age==stepTime,"pause freezes monster perception clock");Game.Paused=false;
                Game.Monster.HideAway();p.GlobalPosition=Art.Center(Game.Plan.Rooms[pursuitEnd])+Vector3.Up*.05f;phase=9;
            }
            else if(phase==9)
            {
                if(!Game.Streamer.IsReady(pursuitEnd))return;
                var hide=Game.Streamer.Loaded[pursuitEnd].Hides[0];p.GlobalPosition=hide.Approach;
                Game.Monster.WitnessedHiding=hide;hide.Interact(p);
                Check(Game.Monster.WitnessedHiding==null,"unseen hide entry clears stale witnessed memory");hide.Exit(p);
                p.GlobalPosition=Art.Center(Game.Plan.Rooms[pursuitEnd])+Vector3.Up*.05f;
                var m=Game.Monster;m.ActivateAt(Art.Center(Game.Plan.Rooms[pursuitEnd])+Vector3.Right*2);
                var at=new NightmareRooms.Core.Point(p.GlobalPosition.X,p.GlobalPosition.Z);
                m.Brain.Tick(3.1f,true,at,null,false);m.Brain.Tick(2,true,at,null,false);
                Check(m.CanSeePlayer(),"creature eye ray sees exposed player ahead");
                var away=m.GlobalPosition+(m.GlobalPosition-p.GlobalPosition);away.Y=m.GlobalPosition.Y;m.LookAt(away,Vector3.Up);
                Check(!m.CanSeePlayer(),"chasing creature cannot see through the back of its head");
                var toward=p.GlobalPosition;toward.Y=m.GlobalPosition.Y;m.LookAt(toward,Vector3.Up);
                stepTime=0;phase=10;
            }
            else if(phase==10)
            {
                stepTime+=(float)delta;
                if(Game.Playing){if(stepTime>4)throw new Exception("Close-range visible creature did not capture player");return;}
                Check(!Game.Playing,"visible creature captures the player through gameplay collision range");
                Game.Start(1979);Game.Player.SetPhysicsProcess(false);Game.Player.GlobalPosition=Art.Center(Game.Plan.Rooms[Game.Plan.ExitId])+Vector3.Up*.05f;phase=11;
            }
            else if(phase==11)
            {
                if(!Game.Streamer.IsReady(Game.Plan.ExitId))return;
                var exit=Game.Streamer.Loaded[Game.Plan.ExitId].GetChildren().OfType<EscapeDoor>().Single();exit.Interact(Game.Player);
                Check(!Game.Playing,"generated escape door completes run");phase=12;
            }
            else if(phase==12)
            {
                GD.Print($"SMOKE PASSED: {passed} checks in {ticks} physics ticks");GetTree().Quit(0);phase=13;
            }
        }
        catch(Exception e){GD.PushError("SMOKE FAILED: "+e);GetTree().Quit(1);SetPhysicsProcess(false);}
    }
}
