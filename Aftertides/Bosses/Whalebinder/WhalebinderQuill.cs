using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.VFXEasing;
using static System.MathF;

namespace Aftertides;

public sealed class WhalebinderQuill : ModProjectile
{
    public override string Texture=>"Aftertides/Assets/Whalebinder/Unbound";
    WhaleSweep arc;
    bool ready;
    int age;
    Whalebinder Boss=>Whalebinder.Owner((int)Projectile.ai[0],(int)Projectile.ai[1]);
    bool Whole=>Boss is Whalebinder boss && boss.Rope.Ready && boss.Rope.Shearing && boss.NPC.life>0;
    public int Beat=>age;
    public int ArmsAt=>WhaleSweep.Sign+1;
    public override void SetStaticDefaults()=>ProjectileID.Sets.DrawScreenCheckFluff[Type]=1620;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=24;
        Projectile.ignoreWater=true;Projectile.tileCollide=false;
        Projectile.penetrate=-1;Projectile.hostile=true;Projectile.friendly=false;
        Projectile.netImportant=true;
        Projectile.timeLeft=WhaleSweep.Sign+WhaleSweep.Flight+20;
    }
    public override bool ShouldUpdatePosition()=>false;
    internal void Carve(WhaleCable rope,int link,int band,int branch)
    {
        arc=WhaleSweep.Of(rope,link,band,branch);age=0;ready=true;
        Projectile.Center=arc.From;Projectile.netUpdate=true;
    }
    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(ready);
        if(!ready)return;
        w.Write((byte)age);
        void Point(Vector2 v){w.Write(v.X);w.Write(v.Y);}
        Point(arc.From);Point(arc.A);Point(arc.B);Point(arc.Fold);Point(arc.C);Point(arc.D);Point(arc.To);
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        ready=r.ReadBoolean();
        if(!ready)return;
        age=r.ReadByte();
        Vector2 Point()=>new(r.ReadSingle(),r.ReadSingle());
        arc=new WhaleSweep(Point(),Point(),Point(),Point(),Point(),Point(),Point());
        Projectile.Center=arc.AtTick(age);
    }
    public override void AI()
    {
        if(!ready || !Whole)
        {
            if(Main.netMode!=NetmodeID.MultiplayerClient)Projectile.Kill();
            return;
        }
        age++;
        Projectile.Center=arc.AtTick(age);
        if(age==WhaleSweep.Sign && SurgeFragments.Observe)
        {
            WhaleMarks.Add(arc.From,WhaleCable.Towards(arc.A-arc.From,Vector2.UnitX),
                WhaleMarks.Cause.Scute,6473+Projectile.identity);
            int link=(int)Projectile.ai[2];
            if(!Main.dedServ && link<=13)
                SoundEngine.PlaySound(WhaleVoices.Shear with {Pitch=link==5?0:link==9?.25f:7/12f},arc.From);
        }
        if(age>WhaleSweep.Sign+WhaleSweep.Flight)Projectile.Kill();
    }
    public override bool? CanDamage()=>ready && Whole && age>WhaleSweep.Sign && age<=WhaleSweep.Sign+WhaleSweep.Flight;
    public override bool? Colliding(Rectangle projHitbox,Rectangle targetHitbox)
    {
        if(CanDamage()!=true)return false;
        // Swept point samples protect the fastest part of the crossing.
        for(int i=0;i<=8;i++)
            if(Whalebinder.Touch(targetHitbox,arc.AtTick(age-i*.125f),10.5f))return true;
        return false;
    }
    public override void OnHitPlayer(Player target,Player.HurtInfo info)=>
        WhaleMarks.Add(target.Center,WhaleCable.Towards(Projectile.Center-arc.AtTick(age-1),Vector2.UnitX),
            WhaleMarks.Cause.Strike,Projectile.identity+8907);
    public override void OnKill(int timeLeft)
    {
        if(ready && age>=WhaleSweep.Sign)
            WhaleMarks.Add(Projectile.Center,WhaleCable.Towards(arc.To-arc.D,Vector2.UnitX),WhaleMarks.Cause.Scute,
                Projectile.identity+11933);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if(ready && Whole)Paint(Main.spriteBatch,Main.screenPosition);
        return false;
    }
    public void Paint(SpriteBatch batch,Vector2 screen)
    {
        if(!ready || !Whole)return;
        var mark=arc.From-screen;
        var hue=WhalePaint.Ember;
        float t=age/60f;
        int key=0x27431^Projectile.identity;
        if(age<=WhaleSweep.Sign)
        {
            float lift=EaseInCubic(age/(float)WhaleSweep.Sign);
            var outward=WhaleCable.Towards(arc.A-arc.From,Vector2.UnitX);
            float a=(arc.A-arc.From).ToRotation();
            TideFX.Stamp(Sigil.SmokePuff,mark,new(61-20*lift,40),a,hue,.61f,t);
            TideFX.Stamp(Sigil.WhaleShed,mark,new(52-16*lift,37-12*lift),a+PI,hue,.51f+.37f*lift,-t);
            int flash=age-(WhaleSweep.Sign-3);
            if((uint)flash<3)
            {
                TideFX.Flash(mark,42,hue,flash,.72f);
                TideFX.Spray(key,mark,outward*3,Sigil.SharpSpark,hue,5,2.3f,12,6,.05f);
            }
            return;
        }
        float elapsed=age-WhaleSweep.Sign;
        var point=Projectile.Center-screen;
        var u=WhaleCable.Towards(arc.To-arc.From,Vector2.UnitX);
        float angle=u.ToRotation();
        float gain=1-.34f*EaseInCubic(elapsed/WhaleSweep.Flight);
        float flare=.78f+.22f*EaseOutBack(elapsed*.155f);
        Texture2D tex=Ink.Art("Whalebinder/Unbound");
        var origin=tex.Size()*.5f;
        float r=angle+.69f;
        batch.Draw(tex,point,null,new Color(25,9,49)*.86f,r,origin,1.12f*flare,SpriteEffects.None,0);
        batch.Draw(tex,point,null,Color.White,r,origin,1.02f*flare,SpriteEffects.None,0);
        TideFX.Stamp(Sigil.WhaleShed,point,new(35*flare,22*flare),angle+PI,hue,.84f*gain,t);
        if((int)elapsed is >=25 and <=27)
        {
            TideFX.Flash(point,52,WhalePaint.Gold,(int)elapsed-25,.79f);
            TideFX.Spray(key^0x22397,point,u*6,Sigil.WhaleShed,hue,9,6,21,16,.13f);
        }
        TideFX.Stamp(Sigil.SharpSpark,point+u*5,new(21,11),angle,WhalePaint.Gold,.86f*gain,t);
        if(age%3==0)TideFX.Spray(key+age,point,-u*2,Sigil.SharpSpark,hue,2,1.8f,10,5,.07f);
    }
}
