using System;
using Terraria;
using Microsoft.Xna.Framework;
using static System.MathF;
using static Aftertides.CanticleKind;
using static Aftertides.VFXEasing;
namespace Aftertides;

internal static partial class CanticleLight
{
    static Spectrum Sun=>new(new Color(48,19,61),new Color(255,173,38),new Color(255,255,233));
    static void Mural(CanticleSeed seed,Vector2 camera,int key)
    {
        var m=seed.Mark;
        if(m.Figure==CanticleKind.Corona){Parhelion(m,seed.Age,key,camera);return;}
        if(m.Figure==Catafalque){Passage(m,seed.Age,key,camera);return;}
        Pearl(m,seed.Age,key,camera);
    }
    // Only the first bevel carries the whole lens. The remaining points
    // are apertures cut in that lens, not ten copies of the sun.
    static void Parhelion(CanticleMark m,int age,int key,Vector2 camera)
    {
        var root=m.Origin-camera;
        var gold=Sun;
        var violet=Paint(10);
        bool first=m.Lane==-1;
        float angle=m.Arm.ToRotation();
        Span<Vector2> path=stackalloc Vector2[CanticleSeed.Strips+1];
        for(int i=0;i<path.Length;i++)path[i]=m.RibbonAt(age,1-i/(float)CanticleSeed.Strips)-camera;
        if(age<0){
            float t=1+age/(float)m.Lead,f=EaseInCubic(t),wake=EaseOutExpo(t);
            TideFX.Wisp(path,18-7*f,violet,wake*(.31f+.41f*f),age*.039f,.19f,null,0);
            if(first){
                Ink(Sigil.Lacuna,root,new Vector2(118+68*(1-f),97-45*f),
                    -.41f*m.Side*(1-f),violet,.81f*wake,age,.3f*(1-f),m.Side<0);
                Ink(Sigil.SharpSpark,root,new Vector2(48+32*f,9+7*f),PI*.5f,
                    gold,.94f*f,age);
            }
            var edge=root+m.Arm*(103-38*f);
            if(age>=-3){
                TideFX.Flash(edge,29,gold,age+3,.88f);
                Chaff(key^984,edge,-m.Arm*3,10,gold,4,age+3);
            }
            return;
        }
        float outflow=EaseOutExpo((age+1)/13f);
        float shed=EaseInOutQuint(1+(age-m.Life)/12f);
        float tremor=1+.079f*Sin(age*.44f+m.Lane);
        var p=path[0];var axis=(p-path[1]).SafeNormalize(m.Arm);
        float girth=m.Span*tremor*(1+.19f*(1-outflow));
        // A saturated amber sleeve and a fast white vein turn on together,
        // never telegraphed by drawing the complete sword at low opacity.
        TideFX.Trail(path,1.65f*girth,gold,.68f,age*.193f,.08f+.51f*shed,true);
        TideFX.Trail(path,.74f*m.Span,gold,.99f,-age*.259f,.012f+.13f*shed,true);
        var well=root+95*m.Arm;
        Strike(key,age,well,m.Arm,10,gold,56,.94f);
        int beat=age%8;
        Chaff(key^((age-beat+1)*1091),well,m.Arm*5,10,gold,3,beat,1.2f);
        if(TideFX.InRange(p,129)){
            Ink(Sigil.Limbus,p-axis*18,new Vector2(58,45),axis.ToRotation(),gold,.93f,age);
            Strike(key^331,age-9,p,axis,10,gold,77,.99f);
            Chaff(key^7215^((age-beat+3)*193),p,axis*6,10,gold,7,beat,1.19f);
        }
        // The caustic travels with the actual beam. No screen-space endpoint.
        float phase=(age*.054f+.157f*Abs(m.Lane))%1;
        var knot=m.RibbonAt(age,.08f+.7f*phase)-camera;
        if(TideFX.InRange(knot,102)){
            TideFX.Stamp(Sigil.SharpSpark,knot,new Vector2(108,17),angle,gold,
                .71f*Sin(PI*phase),age*.06f);
            Chaff(key^15121^((age-beat+7)*239),knot,m.Arm*4,10,gold,3,beat,.87f);
        }
        if(!first||!TideFX.InRange(root,263))return;
        float open=EaseOutBack((age+1)/17f);
        float eye=(129+94*open)*(1-.43f*shed);
        float spool=m.Side*(age*.026f+.56f*open);
        TideFX.Stamp(Sigil.SmokePuff,root,new Vector2(eye,eye*.91f),-.31f,violet,
            .86f,age*.06f,.44f*shed);
        TideFX.Stamp(Sigil.TornRing,root,new Vector2(eye*1.15f,eye*.87f),spool,
            violet,.76f,age*.041f,.13f+.64f*shed,true);
        Ink(Sigil.SunDog,root+new Vector2(0,eye*.026f),
            new Vector2(eye*(.8f+.2f*open),eye*1.07f),m.Side*.108f*Sin(age*.12f),
            gold,.99f,age,.54f*shed,false,Current.Vein,.91f);
        Ink(Sigil.SoftGlow,root,new Vector2(eye*.57f,eye*.69f),0,gold,.8f,age,.2f*shed);
        TideFX.Stamp(Sigil.ImpactStar,root,new Vector2(eye*.43f,eye*.63f),
            -.4f*spool,gold,.97f,age*.061f,.2f*shed);
        Strike(key^9927,age,root,Vector2.UnitY,10,gold,213,1);
        if(age>=m.Life-3)
            Chaff(key^7732,root,-Vector2.UnitY,10,gold,19,age-m.Life+3,1.64f);
    }
    // The sail can invert, the tower rolls with the deck. The lantern,
    // keel and wake all use the same pose sampled by the server-side score.
    static void Passage(CanticleMark m,int age,int key,Vector2 camera)
    {
        int direction=m.Side*m.Lane;
        var saffron=new Spectrum(new Color(58,12,34),new Color(255,126,31),new Color(255,246,207));
        var crimson=Paint(11,true);
        Span<Vector2> rail=stackalloc Vector2[CanticleSeed.Strips+1];
        for(int i=0;i<rail.Length;i++)rail[i]=m.RibbonAt(age,1-i/(float)CanticleSeed.Strips)-camera;
        if(age<0){
            float q=1+age/(float)m.Lead,wake=EaseOutExpo(q),fold=EaseInCubic(q);
            TideFX.Wisp(rail,58-26*fold,crimson,wake*(.39f+.47f*fold),age*.061f,.14f,null,0);
            var post=rail[^7];
            Ink(Sigil.Navette,post,new Vector2(39,62-18*fold),-.27f*direction,
                saffron,wake,.6f*age,.32f*(1-wake));
            if(age>=-3){
                TideFX.Flash(post,41,saffron,age+3,.83f);
                Chaff(key^607,post,m.Arm*3,11,saffron,5,age+3);
            }
            return;
        }
        var deck=m.Keel(age)-camera;
        var tangent=m.Rigging(age);
        var normal=Normal(tangent)*direction;
        float angle=(tangent*m.Side).ToRotation()+(m.Lane<0?PI:0);
        float curl=EaseOutExpo((age+1)/10f),shed=EaseInOutQuint(1+(age-m.Life)/12f);
        float roll=Sin(age*.47f);
        var lamp=m.Lantern(age)-camera;
        var prow=rail[0];
        // A handful of large billows detach at the stern. Do not turn them
        // into a second giant ship or let the wake outlive the keel.
        int period=age%6;
        if(TideFX.InRange(deck,243)){
            var middle=deck-normal*54;
            TideFX.Stamp(Sigil.SmokePuff,middle,new Vector2(242,128),angle,crimson,
                .83f,age*.062f,.44f*shed);
            Ink(Sigil.Billow,deck-tangent*92-normal*8,new Vector2(138,77+7*roll),
                angle,crimson,.69f,age,.17f+.49f*shed,direction<0,Current.Breaker);
            Ink(Sigil.FuneralBarge,middle,new Vector2(248,182+4*roll),
                angle,saffron,.99f,age,.46f*shed,direction<0,Current.Spill,.29f);
            TideFX.Trail(rail,m.Span*1.35f,crimson,.74f,age*.162f,.08f+.48f*shed,true);
            TideFX.Trail(rail,m.Span*.68f,saffron,.96f,-age*.218f,.05f,true);
            Ink(Sigil.Ghostlight,lamp,new Vector2(35+3*roll,61+5*roll),angle,
                saffron,.94f,age,.57f*shed,false,Current.Fall);
            Ink(Sigil.SoftGlow,lamp,new Vector2(62,67)*curl,angle,saffron,.79f,age,.18f*shed);
            TideFX.Stamp(Sigil.SharpSpark,prow,new Vector2(71,21),angle,
                saffron,.89f,age*.075f);
            Chaff(key^((age-period+1)*612),prow,-4*tangent-3*normal,11,saffron,7,period,1.29f);
            Chaff(key^51422^((age-period+1)*71),rail[^1],-3*tangent,11,crimson,5,period,1.09f);
        }
        Strike(key,age,lamp,tangent,11,saffron,137,.97f);
        if(age>=m.Life-3)Chaff(key^5911,deck,tangent*4,11,saffron,17,age-m.Life+3,1.46f);
    }
    static void Pearl(CanticleMark m,int age,int key,Vector2 camera)
    {
        int id=m.Id;
        var hue=Paint(id,m.Row>=4);
        if(age<0){
            int glimpse=Math.Min(m.Life-1,Math.Max(19,m.Life/3));
            var toe=m.Position(glimpse)-camera;
            if(!TideFX.InRange(toe,433))return;
            float t=1+age/(float)m.Foresight,f=EaseInCubic(t);
            Span<Vector2> tip=stackalloc Vector2[8];
            for(int i=0;i<tip.Length;i++)
                tip[i]=m.Position((1-i/7f)*glimpse)-camera;
            // Do not paint the entire grid on top of the preceding salvo.
            // Only the shoreward third is traced before the cast.
            TideFX.Wisp(tip,16-5*f,hue, EaseOutExpo(t)*(.26f+.29f*f),age*.043f,.19f,null,0);
            if(age>=-3){
                var dir=(tip[0]-tip[1]).SafeNormalize(m.Arm);
                TideFX.Flash(toe,19,hue,age+3,.74f);
                Chaff(key^213,toe,dir*1.75f,id,hue,2,age+3,.76f);
            }
            return;
        }
        var p=m.Position(age)-camera;
        if(!TideFX.InRange(p,118))return;
        var axis=(m.Position(age+1)-m.Position(age-1)).SafeNormalize(m.Arm);
        float heading=axis.ToRotation();
        int remain=m.Life-age;
        float shed=EaseInCubic(1-remain/9f);
        float open=EaseOutExpo((age+1)/7f);
        float beat=Sin(age*.39f+m.Lane);
        float size=(27+9*open)*(1-.17f*shed);
        if(age>0){
            Span<Vector2> tail=stackalloc Vector2[5];
            float past=Min(age,42f/Max(1,Vector2.Distance(p,m.Position(age-1)-camera)));
            for(int i=0;i<5;i++)tail[i]=m.Position(age-.25f*i*past)-camera;
            TideFX.Trail(tail,13.5f+beat,hue,.77f,age*.121f,.058f+shed*.34f);
        }
        Strike(key,age,m.Position(0)-camera,axis,id,hue,38,.78f);
        TideFX.Stamp(Sigil.SmokePuff,p,new Vector2(28,21),heading,hue,.71f,age*.081f);
        if(id==10){
            var centre=p-axis*(size*.312f)+Normal(axis)*(size*.012f);
            Ink(Sigil.Silkfin,centre,new Vector2(size*(.86f+.1f*beat),size),
                heading-PI*.5f,hue,.99f,age,.49f*shed);
        }else LampOrDial(m,p,axis,m.Origin-camera,size,.91f+.08f*beat,hue,.98f,age,.49f*shed);
        TideFX.Stamp(Sigil.ImpactStar,p,new Vector2(17,14),heading,hue,.96f,age*.086f,.2f*shed);
        int ember=(age+Math.Abs(m.Lane)*3)%13;
        if(age>4&&ember<3&&!Glass.Quiet)
            Chaff(key^((age-ember+4)*73+327),p,-axis*1.71f,id,hue,2,ember,.74f);
        if(remain<=3)Chaff(key^52,p,axis*1.8f,id,hue,4,3-remain);
    }
}

