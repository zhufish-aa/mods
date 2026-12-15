using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.EstuaryMap;

namespace Aftertides;

public sealed class HookMantis : EstuaryHunter
{
    internal override int Band=>0;
    internal override Fauna Kind=>Fauna.Mantis;
    internal override int Phase=>State switch {1=>1,2=>Age==0?1:2,3=>3,_=>Focus==default?3:0};
    internal const int Swing=34;
    public override void SetDefaults()=>Hunt(36,28,72,230,16,32,4,12);
    internal static bool Ceiling(Vector2 c,out Vector2 hook)
    {
        int x=(int)(c.X/16),y=(int)(c.Y/16);
        hook=default;
        if(!WorldGen.InWorld(x,y,20))return false;
        for(int i=1;i<=16;i++)
        {
            if(!WorldGen.SolidTile(x,y-i))continue;
            Vector2 point=new(x*16+8,(y-i+1)*16);
            if(c.Y-point.Y<16 || !Clear(point+new Vector2(0,52),36,28) ||
                !Pass(c,point+new Vector2(0,52),36,28))return false;
            hook=point;return true;
        }
        return false;
    }
    bool Suspended()
    {
        if(Focus==default)return false;
        var p=(Focus-Vector2.UnitY).ToTileCoordinates();
        return WorldGen.InWorld(p.X,p.Y,14) && WorldGen.SolidTile(p.X,p.Y) &&
            ThreadClear(NPC.Center);
    }
    // A silk thread begins against its ceiling. CanHitLine deliberately
    // tests neighbouring body tiles and therefore treats the intact anchor
    // itself as an obstruction on a diagonal. Sweep the real thread width.
    bool ThreadClear(Vector2 end)=>Pass(Focus+3*Vector2.UnitY,end,4,4);
    // The release stroke pays out silk, passes through the locked point,
    // then regathers it on the far side. The striped abdomen, not the
    // supporting filament, is the collision body.
    internal Vector2 SwingAt(int step)
    {
        float t=Math.Clamp(step/(float)Swing,0,1);
        Vector2 delta=Axis-Origin;
        float dir=delta.X==0?Face:Sign(delta.X);
        float scale=Math.Clamp(delta.Length(),40,210);
        if(t<=.64f)
        {
            float u=t/.64f;
            Vector2 bow=new(-dir*scale*.14f,scale*.33f);
            return Vector2.Lerp(Origin,Axis,u*u*(1.46f-.46f*u))+4*u*(1-u)*bow;
        }
        else
        {
            float u=(t-.64f)/.36f;
            return Axis+new Vector2(dir*scale*.49f*(1-(1-u)*(1-u)), -scale*.29f*u*u);
        }
    }
    internal int Unblocked()
    {
        Vector2 from=Origin;
        for(int i=1;i<=Swing;i++)
        {
            Vector2 to=SwingAt(i);
            if(!Pass(from,to,NPC.width,NPC.height) || !ThreadClear(to))return i-1;
            from=to;
        }
        return Swing;
    }
    void Drop(bool cut)
    {
        if(cut)
        {
            EstuaryLight.Hit(Focus,Vector2.UnitY,Kind,1024+NPC.whoAmI,.86f);
            EstuaryLight.Hit(NPC.Center,-Vector2.UnitY,Kind,NPC.whoAmI,.52f);
        }
        Point(default);NPC.velocity=Vector2.Zero;
        Settle(cut?86:47);
    }
    internal override void HuntStep(Player p)
    {
        Vector2 c=NPC.Center;
        NPC.defense=State==3&&Span==86?NPC.defDefense/2:NPC.defDefense;
        if(State is 1 or 2 && !Suspended()){Drop(true);return;}
        switch(State)
        {
            case 0:
                if(Focus==default||!Suspended())
                {
                    if(Ceiling(c,out var hook)){Point(hook);if(Host)NPC.netUpdate=true;}
                    else
                    {
                        Point(default);
                        Move(new Vector2(Sign(p.Center.X-c.X)*.94f,Min(3,NPC.velocity.Y+.32f)));
                        if(NPC.velocity==Vector2.Zero)Move(new Vector2(Face*.82f,0));
                        if(Age>480)Withdraw();
                        return;
                    }
                }
                Vector2 perch=Focus+new Vector2(0,52);
                Move(Toward(c,perch,2.56f));
                if(Abs(perch.X-c.X)<8)Turn(p.Center.X-c.X);
                if(Vector2.DistanceSquared(c,perch)>1f)
                {if(NPC.velocity==Vector2.Zero)Point(default);return;}
                NPC.velocity=Vector2.Zero;Turn(p.Center.X-c.X);
                if(Host && Age>27 && p.Center.Y>=c.Y-38 &&
                    Vector2.DistanceSquared(c,p.Center)<212*212 && See(c,p.Center))
                {
                    Origin=c;Axis=p.Center;
                    if(Unblocked()<8)return;
                    Span=EstuaryLife.Protected(p.Center,0)?61:42;
                    Change(1);
                }
                break;
            case 1:
                NPC.velocity=Vector2.Zero;
                if(Age<Span)return;
                if(Host)
                {
                    Span=Unblocked();
                    if(Span<5){Drop(true);return;}
                    Change(2);
                }
                break;
            case 2:
                if(Age>Span){Drop(Span<Swing);return;}
                Vector2 dest=SwingAt(Age);
                if(!Pass(c,dest,NPC.width,NPC.height)||!ThreadClear(dest))
                {Drop(true);return;}
                // A pendulum's first few pixels bank away from the locked
                // impact. The claws stay cocked toward it, not back to front
                // for three frames because of the small release counterbow.
                NPC.velocity=dest-c;Turn(Axis.X-Origin.X);
                NPC.rotation=Math.Clamp(.033f*NPC.velocity.Y*Face,-.37f,.37f);
                break;
            case 3:
                NPC.rotation*=.74f;
                Move(Vector2.UnitY*Min(6,Max(0,NPC.velocity.Y)+.37f));
                if(Age>=Span){Point(default);Change(0);}
                break;
        }
    }
}
