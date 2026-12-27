// A 1:1 loadout and encounter reel. Only the recording build
// exposes ParticleTrace. Encoded base plates contain no Effekseer pixels.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Aftertides;
using static Terraria.ModLoader.ModContent;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    static bool Take(string key) => Environment.GetEnvironmentVariable("HARBOUR_SCENE") is string keys && keys.Length>0
        ? keys.Split(' ',StringSplitOptions.RemoveEmptyEntries).Contains(key)
        : key!="w16"; // Open-air drill only. w17 uses the actual deep-reef lagoon.

    void Clip(string key,int ticks,Action<int> frame,bool continuous=false)
    {
        // Lossless RGB. All base plates have an opaque clear pass. Pipe to disk
        // so a full set of encounters can run on a small dev machine.
        var recorder=new ProcessStartInfo("ffmpeg") { RedirectStandardInput=true, UseShellExecute=false };
        foreach(string arg in new[]{"-nostdin","-v","error","-f","rawvideo","-s",W+"x"+H,
            "-pix_fmt","rgba","-framerate","60","-i","pipe:0","-an","-c:v","libx264rgb",
            "-threads","2","-pix_fmt","rgb24","-preset","veryfast","-crf","0","-y",FxRoot+key+".mkv"})
            recorder.ArgumentList.Add(arg);
        using var process=Process.Start(recorder);
        using var output = new BinaryWriter(File.Create(FxRoot+key+".layers"));
        planes=output;
        if (continuous) {
            marks.Clear();
            hurt.Clear();
        } else PrepareTarget();
        var shifts=new int[ticks];
        Call("ParticleTrace","Begin");
        try {
            for(int t=0;t<ticks;t++){
                int x=(int)T.screenPosition.X;
                // A broadside crosses more than one 960px viewport. Pan only
                // through the change of tack, locked off at both salvos.
                if(key is "w13" or "w23"){
                    float progress=MathHelper.SmoothStep(0,1,Math.Clamp((t-207)/77f,0,1));
                    T.screenPosition=new Vector2(anchor*16-453-MathF.Round(145*progress),pier*16-449);
                    if(t>0)shifts[t]=x-(int)T.screenPosition.X;
                }
                if(key=="w30"){
                    // Reverse tack. Keep both the low battery and its
                    // committed air mines inside the viewing area.
                    float progress=MathHelper.SmoothStep(0,1,Math.Clamp((t-275)/119f,0,1));
                    T.screenPosition=new Vector2(anchor*16-640+MathF.Round(179*progress),pier*16-455);
                    if(t>0)shifts[t]=x-(int)T.screenPosition.X;
                }
                frame(t);
                if(t>0 && key is "w33" or "w34")shifts[t]=x-(int)T.screenPosition.X;
                Bounds();
                Call("ParticleTrace","Tick");
                process.StandardInput.BaseStream.Write(pixels);
            }
        } finally {
            planes=null;
            process.StandardInput.Close();
            process.WaitForExit();
        }
        Check(process.ExitCode==0,"frame archive");
        Call("ParticleTrace","Finish",FxRoot+key+".json",0);
        if(shifts.Any(x=>x!=0)) {
            var file=FxRoot+key+".json";
            var json=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file));
            json["cameraDx"]=System.Text.Json.JsonSerializer.SerializeToNode(shifts);
            File.WriteAllText(file,json.ToJsonString());
        }
        SaveBounds(key);
        Log("Filmed "+key+" x "+ticks+" ticks.");
    }

    int pier,anchor;
    void SetPier(int radius=72)
    {
        var sp=AtSurface.ToTileCoordinates();
        anchor=sp.X; pier=sp.Y+2;
        for(int x=anchor-radius;x<=anchor+radius;x++)
        for(int y=pier;y<=pier+13;y++) {
            Tile tile=T.tile[x,y];
            int col=(x+1)%12;
            if(y>pier+1 && col is not (3 or 4) &&
                (y>pier+4 || col<3 && col<y-pier-2 || col>4 && col>9-y+pier))continue;
            tile.ClearEverything();tile.HasTile=true;
            tile.TileType=(ushort)(y==pier?TileType<DeckTimber>():TileType<KeelTimber>());
        }
    }
    void DrawPier(int setting)
    {
        int left=(int)T.screenPosition.X/16;
        for(int x=left-1;x<=left+W/16+1;x++)
        for(int y=pier;y<=pier+13;y++){
            var tile=T.tile[x,y];
            if(!tile.HasTile)continue;
            var piece=TileLoader.GetTile(tile.TileType);
            if(piece is not SalvagedTile)continue;
            int w=16,h=16,d=0;short u=0,v=0;
            piece.SetDrawPositions(x,y,ref w,ref d,ref h,ref u,ref v);
            Color light=setting==2?new Color(139,173,221):new Color(216,220,238);
            batch.Draw(maps["Harbour/"+piece.Name],new Vector2(x*16,y*16)-T.screenPosition,
                new Rectangle(u,v,16,16),light*(y==pier?1f:.83f));
        }
    }

    void Lagoon()
    {
        ClearActors();
        T.hardMode=NPC.downedPlantBoss=true;
        typeof(DeepReef).GetProperty("Upwelling",All).SetValue(null,true);
        var zone=DeepReef.Extent;
        for(int i=0;i<zone.Width/4+2;i++)Invoke("GrowCoral");
        Point perch=default;
        int best=0;
        int coral=TileType<CoralSprig>();
        // Select a natural swimming lane that has room to see the real
        // charge. Never clear tiles or place art in an existing lagoon.
        for(int i=zone.Left+8;i<zone.Right-19;i+=2)
        for(int j=zone.Top+5;j<zone.Bottom-8;j+=2){
            if(T.tile[i,j].LiquidAmount<170||DeepReef.ZoneAt(new Point(i,j).ToWorldCoordinates())!=1)continue;
            if(Collision.SolidCollision(new Vector2(i*16-16,j*16-32),23*16,88)) continue;
            int score=0;
            for(int x=i-18;x<i+36;x++)
            for(int y=j-12;y<j+14;y++) {
                var tile=T.tile[x,y];
                if(tile.HasTile && tile.TileType==coral)score+=33;
                else if(tile.LiquidAmount>170 && !tile.HasTile)score++;
            }
            if(score>best){best=score;perch=new Point(i,j);}
        }
        Check(best>0,"swimming lane");
        sailor.Center=perch.ToWorldCoordinates();
        sailor.wet=true;sailor.direction=1;
        var centre=perch+new Point(9,0);
        T.screenPosition=centre.ToWorldCoordinates(0,0)-new Vector2(W/2,H/2);
        while(T.GameUpdateCount%90!=0)Tick();
        Invoke("UpdateGuardians");
        Check(Guard()?.ModNPC is EstuaryMoray,"upwelling encounter");
        Log("Moray at "+perch+" of "+zone);
        Clip("w17",388,f=>{
            AdvanceCast();
            View(f,0,()=>Room(centre,false,f),false);
            if(f==12 || f==59 || f==144 || f==246) Still("w17-"+f);
        });
        sailor.wet=false;
    }

    partial void Concert()
    {
        Set("Season",Key("Watch","Calm"));
        foreach(bool ship in new[]{true,false}){
            string key=ship?"w10":"w11";
            if(!Take(key))continue;
            ClearActors();
            var loc=Site(ship?"Cabin":"Salt");
            Check(loc!=default,"missing "+key);
            var centre=ship?new Point(loc.X+22,loc.Y+1):new Point(loc.X-15,loc.Y+7);
            T.screenPosition=centre.ToWorldCoordinates(0,0)-new Vector2(W/2,H/2);
            sailor.Center=loc.ToWorldCoordinates(ship?94:-24,ship?11:27);
            sailor.direction=ship?-1:1;
            int triggers=0;
            Clip(key,ship?411:394,f=>{
                if(f==44) {
                    if(ship)Invoke("Open",sailor,SiteKey("Cabin"));
                    else WorldGen.KillTile(loc.X+2,loc.Y+1);
                    Check(Guard()!=null,"no guard "+key);triggers++;
                }
                AdvanceCast();
                View(f,0,()=>Room(centre,ship,f),false);
                if(f==31||f==173||f==279)Still(key+"-"+f);
            });
            Check(triggers==1,"open");
        }
        if(Take("w17"))Lagoon();
        SetPier();
        displayPlatform=false;
        // Use a known, open test lane for firing directions and collision.
        // The actors' own AI handles target selection, windup and attacks.
        for(int scene=0;scene<5;scene++){
            string key="w"+(12+scene);
            if(!Take(key))continue;
            ClearActors();
            displayPlatform=false;
            int setting=scene switch { 0=>0, 1 or 3=>1, _=>2 };
            Set("Season",Key("Watch",scene>=3?"Calm":new[]{"Fog","Rain","Lights"}[setting]));
            Set("Wave",setting==2?3:1);Set("Points",(int)Value("Goal"));
            Set("Remaining",13680);T.dayTime=setting!=2;
            sailor.direction=1;
            sailor.Center=new Vector2(anchor*16+8,pier*16-(scene==4?192:22));
            T.screenPosition=new Vector2(anchor*16-(scene==1 ? 470 : scene==0 ? 439 : 412),pier*16-(scene==2?432:393));
            var p=sailor.Center;
            NPC guard=scene switch {
                0=>Spawn<Beachcomber>(p+new Vector2(361,-37)),
                1=>Spawn<Sailbreak>(p+new Vector2(386,-168)),
                2=>Spawn<ShorelessCaptain>(p+new Vector2(385,-119)),
                3=>Spawn<BelfrySkiff>(p+new Vector2(370,-168)),
                _=>Spawn<EstuaryMoray>(p+new Vector2(384,36))
            };
            if(scene==4) displayPlatform=true;
            bool contactWindow=false;
            int total=new[]{395,480,451,362,379}[scene];
            Clip(key,total,f=>{
                AdvanceCast();
                Check(guard.active,"premature exit "+key);
                int slot=0;
                if(scene==0 && guard.ModNPC.CanHitPlayer(sailor,ref slot) &&
                    guard.Hitbox.Intersects(sailor.Hitbox))contactWindow=true;
                View(f,setting,()=>{DrawPier(setting);Avatar();DrawActors(f);});
                if(f==18 || f==83 || f==209 || f==272)Still(key+"-"+f);
            });
            if(scene==0)Check(contactWindow,"no ram contact on flat ground");
        }
        if(Take("w18"))CutShort(false);
        if(Take("w19"))CutShort(true);
    }
}
