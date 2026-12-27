using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Audio;
using Terraria.ModLoader;
using static System.MathF;
namespace Aftertides;

// A spell is a score of moving ribbons and illuminated knots, not a glowing sprite over an unrelated hitbox.
// AI builds it in world space; the dedicated server does not request art. Collision and drawing then read
// the very same edges. Negative width denotes a decorative strand and can never hurt an NPC.
public abstract partial class WakeFigure : ModProjectile
{
    struct Ribbon { internal Vector2 A,B; internal float Width; internal int Dye; internal bool TipFirst; }
    struct Knot { internal Vector2 At; internal float Angle,Scale; internal int Dye; }
    struct Plaque { internal int Id;internal Vector2 At,Scale;internal float Angle,Fade;internal bool Face; }
    // A sparse index keeps the 16 rigid shapes static and stores five extra drawings for each
    // of the 32 moving motifs. The first 48 cells always work as a still, including in quiet mode.
    static readonly sbyte[] motion={
        0,1,2,3,4,5,-1,6,7,8,9,10,11,12,13,14,
        -1,15,-1,16,17,18,19,-1,20,-1,21,-1,22,-1,-1,23,
        -1,24,25,26,27,28,-1,29,-1,-1,-1,30,-1,-1,-1,31
    };
    // Low-effects mode retains a small readable emblem instead of covering a busy encounter
    // with the large panels. None of these choices change the contact geometry.
    static readonly byte[] quietMark={
        3,7,29,9,10,11,12,30,35,37,19,20,39,40,23,44,
        4,6,18,13,31,14,15,16,18,41,38,31,21,0,46,2
    };
    Plaque[] relief;
    int panels;
    Ribbon[] ribbons;
    Knot[] knots;
    int count,gems,lit;
    Vector2[] drift;
    int tail;
    Vector2 low,high,eye,impact;
    protected int Slot=>(int)Projectile.ai[0];
    protected int Node=>Slot/4;
    protected Vector2 Origin,Focus,D,N;
    protected float U,Opacity;
    protected int Frame,Verse;
    protected Vector2 FirstTip => gems > 0 ? knots[0].At : Focus;
    protected bool HasInk=>lit>0;
    public override string Texture=>"Aftertides/Assets/Armory/Ciphers";
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanDamage()=>lit==0 ? false : null;
    protected static float Sat(float value)=>Math.Clamp(value,0f,1f);
    protected static float Ease(float value){float x=Sat(value);return x*x*(3-2*x);}
    protected static float Window(float v,float begin,float end)=>Sat((v-begin)/(end-begin));
    protected static Vector2 Ray(float a)=>new(Cos(a),Sin(a));
    protected static Vector2 Side(Vector2 v)=>new(-v.Y,v.X);
    protected static Vector2 L(Vector2 a,Vector2 b,float t)=>Vector2.Lerp(a,b,Sat(t));
    protected Vector2 At(float along,float across=0)=>Origin+D*along+N*across;
    protected Vector2 There(float along,float across=0)=>Focus+D*along+N*across;
    protected void Prepare(int frame,Vector2 sight,Vector2 forward)
    {
        ribbons??=new Ribbon[104];knots??=new Knot[12];
        low=new Vector2(float.MaxValue);high=new Vector2(float.MinValue);
        count=gems=lit=panels=0;
        eye=Origin=sight;
        D=forward.SafeNormalize(Vector2.UnitX);N=Side(D);
        Frame=frame;
        U=Sat((frame-1f)/Max(1,Spec.Duration-1));
        Opacity=1;
        // One contact per note, regardless of how many luminous strokes overlap a target.
        // Each attack has one, two or (for the three actual triplets) three notes.
        int repeats=Slot is 42 or 50 or 62?2:1;
        int v=Spec.Repeat<=0?0:Math.Min(repeats,(frame-1)/Spec.Repeat);
        if(frame==1||Verse!=v){
            Array.Clear(Projectile.localNPCImmunity);
            // A new note may start on another bank. Do not draw a phantom cut between them.
            if((Slot&1)==0)tail=0;
        }
        Verse=v;
    }
    protected void Thread(Vector2 a,Vector2 b,float width=13,int dye=0,bool tipFirst=false)
    {
        if(count>=ribbons.Length||width==0)return;
        if((a-b).LengthSquared()<.01f)b.X+=.15f;
        ribbons[count++]=new Ribbon{A=a,B=b,Width=width,Dye=dye,TipFirst=tipFirst};
        if(width<=0)return;
        ++lit;
        Vector2 pad=new(width);
        low=Vector2.Min(low,Vector2.Min(a,b)-pad);
        high=Vector2.Max(high,Vector2.Max(a,b)+pad);
    }
    protected void Pin(Vector2 point,float size=1f,float angle=0,int dye=0,float width=0)
    {
        if(gems<knots.Length)knots[gems++]=new Knot{At=point,Scale=size,Angle=angle,Dye=dye};
        if(width>0)Thread(point-new Vector2(1,0),point+new Vector2(1,0),width,dye);
    }
    // Enamel silhouettes sit behind or on the moving edge. They never broaden the damage path.
    protected void Seal(int id,Vector2 center,float w,float h,float angle=0,float fade=.76f,bool face=false)
    {
        if(w<2||h<2||fade<.01f)return;
        relief??=new Plaque[12];
        if(panels>=relief.Length)return;
        relief[panels++]=new Plaque{Id=id,At=center,Scale=new Vector2(w/64,h/64),Angle=angle,Fade=fade,Face=face};
    }
    protected void Sheath(int id,Vector2 a,Vector2 b,float height,float fade=.80f,bool face=true)
    {
        var d=b-a;
        Seal(id,(a+b)*.5f,d.Length()*1.085f,height,d.ToRotation(),fade,face);
    }
    // Large shapes use a full, hand-drawn field rather than stretching the small animated motif.
    protected void Cameo(int id,Vector2 center,float w,float h,float angle=0,float fade=.74f,bool face=true)
        =>Seal(48+id,center,w,h,angle,fade,face);
    protected void Band(int id,Vector2 a,Vector2 b,float height,float fade=.79f,bool face=true)
        =>Sheath(64+id,a,b,height,fade,face);
    void Enamel(SpriteBatch b,Vector2 screen,float alpha,bool face,bool quiet)
    {
        if(panels==0)return;
        Texture2D atlas=null,chased=null;
        for(int j=0;j<panels;j++){
            ref var p=ref relief[j];
            if(p.Face!=face||quiet&&p.Fade<.5f)continue;
            int id=p.Id;
            Vector2 inkSize=p.Scale;
            if(id>=48&&quiet){
                id=quietMark[id-48];
                float major=Max(inkSize.X,inkSize.Y);
                if(major>1.22f)inkSize*=1.22f/major;
                // Do not leave a one-pixel-wide squashed miniature inside a beam.
                inkSize=Vector2.Max(inkSize,new Vector2(.39f));
            }
            if(id>=48) {
                chased??=Ink.Art("Armory/Chased");
                int part=id-48,srcH=part>=16?64:256;
                int y0=part>=16?1024+(part-16)/4*64:part/4*256;
                var clip=new Rectangle((part%4)*256+1,y0+1,254,srcH-2);
                if(Slot==12&&id==48&&CueSkin.Fan(Projectile,chased,p.At-screen,clip,p.Fade*alpha,p.Angle,
                    new Vector2(127,srcH*.5f-1),new Vector2(p.Scale.X*.25f,p.Scale.Y*64f/srcH)))continue;
                if(Slot==44&&id==67&&CueSkin.Braid(Projectile,chased,p.At-screen,clip,p.Fade*alpha,p.Angle,
                    new Vector2(127,srcH*.5f-1),new Vector2(p.Scale.X*.25f,p.Scale.Y*64f/srcH)))continue;
                b.Draw(chased,p.At-screen,clip,Color.White*(p.Fade*alpha),p.Angle,
                    new Vector2(127,srcH*.5f-1),new Vector2(p.Scale.X*.25f,p.Scale.Y*64f/srcH),SpriteEffects.None,0);
                continue;
            }
            atlas??=Ink.Art("Armory/Repousse");
            int cell=motion[id];
            if(cell>=0&&!quiet&&atlas.Height>=1344){
                int tempo=id switch {2 or 20 or 21 or 36 or 39 or 43=>3,3 or 7 or 9 or 10 or 12 or 19 or 24 or 37=>5,_=>4};
                int pose=((Frame-1)/tempo+j)%6;
                if(pose>0)id=48+(pose-1)*32+cell;
            }
            int x=id%8*64,y=id/8*64;
            if(Slot==44&&p.Id is (67 or 13)&&CueSkin.Braid(Projectile,atlas,p.At-screen,
                new Rectangle(x+1,y+1,62,62),p.Fade*alpha,p.Angle,new Vector2(31),inkSize))continue;
            b.Draw(atlas,p.At-screen,new Rectangle(x+1,y+1,62,62),Color.White*(p.Fade*alpha),
                p.Angle,new Vector2(31),inkSize,SpriteEffects.None,0);
        }
    }
    protected void Arc(Vector2 c,float rx,float ry,float angle,float start,float span,float width,int dye=0,int steps=11)
    {
        // Large arcs use shorter chords; small ones retain their deliberately cut-glass shape.
        if(steps>=10)steps=Math.Clamp((int)Ceiling(Max(rx,ry)*Abs(span)/31f),steps,30);
        Vector2 x=Ray(angle)*rx,y=Side(Ray(angle))*ry;
        Vector2 old=c+x*Cos(start)+y*Sin(start);
        for(int k=1;k<=steps;k++){
            float a=start+span*k/steps;
            Vector2 p=c+x*Cos(a)+y*Sin(a);
            Thread(old,p,width,dye);old=p;
        }
    }
    protected void Ring(Vector2 c,float radius,float width,int dye=0,int steps=13)
        =>Arc(c,radius,radius,0,0,Tau,width,dye,steps);
    protected void Bend(Vector2 a,Vector2 control,Vector2 b,float width,int dye=0,int steps=7)
    {
        Vector2 old=a;
        for(int k=1;k<=steps;k++){
            float w=k/(float)steps,t=1-w;
            var p=a*(t*t)+control*(2*w*t)+b*(w*w);
            Thread(old,p,width,dye);old=p;
        }
    }
    protected void Flower(Vector2 c,float radius,int petals,float spin,float width,int dye=0)
    {
        // Two curves meet with a common tangent at each tip. A polar cosine gave large
        // flowers a pointed polygon silhouette, especially on the moth's third wingbeat.
        int pieces=radius<75?4:petals>5?6:7;
        for(int j=0;j<petals;j++) {
            float a=spin+j*Tau/petals;
            Vector2 axis=Ray(a),edge=c+axis*radius,side=Side(axis)*(radius*2.36f/petals);
            Vector2 before=c+Ray(a-PI/petals)*(radius*.38f),after=c+Ray(a+PI/petals)*(radius*.38f);
            Bend(before,edge-side,edge,width,dye,pieces);
            Bend(edge,edge+side,after,width,dye,pieces);
        }
    }
    protected void Finish()
    {
        RecordPulse();
        if(gems==0){tail=0;return;}
        drift??=new Vector2[6];
        var p=knots[0].At;
        if(Frame==1||tail>0&&Vector2.DistanceSquared(drift[0],p)>120*120)tail=0;
        if(tail>0)Array.Copy(drift,0,drift,1,Math.Min(tail,drift.Length-1));
        drift[0]=p;tail=Math.Min(drift.Length,tail+1);
        if(!Main.dedServ&&!Glass.Quiet)Lighting.AddLight(p,(Slot==80?new Vector3(1,.47f,.12f):Slot==82?new Vector3(.1f,.61f,.84f):Atlas.Data[Node].Pearl.ToVector3())*(.20f*Glass.Flash*Opacity));
    }
    public override bool? Colliding(Rectangle projHitbox,Rectangle targetHitbox)
    {
        if(lit==0||targetHitbox.Right<low.X||targetHitbox.Left>high.X||
           targetHitbox.Bottom<low.Y||targetHitbox.Top>high.Y)return false;
        Vector2 topLeft=new(targetHitbox.X,targetHitbox.Y),size=new(targetHitbox.Width,targetHitbox.Height);
        for(int i=0;i<count;i++) {
            ref var r=ref ribbons[i];
            if(r.Width<=0)continue;
            float touch=0;
            if(Collision.CheckAABBvLineCollision(topLeft,size,r.A,r.B,r.Width,ref touch))
                return Collision.CanHitLine(eye,1,1,topLeft,targetHitbox.Width,targetHitbox.Height);
        }
        return false;
    }
    public override void OnHitNPC(NPC target,NPC.HitInfo hit,int damageDone)
    {
        if(!ValidFigure)return;
        impact=target.Center;
        // Pick the contact on the closest active strand. The first decorative knot can be on
        // the opposite end of a broad fan and is not necessarily where this NPC was touched.
        float best=float.MaxValue;
        float tilt=D.ToRotation();
        bool followEdge=Crest.Has(Slot) || SwellSlots.Has(Slot) || ShoalSlots.Has(Slot) || BreakwaterSlots.Has(Slot) || (Slot&1)==0 || FlareSlots.Has(Slot) || Slot is 31 or 47 or 49 or 53 or 67 || WakeTrace.IsJet(Slot) || WakeTrace.IsImpact(Slot) || WakeTrace.IsRush(Slot); // follow the actual striking segment
        var box=target.Hitbox;
        Vector2 corner=new(box.X,box.Y),size=new(box.Width,box.Height);
        for(int j=0;j<count;j++){
            ref var r=ref ribbons[j];if(r.Width<=0)continue;
            var d=r.B-r.A;
            var at=r.A+d*Sat(Vector2.Dot(target.Center-r.A,d)/Max(.001f,d.LengthSquared()));
            float dist=Vector2.DistanceSquared(at,target.Center);
            if(dist>=best)continue;
            if(followEdge){
                // A close but untouched parallel rib is not the striking edge. Check again
                // only on a confirmed hit, not for every trial collision in a crowd.
                float along=0;
                // A minion has a single swept edge. Keep the tip even if the
                // enemy's contact box differs from its normal hitbox after a hit.
                if(!AnimatedPet && !Collision.CheckAABBvLineCollision(corner,size,r.A,r.B,r.Width,ref along)){
                    // WakeFriend.Colliding also accepts a round end cap
                    // entering an NPC. Mirror that test for the spark only.
                    if(!Crest.Pet(Slot) || !(Lead.Lip(r.A,r.Width,corner,corner+size) ||
                                             Lead.Lip(r.B,r.Width,corner,corner+size)))continue;
                }
                tilt=d.LengthSquared()>5?d.ToRotation():D.ToRotation();
                // Only Sweep enumerates from the tip. Roll, the hot wake
                // and the rabbit's foot strike already point away from the source.
                if(r.TipFirst && Crest.Pet(Slot) && d.LengthSquared()>.01f)tilt=(-d).ToRotation();
            }
            if(Slot==27 && !AnimatedPet){
                if(!SounderStruck(corner,size,r.A,r.B,r.Width))continue;
                // School.Sweep stores the spine from its metal tip to the mouth.
                if(d.LengthSquared()>.01f)tilt=(-d).ToRotation();
            }
            best=dist;
            impact=AnimatedPet?at:Vector2.Clamp(at,target.position,target.position+target.Size);
        }
        if(Crest.Has(Slot)){CrestContact(impact,tilt);return;}
        if(WakeTrace.IsFluxSlot(Slot)){OnFluxContact(target,impact);return;}
        if(SwellSlots.Has(Slot)){SwellContact(impact,tilt);return;}
        if(ShoalSlots.Has(Slot)){ShoalContact(impact,tilt);return;}
        if(BreakwaterSlots.Has(Slot)){BreakwaterContact(impact,tilt);return;}
        if(FlareSlots.Has(Slot)){FlareContact(impact,tilt);return;}
        if(TempestSlots.Has(Slot)){
            if(Slot==22)target.AddBuff(BuffID.Frostburn,184);
            if(Slot==31)target.AddBuff(BuffID.Poisoned,120);
            if(Slot==47)target.AddBuff(BuffID.OnFire3,148);
            TempestContact(impact,tilt);
            return;
        }
        if(Slot==67||WakeTrace.IsBreaker(Slot)){
            if(Slot==64)target.AddBuff(BuffID.Ichor,110);
            BreakContact(impact,tilt);return;
        }
        if(this is WakeTrace trace && trace.PlayContact(impact,tilt))return;
        WakeImpacts.Add(impact,Ray(tilt),Slot,hit.Crit,0,target.whoAmI);
    }
    protected virtual void OnFluxContact(NPC target,Vector2 at){}
    protected virtual bool DrawCustomVFX(Vector2 camera,float ink,bool quiet)=>false;
    protected virtual void DrawBody(SpriteBatch batch,float alpha){}
}
