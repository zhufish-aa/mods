using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;

namespace Aftertides;

public abstract partial class SeaWarden
{
    // The armoured collar is the joint in pose 2. The receiver and the
    // suspended brass bell stay on the hull. Only the tube elevates.
    bool Training => (Pattern is Move.Broadside or Move.Toll or Move.Siege) && (Phase is Step.Warn or Step.Strike);
    bool Battery => Pattern is Move.Broadside or Move.Siege;
    Vector2 Trunnion => Battery ? new(132,54) : new(83,42);
    Vector2 Bearing
    {
        get {
            Vector2 offset=Battery ? new(49*facing,11) : new(30*facing,4);
            return offset.RotatedBy(NPC.rotation);
        }
    }

    // After aiming, the spread follows the same locked direction even if
    // the player turns around. Settle on the next angle before each shot.
    float Elevation
    {
        get {
            float neutral = NPC.rotation;
            float pitch = Atan2(Dir.Y*facing,Dir.X*facing);
            int interval = Battery ? 17 : 18;
            float spread = (MathHelper.Clamp(StrikeTime/(float)interval,0,Battery ? 3 : 2)-1)*
                (Battery ? .14f : .182f)*facing;
            if (Pattern==Move.Siege)
                spread=LastStand ? MathHelper.SmoothStep(0,-.29f*facing,System.Math.Clamp((StrikeTime-9)/16f,0,1)):0;
            float t = MathHelper.SmoothStep(0,1,MathHelper.Clamp((T-Setup)/(float)(Warn-9),0,1));
            return MathHelper.Lerp(neutral,pitch+spread,t);
        }
    }
    Vector2 TubeAxis => new Vector2(facing,0).RotatedBy(Elevation);
    float Slide
    {
        get {
            if (Phase!=Step.Strike) return 0;
            int tick=StrikeTime%(Pattern==Move.Siege ? 31 : Battery ? 17 : 18);
            if (tick==0 || tick>10 || StrikeTime>(Battery ? 76 : 52)) return 0;
            float k=1-(tick-1)/10f;
            return k*k*(Pattern==Move.Siege ? 9:Battery ? 6 : 3);
        }
    }
    Vector2 Tip => NPC.Center+Bearing+TubeAxis*((Battery ? 25 : 16)-Slide);

    // The cutlass is a separate rigid part of the existing drawn pose.
    // Rotate about the brass guard. The same swing drives Draw in cutlass.py.
    float BladeAngle {
        get {
            if (Pattern==Move.Cleave)
                return StrikeTime switch {
                    0=>-1.18f, 1=>-.91f, 2=>-.47f, 3=>-.04f,
                    4=>.32f, 5=>.51f, 6=>.39f, 7=>.24f, 8=>.1f, _=>0
                };
            return Atan2(Dir.Y*facing,Dir.X*facing)-NPC.rotation+.25f;
        }
    }

    void DrawHull(SpriteBatch b,Texture2D art,Rectangle src,Vector2 at,Color light,SpriteEffects flip)
    {
        bool steel=Kind==KeeperKind.Captain && Pose==5;
        if (!Training && !steel) {
            b.Draw(art,at,src,light,NPC.rotation,src.Size()*.5f,1,flip,0);
            return;
        }
        // Draw the solid support under the tube, including a few pixels
        // of overlap at the hinge. All pieces use unscaled original texels.
        int edge=Battery ? 134 : 84;
        int depth=Battery ? 62 : 46;
        void Fixed(int x,int y,int w,int h)
        {
            var rect=new Rectangle(x,src.Y+y,w,h);
            var pivot=new Vector2(src.Width*.5f-x,src.Height*.5f-y);
            if (facing<0) pivot.X=w-pivot.X;
            b.Draw(art,at,rect,light,NPC.rotation,pivot,1,flip,0);
        }
        if(steel) {
            const int hinge=65,topOfSteel=39,belowSteel=55;
            Fixed(0,0,hinge,src.Height);
            Fixed(hinge,0,src.Width-hinge,topOfSteel);
            Fixed(hinge,belowSteel,src.Width-hinge,src.Height-belowSteel);
            var blade=new Rectangle(hinge,src.Y+topOfSteel,src.Width-hinge,belowSteel-topOfSteel);
            Vector2 grip=new Vector2(17.5f*facing,6.5f).RotatedBy(NPC.rotation);
            b.Draw(art,at+grip,blade,light,NPC.rotation+BladeAngle*facing,
                new Vector2(facing<0 ? blade.Width+.5f : -.5f,10.5f),1,flip,0);
            return;
        }
        Fixed(0,0,edge,src.Height);
        Fixed(edge,depth,src.Width-edge,src.Height-depth);
        int cut=Battery ? 126 : 80;
        int top=Battery ? 44 : 37;
        var tube=new Rectangle(cut,src.Y+top,src.Width-cut,depth-top);
        Vector2 joint=Trunnion-new Vector2(cut,top);
        if (facing<0) joint.X=tube.Width-joint.X;
        b.Draw(art,at+Bearing-TubeAxis*Slide,tube,light,Elevation,joint,1,flip,0);
    }
}
