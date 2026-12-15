using System;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using Microsoft.Xna.Framework;
using T=Terraria.Main;

namespace SoundingLab;

// QA: genuinely acquire the chime and use it with the same character, difficulty and pier.
public sealed partial class Probe {
    void BellAgain(Vector2 home,Action<Player> collision){
        int slot=actor.FindItem(ModContent.ItemType<BellHorn>());
        Check(slot>=0,"earned Shell Chime");
        var bell=actor.inventory[slot];
        actor.selectedItem=slot;
        int initial=actor.statLife;
        actor.controlLeft=actor.controlRight=actor.controlDown=actor.controlJump=actor.controlUseItem=false;
        int waited=0;
        for(;waited<4200&&actor.statLife<actor.statLifeMax2;waited++){
            AdvanceClock(8000+waited);T.myPlayer=255;actor.Update(0);
            // Resolve outstanding arrows or hazards rather than clearing them.
            for(int i=0;i<T.maxProjectiles;i++){
                var p=T.projectile[i];if(!p.active)continue;
                T.myPlayer=0;
                try{if(p.hostile)T.netMode=NetmodeID.SinglePlayer;p.Update(i);}
                finally{T.netMode=NetmodeID.Server;}
            }
        }
        Write($"REPRISE inventory slot={slot} item={bell.Name} resting={waited} natural recovery {initial}->{actor.statLife}");
        T.myPlayer=255;
        Check((bool)Ask("TryCall",actor,0),"encore unlock");
        var n=T.npc.First(n=>n.active&&n.ModNPC is TideLord);
        ScoreHook.Reset(n);
        Call(ProgramType("WakeImpacts"),"Replay",true);
        int duration=558,turn=-1,hits=0,released=0,motes=0;
        string stamp=lensPrefix+"-Reprise";
        lensPrefix=stamp;
        try{
            OpenMovie(stamp,60);
            spriteLens=paceFilm=true;
            for(int k=0;k<duration&&n.active&&!actor.dead;k++){
                AdvanceClock(14000+k);ScoreHook.tick=k;
                if(actor.Center.X-home.X<-228)turn=1;
                if(actor.Center.X-home.X>228)turn=-1;
                actor.controlRight=turn>0;actor.controlLeft=turn<0;
                actor.controlJump=k%116<18||k%116>=30&&k%116<46;
                actor.controlUseItem=k%3!=0;
                T.screenPosition=actor.Center-new Vector2(W/2,H/2);
                var delta=n.Center-actor.Center;
                var lead=delta+n.velocity*Math.Clamp(delta.Length()/bell.shootSpeed+4,0f,24f);
                T.mouseX=(int)(lead.X+W/2);T.mouseY=(int)(lead.Y+H/2);
                int hp=actor.statLife;
                T.myPlayer=255;actor.Update(0);
                T.myPlayer=255;n.UpdateNPC(n.whoAmI);
                T.myPlayer=0;
                try{T.netMode=NetmodeID.SinglePlayer;collision(actor);}
                finally{T.netMode=NetmodeID.Server;}
                for(int i=0;i<T.maxProjectiles;i++){
                    var p=T.projectile[i];if(!p.active)continue;
                    T.myPlayer=0;
                    bool shell=p.ModProjectile is Spark&&p.ai[0]==0;
                    if(shell&&p.timeLeft==116)released++;
                    try{if(p.hostile)T.netMode=NetmodeID.SinglePlayer;p.Update(i);}
                    finally{T.netMode=NetmodeID.Server;}
                    if(shell&&p.active&&p.timeLeft>110)Check(p.ModProjectile.CanDamage()==false,"early chime damage");
                }
                bool contact=ScoreHook.hits>hits;
                if(contact||actor.statLife<hp||k%120==0)
                    Write($"PEAL tick={k} hp={actor.statLife} shell={released} boss={n.life} hits={ScoreHook.hits} damage={ScoreHook.damage} contact={contact}");
                hits=ScoreHook.hits;
                clipOnly=!(contact||k is 2 or 4 or 5 or 7 or 17 or 36 or 44 or 77 or 146 or 169 or 192 or 230 or 402);
                ActorTest(n,k);clipOnly=false;
                motes=Math.Max(motes,(int)ProgramType("CustomParticleSystem").GetProperty("Alive",LocalStatic).GetValue(null));
            }
            int overflow=(int)ProgramType("TideFX").GetProperty("Overflow",LocalStatic).GetValue(null);
            Write($"REPRISE result {captured}f normal-speed chime casts={released} hits={hits} damage={ScoreHook.damage} peakMotes={motes} overflow={overflow}");
            Check(released>=5&&hits>=3&&motes>0&&overflow==0&&captured==duration,"reprise rendered all frames");
        }finally{
            FinishMovie();
            Call(ProgramType("WakeImpacts"),"Replay",false);
            clipOnly=paceFilm=spriteLens=false;
        }
    }
}
