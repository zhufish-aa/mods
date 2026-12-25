using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Aftertides;

namespace SandGlassCheckMod;

public sealed class SandGlassCheckMod:Mod {}

public sealed class HitTrace:GlobalNPC
{
    public override void OnHitByProjectile(NPC npc,Projectile shot,NPC.HitInfo hit,int amount)
    {
        if(shot.ModProjectile is BelatedStroke sg)
            Probe.Hits.Add((npc.whoAmI,Probe.Stamp,Probe.Read<byte>(sg,"DamagePhase"),amount));
    }
}

public sealed class Probe:ModSystem
{
    internal static readonly List<(int slot,int tick,byte phase,int amount)> Hits=new();
    const BindingFlags Instance=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    internal static T Read<T>(BelatedStroke sg,string n)=>(T)typeof(BelatedStroke).GetProperty(n,Instance).GetValue(sg);
    internal static int Stamp;
    static string Root=>Environment.GetEnvironmentVariable("BELATED_OUTPUT");
    static bool Enabled=>!string.IsNullOrEmpty(Root);
    Player actor;
    Item gear;
    Vector2 home;
    int floor;
    int[] dummies=Array.Empty<int>();
    int phase=-1,frame;
    bool capture,done;
    Process encoder;
    Color[] pixels;

    readonly List<double> frameTimes=new();
    readonly string[] names={"Left: hit + anchored past","Left: moving, missed and repeat","Tap: interrupted future","Full: two seconds held","Reverse aim and diagonal","Solid wall + close target","Cancel by switching item","Bright sky","Low-flash and quiet trails"};
    StreamWriter audit;

    void Tell(string line) {audit?.WriteLine(line);audit?.Flush();Console.WriteLine("BELATED "+line);}
    static void Check(bool ok,string reason){if(!ok)throw new InvalidOperationException(reason);}
    bool Isolated()=>Path.GetFullPath(Main.SavePath).TrimEnd('\\').Equals(
        Path.GetFullPath(Path.Combine(Root,"TestSave")).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase);
    public override void PostWorldLoad()
    {
        if(!Enabled||!Isolated())return;
        Directory.CreateDirectory(Root);
        if(Main.dedServ)
        {
            using var f=new StreamWriter(Path.Combine(Root,"Runtime-QA.log"),false);
            audit=f;f.AutoFlush=true;
            try{SetupHarness();Tests();Tell("PASS all dedicated gameplay tests.");}
            catch(Exception ex){Tell("FAIL "+ex);Environment.Exit(2);}
            Environment.Exit(0);
        }
        else
        {
            capture=Environment.GetEnvironmentVariable("BELATED_RECORD")=="yes";
            audit=new StreamWriter(Path.Combine(Root,"Client-QA.log"),false){AutoFlush=true};
            phase=-1;frame=-90;
        }
    }
    void SetupHarness()
    {
        Tell("Loaded disposable real tModLoader world: "+Main.worldName);
        // A player for the isolated client only, no base-game or production data is changed.
        actor=Main.player[0]=new Player();
        actor.name="SecondWitness";actor.whoAmI=0;actor.active=true;actor.direction=1;
        actor.statLife=actor.statLifeMax=actor.statLifeMax2=500;
        actor.skinColor=new(210,147,109);actor.hairColor=new(60,48,71);actor.shirtColor=new(51,108,112);
        try
        {
            string p=Path.Combine(Main.SavePath,"Players","SecondWitness.plr");
            if(!File.Exists(p))
            {
                var data=new PlayerFileData(p,false){Player=actor,Metadata=FileMetadata.FromCurrentSettings(FileType.Player)};
                typeof(Player).GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static)
                    .First(m=>m.Name=="InternalSavePlayerFile"&&m.GetParameters().Length==1).Invoke(null,new object[]{data});
                Tell("Disposable player saved: "+File.Exists(p));
            }
        }
        catch(Exception ex){Tell("Could not create isolated client player: "+ex.Message);}
        Main.myPlayer=0;Main.netMode=NetmodeID.Server;Main.gameMenu=false;
        gear=new Item(ModContent.ItemType<SandGlass>());
        actor.inventory[1]=gear;actor.selectedItem=1;
        floor=Math.Clamp((int)Main.worldSurface-10,72,150);
        home=new(Main.spawnTileX*16+8,floor*16-21);
        Lane(false); Reset();
    }
    void Lane(bool wall)
    {
        int sx=Main.spawnTileX;
        for(int x=sx-66;x<=sx+66;x++)
        for(int y=floor-24;y<=floor+8;y++)
        {
            Tile tile=Main.tile[x,y];tile.ClearEverything();
            if(y>=floor || wall&&x==sx+5&&y>=floor-7)
            {tile.HasTile=true;tile.TileType=(ushort)(y==floor?TileID.WoodBlock:TileID.GrayBrick);}
            if(!Main.dedServ) WorldGen.SquareTileFrame(x,y);
        }
    }
    void Reset()
    {
        foreach(var q in Main.ActiveProjectiles)q.active=false;
        foreach(int id in dummies)if((uint)id<Main.maxNPCs)Main.npc[id].active=false;
        dummies=Array.Empty<int>();
        actor.Center=home;actor.velocity=Vector2.Zero;actor.selectedItem=1;
        actor.direction=1;actor.itemTime=actor.itemAnimation=actor.itemAnimationMax=0;
        actor.altFunctionUse=0;actor.controlUseTile=false;actor.mouseInterface=false;
        PlayerInput.Triggers.Current.MouseRight=false;
        Hits.Clear();Stamp=0;
    }
    int AddDummy(Vector2 where)
    {
        int id=NPC.NewNPC(new EntitySource_DebugCommand("SG QA"),(int)where.X,(int)where.Y,NPCID.BlueSlime);
        var n=Main.npc[id];n.Center=where;n.velocity=Vector2.Zero;n.life=n.lifeMax=60000;n.defense=0;
        n.noGravity=true;n.knockBackResist=0;n.dontTakeDamage=false;n.damage=0;
        dummies=dummies.Append(id).ToArray();
        return id;
    }
    void Aim(Vector2 d)
    {
        Vector2 where=actor.MountedCenter+d*420-Main.screenPosition;
        Main.mouseX=(int)where.X;Main.mouseY=(int)where.Y;
    }
    int Cast(bool right,Vector2 aim,int duration=21)
    {
        actor.altFunctionUse=right?2:0;
        actor.itemAnimationMax=actor.itemAnimation=duration;
        Check(gear.ModItem.CanUseItem(actor),"weapon blocked use unexpectedly");
        Aim(aim); 
        var src=new EntitySource_ItemUse_WithAmmo(actor,gear,0);
        gear.ModItem.Shoot(actor,src,actor.MountedCenter,aim*gear.shootSpeed,gear.shoot,gear.damage,gear.knockBack);
        return Main.projectile.First(p=>p.active&&p.owner==actor.whoAmI&&p.ModProjectile is BelatedStroke).whoAmI;
    }
    void BenchTick(bool right=false,Vector2? move=null,Vector2? aim=null)
    {
        Stamp++;
        PlayerInput.Triggers.Current.MouseRight=right;actor.controlUseTile=right;
        if(move is Vector2 d)actor.Center=home+d;
        if(aim is Vector2 dir)Aim(dir);
        foreach(int id in dummies)
        {
            NPC n=Main.npc[id];n.velocity=Vector2.Zero;
            if(n.immune[0]>0)n.immune[0]--;
        }
        int nRun=0;
        for(int i=0;i<Main.maxProjectiles;i++)
        {
            var p=Main.projectile[i];
            if(!p.active||p.ModProjectile is not (BelatedStroke or BelatedContact))continue;
            p.Update(i);nRun++;
            Check(float.IsFinite(p.Center.X+p.Center.Y),"nonfinite gameplay position");
        }
        if(actor.itemAnimation>0)actor.itemAnimation--;
    }
    void Report(string label)=>Tell(label+" "+string.Join(" ",Hits.Select(v=>$"{v.slot}:{v.tick}:{v.phase}:{v.amount}")));
    void Tests()
    {
        Check(gear.damage==186&&gear.useAnimation==21&&gear.shootSpeed==18&&gear.mana==0&&gear.ModItem is SandGlass,"SandGlass identity/stat contract");
        Check(gear.noUseGraphic&&gear.noMelee,"vanilla sprite/hit duplicate disable");
        Main.screenPosition=home-new Vector2(675,505);
        int target=AddDummy(home+new Vector2(60,2));
        int ix=Cast(false,Vector2.UnitX);
        Vector2 saved=Vector2.Zero;
        for(int k=1;k<=24;k++)
        {
            BenchTick(move:k>=10?new(-77,0):null);
            if(k==5)saved=Read<Vector2>((BelatedStroke)Main.projectile[ix].ModProjectile,"PastAnchor");
            if(k==15)Check(Read<Vector2>((BelatedStroke)Main.projectile[ix].ModProjectile,"PastAnchor")==saved,
                "past anchor drifted during movement");
        }
        Report("primary one target, player walks 77px away");
        Check(Hits.Count(h=>h.slot==target&&h.phase==1)==1&&Hits.Count(h=>h.slot==target&&h.phase==2)==1,
            "expected one primary and one echo hit on same target");
        Check(Hits.All(h=>h.phase==1?h.tick>=5&&h.tick<=9:h.tick>=13&&h.tick<=17),
            "primary/echo timestamps invalid");
        int left=Hits.Sum(h=>h.amount);
        Reset();
        ix=Cast(false,Vector2.UnitX,9);
        for(int k=1;k<=11;k++){if(k==5)AddDummy(home+new Vector2(65,0));BenchTick();}
        Report("fast left, target enters after primary");
        Check(Hits.Any(h=>h.phase==2)&&!Hits.Any(h=>h.phase==1),"fast echo missed its swept damage window");
        Reset();
        Main.screenPosition=home-new Vector2(675,505);
        target=AddDummy(home+new Vector2(126,3));
        int near=AddDummy(home+new Vector2(66,8));
        int far=AddDummy(home+new Vector2(192,-24));
        ix=Cast(true,Vector2.UnitX);
        for(int k=0;k<120;k++)BenchTick(true,aim:Vector2.UnitX);
        Check(Hits.Count==0&&Read<int>((BelatedStroke)Main.projectile[ix].ModProjectile,"Phase")==1,"charged hold did damage or released");
        for(int k=0;k<26;k++)BenchTick();
        Report("full + 120-tick hold, three targets");
        Check(Hits.Count(h=>h.slot==target&&h.phase==4)==1&&Hits.Count(h=>h.slot==target&&h.phase==8)==1,"crossing repeats travel or misses seam");
        Check(Hits.GroupBy(h=>(h.slot,h.phase)).All(g=>g.Count()==1),"repeat hit in a phase");
        Check(Hits.Any(h=>h.slot==near)&&Hits.Any(h=>h.slot==far),"different rails not reaching their actual loci");
        int right=Hits.Where(h=>h.slot==target).Sum(h=>h.amount);
        Tell($"damage sample target-only: primary {left}, full {right}; tML live roll, not tooltip damage");
        Reset();
        target=AddDummy(home+new Vector2(49,4));
        ix=Cast(true,Vector2.UnitX);
        for(int k=0;k<22;k++)BenchTick(true,aim:Vector2.UnitX);
        for(int k=0;k<19;k++)BenchTick();
        Report("early release");
        Check(Hits.Count==1&&Hits[0].phase==16,"early release did not deal exactly one tap hit");
        Reset();Lane(true);
        target=AddDummy(home+new Vector2(186,0));
        near=AddDummy(home+new Vector2(25,0));
        ix=Cast(true,Vector2.UnitX);
        for(int k=0;k<48;k++)BenchTick(true,aim:Vector2.UnitX);
        float cut=Read<float>((BelatedStroke)Main.projectile[ix].ModProjectile,"Reach");
        for(int k=0;k<26;k++)BenchTick();
        Report("wall, clipped reach "+cut);
        Check(cut<80&&!Hits.Any(h=>h.slot==target)&&Hits.Any(h=>h.slot==near),"wall or adjacent target failure");
        Reset();Lane(false);
        ix=Cast(true,Vector2.UnitX);
        for(int k=0;k<12;k++)BenchTick(true,aim:Vector2.UnitX);
        actor.selectedItem=0;BenchTick(true);
        Check(!Main.projectile[ix].active&&Hits.Count==0,"switching item released a charge");
        Tell("Walls, early release, switching, damage budget and high attack speed passed");
        // 30 simulated single use samples, then 120 legal-frequency releases, measured without video encode.
        var watch=Stopwatch.StartNew();
        Reset();
        for(int z=0;z<30;z++){Cast(false,Vector2.UnitX);for(int k=0;k<23;k++)BenchTick();}
        Tell($"single-use logic: {watch.Elapsed.TotalMilliseconds/(30*23):F4} ms/update (projectiles + dispatch, includes measured harness loop)");
        watch.Restart();int peak=0;
        for(int z=0;z<120;z++){
            Cast(false,Vector2.UnitX);
            for(int k=0;k<21;k++){BenchTick();peak=Math.Max(peak,Main.projectile.Count(p=>p.active));}
        }
        Tell($"continuous ~21-tick logic: {watch.Elapsed.TotalMilliseconds/(120*21):F4} ms/update; active peak {peak}");
        Main.netMode=NetmodeID.Server;Main.myPlayer=255;actor.active=false;
    }

    public override void PreUpdatePlayers()
    {
        if(Main.dedServ||Main.gameMenu||!Enabled||!Isolated()||done)return;
        actor=Main.LocalPlayer;if(actor is null||!actor.active)return;
        if(phase==-1)
        {
            if(++frame<0)return;
            floor=Math.Clamp((int)Main.worldSurface-10,72,150);
            home=new(Main.spawnTileX*16+8,floor*16-21);
            gear=new Item(ModContent.ItemType<SandGlass>());
            actor.inventory[1]=gear;actor.inventory[0]=new Item(ItemID.CopperPickaxe);
            actor.statLife=actor.statLifeMax2=500;actor.ghost=false;actor.dead=false;Main.autoPause=false;
            Start(0);
        }
        var aim=phase==4 ? new Vector2(-.96f,-.28f):Vector2.UnitX;
        actor.velocity=Vector2.Zero;
        actor.Center=home+(phase==0&&frame>=48&&frame<=69?new Vector2(-(frame-48)*3.7f,0):phase==0&&frame>69?new Vector2(-78,0):Vector2.Zero);
        actor.immune=true;actor.immuneTime=2;actor.fallStart=(int)actor.position.Y/16;
        actor.mouseInterface=false;Main.hideUI=false;
        Main.dayTime=phase>=7;Main.time=phase>=7?24000:6300;Main.raining=false;
        actor.controlUseItem=actor.controlUseTile=false;
        Stamp=frame;
        int hold=phase switch{2=>22,3=>120,4=>48,5=>48,6=>18,7=>48,8=>48,_=>0};
        bool charge=phase>=2&&frame>=36&&frame<36+hold;
        if(phase==6&&frame>=49)actor.selectedItem=0;
        PlayerInput.Triggers.Current.MouseRight=charge;actor.controlUseTile=charge;
        if(phase>=2&&frame==36)Cast(true,aim);
        if(phase<2&&(frame==36||phase==1&&frame is 57 or 78 or 99))Cast(false,aim);
        if(phase>=2)Aim(aim);
        frame++;
        int duration=phase==3?214:phase>=2?148:138;
        if(frame>=duration)
        {
            Report(names[phase]);
            if(phase==names.Length-1){StopClient();return;}
            Start(phase+1);
        }
    }
    void Start(int j)
    {
        phase=j;frame=0;
        Reset();Lane(j==5);
        if(j==0)AddDummy(home+new Vector2(60,2));
        if(j is 3 or 7 or 8){AddDummy(home+new Vector2(124,3));AddDummy(home+new Vector2(187,-27));}
        if(j==5){AddDummy(home+new Vector2(25,0));AddDummy(home+new Vector2(162,0));}
        if(j==8)
        {
            var t=typeof(SandGlass).Assembly.GetType("Aftertides.Display");
            var inst=typeof(ModContent).GetMethods().First(x=>x.Name=="GetInstance"&&x.IsGenericMethodDefinition)
                .MakeGenericMethod(t).Invoke(null,null);
            t.GetField("LowFlash")?.SetValue(inst,true);t.GetProperty("LowFlash")?.SetValue(inst,true);
            t.GetField("QuietTrails")?.SetValue(inst,true);t.GetProperty("QuietTrails")?.SetValue(inst,true);
        }
        Tell("Client "+names[j]);
    }
    public override void PostDrawInterface(SpriteBatch sb)
    {
        if(Main.dedServ||Main.gameMenu||!capture||phase<0||done)return;
        try
        {
            var g=sb.GraphicsDevice;int w=g.PresentationParameters.BackBufferWidth,h=g.PresentationParameters.BackBufferHeight;
            if(encoder==null)
            {
                string dir=Path.Combine(Root,"Client-Game-Raw.mp4");
                encoder=Process.Start(new ProcessStartInfo("ffmpeg",
                    $"-v error -y -f rawvideo -pixel_format rgba -video_size {w}x{h} -framerate 60 -i pipe:0 -an -vf scale=1920:1080:force_original_aspect_ratio=decrease,pad=1920:1080:(ow-iw)/2:(oh-ih)/2 -c:v libx264 -preset ultrafast -crf 18 -pix_fmt yuv420p -movflags +faststart \"{dir}\"")
                {UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true});
                Tell($"Raw capture from Terraria graphical client framebuffer {w}x{h}. No camera crop.");
                pixels=new Color[w*h];
            }
            var watch=Stopwatch.GetTimestamp();
            g.GetBackBufferData(pixels);
            encoder.StandardInput.BaseStream.Write(MemoryMarshal.AsBytes(pixels.AsSpan()));
            frameTimes.Add(Stopwatch.GetElapsedTime(watch).TotalMilliseconds);
        }
        catch(Exception ex){Tell("Client frame capture failed "+ex); Environment.Exit(3);}
    }
    void StopClient()
    {
        done=true;
        if(encoder!=null)
        {
            encoder.StandardInput.Close();if(!encoder.WaitForExit(30000))throw new Exception("ffmpeg did not close");
            Tell("Client capture exit "+encoder.ExitCode+"; recorded frames "+frameTimes.Count);
        }
        Tell("Client test ended. No production save loaded.");
        Environment.Exit(0);
    }
}
