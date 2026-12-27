using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
using static Aftertides.CalderaArt;
namespace Aftertides;

// Coverage is contained in this projectile. No fake tile edits, no collision
// trap, and nothing is left in the world if the encounter ends early.
public sealed class CalderaCore : StormHazard
{
    const int Fall=27;
    Vector2 stone, point;
    int breakAt=-1;
    bool split;
    protected override bool Live => Frame is >=0 and <5;
    internal Vector2 Ledge=>stone;
    internal static void Drop(TideLord lord,Vector2 from,Vector2 ledge,int face)
    {
        var p=Spawn<CalderaCore>(lord,from,Vector2.Zero,face,.95f,Fall,128,19);
        if(p!=null)p.stone=ledge;
    }
    protected override void Pack(BinaryWriter w)
    {
        w.Write(stone.X);w.Write(stone.Y);w.Write(point.X);w.Write(point.Y);
        w.Write((short)breakAt);w.Write(split);
    }
    protected override void Unpack(BinaryReader r)
    {
        stone=new(r.ReadSingle(),r.ReadSingle());point=new(r.ReadSingle(),r.ReadSingle());
        breakAt=r.ReadInt16();split=r.ReadBoolean();
    }
    public override bool? CanCutTiles()=>false;
    internal override bool Hits(Vector2 pos, Vector2 half)
        => StormMath.Test(pos,half,stone-new Vector2(0,9),stone-new Vector2(0,27),Radius);
    internal override void Protect(Vector2 camera)
    {
        if(!split)CuePocket.Guard(stone-camera,stone-camera-new Vector2(0,Frame<5?23:83),25,Frame<0?.64f:.91f);
    }
    internal bool Intercept(Vector2 source,Vector2 axis,ref float distance)
    {
        if(Frame<13 || split || Abs(axis.X)<.025f)return false;
        float span=(stone.X-source.X)/axis.X;
        float y=stone.Y-(source.Y+axis.Y*span);
        if(span<33 || span>=distance || y< -8 || y>95)return false;
        float edge=25-20*Math.Clamp(y/90,0,1);
        distance=Max(10,span-edge/Abs(axis.X));
        return true;
    }
    internal void Brace(Vector2 at,int delay)
    {
        if(!Host || breakAt>=0)return;
        point=at;
        breakAt=Frame+delay;
        Projectile.netUpdate=true;
    }
    protected override void Step()
    {
        if(Frame<0) {
            float u=1+Frame/(float)Fall;
            Here=Vector2.Lerp(Origin,stone-new Vector2(0,16),u)-new Vector2(0,4*128*u*(1-u));
            if(Frame%4==0) StormStage.Fx("Stormtide/Scales",Here,Kind<0?0:PI,.39f);
            return;
        }
        Here=stone-new Vector2(0,30);
        if(Frame==0)StormStage.Hit("Stormtide/Throat","Stormtide/Slate",stone,-Vector2.UnitY,.79f,1.79f,.75f);
        if(Frame==13)StormStage.Play("Stormtide/Set",stone,.5f);
        if(breakAt>=0 && Frame>=breakAt && !split) {
            split=true;
            StormStage.Hit("Stormtide/Backdraft","Stormtide/Slate",point,Captain.NPC.Center-point,.93f,1.8f);
            if(Host)Projectile.netUpdate=true;
        }
        if(split) {
            int travel=Frame-breakAt;
            if(travel>=13) {
                if(Captain.Storm is BlackGlass wyrm)wyrm.Choke();
                Projectile.Kill();
            } else {
                Here=Vector2.Lerp(point,Captain.NPC.Center,MathF.Pow(travel/13f,1.38f));
            }
        }
        if(!split && Frame==Span-12)
            StormStage.Fx("Harbour/Chip",Here,-PI*.5f,.68f);
    }
    protected override void Render(SpriteBatch batch, Vector2 camera)
    {
        var pen=new StormPen(batch,camera,Number,-Kind,1,Color.White);
        if(Frame<0) {
            StormCue.Settle(batch,stone-camera,26,BlackGlass.Heat,1+Frame/(float)Fall);
            pen.Part(Core,Here,Kind*Frame*.132f,.97f);
            pen.Shine(Here,BlackGlass.Heat,.57f,37);
        } else if(split) {
            var dir=(Captain.NPC.Center-point).SafeNormalize(-Vector2.UnitY);
            var normal=new Vector2(-dir.Y,dir.X);
            pen.Part(Core,Here,(Frame-breakAt)*.23f*Kind,.80f);
            pen.Part(Core,Here-dir*23+normal*9,Frame*.39f,.38f);
            pen.Part(Core,Here-dir*16-normal*11,-Frame*.21f,.29f);
            pen.Shine(Here,BlackGlass.Heat,.69f,35);
        } else {
            float u=Math.Clamp((Frame+1)/9f,0,1);
            float q=Math.Clamp((Span-Frame)/12f,0,1);
            float heat=Max(Math.Clamp(1-Frame/16f,0,1),breakAt<0?0:Math.Clamp(1-(breakAt-Frame)/14f,0,1));
            float size=(1-Pow(1-u,3))*q;
            var tint=Color.Lerp(new Color(160,186,233),Color.White,heat);
            pen.Part(Spire,stone,0,1,0,tint,new Vector2(1.18f-.18f*u,size),q);
            if(heat>.02f)pen.Shine(Here,BlackGlass.Heat,heat*.85f,44);
        }
    }
}

// An expanding, finite fire jet. Use the same stop point for the flame,
// collision, the impact at the rock and visibility in the cue pocket.
public sealed class CalderaDraft : StormHazard
{
    EffectInstance flame;
    float cap;
    int hot;
    bool wall, answer;
    Vector2 axis;
    float LengthAt(int frame)
        => Min(cap,(frame+1)*76f)*Math.Clamp((hot-frame)/4f,0,1);
    Vector2 End=>Origin+axis*LengthAt(Frame);
    protected override bool Live=>Frame>=0 && Frame<hot;
    internal static void Ignite(TideLord lord,Vector2 source,Vector2 forward,float length,int phase,int mode)
    {
        float floor=StormMath.ClipLength(source,forward,length);
        if(floor<4) {
            StormStage.Hit("Stormtide/Throat","Stormtide/Slate",source,-forward,.75f,1.25f);
            return;
        }
        int hot=24+phase*2+mode;
        var blast=Spawn<CalderaDraft>(lord,source,Vector2.Zero,0,1.22f,0,hot+3,13.5f);
        if(blast==null)return;
        blast.hot=hot;
        blast.axis=forward;
        blast.cap=length;
        CalderaCore found=null;
        foreach(var p in Main.ActiveProjectiles)
            if(p.ModProjectile is CalderaCore plug && plug.Belongs(lord) && plug.Intercept(source,forward,ref blast.cap))
                found=plug;
        // A blocked path to a player never creates a remote counter.
        if(floor<blast.cap) {
            blast.cap=floor;
            blast.wall=true;
        } else if(found!=null) {
            blast.wall=true;
            var intercept=source+forward*blast.cap;
            foreach(var player in Main.ActivePlayers) {
                if(player.dead || player.ghost)continue;
                float behind=Vector2.Dot(player.Center-intercept,forward);
                if(behind<18 || behind>202 || behind+blast.cap>floor+player.width ||
                    !StormMath.Test(player.Center,player.Size*.5f,intercept,source+forward*length,23)) continue;
                blast.answer=true;
                found.Brace(intercept,hot);
                if(lord.Storm is BlackGlass wyrm)wyrm.Crack(intercept);
                break;
            }
        }
    }
    protected override void Pack(BinaryWriter w)
    {
        w.Write(axis.X);w.Write(axis.Y);w.Write(cap);w.Write((byte)hot);w.Write(wall);w.Write(answer);
    }
    protected override void Unpack(BinaryReader r)
    {
        axis=new(r.ReadSingle(),r.ReadSingle());cap=r.ReadSingle();hot=r.ReadByte();wall=r.ReadBoolean();answer=r.ReadBoolean();
    }
    protected override void Step()
    {
        if(Frame==0)StormStage.Hit("Stormtide/Firemouth","Stormtide/Blast",Origin,axis,1.04f,2.4f);
        if(Frame==hot) {
            flame?.Stop();
            return;
        }
        if(!Live)return;
        if(wall && Frame==(int)Ceiling(cap/76f)-1)
            StormStage.Hit("Stormtide/Backdraft","Stormtide/Flint",End,-axis,answer?1.06f:.65f,1.1f,.56f);
        if(!EffectManager.CanRun)return;
        if(flame?.IsAlive()!=true)
            flame=StormStage.Emit("Stormtide/Kilnfire",Origin,EffectRenderLayer.BehindProjectiles,8,Projectile.identity);
        flame?.SetRotation(axis.ToRotation()).SetScale(new Vector3(LengthAt(Frame)/260,1,1));
    }
    protected override void Finish()=>flame?.Stop();
    protected override void Render(SpriteBatch batch,Vector2 camera)
    {
        if(Live && flame?.IsAlive()!=true)
            StormCue.BeamBody(batch,Origin-camera,End-camera,Radius*2.25f,BlackGlass.Heat,.88f+.1f*Cos(Frame));
    }
    internal override bool Hits(Vector2 point,Vector2 half)
    {
        if(wall && Vector2.Dot(point-End,axis)>Abs(axis.X)*half.X+Abs(axis.Y)*half.Y)return false;
        return StormMath.Test(point,half,Origin,End,Radius);
    }
    internal override void Protect(Vector2 camera)
    {
        if(Live)CuePocket.Guard(Origin-camera,End-camera,Radius+10,.96f);
    }
}
