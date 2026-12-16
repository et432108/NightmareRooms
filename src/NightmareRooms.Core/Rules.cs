namespace NightmareRooms.Core;
public sealed class Stamina
{
    public float Value {get; private set;}=100;
    public bool Exhausted {get; private set;}
    public bool Sprinting {get; private set;}
    private float delay;
    public void Tick(float dt,bool sprintHeld,bool moving,bool paused=false)
    {
        if(paused || dt<=0) return;
        Sprinting=sprintHeld && moving && !Exhausted && Value>0;
        if(Sprinting) { Value=Math.Max(0,Value-22*dt); delay=1; if(Value<=0) {Exhausted=true; Sprinting=false;} }
        else {float recoveryTime=Math.Max(0,dt-delay); delay=Math.Max(0,delay-dt); Value=Math.Min(100,Value+16*recoveryTime); if(Value>=20) Exhausted=false;}
    }
}
public enum HuntState { Dormant, Patrol, Investigate, Stalk, Chase, Search, Retreat }
public readonly record struct Point(float X,float Z);
public sealed class HuntBrain
{
    public HuntState State {get;private set;}=HuntState.Dormant;
    public Point Target {get;private set;}
    public string Reason {get;private set;}="Waiting";
    public float StateTime {get;private set;}
    public float Age {get;private set;}
    private float lost;
    public void Enter(HuntState state,string reason) {if(State==state)return; State=state; StateTime=0; Reason=reason;}
    public void PatrolTo(Point location){if(State==HuntState.Patrol)Target=location;}
    public void Activate(Point location) {Target=location; Age=0;lost=0;Enter(HuntState.Patrol,"A presence arrives");}
    public void Tick(float dt,bool sees,Point player,Point? sound,bool reached,bool blocked=false)
    {
        if(dt<=0 || State==HuntState.Dormant)return;
        StateTime+=dt; Age+=dt;
        if(State==HuntState.Retreat)return;
        if(blocked) {Enter(HuntState.Search,"Route blocked"); return;}
        if(sees)
        {
            Target=player; lost=0;
            if(State is HuntState.Patrol or HuntState.Investigate) Enter(HuntState.Stalk,"Movement glimpsed");
            else if(State==HuntState.Search || State==HuntState.Stalk && StateTime>1.8f) Enter(HuntState.Chase,"Visual confirmation");
        }
        else
        {
            lost+=dt;
            if(sound.HasValue && State!=HuntState.Chase) {Target=sound.Value;Enter(HuntState.Investigate,"Heard a noise");}
            if(State is HuntState.Chase or HuntState.Stalk && lost>2.5f) Enter(HuntState.Search,"Lost line of sight");
            if(State==HuntState.Investigate && (reached && !sound.HasValue || StateTime>24)) Enter(HuntState.Search,"Investigating last sound");
        }
        if(State==HuntState.Search && StateTime>7 || Age>38) Enter(HuntState.Retreat,"Interest faded");
    }
}
public sealed class HorrorDirector
{
    public float QuietTime {get;private set;}
    public float AmbientTime {get;private set;}
    public float Tension {get;private set;}
    public int LastEncounterRoom {get;private set;}=-1;
    public int Encounters {get;private set;}
    public void Tick(float dt,bool active,float stamina)
    {
        QuietTime+=dt; AmbientTime+=dt;
        float target=active?0.9f:Math.Clamp((QuietTime-12)/50,0,0.65f);
        Tension+=Math.Clamp(target-Tension,-dt*.1f,dt*.15f);
    }
    public bool CanEncounter(int progress,int currentRoom,bool safe,bool ready,float stamina,bool active) =>
        progress>=4 && !safe && ready && stamina>=35 && !active && QuietTime>=20 && currentRoom!=LastEncounterRoom;
    public void Begin(int room) {QuietTime=0;LastEncounterRoom=room;Encounters++;}
    public void End(int room) {QuietTime=0;LastEncounterRoom=room;}
    public bool CanAmbient => AmbientTime>=10;
    public void PlayedAmbient()=>AmbientTime=0;
}

public static class CrawlerMotion
{
    // Stops are intentional. Bursts remain slower than the player's 5.5 m/s sprint.
    public static float Speed(HuntState state,float time)
    {
        if(state==HuntState.Chase)
        {
            float phase=time%3f;
            return phase<.2f?0:phase<1f?5.25f:phase<2.65f?3.9f:0;
        }
        if(state==HuntState.Retreat)return 2.8f;
        return time%3.1f<.22f?0:state==HuntState.Stalk?2.5f:2.3f;
    }
}
