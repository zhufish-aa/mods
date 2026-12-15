using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using static System.MathF;
using static Aftertides.VFXEasing;
using static Aftertides.WhalePaint;
using Beat=Aftertides.WhaleCable.Beat;

namespace Aftertides;

public sealed partial class Whalebinder
{
    int lastCall=-1;
    uint paintStamp=uint.MaxValue,paintTick=uint.MaxValue;
    Vector2 paintedFrom;

    void Cue()
    {
        if(Rope.Move==Beat.Bite && Rope.Age==51 && !Main.dedServ)
            SoundEngine.PlaySound(WhaleVoices.Draw with {Pitch=.21f},Rope.Head);
        if(!SurgeFragments.Observe || Rope.Age>3)return;
        int signature=(Rope.Sequence<<5)+(int)Rope.Move;
        if(lastCall==signature)return;
        lastCall=signature;
        Vector2 here=Rope.Reverse?Rope.Tip:Rope.Head;
        SoundStyle? sound=null;
        switch(Rope.Move)
        {
            case Beat.Reach when Rope.Duration>=48:
            case Beat.SetStage:
                sound=WhaleVoices.Settle;break;
            case Beat.Hoist:
                sound=WhaleVoices.Hoist with {Pitch=Rope.Phase==2?.25f:0};
                here=Rope.Sight;break;
            case Beat.Hush:
                sound=WhaleVoices.Hush;here=Rope.Sight;break;
            case Beat.Declare:
                sound=WhaleVoices.Open;
                WhaleMarks.Add(here,Rope.Turn,WhaleMarks.Cause.Bite,NPC.whoAmI);
                WhaleMarks.Add(Rope.Tip,-Rope.Tangent(WhaleCable.Links),WhaleMarks.Cause.Breach,NPC.whoAmI,3);
                here=Rope.Sight;break;
            case Beat.Breach:
                sound=WhaleVoices.Wake;
                WhaleMarks.Add(here,Rope.Turn,WhaleMarks.Cause.Breach,NPC.whoAmI);break;
            case Beat.BiteSign:case Beat.LoopSign:
                sound=WhaleVoices.Draw;break;
            case Beat.TailSign:
                sound=WhaleVoices.Turn;break;
            case Beat.Bite:case Beat.Wind:case Beat.Return:
                sound=WhaleVoices.Strike;
                WhaleMarks.Add(here,Rope.Turn,WhaleMarks.Cause.Bite,NPC.whoAmI);break;
            case Beat.Hitch:
                sound=WhaleVoices.Draw with {Pitch=.25f};
                break;
            case Beat.Haul:
                sound=WhaleVoices.Strike with {Pitch=-.25f};
                here=Rope.Pin[WhaleCable.Links/2];
                WhaleMarks.Add(here,Rope.Forward,WhaleMarks.Cause.Sweep,NPC.whoAmI);break;
            case Beat.Broken:
                sound=Rope.Duet?WhaleVoices.Answer:WhaleVoices.Deep;
                here=Rope.Release;
                if(!Main.dedServ)SoundEngine.PlaySound(WhaleVoices.Knot,here);
                WhaleMarks.Add(here,Rope.Tangent(Rope.Gap),WhaleMarks.Cause.Snap,NPC.whoAmI);break;
            case Beat.Freed:
                here=Rope.Release;
                sound=Rope.Duet?WhaleVoices.Answer:WhaleVoices.Near;
                var fin=WhaleCable.Across(Rope.Forward)*Rope.Side;
                WhaleMarks.Add(here+fin*64,Rope.Forward,WhaleMarks.Cause.Breach,NPC.whoAmI);
                WhaleMarks.Add(here-fin*64,Rope.Forward,WhaleMarks.Cause.Breach,NPC.whoAmI,3);
                break;
        }
        if(!Main.dedServ && sound.HasValue)SoundEngine.PlaySound(sound.Value,here);
    }

    public override bool PreDraw(SpriteBatch batch,Vector2 camera,Color tint)
    {
        if(NPC.IsABestiaryIconDummy)
        {
            // Use part of the same neck, not a second unrelated icon model.
            float s=NPC.scale*.82f;
            Vector2 p=NPC.Center-camera;
            float t=Main.GlobalTimeWrappedHourly;
            var neck=Ink.Art("Whalebinder/Mantle");
            var face=Ink.Art("Whalebinder/Head");
            var flag=NPC.spriteDirection==1?SpriteEffects.None:SpriteEffects.FlipHorizontally;
            float d=flag==SpriteEffects.None?1:-1;
            batch.Draw(neck,p-new Vector2(d*48,-8)*s,null,Color.White,
                .09f*Sin(t*2),neck.Size()*.5f,s*.9f,flag,0);
            batch.Draw(face,p+new Vector2(d*13,2*Sin(t*2))*s,null,Color.White,
                .036f*Sin(t*2+.4f),face.Size()*.5f,s,flag,0);
            return false;
        }
        PaintOnce(batch,camera);return false;
    }
    internal void PaintOnce(SpriteBatch batch,Vector2 camera)
    {
        if(!Rope.Ready || !NPC.active)return;
        if(paintStamp==WhalebinderWorld.Pass && paintTick==Main.GameUpdateCount && paintedFrom==camera)return;
        paintStamp=WhalebinderWorld.Pass;paintTick=Main.GameUpdateCount;paintedFrom=camera;
        // All links are submitted tail-to-head in one NPC pass. This also
        // works when a forward link is offscreen or an NPC slot was recycled.
        WhaleScene.Curtain(Rope,camera);
        DrawParts(batch,camera);
        Foretell(Rope,camera);
        Waterline(Rope,camera);
        if(Rope.Tie!=0)Knot(Rope,camera,Rope.Tension/(float)BreakAt);
        WhaleScene.Score(Rope,camera);
        if(Rope.Move is Beat.Freed or Beat.Broken)WhaleSong.Submit(Rope,camera);
        WhaleMarks.Submit(camera);
    }

    static void Sprite(SpriteBatch batch,string name,Vector2 point,float angle,Vector2 pivot,
        Vector2 scale,bool flip,Color tint)
    {
        var map=Ink.Art(name);
        if(flip)pivot.Y=1-pivot.Y;
        batch.Draw(map,point,null,tint,angle,pivot*map.Size(),scale,
            flip?SpriteEffects.FlipVertically:SpriteEffects.None,0);
    }
    float Growth(int j)
    {
        if(Rope.Move==Beat.Breach)return EaseOutExpo((Rope.Age-j)/31f);
        if(Rope.Move==Beat.Leave)return 1-EaseInOutQuint((Rope.Age+j*.64f)/72);
        return 1;
    }
    void DrawParts(SpriteBatch b,Vector2 cam)
    {
        float t=Rope.Frame*.061f;
        bool flip=Rope.Invert;
        float inverse=flip?-1:1;
        int end=WhaleCable.Links;
        float turn=Rope.Reverse?EaseInOutQuint((Rope.UnitAge-.53f)*2.15f):0;
        for(int layer=end;layer>=0;layer--)
        {
            // Show the whole engraved clasp over both neighbouring scales.
            if(layer==0 && Rope.Tie==0 || layer!=0 && layer==Rope.Tie)continue;
            int j=layer==0?Rope.Tie:layer;
            var point=Rope.Pin[j]-cam;
            if(!TideFX.InRange(point,142))continue;
            float rise=Growth(j);
            if(rise<.008f)continue;
            float u=j/(float)end;
            bool lost=Rope.Severed(j),hot=Rope.Dangerous(j),weak=Rope.Lit(j);
            var axis=Rope.Tangent(j);
            float angle=axis.ToRotation();
            float swell=Sin(t*1.1f-u*11.4f),furl=Sin(t*.83f-u*5.3f);
            float width=(1.09f-.34f*u*u+.037f*swell);
            float high=(1.20f-.38f*u*u+.063f*furl);
            float bright=hot?.98f:Rope.Exposed?.53f:.68f;
            if(weak)bright=1;
            if(Rope.Move==Beat.Broken)
            {
                if(lost)
                {
                    // Re-thread from the two loose ends inward, while touch
                    // and incoming hits on these pins are still disabled.
                    float sew=Unit((Rope.Age-65+Abs(j-Rope.Gap)*2)/10f);
                    if(sew<.001f)continue;
                    rise*=EaseInOutQuint(sew);
                }
                float close=Min(Abs(j-Rope.Gap),8);
                float p=EaseOutBack(Rope.Age*.12f)*Unit((8-close)*.25f);
                angle+=.26f*p*Sin(t*2.87f+j*.92f);
            }
            // The shoulder and split tail are hinged at the actual neck and
            // caudal pin. Their membranes fold separately from the scales.
            if(j==end)
            {
                var flag=Rope.Reverse?1-turn:1;
                Sprite(b,"Whalebinder/Fin",point,angle+.12f*inverse*furl,
                    new(.84f,.49f),new((.91f+.06f*swell)*rise,(.78f+furl*.097f)*rise),
                    flip,new Color(225,249,255)*(rise*flag));
                if(turn>.002f)
                {
                    float toward=Rope.Prow.ToRotation();
                    float swung=angle+PI;
                    float draw=swung+MathHelper.WrapAngle(toward-swung)*turn;
                    Face(b,point,draw,!flip,turn,true,1);
                }
                continue;
            }
            if(j==1 || j==2)
            {
                // Ordinary scales still bridge the hinge under the swept fins.
                Sprite(b,"Whalebinder/Scale",point,angle,new(.49f,.60f),
                    new(width*rise,high*rise),flip,Color.White*(rise*bright));
                if(j==1)
                {
                    float open=(Rope.IsTell?.82f+.32f*EaseInCubic(Rope.UnitAge):1);
                    float hinge=angle+.051f*Sin(t*1.26f)*inverse;
                    Sprite(b,"Whalebinder/Mantle",point-axis*13,hinge,new(.60f,.486f),
                        new((1.03f+.04f*swell)*rise,(1.03f+.088f*furl)*rise*open),flip,Color.White*(rise*(1-turn)));
                }
                continue;
            }
            if(j==end-1 && turn>.02f)
                Sprite(b,"Whalebinder/Mantle",point+axis*4,angle+PI,new(.6f,.49f),
                    new(.98f,.86f+.14f*turn),!flip,Color.White*turn);
            bool broad=j%7==4 || j%7==5;
            var tex=weak?"Whalebinder/Pearl":broad?"Whalebinder/Girdle":"Whalebinder/Scale";
            var pivot=weak?new Vector2(.499f,.563f):new Vector2(.489f,broad?.59f:.607f);
            float thread=1-.09f*Unit((44-Rope.Step)/10);
            Vector2 size=weak?new(1.19f,1.34f):new(width*thread,high);
            var tint=hot?Color.Lerp(new Color(255,231,216),WhalePaint.Ember.Body,.24f):new Color(210,241,255);
            if(weak)tint=Color.White;
            // Pigment darkens a non-hazardous strand without hiding it.
            tint=Color.Lerp(new Color(34,72,105),tint,bright);
            Sprite(b,tex,point,angle,pivot,size*rise,flip,tint*rise);
        }

        float angleHead=Rope.Tangent(0).ToRotation();
        if(Rope.IsTell && !Rope.Reverse)
        {
            angleHead=Rope.Prow.ToRotation();
        }
        else if(Rope.Move is Beat.Hush or Beat.Declare)
        {
            float look=Rope.Move==Beat.Hush?EaseInOutQuint(Rope.UnitAge):1-EaseInOutQuint((Rope.UnitAge-.67f)/.33f);
            angleHead+=MathHelper.WrapAngle(Rope.Turn.ToRotation()-angleHead)*look;
        }
        else if(Rope.Exposed)
        {
            float look=EaseInOutQuint(Rope.Age/22f)*(1-EaseInOutQuint((Rope.Age-55)/20f));
            angleHead+=MathHelper.WrapAngle(Rope.Turn.ToRotation()-angleHead)*look;
        }
        else if(Rope.Move is Beat.Bite or Beat.Wind or Beat.Return)
            angleHead=Rope.Turn.ToRotation();
        float openJaw=Rope.IsTell && !Rope.Reverse?EaseInCubic(Unit(Rope.UnitAge*1.52f)):
            Rope.Move==Beat.Bite?Max(1-EaseInOutQuint(Rope.Age/62f),EaseInOutQuint((Rope.Age-42)/24f)):
            Rope.Move is Beat.Return or Beat.Wind?1-EaseInOutQuint(Rope.UnitAge):
            Rope.Move==Beat.Hush?EaseInCubic(Rope.UnitAge):Rope.Move==Beat.Declare?1-EaseInCubic(Rope.UnitAge):
            Rope.Exposed?1-EaseInCubic((Rope.Age-(Rope.Duet?59:48))/16f):0;
        var jaw=Rope.Head-cam;
        float born=Growth(0);
        if(born>.001f)Face(b,jaw,angleHead,flip,born*(1-turn),openJaw>.49f,openJaw);
        if(turn>.002f)
            Sprite(b,"Whalebinder/Fin",jaw,angleHead+PI,new(.84f,.49f),new(.88f,.79f),!flip,Color.White*turn);
    }
    void Face(SpriteBatch batch,Vector2 p,float a,bool flip,float alpha,bool roar,float inhale)
    {
        if(!TideFX.InRange(p,158) || alpha<=.002f)return;
        float t=Rope.Frame*.058f;
        var axis=WhaleCable.Heading(a);
        var y=WhaleCable.Across(axis)*(flip?-1:1);
        float bend=(flip?-1:1)*.018f*Sin(t*1.96f);
        var size=new Vector2(.97f-.033f*inhale,1+.035f*inhale+.019f*Sin(t*1.37f));
        size*=1.12f;
        var card=roar?"Whalebinder/Roar":"Whalebinder/Head";
        var pivot=roar?new Vector2(.702f,.47f):new Vector2(.696f,.506f);
        Sprite(batch,card,p,a+bend,pivot,size,flip,Color.White*alpha);
        Vector2 eye=p+axis*(roar?8:13)-y*(roar?12:9);
        float load=.42f+.19f*(.5f+.5f*Sin(t*1.81f))+.22f*inhale;
        TideFX.Stamp(Sigil.SharpSpark,eye,new(23+9*inhale,10),a-.08f,Gold,load*alpha,t*.48f);
        if(Rope.Exposed)
        {
            var throat=p+axis*9+y*6;
            float shine=alpha*(.82f+.16f*Sin(t*4));
            TideFX.Stamp(Sigil.SoftGlow,throat,new(127,88),a,Gold,shine);
            TideFX.Stamp(Sigil.SharpSpark,throat,new(65,39),a,Gold,shine);
            for(int hand=-1;hand<=1;hand+=2)
            {
                float curl=hand*(.76f+.1f*Sin(t*3));
                var rim=throat+y*(hand*26)-axis*9;
                TideFX.Infuse(Sigil.WhaleSleeve,rim,new(48,26),a+curl,
                    Gold,shine,Rope.Frame,flipX:hand<0,motion:Current.Vein);
            }
        }
        if(Rope.Move==Beat.Bite && Rope.Age is >= 49 and < 86)
        {
            float charge=EaseOutExpo((Rope.Age-49)/23f);
            var maw=p+axis*27;
            TideFX.Stamp(Sigil.SoftGlow,maw,new(104,85),a,Ember,charge);
            if(!Glass.Quiet && Rope.Frame%3==0)
                TideFX.Spray(Rope.Frame*37,maw,axis*6,Sigil.SoftGlow,Ember,9,5,16,13);
        }
    }
}
