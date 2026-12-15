using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

// The destination is never a moving marker. A planted root becomes a specific tree
// with a specific future effect. A local rehearsal cannot change the real orchard.
public sealed partial class Crossing
{
    internal static int Grove=-1;
    static readonly Spectrum WarmSpring=new(new(19,43,54),new(250,181,105),new(255,251,217));
    static readonly Spectrum ClearSpring=new(new(23,38,62),new(83,201,223),new(234,255,252));
    static void PlantRoot(Wake shot)
    {
        // A continuous hold never accrues across beds; the first occupied bed
        // owns the attempt until released, not a particular network slot.
        Player Waiting(Vector2 point){
            foreach(var diner in Main.ActivePlayers)
                if(AtSea(diner)&&Abs(diner.velocity.X)<.6f&&Abs(diner.velocity.Y)<.1f&&
                    Vector2.DistanceSquared(diner.Center,point)<=shot.Radius*shot.Radius)return diner;
            return null;
        }
        Player left=Waiting(shot.Spot),right=Waiting(shot.Guide);
        if(left==null&&right==null){Marker=-1;Value=0;return;}
        bool warm=right==null || (left!=null && (Marker==0 || Marker<0 && left.whoAmI<=right.whoAmI));
        var p=warm?left:right;
        int select=warm?0:1;
        if(Marker!=select){Marker=select;Value=0;}
        CheckIn(p);
        if(++Value<shot.Ticks)return;
        if(warm)Stock++;else Other++;
        Next(p,20,true);
        Value=0;Marker=-1;
    }
    static bool VisibleGarden(Vector2 camera,out Vector2 anchor)
    {
        anchor=default;
        return Grove>=0&&!(Running&&Route==7&&Offshore)&&Landfall.Site(7,out anchor)&&TideFX.InRange(anchor-camera,530);
    }
    static int bloomWarm,bloomClear,visualSession=-1,bloomAge=-1,bloomSide;
    static uint flowerTime;
    static Vector2 bedPlace;
    static void DrawOrchard(SpriteBatch b,Vector2 camera,Vector2 world,int warm,int cool,bool active)
    {
        float tide=Main.GlobalTimeWrappedHourly;
        Vector2 Left=active?At(-1.5f*Direction,4):world-new Vector2(186,4);
        Vector2 Right=active?At(1.5f*Direction,4):world+new Vector2(186,-4);
        if(active&&visualSession!=Session){
            visualSession=Session;bloomWarm=warm;bloomClear=cool;bloomAge=-1;
        }
        if((active||visualSession==Session)&&(warm>bloomWarm||cool>bloomClear)){
            bloomSide=warm>bloomWarm?0:1;
            bedPlace=bloomSide==0?Left:Right;
            flowerTime=Main.GameUpdateCount;bloomAge=0;
            bloomWarm=warm;bloomClear=cool;
        }
        if(bloomAge>=0)bloomAge=(int)(Main.GameUpdateCount-flowerTime);
        bool planter=active&&Step%2==1;
        for(int side=0;side<2;side++){
            int count=Math.Clamp(side==0?warm:cool,0,4);
            var pigment=side==0?WarmSpring:ClearSpring;
            var foot=(side==0?Left:Right)-camera+new Vector2(0,25);
            var tree=Ink.Art(side==0?"Passages/WarmRoot":"Passages/ClearRoot");
            float sign=side==0?-1:1;
            for(int j=0;j<count;j++){
                bool fresh=bloomSide==side&&j==count-1&&bloomAge>=0&&bloomAge<35;
                float grow=fresh?EaseOutBack((bloomAge+1)/32f):1;
                float scale=(j switch {0=>.63f,1=>.44f,2=>.33f,_=>.27f});
                var place=foot+new Vector2(sign*(j switch{0=>0,1=>72,2=>-58,_=>106}),0);
                b.Draw(tree,place,null,Color.White*(j==0?.96f:.88f),.023f*Sin(tide*1.9f+.7f*j),new Vector2(128,250),
                  new Vector2(scale*EaseOutExpo(grow),scale*grow),j%2==0?SpriteEffects.None:SpriteEffects.FlipHorizontally,0);
            }
            var bed=Ink.Art(side==0?"Passages/WarmBed":"Passages/ClearBed");
            float charge=planter&&Marker==side?EaseInCubic(Value/24f):0;
            b.Draw(bed,foot,null,Color.White*(planter||!active?1:.72f),0,new Vector2(64,122),.68f+charge*.074f,SpriteEffects.None,0);
            if(!planter)continue;
            var target=foot-new Vector2(0,34);
            for(int k=0;k<4;k++){
                float delay=k*1.571f+tide*2;
                var offset=new Vector2(Cos(delay)*52,Sin(delay)*25-11)*(1-.89f*charge);
                TideFX.Stamp(side==0?Sigil.Petal:Sigil.Foam,target+offset,new Vector2(12+10*charge,20+9*charge),
                   -delay,pigment,.62f+.30f*charge,delay*.12f,.09f);
            }
            if(charge>0)TideFX.Stamp(Sigil.Crest,target,new Vector2(76,54),.7f*sign+charge,pigment,.67f*charge,tide*.8f,.14f,true,side==0);
        }
        if(active&&!planter){
            var at=Sample().Spot-camera+new Vector2(0,5*Sin(Sway));
            Sign(b,7,at,1,.13f*Sin(tide*2.2f),.79f);
            var wind=Step%4==0?WarmSpring:ClearSpring;
            TideFX.Stamp(Sigil.Petal,at-new Vector2(2,7),new Vector2(26,26),tide*.48f,wind,.62f,tide*.39f);
            for(int j=-1;j<=1;j+=2){
                float r=2.3f*tide+j*1.8f;
                TideFX.Stamp(Sigil.Feather,at+new Vector2(j*(24+4*Cos(r)),4*Sin(r)),
                   new Vector2(19,34),j*1.25f,wind,.78f,r*.19f,.09f,false,j<0);
            }
        }
        if(bloomAge<0||bloomAge>34)return;
        var bud=bedPlace-camera;
        var tone=bloomSide==0?WarmSpring:ClearSpring;
        float v=bloomAge/35f,fade=EaseInCubic(v),sh=EaseOutExpo((bloomAge+1)/18f);
        TideFX.Stamp(Sigil.SmokePuff,bud+new Vector2(0,9),new Vector2(92,46),-.22f,tone,.4f,-v,fade);
        if(bloomAge<3){
            TideFX.Flash(bud,84,tone,bloomAge,.87f);
            TideFX.Spray(0x6E0000+Session*7+warm+cool,bud,new Vector2(0,-3.6f),bloomSide==0?Sigil.Petal:Sigil.Foam,tone,15,5.1f,32,11,.17f);
        }
        TideFX.Stamp(Sigil.TornRing,bud,new Vector2(130,53)*sh,.16f+v*.45f,tone,.61f,v,fade,true);
        TideFX.Stamp(Sigil.Crest,bud-new Vector2(0,65*sh),new Vector2(87,68)*EaseOutExpo(v*1.5f),-1+1.9f*v,tone,.55f,-v,.06f+fade,true);
    }
}
