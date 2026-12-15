using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    // A phrase is an invitation, never a damage lane. The real inlay glyph
    // remains a normal pixel-art sprite. All its optical work runs behind NPCs,
    // with a second collision check protecting that distinction under crossfire.
    static readonly Spectrum Invite=Dye(0x092E3E,0x3EE2B2,0xF2FFF2);
    static readonly Spectrum Reply=Dye(0x371C2C,0xFFB94D,0xFFFFDF);
    static void Counterpoint(TideLord lord,Vector2 camera)
    {
        if(!(Main.expertMode||Main.masterMode)||Main.mapFullscreen||Main.gameMenu)return;
        var s=lord.Phrase;
        if(!s.Playing||(uint)s.Player>=Main.maxPlayers||s.Player!=Main.myPlayer||
            Main.player[s.Player] is not {active:true,dead:false,ghost:false} player)return;
        new Question(lord,camera,player.Center-camera).Play();
    }
    readonly struct Question
    {
        readonly TideLord lord;
        readonly Counterphrase s;
        readonly Vector2 screen,player;
        readonly int id,age,seed;
        readonly float open,charge,flow;
        internal Question(TideLord boss,Vector2 camera,Vector2 solo)
        {
            lord=boss;s=boss.Phrase;id=boss.Index;age=s.Age;
            screen=camera;player=solo;
            open=EaseOutExpo(age/12f);
            charge=EaseInCubic(1-(s.Limit(id)-age)/16f);
            flow=age*.033f+id*.137f;
            seed=unchecked(0x60CBE+lord.NPC.whoAmI*434993+s.Player*1277+id*311+
                (int)s.Part*4307+s.Beat*23);
        }
        void Fleck(Vector2 pt,Vector2 dir,Spectrum dye,int slot,int beat,int count=6)
        {
            if((uint)beat>=3)return;
            TideFX.Spray(unchecked(seed+slot*30161),pt,dir,Sigil.Petal,dye,count,2.72f,22,8,s.Gravity*.075f);
        }
        void Anchor(Vector2 point,bool moving)
        {
            var p=point-screen;
            if(!Near(p,125))return;
            bool dim=CounterpointInk.InDanger(lord,point);
            float alpha=dim?.15f:.58f;
            var color=Forecast(moving?Invite:Tint(Invite,Reply,.08f));
            float roll=age*.025f;
            float span=(.75f+.25f*open)*(1-.14f*charge);
            TideFX.Stamp(Sigil.SmokePuff,p,X(71,52),.18f,color,.52f*alpha,flow);
            TideFX.Stamp(Sigil.SlashArc,p,X(67,76)*span,roll,color,alpha,flow,.05f,true);
            TideFX.Stamp(Sigil.SlashArc,p,X(63,72)*span,PI-roll*.79f,Reply,.77f*alpha,-flow,.14f,true);
            if(moving&&!Glass.Quiet){
                Span<Vector2> trail=stackalloc Vector2[14];
                int count=Math.Min(age,trail.Length);
                for(int i=0;i<count;i++)trail[i]=s.FloatAt(id,age-i)-screen;
                if(count>1)TideFX.Trail(trail[..count],14,color,.56f*alpha,flow);
                for(int i=0;i<trail.Length;i++)
                    trail[i]=s.FloatAt(id,Math.Min(s.Limit(id),age+2*i))-screen;
                TideFX.Trail(trail,11,color,.46f*alpha,-flow,.20f);
            }
            // No fireworks on a prompt. Only the hand-off to Land
            // acknowledges that the moving inlay was actually collected.
            if(dim||s.Part!=Fret.Land)return;
            if(age<18)
                TideFX.Stamp(Sigil.TornRing,p,X(71+22*open,46+29*open),-.16f-roll*.8f,
                    color,.42f*alpha,flow,EaseInOutQuint((age-4)/14f),true);
        }
        void Gate(int branch)
        {
            s.Gate(id,branch,age,out var center,out var axis,out var half);
            if(!Near(center-screen,half+97))return;
            bool dim=CounterpointInk.InDanger(lord,center);
            var n=N(axis);
            float angle=axis.ToRotation();
            for(int side=-1;side<=1;side+=2){
                var root=center-screen+n*(side*half);
                float alpha=dim?.13f:.58f;
                float breath=(1-.34f*charge)*open;
                var heel=root-axis*(26+42*breath)+n*(side*9);
                var hook=root-axis*11+n*(side*(18+5*Sin(age*.12f+side)));
                var edge=root+axis*(14+19*breath);
                TideFX.Stamp(Sigil.SmokePuff,root,X(64,39),angle,Invite,alpha*.53f,flow);
                Plume(root,hook,heel+n*(side*19),heel,22,Invite,alpha,flow);
                Plume(root+n*(side*6),edge+n*(side*6),edge,edge-n*(side*13),
                    14,Reply,.81f*alpha,-flow);
                TideFX.Stamp(Sigil.SlashArc,hook,X(41,37+7*breath),angle+side*(1.1f+.13f*Sin(flow)),
                    Invite,.68f*alpha,flow,.15f,true,side<0);
                if(!dim&&s.Part==Fret.Bend)
                    Fleck(root,-axis*1.37f,Invite,branch*5+side,age-1,3);
            }
        }
        void Write()
        {
            var home=s.Origin-screen;
            if(id==12)Anchor(s.Origin,false);
            else{
                TideFX.Stamp(Sigil.SmokePuff,home,X(50,34),.14f,Invite,.52f,flow);
                TideFX.Stamp(Sigil.Crest,home,X(47,30),-.04f,Invite,.61f,flow);
            }
            var delta=player-home;
            if(Glass.Quiet||delta.LengthSquared()<20*20)return;
            var n=N(delta.SafeNormalize(Vector2.UnitX));
            Plume(home,home+delta*.25f+n*14,home+delta*.61f-n*11,player,17,
                Invite,.64f,flow,.12f+.25f*charge);
            // Merely drawing a question must not look like a confirmed answer.
        }
        void Chord(Vector2 direction,int wait,bool singing)
        {
            bool rest=direction==Vector2.Zero;
            var d=rest?X(0,-s.Gravity):direction;
            var n=N(d);
            var p=player+d*(65+.38f*Unit(wait/34f)*34);
            float inhale=singing?EaseInCubic(1-wait/34f):charge;
            float hit=singing?EaseOutExpo(-wait/12f):0;
            int stage=singing?-wait:1000;
            var dye=singing&&wait<=0?Reply:Forecast(singing&&wait<=15?Reply:Invite);
            float alpha=CounterpointInk.InDanger(lord,p+screen)?.31f:.88f;
            float scale=(.85f+.15f*open);
            TideFX.Stamp(Sigil.SmokePuff,p,X(57,43),d.ToRotation(),dye,.49f*alpha,flow);
            for(int side=-1;side<=1;side+=2){
                float radius=(25-7*inhale+11*hit)*scale;
                var start=p+n*(side*radius);
                var elbow=start-d*(11+11*inhale);
                var turn=p-(rest?-d:d)*(17+11*hit);
                Plume(start,elbow,turn+n*side*8,turn,14,dye,alpha*.82f,side*flow,.07f);
                if(alpha<.44f)continue;
                if(singing&&wait is 2 or 1)Notice(start,2-wait,Reply,18,.49f,d.ToRotation());
                Peak(start,stage,dye,29,.79f,2);
                Fleck(start,d*2.44f+n*(.9f*side),dye,19+side,stage);
            }
            if((uint)stage<16)
                TideFX.Stamp(Sigil.TornRing,p,X(51+24*hit,33+18*hit),d.ToRotation()+.31f*hit,
                    dye,.7f*alpha,flow,EaseInOutQuint(stage/16f),true);
        }
        void Return()
        {
            var up=X(0,-s.Gravity);
            var mark=s.Origin-screen+up*(47+39*EaseOutExpo(age/47f));
            float e=EaseOutExpo(age/14f),burn=EaseInOutQuint((age-10)/28f);
            TideFX.Stamp(Sigil.SmokePuff,mark,X(58,44),0,Reply,.55f,flow,burn);
            for(int side=-1;side<=1;side+=2){
                var lip=mark+X(side*18,0);
                var tip=mark+X(side*(33+24*e),0)+up*(14+17*e);
                Plume(lip,lip-up*19,tip-up*17,tip,27,Invite,.81f,flow,burn);
                TideFX.Stamp(Sigil.Feather,lip+X(side*11,0),X(28,31+16*e),side*.26f,
                    Reply,.79f,-flow,burn,false,side<0);
                Fleck(lip,up*2.26f+X(side*2.21f,0),side<0?Invite:Reply,27+side,age-1,9);
            }
            Peak(mark,age-1,Reply,54,.92f);
            TideFX.Stamp(Sigil.TornRing,mark,X(49+39*e,37+25*e),flow*.32f,
                Reply,.74f,-flow,burn,true);
        }
        internal void Play()
        {
            switch(s.Part)
            {
                case Fret.Catch:Anchor(s.FloatAt(id,age),true);break;
                case Fret.Land:Anchor(s.Landing(id),false);break;
                case Fret.Gate:case Fret.Bend:Gate(1);if(s.Fork(id))Gate(-1);break;
                case Fret.Write:Write();break;
                case Fret.Mirror when id==12:Anchor(s.Axis,false);break;
                case Fret.Mirror:case Fret.Reprise:Chord(s.Answer(id),0,false);break;
                case Fret.Sing:Chord(s.Note(id,s.Beat),s.Downbeat(id)-age,true);break;
                case Fret.Won:Return();break;
            }
        }
    }
}

