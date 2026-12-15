using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

// Primary relic cast and shared after-image direction.
// All positions after the oldPos gather are in unscaled viewport pixels.
// Immutable colors come from the L1–5 score in Docs/WakeVFX-board.zh-Hans.md.
internal static class TideCut
{
    static readonly Spectrum[] palette={
        new(new(17,37,57),new(34,217,204),new(255,252,226)),
        new(new(32,33,45),new(110,228,122),new(247,255,202)),
        new(new(18,35,67),new(66,190,246),new(229,255,245)),
        new(new(28,37,73),new(116,212,221),new(255,247,210)),
        new(new(47,19,47),new(255,105,25),new(255,240,155)),
        new(new(23,23,67),new(105,158,254),new(228,255,255)),
        new(new(36,21,43),new(235,166,64),new(255,246,188)),
        new(new(10,51,57),new(87,236,126),new(240,255,198)),
        new(new(53,16,49),new(255,144,38),new(255,243,180)),
        new(new(15,36,86),new(85,190,218),new(247,255,255)),
        new(new(37,20,67),new(137,95,245),new(245,239,255)),
        new(new(53,15,45),new(253,89,80),new(255,246,202)),
        new(new(37,16,55),new(254,168,85),new(255,248,211)),
        new(new(16,29,72),new(85,220,212),new(230,255,254)),
        new(new(57,14,60),new(246,63,109),new(255,241,213)),
        new(new(33,18,61),new(185,99,255),new(255,234,255)),
        new(new(9,23,71),new(68,189,254),new(240,255,255)),
        new(new(58,19,32),new(248,153,37),new(255,242,189)),
        new(new(9,19,50),new(50,199,235),new(255,252,226)),
        new(new(27,20,61),new(99,234,217),new(255,251,226))
    };
    static readonly byte[] drop={0,6,9,15,16,22,25,31,32,38,41,47,48,54,57,63,64,70,73,79};
    internal static int Slot(int id)=>drop[id];
    internal static Spectrum Tone(int slot)=>palette[slot>>2];
    static readonly Spectrum scarlet=new(new(54,11,29),new(255,82,61),new(255,244,192));
    static readonly Spectrum moon=new(new(33,16,77),new(167,121,255),new(235,248,255));
    static readonly Spectrum day=new(new(65,21,28),new(255,172,57),new(255,254,207));
    static readonly Spectrum opal=new(new(11,24,53),new(75,232,224),new(255,255,230));
    internal static Spectrum Foil(int slot)=> (slot/4) switch {
        1 or 4 or 6 or 9 or 13 or 15 or 17=>opal,
        2 or 3 or 7 or 10 or 16 or 18 or 19=>day,
        5 or 8 or 11 or 12 or 14=>moon,_=>scarlet
    };
    internal static Sigil SprayShape(int id)=>id switch{
        0 or 9 or 13 or 18 or 19=>Sigil.Foam,1 or 7 or 14 or 15=>Sigil.Petal,2 or 8 or 16=>Sigil.Feather,
        4 or 11 or 12 or 17=>Sigil.SharpSpark,_=>Sigil.Shard
    };
    internal static Sigil Icon(int id)=>id switch{
        0=>Sigil.Crest,1 or 11=>Sigil.Ghostlight,2=>Sigil.Feather,3=>Sigil.Shard,4=>Sigil.SlashArc,
        5=>Sigil.Hoarfrost,6 or 10 or 12=>Sigil.TimeEye,7 or 14 or 15=>Sigil.Petal,8=>Sigil.SlashArc,
        9 or 18=>Sigil.TideFish,13=>Sigil.Crest,16=>Sigil.Feather,17=>Sigil.Fissure,
        _=>Sigil.Ghostlight
    };
    internal static float Adjust(Sigil s)=>s switch{
        Sigil.Hoarfrost or Sigil.Feather or Sigil.Petal=>PI*.25f,Sigil.Ghostlight=>PI*.5f,_=>0
    };
    internal static Vector2 Side(Vector2 a)=>new(-a.Y,a.X);
    internal static void CastBack(int key,Vector2 at,Vector2 v,int id,float mass)
    {
        // Contact and travel are on different clocks. A head crossing a forecast
        // never seeds both the forecast's particles and its own on the same key.
        TideFX.Spray(key,at,v,SprayShape(id),palette[id],mass>.85f?3:1,2.4f,11,5.5f+3f*mass,id==1?-.075f:.071f);
    }

    internal static void Paint(Projectile p,int tick,Vector2 original,int id,float branch,int mode)
    {
        Vector2 at=p.Center-Main.screenPosition;
        if(!TideFX.InRange(at,340))return;
        var pivot=original.SafeNormalize(Vector2.UnitX);
        var dir=p.velocity.SafeNormalize(pivot);var n=Side(dir);
        float r=dir.ToRotation(),side=Sign(branch),age=tick/(1f+p.extraUpdates);
        float scroll=age*.065f,beat=Sin(age*.36f+side);
        bool secondary=mode!=0,quiet=Glass.Quiet;
        bool needle=id==12&&mode==0,rest=needle&&tick>=27&&tick<35,returning=needle&&tick>=35;
        float rewind=rest?EaseInCubic((tick-26)*.125f):0;
        int restart=returning?35:id==5&&!secondary&&tick>=12?12:0;
        float time=(tick-restart)/(1f+p.extraUpdates);
        float release=EaseOutExpo((time+1)*.145f);
        float open=EaseOutBack((time+1)*.1667f);
        float erosion=EaseInOutQuint(1-(float)p.timeLeft/(p.extraUpdates+1)/8);
        if(needle&&returning)erosion=Max(erosion,EaseInCubic((tick-56)*.1667f));
        bool hems=branch!=0&&(id is 2 or 5 or 12 or 16);
        float size=(secondary?.58f:hems?.76f:id==13&&Abs(branch)>1?.68f:1f)
            *(1-.38f*rewind)*open;
        float density=(secondary?.78f:hems?.85f:1f)*(1-erosion)*(quiet?.84f:1f);
        int slot=Slot(id),key=0x1260000+p.whoAmI*11;
        var primary=(id==18&&branch>0||id==8&&branch<0||returning&&branch!=0)?Foil(slot):palette[id];
        var accent=primary.Equals(palette[id])?Foil(slot):palette[id];
        float radius=id switch{1=>23,2=>28,3=>23,4=>51,5=>33,6=>37,7=>34,8=>39,9=>42,10=>branch<0?46:26,
                               11=>26,12=>branch==0?47:33,13=>32,14=>47,15=>29,16=>36,17=>37,18=>44,_=>23};
        float w=radius*size;
        if(!rest){
            // A teleport, a recoil or a stopped hand is a stroke break, not a connection
            // to the previous-frame world origin or to the other side of an elbow.
            Span<Vector2> points=stackalloc Vector2[12],fine=stackalloc Vector2[12];
            points[0]=fine[0]=at;
            Vector2 pivotPt=new Vector2(p.width/2,p.height/2)-Main.screenPosition;
            int count=1,max=Math.Min(p.oldPos.Length,Math.Min(11,Math.Max(0,tick-restart)));
            float length=0;
            for(int i=0;i<max;i++){
                if(p.oldPos[i]==Vector2.Zero)break;
                var q=p.oldPos[i]+pivotPt;
                var step=points[count-1]-q;float d=step.Length();
                if(d<.11f)continue;
                if(d>82 || (length+=d)>191f)break;
                var across=Side(step/d);
                float surge=Sin(age*.33f-i*.47f);
                points[count]=q;
                fine[count]=q+across*(i*.37f*surge+(id is 3 or 13 or 18?3.7f:-1.8f));
                count++;
            }
            if(count>1){
                float sw=w*(id switch{4=>.48f,3=>.25f,8=>.39f,12=>.29f,17=>.4f,_=>.34f})*release;
                TideFX.Trail(points[..count],sw,primary,.83f*density,scroll,.057f+erosion);
                if(!quiet&&!secondary&&count>2)
                    TideFX.Trail(fine[..count],sw*.32f,id is 3 or 18 or 12?accent:primary,.68f*density,-1.27f*scroll,.12f+erosion);
            }
        }
        void Pen(Sigil piece,Vector2 spot,float sx,float sy,float angle,float ink=1f,bool other=false,float cut=0,bool polar=false,bool mirror=false)
            =>TideFX.Stamp(piece,spot,new(sx*w,sy*w),angle,other?accent:primary,density*ink,
                           other?-scroll*1.25f:scroll,cut+erosion,polar,mirror);
        Pen(Sigil.SmokePuff,at-dir*w*.14f,1.21f,.66f,r,.32f,false,.08f);
        if(secondary){
            var s=id switch{14=>Sigil.Petal,17=>Sigil.Hoarfrost,9=>Sigil.TideFish,7=>Sigil.Feather,_=>Icon(id)};
            Pen(s,at,1f,.73f,r+Adjust(s)+.1f*beat,.98f);
            Pen(Sigil.SharpSpark,at-dir*2,.80f,.24f,r,.73f,true);
        }else switch(id){
            case 1: // Reed wisp. A hooked tongue flicks back as the twin wisps home.
                Pen(Sigil.Ghostlight,at,1.19f,.81f,r+PI*.5f+beat*.18f);
                Pen(Sigil.Petal,at+n*(side*6)-dir*6,.67f,.52f,r+.74f+side*.48f,.72f,true);
                if(tick is 8 or 9)Pen(Sigil.Crest,at,.84f,.92f,r+side*.93f,.83f,false,.12f);
                break;
            case 2: // Kites fold their vanes just before the three paths interlace.
                float fold=1-EaseInOutQuint(Abs(tick-18)/8f);
                Pen(Sigil.Feather,at,1.2f,.9f,r+.78f+(.24f-.21f*fold)*side);
                Pen(Sigil.SharpSpark,at+dir*4,1.11f,.23f,r,.72f,true);
                if(tick>=17&&tick<21)TideFX.Flash(at,23,accent,tick-17,density*.58f);
                break;
            case 3:
                Pen(Sigil.Shard,at,1.02f,.83f,r+.64f+.18f*beat,.99f);
                Pen(Sigil.Crest,at-dir*4,.6f,.87f,r-.33f,.76f,true);break;
            case 4:
                Pen(Sigil.SlashArc,at-dir*4,1,.97f,r-.23f,.99f,false,.04f,true);
                Pen(Sigil.Fissure,at+dir*4,.78f,.43f,r+beat*.17f,.87f,false,.12f);
                Pen(Sigil.SlashArc,at-dir*11,.71f,.65f,r+.36f,.66f,true,.16f,true);break;
            case 5:
                float hold=tick<12?EaseInCubic((tick-3)*.125f):0;
                Pen(Sigil.Hoarfrost,at,1,.86f,r+.72f-.25f*hold);
                Pen(Sigil.SharpSpark,at,1.38f,.19f,r,.88f);
                if(hold>0)Pen(Sigil.RuneCircle,at,(1.4f-hold*.53f),1.4f-hold*.5f,r+hold*.8f,.65f*hold,true,.13f,true);
                break;
            case 6:
                Pen(Sigil.TimeEye,at,1,.92f,p.rotation+.12f*branch);
                Pen(Sigil.Crest,at,1,.91f,PI-p.rotation*1.7f,.66f,true,.14f,true);
                Pen(Sigil.SharpSpark,at,.74f,.27f,p.rotation-.17f);break;
            case 7:
                Pen(Sigil.Petal,at,.97f,.66f,r+.4f+beat*.27f);
                Pen(Sigil.Petal,at-dir*6,.82f,.66f,r+1.18f-beat*.21f,.71f,true);
                Pen(Sigil.Ghostlight,at+dir*4,.64f,.61f,r+1.5f,.76f);break;
            case 8:
                Pen(Sigil.SlashArc,at-dir*4,.86f,1.13f,r+side*(.6f+.17f*beat),1,false,.07f,true);
                Pen(Sigil.Crest,at-n*(side*3),.87f,.91f,r+side*.44f,.75f,true,.17f,true);
                if(!quiet)Pen(Sigil.Fissure,at-dir*5,.66f,.28f,r,.65f);break;
            case 9:
                Pen(Sigil.TideFish,at,1,.72f,r+beat*.067f);
                Pen(Sigil.Crest,at+dir*6,.86f,.94f,r,.59f,true,.08f,true);
                break;
            case 10:
                if(branch<0){
                    Pen(Sigil.TimeEye,at,1,.82f,r+beat*.18f,.98f);
                    Pen(Sigil.Ghostlight,at,.61f,.51f,r+1.49f,.76f,true);
                }else{
                    Pen(Sigil.Shard,at,.94f,.77f,r+.64f+(branch-2)*.19f);
                    Pen(Sigil.SharpSpark,at,.92f,.23f,r,.93f,true);
                }
                break;
            case 11:
                Pen(Sigil.Ghostlight,at,1,.91f,r+PI*.5f+beat*.15f);
                Pen(Sigil.Fissure,at-dir*10,.98f,.52f,r,.73f,true,.13f);break;
            case 12:
                if(rest){
                    float z=1.96f-1.1f*rewind;
                    Pen(Sigil.Crest,at,z,z*.81f,r-1.13f+1.43f*rewind,.39f+.56f*rewind,true,.07f,true);
                    Pen(Sigil.SharpSpark,at,.75f+.81f*rewind,.21f,r+PI*rewind,.82f);
                }
                if(branch==0){
                    Pen(Sigil.TimeEye,at,1,.81f,r+.28f*beat,1);
                    Pen(Sigil.SharpSpark,at+dir*4,.86f,.16f,r-.23f,.89f,true);
                }else{
                    Pen(Sigil.SlashArc,at-dir*4,.72f,1.19f,r+side*(.57f+.24f*beat),.93f,false,.08f,true);
                    Pen(Sigil.SharpSpark,at,.98f,.23f,r,.84f,true);
                }
                break;
            case 13:
                Pen(Sigil.Crest,at,.73f,1.16f,r+beat*.26f,1,false,.04f,true);
                Pen(Sigil.Crest,at-dir*6,.62f,.87f,r+beat*.43f,.61f,true,.14f,true);
                Pen(Sigil.SharpSpark,at,.86f,.21f,r,.76f);break;
            case 14:
                for(int t=0;t<3;t++){
                    float a=p.rotation+t*Tau/3;
                    Pen(Sigil.Petal,at+a.ToRotationVector2()*(.21f*w),.64f,.53f,a+.99f,.89f,t==1);
                }
                Pen(Sigil.Ghostlight,at,.53f,.45f,PI*.51f+r,.86f);break;
            case 15:
                Pen(Sigil.Petal,at-dir*4,.91f,.68f,r+.82f+beat*.29f);
                Pen(Sigil.Ghostlight,at,.84f,.81f,r+PI*.5f,.79f,true);break;
            case 16:
                Pen(Sigil.Feather,at-dir*7,.94f,.48f,r+.61f+side*.36f);
                Pen(Sigil.Hoarfrost,at,.88f,.74f,r+.78f,.74f);
                Pen(Sigil.SharpSpark,at+dir*4,1.04f,.17f,r,.86f,true);break;
            case 17:
                Pen(Sigil.Hoarfrost,at,.87f,.67f,r+.74f);
                Pen(Sigil.Fissure,at-dir*6,1.18f,.37f,r+.035f*beat,.84f);
                Pen(Sigil.SharpSpark,at+dir*3,1.33f,.21f,r,.91f,true);break;
            case 18:
                Pen(Sigil.TideFish,at,1,.69f,r+.08f*beat,.99f);
                Pen(Sigil.Crest,at-dir*7+n*side*5,.58f,.84f,r+side*.31f,.58f,true,.13f,true);break;
            default:
                Pen(Sigil.Ghostlight,at,.89f,.88f,r+PI*.5f+beat*.25f);
                Pen(Sigil.Foam,at-dir*3,.75f,.36f,r,.66f,true);
                break;
        }
        if(time<4){
            TideFX.Flash(at-dir*2,w*1.15f,primary,(int)time,density*.83f);
            if(!quiet)Pen(Sigil.TornRing,at-dir*(w*.30f),.47f+.66f*release,1.27f*release,r+.18f*time,.51f,false,time*.18f,true);
            TideFX.Spray(key+restart,at,-dir*1.8f,SprayShape(id),primary,secondary?2:4,3.5f,13,7,.09f);
        }else if(!quiet&&!rest&&(tick+p.whoAmI)%(secondary?11:5)==0)
            CastBack(key+8,at-dir*(.21f*w),-.84f*dir+n*beat*.52f,id,size);
    }

    internal static void After(Vector2 at,Vector2 incoming,int t,int slot,int action,float mass,int key)
    {
        int id=slot/4;
        bool slight=action!=0;
        float age=Unit(t/(slight?14f:id is 4 or 14 or 19?29f:23f));
        if(age>=1)return;
        var dir=incoming.SafeNormalize(Vector2.UnitX);var n=Side(dir);
        if(action==2){
            // Leaving the arena is not a hit. In particular, the returning
            // clock hands must not leave three equidistant impact rosettes.
            if(t<2)TideFX.Spray(key,at,-dir*1.75f,SprayShape(id),Tone(slot),3,2.4f,11,5.6f,.11f);
            return;
        }
        float a=dir.ToRotation(),spin=age*age,open=EaseOutExpo((t+1)/12f);
        float bite=EaseOutBack((t+1)/7f),fade=EaseInOutQuint((age-.13f)/.78f);
        float scale=(slight?.49f:.83f)*(slot%4==3?.83f:slot%4==1?.89f:1f)*mass*(Glass.Quiet?.77f:1);
        float r=scale*(id switch{4=>84,8=>75,9=>79,11=>64,12=>75,14=>81,17=>74,19=>80,_=>61});
        var main=Tone(slot);var foil=Foil(slot);
        var seed=at-dir*(r*.073f);
        void Art(Sigil s,Vector2 p,float x,float y,float angle,float strength,bool second=false,float dissolve=0,bool polar=false)
            =>TideFX.Stamp(s,p,new(x*r,y*r),angle,second?foil:main,strength*(1-fade*fade),second?-age*1.83f:age*1.73f,fade+dissolve,polar);
        Art(Sigil.SmokePuff,seed-Vector2.UnitY*(spin*14),1.08f*open,.75f*open,a-.39f*age,.52f);
        // Voice-specific carrier. The wake leads a physical hit, bows out in a
        // fan on a ranged impact, blooms on magic, falls behind a familiar.
        if(slot%4==0){
            float lead=r*(.045f+age*.30f);
            Art(Sigil.SlashArc,at+dir*lead,.96f*bite,1.05f*bite,a-.87f+.96f*open,.95f,false,.03f,true);
            if(!slight)Art(id is 4 or 8 or 12?Sigil.Fissure:Icon(id),seed,.91f*bite,.41f*bite,a+.45f*age,.67f,true,.12f);
        }else if(slot%4==1){
            Art(Sigil.Crest,seed+dir*(.13f*r*open),.86f*bite,.78f*bite,a+.77f*age,.81f,false,.07f,true);
            Art(Sigil.SharpSpark,seed,1.42f*bite,.26f*bite,a-.06f,.99f,true,.07f);
        }else if(slot%4==2){
            var mark=Icon(id);
            Art(mark,at+dir*(r*.16f*age),.83f*bite,.75f*bite,a+Adjust(mark)+1.42f*age,.91f);
            if(!slight)Art(Sigil.RuneCircle,seed,1.19f*open,.96f*open,a-1.79f*age,.52f,true,.17f,true);
        }else{
            Art(Sigil.Ghostlight,at-Vector2.UnitY*(r*.15f*age),.86f*bite,.85f*bite,beat(t)*.14f,.86f);
            Art(Sigil.Petal,seed+n*(.12f*r*open),.63f*bite,.58f*bite,a+.64f+age,.71f,true);
        }
        TideFX.Flash(at,r*(slight?.77f:1.07f),main,t,slight?.68f:1);
        if(!Glass.Quiet&&t>=2){
            float rise=EaseOutExpo((t-1)/18f);
            Art(Sigil.TornRing,at-dir*(r*.08f),1.41f*rise,1.04f*rise,a+.91f*age,.68f,false,.08f,true);
            if(!slight&&t>=4)Art(id is 1 or 7 or 14 or 15?Sigil.Petal:Sigil.Crest,seed-n*(.09f*r),.74f*rise,1.12f*rise,a-.99f*age,.55f,true,.22f,true);
        }
        if(t<3){
            TideFX.Spray(key,at,dir*1.91f,SprayShape(id),main,slight?3:7,5.5f,18,8.1f*scale,.14f);
            if(!slight&&!Glass.Quiet)TideFX.Spray(key+1,at,-dir*.61f-Vector2.UnitY*.73f,id is 3 or 10 or 16?Sigil.Shard:Sigil.SharpSpark,foil,4,4.9f,14,9.1f*scale,.19f);
        }
        static float beat(int x)=>Sin(x*.23f);
    }
}
