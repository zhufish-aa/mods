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
    internal float Split=>!Broken?0:Act==Move.Moult?Ease((Age-17)/19f):1;
    internal float Radiance=>Act==Move.Moult?Max(0,1-Abs(Age-21)/19f):
        Act==Move.MoonfallCast?Ease(Age/40f)*(1-Ease((Age-length+24)/24f)):
        Act==Move.Heave?Max(0,1-Abs(Age-105)/67f)*.85f:
        Act==Move.Anchor?Max(0,1-Abs(Age-55)/43f)*.62f:0;
    internal void Rain(){
        if(!Authority)return;
        for(int k=-12;k<=12;k++){
            if(k is -4 or 0 or 4)continue;
            float x=k*96;
            float rise=348+32*Sin(k*1.27f);
            var at=NPC.Center+new Vector2(x,-rise);
            if(!WorldGen.InWorld((int)at.X/16,(int)at.Y/16,15)||Collision.SolidCollision(at-new Vector2(9),18,18))continue;
            // Alternating falls. Both passes leave open ground around the
            // shell and at the same two distant lanes. Never aim after birth.
            Projectile.NewProjectile(NPC.GetSource_FromAI(),at,Vector2.Zero,ModContent.ProjectileType<MoonRain>(),
                NPC.defDamage/2,0,Main.myPlayer,-(35+(Abs(k)%2)*22+Abs(k)),Math.Sign(k));
        }
    }
}

public sealed partial class Moonfall
{
    static float dusk,rift;
    // Distant scenery is below the lamp, actors and terrain. The fissure
    // follows the exact frame of the armour break, even for late joiners.
    internal static void Moonrise(SpriteBatch b,bool underground){
        if(!Duel&&dusk<=0)return;
        MoonClaw crab=null;
        if(Duel)foreach(var n in Main.ActiveNPCs)if(n.ModNPC is MoonClaw c){crab=c;break;}
        bool near=!underground&&crab!=null&&Vector2.DistanceSquared(Main.LocalPlayer.Center,crab.NPC.Center)<2400*2400;
        dusk=Math.Clamp(dusk+(near?.022f:-.027f),0,1);
        if(near)rift=crab.Split;
        if(dusk<=0||underground)return;
        int w=Main.screenWidth,h=Main.screenHeight;
        float tide=Main.GameUpdateCount*.023f;
        float flash=near?crab.Radiance*Glass.Flash:0;
        float r=Min(285,h*.259f);
        var moon=new Vector2(w*(.31f+.047f*Sin(Main.screenPosition.X*.00054f)),h*.105f-rift*r*.04f);
        var frost=new Color(80,206,255);
        b.Draw(Ink.Art("FX/Pixel"),new Rectangle(-w/2,-h/2,2*w,2*h),
            new Color(12,19,55)*((.55f+.18f*rift)*dusk));
        Ink.Haze(b,moon,frost,dusk*(.47f+.38f*flash),r*2.8f);
        float scale=r/182;
        var pivot=new Vector2(186,186);
        var shift=new Vector2(.56f,.82f)*(r*rift*(.081f+.013f*Sin(tide)));
        var ice=Color.Lerp(new Color(120,152,192),new Color(173,215,247),rift*.67f+flash*.31f);
        var halo=Ink.Art("FX/Halo");
        for(int i=0;i<7;i++){
            float a=.43f+Sin(tide*.55f+i)*.04f;
            var point=moon+new Vector2((i-4)*r*.42f+r*.12f*Sin(i*3.1f+tide*.38f),r*.8f);
            b.Draw(halo,point,null,Ink.Add(frost,dusk*(.042f+rift*.086f+flash*.14f)),a,
                halo.Size()*.5f,new Vector2(r*(i%3==0?.84f:.31f),r*6)/halo.Size(),SpriteEffects.None,0);
        }
        void Plate(string key,Vector2 pos,float rotation,Color tint)=>
            b.Draw(Ink.Art("Moonfall/"+key),pos,null,tint,rotation,pivot,scale,SpriteEffects.None,0);
        Plate("Crown",moon-shift,-rift*.055f,ice*(.79f*dusk));
        Plate("Basin",moon+shift,rift*.04f,ice*(.68f*dusk));
        Plate("Fault",moon-shift,-rift*.055f,Ink.Add(Color.White,dusk*(.42f+.44f*flash)));
        Plate("Fault",moon+shift,rift*.04f,Ink.Add(frost,dusk*(.31f+.62f*flash)));
        if(rift<=0)return;
        Ink.Haze(b,moon,frost,(.49f+flash*.45f)*rift*dusk,1.14f*r);
        Ink.Cross(b,moon,Color.White,r*1.8f,dusk*flash*.84f,-.72f);
        // Small pieces drift apart along the same diagonal seam as the moon.
        var chip=Ink.Art("Moonfall/Shard");
        for(int i=0;i<19;i++){
            float a=i*2.4f;
            var offset=new Vector2(Cos(a),-.83f*Cos(a)+.17f*Sin(2*a+tide*.61f))*r;
            var pos=moon+offset*(1+rift*(.31f+.11f*Sin(tide+a)));
            b.Draw(chip,pos,null,ice*(dusk*rift*.67f),a+tide*.37f,chip.Size()*.5f,
                scale*(.22f+i%4*.101f),SpriteEffects.None,0);
        }
    }
}

public sealed class MoonRain:ModProjectile
{
    public override string Texture=>"Aftertides/Assets/Moonfall/Shard";
    int Age=>(int)Projectile.ai[0];
    public override void SetDefaults(){
        Projectile.width=Projectile.height=15;Projectile.hostile=true;Projectile.penetrate=1;
        Projectile.ignoreWater=Projectile.tileCollide=true;Projectile.aiStyle=-1;Projectile.timeLeft=156;
    }
    public override bool? CanHitNPC(NPC npc)=>false;
    public override bool? CanDamage()=>Age>=3&&Moonfall.Duel?null:false;
    public override void AI(){
        if(!Moonfall.Duel){Projectile.Kill();return;}
        Projectile.ai[0]++;
        Projectile.rotation=MathHelper.PiOver2-.103f*Projectile.ai[1];
        if(Age<0)return;
        float speed=Min(22,4+Age*1.09f);
        Projectile.velocity=new Vector2(.103f*Projectile.ai[1],1)*speed;
    }
    public override bool PreDraw(ref Color lightColor){
        if(Age<-28)return false;
        float focus=MathHelper.SmoothStep(0,1,Math.Clamp((Age+28)/18f,0,1));
        var at=Projectile.Center-Main.screenPosition;
        var b=Main.spriteBatch;
        var color=new Color(99,216,255);
        var v=Projectile.velocity;
        float angle=Projectile.rotation;
        if(Age>0){
            var glow=Ink.Art("FX/Halo");
            b.Draw(glow,at-v*1.65f,null,Ink.Add(color,.64f),angle,
                glow.Size()*.5f,new Vector2(v.Length()*5.7f,16)/glow.Size(),SpriteEffects.None,0);
        }
        Ink.Haze(b,at,color,.46f*focus,25);
        b.Draw(Ink.Art("Moonfall/Shard"),at,null,Color.White*focus,angle,new Vector2(17,6),1.25f,SpriteEffects.None,0);
        Ink.Cross(b,at,Color.White,21,Math.Clamp(1-Abs(Age+5)/10f,0,1),.15f);
        return false;
    }
    public override void OnKill(int timeLeft){
        if(Moonfall.Duel&&Age>0)Foredeck.Play("Shatter",Projectile.Center,-Projectile.velocity,.52f);
    }
}
