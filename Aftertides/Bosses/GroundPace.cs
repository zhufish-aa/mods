using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using System;
using static System.MathF;

namespace Aftertides;

public abstract partial class TideLord
{
    // A short boot instead of the painted antlers, lantern and arms. Kinematics
    // remain standard NPC velocity; never lay a temporary floor in a real world.
    protected bool Grounded { get;private set; }
    protected float GroundImpact { get;private set; }
    float vault;
    int hoofStuck,footAir;
    public (bool ground,float impact,bool contact) ReadHeel()=>(Grounded,GroundImpact,contact);
    internal bool OnTheRoad=>Grounded;
    internal float LastImpact=>GroundImpact;
    internal bool FootTravel=>Index is 0 or 5 or 17;
    const float HeelGravity=.49f;
    const int SoleHeight=36;
    partial void ChooseStag(ref Texture2D tex,ref Rectangle src,ref Vector2 center,ref Vector2 pos,ref float tilt);
    internal void Shoes(ref Texture2D tex,ref Rectangle src,ref Vector2 center,ref Vector2 pos,ref float tilt){
        if(Index==5)ChooseStag(ref tex,ref src,ref center,ref pos,ref tilt);
    }
    // Timing guide for rehearsals on level ground. Actual impact is always
    // from the swept tile test, never from this estimate.
    protected static int HeelFlight(float vy,float drop=0)
        =>(int)Ceiling((vy-.5f*HeelGravity+Sqrt(Max(0,Pow(vy-.5f*HeelGravity,2)+2*HeelGravity*drop)))/HeelGravity);
    protected void GroundLeap(float vy){
        if(float.IsFinite(vy))vault=Math.Clamp(Abs(vy),0,24f);
    }
    protected void GroundWalk(float goalX,float speed,float accel=.4f,float jump=9f)
    {
        bool planted=Grounded;
        Grounded=false;GroundImpact=0;
        int width=Index switch {0=>50,5=>38,_=>48};
        Vector2 foot=NPC.Bottom-new Vector2(width/2,SoleHeight);
        Vector2 initial=foot;
        var v=NPC.velocity;
        if(planted)v.Y=0;
        speed=Math.Clamp(Abs(speed),0,30);
        accel=Math.Clamp(Abs(accel),.05f,5);
        float aim=Math.Clamp((goalX-C.X)*.154f,-speed,speed);
        float grip=accel*(planted?1:.76f)*(Math.Sign(aim)*v.X<0?1.62f:1);
        v.X+=Math.Clamp(aim-v.X,-grip,grip);
        if(vault>0&&planted){v.Y=-vault;planted=false;}
        vault=0;
        v.Y=Math.Clamp(v.Y+HeelGravity,-25f,27f);
        bool through=P.Y>NPC.Bottom.Y+87&&v.Y>=0;
        float descent=v.Y;
        // Compute step correction in a local vector. It is applied exactly
        // once, later, by UpdateNPC's regular integration.
        if(planted&&v.Y>=0&&Abs(v.X)>.02f){
            float step=1,off=0;
            Collision.StepUp(ref foot,ref v,width,SoleHeight,ref step,ref off,1,!through);
        }
        bool sealedIn=Collision.SolidCollision(foot,width,SoleHeight);
        if(sealedIn&&footAir<20){
            // Bad spawn overlap, not a movement mode. Search the immediate
            // cellar ceiling for the nearest support on the way out.
            for(int d=2;d<=64;d+=2){
                var probe=foot-X(0,d);
                if(Collision.SolidCollision(probe,width,SoleHeight))continue;
                foot=probe;sealedIn=false;v.Y=0;
                break;
            }
        }
        if(sealedIn){v.Y=P.Y<C.Y-40?-12:12;v.X*=.85f;}
        Vector2 stride=v;
        if(!sealedIn){
            // Larger vertical strikes are substepped so a 16 px platform
            // cannot be skipped even by a fast late-game landing.
            int cuts=(int)Ceiling(Max(Abs(v.X),Abs(v.Y))/7f);
            cuts=Math.Clamp(cuts,1,5);
            Vector2 little=v/cuts;
            for(int n=0;n<cuts;n++){
                var slope=Collision.SlopeCollision(foot,little,width,SoleHeight,HeelGravity,through);
                foot=new Vector2(slope.X,slope.Y);
                var seek=new Vector2(slope.Z,slope.W);
                var next=Collision.TileCollision(foot,seek,width,SoleHeight,through,through);
                foot+=next;
                if(Abs(next.X-little.X)>.01f)little.X=0;
                if(little.Y>=0&&next.Y<little.Y-.001f){Grounded=true;little.Y=0;}
                else if(little.Y<0&&next.Y>little.Y+.001f)little.Y=0;
            }
            if(v.Y>=0&&!Grounded){
                var test=Collision.TileCollision(foot,X(0,1.05f),width,SoleHeight,through,through);
                if(test.Y<1.04f){Grounded=true;foot.Y+=test.Y;}
            }
            stride=foot-initial;
            if(Grounded){
                if(!planted&&descent>1.54f)GroundImpact=descent;
                if(Abs(v.X)>1&&Abs(stride.X)<.16f&&Abs(goalX-C.X)>23&&jump>0){
                    hoofStuck++;
                    stride.Y=-Math.Clamp(jump+Min(7,hoofStuck*1.5f),5,19);
                    Grounded=false;
                }else if(Abs(stride.X)>.16f)hoofStuck=0;
            }
        }
        footAir=Grounded?0:Math.Min(1200,footAir+1);
        NPC.velocity=stride;
        if(Authority&&(Grounded!=planted||GroundImpact>0))NPC.netUpdate=true;
    }
}
