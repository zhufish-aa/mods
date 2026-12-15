using System;
using Microsoft.Xna.Framework;

namespace Aftertides;

// One strand per actual equipment source. All coordinates are world pixels;
// this class knows neither the active weapon nor the camera. ExtraUpdates
// and unusually large volleys can add hits, but never advance the clock.
internal sealed class RavelMotion
{
    internal const int DrawIn=9, Release=13, Echo=DrawIn+3+Release;
    internal readonly bool Jewel;
    internal int School {get; private set;}=-1;
    internal int Pending {get; private set;}
    internal int Window {get; private set;}
    internal int Cooldown {get; private set;}
    internal int Curl {get; private set;}=-1;
    internal int NextSide => -lastSide;
    internal int Time => Pending>0?age:0;
    internal Vector2 Heading {get; private set;}
    internal bool Falling {get; private set;}
    internal bool Opened => Curl==DrawIn;
    internal bool Busy => Pending>0||Window>0||Curl>=0;
    internal bool Waiting => Pending>0 || Curl>=0 && Curl<DrawIn;
    internal RavelMotion(bool jewel=false)=>Jewel=jewel;
    internal static int Ink(RavelMotion suit,RavelMotion charm,int current,int max,bool owner)
    {
        if(!owner)return 0;
        int amount=(suit.School==2&&suit.Opened?22:0)+(charm.School==2&&charm.Opened?8:0);
        return Math.Clamp(max-current,0,amount);
    }

    Vector2 origin,pin,previous,travel;
    float high,altitude,pull;
    int age,limit,lastSide,bearing,gravity;
    bool tracked;
    static bool Valid(Vector2 v)=>float.IsFinite(v.X)&&float.IsFinite(v.Y);
    static Vector2 Aim(Vector2 v,int face)=>
        v.LengthSquared()>.25f?v/MathF.Sqrt(v.LengthSquared()):new Vector2(face<0?-1:1,0);
    static int Side(float x)=>x<0?-1:1;
    void Loosen()
    {
        Pending=age=limit=bearing=0;
        altitude=pull=0;
        Falling=false;
        travel=Vector2.Zero;
    }
    // Removing, swapping or teleporting erases the mark and the actual bonus,
    // never the debt. Keeping the latter prevents re-equip / mana exploits.
    internal void Clear(bool entry=false)
    {
        Loosen();
        School=Curl=-1;
        tracked=false;
        lastSide=Window=0;
        if(entry)Cooldown=0;
    }
    internal void Hurt()
    {
        if(School!=2||!Waiting)return;
        Loosen();
        Curl=-1;
        Cooldown=30;
    }
    internal void Strike(Vector2 here,Vector2 touch,int facing,bool airborne,bool command)
    {
        if(School<0||Cooldown>0||Curl>=0||!tracked||!Valid(touch)||!Valid(here)
            ||Vector2.DistanceSquared(here,previous)>48*48)return;
        Vector2 v=touch-here;
        if(v.LengthSquared()>1280*1280)return;
        if(Pending>0)
        {
            if(School!=3)return;
            if(Pending==2)
            {
                // A second minion has to answer AFTER a real displacement,
                // never inside the original volley.
                Pending=3;
            }
            else if(Pending==1 && command && v.LengthSquared()>32*32)
            {
                // A distinct focus changes the side, not the deadline. Shots
                // from an eight-whale chord cannot repeatedly rewind progress.
                var course=Aim(v,facing);
                if(Vector2.Dot(course,Heading)<-.25f)
                {
                    Heading=course;origin=here;travel=Vector2.Zero;pull=0;
                }
            }
            return;
        }
        if(School==0 && v.LengthSquared()>176*176 || School==2&&!airborne)return;
        Pending=1;
        origin=here;
        pin=touch;
        high=here.Y*gravity;
        limit=School switch{0=>90,2=>180,_=>120};
        Heading=School switch{
            0=>-Aim(v,facing),
            1=>new Vector2(NextSide,0),
            2=>new Vector2(0,gravity),
            _=>Aim(v,facing)
        };
    }
    void Tighten()
    {
        if(School==1)
        {
            lastSide=bearing;
            Heading=new Vector2(lastSide,0);
        }
        Loosen();
        Curl=0;
    }
    void Answer()
    {
        Window=Jewel?School switch{0=>45,1=>60,2=>1,_=>60}
                    :School switch{0=>60,1=>75,2=>60,_=>75};
        Cooldown=150;
    }
    internal void Tick(int worn,Vector2 here,float grav,Vector2 steer,bool grounded,bool free)
    {
        if(Cooldown>0)--Cooldown;
        if(Window>0)--Window;
        if((uint)worn>=4 || !Valid(here))
        {
            if(School>=0)Clear();
            return;
        }
        int sign=grav<0?-1:1;
        Vector2 step=here-previous;
        if(School!=worn || sign!=gravity || !tracked || !free || step.LengthSquared()>48*48)
        {
            Clear();School=worn;gravity=sign;tracked=true;
            previous=here;
            return;
        }
        previous=here;
        if(Curl>=0)
        {
            ++Curl;
            if(Curl==DrawIn)Answer();
            if(Curl>=Echo)Curl=-1;
            return;
        }
        if(Pending==0)return;
        var delta=here-origin;
        if(++age>limit || delta.LengthSquared()>1280*1280)
        {
            Loosen();
            return;
        }
        // Only steps actually taken with the corresponding controls down.
        // Enemy knockback, conveyor belts and idle drift are not steering.
        var led=new Vector2(step.X*steer.X>0?step.X:0,step.Y*steer.Y>0?step.Y:0);
        travel+=led;
        pull+=Math.Max(0,Vector2.Dot(led,Heading));
        switch(School)
        {
            case 0:
                if(Vector2.DistanceSquared(pin,here)>400*400){Loosen();break;}
                if(Vector2.Dot(delta,Heading)>=48 && pull>=16)Tighten();
                break;
            case 1:
                altitude=Math.Max(altitude,Math.Abs(delta.Y));
                bearing=Side(delta.X);
                if(Math.Abs(delta.X)>=64 && bearing*travel.X>=16 && bearing!=lastSide &&
                    (Jewel || !grounded && altitude>=16))Tighten();
                break;
            case 2:
                high=Math.Min(high,here.Y*sign);
                Falling=!grounded && step.Y*sign>.3f;
                if(!grounded)break;
                if(here.Y*sign-high>=16)Tighten();else Loosen();
                break;
            case 3:
                if(Pending==3){Tighten();break;}
                if(Pending==1 && Vector2.Dot(delta,Heading)>=48 && pull>=16)
                {
                    if(Jewel)Tighten();
                    else {Pending=2;age=0;limit=60;}
                }
                break;
        }
    }
}
