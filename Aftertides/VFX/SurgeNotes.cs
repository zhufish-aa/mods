using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    // The coloured physical sprite is ordinary pixel art. Every glow, wake,
    // flash and shard is from the shared monochrome library and deferred renderer.
    static void Jewel(SpriteBatch b,int id,Vector2 at,float angle,float width,float inhale,
        float alpha)
    {
        var src=new Rectangle(id%5*64,id/5*64,64,64);
        b.Draw(Ink.Art("Surge/Forms"),at,src,Color.White*Unit(alpha),angle,X(32,32),
            X(width*(1+inhale),width*(1-.56f*inhale))/64,
            SpriteEffects.None,0);
    }
    // Preserve the material inlay. Trim the first few *travelled* pixels so
    // its visible tip is not erased by the additive head of the ribbon.
    static int Behind(Span<Vector2> path,int count,float visible)
    {
        for(int j=1;j<count;j++){
            float length=(path[j-1]-path[j]).Length();
            if(length<=visible){visible-=length;continue;}
            var head=Vector2.Lerp(path[j-1],path[j],visible/length);
            path[j..count].CopyTo(path[1..]);
            path[0]=head;
            return count-j+1;
        }
        return 0;
    }
    internal static void Moving(SpriteBatch b,Projectile projectile,int id,EchoMode kind,int age,float trait,
        Vector2 launch,bool quiet,float fade,Vector2 origin)
    {
        var p=projectile.Center-Main.screenPosition;
        if(!Near(p,152))return;
        bool luna=id==18&&Lunar(kind,trait,launch,projectile.identity);
        var color=luna?Cold:Voices[id];
        if(id==7)color=RootPitch(kind,color);
        int key=NoteKey(projectile,0);
        bool bud=kind==EchoMode.Bud,spin=kind==EchoMode.Orbit;
        bool reverse=kind==EchoMode.Reverse;
        int after=age-(int)trait,spent=kind==EchoMode.Lance?after:id==0&&kind==EchoMode.Wave?age-5:age-1;
        // Gold sand is returning; turquoise grains are still outbound.
        // Colour and a shorter taper keep the two salvos visually separate
        // when an apex from the earlier one meets the new expanding front.
        bool homeward=(id is 12 or 16)&&reverse&&after>=24;
        if(homeward)color=Tint(color,Brass,.87f);
        else if(id==16&&reverse)color=Tint(color,Brass,after<0?.33f:.40f+.43f*EaseInOutQuint(after/24f));
        bool hold=reverse&&after is >=0 and <24;
        float flow=age*.047f+R(key);
        float fadeOut=EaseInOutQuint(1-fade);
        float soften=Room(p)*(.94f-.74f*fadeOut);
        if(id==18&&(uint)(int)projectile.ai[0]<Main.maxNPCs&&Main.npc[(int)projectile.ai[0]] is {active:true} owner)
            soften*=.19f+.81f*Ramp(65,171,Vector2.Distance(owner.Center,projectile.Center));
        // A five-tick, distance-capped wake keeps two consecutive
        // projectiles distinct even in the same lane. The freshly
        // unfurled bud retains its own petal choreography below.
        int follow=Math.Clamp(spent+1,0,breakerCount(id,kind));
        static int breakerCount(int ownerId,EchoMode tone)
            =>ownerId==0&&tone is EchoMode.Wave or EchoMode.Lance?6:
              tone is EchoMode.Lance or EchoMode.Ember?4:5;
        // Giving every new petal a full-length tail would weld the entire
        // salvo into a rigid asterisk for the first several updates.
        bool sprout=kind==EchoMode.Curl&&Abs(Abs(trait)-.006f)<.00001f&&id is 7 or 14 or 15 or 19;
        if(sprout)follow=Math.Min(follow,2+(int)(8*EaseInOutQuint((spent-3)/15f)));
        // Five ticks separate the caldera droplets. The first few paces of
        // each ember leave a negative gap to the following, still lethal head.
        bool cinder=id==4&&kind==EchoMode.Ember;
        if(cinder)follow=Math.Min(follow,3+Math.Clamp((spent-22)/8,0,5));
        if(reverse&&after>=24)follow=Math.Min(follow,after-23);
        if(homeward)follow=Math.Min(4,follow);
        if((id is 16 or 18)&&kind==EchoMode.Turn&&age>=37)follow=Math.Min(follow,age-36);
        if(hold)follow=0;
        Span<Vector2> path=stackalloc Vector2[11];
        int count=Travel(projectile,projectile.oldPos,Main.screenPosition,path,follow);
        var d=(count>1?path[0]-path[1]:projectile.velocity).SafeNormalize(Vector2.UnitX);
        if(hold)d=id is 12 or 16?launch.SafeNormalize(d).RotatedBy(PI*EaseInOutQuint((after-8)/16f)):
            -launch.SafeNormalize(d);
        if(quiet){
            Sleeping(projectile,id,kind,age,p,origin,path[..count],d,flow,color,soften);
            return;
        }
        var n=N(d);
        float a=d.ToRotation();
        bool broad=kind is EchoMode.Wave or EchoMode.Lance or EchoMode.Ember;
        bool breaker=id==0&&kind is EchoMode.Wave or EchoMode.Lance;
        float thickness=breaker?34:cinder?17:broad?23:spin?16:21;
        float rise=EaseOutExpo((spent+1)/9f);
        float arm=EaseInCubic((age-36)/7f);
        var sourcePoint=origin;
        float inset=id==18?Migrant(projectile,path[..count],d,luna,kind,
            age,spent,flow,soften,fadeOut,color):breaker?6:spin?8:5.5f;
        count=Behind(path,count,inset);
        if(count>1){
            float remaining=breaker?69:broad?48:52;
            for(int i=1;i<count;i++){
                Vector2 seg=path[i]-path[i-1];
                float len=seg.Length();
                if(len>remaining&&len>.01f){
                    path[i]=path[i-1]+seg*(remaining/len);
                    count=i+1;
                    break;
                }
                remaining-=len;
            }
        }
        if(id==16&&kind==EchoMode.Lance){
            float tooth=Graduation(projectile,age);
            count=ToothTrail(path,count,tooth);
            thickness*=.59f+.5f*tooth;
        }
        if(count>1&&!hold){
            float gain=(id==18?.68f:.74f)*soften;
            TideFX.Trail(path[..count],thickness*(.65f+.35f*rise),color,gain,flow,fadeOut*.8f);
            if(breaker&&!Glass.Quiet){
                // Foam peels from the real sine-wave history, not a straight chord.
                for(int j=0;j<count;j++){
                    float h=j/(float)(count-1);
                    path[j]+=n*(Sin(h*PI)*(7+4*Sin(flow*2+j*.19f)));
                }
                TideFX.Trail(path[..count],14,color,.45f*soften,-flow*.68f,fadeOut*.88f);
            }
        }
        if(bud&&id is 7 or 15){
            Fruit(b,projectile,id,p,launch.SafeNormalize(d),age,flow,soften,color);
            return;
        }
        float width=breaker?33:bud?34+9*arm:spin?31:kind==EchoMode.Lance?35:30;
        
        float motion=.064f*Sin(Tau*R(key)+(.8f+R(key+5))*age*.25f);
        if(bud){
            float snap=EaseInCubic((age-56)/14f);
            int armed=age-43;
            float bloom=EaseOutExpo((armed+1)/11f);
            float husk=.87f;
            width=24+5*arm+10*bloom+7*snap;
            if(armed is >=0 and <17){
                float burn=EaseInOutQuint((armed+1)/17f);
                TideFX.Stamp(Sigil.SlashArc,p-d*7,X(29+32*bloom,27+26*bloom),a-.42f,color,
                    .79f*Room(p),flow,burn,true);
                TideFX.Stamp(Sigil.TornRing,p,X(27+35*bloom,25+22*bloom),a+.47f*bloom,
                    Brass,.61f*Room(p),-flow,burn,true);
                Peak(p,armed,Brass,41,.83f,2);
                if(armed<3)TideFX.Spray(NoteKey(projectile,323),p,-d*2.31f,Sigil.Petal,
                    color,7,3.83f,21,11,.11f);
            }
            for(int s=-1;s<=1;s+=2){
                float e=.54f+.19f*Sin(age*.14f+s);
                var budlip=p+n*s*(4+2*arm+7*bloom-5*snap);
                TideFX.Stamp(Sigil.Petal,budlip,X(14+6*e+3*bloom,23+8*bloom+7*snap),
                    a+PI*.5f+s*(.26f+.61f*bloom-.44f*snap),color,husk,flow+s*.3f);
            }
            Rill(p,a+age*.04f,-3.4f,10+4*bloom+6*snap,16+9*bloom,.72f,9,color,husk*soften,-flow);
            Notice(p,age-67,color,23,.71f,a);
        }
        if(reverse&&hold&&id is not (12 or 16)){
            float w=1-EaseInCubic((after-11)/13f);
            var point=p-d*(31*w);
            TideFX.Stamp(Sigil.SlashArc,p,X(21+24*w,18+15*w),a-.65f,
                Brass,.72f,flow,.04f,true);
            Plume(p,point-n*11,point+n*9,point,9,color,.79f,-flow);
        }
        if(spin&&age<78)
            TideFX.Stamp(Sigil.SlashArc,p,X(24+6*arm,28+8*arm),age*.082f*trait,
                Brass, .83f,flow,.09f,true);
        if(kind==EchoMode.Hunt&&age<=trait)
            Plume(p,p+n*13-d*12,p-d*19,p-d*37-n*11,12,color,.64f*soften,flow);
        int eventAge=kind switch{EchoMode.Turn=>age-37,EchoMode.Reverse=>after-24,
            EchoMode.Orbit=>age<70?age-36:age-78,_=>1000};
        if(eventAge is >=0 and <12){
            float e=EaseOutExpo(eventAge/16f);
            TideFX.Stamp(Sigil.Crest,p-d*e*8,X(25+16*e,19+12*e),a+PI*.5f,color,
                .73f*soften,flow,EaseInOutQuint(eventAge/12f));
            Peak(p,eventAge,color,37,.84f,2);
            if(eventAge<3)TideFX.Spray(NoteKey(projectile,26),p,-d*1.23f,Grain(id),color,6,3.1f,14,8,.057f);
        }
        int pulse=spent;
        if(!sprout&&!bud&&!spin&&!breaker&&kind!=EchoMode.Lance&&age is 5 or 6)
            Notice(p,age-5,color,breaker?29:18,.71f,a);
        if(kind==EchoMode.Lance&&pulse is >=0 and <11){
            var source=sourcePoint;
            float e=EaseOutExpo((pulse+1)/12f);
            float size=33*e;
            float gain=.45f*Room(source);
            TideFX.Stamp(Sigil.SlashArc,source,X(size,size*(.67f+.23f*e)),a-.58f+e*.74f,
                color,gain,-flow,EaseInOutQuint(pulse/11f),true);
            // This is the actual launch, never the setup.
            var mouth=source+d*Min(19,6+spent*4);
            Peak(mouth,pulse,color,46,.94f,2);
            if(pulse<3)TideFX.Spray(NoteKey(projectile,101),mouth,d*2.9f,Grain(id),color,
                5,3.8f,17,8,.12f);
        }
        if(!Glass.Quiet&&spent>3&&!hold&&Mod(age+(int)(R(key)*15),17)<3){
            TideFX.Spray(NoteKey(projectile,132),p-d*7,-d*1.14f,breaker?Sigil.Foam:Sigil.SharpSpark,
                color,breaker?4:2,2.4f,12,breaker?8:4,.093f);
        }
        if(breaker){
            float side=d.X<0?-1:1;
            var behind=p-d*19;
            var plume=behind+X(1.2f*side,-9-3*Sin(flow*4));
            if(kind==EchoMode.Lance)plume=behind+n*side*(-5-3*Sin(flow*4));
            var tip=plume+d*7-X(0,5);
            Plume(tip,plume-d*9-X(0,9),behind-d*16,behind-d*30+X(0,4),17,color,.74f*soften,-flow);
            TideFX.Infuse(Sigil.Crest,plume,X(41,28),side*(-.17f+.08f*Cos(flow*4)),color,
                soften*.67f,age,.04f,side>0,.88f,Current.Breaker);
        }
        if(id is >=1 and <=5)
            EstuaryHead(id,projectile,kind,p,d,n,a,flow,soften*rise,spent,origin);
        else if(id is >=6 and <=9)
            StraitsHead(id,projectile,kind,p,d,n,a,flow,soften*rise,age,spent,trait,origin,launch);
        else if(id is 10 or 11 or 12 or 14)
            SoundingsHead(id,projectile,kind,p,d,n,a,flow,soften*rise,age,spent,trait,origin,launch);
        else if(id is 13 or 18)
            DuetHead(id,projectile,kind,p,d,n,a,flow,soften*rise,age,spent,trait,origin,luna);
        else if(id is 15 or 16 or 17 or 19)
            AbyssHead(id,projectile,kind,p,d,n,a,flow,soften*rise,age,spent,trait,origin,launch);
        if(id==18)return;
        float sizeNow=width*(.69f+.46f*rise)*(1-.09f*fadeOut);
        Jewel(b,id,p,a,sizeNow,motion+(1-rise)*.27f,1);
        var jewel=breaker?Brass:color;
        TideFX.Stamp(Sigil.SharpSpark,p+d*(sizeNow*.16f),X(sizeNow*(breaker?.81f:.69f),sizeNow*.57f),a,jewel,.98f,flow);
        if(!Glass.Quiet)
            TideFX.Stamp(Sigil.SoftGlow,p,X(sizeNow*1.27f,sizeNow),a,jewel,.29f*soften,flow);
    }

    // The PLAYER was hit. Keep the dislocation centred at the recorded
    // point in world space, put the tiny chip on the incoming flank so it
    // remains visible outside a player drawn on the next layer. Never read
    // distance/contact to synthesize a hit: grazes have no such event.
    static void ContactMark(Vector2 p,Vector2 d,int id,int key,int age,float t,float burn,Spectrum hue)
    {
        if(id==7){BruisedBud(p,d,key,age,t,burn);return;}
        if(id==18){UndertowHook(p,d,key,age,t,burn);return;}
        var n=N(d);
        float a=d.ToRotation();
        float open=EaseOutExpo((age+1)/16f);
        float recoil=EaseInCubic(t);
        float drift=Sin(PI*t);
        var edge=p-d*((id==16?23:14)+7*d.Y*d.Y);
        var rust=new Spectrum(new Color(57,20,44),new Color(255,112,68),new Color(255,245,215));
        var tint=Tint(rust,hue,.37f);
        var tear=edge-d*(9*drift)+n*(5*recoil);
        TideFX.Stamp(Sigil.SmokePuff,p,X(43+33*open,41+24*drift),a,tint,.72f,-t,burn);
        TideFX.Stamp(Sigil.Fissure,tear,X(23+19*drift,29+24*open),a-.25f-.64f*recoil,tint,.72f,t,burn);
        if(id==16)ShearedLimb(edge,d,key,age,t,burn,hue);
        if(age<2)TideFX.Flash(edge,48,tint,age,.78f);
        TideFX.Stamp(Sigil.TornRing,p-d*7,X(76*open,97*open),a-.36f+.81f*t,
            hue,.67f,-t,burn,true);
        for(int s=-1;s<=1;s+=2){
            var v=n*s;
            var tangent=d*.51f+v*(1+.13f*s);
            var shard=edge+v*(open*(32+5*s))+d*(12*recoil);
            var dye=s<0?hue:tint;
            Plume(shard,shard-d*(15+8*drift),edge-d*(7*open),edge+v*5,
                14+3*s,dye,.66f,s*t,burn);
            if(age<2)
                TideFX.Spray(key+s,edge+v*3,tangent*5.67f,Grain(id),dye,6,4.41f,18,8,.14f);
            if(!Glass.Quiet&&age is >=3 and <6)
                TideFX.Spray(key+17+s,shard,tangent*3.7f,Sigil.SharpSpark,dye,4,3.71f,14,6,.057f);
        }
    }

    // Successive NPC strikes are still visible on the material, but cannot
    // retrigger the broad local overexposure while a weapon is in contact.
    static void RepeatedChip(Vector2 p,Vector2 d,int id,int key,int age,float t,float burn,Spectrum hue)
    {
        float open=EaseOutExpo((age+1)/8f);
        float a=d.ToRotation()+S(key+765)*.73f;
        float gain=Room(p)*(.75f-.23f*t*t);
        TideFX.Stamp(Sigil.SmokePuff,p,X(23,16+11*open),a,hue,.53f*gain,t,burn);
        TideFX.Stamp(Sigil.Fissure,p,X(21+9*open,13+6*open),a-.25f*t,hue,.67f*gain,-t,burn);
        if(age<2)TideFX.Stamp(Sigil.SharpSpark,p,X(18+7*open,6),a+.39f,hue,.46f*gain*Glass.Flash,t);
        if(age<2&&!Glass.Quiet)
            TideFX.Spray(key,p,U(a)*-2.97f,Grain(id),hue,3,3.19f,12,6,.13f);
    }

    internal static void Fracture(Vector2 p,Vector2 d,int id,int type,int age,int life,int slot,bool follow=false)
    {
        if((uint)id>=Voices.Length||!Near(p,356))return;
        if(id==17){
            if(type==SurgeFragments.Drop)TideFX.Prism("Release",age,p,Vector2.UnitX,Vector2.One);
            else if(type==SurgeFragments.Hit)TideFX.Prism("Bite",age,p,d,Vector2.One);
            else TideFX.Prism("Spent",age,p,d,Vector2.One,follow?.52f:.85f);
            return;
        }
        bool death=type==SurgeFragments.Drop;
        bool wound=type==SurgeFragments.Wound;
        bool split=type==SurgeFragments.Break;
        int key=unchecked(0x57000000+slot*50311+id*5147+type*373);
        float t=age/(float)life,e=EaseOutExpo(t),burn=EaseInOutQuint((t-.22f)/.78f);
        // Mirror the shader threshold in the time domain. Sending a quintic
        // directly through the narrow threshold used to remove both bands
        // in three ticks, while they were still at their full opacity.
        float sun=death?1-MathHelper.SmoothStep(0,1,Unit((age-11)/31f)):1;
        if(death)burn=.055f+.76f*Unit((age-9)/35f);
        float radius=death?192:split?72:wound?36:68;
        var dye=id==18&&type==SurgeFragments.Fire&&Lunar(EchoMode.Lance,0,d)?Cold:Voices[id];
        if(type==SurgeFragments.Hit){ContactMark(p,d,id,key,age,t,burn,dye);return;}
        if(wound&&follow){RepeatedChip(p,d,id,key,age,t,burn,dye);return;}
        var normal=N(d);
        float a=d.ToRotation(),gain=(wound?.67f:.74f)*sun;
        TideFX.Stamp(Sigil.SmokePuff,p,X(radius*(.42f+e),radius*(.4f+.61f*e)),a,dye,.74f*sun,age*.042f,burn);
        if(wound||death)
            TideFX.Stamp(Sigil.Fissure,p,X(radius*.82f,radius*(.51f+.84f*e)),a-.92f+.29f*t,
                dye,gain,age*.04f,burn);
        Peak(p,age,dye,radius*(death?1:.94f),wound?.59f:.98f,death?4:2);
        // Each pod already spawns five to eight real shots. One shell
        // fracture serves all of them; no child receives a second flash.
        if(split){SplitHusk(p,d,id,key,age,t,e,burn,dye);return;}
        if(wound){
            var ring=p-d*(radius*.085f);
            TideFX.Stamp(Sigil.TornRing,ring,X(radius*e*1.39f,radius*e*.85f),
                a-.3f+t*.84f,dye,.69f,-t,burn,true);
        }
        if(death){
            if(id==7){Windfall(p,age,key,dye);return;}
            if(id==16){LostNorth(p,age,key,dye);return;}
            if(id==18)Afterglow(p,age,key);
            float moon=1-MathHelper.SmoothStep(0,1,Unit((age-15)/31f));
            float moonLoss=.065f+.79f*Unit((age-13)/35f);
            TideFX.Stamp(Sigil.TornRing,p,X(radius*e*2.04f,radius*e*1.24f),.57f*t,
                dye,.89f*sun,-t,burn,true);
            TideFX.Stamp(Sigil.SlashArc,p,X(radius*e*2.59f,radius*e*1.60f),-.82f-.65f*e,
                id==18?Cold:Brass,.78f*moon,t,moonLoss,true);
        }
        for(int s=-1;s<=1;s+=2){
            float b=a+s*(1.27f-.59f*e);
            var start=p+normal*s*(e*radius*.65f);
            bool twins=death&&id==18;
            var flare=twins&&s<0?Cold:dye;
            Plume(start,start+d*radius*.32f,p+d*radius*.47f,p,
                radius*.31f,flare,gain,s*t,burn);
            var lift=twins?X(7.9f*s,-3.5f):U(b)*(death?8.1f:wound?4.1f:3.2f);
            if(age<3)
                TideFX.Spray(key+s,p,lift,twins&&s<0?Sigil.Shard:Grain(id),flare,
                    twins?24:death?36:wound?6:5,death?14:5,death?40:21,twins?12:death?15:9,.15f);
            if(age is >=3 and <6&&!Glass.Quiet)
                TideFX.Spray(key+17+s,p+normal*7*s,U(b)*4.2f,Sigil.SharpSpark,id==18&&s<0?Cold:dye,
                    death?25:5,death?11:4.8f,death?32:15,death?8:5,.096f);
        }
    }

    // The knot of the three-lobed mask is at (89,170) in the normalized
    // 256 px card. The longest etched leaf points up/right at -0.74 radians.
    static void Sepals(Vector2 knot,float heading,Vector2 size,Spectrum color,float alpha,float flow,float burn=0)
    {
        float angle=heading+.74f;
        var center=knot+X(.23f*size.X,-.25f*size.Y).RotatedBy(angle);
        TideFX.Stamp(Sigil.Calyx,center,size,angle,color,alpha,flow,burn);
    }

    // The maternal velocity is also the first real release vector. Separate
    // the two lips around that axis and allow the downstream lip to trail:
    // a bud cannot leave an identical upright gold arch all around a fan.
    static void SplitHusk(Vector2 p,Vector2 d,int id,int key,int age,float t,float lift,float burn,Spectrum dye)
    {
        bool bark=id==7,coral=id==14,finale=id==19;
        var hull=bark?Sigil.Shard:finale?Sigil.Feather:Sigil.Petal;
        var edge=bark?Dye(0x302021,0xCD712D,0xFFEBAD):coral?Tint(dye,Brass,.29f):
            finale?Tint(Voices[15],dye,.24f):Tint(Voices[14],dye,.43f);
        float a=d.ToRotation();
        float slide=S(key+807)*.19f;
        float torque=Sin(a*1.9f+slide)*.35f;
        float room=Room(p,93);
        float unfold=EaseOutExpo((age+1)/17f),sink=EaseInCubic(t);
        var keel=p-d*(11*lift);
        var normal=N(d);
        // Compress the shell along its stem. Keep the returning shock well
        // inside the departing projectile heads after their brief onset.
        float span=lift*((bark?77:101)+13*torque);
        TideFX.Stamp(Sigil.TornRing,keel,X(span*.71f,span),a+torque+slide-.37f*t,
            bark?edge:dye,(bark?.53f:.81f)*room,-t,burn,true);
        if(id==15){
            var stamen=p-d*(10*unfold);
            float bud=.16f+.84f*unfold;
            Ply(Sigil.Calyx,stamen,X(89,170),X(207,62),X(53*bud,47*bud),
                a+.74f+slide+.47f*t,false,edge,.72f*room,age,.77f,burn);
        }
        for(int s=-1;s<=1;s+=2){
            float spring=unfold*(1+s*torque*.54f);
            float bend=s*(.74f+.68f*spring)+slide;
            var rib=normal*s;
            var lobe=p+d*(9*spring-21*lift)+rib*(29*spring)
                +X(0,(bark?19:coral?11:5)*sink);
            var tangent=U(a+bend);
            var flank=keel+rib*(39*lift);
            var loose=lobe-d*(18+11*spring)-rib*7;
            // The release opens at the lobe. Returning filaments hook
            // *behind* the point of separation and cannot imitate bullets.
            Plume(lobe,flank,loose,p-d*(14+13*spring),19+7*spring,bark?edge:dye,.73f*room,s*t,burn);
            if(id is 7 or 15){
                Ply(Sigil.Sepal,lobe,X(102,199),X(207,58),X((bark?14:19)*spring,27*spring),
                    a+bend+.89f+t*s*1.8f,s<0,edge,.72f*room,age+7*s,bark?.44f:.75f,burn);
            }else TideFX.Stamp(hull,lobe,X(23*spring,35*spring),
                a+bend+.89f+t*s*.87f,edge,.69f*room,s*t,burn,false,s<0);
            if(age<3)
                TideFX.Spray(key+s,p,tangent*3.54f-d*(bark?4:2),hull,edge,
                    bark?9:8,bark?5.68f:4.87f,bark?25:31,bark?10:13,bark?.29f:.094f);
            if(age is >=3 and <6&&!Glass.Quiet){
                var filament=coral?Sigil.SharpSpark:finale?Sigil.Foam:Sigil.Petal;
                TideFX.Spray(key+17+s,keel+rib*9,rib*2.64f-X(0,bark?2.28f:1.03f),
                    filament,dye,bark?4:8,4.19f,24,coral?6:bark?7:9,bark?-.048f:.037f);
            }
        }
    }
}

