using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    // Backdrop is queued from the renderer's PostDrawTiles slot. Perform is
    // the ordinary NPC PreDraw; both use the very same actor, pose and camera.
    internal static void Backdrop(TideLord lord,Vector2 camera)
    {
        if (lord.HasStorm) return;
        var npc=lord.NPC;
        if(npc==null||!npc.active||npc.IsABestiaryIconDummy||npc.Opacity<.015f)return;
        if(lord.Index==14){if(!lord.RubyCourtGone)lord.RubyCourtBackdrop(camera);return;}
        if(lord.Index==15){if(!lord.NoctilucaGone)lord.NoctilucaBackdrop(camera);return;}
        if(lord.Index==16){if(!lord.MeridianGone)lord.MeridianBackdrop(camera);return;}
        if(lord.Index==17){lord.OssuaryBackdrop(camera);return;}
        if(lord.Index==19){if(!lord.MiraneGone)lord.MiraneBackdrop(camera);return;}
        if(lord.Index==18){if(!lord.SyzygyGone)lord.SyzygyBackdrop(camera);return;}
        var rig=new Rig(lord,camera,Ink.Art("Boss/"+Atlas.Data[lord.Index].Key).Width);
        if(rig.away)return;
        Counterpoint(lord,camera);
        if(lord.Index is 3 or 6 or 8 or 9 or 10 or 11 or 13 or 14 or 16 or 19)
            foreach(var projectile in Main.ActiveProjectiles)
                if(projectile.ModProjectile is Echo echo&&(int)projectile.ai[0]==npc.whoAmI)
                    echo.Backdrop(camera);
        if(lord.NewChamber)lord.ChamberInk(camera,false);
        rig.Rear();
    }
    internal static void Perform(TideLord lord,SpriteBatch batch,Texture2D tex,Rectangle src,SpriteEffects fx,
        Vector2 camera,Color drawColor)
    {
        if(lord.Index==14){lord.RubyCourtFigure(batch,tex,src,fx,camera,drawColor);return;}
        if(lord.Index==15){lord.NoctilucaFigure(batch,tex,src,fx,camera,drawColor);return;}
        if(lord.Index==16){lord.MeridianFigure(batch,tex,src,fx,camera,drawColor);return;}
        if(lord.Index==19){lord.MiraneFigure(batch,tex,src,fx,camera,drawColor);return;}
        if(lord.Index==18){lord.SyzygyFigure(batch,tex,src,fx,camera,drawColor);return;}
        var rig=new Rig(lord,camera,tex.Width);
        var pin=rig.p;var origin=src.Size()*.5f;
        var cant=rig.tilt;lord.Shoes(ref tex,ref src,ref origin,ref pin,ref cant);
        batch.Draw(tex,pin,src,SurgeFragments.Pigment(drawColor,lord.NPC.whoAmI,lord.Index)*rig.o,cant,origin,rig.pose*rig.size,fx,0);
        if(!rig.away){rig.Front();if(lord.NewChamber)lord.ChamberInk(camera,true);}
    }

    readonly partial struct Rig
    {
        internal readonly float size,o,tilt;
        internal readonly Vector2 p,pose;
        internal readonly bool away;
        readonly NPC actor;
        readonly Accent cue;
        readonly int id,t,phase,epoch;
        readonly bool dash,quiet;
        readonly Vector2 mark,camera;
        readonly float r,face,cycle,beat,wind,load,kick,power,shift,open,ash;
        readonly Spectrum c;
        internal Rig(TideLord lord,Vector2 screen,int width)
        {
            var info=lord.SprayCue;
            actor=lord.NPC;id=lord.Index;t=info.tick;phase=info.phase;dash=info.rush;
            camera=screen;p=actor.Center-screen;mark=info.mark-screen;
            away=info.away;quiet=Glass.Quiet;
            o=actor.Opacity;face=actor.spriteDirection==1?-1:1;
            c=Voices[id];cue=new Accent(id,t,phase,info.note,id is >=10 and <=12?lord.CanticleRest:lord.Call?.Rest??-1);
            epoch=cue.Age;open=cue.Unfold;ash=cue.Dissolve;
            shift=t<0?Sin(PI*Unit(1+t/(phase==0?80f:60f))):0;
            load=cue.Load;kick=cue.Push;power=Max(shift,cue.Force);
            float cel=(float)actor.frameCounter;
            cycle=id==18?Floor(cel)*Tau/20:cel*Tau/16;
            beat=t*.052f;
            wind=(float)(Main.GameUpdateCount%4096)*.032f;
            size=actor.scale*(id switch{0=>1.41f,1=>1.56f,2=>1.65f,4=>1.79f,9=>1.88f,19=>1.96f,_=>1.70f});
            r=width*size*.42f;
            float crouch=(id==18?.014f:id==13?.026f:id is 2 or 3 or 8 or 9 or 10 or 15 or 19?.097f:.069f)*load;
            float swell=(id==18?.013f:id==13?.025f:id is 0 or 4 or 6 or 11?.085f:.059f)*kick;
            if(t<0){
                crouch+=shift*(id is 0 or 1 or 4 or 6 or 14 or 15 or 19?.124f:.069f);
                swell+=Sin(PI*Unit((t+23)/23f))*.075f;
            }else if(lord.Bill.Declared){
                float squeeze=EaseInCubic(1-lord.Bill.ToBeat/(float)lord.Bill.Hold);
                crouch+=.056f*squeeze*(1-EaseOutExpo(-lord.Bill.ToBeat/8f));
                swell+=.037f*Sin(PI*Unit(-lord.Bill.ToBeat/14f));
            }
            float rush=dash?.052f:0;
            tilt=actor.rotation+(id is 3 or 10 or 13 or 16 or 18?0:(id%2==0?1:-1)*(.059f*load-.064f*kick));
            if(id==18)tilt+=Fract(cel)*Tau/20;
            pose=away?Vector2.One:X(1-crouch+swell+rush,1+crouch*.44f-swell*.35f-rush*.67f);
            if(id==0)FitBell(actor,lord.OnTheRoad,size,face,ref p,ref pose,ref tilt);
        }
        Vector2 Local(float x,float y)=>X(x*face*pose.X,y*pose.Y).RotatedBy(tilt);
        Vector2 A(float x,float y)=>p+Local(x,y)*r;
        Vector2 Rad(float a,float radius)=>A(radius*Cos(a),radius*Sin(a));
        float Dir(float a)=>tilt+(face>0?a:PI-a);
        int Key(int slot,int age)=>unchecked(0x62000000+actor.whoAmI*21073+id*79229+phase*13627+slot*44279+(t-age)*821);
        void Scatter(int slot,Vector2 at,Vector2 outflow,Sigil style,Spectrum dye,
            int number,float speed,int life,float scale,float gravity,int age=int.MinValue)
        {
            if(age==int.MinValue)age=epoch;
            if((uint)age>=3||o<.13f)return;
            TideFX.Spray(Key(slot,age),at,outflow,style,dye,number,speed,life,scale,gravity);
        }
        void Shed(int slot,Vector2 at,Vector2 outflow,Sigil style,Spectrum dye,
            int number,float speed,int life,float scale,float gravity,int interval=14)
        {
            if(quiet||o<.25f)return;
            int a=Mod(t+slot*19,interval);
            if(a<3)Scatter(slot,at,outflow,style,dye,number,speed,life,scale,gravity,a);
        }
        void Finger(Vector2 pt,Spectrum dye,float angle,float span,float weight=1)
        {
            Flare(pt,angle,span*(.51f+.57f*power),dye,o*(.18f+.64f*power)*weight,beat);
            Peak(pt,epoch,dye,span,o*weight,2);
        }
        void Breath(Vector2 at,Spectrum s,float depth,float sweep,float angle,float opacity=.64f)
        {
            if(epoch>=26)return;
            float w=(.28f+.86f*open)*depth;
            float h=(.13f+.78f*open)*sweep;
            TideFX.Stamp(Sigil.TornRing,at,X(w,h),angle+open*.31f,s,
                opacity*o*(1-.63f*ash)*Room(at),beat*1.13f,ash,true);
        }
        void Drift()
        {
            // Actual positions provide the primary wake; the former silhouette
            // remains empty. Bent sheets of displaced fluid cling to the flanks.
            float speed=actor.velocity.Length();
            if(speed<4.3f||t<0)return;
            var forward=actor.velocity.SafeNormalize(Vector2.UnitX);
            var side=N(forward);float push=dash?1:.34f*Unit(speed/17);
            Span<Vector2> path=stackalloc Vector2[10];
            int m=Travel(actor,actor.oldPos,camera,path,9);
            if(m<2)return;
            Span<Vector2> travel=stackalloc Vector2[10];
            for(int k=-1;k<=1;k+=2){
                var dye=id==18&&k>0?Cold:c;
                for(int i=0;i<m;i++){
                    float f=i/(m-1f);
                    var tangent=(path[Math.Max(0,i-1)]-path[Math.Min(m-1,i+1)]).SafeNormalize(forward);
                    travel[i]=path[i]+N(tangent)*(k*r*(.43f+.45f*f+.09f*Sin(beat+k*2+.85f*i)));
                }
                TideFX.Trail(travel[..m],r*(dash?.47f:.26f),dye,push*o*.79f,beat+k*.19f);
                if(!dash)continue;
                var root=p+side*k*(r*.47f);
                Shed(120+k,root,-forward*(speed*.19f)+side*(k*2.5f),Grain(id),dye,6,4.3f,19,10,.073f,7);
            }
            // The gale kite has two registered, independently folding
            // pinions in place of a generic frontal slash.
            if(!dash||id is 2 or 4)return;
            var crest=p+forward*r*.39f;
            float heading=forward.ToRotation();
            TideFX.Stamp(Sigil.SlashArc,crest,X(r*1.53f,r*1.90f),heading-.54f,c,o*.81f,wind,.05f,true);
            if(id!=18)return;
            Rill(crest,heading+.26f,-1.47f,r*.61f,r*.96f,1,r*.18f,Cold,.91f*o,-beat);
        }
        internal void Rear()
        {
            // The last forecast can span the player's view even when its NPC
            // is no longer inside the engine's foreground draw rectangle.
            HoldBreath();
            if(id==0&&t>=0)Water(false);
            if(!Near(p,r*3.8f)||o<.02f)return;
            Curtain();StrikeCue();Drift();
            Show(false);
        }
        // Echo.Tell has already expired on the update *before* Rush:
        // first Age=1 when it appears; timeLeft=0 on Age=clock. Preserve
        // that final frame from the same read-only, locked mark. Never add a
        // projectile or change contact damage to make the visuals line up.
        void HoldBreath()
        {
            if(t<0||actor.ModNPC is not TideLord lord||lord.NewChamber)return;
            if(id is >=5 and <=9){HighPass(lord);return;}
            if(dash)return;
            if(id is 0 or 2){Opening(lord);return;}
            if(id==4){HeatMap(lord);return;}
            bool last=id switch{
                // The high-water dance owns its entire warning, not just the final frame.
                12=>t%713 is >=315 and <567&&(t%713-315)%126==63,
                14=>t%840 is >=366 and <622&&(t%840-366)%128==71,
                18=>t%800>=570&&(t%800-570)%115==61,
                _=>false
            };
            if(!last)return;
            foreach(var shot in Main.ActiveProjectiles)
                if(shot.ModProjectile is Echo&&(int)shot.ai[0]==actor.whoAmI&&
                    (EchoMode)(int)shot.ai[1]==EchoMode.Tell)return;
            int clock=32;
            Keel(Main.spriteBatch,p,lord.CastLine,id,lord.Keel,clock,clock,lord.ForecastLength);
        }
        internal void Front()
        {
            if(id==0&&t>=0)Water(true);
            if(!Near(p,r*2.6f)||o<.02f)return;
            Show(true);
            SurgeFragments.Wounds(actor.whoAmI,id,camera);
        }
        void Show(bool front)
        {
            // Phase travel already has its own Shift. Negative clocks must
            // not wrap around to a live attack at the end of a movement.
            if(t<0&&id!=19||actor.ModNPC is TideLord {NewChamber:true})return;
            if(!front&&id<=4)SeaBook();
            switch(id){
                case 0:Bell(front);break;
                case 1:Lamp(front);break;
                case 2:Kite(front);break;
                case 3:Porcelain(front);break;
                case 4:Furnace(front);break;
                case 5:Stag(front);break;
                case 6:Capstan(front);break;
                case 7:Mangrove(front);break;
                case 8:Eclipse(front);break;
                case 9:KeelCity(front);break;
                case 10:Cistern(front);break;
                case 11:Censer(front);break;
                case 12:Sandglass(front);break;
                case 13:Organ(front);break;
                case 14:Court(front);break;
                case 15:Calyx(front);break;
                case 16:Sextant(front);break;
                case 18:Fishes(front);break;
            }
        }
    }
}

