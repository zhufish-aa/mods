using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

// Run only from the server's sealed, synthetic Driftglass worlds. Nothing here
// is included with the released mod. Repeated and failed taps are intentional.
public sealed partial class Probe
{
    void CheckCloudbank()
    {
        Check(T.netMode == NetmodeID.Server && T.worldName.StartsWith("Driftglass",StringComparison.Ordinal)
            && actor != null && actor.active && !actor.dead && !actor.ghost, "cloudbank: fixture only");
        int[] routes = { 9,6,10,16,18 };
        int[] kits = { ModContent.ItemType<SailKit>(),ModContent.ItemType<MillKit>(),ModContent.ItemType<WellKit>(),
            ModContent.ItemType<SextantKit>(),ModContent.ItemType<ScalesKit>() };
        int[] machines = kits.Select(t => new Item(t).createTile).ToArray();
        foreach (int t in kits.Append(ModContent.ItemType<RisingRill>()).Append(ModContent.ItemType<WeatherBoard>())
            .Append(ModContent.ItemType<ClimbingKoi>())) {
            Check(T.recipe.Take(Recipe.numRecipes).Any(r => r.createItem.type == t),"river kit recipe "+t);
        }
        Check(machines.Distinct().Count()==5,"river types");
        foreach (int type in machines) {
            var data = TileObjectData.GetTileData(type,0);
            Check(data != null && data.Width==9 && data.Height==10 && data.Origin.X==4 && data.Origin.Y==9, "pier anchor "+type);
        }
        var sys = ModContent.GetInstance<Cloudbank>();
        var initial = new TagCompound();
        sys.SaveWorldData(initial);
        var oldHome = Cloudbank.Natural;
        bool oldMode = T.hardMode, fresh = oldHome != default;
        var pos = actor.position; var speed = actor.velocity;
        var up = actor.controlUp; var down = actor.controlDown;
        var fall = actor.noFallDmg; var start = actor.fallStart;
        var journey = actor.GetModPlayer<RainJourney>();
        bool[] prior = T.item.Select(q => q.active).ToArray();
        int rain = ModContent.ItemType<RainSpar>(), day = ModContent.ItemType<SunScale>(), night = ModContent.ItemType<MoonScale>();
        Point rebuilt = default;
        int Amount(int item) => T.item.Where((q,i)=>!prior[i] && q.active && q.type==item).Sum(q=>q.stack);
        Vector2 Stand(Point p) => new Vector2(p.X*16+8,p.Y*16-21);
        void WaitTap() { for(int n=0;n<9;n++) journey.PostUpdate(); }
        bool Tap(Point p) {
            actor.Center = Stand(p);
            WaitTap();
            return Cloudbank.Visit(actor,p.X,p.Y-2);
        }
        bool Empty(int x,int y) {
            for (int i=x-26;i<=x+4*48+26;i++)
                for (int j=y-24;j<=y+5;j++) {
                    var t=T.tile[i,j];
                    if (t.HasTile||t.WallType!=0||t.LiquidAmount!=0||t.HasActuator||t.IsActuated||t.RedWire||
                        t.BlueWire||t.GreenWire||t.YellowWire||t.TileColor!=0||t.WallColor!=0||
                        t.IsTileInvisible||t.IsWallInvisible||t.IsTileFullbright||t.IsWallFullbright) return false;
                }
            return true;
        }
        void RoundTrip() {
            var tag = new TagCompound(); sys.SaveWorldData(tag);
            var expected = Enumerable.Range(0,5).Select(Cloudbank.Berth).ToArray();
            bool inbound = Cloudbank.Returned, outbound = Cloudbank.Restored;
            sys.ClearWorld(); Check(Cloudbank.Anchor==default && Cloudbank.Natural==default,"river clear");
            sys.LoadWorldData(tag);
            Check(expected.SequenceEqual(Enumerable.Range(0,5).Select(Cloudbank.Berth)) && Cloudbank.Natural==oldHome,
                "river world tag round trip");
            using var stream = new MemoryStream();
            using (var w = new BinaryWriter(stream,System.Text.Encoding.UTF8,true)) sys.NetSend(w);
            Check(stream.Length==25,"river net field count");
            sys.ClearWorld(); stream.Position=0;
            using (var r = new BinaryReader(stream,System.Text.Encoding.UTF8,true)) sys.NetReceive(r);
            Check(expected.SequenceEqual(Enumerable.Range(0,5).Select(Cloudbank.Berth)) &&
                Cloudbank.Natural==oldHome && Cloudbank.Returned==inbound && Cloudbank.Restored==outbound,
                "river world data round trip");
        }
        try {
            journey.OnEnterWorld();
            actor.velocity=Vector2.Zero;
            if (fresh) {
                int vein=0,brass=0,wall=0,flow=0,boards=0,wet=0;
                Point test=default;
                int rill=ModContent.WallType<UpflowWall>(), panel=ModContent.WallType<GalleryWall>();
                int ore=ModContent.TileType<RainSparVein>(), brick=ModContent.TileType<CopperSill>(), book=ModContent.TileType<RainLedger>();
                for (int i=oldHome.X;i<oldHome.X+320;i++) for(int j=oldHome.Y;j<oldHome.Y+116;j++) {
                    var t=T.tile[i,j];
                    if (t.WallType==rill) { flow++; if(!t.HasTile && test==default)test=new Point(i,j); }
                    if (t.WallType==panel) wall++;
                    if (t.LiquidAmount>0) wet++;
                    if (!t.HasTile) continue;
                    if(t.TileType==ore) vein++; if(t.TileType==brick) brass++; if(t.TileType==book) boards++;
                }
                Write($"Hanging River site {oldHome} 320x116: ore={vein} masonry={brass} gallery={wall} current={flow} boards={boards} water={wet}.");
                Check(vein>=250&&brass>=1400&&wall>5000&&flow>=1700&&boards==10&&wet>=240,"river survey");
                actor.Center = test.ToVector2()*16+new Vector2(8); actor.controlUp=true; actor.controlDown=false;
                journey.PreUpdateMovement(); Check(actor.velocity.Y<0 && actor.noFallDmg, "upcurrent lift");
                actor.velocity=Vector2.Zero;actor.controlUp=false;
            }
            else if(Cloudbank.Anchor==default) {
                Check(Enumerable.Range(0,5).All(k=>Cloudbank.Berth(k)==default),"blank save has no phantom port");
                int x=135,y=76;
                while(x<T.maxTilesX-320 && !Empty(x,y)) x+=37;
                Check(x<T.maxTilesX-320,"synthetic river shelf");
                rebuilt=new Point(x,y);
                sys.LoadWorldData(new TagCompound());
                Check(Empty(x,y) && Cloudbank.Natural==default,"load never paints a legacy world");
                for(int k=0;k<5;k++) {
                    var d = new Point(x+k*48,y);
                    for(int z=-21;z<=21;z++) T.tile[d.X+z,d.Y].ResetToType(TileID.Stone);
                    WorldGen.PlaceObject(d.X,d.Y-1,machines[k],true);
                    Check(Cloudbank.Intact(d,k,true),"manual pier "+k);
                    Check(Tap(d) && Cloudbank.Berth(k)==d,"manual link "+k);
                }
                Write("Hanging River: legacy tag unchanged, five player-built stations registered in isolated empty sky.");
            }
            for(int k=0;k<5;k++) {
                Point d=Cloudbank.Berth(k);
                Check(d!=default && Cloudbank.Intact(d,k,true), "pier placement "+k);
                Check(Cloudbank.Destination(routes[k],out var stand) && stand==Stand(d), "pier route "+routes[k]);
                for(int i=d.X-20;i<=d.X+20;i++) {
                    var t=T.tile[i,d.Y];
                    Check(t.HasUnactuatedTile && T.tileSolid[t.TileType] && !T.tileSolidTop[t.TileType],"pier support "+k);
                    for(int j=d.Y-18;j<d.Y;j++) {
                        var z=T.tile[i,j];
                        Check(z.LiquidAmount==0 && (!z.HasUnactuatedTile || !T.tileSolid[z.TileType]),"pier clearance "+k+" "+i+","+j);
                    }
                }
                if(fresh && device!=null) RiverCanvas(k, false);
            }
            Check(!Cloudbank.Destination(-1,out _)&&!Cloudbank.Destination(3,out _),"unbound route");
            RoundTrip();
            Point west=Cloudbank.Anchor,east=Cloudbank.Berth(4);
            T.hardMode=false;
            Check(!Tap(west) && journey.Dock<0,"hardmode lock");
            T.hardMode=true;
            actor.Center=Stand(east);WaitTap();
            Check(!Cloudbank.Visit(actor,west.X,west.Y-2),"stale coordinate");
            Check(!Cloudbank.Visit(actor,-10,-10),"bounds guard");
            if(!Cloudbank.Restored)Check(!Tap(east) && journey.Dock<0,"premature return");
            Check(Tap(west)&&journey.Dock==1,"first depart");
            Check(!Tap(east)&&journey.Dock==1,"no terminal skip");
            Check(Tap(west)&&journey.Dock==-1,"abort at original port");
            var block=T.tile[west.X,west.Y-1];
            try { block.IsActuated=true; Check(!Cloudbank.Destination(9,out _),"inactive terminal"); }
            finally { block.IsActuated=false; }
            for(int dir=0;dir<2;dir++) {
                bool home=dir==1;
                Check(Tap(home ? east : west) && journey.Dock==(home ? 3:1),"launch "+dir);
                for(int step=1;step<=3;step++) {
                    int k=home ? 4-step : step;
                    Point target=Cloudbank.Berth(k);
                    Check(journey.Dock==k,"sequence "+k);
                    int ticks=0;
                    while(journey.Dock==k && ++ticks<=850) {
                        if (k==1) {
                            int sign=Math.Abs(journey.Pressure-journey.Setpoint)>5 ? Math.Sign(journey.Setpoint-journey.Pressure) : 0;
                            actor.Center=Stand(target)+new Vector2(sign*106,0);
                        } else {
                            if (ticks<=16) actor.Center=Stand(target)+new Vector2(-266,0);
                            else actor.Center=Cloudbank.Mark(k,journey.Part,home,journey.Time%168+1);
                        }
                        journey.PostUpdate();
                        if(fresh && device!=null && ticks==8) RiverCanvas(k,true);
                    }
                    Check(journey.Dock==k+(home?-1:1),"river trial "+k+" ticks "+ticks);
                }
                Check(Tap(home ? west:east) && journey.Dock<0,"delivery "+dir);
                Check(Amount(day)==1&&Amount(night)==dir&&Amount(rain)==(home?20:8),"renewable drops "+dir);
                Check(!Cloudbank.Visit(actor,(home?west:east).X,(home?west:east).Y-2),"no double grant");
                RoundTrip();
            }
            Check(Cloudbank.Restored&&Cloudbank.Returned,"outward and return persisted");
            Write($"Hanging River: 5 x 41-wide 18-high decks, authority, link, chart, lift, both synthetic journeys, drops and persistence PASS; natural={fresh}.");
        }
        finally {
            T.hardMode=oldMode;
            actor.position=pos;actor.velocity=speed;actor.controlUp=up;actor.controlDown=down;
            actor.noFallDmg=fall;actor.fallStart=start;
            journey.OnEnterWorld();
            for(int i=0;i<T.item.Length;i++)
                if(!prior[i] && T.item[i].active && (T.item[i].type==rain||T.item[i].type==day||T.item[i].type==night))
                    T.item[i].active=false;
            if(rebuilt!=default) for(int k=0;k<5;k++){
                int a=rebuilt.X+k*48;
                for(int dx=-21;dx<=21;dx++)T.tile[a+dx,rebuilt.Y].ClearEverything();
                for(int dx=-4;dx<=4;dx++)for(int dy=-10;dy<0;dy++)T.tile[a+dx,rebuilt.Y+dy].ClearEverything();
            }
            sys.LoadWorldData(initial);
        }
    }

// FNA drawing smoke test with real wall PreDraw, per-tile crops, and the
    // local event renderer. The sky is a flat test background, not gameplay.
    void RiverCanvas(int dock, bool trial)
    {
        int oldPlayer=T.myPlayer, oldW=T.screenWidth,oldH=T.screenHeight;
        var oldScreen=T.screenPosition; bool direct=T.drawToScreen;
        if(dock==0&&!trial) {
            Lighting.Initialize();
            Lighting.Mode=Terraria.Graphics.Light.LightMode.Color;
            typeof(Lighting).GetField("_activeEngine",BindingFlags.Static|BindingFlags.NonPublic)!
                .SetValue(null,new StudyLight());
        }
        try {
            T.myPlayer=0; T.screenWidth=W; T.screenHeight=H; T.drawToScreen=true;
            Point d=Cloudbank.Berth(dock);
            T.screenPosition = d.ToVector2()*16 + new Vector2(8,-118) - new Vector2(W/2,H/2);
            device.SetRenderTarget(target);device.Clear(new Color(79,131,166));
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
            int tileCount=0, wallCount=0;
            for(int pass=0;pass<2;pass++)
                for(int j=d.Y-31;j<=d.Y+16;j++) for(int i=d.X-41;i<=d.X+41;i++) {
                    var t=T.tile[i,j];
                    if(pass==0) {
                        if(t.WallType==ModContent.WallType<UpflowWall>()) {
                            Check(!ModContent.GetInstance<UpflowWall>().PreDraw(i,j,batch),"rill crop");
                            wallCount++;
                        } else if(t.WallType==ModContent.WallType<GalleryWall>()) {
                            Check(!ModContent.GetInstance<GalleryWall>().PreDraw(i,j,batch),"gallery crop");
                            wallCount++;
                        }
                        continue;
                    }
                    if(!t.HasTile)continue;
                    var m=TileLoader.GetTile(t.TileType);
                    if(m is not (RiverStone or RiverMachine or RainLedger))continue;
                    short x=t.TileFrameX,y=t.TileFrameY;
                    int w=16,h=16,dy=0;
                    m.SetDrawPositions(i,j,ref w,ref dy,ref h,ref x,ref y);
                    if(m is RiverMachine r) {
                        y+=(short)(180*((dock+2)%8));
                        if(r.Dock==dock)tileCount++;
                    }
                    var map=maps[m.Texture["Aftertides/Assets/".Length..]];
                    var src=new Rectangle(x,y,w,h);
                    Check(src.X>=0&&src.Y>=0&&src.Right<=map.Width&&src.Bottom<=map.Height,"river art "+m.Name+" "+src);
                    batch.Draw(map,new Vector2(i*16,j*16+dy)-T.screenPosition,src,Color.White);
                }
            Check(tileCount==90&&wallCount>100,"river canvas "+dock+" frames "+tileCount+" walls "+wallCount);
            if(trial)typeof(Cloudbank).GetMethod("Paint",BindingFlags.Static|BindingFlags.NonPublic)!
                .Invoke(null,new object[]{batch,T.screenPosition,actor.GetModPlayer<RainJourney>()});
            var ride=actor.GetModPlayer<RainJourney>();
            // Use the shipped UI entry point after real movement, not an
            // independently reconstructed caption on a synthetic screenshot.
            if(trial&&font!=null)
            {
                bool server=T.dedServ,menu=T.gameMenu,inv=T.playerInventory,mapOpen=T.mapFullscreen;
                int local=T.myPlayer;
                try
                {
                    T.dedServ=false;T.gameMenu=false;T.playerInventory=false;
                    T.mapFullscreen=false;T.myPlayer=actor.whoAmI;
                    Check(ride.Dock==dock,"river HUD must match active pier");
                    ModContent.GetInstance<Cloudbank>().PostDrawInterface(batch);
                }
                finally
                {
                    T.dedServ=server;T.gameMenu=menu;T.playerInventory=inv;
                    T.mapFullscreen=mapOpen;T.myPlayer=local;
                }
            }
            Save("Cloudbank_"+dock+(trial?ride.Returning?"_rain":"_trial":""));
        } finally {
            T.myPlayer=oldPlayer;T.screenWidth=oldW;T.screenHeight=oldH;T.drawToScreen=direct;T.screenPosition=oldScreen;
        }
    }
}
