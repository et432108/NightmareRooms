using Godot;
using NightmareRooms.Core;
using System.Text.Json;
namespace NightmareRooms;
public partial class Game : Node
{
    public Mansion Plan=null!;
    public Player Player=null!;
    public Monster Monster=null!;
    public RoomStreamer Streamer=null!;
    public HorrorDirector Director=new();
    public Soundscape Audio=null!;
    public bool Playing,Paused;
    public int CurrentRoom,Progress=1;
    private SubViewport viewport=null!;
    private SubViewportContainer container=null!;
    public bool HasAudioListener=>viewport.AudioListenerEnable3D;
    private Node3D world=null!;
    private Godot.Environment atmosphere=null!;
    private Control ui=null!,menu=null!,hud=null!,pause=null!,settings=null!;
    private Label roomLabel=null!,promptLabel=null!,messageLabel=null!,debugLabel=null!,timeLabel=null!;
    private ProgressBar staminaBar=null!;
    private ShaderMaterial overlay=null!;
    private ColorRect tint=null!;
    private LineEdit seedField=null!;
    private float runTime,messageTime,ambientPulse;
    private bool debug,smoke,capture;
    private int frames,motionFrames,lastMotionCapture=-1;
    private bool captureMotion;
    private int seed=1979;
    private readonly Dictionary<string,float> options=new() { ["brightness"]=1,["sensitivity"]=1,["fov"]=76,["effects"]=.35f,["graphics"]=0,["retro"]=0,["ambience"]=1,["music"]=1,["sfx"]=1,["volume"]=.8f,["scare"]=1 };
    private static string SavePath=>ProjectSettings.GlobalizePath("user://settings.json");
    private static readonly Dictionary<string,(float Min,float Max)> Bounds=new() { ["brightness"]=(.4f,1.8f),["sensitivity"]=(.3f,2.3f),["fov"]=(60,100),["effects"]=(0,1),["graphics"]=(0,1),["retro"]=(0,1),["ambience"]=(0,1),["music"]=(0,1),["sfx"]=(0,1),["volume"]=(0,1),["scare"]=(0,1) };
    public override void _Ready()
    {
        foreach(var pair in new Dictionary<string,Key> {{"forward",Key.W},{"back",Key.S},{"left",Key.A},{"right",Key.D},{"sprint",Key.Shift},{"interact",Key.E},{"flashlight",Key.F},{"pause",Key.Escape},{"debug",Key.F3}})
        {if(!InputMap.HasAction(pair.Key))InputMap.AddAction(pair.Key);InputMap.ActionAddEvent(pair.Key,new InputEventKey {PhysicalKeycode=pair.Value});}
        smoke=OS.GetCmdlineUserArgs().Contains("--smoke-test");capture=OS.GetCmdlineUserArgs().Contains("--capture");
        LoadSettings();
        container=new SubViewportContainer {Stretch=true,StretchShrink=2,TextureFilter=CanvasItem.TextureFilterEnum.Nearest,MouseFilter=Control.MouseFilterEnum.Ignore};container.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);AddChild(container);
        viewport=new SubViewport {HandleInputLocally=false,RenderTargetUpdateMode=SubViewport.UpdateMode.Always,OwnWorld3D=true,AudioListenerEnable3D=true,PositionalShadowAtlasSize=2048,PositionalShadowAtlas16Bits=false};container.AddChild(viewport);
        ui=new Control {MouseFilter=Control.MouseFilterEnum.Ignore};ui.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);AddChild(ui);
        var theme=new Theme {DefaultFont=new SystemFont {FontNames=["Georgia","Times New Roman"]},DefaultFontSize=22};ui.Theme=theme;
        ResetWorld(seed);
        BuildInterface();ApplySettings();
        if(smoke) {Start(seed);AddChild(new SmokeRunner {Game=this});}
        if(OS.GetCmdlineUserArgs().Contains("--audio-test")){AddChild(new AudioProbe {Game=this});}
        if(OS.GetCmdlineUserArgs().Contains("--capture-settings")){capture=true;settings.Visible=true;}
        if(OS.GetCmdlineUserArgs().Contains("--capture-dark")||OS.GetCmdlineUserArgs().Contains("--capture-unlit"))
        {capture=true;Start(seed);Player.GlobalPosition=Art.Center(Plan.Rooms[4])+Vector3.Up*.05f;Player.LookAt(Art.Center(Plan.Rooms[5])+Vector3.Up*Player.GlobalPosition.Y,Vector3.Up);Player.Flashlight.Visible=!OS.GetCmdlineUserArgs().Contains("--capture-unlit");Input.MouseMode=Input.MouseModeEnum.Visible;}
        if(OS.GetCmdlineUserArgs().Contains("--capture-play")){capture=true;Start(seed);Input.MouseMode=Input.MouseModeEnum.Visible;}
        if(OS.GetCmdlineUserArgs().Contains("--capture-monster")||OS.GetCmdlineUserArgs().Contains("--capture-motion")||OS.GetCmdlineUserArgs().Contains("--preview-monster"))
        {
            capture=!OS.GetCmdlineUserArgs().Contains("--preview-monster");Playing=false;ui.Visible=false;
            captureMotion=OS.GetCmdlineUserArgs().Contains("--capture-motion");
            if(captureMotion){System.IO.Directory.CreateDirectory(ProjectSettings.GlobalizePath("res://../work/monster-motion"));RenderingServer.FramePostDraw+=CaptureMotion;}
            Monster.ActivateAt(new Vector3(0,0,1));Monster.LookAt(new Vector3(0,Monster.GlobalPosition.Y,5),Vector3.Up);Monster.Body.Preview=true;
            Player.GlobalPosition=new(1.1f,-.12f,4.4f);Player.Camera.LookAt(new Vector3(0,.86f,1),Vector3.Up);Player.Camera.Fov=43;Player.Flashlight.Visible=true;
            atmosphere.AmbientLightEnergy=.05f;
            world.AddChild(new OmniLight3D {Position=new(-2,1.8f,0),LightColor=new(.36f,.45f,.58f),LightEnergy=.35f,OmniRange=5});
        }
    }
    private void ResetWorld(int chosen)
    {
        if(world!=null){viewport.RemoveChild(world);world.QueueFree();}
        seed=chosen;Plan=MansionGenerator.Generate(seed);Director=new();CurrentRoom=0;Progress=1;runTime=0;
        world=new Node3D {Name="Mansion"};viewport.AddChild(world);
        atmosphere=new Godot.Environment {BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new(.002f,.003f,.004f),AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new(.68f,.72f,.80f),AmbientLightEnergy=.32f,FogEnabled=true,FogLightColor=new(.006f,.008f,.011f),FogDensity=.018f,TonemapMode=Godot.Environment.ToneMapper.Filmic};
        world.AddChild(new WorldEnvironment {Environment=atmosphere});
        Audio=new Soundscape();world.AddChild(Audio);
        Player=new Player {Game=this,Position=new(0,.06f,1.8f)};world.AddChild(Player);
        Monster=new Monster {Game=this};world.AddChild(Monster);
        Streamer=new RoomStreamer {Game=this};world.AddChild(Streamer);
        var first=Plan.Rooms[1];Player.LookAt(Art.Center(first)+Vector3.Up*Player.GlobalPosition.Y,Vector3.Up);
    }
    public int RoomAt(Vector3 position)
    {
        var cell=new Cell((int)MathF.Round(position.X/Mansion.Pitch),(int)MathF.Round(position.Z/Mansion.Pitch));
        var exact=Plan.Rooms.FirstOrDefault(r=>r.Cell==cell);
        return exact?.Id??Plan.Rooms.MinBy(r=>Art.Center(r).DistanceSquaredTo(position))!.Id;
    }
    public void Start(int chosen)
    {
        Playing=false;Paused=false;ResetWorld(chosen);Playing=true;
        if(menu!=null){menu.Visible=false;pause.Visible=false;settings.Visible=false;hud.Visible=true;}
        ApplySettings();Input.MouseMode=smoke?Input.MouseModeEnum.Visible:Input.MouseModeEnum.Captured;
        ShowMessage("Reach room 10. Listen before you open a door.",6);
    }
    public void End(bool win,string reason)
    {
        if(!Playing)return;Playing=false;Paused=false;Input.MouseMode=Input.MouseModeEnum.Visible;
        hud.Visible=false;ClearMenu();
        Text(menu,win?"THE HOUSE LET GO":"THE HOUSE REMEMBERS",new(90,105),17,new(.76f,.63f,.43f));
        Text(menu,win?"DAYBREAK.":"NOT THIS\nTIME.",new(85,145),80,new(.9f,.85f,.72f));
        Text(menu,reason,new(90,355),25,new(.7f,.67f,.58f));
        Text(menu,$"ROOM {Progress:00} / 10     ·     {TimeText(runTime)}     ·     SEED {seed}",new(90,410),17,new(.57f,.57f,.49f));
        Button(menu,"TRY THIS HOUSE AGAIN",new(90,475),new(330,54),()=>Start(seed));
        Button(menu,"A DIFFERENT HOUSE",new(90,545),new(330,50),()=>Start(Random.Shared.Next()));
        menu.Visible=true;
    }
    public void ShowMessage(string text,float duration=3){if(messageLabel!=null)messageLabel.Text=text;messageTime=duration;}
    public void Noise(Vector3 where,float intensity)=>Monster.Hear(where,intensity);
    public override void _Input(InputEvent e)
    {
        if(e.IsActionPressed("pause")&&Playing){Paused=!Paused;pause.Visible=Paused;settings.Visible=false;Input.MouseMode=Paused?Input.MouseModeEnum.Visible:Input.MouseModeEnum.Captured;Audio.SetPaused(Paused);}
        if(e.IsActionPressed("debug")){debug=!debug;debugLabel.Visible=debug;}
        // Input belongs to the root viewport; the low-resolution viewport only renders.
        Player.HandleInput(e);
    }
    public override void _PhysicsProcess(double delta)
    {
        frames++;
        if(capture&&!captureMotion&&frames==180)
        {
            GD.Print("CAPTURE: ready at physics frame "+frames);RenderingServer.FramePostDraw+=CaptureOnce;
        }
        if(!Playing||Paused)return;
        float dt=(float)delta;runTime+=dt;CurrentRoom=RoomAt(Player.GlobalPosition);
        Progress=Math.Max(Progress,Plan.Rooms[CurrentRoom].Number);
        Director.Tick(dt,Monster.Active,Player.Stamina.Value);
        bool ready=Streamer.IsReady(CurrentRoom)&&Streamer.Pending==0;
        if(!smoke&&Director.CanEncounter(Progress,CurrentRoom,Plan.Rooms[CurrentRoom].Safe,ready,Player.Stamina.Value,Monster.Active))
        {if(Monster.TryAppear()){Director.Begin(CurrentRoom);ShowMessage("You are not alone.",3);}}
        if(!smoke && Director.CanAmbient && Progress>2)
        {
            var rng=new SeedRandom(SeedRandom.Derive(seed,Progress,(uint)(runTime/10)+100));
            var origin=Player.GlobalPosition+new Vector3(rng.Unit()*10-5,1,-5);
            Audio.Ambient(origin);Director.PlayedAmbient();ambientPulse=1;
        }
        ambientPulse=Math.Max(0,ambientPulse-dt);
        foreach(var r in Streamer.Loaded.Values)r.Lamp.LightEnergy=r.BaseLightEnergy*(1-ambientPulse*.15f*options["scare"])*MathF.Sqrt(options["brightness"]);
        if(messageTime>0)messageTime-=dt;else messageLabel.Text="";
        roomLabel.Text=Plan.Rooms[CurrentRoom].Number>0?$"ROOM {Plan.Rooms[CurrentRoom].Number:00}  /  10":"SIDE ROOM";
        timeLabel.Text=TimeText(runTime);
        staminaBar.Value=Player.Stamina.Value;
        promptLabel.Text=Player.Hiding!=null?"E  ·  LEAVE HIDING":Player.Focus?.Prompt??"";
        overlay.SetShaderParameter("danger",Monster.Active&&Monster.Brain.State==HuntState.Chase?.65f*options["scare"]:0);
        debugLabel.Text=$"SEED {seed} · GENERATOR {Mansion.Version}\nROOM {CurrentRoom} · {Plan.Rooms[CurrentRoom].Kind}\nRESIDENT {Streamer.Loaded.Count}/{Plan.Rooms.Count} · QUEUED {Streamer.Pending}\nMONSTER {Monster.Brain.State} · {Monster.Brain.Reason}\nTARGET {Monster.Brain.Target} · AGE {Monster.Brain.Age:F1}\nTENSION {Director.Tension:F2} · QUIET {Director.QuietTime:F1}s\nFRAME {1000/Math.Max(1,Engine.GetFramesPerSecond()):F1}ms · FPS {Engine.GetFramesPerSecond()}\nF3 closes this overlay";
    }
    private void CaptureMotion()
    {
        if(frames<30||frames%4!=0||frames==lastMotionCapture)return;
        lastMotionCapture=frames;
        using var shot=GetViewport().GetTexture().GetImage();
        shot.SavePng(ProjectSettings.GlobalizePath($"res://../work/monster-motion/frame{motionFrames++:000}.png"));
        if(motionFrames>=75){RenderingServer.FramePostDraw-=CaptureMotion;GetTree().Quit();}
    }
    private void CaptureOnce()
    {
        RenderingServer.FramePostDraw-=CaptureOnce;
        using var shot=GetViewport().GetTexture().GetImage();
        shot.SavePng(ProjectSettings.GlobalizePath("res://../outputs/"+(OS.GetCmdlineUserArgs().Contains("--capture-dark")?"dark-room":OS.GetCmdlineUserArgs().Contains("--capture-unlit")?"flashlight-off":OS.GetCmdlineUserArgs().Contains("--capture-settings")?"settings":OS.GetCmdlineUserArgs().Contains("--capture-monster")?"monster-preview":OS.GetCmdlineUserArgs().Contains("--capture-play")?"gameplay":"title-screen")+".png"));
        GetTree().Quit();
    }
    private static string TimeText(float t)=>$"{(int)t/60:00}:{(int)t%60:00}";
    private Label Text(Control parent,string text,Vector2 at,int fontSize,Color color)
    {
        var label=new Label {Text=text,Position=at,MouseFilter=Control.MouseFilterEnum.Ignore};label.AddThemeFontSizeOverride("font_size",fontSize);label.AddThemeColorOverride("font_color",color);parent.AddChild(label);return label;
    }
    private Button Button(Control parent,string title,Vector2 at,Vector2 size,Action click)
    {
        var button=new Button {Text=title,Position=at,Size=size,FocusMode=Control.FocusModeEnum.All};
        var normal=new StyleBoxFlat {BgColor=new(.08f,.085f,.067f,.95f),BorderColor=new(.44f,.39f,.27f),BorderWidthBottom=1,BorderWidthTop=1,BorderWidthLeft=1,BorderWidthRight=1,ContentMarginLeft=20,ContentMarginRight=20};
        var hover=(StyleBoxFlat)normal.Duplicate();hover.BgColor=new(.21f,.2f,.14f);hover.BorderColor=new(.78f,.66f,.42f);
        button.AddThemeStyleboxOverride("normal",normal);button.AddThemeStyleboxOverride("hover",hover);button.AddThemeStyleboxOverride("focus",hover);button.AddThemeFontSizeOverride("font_size",18);button.AddThemeColorOverride("font_color",new(.86f,.8f,.64f));button.Pressed+=click;parent.AddChild(button);return button;
    }
    private Control Panel(float alpha)
    {
        var panel=new Control();panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);ui.AddChild(panel);
        var dim=new ColorRect {Color=new(.012f,.017f,.014f,alpha),MouseFilter=Control.MouseFilterEnum.Ignore};dim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);panel.AddChild(dim);return panel;
    }
    private void ClearMenu(){foreach(var child in menu.GetChildren()){menu.RemoveChild(child);child.QueueFree();}var dim=new ColorRect {Color=new(.012f,.017f,.014f,.72f)};dim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);menu.AddChild(dim);}
    private void BuildInterface()
    {
        tint=new ColorRect {MouseFilter=Control.MouseFilterEnum.Ignore};tint.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        overlay=new ShaderMaterial {Shader=GD.Load<Shader>("res://Shaders/Retro.gdshader")};tint.Material=overlay;ui.AddChild(tint);
        hud=new Control {MouseFilter=Control.MouseFilterEnum.Ignore};hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);ui.AddChild(hud);
        roomLabel=Text(hud,"ROOM 01  /  10",new(42,30),21,new(.83f,.77f,.6f));
        Text(hud,"FIND THE WAY OUT",new(42,61),12,new(.47f,.5f,.42f));
        timeLabel=Text(hud,"00:00",new(1160,30),20,new(.68f,.66f,.54f));
        var cross=Text(hud,"·",new(636,343),25,new(.8f,.77f,.65f));
        promptLabel=Text(hud,"",new(0,485),20,new(.91f,.85f,.69f));promptLabel.Size=new(1280,40);promptLabel.HorizontalAlignment=HorizontalAlignment.Center;
        messageLabel=Text(hud,"",new(0,590),20,new(.77f,.75f,.65f));messageLabel.Size=new(1280,40);messageLabel.HorizontalAlignment=HorizontalAlignment.Center;
        Text(hud,"BREATH",new(42,640),12,new(.62f,.62f,.51f));
        staminaBar=new ProgressBar {Position=new(42,667),Size=new(190,5),MaxValue=100,Value=100,ShowPercentage=false};
        staminaBar.AddThemeStyleboxOverride("background",new StyleBoxFlat {BgColor=new(.13f,.15f,.12f)});staminaBar.AddThemeStyleboxOverride("fill",new StyleBoxFlat {BgColor=new(.62f,.64f,.47f)});hud.AddChild(staminaBar);
        Text(hud,"WASD MOVE    SHIFT RUN    E INTERACT    F LIGHT    ESC PAUSE",new(540,670),12,new(.45f,.48f,.4f));
        debugLabel=Text(hud,"",new(40,110),17,new(.8f,.95f,.7f));debugLabel.Visible=false;
        menu=Panel(.65f);
        Text(menu,"A HOUSE THAT REMEMBERS.",new(92,95),15,new(.65f,.6f,.44f));
        Text(menu,"NIGHTMARE\nROOMS",new(85,135),83,new(.88f,.83f,.69f));
        Text(menu,"Ten doors. One way out.\nSomething has learned your footsteps.",new(92,346),22,new(.63f,.65f,.55f));
        Button(menu,"ENTER THE HOUSE   →",new(92,440),new(365,58),()=>{int selected=int.TryParse(seedField.Text,out var n)?n:Random.Shared.Next();Start(selected);});
        seedField=new LineEdit {Position=new(92,518),Size=new(210,40),PlaceholderText="Random seed",MaxLength=11};seedField.AddThemeFontSizeOverride("font_size",17);menu.AddChild(seedField);
        Button(menu,"SETTINGS",new(317,518),new(140,40),()=>settings.Visible=true);
        Text(menu,"01 — 10",new(1000,108),18,new(.57f,.54f,.39f));
        Text(menu,"DON’T LOOK\nFOR TOO LONG.",new(940,525),26,new(.56f,.57f,.45f));
        Text(menu,"AN ORIGINAL PROCEDURAL HORROR EXPERIMENT",new(92,663),12,new(.42f,.46f,.38f));
        Text(menu,"HEADPHONES RECOMMENDED",new(940,663),12,new(.42f,.46f,.38f));
        pause=Panel(.86f);pause.Visible=false;
        Text(pause,"TAKE A BREATH.",new(330,170),52,new(.85f,.81f,.67f));
        Button(pause,"RETURN",new(440,290),new(370,54),()=>{Paused=false;pause.Visible=false;Input.MouseMode=Input.MouseModeEnum.Captured;Audio.SetPaused(false);});
        Button(pause,"SETTINGS",new(440,360),new(370,54),()=>settings.Visible=true);
        Button(pause,"RESTART THIS HOUSE",new(440,430),new(370,54),()=>Start(seed));
        Button(pause,"QUIT",new(440,500),new(370,54),()=>GetTree().Quit());
        settings=Panel(.98f);settings.Visible=false;Text(settings,"MAKE YOURSELF COMFORTABLE",new(255,55),32,new(.85f,.81f,.68f));
        Toggle("graphics","GRAPHICS","LOW","HIGH",new(220,125));
        Toggle("retro","PSX FILTER","OFF","ON",new(660,125));
        Toggle("ambience","AMBIENCE","OFF","ON",new(220,185));
        Toggle("sfx","SOUND EFFECTS","OFF","ON",new(660,185));
        Toggle("music","MUSIC","OFF","ON",new(220,245));
        Button(settings,"TEST SOUND",new(660,248),new(350,40),()=>{Audio.TestSound();soundHint.Text=options["sfx"]<.5f?"Turn SOUND EFFECTS on to hear the test.":options["volume"]<=.001f?"Raise Master volume to hear the test.":"Playing a door creak through your selected output.";});
        soundHint=Text(settings,"",new(220,300),16,new(.65f,.7f,.57f));
        int index=0;
        foreach(var item in new[]{("brightness","Brightness",.4f,1.8f), ("sensitivity","Mouse sensitivity",.3f,2.3f),("fov","Field of view",60f,100f),("volume","Master volume",0f,1f),("scare","Scare intensity",0f,1f)})
        {
            Text(settings,item.Item2,new(300,340+index*44),22,new(.7f,.71f,.6f));
            var slider=new HSlider {Position=new(630,344+index*44),Size=new(330,26),MinValue=item.Item3,MaxValue=item.Item4,Step=.01,Value=options[item.Item1]};settings.AddChild(slider);string key=item.Item1;
            slider.ValueChanged+=value=>{options[key]=(float)value;ApplySettings();};index++;
        }
        Text(settings,"No camera shake, forced flashing, or head bob.",new(300,568),16,new(.5f,.55f,.46f));
        Button(settings,"SAVE & RETURN",new(440,600),new(370,50),()=>{SaveSettings();settings.Visible=false;});
        hud.Visible=false;
    }
    private Label soundHint=null!;
    private void Toggle(string key,string label,string off,string on,Vector2 position)
    {
        var button=Button(settings,label+": "+(options[key]>=.5f?on:off),position,new(350,44),()=>{});
        button.Pressed+=()=>{options[key]=options[key]>=.5f?0:1;button.Text=label+": "+(options[key]>=.5f?on:off);ApplySettings();};
    }
    private void ApplySettings()
    {
        Player.Sensitivity=.0022f*options["sensitivity"];Player.Camera.Fov=options["fov"];atmosphere.AmbientLightEnergy=.32f*options["brightness"];
        Audio.Volume(options["volume"]);Audio.Channels(options["ambience"]>=.5f,options["sfx"]>=.5f,options["music"]>=.5f);
        bool high=options["graphics"]>=.5f,retro=options["retro"]>=.5f;
        container.StretchShrink=retro&&!high?2:1;
        viewport.Msaa3D=high?Viewport.Msaa.Msaa4X:Viewport.Msaa.Disabled;
        container.TextureFilter=retro?CanvasItem.TextureFilterEnum.Nearest:CanvasItem.TextureFilterEnum.Linear;
        Player.Flashlight.ShadowEnabled=true;
        Player.Flashlight.ShadowBlur=high?1.5f:1f;
        if(tint!=null)tint.Visible=retro;
        if(overlay!=null)overlay.SetShaderParameter("strength",retro?options["effects"]:0);
    }
    private void LoadSettings()
    {
        try{if(System.IO.File.Exists(SavePath)){var data=JsonSerializer.Deserialize<Dictionary<string,float>>(System.IO.File.ReadAllText(SavePath));if(data!=null)foreach(var p in data)if(options.ContainsKey(p.Key)&&float.IsFinite(p.Value))options[p.Key]=Math.Clamp(p.Value,Bounds[p.Key].Min,Bounds[p.Key].Max);}}
        catch(Exception e){GD.Print("Settings reset: "+e.Message);}
    }
    private void SaveSettings(){try{System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SavePath)!);System.IO.File.WriteAllText(SavePath,JsonSerializer.Serialize(options));}catch(Exception e){GD.Print("Could not save settings: "+e.Message);}}
}
