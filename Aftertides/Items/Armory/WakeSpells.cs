using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
namespace Aftertides;

public sealed partial class WakeTrace
{
    void Spells(Player owner)
    {
        float phase=Spec.Repeat<=0?U:Sat((Frame-1-Verse*Spec.Repeat)/(float)(Spec.Repeat-1));
        // Some final notes ring longer than the interval. "phrase" spends that whole
        // tail on the movement without delaying the start of a new damage window.
        float phrase=Spec.Repeat>0&&Spec.Duration-(Verse+1)*Spec.Repeat<Spec.Repeat
            ?Window(Frame,1+Verse*Spec.Repeat,Spec.Duration):phase;
        float t=Ease(phase),sign=Verse==0?1:-1;
        var x=Vector2.UnitX;var y=Vector2.UnitY;
        switch(Slot) {
            case 2: { // Draw a hollow lip first. Three pearls run along the same tightening rim.
                float r=10+90*(1-Ease(U*1.43f));
                Ring(Focus,r,17,0,18);
                float tumble=U+Ease(Window(U,.4f,.79f));
                Arc(Focus,r+8,r+8,tumble,.07f,PI,-2,1);
                for(int j=0;j<3;j++) {
                    float a=angle+j*Tau/3+tumble;
                    var pearl=Focus+Ray(a)*r;
                    float size=26+.19f*r;
                    if(r>28||j==0)Seal(47,pearl,size,size,a,.85f,true);
                    if(r>28)Pin(pearl,.63f,a);
                }
                if(r<=28){
                    float echo=Ease(Window(U,.49f,1));
                    Arc(Focus,12+51*echo,8+26*echo,angle,0,Tau,-1.6f,1,12);
                    Pin(Focus,.81f,angle,1,22);
                }
                break;
            }
            case 10: { // Each gust goes through the named point, rather than just missing it
                // by the offset of a quadratic control. The first edges drive the curved wake.
                float run=Ease(Window(phase,0,Verse==0?.95f:.78f));
                Vector2 Wind(float w)=>There(sign*(126*(w-.5f)+31*Sin(w*Tau)),sign*264*(w-.5f));
                var head=Wind(run);
                float tail=Max(0,run-.51f+.35f*Ease(Window(phrase,.77f,1)));
                var last=Wind(tail);
                for(int j=1;j<=GustSegments&&run>0;j++){
                    var next=Wind(tail+(run-tail)*j/GustSegments);
                    Thread(last,next,12+j,Verse==0?1:0);
                    last=next;
                }
                float flutter=(Wind(run+.01f)-Wind(run-.01f)).ToRotation();
                var shoulder=Wind(Max(tail,run-.18f));
                var wing=Side(Ray(flutter))*(7+17*Sin(PI*run));
                for(int j=-1;j<=1;j+=2) {
                    var feather=shoulder+wing*j;
                    Bend(head,shoulder,feather,12,3,4);
                }
                Pin(head,.65f,flutter,1,23);
                break;
            }
            case 14: { // A square seal re-breaks across the old corners. Glaze falls away from
                // the second fracture; the falling chips only touch along their short tails.
                float open=Ease(phase*1.28f);
                float r=16+(Verse==0?94:121)*open;
                float axis=angle+Verse*PI/4;
                for(int j=0;j<4;j++) {
                    float a=j*PI*.5f+axis;
                    var corner=Focus+Ray(a)*r;
                    Thread(corner,Focus+Ray(a+PI/2)*r,12,0);
                    var elbow=Focus+Ray(a+.35f*sign)*(.56f*r);
                    Thread(Focus,elbow,13,1);Thread(elbow,corner,12,1);
                    Thread(elbow,Focus+Ray(a-.31f)*r*.82f,9,4);
                    if(open>.14f)Seal(25,elbow,19+r*.39f,22+r*.29f,a+sign*t,.8f,true);
                    if(Verse!=0&&phrase>.32f){
                        float drop=Ease(Window(phrase,.32f,1));
                        var chip=corner+Ray(a)*21*drop+y*74*drop*drop;
                        var previous=corner+Ray(a)*15*drop+y*39*drop*drop;
                        Thread(previous,chip,14,4);
                        Seal(25,chip,30,21,a+2*drop,.77f,true);
                    }
                    Pin(corner,.53f,a);
                }
                Pin(Focus,.9f,axis);break;
            }
            case 18: { // A small pressure wave travels to the cup. The first jet goes high;
                // the second splits and pours over its sides instead of retracing it.
                var pool=Focus+y*78;
                if(Verse==0&&phase<.19f){
                    var foot=Origin+y*16;
                    Arc(foot,42,13,0,0,Tau,12,4);
                    Seal(5,foot,93,57,0,.88f,true);
                    Thread(foot,pool,-1.65f,4);
                    var ember=L(foot,pool,Ease(phase/.19f));
                    Seal(26,ember,31,23,angle,.85f,true);
                    break;
                }
                float pressure=Ease(Window(phase,Verse==0?.17f:0,Verse==0?.69f:.54f));
                float width=Verse==0?58:95;
                float r=(Verse==0?251:181)*pressure*(1-.25f*Ease(Window(phrase,.72f,1)));
                Arc(pool,width,19,0,0,Tau,14,0);
                for(int j=-1;j<=1;j++){
                    var baseAt=pool+x*j*width*.32f;
                    var jet=baseAt-y*r*(j==0?1:.77f)+x*j*pressure*(Verse==0?46:106);
                    var elbow=baseAt-y*r*.59f+x*j*17*pressure;
                    Bend(baseAt,elbow,jet,19,j==0?4:0);
                    var shoulder=L(L(baseAt,elbow,.55f),L(elbow,jet,.55f),.55f);
                    Band(0,baseAt,shoulder,j==0?54:35,.74f);
                    Band(0,shoulder,jet,j==0?56:41,j==0?.87f:.72f);
                    if(r>55)Seal(4,jet+y*12,j==0?72:53,j==0?64:41,(jet-shoulder).ToRotation(),.82f,true);
                    if(Verse==1&&j!=0&&phase>.39f){
                        float spill=Ease(Window(phrase,.27f,.99f));
                        var lip=jet+x*j*34*spill;
                        var fall=lip+y*124*spill;
                        Bend(jet,lip-y*38*spill,fall,13,4,5);
                        Seal(26,fall,32,25,PI*.5f,.81f,true);
                    }
                    Pin(jet,j==0?.81f:.63f,-PI/2);
                }
                Seal(5,pool,116,66,0,.75f,true);
                break;
            }
            case 26: { // Two meshed eccentric cams: the hubs miss each other by one tooth.
                float axis=Verse*PI/2+.53f*Sin(phrase*Tau);
                float gap=25+101*(1-Sin(phrase*PI));
                for(int j=-1;j<=1;j+=2) {
                    float a=PI*Ease(phrase)*j+Verse*PI*.5f+(j>0?PI/6:0);
                    var at=Focus+Ray(axis)*(j*gap);
                    Ring(at,27,15,j<0?1:0,11);
                    for(int k=0;k<6;k++){
                        var dir=Ray(a+k*PI/3);
                        Thread(at+dir*24,at+dir*43,11,k%2);
                    }
                    Cameo(1,at,92,92,a,.9f);
                    Seal(7,at,47,47,-a,.73f,true);
                    Pin(at,.73f,a);
                }
                if(gap<46)Seal(23,Focus,24,24,axis,.92f,true);
                break;
            }
            case 30: { // The first contour sets the age of the tree. Its heartwood draws inward.
                if(Verse==0){
                    float r=9+110*t;
                    Arc(Focus,r,r*.84f,angle,0,Tau,18,0,17);
                    Arc(Focus,r*.62f,r*.56f,angle,.22f,Tau*.91f,-2,1,14);
                    Seal(28,Focus,Min(100,r*2.3f),Min(93,r*1.95f),angle,.48f);
                    Pin(Focus+Ray(angle)*r,.78f,angle);
                } else {
                    float shrink=Ease(phrase);
                    float r=117-92*shrink;
                    var grain=There(-r*.13f,r*.05f);
                    Arc(Focus,r,.86f*r,angle,0,Tau,14,0,20);
                    Arc(grain,.62f*r,.55f*r,angle,-.24f,Tau*.94f,-2,4,15);
                    for(int j=0;j<3;j++){
                        float a=angle+Tau*j/3+shrink*.31f;
                        var bud=Focus+D*(Cos(a-angle)*r)+N*(Sin(a-angle)*r*.86f);
                        var joint=grain+Ray(a+.32f)*r*.57f;
                        Thread(grain,joint,13,1);
                        Thread(joint,bud,13,1);
                        Thread(joint,joint+Ray(a-.73f)*r*.29f,10,0);
                        if(r>55)Seal(8,bud,48,34,a,.76f,true);
                    }
                    Seal(28,Focus,Min(119,r*2.25f),Min(107,r*1.98f),-shrink*.35f,.82f,true);
                    Pin(grain,.67f,-shrink,1,28);
                }
                break;
            }
            case 34: { // A dark crescent precedes a narrow corona. The second peal travels
                // outwards from the recovering sun, rather than popping on at full length.
                var sun=Focus;
                var shadow=There(Verse==0?-149*(1-t):149*Ease(phrase));
                Ring(sun,58,-2,4);
                Arc(shadow,50,50,angle,PI*.4f,PI*1.22f,16,2);
                Cameo(3,sun,163,163,U*.25f,.86f,false);
                Cameo(2,shadow,113,113,-U*.86f,.69f);
                Pin(shadow,.72f,angle+U);
                float bell=Verse==0?Window(phase,.47f,.82f):Window(phase,.22f,.74f);
                if(bell>0) {
                    int bars=Verse==1?9:6;
                    float r=32+(Verse==1?129:62)*Ease(bell);
                    for(int j=0;j<bars;j++){
                        var dir=Ray(Tau*j/bars+U*.6f);
                        Thread(sun+dir*5,sun+dir*r,14,Verse==1?4:1);
                        if(j%3==0)Seal(23,sun+dir*r,26,26,U*.6f,.83f,true);
                    }
                    Pin(sun,1.18f,angle,1,28);
                }
                break;
            }
            case 42: { // The iris moves along the inside of the lid, not outside a closed eye.
                float w=Verse==0?t:1-Ease(phrase);
                float h=9+68*w;
                for(int s=-1;s<=1;s+=2)
                    Bend(Focus-x*97,Focus+y*s*h*2,Focus+x*97,13,s<0?1:0,11);
                var pupil=Focus+x*(Sin(phrase*Tau)*38*w);
                Thread(pupil-y*(h*2+36),pupil+y*(h*2+36),23,1);
                Cameo(6,Focus,210,2.46f*h,0,.9f);
                Cameo(7,pupil,61,15+h,0,.85f);
                Pin(pupil,.47f,angle-t*sign);break;
            }
            case 46: { // This lamp alone may turn to an enemy. Keep its bend glass close to the wick.
                var n=Spark.Nearest(Focus,294,owner);
                var target=n==null?D:(n.Center-Focus).SafeNormalize(D);
                float a=target.ToRotation()+turn*(1.28f-1.28f*Ease(U*1.81f));
                var dir=Ray(a);
                float pour=Ease(Window(U,.29f,.93f));
                var tip=Focus+dir*(23+256*pour);
                if(n!=null){ votiveLocked=true;votiveTarget=n.Center;votiveNpc=n.whoAmI; }
                else if(!votiveLocked){ votiveTarget=Focus+dir*235f;votiveNpc=-1; }
                Arc(Focus,38,29,a,-PI/2,PI,16,4);
                var elbow=Focus+dir*(16+81*pour)-y*21;
                Bend(Focus,elbow,tip,23,1);
                Band(4,Focus,tip,48,.8f);
                if(pour>.04f)Seal(31,tip-dir*24,67,51,a,.78f,true);
                Cameo(10,Focus,61,71,dir.X*.39f,.91f);
                Pin(Focus,.59f,a,0,28);
                Pin(tip,.84f,a);break;
            }
            case 50: { // The last flower is a stationary trap, not a pursuer. It opens into the
                // gaps left by the shorter earlier petals; only its outer layer cuts both ways.
                float bud=Ease(Window(phase,.05f,.74f));
                float r=12+(Verse==0?56:Verse==1?100:161)*bud;
                int n=3+Verse;
                float spin=angle+Verse*.53f+.28f*bud+.19f*Ease(Window(phrase,.61f,1));
                for(int j=0;j<n;j++){
                    float a=spin+Tau*j/n;
                    var tip=Focus+Ray(a)*r;
                    var mid=Focus+Ray(a+.64f)*r*.7f;
                    Bend(Focus,mid,tip,16,j%2,6);
                    Bend(Focus,Focus+Ray(a-.64f)*r*.7f,tip,Verse==2?12:-1.75f,1,6);
                    if(r>32){
                        var budBase=L(L(Focus,mid,.58f),L(mid,tip,.58f),.58f);
                        Sheath(32,budBase,tip,19+17*bud,.76f);
                        Pin(tip,.57f,a);
                    }
                }
                Seal(42,Focus,64+Verse*8,64+Verse*8,spin,.87f,true);
                Pin(Focus,.68f+Verse*.02f,spin,4,29);
                break;
            }
            case 58: { // One stamped blossom. Its petals are picked out again by the three closing arcs.
                if(Verse==0) {
                    Flower(Focus,24+53*t,5,angle+t*.71f,12);
                    if(t>.16f)for(int j=0;j<5;j++) {
                        float a=angle+t*.71f+Tau*j/5;
                        var petal=Focus+Ray(a)*(24+53*t);
                        Seal(16,petal,21+16*t,15+12*t,a,.84f,true);
                    }
                    Seal(34,Focus,48+56*t,48+56*t,angle+t*.71f,.8f,true);
                    Pin(Focus,.78f,t*3,1,38);
                    Ring(Focus,12+17*Sin(t*PI),13,1);
                } else {
                    for(int j=0;j<3;j++){
                        float a=angle+PI*j/3+Ease(phrase);
                        // Cross through the actual centre. A constant bow left a 19 px
                        // blind spot precisely where the player had placed the flower.
                        Vector2 p=Ray(a)*132,q=Side(p)*(.4f*Cos(PI*phrase));
                        Bend(Focus-p,Focus+q,Focus+p,15,j%2);
                        var heart=Focus+q*.5f;
                        Band(7,heart,Focus+p,42,.74f);
                        Band(7,heart,Focus-p,42,.74f);
                        Pin(Focus+p,.62f,a);Pin(Focus-p,.62f,a+PI);
                    }
                }
                break;
            }
            case 62: { // A vertical opening, an oblique crossing, then a spreading canopy. The
                // outer leaves lag the centre and the final crowns split into trailing buds.
                for(int j=-2;j<=2;j++) {
                    float q=Sat(phrase*1.25f-.12f*Abs(j));
                    float loft=Ease(q);
                    float drift=Verse==1?turn*81*(loft-.5f):0;
                    float gap=Verse==2?46+24*loft:45;
                    var a=Focus+x*(j*gap+drift)+y*(103-Verse*12);
                    var tip=a-y*loft*(197+53*Verse)+x*(19*Sin(q*Tau+j));
                    var stem=tip+y*(53+Verse*14)-x*(12+j*Verse*4);
                    Bend(stem,tip+y*22+x*21,tip,17,j%2==0?1:0,5);
                    if(Verse==2&&j!=0&&q>.22f){
                        var leaf=stem+x*j*12+y*24;
                        Thread(stem,leaf,12,1);
                        Seal(17,leaf,34,23,-PI/2+j*.27f,.74f,true);
                    }
                    Seal(j%2==0?17:35,tip+y*22,50+8*Cos(U*Tau+j),33,-PI/2+.34f*Sin(q*Tau+j),.79f,true);
                    Pin(tip,.57f,q*PI+j);
                }
                break;
            }
            case 66: { // Calipers sweep perpendicular courses. Centre the live bar halfway between
                // samples so it cannot step over a narrow enemy at the crossing.
                float a=angle+Verse*PI/2;
                var dir=Ray(a);var across=Side(dir);
                float previous=Ease(phrase-1f/(Verse==0?Spec.Repeat-1:Spec.Duration-Spec.Repeat-1));
                float progress=Ease(phrase);
                var centre=Focus+across*(sign*139*(progress+previous-1));
                Thread(Focus-across*185,Focus+across*185,-2,1);
                Thread(centre-dir*237,centre+dir*237,Max(17,278*(progress-previous)),3);
                for(int s=-1;s<=1;s+=2){
                    Band(9,centre+dir*s*36,centre+dir*s*239,38,.8f);
                    Seal(45,centre+dir*s*238,45,45,a,.78f,true);
                }
                Cameo(9,centre,93,93,a+sign*progress,.82f);
                Seal(37,centre,36,36,a+sign*progress,.88f,true);
                Pin(centre,.59f,a);
                for(int j=-4;j<=4;j++){
                    Vector2 mark=centre+dir*j*49;
                    Thread(mark-across*6,mark+across*(j%2==0?19:9),10,1);
                }
                break;
            }
            case 74: { // The paired fish meet nose to nose and a ripple unwinds from their shared bank.
                if(Verse==0){
                    for(int j=-1;j<=1;j+=2){
                        float a=angle+PI*.65f*t;
                        var lamp=Focus+Ray(a)*j*(159*(1-t));
                        Arc(Focus,159*(1-t),159*(1-t),a,j==1?0:PI,-.92f,16,j<0?3:4,8);
                        Cameo(j<0?12:11,lamp,110,88,a+(j==1?PI:0)-.6f,.88f);
                        Pin(lamp,.66f,a+j*t,j<0?3:4,29);
                    }
                } else {
                    for(int j=-1;j<=1;j+=2){
                        float w=191*Ease(phrase);
                        Bend(Focus-x*w+y*j*45,Focus-y*j*87,Focus+x*w+y*j*45,21,j<0?3:4);
                        var bank=Focus+x*j*w+y*j*45;
                        Cameo(j<0?11:12,bank,105,84,j<0?PI:0,.86f);
                        Pin(bank,.63f,j*phrase);
                    }
                    Ring(Focus,29+92*Ease(phrase),12,1);
                }
                break;
            }
            case 78: {
                Opacity*=.81f;
                switch(Verse){
                    case 0:
                        for(int j=-1;j<=1;j++){
                            var top=Focus+x*j*74+y*(117-244*t);
                            Arc(top,44,23,0,PI,PI,21,j==0?1:3);
                            Band(13,top-x*50,top+x*50,54,.87f);
                            if(j==0)Pin(top,.73f,-PI/2);
                        }
                        break;
                    case 1:
                        for(int j=0;j<5;j++) {
                            float a=angle+j*Tau/5+t*.88f;
                            Vector2 start=Focus+Ray(a)*171,end=Focus+Ray(a)*(171*(1-t));
                            Bend(start,Focus+Ray(a-.62f)*83,end,17,j%2);
                            if(t<.8f)Seal(21,end,74,41,a+PI,.72f,true);
                            if(j==0)Pin(end,.64f,a+PI);
                        }
                        break;
                    default:
                        int stars=8;
                        for(int j=0;j<stars;j++) {
                            float a=angle+Tau*j/stars+.45f*Ease(phrase);
                            var star=Focus+Ray(a)*((j%2==0?201:120)*t);
                            Thread(Focus,star,12,j%2==0?1:4);
                            if(t>.13f){
                                Seal(j%2==0?45:23,star,48,48,a+.72f,.91f,true);
                                var twin=Focus+Ray(a+Tau/stars)*((j%2==0?120:201)*t);
                                Thread(star,twin,-1.6f,3);
                            }
                        }
                        Ring(Focus,64+18*t,11,1);
                        Cameo(14,Focus,125,125,angle+.45f*Ease(phrase),.88f);
                        Pin(Focus,.75f,angle-t*2);break;
                }
                break;
            }
        }
    }
}
