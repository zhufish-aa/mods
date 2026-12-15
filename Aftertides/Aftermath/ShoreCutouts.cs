using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using static System.MathF;
using static Aftertides.ShorePrint;
namespace Aftertides;

// Alpha silhouettes use the same point-filtered art batch as the world.
// Light, brushed paths and particles are queued for the shared TideFX pass.
// This view is a value type; it owns no render target or particle collection.
internal readonly partial struct ShoreInk
{
    readonly SpriteBatch b;
    readonly float t,alpha;
    readonly bool quiet;
    static readonly Spectrum Sea   = new(new(16,43,70),new(38,233,213),new(237,255,250));
    static readonly Spectrum Honey = new(new(56,26,48),new(255,171,54),new(255,250,220));
    static readonly Spectrum Cold  = new(new(21,29,70),new(88,188,255),new(241,251,255));
    static readonly Spectrum Coral = new(new(53,24,49),new(255,99,123),new(255,240,225));
    static readonly Spectrum Green = new(new(11,44,54),new(114,244,153),new(245,255,226));
    readonly Spectrum tone;
    internal ShoreInk(SpriteBatch batch,int i,float clock,float opacity)
    {
        b=batch;t=clock;alpha=opacity;quiet=Glass.Quiet;
        tone=i switch{
            0 or 10 or 12 or 19=>Sea,
            2 or 5 or 9 or 13 or 16=>Cold,
            7 or 15=>Green, 8 or 14=>Coral, _=>Honey
        };
    }
    static Vector2 D(float a)=>new(Cos(a),Sin(a));
    static Vector2 X(float x)=>new(x,0);
    static Vector2 Y(float y)=>new(0,y);
    static float Unit(float f)=>Math.Clamp(f,0,1);
    static float Quint(float f)=>VFXEasing.EaseInOutQuint(Unit(f));
    static float Rise(float f)=>VFXEasing.EaseOutExpo(Unit(f));

    void Cel(ShorePrint name,Vector2 p,float scale=1,float angle=0,float strength=1,bool flip=false,Color? tint=null,float pivot=16)
    {
        if(scale<=.01f||strength<=.005f)return;
        int n=(int)name;
        var src=new Rectangle((n%8)*32,(n/8)*32,32,32);
        b.Draw(Ink.Art("Aftermath/Wharf"),new Vector2(Round(p.X),Round(p.Y)),src,
            (tint??Color.White)*(alpha*Unit(strength)),angle,new Vector2(16,pivot),scale,
            flip?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
    void Wash(Sigil shape,Vector2 p,float width,float height,float angle,Spectrum c,float a,float scroll=0,float loss=0,bool polar=false)
    {
        if(width<1||height<1||a*alpha<.006f)return;
        TideFX.Stamp(shape,p,new(width,height),angle,c,Unit(alpha*a)*Glass.Flash,scroll,Unit(loss),polar);
    }
    void Lamp(Vector2 p,Spectrum c,float diameter,float strength=.58f)
    {
        Wash(Sigil.SoftGlow,p,diameter,diameter*.82f,0,c,strength*.46f,t*.21f);
        Wash(Sigil.ImpactStar,p,diameter*.60f,diameter*.81f,.14f*Sin(t*2.4f),c,strength,t*.33f);
    }
    // A cord is solved from the real endpoints, including gravity slack.
    // The shared path material tapers it; there is no chain of dot sprites.
    void Cord(Vector2 head,Vector2 tail,Spectrum c,float slack,float width=5,float opacity=.65f,bool firm=false)
    {
        float len=Vector2.Distance(head,tail);
        if(len>1250||len<3)return;
        Span<Vector2> path=stackalloc Vector2[19];
        for(int n=0;n<path.Length;n++){
            float u=n/18f;
            path[n]=Vector2.Lerp(head,tail,u)+Y(slack*4*u*(1-u));
        }
        TideFX.Trail(path,width,c,alpha*opacity*Glass.Flash,t*.32f,0,firm);
    }
    void Band(Vector2 center,float radius,float a,float span,Spectrum tint,float width,float amount)
    {
        if(Abs(span)<.014f||radius<2)return;
        Span<Vector2> path=stackalloc Vector2[48];
        int n=Math.Clamp((int)(Abs(span)*radius/6),7,path.Length);
        for(int j=0;j<n;j++)path[j]=center+D(a+span*(1-j/(float)(n-1)))*radius;
        TideFX.Trail(path[..n],width,tint,alpha*amount*Glass.Flash,t*.58f);
    }
    void Eddy(Vector2 p,float phase,Spectrum c,float width=89)
    {
        float u=phase%1;
        float drift=.29f+.71f*Rise(u*.56f);
        Wash(Sigil.Foam,p,width*.65f,width*.16f,.032f*Sin(t*2),c,.31f,t*.14f);
        Wash(Sigil.TornRing,p,width*drift,width*.27f*drift,.06f*Sin(t*3),c,.65f*(1-Quint(u)),u,Quint(u)*.68f,true);
        if(!quiet)Wash(Sigil.SlashArc,p-Y(3),width*.62f,width*.17f,-.04f,c,.31f,-t*.32f,.20f);
    }
    void Signal(Vector2 p,Spectrum c)
    {
        float lift=3*Sin(t*3);
        Wash(Sigil.Crest,p,31,20,.03f,c,.4f,t*.4f);
        Cel(Notch,p-Y(27+lift),1.4f,PI);
        Lamp(p-Y(29+lift),c,10);
    }
    void Bearing(Vector2 p,Vector2 q,Spectrum c)
    {
        var d=q-p;
        if(d.LengthSquared()<300*300)return;
        d.Normalize();
        var pin=p+d*(69+3*Sin(3*t));
        Cel(Way,pin,1.18f,Atan2(d.Y,d.X)+.78f);
        Lamp(pin+6*d,c,13);
    }
    void Post(Vector2 p,float angle,Spectrum c)
    {
        Cel(PathPost,p,1.86f,angle);
        Lamp(p+D(angle-PI*.5f)*13,c,12);
    }
    void Hand(Vector2 clock,float angle,float radius,Spectrum c)
    {
        Cel(ClockNeedle,clock,radius/9.3f,angle+PI*.5f,pivot:19.5f);
        Lamp(clock+D(angle)*radius,c,11);
    }
    void Pole(Vector2 p,Spectrum c)
    {
        Cel(SignalFlag,p+X(12)-Y(18),1.84f,.028f*Sin(t*3));
        Lamp(p-Y(36),c,11);
    }
    void Timepiece(Vector2 p,float ratio,Spectrum c)
    {
        Cel(Pocket,p,1.6f);
        Hand(p+Y(2),ratio*Tau-PI*.5f,11,c);
    }
    // These are alpha cels. Material response and light remain in the
    // shared world queue; the new subjects do not own an effect or batch.
    int Cell(float hz=7,int frames=8)=>(int)(t*hz)%frames;
    void Life(int row,int frame,Vector2 point,float k=1,float turn=0,float opacity=1,bool mirror=false,
        float pivot=32,float widen=1)
    {
        if(k<=.01f||opacity<=.005f)return;
        var sheet=Ink.Art("Aftermath/ShoreLife");
        b.Draw(sheet,new Vector2(Round(point.X),Round(point.Y)),
            new Rectangle((frame&7)*64,row*64,64,64),
            Color.White*(alpha*Unit(opacity)),turn,new Vector2(32,pivot),
            new Vector2(k*widen,k),mirror?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
    void Tissue(BranchLaw law,Sigil shape,Vector2 p,float width,float height,float angle,
        Spectrum c,float gain,float effort=.51f,float cut=.04f,bool mirror=false)
    {
        if(width<1||height<1||gain*alpha<.006f)return;
        TideFX.Branch(law,shape,p,new(width,height),angle,c,Unit(alpha*gain)*Glass.Flash,
            t*.46f,Unit(cut),false,mirror,Unit(effort));
    }
    void Crab(Vector2 p,bool wave)
    {
        int frame=Cell(wave?10:4);
        float jump=wave?1.9f*Abs(Sin(t*5)):0;
        var loc=p-Y((wave?3:0)+jump);
        Life(wave?1:0,frame,loc,.95f);
        if(wave){
            var clapper=loc+new Vector2(16,frame<5?7:8);
            Tissue(BranchLaw.Bell,Sigil.Crest,clapper,22,10,.21f,Honey,.49f);
            Lamp(clapper,Honey,12);
        }
    }
    void Pendant(Vector2 p,bool red=false,float k=1)
    {
        float turn=.07f*Sin(t*2.8f+p.X*.01f);
        Life(red?8:7,Cell(8),p,k,turn);
        var heart=p+Y((red?-2:3)*k);
        Lamp(heart,red?Coral:Honey,15*k,.38f);
        Tissue(BranchLaw.Cinder,Sigil.Wick,heart,9*k,18*k,turn,red?Coral:Honey,.61f);
    }
    void FlyKite(Vector2 p,float k=1)
    {
        float turn=.09f*Sin(t*1.7f);
        var thread=p+D(turn+PI*.5f)*15*k;
        var end=thread+new Vector2(-15+6*Cos(t*3),27+3*Sin(t*2))*k;
        Cord(thread,end,Cold,6*k,4*k,.54f,true);
        Cel(Bow,end,1.14f*k,turn*3);
        Life(2,Cell(10),p,k,turn);
        if(!quiet)for(int side=-1;side<=1;side+=2){
            var tip=p+D(turn)*24*k*side;
            Tissue(BranchLaw.Pinion,Sigil.Feather,tip+Y(4*k),15*k,21*k,turn+side*.66f,
                Cold,.32f,.28f+.23f*Sin(t*4),.11f,side<0);
        }
    }
    void Vase(Vector2 p,float heat)
    {
        Life(3,Cell(5),p);
        Tissue(BranchLaw.Flint,Sigil.Crazing,p+Y(4),27,25,.15f,Honey,
            .62f*Quint(heat),heat,.42f*(1-heat));
        Lamp(p-X(4),Honey,16,.17f+.37f*heat);
    }
    void Ember(Vector2 p,float heat)
    {
        Life(4,Cell(8),p);
        var seed=p-Y(6+7*heat);
        float ignition=ShoreWalk.Ease(heat*5.5f);
        Tissue(BranchLaw.Cinder,Sigil.Wick,seed,10+14*heat,15+21*heat,
            .1f*Sin(7*t),Honey,.93f*ignition,heat,.13f*(1-heat));
        Lamp(seed,Honey,19+8*heat,.70f*heat);
        Lamp(p,Sea,15,.46f*(1-ignition));
    }
    void SnowDeer(Vector2 feet,int made,float k=1)
    {
        if(made<=0){Wash(Sigil.Foam,feet,42*k,12*k,0,Cold,.53f,t*.2f);return;}
        int frame=made==1?0:made==2?1:2+Cell(4,6);
        Life(5,frame,feet,k,pivot:57);
        if(made==3)Lamp(feet+new Vector2(6,-44)*k,Cold,10*k,.41f);
    }
    void Shoot(Vector2 p,int dir,float welcome=0)
        =>Life(6,Cell(6),p+X(dir*(12+5*welcome)),.75f+.16f*welcome,
            .035f*Sin(t*2)+dir*.28f*welcome,mirror:dir<0,pivot:52);
    // Bank the two halves around the drawn crease, not the bounding
    // rectangle. Use the same leaf for the front-of-player drawing pass.
    internal static ShorePrint Paper(float angle,float clock)
    {
        float turn=.88f*Sin(angle)+.12f*Sin(ShorePhrases.Round(clock,1537));
        return (ShorePrint)((int)Wing0+Math.Clamp((int)Round(8+8*turn),0,15));
    }
    void Plane(Vector2 p,float angle)
        =>Cel(Paper(angle,t),p,1.72f,angle+.55f);
    void Boat(Vector2 p,float k,Spectrum light)
    {
        var tex=Ink.Art("Passages/Skiff");
        int h=tex.Height/8,frame=(int)(t*8)%8;
        float scale=36*k/tex.Width;
        b.Draw(tex,p,new Rectangle(0,frame*h,tex.Width,h),Color.White*alpha,.036f*Sin(t*3),
            new Vector2(tex.Width*.5f,h*.80f),scale,SpriteEffects.None,0);
        Wash(Sigil.Foam,p+Y(5*k),52*k,13*k,0,light,.47f,t*.51f);
    }
    void Mote(Vector2 p,float k=1,bool mirror=false,float opacity=1)
    {
        if(opacity<=.004f)return;
        int cell=Cell(31);
        float turn=.10f*Sin(t*3);
        Life(11,cell,p,k,turn,opacity,mirror);
        var tail=p+new Vector2((mirror?-5:5)*k,(cell%4>1?9:8)*k);
        Lamp(tail,Honey,14*k,.72f*opacity);
    }
    static ShorePrint Tonehead(int pitch)=>pitch==0?BassNote:pitch==1?MiddleNote:HighNote;
    void Note(Vector2 p,int pitch,bool on)
    {
        Cel(Tonehead(pitch),p,on?1.56f:1.25f,on?-.10f:0,on?1:.91f,tint:on?Color.White:new Color(177,232,251));
        if(on)Lamp(p+new Vector2(-2,4),Honey,17);
    }
    void Plucked(Vector2 place,int pitch,ShorePhrases.Pluck n)
    {
        var at=place-Y(n.Raise);
        var eye=at+new Vector2(-2,4);
        float lift=n.Energy;
        Cel(Tonehead(pitch),at,1.25f+.31f*lift,n.Lean,.91f+.09f*lift,
            tint:Color.Lerp(new Color(177,232,251),Color.White,lift));
        Lamp(eye,Honey,14+6*n.Flash,.38f*lift+.46f*n.Flash);
        if(!quiet&&n.Ring>.01f){
            float lag=1-n.Ring;
            Wash(Sigil.SlashArc,eye-Y(2+lag*11),18+18*lag,10+11*lag,-.27f+lag*.7f,
                Cold,.51f*n.Ring,t*.59f,lag*.8f);
            Tissue(BranchLaw.Pinion,Sigil.Feather,eye+new Vector2(6+11*lag,-6-10*lag),
                9+6*lag,15+9*lag,.46f,Sea,.38f*n.Ring,n.Energy,lag);
        }
    }
    void Bloom(Vector2 p,float k=1)
    {
        Life(9,Cell(5),p,k,.05f*Sin(t*1.5f));
        Tissue(BranchLaw.Petal,Sigil.Petal,p+X(7*k)-Y(4*k),19*k,12*k,.4f,Coral,.39f);
        Lamp(p-Y(2*k),Coral,14*k,.41f);
    }
    void Letter(Vector2 p,float k=1)=>Life(10,Cell(5),p,k,.06f*Sin(2*t));
}
