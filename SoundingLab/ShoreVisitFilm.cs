using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;

// A second, optional recording. The author actually completes each leaf
// before we reload its site and spawn an independent, unarmed passer-by.
// Neither subject is an art preview: this runs ShoreBook.PostDrawTiles.
public sealed partial class Probe
{
    void ShoreVisitFilm(Vector2 origin,Action clear,Action<int,int,ushort> block,Action<int,int> water)
    {
        Check(T.dedServ&&T.netMode==NetmodeID.Server&&Netplay.Clients?.Any(c=>c?.Socket?.IsConnected()==true)!=true,
            "private visit rig only");
        using var reel=new WildTake(this);
        Check(reel.Enabled&&font!=null&&device!=null&&T.spriteBatch==batch,"visit requires WILD_TAKE and native draw context");
        var archive=ModContent.GetInstance<ShoreBook>();
        byte[] before=JipBytes(archive.NetSend);
        var signature=new TagCompound();archive.SaveWorldData(signature);
        // Workbench, sea and station can share a few tiles on the same
        // small strip. Retain flags but isolate only this particular site.
        var choices=new TagCompound{["read.1"]=signature.GetList<string>("read.1").ToList()};
        var players=T.player.Take(3).ToArray();int me=T.myPlayer;
        var old=actor;bool direct=T.drawToScreen,day=T.dayTime;
        double clock=T.time;
        var games=new byte[4][];
        int made=0,visited=0,crossed=0,draws=0,ownerTicks=0,commands=0,peak=0,stages=0;
        float maxMovement=0;
        var fx=ProgramType("TideFX");
        var fields=typeof(ShoreBook).GetField("sites",LocalStatic)!;
        try{
            T.myPlayer=255;T.drawToScreen=true;
            for(int k=0;k<T.combatText.Length;k++)T.combatText[k]??=new CombatText();
            Terraria.GameContent.FontAssets.CombatText=new[]{Supply(font),Supply(font)};
            for(int i=0;i<20;i++){
                clear();
                for(int x=-39;x<=39;x++)block(x,2,TileID.Stone);
                archive.LoadWorldData(choices);
                Check(ShoreBook.Complete==20&&ShoreBook.Letters==0&&
                      (uint)typeof(ShoreBook).GetProperty("Footprints",LocalStatic)!.GetValue(null)==0,"isolate existing pages only");
                actor=JipPlayer(0,"Author",origin);
                actor.statLife=actor.statLifeMax=actor.statLifeMax2=100;
                var journey=new ShorePilot(this,i,origin,block,water);
                try{journey.Start();}
                catch(Exception ex){throw new Exception($"Visit author #{i+1:00} {journey.Phase} {journey.Report}",ex);}
                ownerTicks+=journey.Ticks;commands+=journey.Actions;
                Check((uint)typeof(ShoreBook).GetProperty("Footprints",LocalStatic)!.GetValue(null)==(1u<<i),"single re-signed site "+(i+1));
                var bytes=JipBytes(archive.NetSend);
                if(i is 12 or 13)games[i-12]=bytes;
                if(i is 5 or 6)games[i-3]=bytes;
                archive.ClearWorld();JipRead(bytes,archive.NetReceive,"rejoin the signed site");
                object row=((Array)fields.GetValue(null))!.GetValue(i)!;
                var pin=(Vector2)row.GetType().GetProperty("A",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)!.GetValue(row);
                made++;actor.active=false;
                // A balcony lets a ground-only visitor pass the three
                // high marks. It is always below the mark, never in it.
                int floor=(int)((origin.Y+21)/16);
                int sky=(int)((pin.Y+17)/16);
                if(i is 14 or 16 or 17 && sky<floor-2){
                    for(int x=-36;x<=36;x++)block(x,sky-floor+2,TileID.Platforms);
                    floor=sky;
                }
                int top=(int)((origin.Y+21)/16);
                var corridor=new Rectangle((int)(origin.X/16)-39,Math.Min(floor,top)-8,79,
                    23+Math.Max(0,top-floor));
                // #16 also passes in daylight. The second approach differs
                // only in the side walked and the natural ambient light.
                int takes=i is 15 or 18?2:1;
                for(int shot=0;shot<takes;shot++){
                    T.dayTime=shot==0;T.time=shot==0?18000:20000;
                    int side=shot==0?1:-1;
                    var start=new Vector2(pin.X-side*230,floor*16-21);
                    actor=JipPlayer(0,"Passer by",start,false);
                    actor.statLife=actor.statLifeMax=actor.statLifeMax2=100;
                    Check(!actor.HasItem(ModContent.ItemType<TideAtlas>()),"visitor needs no atlas");
                    int count=i switch{1 or 9 or 12 or 13=>222,15=>190,_=>163};
                    int entry=151200+i*1200+shot*490;
                    Call(fx,"Reset");reel.Begin("WildVisits",$"home{i+1:00}"+(shot==0?"":"n"));
                    bool back=false,close=false;int seen=0;
                    float nearest=float.MaxValue,travel=0;int at=0;
                    try{
                        for(int f=0;f<count;f++){
                            int k=entry+f;AdvanceClock(k);T.time++;
                            Vector2 a=actor.Center;
                            T.screenPosition=a-new Vector2(W/2,H/2);
                            // No corrections, velocity overrides, item grants
                            // or progress commands are used by the visitor.
                            float along=(a.X-pin.X)*side;
                            if(i is 0 or 4&&along>-52||along>158)back=true;
                            actor.controlLeft=back?side>0:side<0;
                            actor.controlRight=!actor.controlLeft;
                            actor.controlJump=actor.controlUseItem=false;
                            actor.Update(0);
                            // A private server does not dispatch local audio.
                            // Run the very same input decoder once after the
                            // native Player.Update and before the visitor draw.
                            Check((int)Call(typeof(ShoreBook),"StepYard",actor.GetModPlayer<ShoreHand>())==0,
                                "ordinary passage must not ring the instrument");
                            var step=Vector2.Distance(a,actor.Center);
                            maxMovement=Math.Max(maxMovement,step);travel+=step;
                            Check(!actor.dead&&actor.active&&actor.statLife>0&&step<13,"visitor motion "+(i+1)+" t"+f);
                            float range=Vector2.Distance(pin,actor.Center);
                            if(range<nearest){nearest=range;at=f;}
                            if(range<96)close=true;
                            if(VisitDraw(i,actor.Center,pin,corridor,reel,k,archive,ref peak))seen++;
                            draws++;
                        }
                    }finally{reel.End();}
                    Write($"SHORE VISIT {i+1:00}/{shot} {seen}/{count} visible, nearest={nearest:0.0}px @ {at}, walked={travel:0.0}px, no book or HUD.");
                    Check(close&&travel>300&&seen==count,"walk through souvenir "+(i+1));
                    if(side*(actor.Center.X-pin.X)>0)crossed++;
                    actor.active=false;stages++;
                }
                if(i==19)ReadAtBench(archive,reel,pin,corridor,floor);
                visited++;
                Check(bytes.SequenceEqual(JipBytes(archive.NetSend)),"visitor changed the archive");
                T.dayTime=day;T.time=clock;
            }
            Check(visited==20&&made==20&&stages==22,"all visits");
            ArchivePlayers(games,archive,reel,origin,clear,block);
            FirstBench(archive,reel,origin,clear,block,water);
            MatchingDepartures(archive,reel,origin,clear,block,water,games[2],games[3]);
            Write($"SHORE VISIT PASS: {made} physical replays ({ownerTicks} author ticks; {commands} host actions), "+
                  $"{visited} distinct sites, {stages} walks, {draws} no-book Player.Update and PostDrawTiles pairs; "+
                  $"peak step {maxMovement:0.00}px, peak FX {peak}, {crossed} end across from entry; world bytes unchanged.");
        }finally{
            clear();T.myPlayer=me;actor=old;T.drawToScreen=direct;T.time=clock;T.dayTime=day;
            Array.Copy(players,T.player,players.Length);
            JipRead(before,archive.NetReceive,"restore visitor archive");
            Call(fx,"Reset");
        }
    }

    bool VisitDraw(int i,Vector2 observer,Vector2 pin,Rectangle corridor,WildTake reel,int k,ShoreBook archive,ref int peak,Action observed=null)
    {
        int me=T.myPlayer;var eyes=T.screenPosition;var rng=T.rand;bool server=T.dedServ;
        var fx=ProgramType("TideFX");
        int Queue(string n)=>(int)fx.GetProperty(n,LocalStatic)!.GetValue(null);
        try{
            ActorTextures();T.dedServ=false;T.myPlayer=0;T.rand=visualSeed;
            var parameters=new object[]{observer,T.GlobalTimeWrappedHourly,0f};
            int selected=(int)Call(typeof(ShoreBook),"NearSite",parameters);
            float amount=(float)parameters[2];
            T.screenPosition=new Vector2(MathF.Round(observer.X-W*.5f),MathF.Round(observer.Y-H*.5f));
            device.SetRenderTarget(target);device.Clear(new Color(17,34,57));
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
            var tally=new FieldTally();
            try{
                TideWindow.Passage(batch,W,H,T.screenPosition,i,T.GlobalTimeWrappedHourly,1);
                FieldTiles(corridor,tally);
            }finally{batch.End();}
            Check(tally.Missing==0,"site fixture missing "+(i+1));
            archive.PostDrawTiles();
            observed?.Invoke();
            peak=Math.Max(peak,Queue("Count"));
            Call(fx,"Flush",device,Matrix.Identity);
            Check(Queue("Count")==0&&Queue("Overflow")==0,"visiting should not leak a shared batch");
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
            try{DrawTestActor();}finally{batch.End();}
            device.SetRenderTarget(null);
            reel.WorldMark=pin;reel.Add(k,null,null,0);
            return selected==i&&amount>.1f;
        }finally{T.myPlayer=me;T.dedServ=server;T.rand=rng;T.screenPosition=eyes;}
    }
}
