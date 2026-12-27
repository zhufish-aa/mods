using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using static Terraria.ModLoader.ModContent;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    // Same native assets, wall, frame and NPC hooks in a fixed 1:1 inspection
    // view. The standalone renderer has no vanilla lighting or liquid passes.
    // Only their coverage, rope, generic chests and the surrounding base rock
    // are approximations here. No overrides are present in the shipping mod.
    void Room(Point origin,bool ship,int frame)
    {
        int x0=origin.X-30,y0=origin.Y-17;
        var ordinary=maps["Soundings/"+(ship?"MarlBed":"FluteBed")];
        var white=maps["FX/Pixel"];
        if(frame==0) {
            // Run the vanilla light engine against the room's actual tiles.
            for(int i=0;i<10;i++)Lighting.LightTiles(x0,x0+60,y0,y0+34);
            Log("Lighting "+origin+" "+Lighting.GetColor(origin.X,origin.Y));
        }
        if(!ship) batch.Draw(white,new Rectangle(0,0,W,H),new Color(13,20,41));
        IEnumerable<(int x,int y,Vector2 pos)> Cells() {
            for(int i=x0;i<=x0+60;i++)
            for(int j=y0;j<=y0+34;j++)yield return(i,j,new Vector2(i*16,j*16)-T.screenPosition);
        }
        foreach(var (x,y,pos) in Cells()){
            var t=T.tile[x,y];
            var cell=WallLoader.GetWall(t.WallType);
            if(cell is not (CabinLining or SeaVeil))continue;
            if(cell.PreDraw(x,y,batch))
                batch.Draw(white,new Rectangle((int)pos.X,(int)pos.Y,16,16),new Color(16,28,43));
        }
        foreach(var (x,y,pos) in Cells()) {
            Tile t=T.tile[x,y];
            if(WallLoader.GetWall(t.WallType) is CabinLining cell)cell.PostDraw(x,y,batch);
            if(!t.HasTile)continue;
            if(t.TileType==TileID.Rope) {
                batch.Draw(maps["Cloudbank/Lacing"],pos+new Vector2(2,0),new Rectangle(0,16*(y%2),12,16),Color.White);
                continue;
            }
            if(t.TileType==TileID.Containers) {
                if(t.TileFrameX%36==0&&t.TileFrameY==0)
                    batch.Draw(maps["Harbour/LockCrate"],new Rectangle((int)pos.X,(int)pos.Y+2,32,30),Color.White);
                continue;
            }
            var piece=TileLoader.GetTile(t.TileType);
            if(piece is LivingBank && !piece.PreDraw(x,y,batch)){
                piece.PostDraw(x,y,batch);
                continue;
            }
            bool local=piece is SurveyRelic or SalvagedTile or Rungs or BreathingSeam or CoralSprig or LivingBank;
            int width=16,height=16,offset=0;
            short u=t.TileFrameX,v=t.TileFrameY;
            Texture2D art;
            if(local){
                piece.SetDrawPositions(x,y,ref width,ref offset,ref height,ref u,ref v);
                art=maps[piece.Texture["Aftertides/Assets/".Length..]];
            } else {
                if(!T.tileSolid[t.TileType])continue;
                art=ordinary;
                u=(short)((x&7)*18);v=(short)((y&3)*18);
            }
            Color tone=piece is SurveyRelic?Color.White:local?
                (ship?new Color(253,234,206):new Color(216,226,252)):
                (ship?new Color(146,114,92):new Color(61,75,100));
            if(t.TileType==TileType<GeodeRock>())tone=new Color(150,181,214);
            if(local)tone=Lighting.GetColor(x,y);
            if(piece is CoralSprig) {
                var draw=new Terraria.DataStructures.TileDrawInfo {tileLight=tone};
                piece.DrawEffects(x,y,batch,ref draw);
                tone=draw.tileLight;
            }
            batch.Draw(art,pos+new Vector2(0,offset),new Rectangle(u,v,width,height),tone);
        }
        foreach(var (x,y,pos) in Cells()){
            var t=T.tile[x,y];
            if(t.HasTile && TileLoader.GetTile(t.TileType) is SurveyRelic survey)survey.PostDraw(x,y,batch);
            if(t.LiquidAmount==0||t.HasTile)continue;
            int water=(t.LiquidAmount*16+254)/255;
            bool lagoon=WallLoader.GetWall(t.WallType) is SeaVeil;
            var col=ship?new Color(20,76,110):lagoon?new Color(5,35,46):new Color(24,85,154);
            batch.Draw(white,new Rectangle((int)pos.X,(int)pos.Y+16-water,16,water),col*(lagoon?.21f:.38f));
            if(T.tile[x,y-1].LiquidAmount==0&& !WorldGen.SolidTile(x,y-1))
                batch.Draw(white,new Rectangle((int)pos.X,(int)pos.Y+16-water,16,1),new Color(118,208,251)*.85f);
        }
        Avatar();
        DrawActors(frame);
    }
    void DrawActors(int tick)
    {
        foreach(var n in T.ActiveNPCs) {
            if(n.ModNPC is not (FleetFoe or SeaWarden or DriftParcel))continue;
            n.ModNPC.FindFrame(HeightOf(n,maps["Harbour/"+n.ModNPC.Name]));
            n.ModNPC.PreDraw(batch,T.screenPosition,Color.White);
        }
        if(planes==null)Projectiles();
    }
    void Still(string key)
    {
        using var stream=File.Create(FxRoot+key+".png");
        if(planes!=null)target.SetData(pixels);
        target.SaveAsPng(stream,W,H);
    }
    partial void Views()
    {
        ClearActors();
        T.drawToScreen=true;
        T.mapEnabled=false;
        TimeLogger.Initialize();
        Lighting.Initialize();
        T.tileColor=new Color(223,218,198);
        displayPlatform=false;
        if(Environment.GetEnvironmentVariable("HARBOUR_REEL")=="response"){Responses(true);return;}
        if(Environment.GetEnvironmentVariable("HARBOUR_REEL")=="crew"){Boarding();return;}
        if(Environment.GetEnvironmentVariable("HARBOUR_REEL")=="dodge"){Footwork();Counterfire(true);return;}
        if(Environment.GetEnvironmentVariable("HARBOUR_REEL")=="concert"){Concert();return;}
        var place=AtSurface;
        Set("Season",Key("Watch","Calm"));
        foreach(bool ship in new[]{true,false}){
            PrepareTarget();
            var key=ship?"wreck":"salt";
            var loc=Site(ship?"Cabin":"Salt");
            Check(loc!=default,"missing "+key);
            var centre=ship?new Point(loc.X+22,loc.Y+1):new Point(loc.X-15,loc.Y+7);
            T.screenPosition=centre.ToWorldCoordinates(0,0)-new Vector2(W/2,H/2);
            sailor.Center=loc.ToWorldCoordinates(ship?94:-24,ship?11:27);
            sailor.direction=ship?-1:1;
            View(0,0,()=>Room(centre,ship,0),false);Still(key);
            if(ship)Invoke("Open",sailor,SiteKey("Cabin"));
            else WorldGen.KillTile(loc.X+2,loc.Y+1);
            Check(Guard()!=null,"no guard "+key);
            for(int f=0;f<172;f++){
                AdvanceCast();
                if(f is 0 or 49 or 78 or 94 or 111 or 147) {
                    View(f,0,()=>Room(centre,ship,f),false);Still(key+"-"+f);
                }
            }
            ClearActors();
        }
        displayPlatform=true;
        sailor.Center=place;
        sailor.direction=1;
        T.screenPosition=place-new Vector2(332,338);
        foreach(var i in new[]{0,1,2}) {
            Set("Season",Key("Watch",new[]{"Fog","Rain","Lights"}[i]));
            Set("Wave",i==2?3:1);Set("Points",8);
            Set("Remaining",13680);T.dayTime=i!=2;
            View(0,i,()=>Avatar());
            Still("weather-"+i);
        }
    }
    partial void Concert();
    void AdvanceCast(bool moving=false)
    {
        Tick();
        if (moving) {
            int old=T.myPlayer;
            try {
                // Remote controls keep Player.Update independent of the
                // studio's mouse and keyboard. Gravity, momentum, jump
                // height and solid tiles still belong to Terraria.
                T.myPlayer=255;
                sailor.Update(sailor.whoAmI);
            }
            finally { T.myPlayer=old; }
        }
        foreach(var n in T.ActiveNPCs) {
            if(n.ModNPC is not (SeaWarden or FleetFoe)) continue;
            n.ModNPC.AI();
            if(!n.noGravity)n.velocity.Y=Math.Min(10,n.velocity.Y+.3f);
            if(!n.noTileCollide)n.velocity=Collision.TileCollision(n.position,n.velocity,n.width,n.height);
            n.position+=n.velocity;
        }
        // Terraria only resolves hostile projectile damage on a local
        // player. Work inside the same engine for immunity and contact.
        // The stationary subject does not advance its movement controller.
        int mode=T.netMode;
        try {
            T.netMode=NetmodeID.SinglePlayer;
            if (!moving) {
                Immunity.Invoke(sailor,null);
                sailor.velocity=Vector2.Zero;
            }
            int bodily=Touch();
            if(bodily>0)RecordHurt(bodily,2);
            foreach(var q in T.ActiveProjectiles) if(q.ModProjectile is HarbourShot or StrikeLane) {
                int life=sailor.statLife;
                q.Update(q.whoAmI);
                if(life>sailor.statLife) {
                    if(!q.active)AtHit(q.Hitbox,3);
                    RecordHurt(life-sailor.statLife,3);
                }
            }
        } finally { T.netMode=mode; }
    }
}
