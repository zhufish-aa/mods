using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.ShorePrint;
namespace Aftertides;

public sealed partial class ShoreBook
{
    public override void PostDrawTiles()
    {
        var h=Local;
        if(h==null||!h.Undisturbed)return;
        bool idle=h.Page<0&&!h.Finished&&h.EchoTime==0;
        bool subdued=idle&&Glass.Quiet&&!h.Yard.Focus;
        if(subdued&&!NearPost(h.Player.Center)&&!NearWindow(h.Player.Center))return;
        var p=h.Player;float t=Main.GlobalTimeWrappedHourly;
        float alpha=0;
        int site=idle?NearSite(p.Center,t,out alpha):-1;
        if(subdued){
            if(site is not (5 or 6 or 19))return;
            alpha*=ShoreWalk.Ease(((site==19?256:244)-Vector2.Distance(sites[site].A,p.Center))/64f);
            if(alpha<.01f)return;
        }
        if(site<0&&idle&&!Done(h.Worn))return;
        if(!Alive(p)||Busy(p))return;
        bool hand=(!idle||Done(h.Worn))&&p.HasItem(Terraria.ModLoader.ModContent.ItemType<TideAtlas>());
        if(!hand&&site<0)return;
        var b=Main.spriteBatch;
        b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Main.GameViewMatrix.TransformationMatrix);
        try{
            if(site>=0)PaintSite(b,Main.screenPosition,p.Center,t,site,alpha);
            if(hand)PaintShore(b,Main.screenPosition,h,t);
        }finally{b.End();}
    }
    internal static void PaintShore(SpriteBatch batch,Vector2 camera,ShoreHand h,float t)
    {
        bool coda=h.Page<0&&h.Finished;
        int id=h.Page>=0?h.Page:coda?h.EventPage:h.Worn;
        if((uint)id>=20)return;
        // The last souvenir either docks in the socket it will occupy
        // while worn, or yields to a different bookmark. No single-frame
        // vanish/reappearance between the signature and ordinary travel.
        bool showPin=coda&&!Glass.Quiet&&Done(h.Worn);
        bool dock=showPin&&id==h.Worn&&!ShoreHand.KeepsSite(id);
        float remain=!coda||dock?1:VFXEasing.EaseInOutQuint(Math.Clamp(h.Flash/55f,0,1));
        var art=new ShoreInk(batch,id,t,remain);
        if(h.Page>=0)art.Field(h,camera);
        else if(coda)art.Close(h,camera,id);
        else art.Follow(h,camera,id);
        if(h.SplashTime>0&&h.SplashPage==id)art.Afterglow(h,camera);
        if(showPin&&remain<1)new ShoreInk(batch,h.Worn,t,1-remain).Follow(h,camera,h.Worn);
    }
}

internal readonly partial struct ShoreInk
{
    // Accurate measurement is part of the puzzle. The engraved lens and
    // cardinal notches meet the true sampled radius, not the glow's falloff.
    void Ranging(Vector2 centre,float r,Spectrum c)
    {
        if(r<2){Signal(centre,c);return;}
        Wash(Sigil.RuneCircle,centre,2*r,2*r,t*.075f,c,.18f,t*.16f,.093f,true);
        Cel(ShorePrint.Compass,centre,.96f);
        // A fine etched band traces the actual metric at intersections,
        // independent of the silhouette of the ornamental rune artwork.
        for(int j=0;j<4;j++){
            float a=j*PI*.5f;
            Band(centre,r,a+.018f,PI*.5f-.042f,c,7.1f,.87f);
            // The wide dissolving cusp runs along the reading, never
            // displacing the physical star or its two measured candidates.
            float phase=a+(t*.56f)%(PI*.5f);
            Band(centre,r,phase-.39f,.39f,c,12,.40f);
            Cel(Notch,centre+D(a)*r,.95f,a+PI*.5f);
        }
    }
    // Construct two equal-priority hypotheses from just the public ranges.
    // A single tangent must never yield a NaN or two stamps in one spot.
    void Crossings(Vector2 a,Vector2 b,float r,float s)
    {
        var axis=b-a;float d=axis.Length();
        if(d<1||d>r+s+1||d<Abs(r-s)-1)return;
        axis/=d;
        float u=(r*r-s*s+d*d)/(2*d);
        float h=Sqrt(Max(0,r*r-u*u));
        var mid=a+axis*u;
        for(int sign=1;sign>=-1;sign-=2){
            var at=mid+new Vector2(-axis.Y,axis.X)*(sign*h);
            Cel(North,at,1.05f+.11f*Sin(t*3),-.14f*Sin(t*2));
            Lamp(at,Sea,14,.55f);
            if(h<9)break;
        }
    }
    void Dial(Vector2 p,int value,bool night)
    {
        var c=night?Cold:Honey;
        Cel(night?MoonDial:SunDial,p,2.46f);
        for(int j=0;j<7;j++){
            float a=j*Tau/7-PI*.5f;
            Cel(Notch,p+D(a)*31,j==0?1.65f:1.07f,a+PI*.5f);
        }
        Hand(p,value*Tau/7-PI*.5f,23,c);
        if(value==0)Lamp(p-Y(31),c,19);
    }
    void Wicket(Vector2 start,Vector2 end,Spectrum color)
    {
        float angle=Atan2(end.Y-start.Y,end.X-start.X);
        Cord(end,start,color,0,5,.5f,true);
        Post(start,angle-PI*.5f,color);Post(end,angle+PI*.5f,color);
    }
    void Beam(Vector2 lens,Vector2 q,Spectrum c,float intensity)
    {
        // A wide moving sheath and a tightly focused core meet at the lens.
        // Real endpoints are not inferred from the drawn sprite.
        if(!ShoreWalk.Close(lens,q,2200))return;
        Cord(q,lens,c,0,31,.37f*intensity,true);
        Cord(q,lens,c,0,8,.79f*intensity,true);
        Wash(Sigil.SharpSpark,lens,26,44,Atan2(q.Y-lens.Y,q.X-lens.X)-PI*.5f,c,.8f*intensity,t*.8f);
        Wash(Sigil.Foam,q,76,18,0,c,.68f*intensity,t*.51f);
    }
    void Cadence(Vector2 p,int age,Spectrum c,float radius)
    {
        if(age is <-12 or >21)return;
        if(age<0){
            float f=VFXEasing.EaseInCubic(1+age/12f);
            Wash(Sigil.Crest,p,radius*(1.3f-.64f*f),radius*(1.12f-.66f*f),t*.1f,c,.31f+.45f*f,t*.4f);
        }else{
            if(age<4)TideFX.Flash(p,radius*.76f,c,age,alpha*.66f*Glass.Flash);
            float f=Rise(age/19f);
            Wash(Sigil.TornRing,p,radius*f*1.28f,radius*f*.59f,.2f,c,.64f*(1-Quint(age/21f)),f,Quint(age/23f),true);
        }
    }
    internal void Field(ShoreHand h,Vector2 camera)
    {
        var w=h.Record;var view=h.View();int i=h.Page,s=w.Step;
        var p=view.P-camera;
        var hand=p+h.HandOffset;
        var a=w.A-camera;var z=w.B-camera;var third=w.C-camera;
        var sample=i switch {
            0 or 10=>s==0?view.Water:default,
            1 or 7 or 11=>view.Near,
            3=>s<2?view.Near:default,
            4=>s==0||w.Amount<35?view.Near:view.Water,
            5 or 17=>s==0?view.Near:default,
            15=>s==0?view.Near:s==1?view.Extra:default,
            19=>view.Near,
            _=>default
        };
        if(ShoreWalk.Found(sample))Signal(sample-camera,Honey);
        if(i==8){
            for(int dir=-1;dir<=1;dir+=2){
                var end=ShoreGround.Ray(view.P,dir,out bool blocked)-camera;
                // The camera projects its aperture up into view; beyond the
                // lens hood the ray coincides with the actual obstruction test.
                var root=p-Y(12);
                var lens=p-Y(31);
                var aperture=root+new Vector2(dir*18,-24);
                bool reaches=Abs(end.Y-root.Y)>24;
                var ray=blocked?Coral:Honey;
                if(reaches){
                    Cord(end,aperture,ray,0,9,.80f,true);
                    Cord(aperture,lens,ray,-3,7,.76f,true);
                }else Cord(end,lens,ray,-3,8,.80f,true);
                if(blocked)Cel(HalfPrint,end,1.05f,dir*.17f);
                else {Cel(ShorePrint.Corona,end,1.12f);Lamp(end,Honey,18);}
                if((w.Bits&(dir==-1?1:2))!=0)Cel(Seal,p+new Vector2(dir*27,-41),1.2f);
            }
            Cel(HalfPrint,p-Y(31),1.34f);
            Lamp(p-Y(31),Honey,12,.47f);
            return;
        }
        if(s==0){
            if(i is 2 or 6 or 9 or 12)Eddy(p+Y(22),.6f*t,tone,71);
            if(i is 13 or 14 or 16 or 18)Wash(Sigil.Crest,p,59,30,.07f,tone,.49f,t*.15f);
            return;
        }
        switch(i){
            case 0:{
                var water=ShoreGround.Swash(w.A)-camera;
                Bearing(p,water,Sea);Eddy(water+Y(2),w.Age%132/132f,w.CrabBeat?Honey:Sea);
                Crab(water-Y(16),w.CrabBeat);Cadence(water-Y(22),w.Age%132-56,Honey,47);
                if(Abs(a.X-p.X)<72)for(int side=-1;side<=1;side+=2)Post(water+X(side*64)-Y(13),0,Sea);
                break;
            }
            case 1:
                Pendant(a);Bearing(p,a,Honey);
                if(s==1){
                    for(int side=-1;side<=1;side+=2){
                        var next=a+new Vector2(64*side,-32);
                        Cord(next,a,Sea,6,5,.46f);Signal(next,Sea);
                    }
                }else{
                    Pendant(z);Cord(a,z,Honey,14);
                    var tip=z+new Vector2(Math.Sign(z.X-a.X)*64,32);
                    Cord(tip,z,Sea,6,5,.46f);Signal(tip,Sea);
                }
                break;
            case 2:{
                float span=Min(1,Abs(a.X-p.X)/112);
                var k=p+new Vector2(-h.Drift*(29+38*span+6*Cos(t*2.2f)),-38-49*span-4*Sin(t*3.4f)-21*(1-h.Drift*h.Drift));
                var spool=p-X(h.Reach*16)-Y(5+8*(1-h.Reach*h.Reach));
                Cord(k,spool,Cold,8,4,.71f,true);Cel(Bow,spool,.86f);FlyKite(k);
                if(s==1){
                    Pole(a+Y(20),tone);
                    for(int side=-1;side<=1;side+=2)Post(a+X(112*side),0,Sea);
                }else if(s==2){
                    var target=new Vector2(p.X,z.Y-40);
                    Wicket(target-X(47),target+X(47),Honey);
                    if(p.Y<=target.Y)Lamp(spool,Honey,18);
                }
                break;
            }
            case 3:{
                if(s==1){
                    float reach=ShoreWalk.Ease(w.Age/17f);
                    var blank=Vector2.Lerp(a-Y(13),hand-Y(4),reach)-Y(38*Sin(reach*PI));
                    Vase(blank,0);
                    break;
                }
                Bearing(p,z,Honey);
                var centre=z-Y(48);
                if(s==2&&w.Age<21&&ShoreWalk.Close(h.KilnStart,w.B,170)){
                    float lift=ShoreWalk.Ease(w.Age/21f);
                    var socket=h.KilnStart-camera;
                    var aim=Vector2.Lerp(socket,centre,lift)-Y(16*Sin(PI*lift));
                    if(!quiet)Pass(socket,centre,-13,lift,Honey,.48f,Quint(lift),12);
                    centre=aim;
                }
                Wash(Sigil.SmokePuff,centre+Y(14),48,23,0,Honey,.27f,t*.25f,.14f);
                Vase(centre,w.Kiln/150f);
                Wash(Sigil.RuneCircle,centre,64,64,t*.16f,tone,.27f,-t*.20f,.04f,true);
                int start=s==2?79:193;
                Band(centre,28,start/300f*Tau-PI*.5f,58/300f*Tau,Honey,9,.95f);
                var needle=D(w.Age%300/300f*Tau-PI*.5f);
                Cel(Clip,centre+needle*29,1.41f,Atan2(needle.Y,needle.X)+PI*.5f);
                Cadence(centre,w.Age%300-start,Honey,54);
                break;
            }
            case 4:
                Ember(hand,w.Amount/100);
                if(w.Amount<35)Bearing(p,a,Honey);
                break;
            case 5:{
                Bearing(p,a,Cold);SnowDeer(a+new Vector2(-29,21),s-1);
                float radius=w.Amount/w.SnowSpan*(s==1?11:s==2?8:6);
                var snow=p+new Vector2(h.Reach*(13+radius),21-radius);
                Cel(Snow,snow,radius/6.3f,view.P.X/13);
                break;
            }
            case 6:
                Pole(a+Y(14),s==3?Honey:Coral);
                if(s==3)Bearing(p,a,Sea);
                else for(int side=-1;side<=1;side+=2)Post(a+X(448*side),0,Honey);
                bool dock=s==3&&Abs(view.V.X)<=2.6f&&ShoreWalk.Close(view.P,w.A,80);
                Timepiece(p-Y(43),Math.Clamp(Abs(view.V.X)/12,0,1),dock?Honey:Cold);
                if(dock){
                    var stamp=p+new Vector2(19,-53+2*Sin(t*2.2f));
                    Cel(North,stamp,1.30f,.14f*Sin(t*2));Lamp(stamp,Honey,15,.73f);
                }
                break;
            case 7:
                Shoot(a,1);Eddy(a,t*.43f,Honey,41);
                if(s>=2) {
                    Shoot(z,-1);Eddy(z,t*.43f,Honey,41);Cord(a,z,Green,-27);
                    var middle=(a+z)*.5f;
                    var bud=w.GraftHead-camera+Y(10);
                    Shoot(bud,-1);Shoot(bud,1);Lamp(bud,Honey,16);
                    for(int sign=-1;sign<=1;sign+=2){
                        var q=sign<0?a:z;
                        float k=(t*.56f+(sign<0?0:.5f))%1;
                        var petal=Vector2.Lerp(q,bud,Quint(k))-Y(19*Sin(PI*k));
                        Wash(Sigil.Petal,petal,16,22,k*4,Green,.86f*Sin(PI*k),k);
                    }
                    if(ShoreWalk.Found(view.Near)&&Abs(sample.X-camera.X-middle.X)<=40)
                        Eddy(sample-camera,t*.56f,Honey,58);
                    Bearing(p,middle,Honey);
                }
                break;
            case 9:{
                Eddy(a+Y(18),t*.61f,Sea);
                if(s==1){
                    Plane(hand,-.2f);
                    var point=a-Y(320);
                    Bearing(p,point,Honey);
                    Wicket(point-X(240),point+X(240),Honey);
                    Lamp(point,Honey,14);
                }else{
                    var here=w.Plane-camera;
                    int n=Math.Clamp(w.Age+1,2,16);
                    Span<Vector2> trail=stackalloc Vector2[16];
                    for(int j=0;j<n;j++)trail[j]=w.PlaneAt(w.Age-j*2)-camera;
                    if(!quiet)TideFX.Trail(trail[..n],12,Cold,alpha*.60f*Glass.Flash,t*.55f);
                    var q=trail[0]-trail[1];
                    Bearing(p,here,Sea);
                    if(!ShoreParcelLayer.Front(h))Plane(here,Atan2(q.Y,q.X));
                    if(w.Age is >=120 and <=396)Wash(Sigil.RuneCircle,here,120,120,t*.21f,Honey,.41f,t*.31f,.08f,true);
                    Cadence(here,w.Age-120,Honey,72);
                }
                break;
            }
            case 10:CastWell(w,view,camera);break;
            case 11:
                Pendant(hand-Y(11));Eddy(a,t*.44f,Coral);
                if(s==3)Bearing(p,a,Honey);
                for(int n=0;n<s-1;n++){
                    var loc=(n==0?z:third)-Y(36+2*Sin(t*2+n));
                    Pendant(loc,true,.87f);
                }
                break;
            case 12:
                Pole(a+Y(21),Sea);
                if(s>1){
                    Pole(z+Y(21),Honey);
                    Bearing(p,s==2?a:z,s==2?Sea:Honey);
                    if(s==3){
                        var pace=w.Racer-camera;
                        Timepiece(pace-Y(51),w.Age/(float)Max(1,w.Count),Honey);
                        Cord(pace,z,Sea,-7);
                        Cadence(z,w.Age-w.Count,Sea,52);
                    }
                }else Timepiece(p-Y(52),w.Age/3600f,tone);
                break;
            case 13:{
                var staff=a-Y(79);
                b.Draw(Ink.Art("Aftermath/Ruler"),staff,new Rectangle(0,48,256,16),Color.White*(alpha*.73f),
                    0,new Vector2(128,8),new Vector2(.74f,2.27f),SpriteEffects.None,0);
                for(int n=0;n<5;n++){
                    bool sound=s==1&&n==w.CallIndex,answered=s==2&&n<w.Count;
                    var loc=staff+X((n-2)*32);
                    if(sound||answered){
                        loc+=Y(10*(1-w.Key(n)));
                        Note(loc,w.Key(n),sound);
                        if(sound)Cadence(loc,w.Age-(18+n*48),Cold,24);
                    }else Cel(Rest,loc,.87f);
                }
                Bearing(p,a,Honey);
                break;
            }
            case 14:{
                if(s==3){
                    var crown=w.RoseHead-camera;
                    Seam(a,crown,X(9*Sin(t*1.85f)),Green,.72f,10);
                    Bloom(crown);
                    Signal(a,Honey);
                    break;
                }
                Bloom(a);
                Wash(Sigil.RuneCircle,a,96,96,-t*.12f,Sea,.75f,t*.19f,.03f,true);
                // The torn artwork has a transparent margin; its apparent rim is
                // not a measurement. Tie actual knots at the two valid limits.
                Wash(Sigil.TornRing,a,621,621,t*.075f,tone,.24f,-t*.28f,.079f,true);
                for(int n=0;n<4;n++){
                    float turn=n*PI*.5f;
                    var dir=D(turn);
                    Cel(Bow,a+dir*48,1.00f,turn);
                    var rim=a+dir*240;
                    Cel(Twig,rim,1.4f,turn+PI*.5f);
                    Lamp(rim,Coral,16,.65f);
                    Band(a,240,turn-.20f*w.Hand,.22f*w.Hand,Coral,8,.79f);
                }
                Band(a,56,-PI*.5f,w.Amount*w.Hand,Honey,9,.93f);
                for(int j=0;j<5;j++){
                    float theta=j*Tau/5+t*.54f*w.Hand;
                    var here=a+D(theta)*94;
                    Cel(Way,here,1.10f,theta+w.Hand*PI*.5f+.78f);
                }
                Bearing(p,a,Sea);
                break;
            }
            case 15:Lodge(h,w,view,camera);break;
            case 16:
                Bearing(p,a,Honey);
                Ranging(a,w.Amount,Honey);
                if(s>1)Ranging(z,w.Extra,Sea);
                if(s==3)Ranging(third,w.Count,Cold);
                if(s>1)Crossings(a,z,w.Amount,w.Extra);
                break;
            case 17:{
                Eddy(a,.7f*t,Sea);Wicket(a-X(241),a+X(241),Cold);
                if(s==1){Cord(a-Y(128),a,Honey,0);Signal(a-Y(128),Honey);break;}
                var aim=new Vector2(z.X+w.LensX(view.P),a.Y);
                var ship=new Vector2(z.X+w.ShipX,a.Y-5+Sin(t*3)*2);
                bool lined=w.BeamAligned(view.P);
                var lamp=lined?Honey:Cold;
                Beam(z,aim,lamp,1);
                if(lined&&!quiet&&w.Age%12<3)
                    CustomParticleSystem.Ambient(0x5A1C0000+h.Player.whoAmI,aim,new Vector2(0,-1.25f),Sigil.Foam,lamp,3,1.92f,22,9,.17f);
                Cel(Tower,z,1.71f);Boat(ship,1.32f,lamp);
                Bearing(p,z,Sea);break;
            }
            case 18:{
                for(int sgn=-1;sgn<=1;sgn+=2){
                    var pos=a+new Vector2(sgn*51,-86);
                    var c=sgn<0?Honey:Cold;
                    Dial(pos,sgn<0?w.Count:w.Other,sgn>0);
                    int grip=w.Lever(view.P)*sgn;
                    for(int n=0;n<2;n++){
                        var start=a+new Vector2(sgn*(n==0?32:96),22);
                        var end=a+new Vector2(sgn*(n==0?94:202),22);
                        var mid=(start+end)*.5f;
                        bool held=grip==n+1;
                        Cord(start,end,c,0,held?13:7,held?.88f:.57f,true);
                        if(n==0)Cel(Pip,start,.89f);
                        Cel(Pip,end,.89f);
                        Cel(n==0?Advance:Retard,mid-Y(5),held?1.77f:1.30f);
                        if(held)Signal(mid-Y(19),c);
                    }
                }
                Bearing(p,a,Sea);break;
            }
            case 19:
                Letter(hand);
                if(s<3){
                    int available=view.Marks&15&~w.Bits;
                    if(available!=0&&!ShoreWalk.Close(view.P,w.A,158)&&(s==1||!ShoreWalk.Close(view.P,w.B,158)))Signal(p-Y(39),Honey);
                    if(s==2)Pole(z+Y(21),tone);
                }else{
                    Bearing(p,a,Honey);
                    Boat(a-Y(44),1.34f,Honey);
                }
                break;
        }
    }

}
