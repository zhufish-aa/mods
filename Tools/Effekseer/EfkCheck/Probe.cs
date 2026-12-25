using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using Aftertides.Effects;
using FX=Aftertides.Effects.EffectManager;

namespace EfkCheck;

public sealed class EfkCheck : Mod {}

public sealed class Recorder : GlobalProjectile
{
    public override void OnHitNPC(Projectile projectile,NPC target,NPC.HitInfo hit,int damageDone)
    {
        if(projectile.ModProjectile is Spark)Probe.Current?.Hit(target,projectile);
    }
}

public sealed class Probe : ModSystem
{
    const BindingFlags Flags=BindingFlags.Static|BindingFlags.NonPublic;
    static readonly string Root=Environment.GetEnvironmentVariable("AT_EFK_CHECK");
    static bool Quick=>Environment.GetEnvironmentVariable("AT_EFK_QUICK")=="1";
    bool enabled;
    readonly bool samples=Environment.GetEnvironmentVariable("AT_EFK_SAMPLES")=="1";
    readonly bool comparison=Environment.GetEnvironmentVariable("AT_EFK_COMPARISON")=="1";
    readonly string catalog=Environment.GetEnvironmentVariable("AT_EFK_CATALOG");
    readonly bool worldCamera=Environment.GetEnvironmentVariable("AT_EFK_WORLD_CAMERA")=="1";
    Color backdrop;
    bool Catalog=>!string.IsNullOrEmpty(catalog);
    string[] shots;
    int nextShot,shotIndex;
    EffectInstance currentShot;
    readonly bool reload=Environment.GetEnvironmentVariable("AT_EFK_RELOAD")=="1";
    bool resizeCheck;
    int hits;
    public static Probe Current;
    public void Hit(NPC target,Projectile p)
    {
        if(!enabled||target!=boss)return;
        hits++;
        FX.Play("Flux/Spray",target.Center,EffectRenderLayer.FrontPlayers,seed:p.identity).SetScale(.4f);
    }
    readonly bool diagnostics=Environment.GetEnvironmentVariable("AT_EFK_DIAGNOSTICS")=="1";
    int frame=-50,drawn=-1;
    Process encoder;
    Color[] pixels;
    StreamWriter audit;
    Projectile trail;
    Vector2 previous;
    Vector2 origin;
    NPC boss;
    delegate void OldDraw(string name,int frame,Vector2 origin,Vector2 axis,Vector2 scale,float opacity,ReadOnlySpan<Vector2> offset,float tip);
    OldDraw prism;
    static void Set(string field,object value)=>typeof(EffectDebug).GetField(field,Flags).SetValue(null,value);
    public override void Load()
    {
        if(comparison&&!Main.dedServ)On_Main.DrawDust+=ClearTestScene;
    }
    void ClearTestScene(On_Main.orig_DrawDust orig,Main self)
    {
        // Clear after NPCs, players and ambient leaves, immediately before the
        // foreground effect. Let the normal renderer composite against this RTV.
        if(enabled&&frame>=0&&frame<240)
            Main.instance.GraphicsDevice.Clear((frame/30) switch {
                0 or 2 => new Color(14,25,36), 3 or 4 => Color.Black, _=>new Color(83,65,84)});
        orig(self);
    }
    public override void PostSetupContent()
    {
        if(reload&&Environment.GetEnvironmentVariable("AT_EFK_RETURN")=="1"){
            int dlls=Process.GetCurrentProcess().Modules.Cast<ProcessModule>().Count(m=>m.FileName.Contains("AftertidesFX"));
            File.AppendAllText(Path.Combine(Root,"cycles.txt"),$"Loaded native bridges before reinitialization={dlls}"+Environment.NewLine);
        }
        if(!Main.dedServ)FX.RegisterPack(Mod,"Sample.efkpack","Sample",13);
    }
    public override void PostWorldLoad()
    {
        if(Root==null||!Path.GetFullPath(Main.SavePath).TrimEnd('\\').Equals(
            Path.GetFullPath(Environment.GetEnvironmentVariable("AT_EFK_SAVE")),StringComparison.OrdinalIgnoreCase))return;
        enabled=true;Current=this;
        if(Main.dedServ){
            bool ok=!FX.Play("Fang/LavaFang",Vector2.Zero).IsAlive()&&!Process.GetCurrentProcess().Modules
                .Cast<ProcessModule>().Any(m=>m.FileName.Contains("AftertidesFX"));
            File.WriteAllText(Path.Combine(Root,"dedicated.txt"),$"World={Main.worldName} server={Main.dedServ} no native load and Play inert={ok}");
            EndCheck(ok?0:2);
        }
        if(reload){
            Main.OnPostDraw+=CheckReload;
            return;
        }
        Main.OnPostDraw+=Capture;
        audit=new StreamWriter(Path.Combine(Root,"frames.csv")){AutoFlush=true};
        audit.WriteLine("tick,width,height,instances,particles,drawCalls,cpuUpdateMs,cpuRenderMs,gpuDelayedMs,screenX,screenY,zoom,bossSpeed,gravDir");
        prism=typeof(LavaFang).Assembly.GetType("Aftertides.TideFX").GetMethod("Prism",Flags).CreateDelegate<OldDraw>();
    }
    public override void Unload()
    {
        if(comparison&&!Main.dedServ)On_Main.DrawDust-=ClearTestScene;
        Main.OnPostDraw-=Capture;Main.OnPostDraw-=CheckReload;Current=null;
    }
    void CheckReload(GameTime time)
    {
        if(!enabled||frame<8||Main.gameMenu)return;
        Main.OnPostDraw-=CheckReload;
        bool second=Environment.GetEnvironmentVariable("AT_EFK_RETURN")=="1";
        string message=$"After reload={second} world={Main.worldName} instances={FX.Instances} draws={FX.DrawCalls} target={FX.Target}";
        File.AppendAllText(Path.Combine(Root,"cycles.txt"),message+Environment.NewLine);
        if(FX.DrawCalls==0){EndCheck(9);return;}
        if(second){
            GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
            var old=(WeakReference)AppContext.GetData("AT_TestOldContext");
            File.AppendAllText(Path.Combine(Root,"cycles.txt"),$"Old mod context still alive={old.IsAlive}"+Environment.NewLine);
            EndCheck(0);
            return;
        }
        AppContext.SetData("AT_TestOldContext",new WeakReference(System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(typeof(LavaFang).Assembly)));
        Environment.SetEnvironmentVariable("AT_EFK_RETURN","1");
        enabled=false;
        WorldGen.JustQuit();
        // Re-arm the isolated launcher's own -skipselect handler for the second load.
        typeof(Main).Assembly.GetType("Terraria.Initializers.LaunchInitializer").GetMethod("LoadSharedParameters",Flags|BindingFlags.Public)
            .Invoke(null,new object[]{Main.instance});
        typeof(ModLoader).GetMethod("Reload",Flags).Invoke(null,null);
    }
    public override void ModifyScreenPosition()
    {
        if(enabled&&((frame>=0&&(frame<240||samples||comparison))||(Catalog&&frame>=-30)))
            Main.screenPosition=origin-new Vector2(Main.screenWidth,Main.screenHeight)*.5f;
    }
    public override void PreUpdatePlayers()
    {
        if(!enabled||Main.dedServ||Main.gameMenu)return;
        try{Run();}catch(Exception ex){Console.WriteLine(ex);EndCheck(5);}
    }
    static void EndCheck(int code)
    {
        File.WriteAllText(Path.Combine(Root,"result.txt"),code.ToString());
        Environment.Exit(code);
    }
    void Run()
    {
        var actor=Main.LocalPlayer;
        if(!actor.active)return;
        if(++frame==-30){
            foreach(var name in FX.Registered)Console.WriteLine($"EFFECT {name} loaded={FX.Preload(name)}");
            if(!FX.Preload("Fang/LavaFang"))throw new Exception("Fang load failed");
            origin=actor.Center;
        }
        if(frame<0)return;
        Main.mapStyle=0;Main.hideUI=frame<240;Main.dayTime=true;Main.time=27000;
        actor.immune=true;actor.immuneTime=20;actor.velocity=Vector2.Zero;
        actor.Center=origin+new Vector2(frame<240?-380:120*MathF.Sin(frame*.025f),0);
        actor.fallStart=(int)actor.position.Y/16;
        if(frame==0)Console.WriteLine($"TEST WORLD {Main.worldName} {Main.screenWidth}x{Main.screenHeight} {origin}");
        if(reload){
            if(frame==0)FX.Play("Fang/LavaFang",origin,seed:13217);
            return;
        }
        if(Catalog){CompareCatalog();return;}
        if(comparison){CompareRenderer(actor);return;}
        if(diagnostics){Diagnostics(actor);return;}
        if(samples){
            Main.hideUI=true;
            if(frame==0){
                Set("Background",1);
                FX.Play("Sample/LightningStrike",origin,EffectRenderLayer.ForegroundEffects,seed:13217);
            }
            if(frame==160)FX.Play("Sample/Flame",origin,EffectRenderLayer.ForegroundEffects,seed:13217).SetScale(1.5f);
            if(frame==485){
                Set("Background",0);
                FX.Play("Sample/MonsterRoar",origin,EffectRenderLayer.ForegroundEffects,seed:13217);
            }
            if(frame==628)Finish();
            return;
        }
        if(frame==30||frame==60||frame==90||frame==120){
            Set("Ratio",frame switch{30=>1f,60=>1.5f,90=>2f,_=>.75f});
            FX.Play("Fang/LavaFang",origin,EffectRenderLayer.ForegroundEffects,0,13217);
        }
        if(frame==150){Set("Ratio",1f);FX.Play("Flux/Pearl",origin,EffectRenderLayer.ForegroundEffects,0,13217);}
        if(frame==180)FX.Play("Flux/Spray",origin,EffectRenderLayer.ForegroundEffects,0,13217);
        if(frame==210)FX.Play("Flux/Cinder",origin,EffectRenderLayer.ForegroundEffects,0,13217);
        if(frame==240)FX.Play("Sample/LightningStrike",origin+new Vector2(100,60),seed:13217);
        if(frame==325)FX.Play("Fang/Backdraft",actor.Center,seed:13217).AttachToPlayer(actor);
        if(frame==335)FX.Play("Fang/Kindle",actor.Center,seed:13217).AttachToPlayer(actor,new Vector2(10,-10));
        if(frame>=420&&frame<520&&frame%20==0){
            int p=Projectile.NewProjectile(actor.GetSource_Misc("EfkCheck"),actor.Center,new Vector2(14,-2),ProjectileID.WoodenArrowFriendly,1,0,actor.whoAmI);
            var projectile=Main.projectile[p];
            projectile.extraUpdates=1;projectile.tileCollide=false;projectile.timeLeft=38;
            trail=projectile;previous=actor.Center;
            FX.Play("Flux/Pearl",actor.Center,seed:13217).AttachToProjectile(projectile).SetRotation(projectile.velocity.ToRotation());
        }
        if(trail!=null){
            if(trail.active){
                FX.Play("Flux/Wake",Vector2.Lerp(previous,trail.Center,.58f),seed:13217+frame)
                    .SetRotation(trail.velocity.ToRotation());
                previous=trail.Center;
            }else trail=null;
        }
        if(frame==525)foreach(var layer in Enum.GetValues<EffectRenderLayer>())
            FX.Play("Flux/Spray",actor.Center+new Vector2(((int)layer-3)*115,-100),layer,0,13217);
        if(frame>=560&&frame<650&&frame%5==0)
            for(int i=0;i<8;i++)FX.Play("Flux/Rosette",actor.Center+new Vector2(420,0).RotatedBy(i*MathHelper.PiOver4+frame*.01f),seed:137+i);
        if(frame==680)Set("Quality",EffectQuality.Low);
        if(frame==690)Set("Ratio",null);
        if(frame==700){
            int slot=NPC.NewNPC(actor.GetSource_Misc("EfkCheck"),(int)actor.Center.X+340,(int)actor.Center.Y-135,ModContent.NPCType<Rimehart>());
            boss=Main.npc[slot];
            actor.inventory[1]=new Item(ModContent.ItemType<LavaFang>());
            actor.selectedItem=1;
        }
        if(frame==810)Set("Quality",EffectQuality.High);
        if(frame>=700&&frame<960&&boss.active){
            var v=(boss.Center-actor.Center).SafeNormalize(Vector2.UnitX);
            if(frame%32==0)Projectile.NewProjectile(actor.GetSource_Misc("EfkCheck"),actor.Center,v,ModContent.ProjectileType<Spark>(),20,1,actor.whoAmI,4,48,1);
            if(frame%16==0){
                int i=Projectile.NewProjectile(actor.GetSource_Misc("EfkCheck"),actor.Center,v*15,ModContent.ProjectileType<Spark>(),12,1,actor.whoAmI,frame%32==0?5:2);
                FX.Play("Flux/Pearl",actor.Center,seed:13217).AttachToProjectile(Main.projectile[i]);
            }
        }
        if(frame>=970&&frame<1140){
            if(frame==970){
                actor.AddBuff(BuffID.Gravitation,180);
                Projectile.NewProjectile(actor.GetSource_Misc("EfkCheck"),actor.Center,-Vector2.UnitX,ModContent.ProjectileType<Spark>(),20,1,actor.whoAmI,4);
            }
            actor.gravDir=-1;
            Main.mouseX=Main.screenWidth/2-420;Main.mouseY=Main.screenHeight/2-65;
            Terraria.GameInput.PlayerInput.Triggers.Current.MouseRight=frame<1090;
        }
        if(frame>=(Quick?85:1160)){
            Console.WriteLine($"Confirmed boss projectile hits={hits}");
            Finish();
        }
    }
    void CompareCatalog()
    {
        Main.hideUI=true;
        if(frame!=nextShot)return;
        if(shots==null){
            shots=File.ReadAllLines(catalog);
            var rgb=Convert.FromHexString(Environment.GetEnvironmentVariable("AT_EFK_BACKGROUND")??"0e1924");
            backdrop=new Color(rgb[0],rgb[1],rgb[2]);
            var expected=FX.Registered.Where(key=>!key.StartsWith("Sample/")).OrderBy(key=>key);
            if(!expected.SequenceEqual(shots.Select(line=>line.Split(',')[0]).OrderBy(key=>key)))
                throw new InvalidOperationException("Editor manifest does not cover registered projects");
        }
        currentShot?.Stop();
        if(shotIndex==shots.Length){Finish();return;}
        var parts=shots[shotIndex++].Split(',');
        nextShot+=int.Parse(parts[1]);
        // The Win64 recorder seeds the CRT with -1. Its first rand() is 35.
        currentShot=FX.Play(parts[0],origin+new Vector2(int.Parse(parts[2]),0),
            EffectRenderLayer.ForegroundEffects,seed:35);
        if(!currentShot.IsAlive())throw new Exception($"Play failed for {parts[0]}");
        Console.WriteLine($"EDITOR {parts[0]} {frame}..{nextShot-1}");
    }
    // One unit = 100 pixels. Keep the same subpixel translation and transforms as Reference.cjs.
    void CompareRenderer(Player actor)
    {
        Main.hideUI=true;
        actor.Center=origin+new Vector2(-380,0);
        int shot=frame/30, k=frame%30;
        if(frame==360){Finish();return;}
        if(k==0){
            Set("Ratio",shot switch{5=>2f,6=>1.5f,7=>.75f,_=>(float?)null});
            Vector2 p=origin+new Vector2(-216.25f,22.5f);
            if(shot==3)FX.Play("Fang/LavaFang",origin,EffectRenderLayer.ForegroundEffects,seed:13217);
            else if(shot==4)FX.Play("Flux/Pearl",origin,EffectRenderLayer.ForegroundEffects,seed:13217).SetScale(.46f);
            else if(shot==2)FX.Play("Flux/Bramble",origin+new Vector2(-360,90),EffectRenderLayer.ForegroundEffects,seed:13217)
                .SetScale(new Vector3(.9f,.82f,1)).SetRotation(-.24f);
            else FX.Play("Flux/Bramble",p,EffectRenderLayer.ForegroundEffects,seed:13217)
                .SetScale(new Vector3(.54f,-.54f,1)).SetRotation(-.04f);
        }
        if(shot>=8&&k==5)
            for(int i=0;i<(shot==9?3:1);i++)
                FX.Play("Flux/Rosette",origin+new Vector2(215.4f,5.2f),EffectRenderLayer.ForegroundEffects,seed:13218+i).SetScale(.48f);
    }
    void Finish()
    {
            encoder?.StandardInput.Close();
            if(encoder!=null)encoder.WaitForExit(30000);
            audit.Dispose();
            EndCheck(encoder?.ExitCode??4);
    }

    sealed class Local : CommandCaller
    {
        public CommandType CommandType=>CommandType.Chat;
        public Player Player=>Main.LocalPlayer;
        public void Reply(string text,Color color)=>Console.WriteLine(text);
    }
    void Command(string line)
    {
        ModContent.GetInstance<EffectDebug>().Action(new Local(),line,line.Split(' '));
        Console.WriteLine($"debug {frame}: {line}");
    }
    void Diagnostics(Player actor)
    {
        Main.hideUI=false;
        Main.mouseX=Main.screenWidth/2;Main.mouseY=Main.screenHeight/2;
        if(frame==0){
            Command("list");Command("bg black");Command("play Fang/LavaFang 13217");
            Command("scale 1.6");Command("loop");
        }
        if(frame==6)Command("pause");
        if(frame==12)Command("step");
        if(frame==18)Command("speed 0.25");
        if(frame==30)Command("bg gray");
        if(frame==42)Command("bg white");
        if(frame==54)Command("bg transparent");
        if(frame==66){Command("bg gray");Command("speed 1");}
        if(frame>=66&&frame<166&&(frame-66)%20==0)
            Command("blend "+new[]{"alpha","add","sub","mul","original"}[(frame-66)/20]);
        if(frame==166){Command("stop");Command("reset");Command("hud");}
        if(frame==175)FX.Play("Sample/Flame",origin+new Vector2(120,-10),EffectRenderLayer.ForegroundEffects,0,13217).SetScale(1.5f);
        if(frame==250){
            int i=NPC.NewNPC(actor.GetSource_Misc("EfkCheck"),(int)actor.Center.X+160,(int)actor.Center.Y-25,NPCID.BlueSlime);
            FX.Play("Flux/Spray",Main.npc[i].Center,seed:13217).AttachToNPC(Main.npc[i]).SetSpeed(.5f).SetColor(Color.LightBlue);
        }
        if(frame==490){
            // Exercise the actual cleanup/recreation callbacks without saving or changing worlds.
            ModContent.GetInstance<EffekseerSystem>().OnWorldUnload();
            if(FX.Instances!=0||FX.Particles!=0)throw new Exception("Reset leaked instances");
            if(!FX.Play("Fang/LavaFang",actor.Center,seed:14001).SetRotation(.3f).IsAlive())throw new Exception("Device recreation failed");
        }
        if(frame==520){
            resizeCheck=true;
            Main.SetDisplayMode(1280,720,false);
        }
        if(frame==550)Main.SetDisplayMode(1920,1080,true);
        if(frame==590)Main.SetDisplayMode(1600,900,false);
        if(frame is 525 or 555 or 595){
            FX.Play("Flux/Pearl",actor.Center,seed:13217).AttachToPlayer(actor);
        }
        if(frame==625)Finish();
    }
    public override void ModifyTransformMatrix(ref Terraria.Graphics.SpriteViewMatrix transform)
    {
        if(enabled&&!Catalog&&frame>=420&&frame<520)
            transform.Zoom=new Vector2(1+MathF.Sin((frame-420)*MathHelper.Pi/100)*.32f);
    }
    public override void PostDrawTiles()
    {
        if(reload||diagnostics||samples||comparison||Catalog||!enabled||frame<0||frame>=240)return;
        Main.instance.GraphicsDevice.Clear(Color.Black);
        if(frame<22)prism("LavaFang",frame,origin-Main.screenPosition,Vector2.UnitX,Vector2.One,1,default,0);
    }
    void Capture(GameTime time)
    {
        if(!enabled||frame<0||drawn==frame||Main.gameMenu)return;
        drawn=frame;
        try{
            var g=Main.instance.GraphicsDevice;
            if(resizeCheck){
                if(frame is 532 or 562 or 602)
                    Console.WriteLine($"DISPLAY {frame} {g.Viewport.Width}x{g.Viewport.Height} fullscreen={g.PresentationParameters.IsFullScreen} FX={FX.Target} calls={FX.DrawCalls}");
                return;
            }
            int w=g.PresentationParameters.BackBufferWidth,h=g.PresentationParameters.BackBufferHeight;
            if(Catalog){
                // Redraw the same live instances after dust and UI, without advancing
                // the simulation. The test target must have a completely clean plate.
                if(g.GetRenderTargets().Length!=0)throw new InvalidOperationException("Expected back buffer");
                if(frame==0||frame==96)
                    Console.WriteLine($"CAMERA {Main.screenPosition} anchor={origin} local={typeof(FX).GetProperty("SimulationOrigin",Flags)?.GetValue(null)} transform={Main.GameViewMatrix.TransformationMatrix}");
                g.Clear(backdrop);
                FX.BeginOffscreenFrame();
                // The reference camera has no view translation. The normal world
                // pass above keeps Terraria's own subpixel alignment.
                FX.RenderOffscreen(EffectRenderLayer.ForegroundEffects,
                    worldCamera?Main.GameViewMatrix.TransformationMatrix:Matrix.Identity);
            }
            if(encoder==null){
                string codec=comparison||Catalog?"libx264rgb -preset ultrafast -crf 0 -pix_fmt rgb24":"libx264 -preset ultrafast -crf 12 -pix_fmt yuv420p";
                encoder=Process.Start(new ProcessStartInfo("ffmpeg",$"-loglevel error -y -f rawvideo -pixel_format rgba -video_size {w}x{h} -framerate 60 -i pipe:0 -an -c:v {codec} -movflags +faststart \"{Root}/game.mp4\"")
                    {UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true});
                pixels=new Color[w*h];
            }
            audit.WriteLine(FormattableString.Invariant($"{frame},{FX.Target.X},{FX.Target.Y},{FX.Instances},{FX.Particles},{FX.DrawCalls},{FX.UpdateMs:F4},{FX.DrawMs:F4},{FX.GpuMs:F4},{Main.screenPosition.X},{Main.screenPosition.Y},{Main.GameViewMatrix.TransformationMatrix.M11},{boss?.velocity.Length():F1},{Main.LocalPlayer.gravDir}"));
            // Capture only in this separate disposable test mod. Never upload these pixels.
            g.GetBackBufferData(pixels);
            encoder.StandardInput.BaseStream.Write(MemoryMarshal.AsBytes(pixels.AsSpan()));
            if(Catalog)return;
            if(samples ? frame is 22 or 45 or 275 or 287 or 325 or 510 : diagnostics ? frame is 6 or 10 or 12 or 16 or 36 or 46 or 58 or 75 or 96 or 116 or 136 or 156 or 221 or 262 or 311 or 344 or 496 : frame is 6 or 36 or 66 or 96 or 126 or 162 or 186 or 214 or 262 or 368 or 448 or 532 or 590 or 837 or 1020 or 1096){
                using var output=File.Create(Path.Combine(Root,$"game-{frame:D4}.rgba"));
                output.Write(MemoryMarshal.AsBytes(pixels.AsSpan()));

            }
        }catch(Exception e){Console.WriteLine(e);EndCheck(3);}
    }
}
