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
    // This stage draws its own sky and terrain, without a combat trace.
    static bool CombatLog => false;
    static bool daylight => false;
    static bool wallTest => false;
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
    static Vector2 Shaft(int i)=>(Vector2)Call("Othersea","Shaft",i);
    static bool Opened(int i)=>(bool)Call("Othersea","Claimed",i);
    static bool Lit(int i)=>(bool)Call("Othersea","IsLit",i);
    static object MapKey(string key)=>Enum.Parse(TypeOf("ChartPoint"),key);
    static Point Landing(string key)=>(Point)Call("HarbourWorld","Site",MapKey(key));
    static bool WasOpened(string key)=>(bool)Call("HarbourWorld","Claimed",MapKey(key));
    static string Fishery(Point at)=>Call("Fisheries","At",at.X,at.Y).ToString();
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
        foreach(string label in new[]{"StarWest","StarEast","StarHarbour"}){
            var place=Landing(label);int count=0;
            if(place!=default)for(int x=place.X-17;x<=place.X+17;x++){
                int y=place.Y;
                while(y<place.Y+25 && T.tile[x,y].LiquidType==LiquidID.Water && T.tile[x,y].LiquidAmount>0 &&
                    !WorldGen.SolidTile(x,y)){ count++;y++; }
            }
            Require(place!=default&&count>=300&&Fishery(place)=="Reach",label+" star pool "+place+" water="+count);
        }
        Require(Landing("StarWest").X<Landing("StarHarbour").X&&Landing("StarHarbour").X<Landing("StarEast").X,
            "port, western and eastern fisheries agree with their map labels");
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
        if(CheckWildlife)Islands(p);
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
            var chest=Vault(i);
            var well=new Vector2(Shaft(i).X,floor.Y);
            int side=Math.Sign(well.X-chest.X);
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
        Inspect(p,3);Inspect(p);Require(!Lit(2),"dark station stays closed");
        Inspect(p,3);Inspect(p);Require(Lit(2),"light the bell station directly");
        Vector2 Waypoint(int i,Vector2 from)=>(Vector2)Call("Othersea","Waypoint",i,from);
        Require(Waypoint(2,Port(2))==Shaft(2)&&Waypoint(2,Shaft(2))==new Vector2(Shaft(2).X,Vault(2).Y)
            &&Waypoint(2,Shaft(2)+new Vector2(0,165)).X==Shaft(2).X
            &&Waypoint(2,Vault(2))==Vault(2),"sextant follows the well and lower gallery");
        ((byte[])Get("Beats"))[5]=1; // progress from a pre-shortcut world
        p.Center=Port(12);Inspect(p);Require(Lit(12),"find sky gate before the Duchess");
        p.Center=Vault(12);Inspect(p);Require(!Opened(12),"sky vault still needs the Duchess");
        p.Center=Vault(7);Inspect(p);Require(!Lit(7)&&!Opened(7),"deep vault still needs the Orchestra");
        p.Center=(Vector2)Call("Othersea","Bottle",0);Inspect(p);Inspect(p);
        Require((int)Property("Echoes")==1,"bottle redeemed only once");
        Inspect(p,1);Require(((Vector2[])Get("Posts")).All(v=>v==default),"tier gate");
        ForgeChecks(p);
        Call("Voyage","MergeCharts",0x3fffu);
        var cut=MineIslands();
        var posts=(Vector2[])Get("Posts");
        Inspect(p,1);Require(posts[0]!=default,"stationary light");
        p.Center=Vault(7)-new Vector2(90,0);
        posts[1]=Vault(7)+new Vector2(175,0);
        Inspect(p);Require(!Lit(7)&&!Opened(7),"a beacon beyond the light radius cannot power a cache");
        posts[1]=default;
        Inspect(p,1);Require((bool)Call("Othersea","Power",7)&&!Opened(7),"place a light at the coffer without auto-looting");
        Require(posts[1].X>Vault(7).X&&Vector2.Distance(p.Center,posts[1])>86,"post stands clear of player and chest");
        Inspect(p,3);Inspect(p);Inspect(p);
        Require(Lit(7)&&Opened(7)&&T.item.Count(d=>d!=null&&d.active&&d.type==ItemID.BottomlessBucket)==1,
            "side entrance lights a gate and awards its cache once by beacon light");
        Inspect(p,1);Inspect(p,3);Require(posts[1]==default,"take the beacon home from the chest");
        p.Center=Vault(10)+new Vector2(81,0);Inspect(p,1);Inspect(p);
        Require(posts[1].X<Vault(10).X,"mirrored approach places the beacon to the left");
        Require((bool)Call("Othersea","Power",10)&&!Lit(10)&&!Opened(10),"a beacon cannot skip the watch");
        Inspect(p,1);
        p.Center=Vault(12);Inspect(p);Require(!Opened(12),"Orchestra alone does not grant sky loot");
        var mainland=TypeOf("Reflection").GetField("Saved",All);
        var islands=typeof(Othersea).GetField("Flames",All);
        var oldHabitats=mainland.GetValue(null);var litGates=Get("Flames");
        islands.SetValue(null,0);mainland.SetValue(null,0xfe);
        Require(!(bool)Property("CanOpen"),"seven discoveries cannot replace the Duchess");
        Call("Voyage","MergeCharts",0x7fffu);
        Require((bool)Property("CanOpen"),"mainland alone can reach the sanctuary");
        mainland.SetValue(null,0x7e);islands.SetValue(null,1<<17);
        Require(!(bool)Property("CanOpen"),"sanctuary cannot be its own seventh stop");
        islands.SetValue(null,1);Require((bool)Property("CanOpen"),"both shores contribute");
        islands.SetValue(null,litGates);mainland.SetValue(null,oldHabitats);
        p.Center=Port(17);Inspect(p);Require(!Lit(17),"sanctuary still locked before the seventh discovery");
        using var bytes=new MemoryStream();
        system.NetSend(new BinaryWriter(bytes));bytes.Position=0;
        system.NetReceive(new BinaryReader(bytes));
        Require(Lit(0)&&Lit(7)&&Opened(7)&&((byte[])Get("Beats"))[5]==1&&(int)Property("Echoes")==1&&bytes.Position==bytes.Length,"network state round trip");
        p.active=false;T.netMode=NetmodeID.Server;
        T.worldName="Othersea";
        WorldFile.SaveWorld(false);
        Require(File.Exists(file)&&File.Exists(Path.ChangeExtension(file,".twld")),"separate wld and twld");
        Put("cache",sub);
        sub.GetType().GetMethod("CopySubworldData",All).Invoke(sub,null);
        Invoke("LoadWorld");
        Require((bool)Property("Active")&&Lit(0)&&Opened(0)&&Lit(2)&&Lit(7)&&Opened(7)&&((byte[])Get("Beats"))[5]==1&&
            (int)Property("Echoes")==1&&((Vector2[])Get("Posts"))[0]!=default,"progress after disk reload");
        T.player[0]=p;p.active=true;T.netMode=NetmodeID.SinglePlayer;
        if(Environment.GetEnvironmentVariable("OTHERSEA_FORGE")=="1")ForgeViews(p);
        VerifyMarrow(cut);
        foreach(int i in new[]{1,3,5}){
            var port=ports.GetValue(i);
            int first=(int)port.GetType().GetProperty("Leading",All).GetValue(port);
            int k=i==5?(first+2)%3:first;
            p.Center=(Vector2)port.GetType().GetMethod("Find",All).Invoke(port,new object[]{k});
            Inspect(p);
            Require(Lit(i)&&((byte[])Get("Beats"))[i]==0,"single optional landmark lights gate "+i);
        }
        for(int i=1;i<ports.Length;i++){
            if(i==17)Require((bool)Property("CanOpen"),"island route unlock");
            if(!Lit(i)){
                p.Center=Port(i);Inspect(p);
                if(i is 4 or 10 or 15 or 16){
                    Require(!Lit(i)&&(bool)Call("Othersea","Fighting",i),"watch starts before activation "+i);
                    foreach(var n in T.ActiveNPCs)if(n.ModNPC is DuskRay ray){
                        ray.AI();ray.OnKill();n.active=false;
                    }
                }
            }
            Require(Lit(i),"light station "+i);
            if(!Opened(i)){
                p.Center=Vault(i);Inspect(p);
                if(i>=7&&i<=11){
                    Require(!Opened(i),"locked without power "+i);
                    Inspect(p,1);Inspect(p);
                }
            }
            Require(Opened(i),"vault "+i);
        }
        Require((int)Property("Caches")==18,"all 18 caches claimed");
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
        if(Environment.GetEnvironmentVariable("OTHERSEA_GATES")=="1")Footage(p,gates:true);
        if(Environment.GetEnvironmentVariable("OTHERSEA_MOVIE")=="1")Footage(p);
        if(CheckWildlife)Encounters(p,null,true);
        if(Environment.GetEnvironmentVariable("OTHERSEA_SONG")=="1"){
            var rng=T.rand;
            try{SongCheck(T.player[0]=new Player{whoAmI=0,active=true,name="Maris"});}
            finally{T.player[0]=p;T.rand=rng;}
        }
        T.dedServ=true;T.gameMenu=true;T.myPlayer=255;p.active=false;T.netMode=NetmodeID.Server;
        sub.GetType().GetMethod("CopySubworldData",All).Invoke(sub,null);
        Put("current",null);Put("cache",sub);Invoke("LoadWorld");
        Require(!(bool)Property("Active")&&T.ActiveWorldFileData.Path==main.Path&&T.worldName=="Driftglass07"&&
            Voyage.Cleared(14)&&!Lit(0),"home terrain and flags isolated; voyage brought home");
        string scenario=Environment.GetEnvironmentVariable("OTHERSEA_MINE");
        bool empty=scenario is "void" or "medium" or "large",quarry=scenario=="quarry";
        (int width,int height,string size)=scenario switch{
            "large"=>(8400,2400,"Large"),"medium"=>(6400,1800,"Medium"),_=>(4200,1200,"Small")};
        var twin=((IList)Read("subworlds")).Cast<ModType>().Single(t=>t.FullName=="Aftertides/Drowned"+size);
        if(size!="Small"){
            T.maxTilesX=width;T.maxTilesY=height;WorldGen.setWorldSize();WorldGen.clearWorld();
            T.spawnTileX=width/2;T.spawnTileY=height/4;
            T.worldSurface=height*.26;T.rockLayer=height*.37;
            Call("Voyage","MergeCharts",0x7fffu);
        }
        // Alter only the in-memory fixture just before its first survey.
        // Keep an independent copy of its pristine support map to test return.
        var pristine=new int[T.maxTilesX,T.maxTilesY];
        var reference=new bool[T.maxTilesX,T.maxTilesY];
        for(int a=42;a<T.maxTilesX-42;a++)for(int b=42;b<T.maxTilesY-42;b++){
            Tile tile=T.tile[a,b];int id=tile.TileType;
            pristine[a,b]=tile.HasTile?id+1:0;
            if(empty||quarry&&(id is TileID.SnowBlock or TileID.IceBlock or TileID.BreakableIce||a>=2020&&a<2026))
                tile.ClearTile();
            if(empty||scenario=="dry")tile.LiquidAmount=0;
            reference[a,b]=tile.HasUnactuatedTile&&T.tileSolid[id]&&!T.tileSolidTop[id]&&!T.tileContainer[id];
        }
        int bg=WorldGen.jungleBG,snow=WorldGen.snowBG,desert=WorldGen.desertBG;
        NPC.downedMoonlord=true;
        Put("main",main);Put("copiedData",new TagCompound());Put("cache",null);
        Invoke("CopyMainWorldData");
        Put("current",twin);
        string legacy=Environment.GetEnvironmentVariable("OTHERSEA_LEGACY");
        if(!string.IsNullOrEmpty(legacy)){
            string outer=(string)lib.GetProperty("CurrentPath",All).GetValue(null);
            Require(Path.GetFullPath(outer).StartsWith(root+"/build/save/Worlds/"),"isolated upgrade");
            File.Copy(legacy,outer);
            File.Copy(Path.ChangeExtension(legacy,".twld"),Path.ChangeExtension(outer,".twld"));
        }
        Invoke("LoadWorld");
        Require((bool)Property("Active")&&(bool)TypeOf("Reflection").GetField("Here",All).GetValue(null)
            &&T.maxTilesX==width&&T.maxTilesY==height,"full-size mirror "+size);
        Require(WorldGen.jungleBG==bg&&WorldGen.snowBG==snow&&WorldGen.desertBG==desert,"native biome background styles");
        int goldID=ModContent.TileType<OldGoldLock>();
        int changed=0,restored=0,different=0,furniture=0;
        var coffers=new[]{"GoldOne","GoldTwo","GoldThree","GoldFour"}.Select(Landing).ToArray();
        Require(Landing("StarWest")==default,"no leaked star-fishery addresses");
        if(string.IsNullOrEmpty(legacy)){
            Point pool=Landing("Ruins");
            int PoolSize(Point at){
                if(at==default)return 0;
                bool Water(int u,int v)=>WorldGen.InWorld(u,v,42)&&!T.tile[u,v].HasTile&&
                    T.tile[u,v].LiquidAmount>0&&T.tile[u,v].LiquidType==LiquidID.Water;
                int x=at.X, amount=0;
                while(Water(x-1,at.Y))x--;
                for(;Water(x,at.Y);x++)
                    for(int y=at.Y;Water(x,y);y++)amount++;
                return amount;
            }
            int capacity=PoolSize(pool);
            Require(capacity>=300&&Fishery(pool)=="Reflection","usable mirror pool "+pool+" cells="+capacity);
            Require(coffers.All(c=>c!=default)&&coffers.Distinct().Count()==4,"four distinct mainland gold coffers");
            foreach(var at in coffers)
                Require((bool)Call("HarbourWorld","Present",Call("HarbourWorld","Find",at),goldID) &&
                    !Collision.SolidCollision(at.ToWorldCoordinates(0,0),48,32),"non-blocking 3x2 coffer "+at);
        }
        for(int a=42;a<T.maxTilesX-42;a++)for(int b=42;b<T.maxTilesY-42;b++){
            var tile=T.tile[a,b];
            // Only the 24 explicitly registered furniture cells may occupy
            // empty space. Never excuse a replaced solid, collision or platform.
            if(tile.HasTile && tile.TileType==goldID){
                if(T.tileSolid[goldID]||T.tileSolidTop[goldID]||(!empty&&reference[a,b])||
                    !coffers.Any(q=>a>=q.X&&a<q.X+3&&b>=q.Y&&b<q.Y+2))
                    throw new Exception($"Illegal coffer {a},{b}");
                furniture++;continue;
            }
            bool old=tile.HasTile&&(tile.TileFrameX&15)!=0;
            if(old!=reference[a,b])different++;
            if(old!=tile.HasUnactuatedTile||old!=(tile.HasTile&&(tile.TileFrameY&15)!=0))changed++;
            if(quarry&&a>=2020&&a<2026&&tile.HasUnactuatedTile)throw new Exception("Shaft was plugged");
            if(string.IsNullOrEmpty(legacy)&&!empty&&!reference[a,b]&&tile.HasUnactuatedTile)throw new Exception("Filled a tunnel at "+a+","+b);
            if(old)restored++;
        }
        if(!string.IsNullOrEmpty(legacy)){
            Require(changed==0&&different>50000&&restored>2400000,"old save normalized to one solid map");
            var before=new bool[T.maxTilesX,T.maxTilesY];
            for(int a=42;a<T.maxTilesX-42;a++)for(int b=42;b<T.maxTilesY-42;b++)before[a,b]=T.tile[a,b].HasTile;
            T.worldName="Drowned"+size;
            WorldFile.SaveWorld(false);
            Put("cache",twin);
            twin.GetType().GetMethod("CopySubworldData",All).Invoke(twin,null);
            Invoke("LoadWorld");
            int errors=0;
            for(int a=42;a<T.maxTilesX-42;a++)for(int b=42;b<T.maxTilesY-42;b++){
                var tile=T.tile[a,b];
                if(before[a,b]!=tile.HasUnactuatedTile||tile.HasTile&&(tile.TileFrameX&15)!=(tile.TileFrameY&15))errors++;
            }
            Require(errors==0,"old save upgrade idempotent across a second load");
            return;
        }
        Require(furniture==24,"24 furniture cells on open ground");
        int recovery=(int)TypeOf("Reflection").GetField("Recovered",All).GetValue(null);
        Require((empty?restored>1000000&&(recovery&1)!=0:different==0&&(recovery&1)==0)&&changed==0,
            "source solids "+restored+", edits "+different+", mismatched collisions "+changed+", recovery "+recovery);
        if(quarry)Require((recovery&16)!=0,"ice restored without filling the test shaft");
        var sites=(Point[])TypeOf("Reflection").GetField("Sites",All).GetValue(null);
        if(Environment.GetEnvironmentVariable("OTHERSEA_MOVIE")=="1"){
            var survey=new byte[width*height];
            for(int b=42;b<height-42;b++)for(int a=42;a<width-42;a++){
                var t=T.tile[a,b];
                if(t.HasUnactuatedTile)survey[b*width+a]=(byte)(t.TileFrameX&15);
            }
            File.WriteAllBytes(root+"/build/habitats.u8",survey);
            File.WriteAllLines(root+"/build/sites.txt",sites.Select(p=>p.X+" "+p.Y));
        }
        T.player[0]=p;p.active=true;T.netMode=NetmodeID.SinglePlayer;
        if(CheckWildlife)HabitatPools(p,sites);
        Log($"Ground {T.worldSurface}, rock {T.rockLayer}");
        for(int i=1;i<=15;i++){
            int scene=(int)Call("OtherseaArt","SceneAt",i,new Point(1128,(int)T.worldSurface+42));
            Require((bool)Call("OtherseaArt","Interior",scene),"no sky below ground "+i);
            Require(sites[i]!=default,"habitat "+i+" "+sites[i]);
            p.Center=sites[i].ToVector2()*16+new Vector2(8,-21);
            Terrain();
            var site=sites[i];
            bool Footing()=>!Collision.SolidCollision(p.position,p.width,p.height)
                &&Collision.TileCollision(p.position,new Vector2(0,12),p.width,p.height).Y==0;
            Require(Footing()&&(T.tile[site.X,site.Y].TileFrameX&15)==i,"habitat "+i+" safe");
            Inspect(p,3);Terrain();
            Require(Footing()&&!(bool)Call("TwoShores","Living",site.X,site.Y),"dark support "+i);
            Inspect(p,3);Terrain();
            Require(Footing()&&(bool)Call("TwoShores","Living",site.X,site.Y),"lit support "+i);
        }
        bool film=Environment.GetEnvironmentVariable("OTHERSEA_MOVIE")=="1";
        bool depth=film&&Environment.GetEnvironmentVariable("OTHERSEA_DEPTH")=="1";
        if(film&&!depth)Footage(p,true);
        T.dedServ=true;T.gameMenu=true;T.myPlayer=255;
        var mined=new List<Point>();
        var drops=new HashSet<int>();
        for(int i=1;i<=15;i++){
            var site=sites[i];
            p.Center=site.ToVector2()*16+new Vector2(8,-21);
            for(int side=0;side<2;side++){
                bool living=side==1;
                if((bool)Call("Othersea","Shining",p)!=living)Inspect(p,3);
                Terrain();
                bool done=false;
                for(int b=site.Y-3;b<=site.Y+9&&!done;b++)for(int a=site.X-9;a<=site.X+9;a++){
                    var tile=T.tile[a,b];
                    if(!tile.HasUnactuatedTile||(tile.TileFrameX&15)!=i||b==site.Y&&Math.Abs(a-site.X)<=2)continue;
                    if((bool)Call("TwoShores","Living",a,b)!=living||((living?tile.TileFrameX:tile.TileFrameY)&16384)!=0)continue;
                    var block=TileLoader.GetTile(tile.TileType);
                    int index=block.GetMapOption(a,b);
                    var item=block.GetItemDrops(a,b).Single();
                    Require(item.ModItem is ShoreSample sample&&sample.Index==index&&index%2==side&&
                        (int)Call("Strata","Band",index)==i&&drops.Add(item.type)&&
                        TileLoader.GetTile(item.createTile) is ShoreSampleTile built&&built.Index==index,
                        $"distinct harvest, map and placed block {i}/{side}: {item.ModItem.Name}");
                    int Count()=>T.item.Where(z=>z!=null&&z.active&&z.type==item.type).Sum(z=>z.stack);
                    int before=Count();
                    WorldGen.KillTile(a,b);
                    Inspect(p,3);Terrain();
                    Require(!tile.HasTile&&Count()==before+1,"exactly one sample across both states "+i+"/"+side);
                    mined.Add(new(a,b));
                    done=true;break;
                }
                if(!done)throw new Exception("No reachable sample "+i+"/"+side);
            }
        }
        Require(drops.Count==30,"30 distinct usable block drops");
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
        int reach=(int)Call("Othersea","Range",p);
        p.AddBuff(ModContent.BuffType<ClearSong>(),1200);
        Require(Math.Abs(reach*1.2f-(int)Call("Othersea","Range",p))<1,"lantern bonus in mirror world");
        p.ClearBuff(ModContent.BuffType<ClearSong>());
        var firstChest=coffers[0];
        int Crates()=>T.item.Where(q=>q!=null&&q.active&&q.ModItem is MirrorCrate).Sum(q=>q.stack);
        void OpenChest()=>Call("HarbourWorld","Open",p,MapKey("GoldOne"));
        int beforeChest=Crates();
        p.Center=firstChest.ToWorldCoordinates(193,16);OpenChest();
        Require(!WasOpened("GoldOne"),"coffer reach enforced");
        p.Center=firstChest.ToWorldCoordinates(24,16); Terrain();
        OpenChest();Inspect(p,3);Terrain();OpenChest();
        Require(WasOpened("GoldOne")&&Crates()==beforeChest+1&&Fishery(firstChest)=="Reflection",
            "single shared coffer claim in both states");
        int mirror=ModContent.TileType<MirrorStone>();
        void Dig(bool live,bool ore){
            if((bool)Call("Othersea","Shining",p)!=live)Inspect(p,3);
            p.Center=sites[3].ToVector2()*16+new Vector2(8,-21);
            // Switching the lamp at the gold coffer restarts its 78-tick focus.
            if(live)for(int t=0;t<80;t++)keeper.PreUpdate();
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
        T.worldName="Drowned"+size;
        WorldFile.SaveWorld(false);
        Put("cache",twin);
        twin.GetType().GetMethod("CopySubworldData",All).Invoke(twin,null);
        Invoke("LoadWorld");
        Require(mined.All(q=>!T.tile[q.X,q.Y].HasTile)&&sites.SequenceEqual(recorded)&&(bool)Call("Reflection","Lit",2),
            "both faces remain mined, signs and lit sites preserved after save/reload");
        Point afterPool=Landing("Ruins");
        Require(afterPool!=default&&T.tile[afterPool.X,afterPool.Y].LiquidAmount>0&&Fishery(afterPool)=="Reflection",
            "ruins fishery survives save and reload");
        Require(WasOpened("GoldOne")&&!WasOpened("GoldTwo")&&coffers[0]==Landing("GoldOne"),
            "coffers and claims preserved after save/reload");
        Require(recovery==(int)TypeOf("Reflection").GetField("Recovered",All).GetValue(null),"preserved recovery across reload");
        Require(WorldGen.jungleBG==bg&&WorldGen.snowBG==snow&&WorldGen.desertBG==desert,"saved native styles");
        // Only after the last save. The camera fixture never reaches disk.
        if(Environment.GetEnvironmentVariable("OTHERSEA_MOON")=="1"){
            T.player[0]=p;p.active=true;T.netMode=NetmodeID.SinglePlayer;
            MoonCheck(p,sites);
            T.dedServ=true;T.gameMenu=true;T.myPlayer=255;
        }
        if(CheckWildlife){
            T.player[0]=p;p.active=true;T.netMode=NetmodeID.SinglePlayer;
            Encounters(p,sites);
            T.dedServ=true;T.gameMenu=true;T.myPlayer=255;
        }
        if(depth){
            Require(!quarry&&!empty&&size=="Small","depth study uses the original small fixture");
            T.player[0]=p;p.active=true;T.netMode=NetmodeID.SinglePlayer;
            Footage(p,true,true);
            T.dedServ=true;T.gameMenu=true;T.myPlayer=255;
        }
        p.active=false;T.netMode=NetmodeID.Server;
        twin.GetType().GetMethod("CopySubworldData",All).Invoke(twin,null);
        Put("current",null);Put("cache",twin);Invoke("LoadWorld");
        Require(!(bool)Property("Active")&&(bool)Call("Reflection","Lit",2)&&T.ActiveWorldFileData.Path==main.Path,
            "habitat record carried home");
        if(CheckWildlife)Require(Pool(p,sites[1]).ContainsKey(0),"normal spawns restored at home");
        if(size!="Small")return; // Original fixture on disk is a small world.
        foreach(Point q in mined){
            Tile original=T.tile[q.X,q.Y];
            int actual=original.HasTile?original.TileType+1:0;
            if(actual!=pristine[q.X,q.Y])throw new Exception($"Changed home tile at {q} expected {pristine[q.X,q.Y]} got {actual}");
        }
        Require(true,"home tile identities include non-solid decorations, remain unchanged");
    }
    // Actual FNA shader and scenery, sampled over the generated terrain.
    // The harness substitutes a camera rail and a suit for the desktop client.
    // Keep the actual cave's contours. Change its material so all eight
    // environments can be compared at identical coordinates, even the
    // mutually exclusive infections. The last shot uses a test shaft.
    static Vector2 StudySite(int i){
        const int x=1128,y=414;
        if(i!=0){
            for(int a=x-48;a<=x+48;a++)for(int b=y-42;b<=y+42;b++){
                var t=T.tile[a,b];
                if(!t.HasTile||t.TileType!=ModContent.TileType<MirrorStone>())continue;
                t.TileFrameX=(short)((t.TileFrameX&16384)|i);
                t.TileFrameY=(short)((t.TileFrameY&16384)|i);
            }
            return new Vector2(x*16+8,y*16-21);
        }
        int roof=(int)T.worldSurface-28;
        for(int a=x-48;a<=x+48;a++)for(int b=roof-60;b<=roof+86;b++){
            var t=T.tile[a,b];t.ClearTile();
            if(Math.Abs(x-a)<6||b<roof+(int)(Math.Sin(a*.17)*2))continue;
            t.ResetToType((ushort)ModContent.TileType<MirrorStone>());
            t.TileFrameX=t.TileFrameY=1;
        }
        return new Vector2(x*16+8,(roof-6)*16);
    }
    void Ground(bool twin,Player p,int sign,int x,int tick,Terraria.DataStructures.TileDrawInfo lighting){
        int left=(int)T.screenPosition.X/16,top=(int)T.screenPosition.Y/16;
        for(int a=left;a<=left+W/16+1;a++)for(int b=top;b<=top+H/16+1;b++){
            var tile=T.tile[a,b];
            if(!tile.HasUnactuatedTile)continue;
            var block=TileLoader.GetTile(tile.TileType);
            if(block is MarrowVein){
                Call("MarrowVein","DrawBasalt",batch,a,b,new Vector2(a*16,b*16)-T.screenPosition,Color.White);
                continue;
            }
            if(block is MirrorForgeTile or ShoreSampleTile){
                int w=16,h=16,dy=0;short u=tile.TileFrameX,v=tile.TileFrameY;
                block.SetDrawPositions(a,b,ref w,ref dy,ref h,ref u,ref v);
                batch.Draw(maps[block.Texture["Aftertides/Assets/".Length..]],
                    new Vector2(a*16,b*16+dy)-T.screenPosition,new Rectangle(u,v,w,h),Color.White);
                continue;
            }
            if(block is not Thalassite&&block is not ShoreLayer&&block is not MirrorStone)continue;
            int width=16,height=16,off=0;short fx=0,fy=0;
            block.SetDrawPositions(a,b,ref width,ref off,ref height,ref fx,ref fy);
            if(twin){
                lighting.tileLight=b>T.worldSurface?new Color(100,98,98):new Color(229,221,205);
                block.DrawEffects(a,b,batch,ref lighting);
            }
            batch.Draw(maps[twin?"Othersea/Earth":"Othersea/Cliff"],new Vector2(a*16,b*16)-T.screenPosition,
                new Rectangle(fx,fy,16,16),twin?lighting.tileLight:fy>=1152?new Color(247,243,233):new Color(185,195,212));
        }
        if(!twin)Call("OtherseaArt","Overhangs",batch);
        Vector2 avatar=p.Center-T.screenPosition-new Vector2(20,30);
        void Layer(string key,int frame=0){
            var tex=maps["Wardrobe/AtelierSkywhaleGuard"+key];
            batch.Draw(tex,avatar,new Rectangle(0,frame*56,40,56),Color.White,0,Vector2.Zero,1,
                sign<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
        }
        Layer("Boots_Legs",x==0||tick>=129?0:7+Math.Abs(x/5)%13);Layer("Coat_Body");Layer("Helm_Head");
    }
    void Footage(Player p,bool twin=false,bool depth=false,bool gates=false){
        if(g==null)Init();
        T.myPlayer=0;T.dedServ=false;
        T.BackgroundEnabled=true;T.ColorOfTheSkies=Color.White;
        var clock=typeof(T).GetField("_gameUpdateCount",All);
        var progress=typeof(Voyage).GetProperty("Completed",All);
        var previous=Voyage.Completed;
        int flags=(int)Get("Flames");
        int opened=(int)Get("Opened");
        var posts=(Vector2[])Get("Posts");
        var placed=(Vector2[])posts.Clone();
        using var output=File.Create(root+(gates?"/build/gates.rgba":twin?"/build/biomes.rgba":"/build/sea.rgba"));
        var pixels=new byte[W*H*4];
        bool quick=!gates&&Environment.GetEnvironmentVariable("OTHERSEA_SHORT")=="1";
        typeof(Othersea).GetField("Opened",All).SetValue(null,0);
        Array.Clear(posts);
        var keeper=p.GetModPlayer<Lightkeeper>();
        var previousPlayer=(p.Center,p.direction);
        var lantern=new[]{"Lowered","Focus","Delay"}.ToDictionary(name=>name,
            name=>typeof(Lightkeeper).GetField(name,All).GetValue(keeper));
        void Set(string name,object value)=>typeof(Lightkeeper).GetField(name,All).SetValue(keeper,value);
        int[] bands={2,3,4,1,5,6,7,8,9,10,11,12,13,14,15};
        if(depth)bands=new[]{2,3,4,1,9,10,11,14,0};
        int shot=0;
        var lighting=new Terraria.DataStructures.TileDrawInfo();
        foreach(int i in gates?new[]{2,7}:twin?bands:new[]{0,8,14,7}){
            shot++;
            int sign=i==0||i==14||i==17?1:-1;
            typeof(Othersea).GetField("Flames",All).SetValue(null,flags&~(1<<i));
            Vector2 home=depth?StudySite(i):twin?(Vector2)Call("Reflection","Centre",i):i==7?Vault(i)+new Vector2(193,0):Port(i);
            if(gates){home=i==7?Vault(i):Port(i);sign=1;}
            p.direction=sign;
            if(depth)TypeOf("OtherseaArt").GetField("previousEye",All).SetValue(null,Vector2.Zero);
            for(int tick=0;tick<150;tick+=quick?30:1){
                bool lowered=tick<23||tick>=139;
                int x=i==7?0:(int)(MathHelper.SmoothStep(0,302,Math.Clamp((tick-79)/50f,0,1))*sign);
                if(twin)x=0;
                if(!twin&&i==7)x=(int)MathHelper.SmoothStep(0,-188,Math.Clamp((tick-75)/48f,0,1));
                if(!twin&&i==7&&tick>=139)lowered=false;
                if(twin)progress.SetValue(null,tick<41?0u:previous);
                int focus=twin?Math.Min(Math.Clamp((tick-41)*2,0,78),Math.Max(0,78-Math.Max(0,tick-91)*6)):Math.Clamp((tick-23)*2-Math.Max(0,tick-81)*7,0,78);
                Set("Lowered",lowered);Set("Focus",lowered?0:focus);
                if(twin&&(tick==30||tick==90||tick==120)){
                    int radius=(int)Call("Othersea","Range",p);
                    Require(radius==(tick==30?128:tick==90?562:216),$"Lantern radius {radius} px at {tick}");
                }
                clock.SetValue(null,(uint)(240+tick*2+320*shot));
                p.Center=home+new Vector2(x,i==7||twin?0:3);
                if(gates){
                    Set("Lowered",tick<16||tick>=119);Set("Focus",0);
                    x=(int)MathHelper.SmoothStep(-123,-81,Math.Clamp((tick-16)/14f,0,1));
                    p.Center=home+new Vector2(x,i==7?0:3);
                    // Use the real interactions with server-side drops, without
                    // trying to play client sounds in the isolated renderer.
                    if(tick==48||i==7&&tick==90){
                        T.dedServ=true;
                        try{Inspect(p,i==7&&tick==48?1:0);}
                        finally{T.dedServ=false;}
                        Require(i==7&&tick==48?(bool)Call("Othersea","Power",i)&&!Opened(i):Lit(i)&&(i!=7||Opened(i)),
                            $"gate capture {i} at {tick}");
                    }
                }
                if(depth&&i==0)p.Center+=new Vector2(0,(int)(816*MathHelper.SmoothStep(0,1,Math.Clamp((tick-10)/115f,0,1))));
                ModContent.GetInstance<Othersea>().PreUpdatePlayers();
                T.screenPosition=(depth?p.Center:home)-new Vector2(W/2,H/2);
                T.screenPosition.X+=(int)(x*.36f);
                g.SetRenderTarget(target);g.Clear(Color.Black);
                if(twin&&!depth&&i is 2 or 3 or 4)NativeSky(i,tick);
                if(twin&&tick==0)Require((int)Call("OtherseaArt","RegionAt",p.Center)==(i==0?1:i),"correct scenery at "+i);
                Call("OtherseaArt","Paint",batch,Matrix.Identity);
                if(twin&&(tick==0||tick==120)){
                    int picked=(int)TypeOf("OtherseaArt").GetField("currentScene",All).GetValue(null);
                    Log($"Region {i}, scene {picked}, frame {tick}");
                    if(depth)Require(picked==(i==0?(tick==0?1:17):16+i),"depth scene "+picked);
                }
                batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Matrix.Identity);
                Ground(twin,p,sign,gates&&(tick<=16||tick>=30)?0:x,tick,lighting);
                batch.End();g.SetRenderTarget(null);
                target.GetData(pixels);output.Write(pixels);
            }
            Log("Rendered station "+i);
            progress.SetValue(null,previous);
        }
        typeof(Othersea).GetField("Flames",All).SetValue(null,flags);
        typeof(Othersea).GetField("Opened",All).SetValue(null,opened);
        placed.CopyTo(posts,0);
        foreach(var entry in lantern)Set(entry.Key,entry.Value);
        (p.Center,p.direction)=previousPlayer;
        Require(!(bool)TypeOf("OtherseaArt").GetField("failed",All).GetValue(null),"HLSL reveal shader active");
    }
}
