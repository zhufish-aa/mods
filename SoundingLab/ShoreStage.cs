using System;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;

// Isolated negative test. Only run inside ShoreChecks with its FNA
// render target; no NPC is spawned through the game, no AI is stepped,
// no user world is loaded and the original empty slot is always restored.
public sealed partial class Probe
{
    void EnterScene(int type,Action<NPC> check)
    {
        Check(T.dedServ&&T.netMode==NetmodeID.Server&&!T.gameMenu&&
            Netplay.Clients?.Any(c=>c?.Socket?.IsConnected()==true)!=true,"stage rig only");
        int index=Array.FindIndex(T.npc,n=>n!=null&&!n.active);
        Check(index>=0&&index<T.maxNPCs&&!(bool)Ask("Busy"),"empty stage");
        var former=T.npc[index];
        try{
            var lead=new NPC();
            lead.SetDefaults(type);lead.whoAmI=index;lead.target=0;
            lead.Center=actor.Center+new Vector2(139,-51);
            if(lead.ModNPC is TideLord)lead.ai[0]=-37;
            Check(lead.boss,"a real boss type is required");
            T.npc[index]=lead;lead.active=true;
            Check((bool)Ask("Busy"),"overture recognition");
            check(lead);
        }finally{T.npc[index]=former;}
    }

    void ShoreCurtain(Vector2 origin,byte[] letter,ShoreBook book)
    {
        var backup=T.player[0];var old=actor;int me=T.myPlayer;
        var server=T.dedServ;var mode=T.netMode;var eyes=T.screenPosition;
        var sound=T.soundVolume;
        const BindingFlags inst=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        object G(object o,string f)=>o.GetType().GetField(f,inst)?.GetValue(o)??o.GetType().GetProperty(f,inst)!.GetValue(o);
        var fx=ProgramType("TideFX");var bits=ProgramType("CustomParticleSystem");
        int N(Type t,string name)=>(int)t.GetProperty(name,LocalStatic)!.GetValue(null);
        int Count()=>N(fx,"Count");
        int Live()=>N(bits,"Alive");
        var stamp=Enum.Parse(ProgramType("Sigil"),"Foam");
        var who=Enum.Parse(ProgramType("Fauna"),"Dart");
        var coat=Enum.Parse(ProgramType("Backwash"),"Keeper");
        var light=ModContent.GetInstance<EstuaryLight>();
        var wake=ModContent.GetInstance<Breakwater>();
        var dye=Call(typeof(EstuaryLight),"Palette",who);
        var world=JipBytes(book.NetSend);
        void ResetScene(){
            Call(fx,"Reset");Call(typeof(EstuaryLight),"Reset");Call(typeof(Breakwater),"Clear");
        }
        void Hits(){
            Call(typeof(EstuaryLight),"Hit",actor.Center,Vector2.UnitY,who,12,1f);
            Call(typeof(Breakwater),"Hurt",actor,coat,actor.Center+new Vector2(10,-6),
                 new Player.HurtInfo{Damage=13,HitDirection=-1},0);
        }
        void Emit(bool local,int key,int n){
            Call(local?bits:fx,local?"Ambient":"Spray",key,new Vector2(304,218),
                 new Vector2(-1.4f,-.3f),stamp,dye,n,3f,22,7f,.04f);
        }
        void Flush(){
            var blend=device.BlendState;var stencil=device.DepthStencilState;var raster=device.RasterizerState;
            Call(fx,"Flush",device,Matrix.Identity);
            Check(Count()==0&&N(fx,"Overflow")==0&&device.BlendState==blend&&
                device.DepthStencilState==stencil&&device.RasterizerState==raster,"stage flush");
        }
        try{
            Check(letter?.Length==56,"real last signed receipt");
            actor=JipPlayer(0,"Archive",origin);var h=actor.GetModPlayer<ShoreHand>();
            Check(ShoreBook.Request(actor,13,0),"receive a page before the overture");
            h.PostUpdate();
            var record=G(h,"Record");int time=(int)G(record,"Age");
            Check(time>0&&h.Page==13,"working clock");
            T.screenPosition=origin-new Vector2(W/2,H/2);
            T.myPlayer=0;T.soundVolume=0;
            device.SetRenderTarget(target);device.Clear(new Color(16,27,46));
            T.dedServ=false;
            ResetScene();
            Emit(false,1,3);int ordinary=Live();
            Check(ordinary>0,"control sparks");
            Emit(true,2,7);int mix=Live();
            Check(mix>ordinary,"ambient sparks");
            Hits();wake.PostDrawTiles();int encounter=Count();light.PostDrawTiles();
            Check(Count()>encounter&&encounter>0,"both impact queues on an empty stage");
            Flush();int total=Live();
            Check(total>=mix,"front pass preserves both channels outside the entrance");
            T.dedServ=true;
            EnterScene(ModContent.NPCType<Bellback>(),lead=>{
                Check(lead.ai[0]<0&&lead.ModNPC is TideLord,"negative entrance");
                h.PostUpdate();
                Check(h.Page==13&&(bool)G(record,"Paused")&&(int)G(record,"Age")==time,"host pause");
                T.dedServ=false;
                wake.PostDrawTiles();light.PostDrawTiles();book.PostDrawTiles();
                Check(Count()==0,"no waiting scene may cover an entrance");
                Hits();Emit(false,3,3);int fresh=Live()-total;
                Flush();
                Check(fresh==ordinary&&Live()==ordinary+fresh,"only earlier and new ordinary particles remain");
                Emit(false,4,3);Emit(true,5,7);
                Flush();
                Check(Live()==ordinary*3,"retired bit slots can be assigned to new front sparks");
                T.dedServ=true;
            });
            h.PostUpdate();
            Check(h.Page==13&&!(bool)G(record,"Paused")&&(int)G(record,"Age")==time+1,"host resumes once");
            T.dedServ=false;wake.PostDrawTiles();light.PostDrawTiles();
            Check(Count()==0,"no old or late wounds on release");
            book.PostDrawTiles();Flush();
            T.dedServ=true;
            EnterScene(NPCID.KingSlime,lead=>{
                T.netMode=NetmodeID.MultiplayerClient;T.dedServ=false;
                h.PostUpdate();
                Check((int)G(record,"Age")==time+1,"do not predict the next call before a pause packet arrives");
                JipSend(255,112,letter);
                int reply=(int)Call(ProgramType("ShoreWalk"),"Ending",(int)G(record,"Bits"));
                Check(h.Page<0&&ShoreBook.Pinned(19)&&(int)G(h,"LastLetter")==reply&&ShoreBook.Signed(reply),
                      "late letter and bookmark committed");
                Check(!(bool)G(h,"Finished")&&(int)G(h,"SplashTime")==0&&(int)G(h,"WakeCount")==0,
                      "no late burst");
                book.PostDrawTiles();
                Check(Count()==0,"letter must stay offstage");
                Flush();
                T.netMode=mode;T.dedServ=true;
            });
            Check(world.SequenceEqual(JipBytes(book.NetSend)),"overture altered archive");
            Write($"SHORE STAGE PASS: Bellback -37t, native boss, clock {time} -> {time} -> {time+1}, "+
                $"late real reply kept; hits retired, motes {total} + {ordinary} -> {ordinary*2}, reused slots -> {ordinary*3}; no world change.");
        }finally{
            device.SetRenderTarget(null);ResetScene();T.player[0]=backup;actor=old;
            T.soundVolume=sound;T.dedServ=server;T.netMode=mode;T.myPlayer=me;T.screenPosition=eyes;
        }
    }
}
