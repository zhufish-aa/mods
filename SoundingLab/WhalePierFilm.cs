using System;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Aftertides;
using TA=Terraria.GameContent.TextureAssets;
using T=Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // Disposable observer on the existing, single-player-in-a-server control
    // fixture. It never selects a target, changes a position, spawns an attack
    // or runs another AI tick. The uncut frame index is the control trace tick.
    // Static study light, #14 test sky, private platform, no sound or fake UI.
    sealed class WhalePierFilm : IDisposable
    {
        readonly Probe p;
        readonly NPC subject;
        readonly Player actor;
        readonly string name;
        readonly Type ink=ProgramType("TideFX"),sea=ProgramType("TidalRenderer");
        readonly Type flecks=ProgramType("SurgeFragments");
        readonly int hat,coat,boot;
        readonly ReLogic.Content.Asset<Texture2D> oldHat,oldCoat,oldBoot;
        int peak,after;
        int Queued(string key)=>(int)ink.GetProperty(key,LocalStatic).GetValue(null);

        internal WhalePierFilm(Probe p,NPC n,string stamp)
        {
            this.p=p;subject=n;actor=p.actor;name=stamp;
            Check(T.dedServ && T.netMode==2 && T.myPlayer==255 && p.device!=null && p.font!=null &&
                T.spriteBatch==p.batch && p.encoder==null,"one isolated FNA recording");
            Check(actor.GetModPlayer<SaltKnots>().Pattern>=0,"whale film requires ravel kit 3");
            hat=actor.armor[0].headSlot;coat=actor.armor[1].bodySlot;boot=actor.armor[2].legSlot;
            Check(hat>0 && coat>0 && boot>0,"whale film equipment");
            oldHat=TA.ArmorHead[hat];oldCoat=TA.ArmorBodyComposite[coat];oldBoot=TA.ArmorLeg[boot];
            try
            {
                TA.ArmorHead[hat]=Supply(p.maps["Ravel/"+actor.armor[0].ModItem.Name+"_Head"]);
                TA.ArmorBodyComposite[coat]=Supply(p.maps["Ravel/WhaleMantle_Body"]);
                TA.ArmorLeg[boot]=Supply(p.maps["Ravel/WhaleSoles_Legs"]);
                Call(flecks,"Replay",true);Call(ink,"Reset");
                p.OpenMovie(name,60);
            }
            catch{Dispose();throw;}
        }

        internal void Observe(int tick)
        {
            Check(tick==p.captured && (uint)tick==T.GameUpdateCount,"missed or duplicated native tick");
            var eye=T.screenPosition;int viewer=T.myPlayer;
            var rng=T.rand;bool dedicated=T.dedServ;
            var d=p.device;var b=p.batch;
            int hp=actor.statLife,boss=subject.life;
            Vector2 at=actor.Center,body=subject.Center;
            try
            {
                T.rand=p.visualSeed;T.myPlayer=0;
                T.screenPosition=new Vector2((int)(at.X-W/2),(int)(at.Y-H/2));
                p.ActorTextures();
                d.SetRenderTarget(p.target);
                d.Clear(new Color(14,23,41));
                b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                try
                {
                    TideWindow.Paint(b,W,H,T.screenPosition,13,1,tick/60f,1,0);
                    p.PaintPrivatePier();
                }
                finally{b.End();}
                ModContent.GetInstance<WhalebinderWorld>().PostDrawTiles();
                Call(sea,"Back",d,Matrix.Identity,T.screenPosition);
                b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                try
                {
                    if(subject.active)subject.ModNPC.PreDraw(b,T.screenPosition,Color.White);
                    foreach(var q in T.ActiveProjectiles)
                    {
                        var color=Color.White;
                        p.NativeShot(q,ref color);
                    }
                }
                finally{b.End();}
                Call(flecks,"Impacts",T.screenPosition);
                peak=Math.Max(peak,Queued("Count"));
                Call(ink,"Flush",d,Matrix.Identity);
                Check(Queued("Count")==0 && Queued("Overflow")==0,"whale film render queue");
                // Only layer evaluation needs the local portrait condition.
                // No AI or sound is executed while the server flag is down.
                b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                try{T.dedServ=false;p.DrawTestActor();}
                finally{T.dedServ=dedicated;b.End();}
            }
            finally
            {
                T.dedServ=dedicated;T.myPlayer=viewer;T.rand=rng;T.screenPosition=eye;
                d.SetRenderTarget(null);
            }
            Check(actor.Center==at && actor.statLife==hp && subject.Center==body && subject.life==boss,
                "observer moved a combatant");
            p.Frame();
        }
        // Outcome, drop checks and both ledgers are already sealed. Keep
        // the native, non-looped death effect and the returning pets visible
        // after the killing frame, using actual updates with all keys up.
        internal void Coda(int combatTicks)
        {
            Check(combatTicks==p.captured && WhaleManifest.Active==null && !subject.active &&
                  subject.life<=0 && actor.active && !actor.dead,"native tail must follow an actual kill");
            bool wasL=T.mouseLeft,wasR=T.mouseRight;
            try
            {
                for(int j=0;j<60;j++)
                {
                    int k=combatTicks+j;
                    p.AdvanceClock(k);ScoreHook.tick=k;
                    T.mouseLeft=T.mouseRight=false;
                    actor.controlLeft=actor.controlRight=actor.controlUp=actor.controlDown=false;
                    actor.controlJump=actor.controlUseItem=actor.controlUseTile=false;
                    T.myPlayer=255;actor.Update(0);
                    for(int i=0;i<T.maxProjectiles;i++)
                    {
                        var q=T.projectile[i];
                        if(!q.active)continue;
                        T.myPlayer=0;q.Update(i);
                    }
                    T.myPlayer=255;Observe(k);after++;
                }
            }
            finally{T.myPlayer=255;T.mouseLeft=wasL;T.mouseRight=wasR;}
        }
        public void Dispose()
        {
            try{p.FinishMovie();}
            finally
            {
                TA.ArmorHead[hat]=oldHat;TA.ArmorBodyComposite[coat]=oldCoat;TA.ArmorLeg[boot]=oldBoot;
                Call(flecks,"Replay",false);Call(ink,"Reset");
                p.Write($"WHALE-SEA FILM {name}.mp4 ticks={p.captured-after} coda={after} frames={p.captured} fps=60 peak={peak} FNA=true audio=false human=false");
            }
        }
    }
}
