using Godot;
namespace NightmareRooms;
public partial class Soundscape : Node
{
    public const string MusicBus="Music",AmbienceBus="Ambience",SfxBus="Effects";
    private AudioStreamWav[] footsteps=[];
    private AudioStreamWav door=null!,latch=null!,sting=null!,click=null!,scrape=null!,breath=null!,knock=null!;
    private readonly List<AudioStreamPlayer3D> voices=[];
    private AudioStreamPlayer drone=null!,music=null!,preview=null!;
    private int voice,step,crawl;
    private bool enabled=true;
    public override void _Ready()
    {
        EnsureBus(MusicBus);EnsureBus(AmbienceBus);EnsureBus(SfxBus);
        if(AudioServer.GetBusEffectCount(0)==0)AudioServer.AddBusEffect(0,new AudioEffectHardLimiter {CeilingDb=-1});
        if(DisplayServer.GetName()=="headless"){enabled=false;return;}
        footsteps=[Load("footstep-1"),Load("footstep-2"),Load("footstep-3")];
        door=Load("door-open");latch=Load("door-close");sting=Load("encounter");click=Load("flashlight-click");
        scrape=Load("crawler-scrape");breath=Load("crawler-breath");knock=Load("house-knock");
        for(int i=0;i<12;i++){var v=new AudioStreamPlayer3D {Bus=SfxBus,MaxDistance=28,UnitSize=5,VolumeDb=-6};AddChild(v);voices.Add(v);}
        preview=new AudioStreamPlayer {Bus=SfxBus,Stream=door,VolumeDb=-6};AddChild(preview);
        drone=Loop("RoomTone","room-tone",AmbienceBus,-14);
        music=Loop("Music","the-house-remembers",MusicBus,-5);
    }
    private static AudioStreamWav Load(string name)=>GD.Load<AudioStreamWav>("res://Assets/Audio/"+name+".wav")??throw new InvalidOperationException("Missing audio: "+name);
    private AudioStreamPlayer Loop(string name,string asset,string bus,float db)
    {
        var stream=Load(asset);
        stream.LoopMode=AudioStreamWav.LoopModeEnum.Forward;stream.LoopBegin=0;
        // Keep the loop endpoint inside the PCM buffer (the mixer can include its limit frame).
        stream.LoopEnd=Math.Max(0,(int)Math.Round(stream.GetLength()*stream.MixRate)-1);
        var player=new AudioStreamPlayer {Name=name,Bus=bus,Stream=stream,VolumeDb=db};AddChild(player);player.Play();return player;
    }
    private static void EnsureBus(string name)
    {
        if(AudioServer.GetBusIndex(name)>=0)return;
        int index=AudioServer.BusCount;AudioServer.AddBus();AudioServer.SetBusName(index,name);AudioServer.SetBusSend(index,"Master");
    }
    public override void _ExitTree()
    {
        if(!enabled)return;
        drone.Stop();drone.Stream=null;music.Stop();music.Stream=null;preview.Stop();preview.Stream=null;
        foreach(var v in voices){v.Stop();v.Stream=null;}
    }
    public void SetPaused(bool paused){if(!enabled)return;drone.StreamPaused=paused;music.StreamPaused=paused;foreach(var v in voices)v.StreamPaused=paused;}
    public void Volume(float value)=>AudioServer.SetBusVolumeDb(0,value<=.001f?-80:Mathf.LinearToDb(value));
    public void Channels(bool ambience,bool effects,bool score)
    {
        AudioServer.SetBusMute(AudioServer.GetBusIndex(AmbienceBus),!ambience);
        AudioServer.SetBusMute(AudioServer.GetBusIndex(SfxBus),!effects);
        AudioServer.SetBusMute(AudioServer.GetBusIndex(MusicBus),!score);
    }
    public void TestSound(){if(enabled)preview.Play();}
    public void StopEffects(){if(!enabled)return;preview.Stop();foreach(var v in voices)v.Stop();}
    private void Play(AudioStream stream,Vector3 where,float db){if(!enabled)return;var p=voices[voice++%voices.Count];p.Stream=stream;p.GlobalPosition=where;p.VolumeDb=db;p.Play();}
    public void Step(Vector3 p,bool heavy){if(enabled)Play(footsteps[step++%footsteps.Length],p,heavy?-2:-6);}
    public void Door(Vector3 p,bool open=true)=>Play(open?door:latch,p,-3);
    public void Flashlight(Vector3 p)=>Play(click,p,-3);
    public void Crawler(Vector3 p)=>Play(crawl++%3==2?breath:scrape,p,-3);
    public void Sting(Vector3 p)=>Play(sting,p,-6);
    public void Ambient(Vector3 p)=>Play(knock,p,-5);
}
