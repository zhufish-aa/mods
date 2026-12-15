using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.EstuaryMap;

namespace Aftertides;

public sealed class HushDart : EstuaryHunter
{
    internal override int Band=>1;
    internal override Fauna Kind=>Fauna.Dart;
    internal override int Phase=>State==2&&Age==0?1:State;
    internal const int Lock=29, Rush=29;
    public override void SetDefaults()=>Hunt(42,18,104,300,21,38,6,15);

    // Water gravity alone is not movement input: releasing the keys matters.
    // While an Airlung is close, ordinary swimming no longer signals prey.
    internal static bool Hears(Player p)
    {
        if(!Wet(p.Center))return false;
        if(p.itemAnimation>0)return true;
        if(EstuaryLife.Protected(p.Center,1))return Abs(p.velocity.X)>4.1f;
        return Abs(p.velocity.X)>1.27f || (p.controlJump||p.controlUp||p.controlDown)&&Abs(p.velocity.Y)>.75f;
    }
    internal Vector2 RushAt(int step)
    {
        float t=Math.Clamp(step,0,Rush);
        return Origin+Axis*(t*9.35f-8f*VFXEasing.EaseOutExpo(t/12f));
    }
    internal int Lane()
    {
        Vector2 from=Origin;
        for(int i=1;i<=Rush;i++)
        {
            Vector2 end=RushAt(i);
            if(!Pass(from,end,NPC.width,NPC.height,true))return i-1;
            from=end;
        }
        return Rush;
    }
    internal override void DrawBody(SpriteBatch b,Vector2 cam,Color light)
    {
        // Keep the eyes and lower jaw in the forward half of the hitbox,
        // even when the extended tail increases the silhouette behind it.
        Vector2 correction=new Vector2(State==2?-7*Face:-3*Face,State==0?-5:State==1?-2:0);
        DrawCel(b,Name,16,Slice,NPC.Center-cam+correction.RotatedBy(NPC.rotation),light*Opacity,Face,NPC.rotation);
    }
    internal override void HuntStep(Player p)
    {
        var c=NPC.Center;
        if(!Wet(c))
        {
            // A drained pool is a real counter. Flop toward an opening,
            // become vulnerable, and never dash through air.
            NPC.defense=0;
            if(State!=3)Settle(38);
            NPC.velocity=Vector2.Zero;
            if(Age%29<8)Move(new Vector2(Face*.9f,-1.29f));
            else Move(new Vector2(0,2.2f));
            if(Age>430)Withdraw();
            return;
        }
        NPC.defense=NPC.defDefense;
        switch(State)
        {
            case 0:
                NPC.rotation*=.76f;
                bool echo=Hears(p)&&Vector2.DistanceSquared(c,p.Center)<278*278&&See(c,p.Center);
                // The sail turns into the current before the target locks.
                // A back-facing, quiet swimmer should not suddenly flip at
                // the same instant the forecast lane becomes visible.
                if(echo&&Age<=19)Turn(p.Center.X-c.X);
                if(Host && echo && Age>19)
                {
                    Origin=c;Axis=(p.Center-c).SafeNormalize(Vector2.UnitX*Face);
                    if(Lane()>=4)
                    {
                        Turn(Axis.X);NPC.velocity=Vector2.Zero;
                        Span=40;Change(1);return;
                    }
                }
                int side=Face;float wave=Sin(Age*.057f+NPC.whoAmI);
                Move(new Vector2(side*1.35f,.65f*wave),true);
                if(NPC.velocity==Vector2.Zero)
                {
                    Move(new Vector2(side*.48f,Sign(wave)*1.06f),true);
                    if(NPC.velocity==Vector2.Zero)Turn(-side);
                }
                break;
            case 1:
                NPC.velocity=Vector2.Zero;
                if(Age<Lock)
                {
                    if(!Hears(p)||!See(c,p.Center)){Settle(33);return;}
                    Axis=(p.Center-c).SafeNormalize(Axis);Turn(Axis.X);
                    if(Host && (Age%7==0||Age==Lock-1))NPC.netUpdate=true;
                }
                NPC.rotation=Atan2(Axis.Y*Face,Abs(Axis.X));
                if(Host&&Age>=Span)
                {
                    Span=Lane();
                    if(Span<4){Settle(37);return;}
                    Change(2);
                }
                break;
            case 2:
                if(Age>Span){NPC.velocity=Vector2.Zero;Settle(Span<Rush?67:44);return;}
                var to=RushAt(Age);
                if(!Pass(c,to,NPC.width,NPC.height,true))
                {
                    NPC.velocity=Vector2.Zero;
                    EstuaryLight.Hit(c, -Axis,Kind,NPC.whoAmI,.73f);
                    Settle(67);return;
                }
                NPC.velocity=to-c;
                break;
            case 3:
                NPC.rotation*=.81f;
                Move(new Vector2(-Face*.48f,Sin(.13f*Age)*.35f),true);
                Turn(-NPC.velocity.X);
                if(Age>=Span){Turn(-Face);Change(0);}
                break;
        }
    }
}
