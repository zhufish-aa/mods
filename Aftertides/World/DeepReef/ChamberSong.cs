using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using static System.MathF;
using Medium = Aftertides.Current;
using static Aftertides.VFXEasing;

namespace Aftertides;

// Non-hostile field cues. The draw queue is shared with the combat renderer:
// dark pigment, then energy, with the player remaining in front. There is no
// independent SpriteBatch, frame counter, light texture or sprite simulation.
public sealed partial class DeepReef
{
    static readonly Spectrum Honey = new(new Color(59,28,35),new Color(255,161,62),new Color(255,252,214));
    static readonly Spectrum Foam = new(new Color(10,39,58),new Color(40,219,190),new Color(217,255,251));
    static readonly Spectrum Opal = new(new Color(32,27,65),new Color(117,168,255),new Color(247,244,255));
    static float FieldTime => (Main.GameUpdateCount%432000u)*(1f/60f);
    public override void PostDrawTiles()
    {
        if(!Main.dedServ && !Main.gameMenu)PaintFlows(Main.spriteBatch);
    }

    internal static void PaintFlows(SpriteBatch batch)
    {
        if(!Present || Main.myPlayer>=Main.maxPlayers || Crossing.Running || Atlas.Busy())return;
        Player p=Main.LocalPlayer;
        if(!p.active || p.dead || p.ghost)return;
        Vector2 cam=Main.screenPosition;
        var window=new Rectangle((int)(cam.X/16)-7,(int)(cam.Y/16)-7,Main.screenWidth/16+16,Main.screenHeight/16+16);
        if(!window.Intersects(Extent))return;
        var hand=p.GetModPlayer<WhaleRider>();
        float time=FieldTime;
        if(hand.CanPick)
        {
            foreach(Point pod in Tracks[0])
            {
                if(!window.Contains(pod) || !HasPod(pod))continue;
                Vector2 seed=World(pod)-new Vector2(0,66);
                float beat=Sin(time*2.6f+pod.X)*.5f+.5f;
                float near=EaseInCubic(1-Vector2.Distance(p.Center,seed)/154);
                // The knot is the exact collection point. The split wing
                // opens around it, rather than moving the target itself.
                Braid(seed-cam,time+pod.X*.03f,.25f+.09f*beat+.31f*near,14+near*6,false);
                TideFX.Branch(BranchLaw.Pinion,Sigil.Mangrove,seed-cam,new Vector2(22,27),.07f*Sin(time*2.2f),Honey,
                    .46f+.3f*near,beat*.12f,load:.23f+.49f*near,vertical:true);
            }
        }
        if(hand.Wind || hand.Drift>0)
        {
            // A carried seed catches the falling air before it can deploy.
            // The folded silhouette rises clear of the hair and is visibly
            // distinct from the two long open flight vanes.
            float pull=EaseInOutQuint((p.velocity.Y+1.2f)/5.8f);
            float unfold=hand.Drift>0 ? EaseOutBack((73-hand.Drift)/8f) : 0;
            float span=hand.Drift>0 ? 29+27*unfold : 13+17*pull;
            Vector2 at=p.Center-cam+new Vector2(-p.direction*3,-27+16*Unit(unfold));
            Braid(at,time,.72f,span,true);
            if(hand.Wind)TideFX.Branch(BranchLaw.Pinion,Sigil.Mangrove,
                at-new Vector2(0,8+4*pull),new Vector2(16+pull*6,21-pull*2),.21f*Sin(time*4.7f),
                Honey,.76f,time*.49f,load:.28f+.61f*pull,vertical:true);
            Tailwind(hand,cam,11,Honey,.51f);
        }
        if(window.Contains(Vent) && LiveSpring())
        {
            float hold=EaseInCubic(hand.Held/16f);
            var pearl=World(Vent)-cam;
            float field=Main.hardMode?.32f:.09f;
            if(Upwelling)field=.57f;
            // Inert nacre carries a faint glint but no rising path or ring
            // before Hardmode. Water must still exist tile by tile.
            if(Main.hardMode)
            {
                float live=hand.Rising || Upwelling?1:.24f+hold*.68f;
                Counterflow(pearl+new Vector2(0,20),148,time,live,24+hold*11,0);
                if(!Upwelling)
                    TideFX.Branch(BranchLaw.Lung,Sigil.Conch,pearl,new Vector2(39-14*hold,31-9*hold),
                        -.13f+hold*.57f,Foam,.33f+.46f*hold,time*.16f,0,true,load:.21f+.63f*hold,vertical:true);
            }
            TideFX.Stamp(Sigil.SoftGlow,pearl,new Vector2(35,29),.06f,Foam,field+.25f*hold,time*.2f);
        }
        if(Upwelling)LivingShafts(window,cam,time);
        if(hand.Rising)
        {
            Tailwind(hand,cam,16,Foam,.68f);
            Breach(hand,cam,time);
        }
        else if(hand.Driven)Ascend(hand,cam,time);
        if((Chorus || NPC.downedMoonlord && Upwelling) && window.Intersects(Whale))
            Resonance(hand,cam,time);
        if(Chorus && hand.Transit>0)
        {
            float squeeze=EaseInCubic(hand.Transit/60f);
            Vector2 under=p.Bottom-cam-new Vector2(0,6);
            Bow(under,29-18*squeeze,47-22*squeeze,2,time*1.5f,.42f+.42f*squeeze,Opal);
            if(!Glass.Quiet)Braid(under-new Vector2(0,14),time,.32f+.37f*squeeze,37-18*squeeze,true);
        }
        if(hand.Echo!=Vector2.Zero && hand.FlashAge>=0 && hand.FlashAge<35)
            Chord(hand,cam,time);
    }

    // Tension travels from the shoulder into each flexible tip. The primary
    // and return branches have different phase lags and meet at the knuckle.
    static void Braid(Vector2 at,float time,float gain,float arm,bool sail)
    {
        Span<Vector2> vein=stackalloc Vector2[14];
        for(int side=-1;side<=1;side+=2)
        for(int k=0;k<(Glass.Quiet?1:2);k++)
        {
            float phase=time*(sail?5.1f:3.2f)+side*.4f;
            for(int i=0;i<vein.Length;i++)
            {
                float u=1-i/(float)(vein.Length-1),bend=Sin(phase-2.3f*u+(sail?.9f:0));
                float x=(sail?1:.72f)*arm*u*(1+.17f*bend*u-k*.22f);
                float y=arm*((sail?-.54f:-.83f)*Sin(u*2.28f)+.22f*u*u*bend+k*.22f*u);
                vein[i]=at+new Vector2(side*x,y);
            }
            TideFX.Trail(vein,(k==0?8.8f:4.8f)*Min(1.3f,.6f+arm/62f),Honey,gain*(k==0?1:.64f),time*(side*.61f+k*.21f));
            if(k==0 && sail)
            {
                var normal=vein[0]-vein[3];
                TideFX.Branch(BranchLaw.Pinion,Sigil.Feather,vein[2],new Vector2(arm*.66f,arm*.43f),
                    Atan2(normal.Y,normal.X)+.36f*side,Honey,gain*.81f,time*.38f,load:Unit(arm/58f));
            }
        }
    }

    static void Tailwind(WhaleRider hand,Vector2 camera,float width,Spectrum ink,float power)
    {
        ReadOnlySpan<Vector2> points=hand.Wake;
        if(points.Length<2)return;
        Span<Vector2> scratch=stackalloc Vector2[12];
        for(int k=0;k<points.Length;k++)scratch[k]=points[k]-camera;
        TideFX.Trail(scratch[..points.Length],width,ink,power,-FieldTime*1.72f);
    }

    // A climbing pearl presses a travelling bulge into the actual surface.
    // Its shoulders spread before the centre parts. The trailing lip remains
    // pinned to the local water plane, not to the camera or to the player.
    static void Breach(WhaleRider hand,Vector2 camera,float time)
    {
        if(hand.Wake.Length<2)return;
        Vector2 head=hand.Wake[0],surface=World(Vent)-new Vector2(0,120);
        float gap=head.Y-surface.Y;
        if(gap>84 || gap<0)return;
        float load=EaseInOutQuint(1-gap/84);
        float speed=Unit((hand.Wake[1].Y-head.Y)*.32f);
        float energy=load*(.48f+.52f*speed);
        float offset=MathHelper.Lerp(surface.X,head.X,.57f)-camera.X;
        float y=surface.Y-camera.Y;
        Span<Vector2> profile=stackalloc Vector2[27];
        for(int wing=-1;wing<=1;wing+=2)
        {
            for(int i=0;i<profile.Length;i++)
            {
                float s=i/(float)(profile.Length-1),t=1-s;
                float lag=time*9.6f-t*6.7f+wing*.62f;
                float ripple=Sin(lag)*Sin(3.14159f*t);
                float x=(26+38*load)*t+4*ripple;
                float v=load*(6*ripple-19*s*s)+3*s*Cos(.79f*lag);
                profile[i]=new Vector2(offset+wing*x,y+v);
            }
            TideFX.Trail(profile,7.8f+5*load,Foam,energy*.86f,-time*.67f);
            if(Glass.Quiet)continue;
            float lobe=time*6.3f+wing;
            Vector2 socket=profile[10]+new Vector2(wing*2,-2-load*(3+2*Sin(lobe)));
            TideFX.Infuse(Sigil.Foam,socket,new(17+4*load,12+8*energy),.57f*wing,
                Foam,.77f*energy,time*60,flipX:wing<0,motion:Medium.Breaker);
        }
    }

    // The current splits around the traveller and rejoins in the wake.
    // Anchor each pair to the real displacement history, not a fixed screen
    // decal: a stationary traveller below a solid ceiling leaves no wake.
    static void Ascend(WhaleRider hand,Vector2 camera,float time)
    {
        var path=hand.Wake;
        if(path.Length<2 || path[^1].Y-path[0].Y<2)return;
        float rate=Unit((path[^1].Y-path[0].Y)/((path.Length-1)*5.2f));
        float turn=time*7.1f;
        Span<Vector2> fin=stackalloc Vector2[13];
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<fin.Length;i++)
            {
                float t=i/(float)(fin.Length-1),q=t*(path.Length-1);
                int a=Math.Min((int)q,path.Length-2);
                var at=Vector2.Lerp(path[a],path[a+1],q-a);
                float lag=turn-6.9f*t+.85f*side;
                float room=Sin(t*3.14159265f);
                float arc=14+rate*6+3.7f*Sin(lag);
                float width=5+arc*room+4.7f*rate*t*Cos(lag*.73f);
                fin[i]=at-camera+new Vector2(side*width,t*8-17+1.5f*Sin(lag)*room);
            }
            var tone=side==1?Foam:Opal;
            TideFX.Trail(fin,8+5*rate,tone,.52f+.31f*rate,-time*1.19f);
            if(!Glass.Quiet)
                TideFX.Surfing(Sigil.Foam,fin,19,tone,.42f+.23f*rate,
                    time*60,0,true,side<0,.81f,motion:Medium.Fall);
        }
    }

    // Sliding vortices, not a scrolling shaft decal. Adjacent knots advance
    // at changing radial speeds; an envelope removes the seam at each cycle.
    static void Counterflow(Vector2 feet,float rise,float time,float pressure,float width,int seed)
    {
        if(rise<42)return;
        Span<Vector2> stem=stackalloc Vector2[18];
        int count=Glass.Quiet?2:3;
        for(int strand=0;strand<count;strand++)
        {
            int side=strand==1?-1:1;
            float age=time*(.49f+.084f*strand)+strand*.419f+seed*.037f;
            age-=Floor(age);
            float envelope=Sin(age*3.1415926f);
            float front=.21f+.78f*(.45f*age+.55f*age*age);
            float sweep=time*(2.74f+strand*.34f)+2.1f*strand;
            for(int j=0;j<stem.Length;j++)
            {
                float t=j/(float)(stem.Length-1);
                float y=front*(1-t);
                float curl=Sin(sweep-8.7f*y+.64f*Sin(4*y+time));
                float x=width*(.25f+.43f*curl+.17f*Sin(15*y-time))*(1-.51f*t);
                stem[j]=feet+new Vector2(side*x,-y*rise);
            }
            float gain=pressure*(.36f+.2f*envelope);
            var ink=strand==2?Opal:Foam;
            TideFX.Trail(stem,(strand==2?.32f:.62f)*width,ink,gain,-time*(.48f+.27f*strand),1-envelope);
            if(!Glass.Quiet && strand!=2)
                TideFX.Stamp(Sigil.Foam,stem[1],new Vector2(14,22),side*.5f,ink,gain*envelope,time*.38f);
        }
    }

    static void LivingShafts(Rectangle view,Vector2 cam,float time)
    {
        int count=0;
        foreach(var well in Wells)
        {
            if(well.Width!=3 || !view.Intersects(well))continue;
            int x=well.Left+1;
            int bottom=well.Bottom-1,top=well.Top;
            int run=0;
            for(int j=bottom;j>=top-1;j--)
            {
                var t=Main.tile[x,j];
                bool intact=j>=top && t.HasUnactuatedTile && t.TileType==TileID.VineRope && WallBand(x,j)>=0;
                if(intact)run++;
                if(intact && run<13)continue;
                if(run>=5)
                {
                    int source=j+run-(intact?1:0);
                    if(source<view.Top || source-run>view.Bottom){run=0;continue;}
                    Counterflow(World(new Point(x,source))-cam,run*16-9,time,.64f,21,x+source);
                    if(++count>=(Glass.Quiet?4:9))return;
                }
                run=0;
            }
        }
    }

    // The first note bends as one belly; the second divides at its middle;
    // the last has three lobes. Both ends stay pinned. The shared modal clock
    // follows the E4 / G4 / D5 score, octave-folded to readable frequencies.
    static void Bow(Vector2 body,float halfWidth,float height,int pitch,float time,float gain,Spectrum palette)
    {
        float phase=time*(pitch==0?8.09f:pitch==1?9.62f:14.41f);
        Span<Vector2> chord=stackalloc Vector2[23];
        for(int k=0;k<(Glass.Quiet?1:2);k++)
        {
            for(int i=0;i<chord.Length;i++)
            {
                float s=i/(float)(chord.Length-1),q=s*3.14159265f;
                float a=Sin(q),mode=Sin(q*(pitch+1));
                float pull=mode*Sin(phase+k*.77f)*.25f+a*.11f*Sin(q*(pitch+2))*Cos(phase*1.96f);
                chord[i]=body+new Vector2((s*2-1)*halfWidth,-height*(a*(1-k*.16f)+pull));
            }
            TideFX.Trail(chord,k==0?10.2f:5.9f,palette,(k==0?1:.52f)*gain,time*(k==0?.37f:-.25f));
        }
    }

    static void Resonance(WhaleRider hand,Vector2 camera,float time)
    {
        for(int k=0;k<3;k++)
        {
            Point mark=Rib(k);
            if(!Survives(mark,2))continue;
            Vector2 at=World(mark)-camera;
            if(!TideFX.InRange(at,80))continue;
            bool focus=!Chorus && k==hand.Notes;
            float pressure=focus?EaseInCubic(hand.Attending/(24f+8*k)):0;
            float gain=focus?.52f+.39f*pressure:k<hand.Notes || Chorus?.30f:.085f;
            if(!focus && !Chorus && k>hand.Notes && Glass.Quiet)continue;
            float stage=focus?1-pressure:1;
            Bow(at,25+stage*21,39+stage*(17+6*k),k,time,gain,focus?Honey:Opal);
        }
        if((!Chorus && hand.Notes==0) || Glass.Quiet)return;
        ChimingRibs(hand,camera,time);
    }

    // Landmarks measured on the transparent fossil, in source coordinates.
    // We deform each actual rib rather than tiling a stock fan over the bones.
    // Sixty-four supersamples per knot interval all remain inside the original
    // alpha (3712/3712). Normalise only after interpolation, as each generated
    // skull can have a different width and height.
    static readonly Vector2[][] Arches={
        new Vector2[]{new(409,96),new(423,115),new(425,133),new(418,149),new(413,155)},
        new Vector2[]{new(417,90),new(439,108),new(445,127),new(447,142),new(437,158)},
        new Vector2[]{new(430,84),new(455,97),new(463,116),new(466,134),new(460,155),new(447,172)},
        new Vector2[]{new(442,78),new(471,87),new(481,108),new(486,128),new(481,153),new(468,175),new(458,184)},
        new Vector2[]{new(454,72),new(480,82),new(498,102),new(506,123),new(504,146),new(493,166),new(480,181)},
        new Vector2[]{new(474,60),new(503,68),new(525,91),new(530,112),new(527,138),new(519,158),new(508,170)},
        new Vector2[]{new(486,55),new(517,56),new(540,73),new(550,99),new(549,121),new(542,145),new(533,155)},
        new Vector2[]{new(503,45),new(541,46),new(558,66),new(574,91),new(573,111),new(566,129),new(559,140)},
        new Vector2[]{new(523,40),new(547,43),new(574,53),new(587,67),new(591,88),new(589,104),new(582,120)},
        new Vector2[]{new(546,39),new(567,41),new(590,53),new(604,72),new(605,89),new(600,102)},
        new Vector2[]{new(569,39),new(592,46),new(608,58),new(615,69),new(613,80)}
    };
    static Vector2 TraceRib(Vector2[] keys,int i,float t)
    {
        Vector2 p=keys[Math.Max(0,i-1)],q=keys[i],r=keys[i+1],s=keys[Math.Min(i+2,keys.Length-1)];
        return .5f*(q*2+(r-p)*t+(p*2-q*5+r*4-s)*(t*t)+(q*3-p-r*3+s)*(t*t*t));
    }
    static void ChimingRibs(WhaleRider hand,Vector2 camera,float time)
    {
        int age=hand.FlashAge;
        int pitch=Math.Clamp(hand.Notes-1,0,2);
        float beat=(time*.24f)%1f;
        Vector2 origin=new(Whale.X*16,Whale.Y*16);
        Vector2 pixel=new(Whale.Width*16f/762f,Whale.Height*16f/252f);
        Span<Vector2> path=stackalloc Vector2[37];
        for(int m=0;m<Arches.Length;m++)
        {
            var keys=Arches[m];
            float u=(m+.5f)/Arches.Length;
            // Attack reaches successive real ribs, then damps independently.
            float clock=age-1.27f*m;
            float pulse=hand.Tone==2 && clock>=0 && clock<29 ?
                EaseOutExpo((clock+1)/8f)*(1-EaseInOutQuint(clock/29f)):0;
            float echo=Chorus?EaseInCubic(1-Abs(beat-u)/.36f):0;
            float gain=.77f*pulse+.45f*echo;
            if(gain<.028f)continue;
            int count=(keys.Length-1)*6;
            int len=0;
            for(int j=0;j<=count;j++)
            {
                int i=Math.Min(keys.Length-2,j/6);
                var rib=TraceRib(keys,i,(j-i*6)/6f);
                float span=j/(float)count;
                float mode=Sin(span*3.14159265f*(pitch+1));
                rib.X+=mode*(pulse*1.38f+echo*.58f)*Sin(clock*.48f-u*6);
                var pos=origin+(rib-new Vector2(131,2))*pixel;
                var cell=pos.ToTileCoordinates();
                // Stop at the first mined, covered or repainted section. Do
                // not pass light through a house that replaced the fossil.
                var wall=Main.tile[cell.X,cell.Y];
                if(WallBand(cell.X,cell.Y)!=2 || !Open(cell.X,cell.Y) || wall.IsWallInvisible ||
                    wall.WallColor!=0)break;
                path[len++]=pos-camera;
            }
            if(len<4 || !TideFX.InRange(path[0],Whale.Height*16))continue;
            float breadth=Math.Clamp(pixel.X*7.9f,8,17);
            TideFX.Trail(path[..len],breadth,Opal,gain,time*.43f+u,1-Unit(gain*3f));
            if(pulse>.42f && len>=9)
            {
                int head=(int)(EaseOutExpo(clock/35f)*(len-1));
                TideFX.Stamp(Sigil.SharpSpark,path[head],new Vector2(20,8),-.87f,Opal,
                    pulse*.6f,time*.72f,1-pulse);
            }
        }
    }

    static void Chord(WhaleRider hand,Vector2 camera,float clock)
    {
        int age=hand.FlashAge,voice=hand.Tone;
        Vector2 center=hand.Echo-camera;
        if(!TideFX.InRange(center,144))return;
        float t=Unit(age/34f),attack=EaseOutExpo(age/18f),tail=1-EaseInOutQuint(t);
        float dissolve=EaseInCubic(t);
        var hue=voice==0?Honey:voice==1?Foam:Opal;
        var debris=voice==0?Sigil.Feather:voice==1?Sigil.Foam:Sigil.SharpSpark;
        var press=voice==0?Sigil.Petal:voice==1?Sigil.Billow:Sigil.Cantor;
        TideFX.Stamp(Sigil.SmokePuff,center,new Vector2(32+attack*58,22+32*attack),-.4f+.16f*attack,
            hue,.51f*tail,clock*.26f,dissolve);
        var law=voice==0?BranchLaw.Pinion:voice==1?BranchLaw.Lung:BranchLaw.Voice;
        TideFX.Branch(law,press,center,new Vector2(20+49*attack,16+47*attack),.31f-.61f*attack,
            hue,.74f*tail,clock*.38f,dissolve,load:.25f+.68f*tail,vertical:voice==1);
        if(age<3)
        {
            TideFX.Flash(center,voice==2?53:43,hue,age,.78f);
            int key=unchecked(0x5186e1^(int)Main.GameUpdateCount-age^voice*1183);
            TideFX.Spray(key,center,new Vector2(0,voice==1?-2.7f:-.7f),debris,hue,voice==2?15:11,
                3.3f,28,voice==0?14:9,voice==1?-.018f:.055f);
        }
        if(voice==0)
            Braid(center,clock*1.3f,tail*.58f,12+55*attack,true);
        else if(voice==1)
        {
            TideFX.Stamp(Sigil.TornRing,center,new Vector2(18+133*attack,7+54*attack),
                -.11f+attack*.19f,Foam,.68f*tail,clock*.67f,dissolve,true);
            Counterflow(center+new Vector2(0,14),98,clock*1.86f,tail,38*attack,1);
        }
        else
            Bow(center,22+77*attack,21+51*attack,Math.Clamp(hand.Notes-1,0,2),clock,tail*.66f,hue);
    }
}
