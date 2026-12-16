using Godot;
namespace NightmareRooms;
// Real-time mixer check: a headless dummy driver cannot establish audible output.
public partial class AudioProbe : Node
{
    public Game Game=null!;
    private static readonly string[] Names=["music","ambience","spatial door","muted effects","paused settings test","all channels muted","flashlight","crawler scrape","door latch","footstep","crawler breath","house knock","encounter","master muted","music loop boundary","paused world","resumed music"];
    private readonly System.Diagnostics.Stopwatch clock=new();
    private readonly float[] peaks=Enumerable.Repeat(-200f,Names.Length).ToArray();
    private readonly List<double> frameTimes=[];
    private int phase=-1;
    private double phaseStarted;
    private int drawCalls;
    private bool fired;
    public override void _Ready()
    {
        if(DisplayServer.GetName()=="headless"||AudioServer.GetDriverName()=="Dummy")
        {GD.PushError("AUDIO FAILED: requires a real window and audio driver");GetTree().Quit(1);return;}
        clock.Start();GD.Print("AUDIO DRIVER: "+AudioServer.GetDriverName());
    }
    public override void _Process(double delta)
    {
        if(!clock.IsRunning)return;
        try
        {
            double now=clock.Elapsed.TotalSeconds;
            if(phase<0){if(now<1)return;Next(now);}
            double age=now-phaseStarted;
            // Let the previous mixer buffer settle, then trigger even very short clicks.
            if(age>.25&&!fired){fired=true;Cue();}
            if(age>.12)
            {
                peaks[phase]=Math.Max(peaks[phase],Math.Max(AudioServer.GetBusPeakVolumeLeftDb(0,0),AudioServer.GetBusPeakVolumeRightDb(0,0)));
                frameTimes.Add(delta*1000);
                drawCalls=Math.Max(drawCalls,(int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame));
            }
            if(age<1.5)return;
            if(phase==14&&Game.Audio.GetNode<AudioStreamPlayer>("Music").GetPlaybackPosition()>3)throw new Exception("Music failed to wrap to its loop start");
            if(phase<Names.Length-1){Next(now);return;}
            for(int i=0;i<peaks.Length;i++)GD.Print($"AUDIO {Names[i]}: {peaks[i]:F1} dBFS");
            if(!Game.HasAudioListener)throw new Exception("3D listener disabled");
            var silent=new[]{3,5,13,15};
            for(int i=0;i<peaks.Length;i++)
                if(silent.Contains(i)){if(peaks[i]>-65)throw new Exception(Names[i]+" leaks into output");}
                else if(peaks[i]<-45||peaks[i]>=0)throw new Exception(Names[i]+" is silent/too quiet or clipping");
            frameTimes.Sort();
            GD.Print($"RENDER sample: median {frameTimes[frameTimes.Count/2]:F2} ms, p95 {frameTimes[(int)(frameTimes.Count*.95)]:F2} ms, max draw calls {drawCalls}, resident rooms {Game.Streamer.Loaded.Count}");
            GD.Print("AUDIO PASSED: music loop, all effect types, ambience, three independent mutes, master mute, pause/resume and paused preview");
            clock.Stop();Game.Audio.StopEffects();GetTree().Quit();
        }
        catch(Exception e){GD.PushError("AUDIO FAILED: "+e.Message);clock.Stop();GetTree().Quit(1);}
    }
    private void Next(double now)
    {
        phase++;phaseStarted=now;fired=false;Game.Audio.StopEffects();Game.Audio.Volume(phase==13?0:.8f);Game.Audio.SetPaused(false);
        Game.Audio.Channels(phase is 1 or 13 or 15,phase is 2 or 4 or >=6 and <=13,phase is 0 or >=13);
        if(phase is 4 or 15)Game.Audio.SetPaused(true);
        if(phase==14)Game.Audio.GetNode<AudioStreamPlayer>("Music").Seek(47.5f);
    }
    private void Cue()
    {
        var p=Game.Player.Camera.GlobalPosition-Game.Player.Camera.GlobalBasis.Z*1.5f;
        switch(phase)
        {
            case 2:case 3:case 5:case 13:Game.Audio.Door(p);break;
            case 4:Game.Audio.TestSound();break;
            case 6:Game.Audio.Flashlight(p);break;
            case 7:Game.Audio.Crawler(p);break;
            case 8:Game.Audio.Door(p,false);break;
            case 9:Game.Audio.Step(p,false);break;
            case 10:Game.Audio.Crawler(p);Game.Audio.StopEffects();Game.Audio.Crawler(p);break;
            case 11:Game.Audio.Ambient(p);break;
            case 12:Game.Audio.Sting(p);break;
        }
    }
}
