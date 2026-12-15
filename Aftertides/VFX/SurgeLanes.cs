using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    // A trough projected on a contact *radius*, not on its medial axis.
    // A pair of tight windward lips and a loose lee eddy mark each reach.
    // Never join the bank from the actor all the way to the target.
    static void RushBank(Vector2 source,Vector2 d,Vector2 n,int id,int side,
        float span,float length,float radius,float close,float u,float f,
        float travel,float strength,Spectrum wash)
    {
        float reach=length-span-radius*.30f;
        if(reach<8)return;
        int sectors=Math.Clamp((int)(reach/231)+1,2,5);
        float seal=EaseInOutQuint((u-.19f)/.77f);
        float stretch=EaseOutExpo((u+.1f)*1.61f);
        var outside=n*side;
        float start=0;
        for(int i=0;i<sectors;i++){
            float phase=side*2.14f+i*3.37f+id*.63f;
            float swing=Sin(phase+travel*1.97f);
            float end=reach*((i+1==sectors?1:(i+1f+.11f*swing)/sectors));
            float extent=end-start;
            float baseAt=span+start+extent*(.52f+.06f*swing);
            start=end;
            var root=source+d*baseAt+outside*close;
            if(!Near(root,extent+40))continue;
            float speed=travel*(1.04f-.19f*side);
            float curl=Sin(phase+2.93f*speed);
            float lift=(.37f+.63f*stretch)*extent;
            float gap=(.37f-.11f*swing+.08f*seal)*lift;
            float lobe=(.30f+.09f*curl+.08f*seal)*lift;
            var lip=root+d*gap;
            var foot=root-d*lobe;
            float width=(29+side*4+6*curl)*(1-.13f*seal);
            float interior=close*(.28f+.13f*curl)*(1-.52f*f);
            float swell=25+10*curl-15*seal;
            var peak=root+d*(.13f*lift)+outside*swell;
            var hollow=root-d*(.17f*lift)-outside*(interior*.68f);
            float value=strength*(.85f+.14f*curl);
            Draft(lip,peak,hollow,foot,width,wash,value,-speed,.15f-.09f*seal);
            if(!Glass.Quiet){
                var hook=lip-d*(.21f*lift)-outside*(interior*1.23f);
                var eye=root-d*(.12f*lift)-outside*(interior*1.46f);
                Draft(hook,eye,hollow,foot-d*(.09f*lift),width*.69f,
                    wash,value*.72f,speed+.26f,.13f);
            }
        }
    }

    // Keel is a radius, not a centreline. The two travelling banks of the
    // displaced channel follow it to the precise end of the coming charge.
    internal static void Keel(SpriteBatch _,Vector2 p,Vector2 d,int id,float radius,int age,int clock,float length)
    {
        d=d.SafeNormalize(Vector2.UnitX);
        var n=N(d);var end=p+d*length;
        if(!Direct(p,end,radius+93))return;
        int before=age-clock+2;
        float u=Unit(age/(float)Math.Max(1,clock)),f=EaseInCubic(u),a=d.ToRotation();
        float close=radius+13*(1-f);
        float travel=age*.052f;
        var source=Voices[id];
        var color=Forecast(source);
        int key=unchecked(0x42c810+id*4583+((int)Main.GameUpdateCount-age)*9273);
        // A travelling trough, not lit parallel rails. The dark pressure field
        // and outer curls predict the real width. Displaced water is pushed
        // toward the mouth of the charge, thinning out before it reaches the NPC.
        float span=Min(length*.21f,93);
        float extent=EaseOutExpo((age+2)/23f);
        // Keep the underpainting in short eddies. A single smoke card
        // stretched to 1200 px leaves a pair of sharp, ruler-straight cuts.
        float reach=length-span;
        int pockets=Math.Clamp((int)(reach/260)+1,2,5);
        for(int m=0;m<pockets;m++){
            float q=(m+.47f+.13f*Sin(m*2.73f+travel))/pockets;
            float sidewind=Sin(m*2.69f-travel*.87f);
            var middle=p+d*(span+reach*q)+n*(close*.19f*sidewind);
            float roll=a+.21f*sidewind;
            var pad=X(Min(353,reach/pockets*1.25f),(close*(1.59f+.29f*sidewind)+13)*extent);
            TideFX.Stamp(Sigil.SmokePuff,middle,pad,roll,color,.28f+.14f*f,
                travel+.19f*m,.08f,false,(m&1)==1);
        }
        // The forecast extends to the true end of the dash. When the tip is
        // beyond the display the crest still has to cross the visible water.
        var half=X(Max(1280,Main.screenWidth),Max(720,Main.screenHeight))*.5f;
        var margin=half-X(44,52);
        var from=p-half;
        float clipX=Abs(d.X)<.001f?length:(MathF.CopySign(margin.X,d.X)-from.X)/d.X;
        float clipY=Abs(d.Y)<.001f?length:(MathF.CopySign(margin.Y,d.Y)-from.Y)/d.Y;
        float passage=Math.Clamp(Min(clipX,clipY),span,length);
        float distant=Ramp(0,184,length-passage);
        var bow=end-d*(radius*.51f);
        int strands=Glass.Quiet?1:2;
        Span<Vector2> steps=stackalloc Vector2[30];
        for(int side=-1;side<=1;side+=2){
            var signal=id==18&&side<0?Cold:source;
            var c=id==18&&side<0?Forecast(Cold):color;
            var cap=end+n*(radius*.63f*side);
            float hush=.37f+.21f*f;
            if(id<19)RushBank(p,d,n,id,side,span,length,radius,close,u,f,travel,hush,c);
            else for(int strand=0;strand<strands;strand++){
                float drift=strand==0?1f:.62f+side*.12f;
                float cover=strand==0?1:Min(1,.51f+age*.024f);
                float arc=travel*.73f+side*1.81f+strand*2.26f;
                int used=0;
                for(int j=0;j<steps.Length;j++){
                    used++;
                    float k=j/(steps.Length-1f);
                    float t=drift-k*cover;
                    float x=span+(length-span-radius*.39f)*Max(0,t);
                    float ripple=Sin(9*t-arc*3+side)*(9+2*side)+4*Cos(17*t-arc*4);
                    // The outside seam hugs the contact radius at release.
                    // Its secondary wake folds in, never a second outer lane.
                    float roll=Sin(5.9f*t-arc)*.41f+.5f;
                    float hook=strand==0?0:close*(.12f+.62f*roll);
                    float y=close-ripple*(1-.73f*f)-hook-radius*.16f*Ramp(.89f,1,t);
                    steps[j]=p+d*x+n*(side*y);
                    if(t<=0)break;
                }
                TideFX.Trail(steps[..used],(strand==0?49:32)*(1-.17f*f),c,
                    strand==0?hush:hush*.73f,-travel*(strand==0?1:1.43f)+side*.52f,.24f-.13f*f);
            }
            // Unequal, rolling pressure fronts replace equally spaced chevrons.
            float tide=Unit(.13f+u*(side==1?.91f:1.14f));
            float b=.82f-.64f*tide;
            float x0=span+b*(passage-span);
            var lip=p+d*x0+n*(side*close);
            float size=EaseOutBack(Min(1,(age+side*2)/19f));
            // Different material is displaced at each shore. Never print the
            // full fish or a replica of a lethal shot along a warning path.
            var crest=id switch{0=>Sigil.Crest,2=>Sigil.Feather,4=>Sigil.Ghostlight,5=>Sigil.Hoarfrost,
                8=>Sigil.Meridian,9=>Sigil.Conch,12=>Sigil.TimeEye,14=>Sigil.Calyx,
                17=>Sigil.Fissure,18=>Sigil.Mantle,19=>Sigil.Mantle,_=>Sigil.SlashArc};
            float lean=crest switch{Sigil.Mantle=>PI-.41f*side,Sigil.Calyx=>1.17f*side,
                Sigil.Meridian=>-.72f*side,Sigil.Feather or Sigil.Hoarfrost=>.86f+.21f*side,
                Sigil.Conch=>-PI*.5f+.19f*side,Sigil.Ghostlight=>PI*.5f-.2f*side,
                Sigil.TimeEye=>.31f*side*(1-f),_=>side*.38f};
            var volume=crest switch{
                Sigil.Conch or Sigil.Ghostlight=>X(62+side*11,98+side*18),
                Sigil.TimeEye=>X(63+side*6,56+side*8),Sigil.Feather=>X(44,85+side*18),
                Sigil.Hoarfrost=>X(60,84+side*17),_=>X(109+26*side,52+9*side)};
            if(id is 0 or 2 or 4 or 9 or 14 or 18){
                var flowType=id switch{0 or 9=>Current.Breaker, 4=>Current.Fall, _=>Current.Vein};
                TideFX.Infuse(crest,lip,volume*(.71f*size),a+lean,c,(.55f-.16f*f)*Room(lip),
                    age+side*4,.08f+.16f*f,side>0,.72f,flowType);
            }else
                TideFX.Stamp(crest,lip,volume*(.68f*size),a+lean,c,(.53f-.19f*f)*Room(lip),
                    travel,.08f+.16f*f,false,crest is Sigil.Crest or Sigil.SlashArc or Sigil.Conch&&side>0);
            if(distant>.05f){
                var hook=lip-d*45-n*side*close*.49f;
                var under=lip-d*101+n*side*.11f*close;
                Plume(lip,hook,under,under-d*96+n*side*9,31,c,
                    .61f*distant*Room(lip)*extent,-travel,.13f);
                if(before is >=0 and <3){
                    Notice(lip,before,signal,25,.73f*distant,a);
                    TideFX.Spray(key+327+side,lip,-d*3.11f+n*side*1.79f,Grain(id),c,8,4.71f,21,8,.13f);
                }
            }
            if(!Glass.Quiet&&age%9<3)
                TideFX.Spray(key+side+age/9*29,lip,n*side*2.03f+d*4.3f,
                    Grain(id),c,3,2.14f,19,7,.13f);
            if(before is >=0 and <3){
                Notice(cap,before,signal,27,.77f,a);
                TideFX.Spray(key+200+side,cap,-d*2.33f+n*(3*side),Grain(id),c,4,2.92f,17,7,.12f);
            }
        }
        // The receiving lip folds in. No cut, circular blast or projected
        // body at the far end of the path until the boss actually arrives.
        var hookTip=end-d*3;
        for(int side=-1;side<=1;side+=2){
            var wet=n*(side*close);
            var bank=bow+wet*.73f;
            var pool=bow-d*(.57f*close)+wet;
            Plume(bank,end+wet*.46f,hookTip+wet*.18f,hookTip,17+6*f,color,.52f,side*travel,.11f);
            if(!Glass.Quiet)
                Plume(bank,pool,bank-d*(1.13f*close),pool-d*(1.69f*close),15,color,.43f,-side*travel,.17f);
        }
    }

    internal static void Sweep(SpriteBatch _,Vector2 p,Vector2 d,int id,float turn,float q)
    {
        float a=d.ToRotation(),f=EaseInCubic(q);
        var c=Forecast(Voices[id]);
        for(int k=0;k<(Glass.Quiet?1:2);k++){
            float radius=k==0?191:389;
            float s=a+turn*(.42f+.57f*f);
            Rill(p,s,-turn*(.39f+.48f*f),radius,radius*.96f,1,15+7*f,c,.56f+.21f*f,q);
            TideFX.Stamp(Sigil.Feather,p+U(s)*radius,X(13,27),s+(turn<0?PI:0),c,.83f,q);
        }
    }
    // One immutable view of an actual warning/beam. A stream has no width
    // outside the active lane; the two rests in a chord are never synthesised.
    readonly partial struct Channel
    {
        internal readonly int id,key,age,clock;
        internal readonly bool laser,organ,lunar;
        internal readonly Vector2 p,d,n,end;
        internal readonly Spectrum c;
        internal readonly float length,heading,u,tension,flow;
        readonly Vector2 body;
        readonly float shield;
        readonly bool firstFoot,chorus;
        readonly int fret,octave;
        internal Channel(Vector2 at,Vector2 axis,int part,int time,int delay,bool beam,float range,int slot)
        {
            id=part;age=time;clock=delay;laser=beam;
            p=at;d=axis.SafeNormalize(Vector2.UnitY);n=N(d);length=range;end=p+d*range;
            heading=d.ToRotation();key=unchecked(0x3a6e920+slot*59021+part*80779);
            organ=part==13;
            lunar=id==18&&Lunar(EchoMode.Lance,0,d);
            c=lunar?Cold:Voices[id];
            u=Unit(time/(float)Math.Max(1,delay));tension=EaseInCubic(u);
            flow=time*.032f+R(key);
            body=default;shield=0;
            firstFoot=true;chorus=false;fret=octave=0;
            foreach(var npc in Main.ActiveNPCs){
                if(npc.ModNPC is not TideLord lord||lord.Index!=part)continue;
                if(organ){
                    var form=lord.SprayCue;
                    float home=form.mark.X-Main.screenPosition.X;
                    fret=Math.Clamp((int)Round((p.X-home)/109f),-5,5);
                    octave=Mod(form.tick,768)/128;
                }
                // The protected socket follows the same painted face as the
                // NPC. Do not "protect" the centre of a large skirt while an
                // overbright shaft still passes over a crown or black sun.
                var (socket,span)=part switch{
                    3=>(X(-10,-43),103),   6=>(X(-13,-31),101),
                    8=>(X(4,-71),111),     9=>(X(npc.spriteDirection==1?36:-36,11),147),
                    10=>(X(9,-16),115),    11=>(X(0,-72),98),
                    13=>(X(1,6),128),      14=>(X(npc.spriteDirection==1?-22:22,-73),111),
                    16=>(X(20,-5),107),    17=>(X(47,3),113),
                    19=>(X(4,-66),143),    _=>(Vector2.Zero,94)
                };
                body=npc.Center-Main.screenPosition+socket.RotatedBy(npc.rotation)*npc.scale;
                shield=span*npc.scale;
                // A radial ensemble shares a single muzzle. Do not paint a
                // dozen coincident flashes, nor depend on projectile draw order.
                if(beam&&part is 8 or 10 or 14 or 16 or 17 or 19){
                    foreach(var peer in Main.ActiveProjectiles){
                        if(peer.identity==slot||peer.ModProjectile is not Echo||
                            (int)peer.ai[0]!=npc.whoAmI||
                            (EchoMode)(int)peer.ai[1] is not (EchoMode.Beam or EchoMode.Compass)||
                            Vector2.DistanceSquared(peer.Center-Main.screenPosition,p)>1f)continue;
                        chorus=true;
                        if(peer.identity<slot){firstFoot=false;break;}
                    }
                }
                break;
            }
        }
        float Cover(Vector2 at)
        {
            float actor=shield<=0?1:.16f+.84f*Ramp(shield*.27f,shield,Vector2.Distance(at,body));
            return actor*Room(at);
        }
        // Withdraw the channel's body colour, not its geometric reach. The
        // ridgeline tightens to the true firing axis on the last 3 updates.
        internal void Warning(bool rear=false)
        {
            if(id==18&&!laser){if(!rear)Migration();return;}
            if(id==7&&!laser){if(!rear)Cotyledon();return;}
            if(id==16){
                if(laser)Chart(rear);else if(!rear)Almanac();
                return;
            }
            // Background owns the hollow banks of a beam. Never lay
            // a second, coincident track across the combatants in front.
            var cue=age-clock+3;
            float lead=EaseOutExpo((age+1)/17f);
            float tide=.35f+.65f*lead;
            float phase=R(key+103)*Tau;
            bool inward=!laser&&id==10;
            const float horizon=458;
            if(inward)Inrush(horizon,38-16*tension,(.29f+.16f*tension)*tide);
            else if(!laser||rear)Banks(lead,.68f+.32f*tide);
            if(rear)return;
            // Compact packets of energy, unevenly spaced & skewed. A single
            // pump pulse and its backwash, rather than marks tiled down a staff.
            int packets=inward?1:2;
            for(int j=0;j<packets;j++){
                int salt=unchecked(key+j*23633);
                // The witness travels back into the throat. The lethal
                // surge travels the other way, after the final cue.
                float wake=Fract(R(key+19)+j*(organ?.513f:.454f)+.081f*S(salt+32)-u*(.58f+.051f*S(key+46)));
                if(inward)wake=Unit(.08f+R(salt+32)*.17f+u*.61f);
                float t=wake*(inward?horizon:length);
                var at=p+d*t;
                if(!Near(at,141))continue;
                float appear=Ramp(0,.09f,wake)*Ramp(1,.93f,wake);
                float alpha=(.33f+.19f*tension)*tide*appear*Cover(at)*(.90f+.13f*S(salt+1));
                if(alpha<.04f)continue;
                if(inward)alpha*=1-.52f*tension;
                float drift=Sin(phase-j*2.21f+u*6);
                if(organ)Voicing(at,drift,salt,alpha);
                else if(id is >=1 and <=5)Estuary(at,drift,salt,alpha);
                else if(id is >=6 and <=9)Straits(at,drift,salt,alpha);
                else if(id is 10 or 11 or 14)Soundings(at,drift,salt,alpha);
                else if(id is 17 or 19)Abyss(at,drift,salt,alpha);
                if(!Glass.Quiet&&Mod(age+(int)(R(salt+9)*17),18)<3)
                    TideFX.Spray(unchecked(salt+1553),at,d*(-1.58f)+n*(1.17f*drift),
                        Grain(id),Forecast(c),organ?3:2,1.45f,16,6,organ?-.085f:.046f);
                if(!inward&&cue is >=0 and <3&&appear>.44f){
                    Notice(at,cue,c,organ?24:19,alpha*.87f,heading);
                    TideFX.Spray(unchecked(salt+193),at,-d*1.41f,Grain(id),c,3,2.25f,12,6,.082f);
                }
            }
            if(!Near(p,157)||!firstFoot)return;
            float open=1-tension;
            float socket=(.33f+.31f*tension)*tide*Cover(p);
            if(id is >=1 and <=5)EstuaryRoot(socket);
            else if(id==10&&!laser)Eyelet(socket);
            else if(id==11)Incense(socket);
            else if(id==17)BeaconStart(socket);
            else if(id==19)ReturningStart(socket);
            else{
                TideFX.Stamp(Sigil.SlashArc,p,X(29+36*open,35+31*open),heading-.62f,Forecast(c),socket,
                    flow,.09f,true);
                Flare(p,heading,21+14*tension,Forecast(c),socket,flow);
            }
            Notice(p,cue,c,26,.69f,heading);
            if(cue is >=0 and <3)TideFX.Spray(unchecked(key+852),p,-d*1.53f,Grain(id),c,4,2.5f,14,6,.054f);
        }
        // The inward notes are travelling projectiles, not 1,270 px
        // instant rays converging to a white wheel hub at the target.
        void Inrush(float horizon,float width,float heat)
        {
            float wobble=.52f+.48f*Sin(heading*3+u*4.17f);
            float slope=R(key+705)-.5f;
            float reach=horizon*(.67f+.13f*wobble+.16f*tension+.06f*slope);
            float breath=1-.76f*tension;
            float swell=13*breath;
            float tide=Sin(heading*2.7f+flow*3);
            Span<Vector2> pull=stackalloc Vector2[19];
            for(int j=0;j<pull.Length;j++){
                float b=j/(pull.Length-1f);
                float swirl=Sin(5.7f*b-.59f*flow+heading)*.67f+tide*.42f;
                float flex=Sin(PI*b)*swell*(swirl+Sin(13*b-4*flow)*.26f);
                pull[j]=p+d*(b*reach)+n*flex;
            }
            TideFX.Trail(pull,width*(1.16f+.27f*wobble),Forecast(c),heat*1.25f,
                flow*1.27f,.34f-.21f*tension,false,body,shield);
        }
        void Voicing(Vector2 at,float drift,int salt,float alpha)
        {
            // Pipes beat down, trapped air moves up. No arrows and no
            // superimposed, equally sized copies of a complete pressure ring.
            float reach=42+29*R(salt+748);
            float span=23+13*R(salt+431)-9*tension;
            float lift=Sin(flow*4.15f+R(salt+292)*Tau);
            float side=R(salt+7)>.5f?1:-1;
            var lip=at+d*7+n*(side*5);
            var vent=at-d*(reach+23)+n*(drift*8);
            Plume(lip,at+d*12+n*(side*span),at-d*reach+n*(side*span*1.35f),vent,26,c,
                alpha*.74f,flow,.19f);
            Plume(at-d*reach,at-d*32-n*(side*span*.91f),at-d*9-n*(side*span*.71f),
                at+d*6+n*(drift*4),18,Brass,alpha*.65f,-flow,.15f);
            // Only the empty throat is offered as a warning. The
            // engraved conch surfaces on the actual downbeat in Active.
            if(!Glass.Quiet)
                TideFX.Stamp(Sigil.Foam,vent+n*(lift*12),X(16+6*drift,31),.38f*drift,c,alpha*.71f,-flow);
        }
        // Presentation contact only: a phasing beam continues through terrain.
        // Never replace hostile collision or shorten the 1,270 px hazard.
        bool Surface(out Vector2 at)
        {
            at=default;
            if(Main.maxTilesX<16||Main.maxTilesY<16)return false;
            Vector2 origin=p+Main.screenPosition;
            int lastX=-1,lastY=-1;
            for(float t=10;t<length-9;t+=9){
                var q=origin+d*t;
                int x=(int)(q.X/16),y=(int)(q.Y/16);
                if(x==lastX&&y==lastY)continue;
                lastX=x;lastY=y;
                if(!WorldGen.InWorld(x,y,3)||!WorldGen.SolidTile(x,y))continue;
                float hit=t;
                if(Abs(d.X)>.01f)hit-=Abs(q.X-(x+(d.X<0?1:0))*16f)/Abs(d.X);
                if(Abs(d.Y)>.01f){
                    float ty=t-Abs(q.Y-(y+(d.Y<0?1:0))*16f)/Abs(d.Y);
                    hit=Abs(d.X)>.01f?Max(hit,ty):ty;
                }
                at=p+d*Max(0,hit);
                return Near(at,97);
            }
            return false;
        }
        internal void Active(float fade,bool rear=false)
        {
            int live=age-clock;
            float loss=EaseInOutQuint(1-fade);
            float gain=.96f-.13f*loss;
            float run=live*.122f+R(key);
            // Keep the continuous 12 px core clear even through the boss;
            // the two peripheral sheets and out-of-phase pressure knots thin.
            Span<Vector2> beam=stackalloc Vector2[2]{p,end};
            bool curtain=id is 3 or 13||chorus||id==17;
            float rearGain=organ?.48f:curtain?.66f:.56f,frontGain=organ?.55f:curtain?.48f:.63f;
            bool compass=id==16;
            // Ten beam starts can occupy the very same texel. Preserve
            // the complete cutting edge, but leave a separate shoulder in
            // the rear pass for the graduated housing at that intersection.
            if(compass){
                TideFX.Trail(beam,rear?29:23,c,gain*(rear?.52f:.46f),
                    run,.061f*loss,true,rear?p:body,rear?119:shield);
                if(!rear)Quadrant(live,1-.48f*loss);
            }else TideFX.Trail(beam,rear?34:curtain?23:27,c,gain*(rear?rearGain:frontGain),
                run,.075f*loss,true,rear?null:body,shield);
            if(rear&&organ)OrganFlow(live,gain,loss);
            else if(rear&&!Glass.Quiet){
                Span<Vector2> eddy=stackalloc Vector2[48];
                float seed=R(key+4)*Tau;
                for(int i=0;i<eddy.Length;i++){
                    float f=i/(eddy.Length-1f);
                    float ripple=Sin(49*f-2.5f*run+seed)+.53f*Sin(27*f+1.83f*run);
                    float entry=compass?50:0;
                    eddy[i]=p+d*(entry+(length-entry)*f)+n*(5*ripple);
                }
                TideFX.Trail(eddy,compass?37:43,c,(compass?.21f:.34f)*gain,run*1.44f,.30f+.1f*loss,true);
            }
            if(rear)return;
            for(int k=0;k<=1;k++){
                var cap=k==0?p:end;
                if((k==0&&(!firstFoot||compass))||!Near(cap))continue;
                var dir=d*(k==0?1:-1);
                float power=gain*(.39f+.61f*Cover(cap))*(k==0&&chorus?.78f:1);
                TideFX.Stamp(Sigil.Fissure,cap,X(45,72),heading+.5f*PI,c,power,run);
                TideFX.Stamp(Sigil.SlashArc,cap,X(55,69),heading+PI*k-.3f,c,.72f*power,run,.09f,true);
                Peak(cap,live,c,85,power);
                if(Mod(live,7)<3)
                    TideFX.Spray(unchecked(key+39*k),cap,dir*4.12f,Grain(id),c,9,5.7f,22,9,.12f);
            }
            if(Surface(out var at)){
                float alpha=Cover(at)*gain;
                TideFX.Stamp(Sigil.Fissure,at,X(63,34),heading+PI*.5f,c,.88f*alpha,run,.13f);
                TideFX.Stamp(organ?Sigil.Foam:Sigil.ImpactStar,at-d*7,X(36,33),heading,c,.83f*alpha,run);
                if(live%6<3)
                    TideFX.Spray(unchecked(key+94),at,-d*3.24f,Sigil.SharpSpark,c,8,5.78f,16,6,.25f);
            }
            if(organ){Descant(live,gain,loss);return;}
            // Broken packets enter the playfield even when both ends of the
            // physical beam are off camera. The glow withdraws near the face.
            int packets=compass?(Glass.Quiet?1:2):Glass.Quiet?2:4;
            for(int j=0;j<packets;j++){
                int salt=unchecked(key+54*j+750);
                float h=Fract(live*(.032f+.006f*R(key+3))+R(key+55)+j*.26f+.068f*S(salt));
                if(compass)h=Fract(live*(.023f+.004f*R(key+3))+R(key+55)+j*.47f);
                var at2=p+d*(compass?103+(length-103)*h:length*h);
                if(!Near(at2,110))continue;
                float alpha=Cover(at2)*gain;
                if(compass)alpha*=.88f*Ramp(0,.09f,h)*Ramp(1,.93f,h);
                if(alpha<.14f)continue;
                float lean=S(salt);
                var knot=at2+n*(6*lean);
                if(id==3)Glaze(knot,lean,run,alpha,j,h);
                else if(id is 6 or 8 or 9)Burnish(knot,lean,run,alpha);
                else if(id is 10 or 11 or 14)Refraction(knot,lean,run,alpha);
                else if(id is 16 or 17 or 19)AbyssRun(knot,lean,run,alpha);
                if(live<3&&j==1&&!compass)Peak(knot,live,c,53,alpha*.76f);
                if(Mod(live+j*3,9)<3&&!Glass.Quiet)
                    TideFX.Spray(salt,knot,d*4.88f+n*(lean*2),Sigil.SharpSpark,c,
                        5,3.38f,19,5,.076f);
            }
        }
    }
    internal static void Load(SpriteBatch _,Vector2 p,Vector2 shot,int id,int age,int clock,int slot)
    {
        float length=shot.Length()*140;
        if(length<1||!Direct(p,p+shot*140,117))return;
        new Channel(p,shot,id,age,clock,false,length,slot).Warning();
    }
    internal static void LaneBack(Vector2 p,Vector2 d,int id,int age,int clock,bool quiet,float fade,int slot)
    {
        const float length=1270;
        if(!Direct(p,p+d*length,140))return;
        var lane=new Channel(p,d,id,age,clock,true,length,slot);
        if(quiet)lane.Warning(true);else lane.Active(fade,true);
    }
    internal static void Lane(SpriteBatch _,Vector2 p,Vector2 d,int id,EchoMode kind,float age,int clock,
        bool quiet,float fade,int slot)
    {
        const float length=1270;
        if(!Direct(p,p+d*length,140))return;
        var lane=new Channel(p,d,id,(int)age,clock,true,length,slot);
        if(quiet)lane.Warning();else lane.Active(fade);
    }
}

