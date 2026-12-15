using System;
using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

// Pose follows the actual shoulders, never the converse. The walk observes
// Player.direction directly for checks and timing. No limb state is saved,
// sent or advanced by drawing; high frame rates cannot shorten the transfer.
public sealed partial class ShoreHand
{
    float elbow,wrist,cord,cordSpeed,leafGap;
    int carried=-1,poseStep=-1;
    Vector2 former;
    internal float Reach=>poseStep<0?Player.direction:elbow;
    internal float Drift=>poseStep<0?Player.direction:cord;
    internal float Gap=>poseStep<0?Record.Count/(float)ShoreWalk.ShadeTime:leafGap;
    internal Vector2 HandOffset
    {
        get{
            // Clay is transferred above the hairline. The other hand is
            // kept low for writing, lamps and the kite reel.
            float x=Reach,k=1-x*x;
            return carried is 3 or 4?new Vector2(33*Sin(x*PI*.5f),-4-43*ShoreWalk.Ease(k))
                                    :new Vector2(19*x,-4-11*k);
        }
    }
    internal Vector2 KilnStart=>carried==3&&poseStep==2?former:Player.Center+HandOffset-new Vector2(0,4);
    static void TrackGrip(float target,ref float value,ref float speed,float stiffness,float damping)
    {
        speed=damping*speed+(target-value)*stiffness;
        value=Math.Clamp(value+speed,-1,1);
        if(Abs(value-target)+Abs(speed)<.001f){value=target;speed=0;}
    }
    void Lower(){carried=poseStep=-1;leafGap=wrist=cordSpeed=0;}
    void Shoulder(bool client)
    {
        int kind=Page>=0?Page:Worn;
        if(kind<0||Player.dead){if(poseStep>=0)Lower();return;}
        float face=Player.direction<0?-1:1;
        if(carried!=kind||poseStep<0){
            Lower();carried=kind;
            elbow=cord=face;
            former=Player.Center+new Vector2(face*19,-8);
        }
        if(Page==3&&Stage==2&&poseStep!=2){
            former=Player.Center+HandOffset-new Vector2(0,4);
        }
        poseStep=Stage;
        if(kind is 3 or 4)TrackGrip(face,ref elbow,ref wrist,.034f,.628f);
        else TrackGrip(face,ref elbow,ref wrist,.085f,.535f);
        TrackGrip(elbow,ref cord,ref cordSpeed,.048f,.645f);
        if(Page!=15||Stage<3)leafGap=0;
        else if(Stage==4)leafGap=1;
        else{
            // The owner gets an authoritative sample every 12 ticks. Ease
            // the shutters between those samples, never unlock them locally.
            float measured=Math.Clamp(Record.Count/(float)ShoreWalk.ShadeTime,0,1);
            leafGap+=Math.Clamp(measured-leafGap,-.064f,.049f);
            if(!client)leafGap=measured;
        }
    }
}
