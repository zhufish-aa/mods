using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

public sealed partial class MoonClaw
{
    // The artist's anchors are in the right-facing pieces. Reflect around
    // their joint, not the centre of the rect, for the left-hand chain.
    readonly record struct Jaw(Vector2 Hinge,float Pitch,float Gape,int Sign){
        Vector2 Point(float x,float y,float angle){
            var v=new Vector2(x,y).RotatedBy(angle);
            return Hinge+new Vector2(v.X*Sign,v.Y);
        }
        public Vector2 Knuckle=>Point(11,12,Pitch);
        public Vector2 Tip=>Point(68,16,Pitch-Gape*.26f);
        public Vector2 Tooth=>Knuckle+new Vector2(51,-21).RotatedBy(Pitch+.45f+Gape*.71f)*new Vector2(Sign,1);
        public bool Clips(Rectangle r){
            float t=0;
            var joint=Point(44,-5,Pitch-Gape*.26f);
            bool Touch(Vector2 a,Vector2 b,float width)=>Collision.CheckAABBvLineCollision(r.TopLeft(),r.Size(),a,b,width,ref t);
            return Touch(Hinge,joint,26)||Touch(joint,Tip,14)||Touch(Knuckle,Tooth,13);
        }
    }
    float Brace=>Act switch{
        Move.Draw=>Ease(Time),
        Move.Vault=>Ease((Time-.44f)*2),
        Move.Rush or Move.Sweep=>1-Ease(Time*1.55f),
        _=>0
    };
    float Lift=>Act switch{
        Move.Raise=>Ease(Time),Move.Leap=>1,Move.Drop=>1-Ease(Time*Time),
        Move.MoonfallCast=>Ease(Age/32f)*(1-Ease((Age-length+26)/26f)),
        Move.Breach=>1-Ease((Age-19)/23f),
        Move.Moult=>Sin(Time*PI),
        Move.Heave=>Ease((Age-49)/39f),Move.Release=>1-Ease(Time*1.45f),
        Move.Stagger=>1-Ease(Age/9f),_=>0
    };
    float Thrust=>Act switch{
        Move.Sweep=>Ease(Age/6f)*(1-Ease((Age-length)/6f)),
        Move.Rush=>Ease(Time*1.2f)*(1-Ease((Age-length)/6f)),
        _=>0
    };
    float Plant=>Act==Move.Heave?Ease((Age-20)/12f)*(1-Ease((Age-48)/15f)):Act==Move.Anchor?Ease((Age-18)/9f)*(1-Ease((Age-97)/16f)):0;
    float Cock=>Act==Move.Heave?Ease(Age/20f)*(1-Ease((Age-20)/12f)):Act==Move.Anchor?Ease(Age/17f)*(1-Ease((Age-18)/8f)):0;
    float Crush=>Act==Move.Breach?Ease((Age-44)/5f)*(1-Ease((Age-49)/15f)):Act==Move.Stagger?Ease(Age/9f)*(1-Ease((Age-length+17)/17f)):Act==Move.Impact?1-Ease(Age/19f):0;
    float Air=>Act switch{
        Move.Vault=>Ease(Time*2),Move.Approach=>Ease(Time*3)*(1-Ease((Time-.72f)*4)),Move.Sweep=>1,
        Move.Leap=>Ease(Time*3),Move.Raise when Broken=>1,
        Move.Breach=>Ease(Age/10f)*(1-Ease((Age-36)/13f)),
        Move.Rush=>Sin(Time*PI),
        Move.Drop=>1-Time*Time,_=>0
    };
    float Recoil=>Act==Move.Cannon?Kick(38)+Kick(96):0;
    Vector2 Body=>NPC.Center+new Vector2(Side*(Thrust*8-Brace*9-Recoil*7),
        3+Brace*7-Lift*6+Crush*12+Plant*5-Cock*7-4*Air+1.4f*Sin(Main.GameUpdateCount*.089f));
    Jaw Hand(int sign){
        bool front=Side==sign;
        float draw=front?Brace:0,push=front?Thrust:0,up=Lift;
        if(Act==Move.Cannon&&(front||length>135)){
            float t=DrawGun,high=RaiseGun;
            var socket=Body+new Vector2(sign*(66+29*t-16*Recoil),-5+t*(9-93*high));
            return new Jaw(socket,-.13f+t*(.18f-.19f*high),.12f+t*(.51f-.33f*Recoil),sign);
        }
        if(Act==Move.Mortar)up=Catapult(sign);
        if(Act==Move.Heave)up=Ease((Age-49-(front?0:9))/33f);
        float opening=front&&Act is Move.Rush or Move.Sweep?
            1-Ease((Age-length+5)/5f):draw;
        if(Act==Move.Stagger)opening=Crush*.56f;
        var hinge=Body+new Vector2(sign*(66-14*draw+30*push+10*up+14*Cock),
            -5-29*draw+8*push-49*up+6*Crush-27*Cock+3*Plant+3*Sin(Main.GameUpdateCount*.08f+sign));
        return new Jaw(hinge,-.13f-.48f*draw+.1f*push-.85f*up+.13f*Crush+.54f*Plant-.17f*Cock,Max(.12f*(1-push)*(1-Plant),Max(opening,up*.59f)),sign);
    }
    public override bool PreDraw(SpriteBatch b,Vector2 screenPos,Color drawColor){
        var light=Color.Lerp(drawColor,Color.White,.77f);
        if(Act==Move.Burrow){
            // Leave a ridge of dislodged stones, then show both tips
            // breaking the surface before the actual breaching hit.
            var at=Perch(NPC.Center)-screenPos+new Vector2(0,47);
            int left=length-Age;
            for(int k=0;k<8;k++){
                float q=(Age+7*k)%19/19f;
                var stone=at+new Vector2((k-3.5f)*10, -4-52*q*(1-q));
                b.Draw(Ink.Art("Moonfall/Shard"),stone,null,new Color(135,156,182)*(.4f+.5f*Sin(PI*q)),
                    q*3+k,new Vector2(15,6),.29f+.14f*(k%3),SpriteEffects.None,0);
            }
            if(left<26){
                for(int s=-1;s<=1;s+=2){
                    float h=Ease((26-left)/20f);
                    var tip=goal+new Vector2(s*(65-13*h),55-24*h);
                    Part("Thumb",tip,new(17,22),s,-.66f,new Vector2(.89f,h),light*h);
                }
            }
            if(Age>=16)return false;
            screenPos.Y-=Dig*27;
            light*=1-Dig;
        }
        if(Act==Move.Breach&&Age<4){
            float emerge=Ease((Age+1)/5f);
            light*=emerge;
            screenPos.Y-=24*(1-emerge);
        }
        float clock=Main.GameUpdateCount*.073f;
        var blue=new Color(97,248,255);
        var gold=new Color(255,178,69);
        void Part(string key,Vector2 pos,Vector2 pivot,int sign,float radians,Vector2 scale,Color shade){
            var tex=Ink.Art("Moonfall/"+key);
            if(sign<0)pivot.X=tex.Width-pivot.X;
            b.Draw(tex,pos-screenPos,null,shade,sign*radians,pivot,scale,sign<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
        }
        void Link(Vector2 a,Vector2 z,int sign,float width,Color color){
            var offset=z-a;
            Part("Joint",a,new(6,13),sign,Atan2(offset.Y,offset.X*sign),new(offset.Length()/50,width),color);
        }
        for(int s=-1;s<=1;s+=2){
            for(int j=2;j>=0;j--){
                var hip=Body+new Vector2(s*(18+j*6),17);
                float stride=clock*2.1f+2.1f*j+s;
                float step=Air*(6+3*j);
                bool walk=Act==Move.Recover&&Abs(goal.X-start.X)>30;
                float gait=(NPC.Center.X-start.X)*.061f+j*2.094f+s*1.571f;
                float strideWeight=walk?Min(1,Abs(NPC.velocity.X)*.18f):0;
                var end=NPC.Center+new Vector2(s*(43+j*22-step+step*.52f*Cos(stride)),50-step*(1+.52f*Sin(stride)));
                end+=new Vector2(12*Cos(gait),-11*Max(0,Sin(gait)))*strideWeight;
                var knee=Vector2.Lerp(hip,end,.53f)+new Vector2(s*(13+3*j),-30+Air*8+3*j);
                var leg=end-knee;
                var shade=light*(.96f-j*.13f);
                Link(hip,knee,s,.55f,shade);
                Part("Foot",knee,new(7,9),s,Atan2(leg.Y,leg.X*s)-.39f,new(leg.Length()/52,.75f),shade);
            }
            Link(Body+new Vector2(33*s,8),Hand(s).Hinge,s,.95f,light);
        }
        Part("Shell",Body,new(62,43),1,Side*(.072f*Brace-.08f*Thrust),
            new(1+.065f*Crush,1-.12f*Crush),light);
        if(Split>0)Part("Rime",Body,new(62,43),1,Side*(.072f*Brace-.08f*Thrust),
            new(1+.065f*Crush,1-.12f*Crush),Ink.Add(Color.White,Split*(.61f+.32f*Radiance)));
        var core=Body+new Vector2(0,24)-screenPos;
        Ink.Haze(b,core,blue,Broken?.40f:.17f,32);
        if(Exposed||Act==Move.Stagger){
            float shine=Othersea.Bright(NPC.Center)?1:.56f;
            Ink.Haze(b,core,gold,.63f*shine,56);
            Ink.Cross(b,core,Color.White,38+8*Sin(clock*3),shine*Glass.Flash,.07f);
        }else if(Open&&Othersea.Bright(NPC.Center)){
            Ink.Haze(b,core,gold,.56f,35);
            Ink.Cross(b,core,Color.White,14+3*Sin(clock*2),.95f,clock*.17f);
        }
        for(int s=-1;s<=1;s+=2){
            var h=Hand(s);
            Part("Thumb",h.Knuckle,new(13,22),s,h.Pitch+.45f+h.Gape*.71f,Vector2.One,light);
            Part("Palm",h.Hinge,new(20,31),s,h.Pitch-.26f*h.Gape,Vector2.One,light);
            float heat=Max(Max(Lift*.72f,Cock),s==Side?Max(Brace,Thrust):0);
            heat=Max(heat,Catapult(s));
            if(s==Side||length>135)heat=Max(heat,DrawGun);
            if(Act==Move.Burrow)heat=0;
            if(Broken&&Act!=Move.Burrow){
                float power=Act==Move.Moult?Ease((Age-18)/17f):1;
                Ink.Haze(b,h.Hinge-screenPos,blue,power*.36f,29);
                Ink.Cross(b,h.Hinge-screenPos,blue,9,power*.73f,clock*.19f);
            }
            if(heat<.02f)continue;
            Ink.Haze(b,h.Hinge-screenPos,gold,.45f*heat,38);
            Ink.Cross(b,h.Tip-screenPos,Color.White,15,heat,-s*.28f);
            Ink.Cross(b,h.Tooth-screenPos,gold,10,heat*.78f,s*.37f);
        }
        return false;
    }
}

public sealed class MoonShard:ModProjectile
{
    public override string Texture=>"Aftertides/Assets/Moonfall/Shard";
    public override void SetDefaults(){
        Projectile.hostile=true;Projectile.width=Projectile.height=12;
        Projectile.penetrate=1;Projectile.timeLeft=172;Projectile.tileCollide=true;Projectile.ignoreWater=true;
    }
    public override bool? CanHitNPC(NPC npc)=>false;
    public override void AI(){
        Projectile.velocity.Y+=Projectile.ai[0];Projectile.rotation=Projectile.velocity.ToRotation();
        if(!Moonfall.Duel)Projectile.Kill();
    }
    public override bool PreDraw(ref Color lightColor){
        var b=Main.spriteBatch;
        Vector2 at=Projectile.Center-Main.screenPosition;
        Ink.Haze(b,at,new Color(74,215,246),.33f,17);
        b.Draw(Ink.Art("Moonfall/Shard"),at,null,Color.White,Projectile.rotation,new Vector2(19,6),1,SpriteEffects.None,0);
        return false;
    }
    public override void OnHitPlayer(Player target,Player.HurtInfo info){
        if(info.Damage<=0||target.whoAmI!=Main.myPlayer)return;
        Foredeck.Play("Shatter",Projectile.Center,-Projectile.velocity,.49f);
        DeckSound.Play("Shiver",Projectile.Center,.42f);
    }
}
