using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;

using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

// Six one-handed silhouettes. This hook does not participate in Shoot, UseStyle,
// damage, hit detection, projectile lifetimes, item timing or player direction.
// Use the vanilla held-item layer so the fingers, shoulder and dyes remain in order.
public sealed class GaleSmith:GlobalItem
{
    internal readonly record struct Blade(Vector2 Socket,Vector2 Tip,float Scale,float Wind,
        float Lift,float Stroke,float Wrist,float Settle,Sigil Edge,Sigil Chip,Spectrum Hue);
    internal static readonly Blade[] Blades={
        new(new(16.5f,50.625f),new(60.375f,5.75f),1.16f,-1.86f,-2.37f,1.09f,.20f,.78f,
            Sigil.Furnace,Sigil.SharpSpark,new(new(81,31,49),new(255,106,51),new(255,244,201))),
        new(new(12.75f,50.75f),new(58.625f,6.5f),1.18f,.97f,1.21f,-1.83f,.16f,-1.35f,
            Sigil.SunTalon,Sigil.Shard,new(new(66,33,59),new(248,151,50),new(255,243,177))),
        new(new(10,52.25f),new(58.375f,6),1.13f,-1.66f,-2.18f,.80f,.27f,.40f,
            Sigil.Minute,Sigil.SharpSpark,new(new(40,33,74),new(35,212,199),new(255,248,194))),
        new(new(15.5f,48.5f),new(59.625f,4.625f),1.12f,-1.61f,-1.98f,.74f,.13f,.15f,
            Sigil.Meridian,Sigil.Shard,new(new(26,39,71),new(82,221,241),new(227,255,255))),
        new(new(12.25f,48.5f),new(57.625f,5.25f),1.17f,-1.11f,-2.02f,.88f,.22f,.49f,
            Sigil.Cantor,Sigil.SharpSpark,new(new(48,36,64),new(105,233,190),new(242,255,225))),
        new(new(11.125f,48.75f),new(58.375f,4.5f),1.18f,.73f,1.12f,-1.67f,.18f,-1.19f,
            Sigil.Hoarfrost,Sigil.Shard,new(new(25,57,83),new(92,204,253),new(243,249,255)))
    };
    internal static int Index(Item item)=>item?.ModItem switch{
        LavaFang=>0, SunArc=>1, SandGlass=>2, NorthStar=>3, Choirmaster=>4, Hoarfork=>5, _=>-1
    };
    public override bool AppliesToEntity(Item entity,bool lateInstantiation)=>Index(entity)>=0;
    public override void UseItemFrame(Item item,Player player){
        int i=Index(item);
        if(i<0||player.itemAnimation<=0||player.itemAnimationMax<=0||item.noUseGraphic||
            player.dead||player.ghost||player.frozen||player.noItems||player.stoned||player.direction==0)return;
        player.GetModPlayer<BladeHand>().Frame(item,i);
    }
    public override void PreModifyItemDraw(Item item,ref PlayerDrawSet drawInfo,ref DrawData drawData,
        ref DrawData? coloredDrawData,ref DrawData? glowMaskDrawData)
    {
        var p=drawInfo.drawPlayer;
        int i=Index(item);
        if(i<0||p.itemAnimation<=0||item.noUseGraphic||p.dead||p.ghost)return;
        var wrist=p.GetModPlayer<BladeHand>();
        if(!wrist.Live(i))return;
        var b=Blades[i];
        bool left=p.direction<0,fold=p.gravDir<0;
        SpriteEffects flip=(left?SpriteEffects.FlipHorizontally:SpriteEffects.None)|
            (fold?SpriteEffects.FlipVertically:SpriteEffects.None);
        var socket=new Vector2(left?64-b.Socket.X:b.Socket.X,fold?64-b.Socket.Y:b.Socket.Y);
        wrist.RecordTorso(p.body,drawInfo.usesCompositeTorso);
        var grip=drawInfo.usesCompositeTorso?wrist.Grip(p):p.itemLocation;
        var point=grip+(drawInfo.Position-p.position)-Main.screenPosition;
        var frame=new Rectangle(i%4*64,i/4*64,64,64);
        var page=Ink.Art("Armory/GaleSmith");
        var delta=b.Tip-b.Socket;
        float turn=wrist.Facing(p).ToRotation()-Atan2(delta.Y*p.gravDir,delta.X*p.direction);
        void Position(ref DrawData target){
            target.texture=page;target.sourceRect=frame;
            target.position=point;target.origin=socket;target.rotation=turn;
            target.effect=flip;target.scale=new Vector2(wrist.Size);
        }
        Position(ref drawData);
        if(coloredDrawData is DrawData c){Position(ref c);coloredDrawData=c;}
        if(glowMaskDrawData is DrawData glow){Position(ref glow);glowMaskDrawData=glow;}
    }
    internal static void Submit(Vector2 camera){
        if(Main.gameMenu)return;
        foreach(Player p in Main.ActivePlayers){
            if(p.itemAnimation<=0||p.dead||p.ghost||p.frozen||p.stoned||p.noItems||p.invis||
                p.fullRotation!=0||p.HeldItem.noUseGraphic)continue;
            int id=Index(p.HeldItem);
            if(id<0)continue;
            var hand=p.GetModPlayer<BladeHand>();
            if(hand.Live(id))hand.Cut(camera);
        }
    }
}

// State belongs to the player, not to an item slot or a global recorder. Reinitialize
// on load/teleport/turn, never join two attacks even when their types are equal.
public sealed class BladeHand:ModPlayer
{
    const int Samples=7;
    Vector2[] edge,inside;
    int index=-1,count,side,gravity,mark,step,duration,stamp;
    ulong tick;
    float angle,elbow;
    bool sparkle,compositeTorso=true;
    int observed=-1;
    internal void RecordTorso(int body,bool composite){observed=body;compositeTorso=composite;}
    internal float Size{get;private set;}
    internal bool Live(int i)=>i>=0&&index==i&&count>0&&unchecked(Main.GameUpdateCount-tick)<=1&&
        Player.direction==side&&(int)Player.gravDir==gravity&&
        duration==Player.itemAnimationMax&&Abs(duration-Player.itemAnimation-step)<=1;
    internal Vector2 Facing(Player p)=>new(Cos(angle)*p.direction,Sin(angle)*p.gravDir);
    internal Vector2 Grip(Player p){
        var grip=p.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,elbow);
        if(p.gravDir<0)grip.Y=2*p.MountedCenter.Y-grip.Y;
        return grip;
    }
    internal void Frame(Item item,int i){
        var p=Player;
        var b=GaleSmith.Blades[i];
        int t=Math.Max(0,p.itemAnimationMax-p.itemAnimation);
        int beats=Math.Max(1,p.itemAnimationMax-1);
        float u=Unit((float)t/beats);
        // Lag on the clock's catch and a brisk double correction of the compass needle.
        float lift=i switch{2=>.26f,3=>.12f,4=>.20f,_=>.18f};
        float drop=i switch{0=>.72f,1=>.66f,2=>.66f,3=>.62f,4=>.68f,_=>.69f};
        float v=Unit((u-lift)/(drop-lift)),f=v*v*(3-2*v),settle=Unit((u-drop)/(1-drop));
        float pulse=4*v*(1-v),sign=Sign(b.Stroke-b.Lift);
        float cut= u<lift?MathHelper.Lerp(b.Wind,b.Lift,EaseInCubic(u/lift)):
                   u<drop?MathHelper.Lerp(b.Lift,b.Stroke,f):
                        MathHelper.Lerp(b.Stroke,b.Settle,EaseOutBack(settle));
        if(i==2)cut+=.09f*Sin(settle*4*PI)*(1-settle);
        if(i==3)cut-=.13f*Sin(settle*3*PI)*(1-settle);
        angle=cut;
        elbow=(cut+sign*b.Wrist*pulse-MathHelper.PiOver2)*p.direction;
        // The renderer alone knows whether a modded torso supports separate hands.
        bool composite=observed!=p.body||compositeTorso;
        p.SetCompositeArmFront(true,Player.CompositeArmStretchAmount.Full,elbow);
        Vector2 grip=(composite?Grip(p):p.itemLocation)+new Vector2(0,p.gfxOffY);
        Size=p.GetAdjustedItemScale(item)*b.Scale;
        Vector2 d=Facing(p)*(Size*Vector2.Distance(b.Socket,b.Tip));
        Vector2 tip=grip+d;
        if(edge==null){edge=new Vector2[Samples];inside=new Vector2[Samples];}
        ulong now=Main.GameUpdateCount;
        if(index!=i||side!=p.direction||gravity!=(int)p.gravDir||duration!=p.itemAnimationMax||
            t<step||t>step+1||unchecked(now-tick)>1||Vector2.DistanceSquared(tip,edge[0])>114*114){
            count=0;sparkle=false;stamp++;
        }
        if(count==0||t!=step){
            count=Math.Min(Samples,count+1);
            for(int n=count-1;n>0;n--){edge[n]=edge[n-1];inside[n]=inside[n-1];}
        }
        edge[0]=tip;inside[0]=grip+d*.79f;
        index=i;side=p.direction;gravity=(int)p.gravDir;step=t;duration=p.itemAnimationMax;
        mark=(int)Round((lift+(drop-lift)*(sign>0?.58f:.45f))*beats);
        tick=now;
    }
    internal void Cut(Vector2 camera){
        if(count<2)return;
        float v=step/(float)Math.Max(1,duration-1);
        float gather=EaseInCubic(v/.24f),fade=EaseInOutQuint((v-.55f)/.41f);
        if(fade>=1||gather<=.005f)return;
        Span<Vector2> fringe=stackalloc Vector2[Samples];
        Span<Vector2> inlay=stackalloc Vector2[Samples];
        for(int j=0;j<count;j++){
            fringe[j]=edge[j]-camera;
            inlay[j]=inside[j]-camera;
        }
        if(!TideFX.InRange(fringe[0],146))return;
        var b=GaleSmith.Blades[index];
        using var pocket=new TideFX.Courtesy(true);
        float quiet=Glass.Quiet?.59f:1;
        var tangent=fringe[0]-fringe[1];
        float tide=(.48f+.52f*Unit(tangent.Length()/18))*gather*(1-fade)*quiet;
        float width=index switch{0=>14,1=>11,2=>7,3=>8,4=>9,_=>12};
        float flow=.098f*step;
        // The short moving edge is anchored to recorded world tips. No independent
        // slash coming out of the hilt; the projectile retains its own entire attack.
        TideFX.Trail(fringe[..count],width,b.Hue,tide*.58f,flow,.05f+.85f*fade);
        if(count>=3&&!Glass.Quiet){
            float rim=EaseOutExpo((v-.245f)*4)*(1-fade);
            TideFX.Surfing(b.Edge,inlay[1..count],width*1.75f,b.Hue,.35f*rim,
                flow*.63f,.13f+.8f*fade,flipX:side<0,force:.78f,motion:Current.Vein);
        }
        int age=step-mark;
        if((uint)age>=3)return;
        TideFX.Flash(fringe[0],32,b.Hue,age,.56f*quiet);
        if(!sparkle){
            sparkle=true;
            var v0=tangent.SafeNormalize(Vector2.UnitX)*1.82f;
            int key=unchecked((Player.whoAmI+1)*947821 ^ (stamp+1)*3718721 ^ (index+1)*60391);
            TideFX.Spray(key,fringe[0],v0,b.Chip,b.Hue,CuePocket.Loose(fringe[0],Glass.Quiet?2:4),
                3.6f,index==0?16:12,7,.09f);
        }
    }
}
