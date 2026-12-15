using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

internal static partial class CanticleLight
{
    internal static Spectrum Paint(int id,bool deep=false)=>id switch{
        10=>new(new Color(24,13,56),deep?new Color(105,84,210):new Color(147,85,255),new Color(236,255,248)),
        11=>new(new Color(49,15,29),deep?new Color(214,74,34):new Color(255,112,51),new Color(255,244,197)),
        _=>new(new Color(8,44,54),deep?new Color(56,184,158):new Color(33,212,195),new Color(246,255,241))
    };
    internal static Sigil Badge(int id)=>id switch{10=>Sigil.MauveIris,11=>Sigil.VotiveLantern,_=>Sigil.Clepsydra};
    static Sigil Speck(int id)=>id switch{10=>Sigil.Shard,11=>Sigil.SharpSpark,_=>Sigil.Feather};
    static Vector2 Normal(Vector2 tangent)=>new(-tangent.Y,tangent.X);
    static Vector2 Axis(float angle)=>new(Cos(angle),Sin(angle));
    static float Limit(Vector2 p,Vector2? player,float near,float far)
    {
        if(!player.HasValue)return 1;
        return .34f+.66f*EaseInOutQuint((Vector2.Distance(p,player.Value)-near)/(far-near));
    }
    static Vector2? Protected(Vector2 camera)
    {
        if((uint)Main.myPlayer>=Main.maxPlayers)return null;
        var p=Main.LocalPlayer;
        return p!=null&&p.active&&!p.dead?p.Center-camera:null;
    }
    static void Chaff(int key,Vector2 at,Vector2 drift,int id,Spectrum shade,int n,int age,float strength=1)
    {
        if((uint)age>=3||Glass.Quiet&&age>0)return;
        TideFX.Spray(key,at,drift,Speck(id),shade,Glass.Quiet?Math.Min(2,n):n,
            (id==11?3.14f:4.5f)*strength,17,8*strength,id==11?-.055f:.105f);
    }
    static void Strike(int key,int age,Vector2 root,Vector2 gaze,int id,Spectrum shade,float diameter,float alpha)
    {
        if((uint)age>=15)return;
        float q=EaseOutExpo((age+1)/15f),burn=EaseInOutQuint((age-2)/12f);
        float a=gaze.ToRotation();
        var span=new Vector2(.45f+.91f*q,.15f+.48f*q)*diameter;
        TideFX.Stamp(Sigil.TornRing,root+gaze*(diameter*.13f*q),span,a+q*.51f,
            shade,alpha*(1-.53f*burn),q*.46f,burn,true);
        if(age>=3)return;
        TideFX.Flash(root,diameter,shade,age,alpha);
        Chaff(key,root,gaze*2.7f,id,shade,diameter>=58?9:4,age);
    }
    static void Ink(Sigil badge,Vector2 p,Vector2 size,float angle,Spectrum hue,float alpha,float t,
        float ash=0,bool left=false,Current flow=Current.Vein,float force=.69f)
    {
        if(alpha<.01f)return;
        if(size.X>39&&TideFX.InRange(p,140))
            TideFX.Infuse(badge,p,size,angle,hue,alpha,t,ash,left,force,flow);
        else TideFX.Stamp(badge,p,size,angle,hue,alpha,t*.045f,ash,false,left);
    }
    // Anchor the pupil, wick or waist, NOT the centre of its winged plate.
    static void Icon(int id,Vector2 at,float length,float angle,float squash,Spectrum dye,
        float alpha,float t,float ash=0,bool left=false)
    {
        float offset=id==10?.247f:id==11?.26f:.159f;
        var along=Axis(angle);
        var pos=at-along*((left?-1:1)*length*offset);
        float aspect=id==10?.692f:id==11?.852f:.78f;
        if(id==10)pos-=Normal(along)*(length*.072f*squash);
        else if(id==11)pos-=Normal(along)*(length*.099f*squash);
        Ink(Badge(id),pos,new Vector2(length,aspect*length*squash),angle,dye,alpha,t,ash,left,
            id==11?Current.Spill:Current.Vein);
    }
    // The loaded crescent is offset toward the open side of its cell. Keep
    // the actual vitreous point on the axis even when its long tail flexes.
    static void IrisProjectile(CanticleMark m,Vector2 p,Vector2 dir,float grip,float fold,
        Spectrum hue,float alpha,float clock,float ash=0)
    {
        float angle=dir.ToRotation();
        var n=Normal(dir);
        if(m.Figure==CanticleKind.Blind){
            float len=grip*1.31f;
            var mid=p-dir*(len*.382f)+n*(len*.021f*fold);
            Ink(Sigil.Limbus,mid,new Vector2(len,len*fold),angle,hue,alpha,clock,ash,
                false,Current.Spill,.39f);
        }else if(m.Figure==CanticleKind.Teardrop){
            float high=grip*1.22f;
            var mid=p-dir*(high*.312f)+n*(high*.012f*fold);
            Ink(Sigil.Silkfin,mid,new Vector2(high*fold,high),angle-PI*.5f,hue,alpha,clock,ash,
                false,Current.Vein,.54f);
        }else{
            // Lash bank: fold the barb just before it sweeps through the waist.
            float q=Sin(PI*Unit(clock/(m.Life-1)));
            Icon(10,p,grip*(1.15f+.17f*q),angle,fold*(1.07f-.32f*q),hue,alpha,clock,ash);
        }
    }

    static void Lash(CanticleMark m,ReadOnlySpan<Vector2> path,int age,float life,Spectrum hue)
    {
        // Local U=.379 is the left rib of the painting; the membrane is
        // therefore ONLY outside the collision. Both variants look inwards.
        float grow=EaseOutExpo((age+1)/17f);
        var chord=path[^1]-path[0];
        float depth=chord.Length();
        if(depth<22)return;
        float extent=m.Lane==-1?137:m.Lane==2?177:213;
        float width=Min(extent,depth*.63f)*(.84f+.16f*grow+.068f*Sin(age*.32f+m.Row));
        Vector2 d=new Vector2(chord.Y,-chord.X)*(m.Side/depth);
        Span<Vector2> spine=stackalloc Vector2[CanticleSeed.Strips+1];
        for(int i=0;i<path.Length;i++)spine[i]=path[i]+d*(width*.185f);
        int ageTail=m.Life-age;
        float ash=.075f+.61f*EaseInCubic(1-ageTail/11f);
        TideFX.Surfing(Sigil.Lacuna,spine,width,hue,(m.Lane<0?.68f:.82f)*grow,
            age+13*m.Row,ash,false,m.Side<0,.34f,.19f,Current.Fall);
        if(age<8||ageTail<5)return;
        // Socket pearled at a different position in the frieze each beat.
        // The mark is visibly smaller and dimmer than a threatening teardrop.
        int beat=age%10;
        if(beat<3){
            int key=unchecked((((m.Hit*1777+m.Row)*23+m.Side)*149+age-beat)^m.Lane*4121);
            var uv=(age/10)%2==0?new Vector2(.512f,.35f):new Vector2(.492f,.588f);
            var vent=TideFX.SurfAnchor(uv,spine,width,age+13*m.Row,false,m.Side<0,.34f,Current.Fall);
            Chaff(key,vent,d*(.61f+.47f*life)+Vector2.UnitY*.97f,10,hue,2,beat,.75f);
        }
    }

    static void Pump(CanticleMark m,ReadOnlySpan<Vector2> path,int age,int key,Spectrum hue)
    {
        // Water has a split, curling crown, not a second long, straight ray.
        var stem=path[..13];
        float h=Vector2.Distance(stem[0],stem[^1]);
        if(h<31)return;
        float rise=EaseOutExpo((age+1)/21f);
        float width=Min(h*.91f,171+29*rise+12*Cos(age*.31f+m.Lane));
        float cycle=-age-3*m.Row;
        float ash=.07f+.56f*EaseInCubic(1-(m.Life-age)/8f);
        TideFX.Surfing(Sigil.Pontil,stem,width,hue,.82f*rise,cycle,ash,false,m.Side<0,.91f,.23f,Current.Fall);
        int beat=age%7;
        if(beat<3&&age>8){
            bool atRight=((age/7)&1)==1;
            var uv=atRight?new Vector2(.634f,.234f):new Vector2(.371f,.245f);
            var tip=TideFX.SurfAnchor(uv,stem,width,cycle,false,m.Side<0,.91f,Current.Fall);
            Chaff(key^52639^((age-beat)*257),tip,new Vector2((atRight?1:-1)*m.Side*2.3f,-.7f),
                10,hue,5,beat,.88f);
        }
    }

    static void Prediction(CanticleMark m,int age,int key,Vector2 scroll,Vector2? player,Spectrum hue)
    {
        bool back=age>=0;
        int t=back?age-m.Back:age;
        float load=1+t/(float)(back?m.Pause:m.Lead),q=EaseInCubic(load);
        // At the first stopped tick the physical projectile has just
        // become safe. Keep its folded shell; do not blink out for a tick.
        float wake=back?1:EaseOutExpo(load*3);
        float u=back?1:0,v=back?0:1;
        if(wake<.002f)return;
        int id=m.Id;
        Vector2 mouth=m.Point(u)-scroll;
        var dir=(m.Point(u+(v-u)*.035f)-m.Point(u)).SafeNormalize(Vector2.UnitY);
        // Keep a thin swept edge in the warning only. The bright pupil will
        // not exist before the real hazard. Long curved seams meet exactly
        // the point at which this head will pass.
        Span<Vector2> path=stackalloc Vector2[21];
        for(int i=0;i<path.Length;i++){
            float run=(path.Length-1-i)/(path.Length-1f);
            path[i]=m.Point(u+(v-u)*run*(.68f+.32f*wake))-scroll;
        }
        bool shortNote=m.Figure is CanticleKind.Cinder or CanticleKind.Footprint or CanticleKind.Quill;
        float brush=id==10?(m.Figure==CanticleKind.Blind?28:25)-7*q:
            (m.Figure switch{
                CanticleKind.Incense=>28,CanticleKind.Absent=>23,
                CanticleKind.Sand=>21,CanticleKind.Orison=>24,_=>shortNote?18:23})-5*q;
        float shade=id==10?(.24f+.24f*q)*wake:
            (shortNote?.18f:.214f)+.23f*q;
        float roll=t*(id==10?.074f:id==11?.048f:.062f)+.09f*m.Lane;
        if(id!=10)shade*=wake*(back?.68f+.32f*EaseOutExpo(load*1.5f):1);
        TideFX.Wisp(path,brush,hue,shade,roll,.17f*(1-load),player,
            id==10?49:36,id==10?.32f:.24f);
        if(!TideFX.InRange(mouth,138))return;
        float a=dir.ToRotation();
        float size=id==10?25*(.48f+.56f*wake):FrameSize(m.Figure)*(.41f+.35f*wake-.07f*q);
        float blink=back?.66f+.21f*q:.37f+.31f*q;
        float fade=Limit(mouth,player,23,87);
        TideFX.Stamp(Sigil.SmokePuff,mouth,new Vector2(size*1.3f,size*.8f),a,hue,.42f*wake,t*.031f);
        if(id==10)IrisProjectile(m,mouth,dir,1.18f*size,.26f+blink,hue,
            (.53f+.24f*q)*fade,t,.26f*(1-load));
        else{
            // Paper preview and suspended clockwork do not contain the live
            // white core. A turning fin goes all the way through half a turn
            // before its separately telegraphed return.
            float pivot=back?PI*m.Side*(1-EaseInOutQuint(load*1.28f)):0;
            LampOrDial(m,mouth,dir,m.Origin-scroll,size,.22f+blink,hue,
                (.43f+.30f*q)*fade,t,(back?.07f:.21f)*(1-load),pivot);
        }
        if(t>=-3){
            TideFX.Flash(mouth,21,hue,t+3,.54f*fade);
            Chaff(key^14259,mouth,dir*1.62f,id,hue,2,t+3,.69f);
        }
        if(!back)return;
        // A suspended grain has no collision. The sand already inside
        // it changes direction during the wait, rather than sliding away.
        float fold=EaseInOutQuint(load);
        TideFX.Stamp(Sigil.TimeEye,mouth,new Vector2(38-14*fold,27-8*fold),
            a+PI*m.Side*fold,hue,(.39f+.14f*q)*fade,load,.11f+.39f*q,true);
    }
    // Visual width, not collision radius. Each mask has a different ratio
    // of enamel, fire and dark inlay. Position the lit chamber on the exact
    // centre of the live note; the paper wings and prow are weightless.
    static float FrameSize(CanticleKind shape)=>shape switch{
        CanticleKind.Vigil=>49,CanticleKind.Ferry=>58,CanticleKind.Incense=>55,
        CanticleKind.Orison=>54,CanticleKind.Cinder=>30,
        CanticleKind.Sand=>43,CanticleKind.Quill=>41,
        CanticleKind.Footprint=>37,CanticleKind.Absent=>52,
        _=>35
    };
    static void LampOrDial(CanticleMark m,Vector2 p,Vector2 dir,Vector2 hook,float scale,float fold,
        Spectrum hue,float alpha,float tick,float ash=0,float rotate=0)
    {
        Sigil glyph;
        float angle,dx,dy;
        float grain=.38f;
        bool left=false;
        Current stream=Current.Vein;
        float beat=Sin(tick*.21f+m.Lane*.9f);
        float flight=Sin(PI*Unit(tick/(m.Life-1)));
        float x=scale,y=scale*fold;
        switch(m.Figure){
            case CanticleKind.Flotsam:
            case CanticleKind.Vigil:
                // Watchfire. Fold from two elbows, wick kept vertical.
                glyph=Sigil.Watchfire;
                stream=Current.Fall;
                angle=-.17f*dir.X+.093f*beat;
                x*=.90f+.13f*flight+.095f*beat;
                y*=1.02f-.069f*beat;
                dx=0;dy=0;
                break;
            case CanticleKind.Ferry:
                // The bow CAN turn to port, but the sail never hangs below
                // the water. The flame is at texel (140,133), not the mast.
                glyph=Sigil.Voyager;
                angle=.53f*Atan2(dir.Y,Max(.32f,Abs(dir.X)))*m.Side+.065f*beat;
                x*=.92f+.16f*flight;
                y*=1.04f-.12f*flight+.056f*beat;
                left=m.Side<0;
                stream=Current.Spill;grain=.23f;
                dx=(left?-12:12)/166f;dy=5/166f;
                break;
            case CanticleKind.Incense:
                glyph=Sigil.Navette;
                angle=Atan2(hook.X-p.X,p.Y-hook.Y);
                x*=1-.04f*flight;
                dx=-6/166f;dy=26/166f;
                grain=.17f;
                break;
            case CanticleKind.Orison:
                glyph=Sigil.Oblation;
                angle=dir.ToRotation();
                x*=.92f+.14f*flight;
                y*=1.09f-.2f*flight+.13f*beat;
                dx=55/166f;dy=2/166f;
                stream=Current.Spill;grain=.59f;
                break;
            case CanticleKind.Wickflight:
            case CanticleKind.Cinder:
                // Much smaller than the last prayer, almost only a spark.
                glyph=Sigil.Oblation;
                angle=dir.ToRotation();
                x*=.83f+.19f*flight;
                dx=55/166f;dy=2/166f;
                stream=Current.Breaker;grain=.52f;
                break;
            case CanticleKind.Sand:
                glyph=Sigil.Spindle;
                angle=dir.ToRotation()+rotate;
                y*=1+.05f*beat;
                x*=1-.13f*(1-fold);
                dx=2/166f;dy=0;
                break;
            case CanticleKind.Quill:
                glyph=Sigil.Vane;
                angle=dir.ToRotation()+rotate;
                x*=1+.11f*beat;
                dx=38/166f;dy=-6/166f;
                grain=.51f;
                break;
            case CanticleKind.Footprint:
                glyph=Sigil.Chronolith;
                angle=dir.ToRotation()+PI*.5f+.22f*beat;
                y*=.94f+.13f*flight;
                dx=5/166f;dy=6/166f;
                break;
            default:
                glyph=Sigil.Interval;
                angle=dir.ToRotation();
                x*=.94f+.11f*Abs(m.Lane)/(float)m.Count;
                y*=1.04f+.19f*flight;
                dx=25/166f;dy=-9/166f;
                grain=.27f;
                break;
        }
        var anchor=p-Axis(angle)*(x*dx)-Normal(Axis(angle))*(y*dy);
        Ink(glyph,anchor,new Vector2(x,y),angle,hue,alpha,tick,ash,left,stream,grain);
    }

    static void Pendant(CanticleMark m,int age,int key,Vector2 at,Vector2 hook,Vector2? player,
        Spectrum hue,float height,Vector2 dir)
    {
        // Exit from the actual upper eye of Navette, not through its flame.
        var down=(at-hook).SafeNormalize(Vector2.UnitY);
        var eye=at-down*(height*(101/166f))+Normal(down)*(height/166f);
        Span<Vector2> chain=stackalloc Vector2[11];
        float flex=Sin(PI*Unit(age/(m.Life-1f)));
        for(int i=0;i<chain.Length;i++){
            float t=i/10f;
            float wave=Sin(t*PI)*(4+7*flex)*Sin(age*.12f+t*2.3f);
            chain[i]=Vector2.Lerp(hook,eye,t)+Normal(down)*wave;
        }
        var dark=Paint(11,true);
        TideFX.Wisp(chain,8,dark,.21f,age*.041f,.15f,player,55);
        if(m.Lane==-m.Count)
            Ink(Sigil.Thurible,hook,new Vector2(53,76),-.19f*m.Side*flex,dark,.49f,age);
        // A physical toss of ash as this censer crosses the lowest point.
        // No contact flash and no sparks at an imaginary impact position.
        int low=age-m.Life/2;
        Chaff(key^0x64917,at-down*3,dir*3.9f-Vector2.UnitY*1.5f,11,hue,5,low,.89f);
    }
    static void Stream(CanticleSeed seed,Vector2 scroll,Vector2? player,Spectrum hue,int key)
    {
        var m=seed.Mark;
        int age=seed.Age;
        Span<Vector2> path=stackalloc Vector2[CanticleSeed.Strips+1];
        for(int i=0;i<path.Length;i++)path[i]=m.RibbonAt(age,1-i/(float)CanticleSeed.Strips)-scroll;
        var root=path[^1];var head=path[0];
        bool gate=m.Figure==CanticleKind.Arch;
        if(age<0){
            float q=EaseInCubic(1+age/(float)m.Lead);
            float awake=EaseOutExpo(1+age/(float)m.Lead);
            TideFX.Wisp(path,m.Span*(1.7f-.53f*q),hue,awake*(.33f+.37f*q),age*.036f,.13f,player,35);
            var bank=root-new Vector2(0,8);
            Ink(gate?Sigil.IrisGate:Sigil.MauveIris,bank,new Vector2(54+24*q,41+23*q),
                gate?m.Side*.19f:-1.38f,hue,awake*(.52f+.24f*q),age,
                .28f*(1-q),gate&&m.Side<0,Current.Fall);
            if(age>=-3){
                TideFX.Flash(bank,37,hue,age+3,.7f);
                Chaff(key^8125,bank,new Vector2(0,-2),10,hue,4,age+3);
            }
            return;
        }
        var energy=Paint(10,true);
        float life=Unit(age/(m.Life-1f));
        float tide=1+.07f*Sin(age*.57f);
        var tan=(head-path[2]).SafeNormalize(-Vector2.UnitY);
        if(gate)Lash(m,path,age,life,hue);
        else Pump(m,path,age,key,hue);
        // The narrow high-energy axis never follows the secondary folds.
        // Live stream alpha is not weakened during the ornament's teardown.
        TideFX.Trail(path,m.Span*(gate?1.62f:2.17f)*tide,energy,gate?.53f:.44f,age*.22f,.1f,true);
        TideFX.Trail(path,m.Span*(gate?.88f:.8f),hue,gate?.85f:.77f,-age*.17f,.014f,true);
        TideFX.Stamp(Sigil.SmokePuff,root,new Vector2(92,49),.11f*m.Side,hue,
            .61f,age*.05f,.2f*life);
        Strike(key,age,root,-Vector2.UnitY,10,hue,68,.83f);
        Ink(gate?Sigil.IrisGate:Sigil.Foam,root,gate?new Vector2(59,87):new Vector2(115,47),
            -.17f*m.Side,energy,.86f,age,.09f,m.Side<0,Current.Fall);
        if(gate)IrisProjectile(m,head,tan,41,.68f,hue,.9f,age);
        else TideFX.Stamp(Sigil.SharpSpark,head,new Vector2(33,11),tan.ToRotation(),hue,.53f,age*.076f);
        Strike(key^15745,age-13,head,tan,10,hue,78,.71f);
        int beat=age%6;
        Chaff(key^((age-beat)*269),head,tan*2,10,hue,5,beat);
        Chaff(key^45703^((age-beat)*269),root,-Vector2.UnitY*1.6f,10,energy,3,beat);
    }
    internal static void Note(CanticleSeed seed,Vector2 camera)
    {
        var m=seed.Mark;
        int age=seed.Age,id=m.Id;
        int key=unchecked(0x13600000+seed.Projectile.identity*59051+m.Hit*331+id*191);
        var hue=Paint(id,(m.Row&1)!=0);
        Vector2? player=Protected(camera);
        if(m.Outer){Mural(seed,camera,key);return;}
        if(m.Ribbon){Stream(seed,camera,player,hue,key);return;}
        if(seed.Warning){Prediction(m,age,key,camera,player,hue);return;}
        var p=seed.Projectile.Center-camera;
        if(!TideFX.InRange(p,469))return;
        bool reverse=m.Pause>0&&age>=m.Back;
        int since=reverse?age-m.Back:age;
        int edge=reverse?m.Back:0;
        float time=reverse?-age:age;
        int count=7;
        float length=m.Figure switch{
            CanticleKind.Ferry=>54,CanticleKind.Incense=>38,CanticleKind.Sand=>47,
            CanticleKind.Footprint=>39,_=>44};
        count=Math.Clamp(1+(int)MathF.Ceiling(length/Max(1,seed.Projectile.velocity.Length())),2,count);
        int n=Math.Min(since+1,count);
        Span<Vector2> tail=stackalloc Vector2[12];
        for(int i=0;i<n;i++)tail[i]=m.Position(age-i)-camera;
        Vector2 dir=(m.Position(age+1)-m.Position(age-1)).SafeNormalize(new Vector2(m.Side,0));
        float w=1+.076f*Sin(time*.46f+m.Lane);
        float arm=EaseOutExpo((since+1)/10f);
        bool hanging=m.Figure==CanticleKind.Incense;
        int remain=m.Life-age;
        float shed=id==10?0:EaseInCubic(1-remain/8f);
        float grip=FrameSize(m.Figure)*(.71f+.29f*arm)*(1-.17f*shed);
        if(n>1){
            float girth=(hanging?21:id==11?15:14)*w;
            TideFX.Trail(tail[..n],girth,hue,.85f,time*.094f,.04f,false,player,36);
        }
        if(hanging)Pendant(m,age,key,p,m.Origin-camera,player,hue,grip*w,dir);
        if(since<15){
            var at=m.Position(edge)-camera;
            Strike(key^(edge*191),since,at,(m.Position(edge+2)-m.Position(edge)).SafeNormalize(dir),
                id,hue,hanging?53:31,.73f*Limit(at,player,26,79));
        }
        int ember=(age+Math.Abs(m.Lane)*3)%11;
        if(ember<3&&since>3&&!Glass.Quiet)
            Chaff(key^((age-ember)*73+327),p,-dir*1.43f,id,hue,2,ember,.71f);
        // A suspended lantern leans but never points upside-down. A winged
        // hourglass does turn on the reversal. All cores remain on the
        // precise projectile centre even when the wing or cloth catches up.
        float tilt=id==11?-.3f*dir.X+.08f*Sin(.21f*age+m.Lane):dir.ToRotation();
        bool slowing=m.Pause>0&&!reverse&&age>m.Turn-8;
        float squash=slowing?1-.31f*EaseInCubic(1+(age-m.Turn)/8f):1;
        TideFX.Stamp(Sigil.SmokePuff,p,new Vector2(grip*1.12f,grip*.87f),tilt,hue,.59f,time*.049f);
        if(id==10)IrisProjectile(m,p,dir,grip,w,hue,.98f,time);
        else LampOrDial(m,p,dir,m.Origin-camera,grip,squash*w,hue,.98f,time,.36f*shed);
        TideFX.Stamp(id==11?Sigil.Ghostlight:Sigil.SharpSpark,p,
            id==11?new Vector2(11,16):id==10?new Vector2(17,11):new Vector2(20,11),tilt,hue,
            (id==10?.55f:.86f)+.09f*Sin(time*.67f),time*.071f);
        if(remain<=3)Chaff(key^139621,p,dir*1.54f,id,hue,4,3-remain);
    }
}

