using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.ShorePrint;
namespace Aftertides;

internal readonly partial struct ShoreInk
{
    // Quiet, interactive souvenirs: proximity, the passer-by's position,
    // day and night, the original recordings and the surviving furniture.
    // Never draw a target indicator, a damage cue or a HUD for a souvenir.
    internal void Visit(int i,ShoreSite site,Vector2 view,Vector2 visitor)
    {
        var a=site.A-view;var z=site.B-view;var r=site.C-view;
        var away=visitor-site.A;
        float u=.5f+.5f*Sin(ShorePhrases.Round(t,688));
        float lean=MathHelper.Clamp(away.X/120,-1,1);
        float attention=ShoreWalk.Ease((225-away.Length())/155);
        float day=(float)(Main.time/(Main.dayTime?54000.0:32400.0));
        switch(i){
            case 0:{
                var water=ShoreGround.Swash(site.A)-view;
                var q=water+new Vector2(lean*9,-16);
                Crab(q,attention>.55f&&u>.42f);
                Eddy(water,t*.5f,Sea);break;
            }
            case 1:{
                var left=z-Y(10);var right=r-Y(10);var crown=a-Y(12);
                Pendant(crown,false,.8f);
                Cord(left,crown,Sea,9,5,.67f,true);Cord(crown,right,Sea,9,5,.67f,true);
                Cel(Bow,left,.90f);Cel(Bow,right,.90f);
                float span=Min(174,Abs(left.X-right.X)*.5f);
                var q=ShoreWalk.Close(z,r,370)?Vector2.Lerp(z,r,u):a+X(span*(2*u-1));
                float crest=4*u*(1-u);
                q.Y=Min(a.Y+92,Max(z.Y,r.Y))+3*Sin(t*2)-9-17*attention+7*crest;
                Boat(q,.86f,Honey);
                // At either harbour, the lamp acknowledges the skiff.
                Lamp(q-Y(11),Honey,15,.83f*ShoreWalk.Ease((.17f-crest)/.17f));
                break;
            }
            case 2:{
                var knot=a+Y(18);
                float dir=z.X<a.X?-1:1;
                var kite=a+new Vector2(dir*(34+u*27)+14*lean,-62-u*21-attention*24);
                Cord(kite,knot,Cold,7,4,.68f,true);FlyKite(kite,.85f);
                Cel(Bow,knot,1.23f);break;
            }
            case 3:{
                var p=a-Y(43+3*u);
                Vase(p,Main.dayTime?.66f:.11f);
                var crescent=p+new Vector2(9*lean,-27);
                Cel(ShorePrint.Corona,crescent,.90f);
                Cel(Umbra,crescent+new Vector2(4,-2),.78f);
                break;
            }
            case 4:{
                var water=ShoreGround.Swash(site.A)-view;
                var q=water-Y(9+3*u);
                Ember(q,attention*.67f);
                for(int j=0;j<2;j++){
                    float f=ShorePhrases.Cycle(t,2088,j*.5f);
                    float heat=ShoreWalk.Ease(f*7)*(1-Quint((f-.21f)/.79f));
                    var steam=q+new Vector2(11*Sin(j*4+f*4)+lean*f*6,-16-35*f);
                    Wash(Sigil.SmokePuff,steam,18+f*12,29+f*17,.27f*Sin(f*4),Cold,.67f*heat,f,Quint(f));
                    if(!quiet)Tissue(BranchLaw.Cinder,Sigil.Wick,steam-Y(4),10+10*f,24+14*f,
                        -.27f*Cos(f*4),Sea,.47f*heat,f,f*.84f);
                }
                Eddy(water,t*.43f,Sea);break;
            }
            case 5:WinterLetter(site,a,away,attention);break;
            case 6:WaitingRoom(site,a,day,attention);break;
            case 7:{
                var bed=a-Y(9);
                Shoot(bed,-1,attention);Shoot(bed,1,attention);
                for(int d=-1;d<=1;d+=2){
                    float f=ShorePhrases.Cycle(t,1404,d<0?0:.31f);
                    var pollen=Vector2.Lerp(d<0?z:r,bed,f);
                    pollen.Y-=(39+18*attention)*Sin(PI*f)+14;
                    Wash(Sigil.Petal,pollen,8,14,f*4,d<0?Honey:Green,.8f*Sin(PI*f),f);
                }
                float wing=ShoreWalk.Ease((attention-.035f)/.61f);
                Mote(bed-Y(9+wing*(50+6*Sin(3*t)))+X(24*lean+8*Cos(2*t)),
                    .43f+.35f*wing,false,wing);
                break;
            }
            case 8:{
                var disk=a-Y(41);
                float dir=z.X<a.X?-1:1;
                Cel(ShorePrint.Corona,disk,1.51f);
                Cel(Umbra,disk+X(19*dir*(1-attention)+lean*5)-Y(2),1.48f);
                float edge=ShoreWalk.Ease((attention-.45f)/.55f);
                var bead=disk+D(1.74f+dir*.8f+lean*.44f)*14;
                Lamp(bead,Honey,17,.86f*edge);
                if(!quiet)Wash(Sigil.SlashArc,disk,52,48,.42f*lean+PI*.5f,
                    Honey,.48f*edge,t*.55f,.19f);
                break;
            }
            case 9:{
                var flight=a-Y(73);
                float theta=ShorePhrases.Round(t,974);
                var p=flight+ShorePhrases.AirMail(theta);
                float angle=Atan2(20*Sin(theta),58*Cos(theta));
                float turn=ShoreWalk.Ease((.39f-Abs(Cos(theta)))/.39f);
                if(!quiet){
                    System.Span<Vector2> recent=stackalloc Vector2[21];
                    for(int j=0;j<recent.Length;j++){
                        float v=theta-j*(Tau*974/108000f);
                        recent[j]=flight+ShorePhrases.AirMail(v);
                    }
                    TideFX.Trail(recent,8+6*turn,Cold,alpha*.47f*Glass.Flash,t*.44f);
                    var feather=p-D(angle)*17;
                    Tissue(BranchLaw.Pinion,Sigil.Feather,feather,30,15,angle,Sea,.55f*turn,turn,.08f);
                }
                Plane(p,angle);
                Lamp(p+D(angle)*18,Honey,15,.61f*turn*turn);
                Letter(a-Y(13),.68f);break;
            }
            case 10:{
                Eddy(a,t*.45f,Sea);
                if(WellRay.Read(site.Other,out var ray)){
                    Constellation(a,ray,.42f+.58f*attention);
                    break;
                }
                for(int j=0;j<3;j++){
                    float f=(t*.39f+j*.333f)%1;
                    var q=a+new Vector2(9*Sin(6*f+2*j),18-f*52);
                    Cel(Globule,q,.42f+.39f*Rise(f),0,Sin(PI*f));
                }
                Lamp(a-Y(41+u*5),Honey,11);
                break;
            }
            case 11:{
                var bridge=a-Y(44);
                for(int d=-1;d<=1;d+=2){
                    var q=bridge+new Vector2(d*(17+12*attention),d*4*Sin(t*2.2f));
                    Cord(bridge-Y(19),q,Coral,5,4);
                    Pendant(q,d<0,.82f);
                }
                Lamp(bridge-Y(19),Sea,10);break;
            }
            case 12:RaceAt(site,a,z,visitor);break;
            case 13:SoundingSteps(site,a,away);break;
            case 14:{
                float stem=ShorePhrases.Round(t,768);
                float bend=ShorePhrases.Round(t,384);
                var rose=a+new Vector2(7*Sin(bend)+lean*4,-19-54*attention);
                Seam(a,rose,X(11*Cos(bend)),Green,.61f,10);
                if(!quiet){
                    var root=Vector2.Lerp(a,rose,.39f)+X(8*Cos(bend));
                    Tissue(BranchLaw.Petal,Sigil.Calyx,root,38,29,.16f*lean,Green,.71f,attention);
                }
                Bloom(rose,1.10f);
                for(int j=0;j<2;j++){
                    float f=j==0?stem:1.42f-ShorePhrases.Round(t,617);
                    var p=rose+new Vector2(Cos(f)*(22+j*8+8*attention),Sin(f)*(24-j*8+6*attention));
                    var shade=j==0?Coral:Honey;
                    float shine=ShoreWalk.Ease((Sin(f-.53f)-.73f)/.27f);
                    Tissue(BranchLaw.Petal,Sigil.Petal,p,14+4*shine,22,f+.21f*Sin(f),shade,.86f,.4f+.34f*Sin(f));
                    Lamp(p,shade,11,.43f*shine);
                }
                break;
            }
            case 15:{
                // Crossing the original light path reopens the shelter;
                // at night its tenant comes out to greet the visitor.
                var bridge=z-a;float d2=bridge.LengthSquared();
                float along=d2<1?0:System.Math.Clamp(Vector2.Dot(away,bridge)/d2,0,1);
                float shadow=1-ShoreWalk.Ease(((away-bridge*along).Length()-13)/19f);
                float open=Max(shadow,Main.dayTime?.11f:.78f+.22f*u);
                var pin=z-Y(10);
                Cradle(pin,open);
                Lamp(a,Honey,17,.45f);
                if(open>.48f){
                    float outwards=ShoreWalk.Ease((open-.48f)/.51f);
                    var pos=pin+new Vector2(18*Sin(t*2.8f)*outwards,-3-outwards*(24+7*Cos(t*3)));
                    Mote(pos,.55f+.32f*outwards,Cos(t*2.8f)>0,ShoreWalk.Ease(outwards*4));
                    if(outwards<.998f)Cradle(pin,open,1-outwards);
                }
                break;
            }
            case 16:{
                // Keep the measured fix. Its reflection lingers at the
                // original height while the vane rises to face the reader.
                var centre=a-Y(17+47*attention);
                float bearing=.41f*lean+.12f*Sin(t*1.8f);
                Seam(a,centre,X(2.7f*Sin(t*1.2f)),Cold,.42f,9);
                Wash(Sigil.Crest,a,42,14,-.05f,Cold,.42f,t*.24f,.11f);
                Wash(Sigil.Crest,centre,61,51,t*.2f,Sea,.51f,t*.16f,.09f);
                Cel(ShorePrint.Compass,centre,1.45f+.28f*attention,bearing);
                Cel(North,centre,.83f+.24f*attention,-bearing,tint:Sea.Core);
                Lamp(centre+D(bearing-PI*.5f)*12,Honey,14,.38f+.31f*attention);
                break;
            }
            case 17:{
                var boat=a+new Vector2(109*Sin(ShorePhrases.Round(t,378)),Min(172,z.Y-a.Y));
                var q=boat+X((1-attention)*29*Sin(t*1.6f));
                var lens=a-Y(18+46*attention);
                Seam(a,lens,X(4*Sin(t*2.3f)),Honey,.81f,9);
                Wash(Sigil.Crest,a,31,12,.02f,Honey,.42f,t*.29f);
                Beam(lens,q,Honey,.60f);
                Cel(Tower,lens,1.52f);
                Tissue(BranchLaw.Cinder,Sigil.Wick,lens-Y(1),12,17,.06f*lean,Honey,.52f+.29f*attention);
                Boat(boat,.9f,Cold);break;
            }
            case 18:{
                var dial=a-Y(41);
                Cel(Sundial,dial,2.29f);
                var axis=D(day*PI-PI);
                Hand(dial,day*PI-PI,17,Main.dayTime?Honey:Cold);
                Cel(Main.dayTime?ShorePrint.Corona:Umbra,dial+axis*17,.64f);
                Cel(Main.dayTime?Umbra:ShorePrint.Corona,dial-axis*17,.51f);
                break;
            }
            case 19:ReadLetters(site,a,attention);break;
        }
    }
}
