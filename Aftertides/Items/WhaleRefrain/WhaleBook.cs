using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static Aftertides.WhaleCable;
using static Aftertides.VFXEasing;
using static Aftertides.WhalePaint;
using static System.MathF;

namespace Aftertides;

public sealed class WhaleLeaf : WhaleInk
{
    public override string Texture=>WhaleStudio.Art+"Book";
    protected override int Duration=>120;
    protected override bool Live=>Age is >=9 and <=18;
    float Radius=>32+41*EaseOutExpo((Age-8)/9f);
    protected override bool Cross(Rectangle box)=>Whalebinder.Touch(box,Start,Radius);
    protected override void Move()
    {
        if(Age==9)Sound(WhaleVoices.Page,Start,Voice*.25f);
    }
    internal static int Pair(Player p,out Projectile older,out Projectile newer)
    {
        older=newer=null;
        foreach(var q in Main.ActiveProjectiles)
            if(q.owner==p.whoAmI && q.ModProjectile is WhaleLeaf)
            {
                if(newer==null || q.ai[0]<=newer.ai[0]){older=newer;newer=q;}
                else if(older==null || q.ai[0]<older.ai[0])older=q;
            }
        return newer==null?0:older==null?1:2;
    }
    public override void Paint(SpriteBatch batch,Vector2 camera)
    {
        var point=Start-camera;
        float time=Age/60f;
        float close=EaseInCubic((Age-94)/26f),open=EaseOutBack(Age/16f),settle=EaseOutExpo((Age-16)/32f);
        float gain=EaseOutExpo(Age/12f)*(1-close);
        float h=Voice==0?1:-1;
        float pulse=Sin(Tau*Age/37.5f);
        var main=Voice==0?WhalePaint.Wake:Gold;
        var size=54+23*open-31*settle;
        var at=point-new Vector2(0,4*pulse+11*open);
        TideFX.Stamp(Sigil.SmokePuff,at,new(size*1.42f,size),h*.37f,main,.71f*gain,time,close);
        if(Age>=9)
        {
            WhaleThread.Burst(Key,Age-9,point,Axis,97,Voice!=0);
            if(Age<=25)
                TideFX.Branch(BranchLaw.Fin,Sigil.WhaleFluke,point,new Vector2(1.92f*Radius,1.71f*Radius),
                    .16f*Sin(Age*.42f),main,.78f*(1-EaseInCubic((Age-9)/16f)),time,.41f*settle,load:open);
        }
        Span<Vector2> leaves=stackalloc Vector2[21];
        for(int hand=-1;hand<=1;hand+=2)
        {
            float phase=hand*h*.51f+time*4.2f;
            for(int i=0;i<leaves.Length;i++)
            {
                float f=i/(float)(leaves.Length-1);
                float x=(.83f-f*.79f)*size;
                leaves[i]=at+new Vector2(hand*x*open,
                    -size*(.12f+.39f*Sin(PI*f)+.17f*Sin(phase+f*2.6f)*(1-f)));
            }
            TideFX.Trail(leaves,10+6*(1-settle),main,.64f*gain,-time*h*.63f,close);
            TideFX.Stamp(Sigil.WhaleSleeve,leaves[0],new(26,31),-.47f*hand+.22f*pulse,main,.76f*gain,time,close,flipX:hand<0);
        }
        var art=Ink.Art("WhaleRefrain/Book");
        var pose=new Vector2(.5f+.37f*open-.25f*settle,.69f+.10f*Sin(Age*.15f)-.18f*settle);
        batch.Draw(art,at,null,Color.White*gain,h*(.14f*pulse+.68f*(1-open)),art.Size()*.5f,pose,SpriteEffects.None,0);
        TideFX.Stamp(Sigil.SharpSpark,at,new(26,10),.6f*pulse,main,.67f*gain,time*.31f,close);
    }
}

public sealed class WhaleTide : WhaleInk
{
    public override string Texture=>WhaleStudio.Art+"Book";
    int Rise=>19+12*Voice;
    int Arrive=>Rise+Math.Clamp((int)Ceiling(Span/29f),15,36);
    protected override int Duration=>Arrive+21;
    protected override bool Live=>Age>=Rise && Age<=Arrive+8;
    Vector2 At(float age)
    {
        float t=Smooth((age-Rise+1)/(Arrive-Rise+1f));
        var bend=(Voice==0?1:-1)*Min(109,24+.14f*Span)*Sin(PI*t);
        return Vector2.Lerp(Start,Finish,t)+Normal*bend*(1+.27f*Cos(Tau*t));
    }
    protected override void Move()
    {
        P.Center=At(Age);
        if(Age==Rise)Sound(WhaleStudio.Fold,Start,Voice*.25f);
        if(Age==Arrive)
        {
            Array.Clear(P.localNPCImmunity);
            Sound(WhaleVoices.Page,Finish,Voice==1?7/12f:0);
        }
    }
    float Crest=>49+53*EaseOutExpo((Age-Arrive)/8f);
    protected override bool Cross(Rectangle box)
    {
        if(Age>=Arrive && Whalebinder.Touch(box,Finish,Crest))return true;
        for(int i=0;i<4;i++)
            if(Hit(box,At(Age-.25f*i),At(Age-.25f*(i+1)),44))return true;
        return false;
    }
    public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers mods)=>
        mods.SourceDamage*=Age>=Arrive?1.33f:.69f;
    public override void Paint(SpriteBatch batch,Vector2 camera)
    {
        float time=Age/60f;
        var ink=Voice==0?WhalePaint.Wake:Gold;
        float h=Voice==0?1:-1;
        float rise=EaseInCubic(Age/(float)Rise),fade=EaseInCubic((Age-Arrive)/21f);
        var p=P.Center-camera;
        var direction=Towards(At(Min(Age,Arrive))-At(Min(Age,Arrive)-.41f),Axis);
        float a=direction.ToRotation();
        Span<Vector2> fibre=stackalloc Vector2[31];
        if(Age<Rise)
        {
            for(int i=0;i<fibre.Length;i++)
                fibre[i]=At(Rise-1+(Arrive-Rise+1)*i/(float)(fibre.Length-1))-camera;
            WhaleThread.Stream(fibre,19-8*rise,time,.33f+.27f*rise,0,Voice==1,true);
            WhaleThread.Knot(Finish-camera,48-17*rise,time,.57f+.18f*rise);
            TideFX.Stamp(Sigil.SmokePuff,p,new(114,84),a,ink,.78f,time);
            TideFX.Branch(BranchLaw.Fin,Sigil.WhaleFluke,p,new(94-33*rise,81),a+PI*.5f*h,ink,
                .56f+.22f*rise,-time,load:rise);
            var sheet=Ink.Art("WhaleRefrain/Book");
            batch.Draw(sheet,p,null,Color.White,h*rise*.56f,sheet.Size()*.5f,
                new Vector2(.81f-.43f*rise,.7f+.23f*rise),SpriteEffects.None,0);
            return;
        }
        WhaleThread.Burst(Key,Age-Rise,Start-camera,Axis,69,Voice==1);
        float open=EaseOutBack((Age-Rise+1)/12f);
        for(int k=0;k<(Glass.Quiet?1:2);k++)
        {
            for(int i=0;i<fibre.Length;i++)
            {
                var to=At(Age-i*.46f);
                var right=Across(Towards(to-At(Age-i*.46f-.27f),Axis));
                float f=i/(float)(fibre.Length-1);
                fibre[i]=to-camera+right*(k==0?0:24*h*Sin(PI*f)*open);
            }
            WhaleThread.Stream(fibre,k==0?51:23,time+h*k*.31f,(1-fade)*(k==0?.78f:.61f),fade,Voice==1^k==1);
        }
        TideFX.Stamp(Sigil.SmokePuff,p,new(123,83),a,ink,.65f*(1-fade),time*.44f,fade);
        TideFX.Branch(BranchLaw.Fin,Sigil.WhaleFluke,p,new Vector2(93,108)*open,
            a+PI*.5f,ink,.92f*(1-fade),-time*.62f,fade,load:open);
        if(Age<Arrive)WhaleThread.Flecks(Key,Age,p,direction);
        else
        {
            WhaleThread.Burst(Key+35,Age-Arrive,Finish-camera,Axis,148,Voice==1);
            float spread=EaseOutExpo((Age-Arrive+1)/13f);
            for(int hand=-1;hand<=1;hand+=2)
            {
                var f=Finish-camera+Normal*(hand*Crest*.56f*spread);
                TideFX.Stamp(Sigil.WhaleSpout,f,new Vector2(125,98)*spread,
                    Axis.ToRotation()+hand*(1.23f-.63f*spread),ink,.63f*(1-fade),time*hand,fade,flipX:hand<0);
            }
        }
    }
}
