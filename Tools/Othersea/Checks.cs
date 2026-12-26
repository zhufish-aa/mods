// Runs only inside the disposable tModLoader profile prepared by check.sh.
// Use the real library to generate, save, reopen and return. No game hooks,
// console commands or test entry points ship in the player's mod.
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T=Terraria.Main;

namespace OtherseaCheck;
public sealed partial class Studio
{
    bool running;
    static void Require(bool ok,string s){
        if(!ok)throw new Exception(s);
        Log("PASS "+s);
    }
    static object Get(string f)=>typeof(Othersea).GetField(f,All).GetValue(null);
    static object Property(string f)=>typeof(Othersea).GetProperty(f,All).GetValue(null);
    static Vector2 Port(int i)=> (Vector2) ((Array)Get("Ports")).GetValue(i).GetType().GetProperty("At",All).GetValue(((Array)Get("Ports")).GetValue(i));
    static void Inspect(Player p,int action=0,int target=0){
        var order=Enum.ToObject(TypeOf("ReachOrder"),action);
        typeof(Lightkeeper).GetField("Delay",All).SetValue(p.GetModPlayer<Lightkeeper>(),0);
        Call("Othersea","Act",p,order,target);
    }
    static Vector2 Vault(int i)=>(Vector2)Call("Othersea","Vault",i);
    static Vector2 Latch(int i)=>(Vector2)Call("Othersea","Lock",i);
    static bool Opened(int i)=>(bool)Call("Othersea","Claimed",i);
    static bool Lit(int i)=>(bool)Call("Othersea","IsLit",i);
    partial void Run(){
        if(running)return;
        running=true;
        Require(Path.GetFullPath(T.SavePath)==root+"/build/save"&&T.dedServ&&T.worldName=="Driftglass07","isolated lab");
        var lib=ModLoader.GetMod("SubworldLibrary").Code.GetType("SubworldLibrary.SubworldSystem");
        object Read(string name)=>lib.GetField(name,All).GetValue(null);
        void Put(string name,object v)=>lib.GetField(name,All).SetValue(null,v);
        void Invoke(string name)=>lib.GetMethod(name,All).Invoke(null,null);
        var main=T.ActiveWorldFileData;
        Require(Path.GetFullPath(main.Path).StartsWith(root+"/build/save/Worlds/"),"fixture belongs to lab");
        var sub=((IList)Read("subworlds")).Cast<ModType>().Single(t=>t.FullName=="Aftertides/OtherseaReach");
        Require((bool)Property("Available")&&!(bool)Property("Active"),"registered, dormant in old world");
        NPC.downedMoonlord=true;
        Call("Voyage","MergeCharts",0x1fffu);
        Put("main",main);
        Put("copiedData",new TagCompound());
        Invoke("CopyMainWorldData");
        Put("current",sub);
        string file=(string)lib.GetProperty("CurrentPath",All).GetValue(null);
        Require(Path.GetFullPath(file).StartsWith(root+"/build/save/Worlds/"),"separate subworld path");
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        Invoke("LoadWorld");
        Require((bool)Property("Active")&&T.maxTilesX==4200&&T.maxTilesY==1800&&T.tile[2100,694].HasTile,"world generation, solid harbour");
        Require(NPC.downedMoonlord&&Voyage.Cleared(12),"inherited Moon Lord and voyage");
        var ports=(Array)Get("Ports");
        int bottles=((Array)Get("Islets")).Length;
        Require(bottles>18&&bottles<64,bottles+" bottle sites");
        int sockets=0;
        for(int i=0;i<ports.Length;i++){
            object a=ports.GetValue(i);
            for(int k=-1;k<3;k++){
                var v=k<0?Port(i):(Vector2)a.GetType().GetMethod("Find",All).Invoke(a,new object[]{k});
                if(Collision.SolidCollision(v-new Vector2(10,20),20,40)||!T.tile[(int)v.X/16,(int)(v.Y+24)/16].HasTile)
                    throw new Exception($"Buried or unsupported {i}/{k} at {v}");
                sockets++;
            }
        }
        Require(sockets==72,"72 landings and search points");
        T.player[0]=new Player();var p=T.player[0];p.name="Orla";p.active=true;p.whoAmI=0;p.direction=1;
        p.Center=Port(0);
        Inspect(p);Require(!Lit(0),"cannot interact without lantern");
        var system=ModContent.GetInstance<Othersea>();
        void Terrain()=>system.PreUpdatePlayers();
        Vector2 bridge=Port(0)+new Vector2(288,20);
        float Step(bool through=false)=>Collision.TileCollision(bridge-new Vector2(10,42),new Vector2(0,10),20,42,through,through).Y;
        bool Wall()=>Collision.SolidCollision(Port(0)+new Vector2(105,-8),12,18);
        Terrain();
        Require(Step()==10&&Wall(),"no lamp: open abyss, impassable street");
        p.inventory[0].SetDefaults(ModContent.ItemType<InnerLantern>());
        p.Bottom=bridge;
        Terrain();
        Require(Step()==4&&Step(true)==10,"Terraria collision with real illuminated platform and down-through");
        p.Center=Port(0)+new Vector2(36,0);Terrain();
        Require(!Wall()&&Step()==10,"moving light: wall vanishes, bridge drops away");
        p.Center=Port(0)+new Vector2(112,0);Terrain();
        Inspect(p,3);Terrain();
        Require(!Wall(),"a restored wall cannot entomb an occupant");
        p.Center=Port(0);Terrain();Require(Wall(),"fallen gate returns after the player leaves");
        Inspect(p,3);Terrain();
        for(int i=0;i<ports.Length;i++){
            var floor=Port(i)+new Vector2(0,24);
            var chest=Vault(i);var socket=Latch(i);
            int side=Math.Sign(socket.X-chest.X);
            var a=ports.GetValue(i);
            int leading=(int)a.GetType().GetProperty("Leading",All).GetValue(a);
            var well=floor+new Vector2((24+leading*4)*side*16,0);
            bool Clear(Vector2 pos){
                p.Center=pos;Terrain();
                return !Collision.SolidCollision(pos-new Vector2(10,21),20,42);
            }
            for(int y=40;y<=60;y++)
                if(!Clear(well+new Vector2(0,y*16)))throw new Exception("Blocked shaft "+i+" at "+y);
            for(float x=chest.X;(well.X-x)*side>=0;x+=side*8)
                if(!Clear(new Vector2(x,chest.Y)))throw new Exception("Blocked vault "+i+" at "+x);
            if(!T.tile[(int)(chest.X/16),(int)(chest.Y+22)/16].HasTile)
                throw new Exception("Vault without floor "+i);
        }
        Require(true,"all 18 vaults accessible in lamplight");
        p.Center=Port(0);
        Inspect(p);Require(Lit(0),"light last ferry");
        // No socket is attached to the simulated player. Run the interactive
        // portion in local mode and exercise serialization separately.
        T.netMode=NetmodeID.SinglePlayer;
        p.Center=Vault(2);Inspect(p);Require(!Opened(2),"unlit vault denied");
        p.Center=Vault(0);Inspect(p);Inspect(p);
        Require(Opened(0)&&(int)Property("Caches")==1&&T.item.Any(d=>d!=null&&d.active&&d.ModItem is GlassSextant),"sextant drop and single-use chest");
        p.Center=Port(2);Inspect(p,2,0);Require(Vector2.Distance(p.Center,Port(2))<60,"unlit fast travel denied");
        p.Center=(Vector2)Call("Othersea","Goal",2);Inspect(p);Require((int)Call("Othersea","Score",2)==1,"bell fragment");
        p.Center=(Vector2)Call("Othersea","Bottle",0);Inspect(p);Inspect(p);
        Require((int)Property("Echoes")==1,"bottle redeemed only once");
        Inspect(p,1);Require(((Vector2[])Get("Posts")).All(v=>v==default),"tier gate");
        Call("Voyage","MergeCharts",0x7fffu);
        Inspect(p,1);Require(((Vector2[])Get("Posts"))[0]!=default,"stationary light");
        p.Center=Port(17);Inspect(p);Require(!Lit(17),"sanctuary needs all three routes");
        using var bytes=new MemoryStream();
        system.NetSend(new BinaryWriter(bytes));bytes.Position=0;
        system.NetReceive(new BinaryReader(bytes));
        Require(Lit(0)&&(int)Property("Echoes")==1&&bytes.Position==bytes.Length,"network state round trip");
        p.active=false;T.netMode=NetmodeID.Server;
        T.worldName="Othersea";
        WorldFile.SaveWorld(false);
        Require(File.Exists(file)&&File.Exists(Path.ChangeExtension(file,".twld")),"separate wld and twld");
        Put("cache",sub);
        sub.GetType().GetMethod("CopySubworldData",All).Invoke(sub,null);
        Invoke("LoadWorld");
        Require((bool)Property("Active")&&Lit(0)&&Opened(0)&&(int)Call("Othersea","Score",2)==1&&
            (int)Property("Echoes")==1&&((Vector2[])Get("Posts"))[0]!=default,"progress after disk reload");
        T.player[0]=p;p.active=true;T.netMode=NetmodeID.SinglePlayer;
        for(int i=1;i<ports.Length;i++){
            if(i==17)Require((bool)Property("CanOpen"),"cross-route unlock");
            for(int k=0;k<4&&!Lit(i);k++){
                p.Center=(Vector2)Call("Othersea","Goal",i);Inspect(p);
                if((bool)Call("Othersea","Fighting",i)){
                    foreach(var n in T.ActiveNPCs)if(n.ModNPC is DuskRay ray){
                        ray.AI();ray.OnKill();n.active=false;
                    }
                }
            }
            Require(Lit(i),"light station "+i);
            p.Center=Vault(i);Inspect(p);
            if(i>=7&&i<=11){
                Require(!Opened(i),"locked without power "+i);
                p.Center=Latch(i);Inspect(p,1);
                p.Center=Vault(i);Inspect(p);
            }
            Require(Opened(i),"vault "+i);
        }
        var held=p.GetModPlayer<Lightkeeper>();
        p.Center=Port(3)+new Vector2(0,-280);p.velocity=Vector2.Zero;
        p.controlJump=p.controlRight=true;
        for(int j=0;j<45;j++)held.PreUpdateMovement();
        Require(p.velocity.X>16&&p.velocity.Y< -13,"wind at unlocked speed");
        p.controlDown=true;
        for(int j=0;j<20;j++)held.PreUpdateMovement();
        Require(p.velocity.Y==0,"glide to horizontal");
        p.controlDown=p.controlJump=p.controlRight=false;
        p.Center=Port(3);p.velocity=Vector2.Zero;Inspect(p,2,0);
        Require(Vector2.Distance(p.Center,Port(0))<40,"lit station teleport");
        if(Environment.GetEnvironmentVariable("OTHERSEA_MOVIE")=="1")Footage(p);
        T.dedServ=true;T.gameMenu=true;T.myPlayer=255;p.active=false;T.netMode=NetmodeID.Server;
        sub.GetType().GetMethod("CopySubworldData",All).Invoke(sub,null);
        Put("current",null);Put("cache",sub);Invoke("LoadWorld");
        Require(!(bool)Property("Active")&&T.ActiveWorldFileData.Path==main.Path&&T.worldName=="Driftglass07"&&
            Voyage.Cleared(14)&&!Lit(0),"home terrain and flags isolated; voyage brought home");
        var twin=((IList)Read("subworlds")).Cast<ModType>().Single(t=>t.FullName=="Aftertides/DrownedSmall");
        var reference=new bool[T.maxTilesX,T.maxTilesY];
        for(int a=42;a<T.maxTilesX-42;a++)for(int b=42;b<T.maxTilesY-42;b++){
            Tile tile=T.tile[a,b];int id=tile.TileType;
            reference[a,b]=tile.HasUnactuatedTile&&T.tileSolid[id]&&!T.tileSolidTop[id]&&!T.tileContainer[id];
        }
        int bg=WorldGen.jungleBG,snow=WorldGen.snowBG,desert=WorldGen.desertBG;
        NPC.downedMoonlord=true;
        Put("main",main);Put("copiedData",new TagCompound());Put("cache",null);
        Invoke("CopyMainWorldData");
        Put("current",twin);Invoke("LoadWorld");
        Require((bool)Property("Active")&&(bool)TypeOf("Reflection").GetField("Here",All).GetValue(null)
            &&T.maxTilesX==4200&&T.maxTilesY==1200,"full-size mirror");
        Require(WorldGen.jungleBG==bg&&WorldGen.snowBG==snow&&WorldGen.desertBG==desert,"native biome background styles");
        int changed=0,restored=0,different=0;
        for(int a=42;a<T.maxTilesX-42;a++)for(int b=42;b<T.maxTilesY-42;b++){
            var tile=T.tile[a,b];
            bool old=tile.HasTile&&(tile.TileFrameX&15)!=0;
            if(old!=reference[a,b])different++;
            if(old!=tile.HasUnactuatedTile)changed++;
            if(old)restored++;
        }
        Require(different<510&&changed>5000,"source solids "+restored+", refuge edits "+different+", changed collisions "+changed);
        var sites=(Point[])TypeOf("Reflection").GetField("Sites",All).GetValue(null);
        T.player[0]=p;p.active=true;T.netMode=NetmodeID.SinglePlayer;
        for(int i=2;i<=4;i++){
            Require(sites[i]!=default,"original biome "+i+" "+sites[i]);
            p.Center=sites[i].ToVector2()*16+new Vector2(8,-21);
            Terrain();
            Require(!Collision.SolidCollision(p.position,p.width,p.height),"biome "+i+" safe");
        }
        if(Environment.GetEnvironmentVariable("OTHERSEA_MOVIE")=="1")Footage(p,true);
        T.dedServ=true;T.gameMenu=true;T.myPlayer=255;
        p.Center=sites[2].ToVector2()*16+new Vector2(8,-21);
        // The full camera sequence ends in darkness. Test both sides of the
        // actual interaction independently of the capture duration.
        if((bool)Call("Othersea","Shining",p))Inspect(p,3);
        Terrain();Inspect(p);
        Require(!(bool)Call("Reflection","Lit",2),"restoration denied in darkness");
        Inspect(p,3);Terrain();Inspect(p);
        Require((bool)Call("Reflection","Lit",2),"restored a jungle");
        p.inventory[1].SetDefaults(ItemID.SolarFlarePickaxe);
        p.selectedItem=1;
        var keeper=p.GetModPlayer<Lightkeeper>();
        typeof(Lightkeeper).GetField("Focus",All).SetValue(keeper,0);
        for(int k=0;k<80;k++)keeper.PreUpdate();
        Require((bool)Call("Othersea","Shining",p)&&(int)Call("Othersea","Range",p)>420&&p.HeldItem.pick>0,
            "lamp in bag, pick equipped, light reaches full size");
        var mined=new List<Point>();
        int mirror=ModContent.TileType<MirrorStone>();
        void Dig(bool live,bool ore){
            if((bool)Call("Othersea","Shining",p)!=live)Inspect(p,3);
            p.Center=sites[3].ToVector2()*16+new Vector2(8,-21);
            Terrain();
            var spot=sites[3];
            for(int b=spot.Y+1;b<spot.Y+17;b++)for(int a=spot.X-18;a<=spot.X+18;a++){
                var tile=T.tile[a,b];
                if(!tile.HasUnactuatedTile||tile.TileType!=mirror||(tile.TileFrameX&15)!=3||(tile.TileFrameY&15)!=3)continue;
                bool mineral=((live?tile.TileFrameX:tile.TileFrameY)&16384)!=0;
                if((bool)Call("TwoShores","Living",a,b)!=live||mineral!=ore)continue;
                int want=ore?(live?ModContent.ItemType<DewJade>():ModContent.ItemType<CinderAmber>()):
                    (live?ModContent.ItemType<HoneySand>():ModContent.ItemType<Windstone>());
                int Count()=>T.item.Where(q=>q!=null&&q.active&&q.type==want).Sum(q=>q.stack);
                int before=Count();
                WorldGen.KillTile(a,b,fail:true);
                Require(tile.HasTile&&Count()==before,"incomplete swing preserves cell");
                WorldGen.KillTile(a,b);
                Require(!tile.HasTile&&Count()==before+1,"one visible "+(live?"living":"ruin")+" "+(ore?"ore":"soil")+" mined");
                Inspect(p,3);Terrain();WorldGen.KillTile(a,b);
                Require(!tile.HasTile&&Count()==before+1,"same hole on opposite shore. No double harvest");
                mined.Add(new(a,b));
                return;
            }
            throw new Exception($"Missing test outcrop, living={live} ore={ore}");
        }
        Dig(true,true);Dig(false,true);Dig(true,false);Dig(false,false);
        if(!(bool)Call("Othersea","Shining",p))Inspect(p,3);
        p.selectedItem=0;
        var recorded=(Point[])sites.Clone();
        p.active=false;T.netMode=NetmodeID.Server;
        T.worldName="DrownedSmall";
        WorldFile.SaveWorld(false);
        Put("cache",twin);
        twin.GetType().GetMethod("CopySubworldData",All).Invoke(twin,null);
        Invoke("LoadWorld");
        Require(mined.All(q=>!T.tile[q.X,q.Y].HasTile)&&sites.SequenceEqual(recorded)&&(bool)Call("Reflection","Lit",2),
            "both faces remain mined, signs and lit sites preserved after save/reload");
        Require(WorldGen.jungleBG==bg&&WorldGen.snowBG==snow&&WorldGen.desertBG==desert,"saved native styles");
        p.active=false;T.netMode=NetmodeID.Server;
        twin.GetType().GetMethod("CopySubworldData",All).Invoke(twin,null);
        Put("current",null);Put("cache",twin);Invoke("LoadWorld");
        Require(!(bool)Property("Active")&&(bool)Call("Reflection","Lit",2)&&T.ActiveWorldFileData.Path==main.Path,
            "habitat record carried home");
        Require(mined.All(q=>T.tile[q.X,q.Y].HasUnactuatedTile==reference[q.X,q.Y]),"mining never changes the home save");
    }
    // Actual FNA shader and scenery, sampled over the generated terrain.
    // The harness substitutes a camera rail and a suit for the desktop client.
    void Footage(Player p,bool twin=false){
        if(g==null)Init();
        T.myPlayer=0;T.dedServ=false;
        T.BackgroundEnabled=true;T.ColorOfTheSkies=Color.White;
        var clock=typeof(T).GetField("_gameUpdateCount",All);
        var progress=typeof(Voyage).GetProperty("Completed",All);
        var previous=Voyage.Completed;
        int flags=(int)Get("Flames");
        using var output=File.Create(root+(twin?"/build/biomes.rgba":"/build/sea.rgba"));
        var pixels=new byte[W*H*4];
        bool quick=Environment.GetEnvironmentVariable("OTHERSEA_SHORT")=="1";
        typeof(Othersea).GetField("Opened",All).SetValue(null,0);
        Array.Clear((Vector2[])Get("Posts"));
        var keeper=p.GetModPlayer<Lightkeeper>();
        void Set(string name,object value)=>typeof(Lightkeeper).GetField(name,All).SetValue(keeper,value);
        foreach(int i in twin?new[]{2,3,4}:new[]{0,8,14,7}){
            int sign=i==0||i==14||i==17?1:-1;
            typeof(Othersea).GetField("Flames",All).SetValue(null,flags&~(1<<i));
            Vector2 home=twin?(Vector2)Call("Reflection","Centre",i):i==7?Vault(i)+new Vector2(193,0):Port(i);
            p.direction=sign;
            for(int tick=0;tick<150;tick+=quick?30:1){
                bool lowered=tick<23||tick>=139;
                int x=i==7?0:(int)(MathHelper.SmoothStep(0,302,Math.Clamp((tick-79)/50f,0,1))*sign);
                if(twin)x=0;
                if(i==7)x=(int)MathHelper.SmoothStep(0,-188,Math.Clamp((tick-75)/48f,0,1));
                if(i==7&&tick>=139)lowered=false;
                if(twin)progress.SetValue(null,tick<41?0u:previous);
                int focus=twin?Math.Min(Math.Clamp((tick-41)*2,0,78),Math.Max(0,78-Math.Max(0,tick-91)*6)):Math.Clamp((tick-23)*2-Math.Max(0,tick-81)*7,0,78);
                Set("Lowered",lowered);Set("Focus",lowered?0:focus);
                if(twin&&(tick==30||tick==90||tick==120)){
                    int radius=(int)Call("Othersea","Range",p);
                    Require(radius==(tick==30?128:tick==90?562:216),$"Lantern radius {radius} px at {tick}");
                }
                clock.SetValue(null,(uint)(240+tick*2+180*i));
                p.Center=home+new Vector2(x,i==7||twin?0:3);
                ModContent.GetInstance<Othersea>().PreUpdatePlayers();
                T.screenPosition=home-new Vector2(W/2,H/2);
                T.screenPosition.X+=(int)(x*.36f);
                g.SetRenderTarget(target);g.Clear(Color.Black);
                if(twin)NativeSky(i,tick);
                Call("OtherseaArt","Paint",batch,Matrix.Identity);
                batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Matrix.Identity);
                int left=(int)T.screenPosition.X/16,top=(int)T.screenPosition.Y/16;
                for(int a=left;a<=left+W/16+1;a++)for(int b=top;b<=top+H/16+1;b++){
                    var tile=T.tile[a,b];
                    if(!tile.HasUnactuatedTile)continue;
                    var block=TileLoader.GetTile(tile.TileType);
                    if(block is not Thalassite&&block is not ShoreLayer&&block is not MirrorStone)continue;
                    int width=16,height=16,off=0;short fx=0,fy=0;
                    block.SetDrawPositions(a,b,ref width,ref off,ref height,ref fx,ref fy);
                    batch.Draw(maps[twin?"Othersea/Earth":"Othersea/Cliff"],new Vector2(a*16,b*16)-T.screenPosition,
                        new Rectangle(fx,fy,16,16),twin?new Color(250,249,246):fy>=1152?new Color(247,243,233):new Color(185,195,212));
                }
                if(!twin)Call("OtherseaArt","Overhangs",batch);
                Vector2 avatar=p.Center-T.screenPosition-new Vector2(20,30);
                void Layer(string key,int frame=0){
                    var tex=maps["Wardrobe/AtelierSkywhaleGuard"+key];
                    batch.Draw(tex,avatar,new Rectangle(0,frame*56,40,56),Color.White,0,Vector2.Zero,1,
                        sign<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
                }
                Layer("Boots_Legs",x==0||tick>=129?0:7+Math.Abs(x/5)%13);Layer("Coat_Body");Layer("Helm_Head");
                batch.End();g.SetRenderTarget(null);
                target.GetData(pixels);output.Write(pixels);
            }
            Log("Rendered station "+i);
            progress.SetValue(null,previous);
        }
        typeof(Othersea).GetField("Flames",All).SetValue(null,flags);
        Require(!(bool)TypeOf("OtherseaArt").GetField("failed",All).GetValue(null),"HLSL reveal shader active");
    }
}
