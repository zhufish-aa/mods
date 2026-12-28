using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

public sealed partial class MoonClaw
{
    // The exposed keel can be struck by any class, including a summon.
    // Latch on a real damaging hit, then change state on the authority's next tick.
    bool overturned;
    bool Exposed=>Act==Move.Heave&&Age is >=92 and <=158;
    internal bool DrawingGlass=>Act==Move.Heave;
    void WindUp(Player p,int face){
        // Land to one side. Commit to a level crossing before the claw opens.
        Vector2 bank=Perch(p.Center-new Vector2(332*face,0));
        bank.Y=Min(bank.Y-72,p.Center.Y-61);
        var end=Limit(bank,870);
        Begin(Move.Vault,Math.Max(38,(int)((end-NPC.Center).Length()/16)),end,face);
    }
    void HighTide(Player p,int face){
        switch(Act){
            case Move.Heave:
                if(overturned){
                    if(Authority){overturned=false;Hold(Move.Stagger,84);}
                    return;
                }
                if(Age==1)DeckSound.Play("Undertow",NPC.Center,.8f);
                if(Age==32){
                    for(int s=-1;s<=1;s+=2)
                        Foredeck.Play("Tiller",Hand(s).Tip,-Vector2.UnitY,.91f);
                    DeckSound.Play("Hammer",NPC.Center,.85f);
                    CrackShelf(true);
                }
                if(Age==51)DeckSound.Play("Outcrop",NPC.Center,.68f);
                if(Age==84)DeckSound.Play("Tension",NPC.Center,.65f);
                if(Age==93)Foredeck.Play("Nacre",NPC.Center+new Vector2(0,24),-Vector2.UnitY,.82f);
                if(Age==106)DeckSound.Play("Shear",NPC.Center,.76f);
                if(Age>=length)Hold(Move.Release,52);
                break;
            case Move.Release:
                if(Age==1){
                    HighFan();
                    Rain();
                }
                if(Age==36)DeckSound.Play("Fall",NPC.Center,.57f);
                if(Age>=length)Dive(p,face);
                break;
            case Move.Stagger:
                if(Age==1){
                    if(!Fracture("Sunder",NPC.Center+new Vector2(0,16),1,1.26f))
                        Foredeck.Play("Shatter",NPC.Center+new Vector2(0,16),-Vector2.UnitY,1.4f);
                    DeckSound.Play("Break",NPC.Center,.95f);
                }
                if(Age==9){
                    for(int s=-1;s<=1;s+=2)Foredeck.Play("Tiller",Hand(s).Tip,-Vector2.UnitY,.77f);
                    DeckSound.Play("Keel",NPC.Center,.89f);
                }
                if(Age>=length)Begin(Move.Cannon,148,NPC.Center,face);
                break;
            case Move.Vault:
                Fly(Glide(Min(1,Time*1.32f)),80);
                if(Age==1)Pulse("Tiller","Keel",start+new Vector2(0,42),-Vector2.UnitY,.73f);
                if(Age==length-13)Pulse("Nacre","Latch",Hand(Side).Hinge,new Vector2(Side,0),.65f);
                if(Age>=length){
                    var end=NPC.Center+new Vector2(Side*658,0);
                    // Stop at a cliff rather than cut through a house or mountainside.
                    for(int i=16;i<658;i+=16){
                        if(!Collision.SolidCollision(NPC.position+new Vector2(i*Side,0),NPC.width,NPC.height))continue;
                        end.X=NPC.Center.X+Side*(i-16);
                        break;
                    }
                    Begin(Move.Sweep,32,end);
                }
                break;
            case Move.Sweep:
                if(Age==1)Pulse("Breakaway","Rake",start,new Vector2(Side,0),.94f);
                Fly(Glide(Time),-35);
                if(Age==length)Pulse("Dent","Snapjaw",Hand(Side).Tip,new Vector2(Side,0),1);
                if(Age>=length+6)Begin(Move.Raise,26,NPC.Center,face);
                break;
        }
    }
}

// Each dislodged shard has one fixed takeoff point, a free rise, a quiet
// turn at the apex and a straight inward pass. The lower lane stays open.
// The parent is stationary throughout and supplies a shared network clock.
public sealed class TideGlass:ModProjectile
{
    public override string Texture=>"Aftertides/Assets/Moonfall/Shard";
    int Age;
    int Side=>Math.Sign(Projectile.ai[1]);
    int Index=>Math.Abs((int)Projectile.ai[1])-1;
    int Lift=>Index*4+8;
    int Recall=>54+(9-Index)*2;
    float Progress=>Math.Clamp((Age-Recall)/(float)(87+Index*2-Recall),0,1);
    float Height=>156+(Index%3)*63+22*Sin(.81f*Index);
    public override void SetDefaults(){
        Projectile.width=Projectile.height=20;
        Projectile.hostile=Projectile.netImportant=Projectile.ignoreWater=true;
        Projectile.tileCollide=false;Projectile.penetrate=-1;
        Projectile.aiStyle=-1;Projectile.timeLeft=146;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanHitNPC(NPC npc)=>false;
    public override bool? CanDamage()=>Moonfall.Duel&&Age>=Recall+2&&Progress<.96f&&!Projectile.hide?null:false;
    public override bool? Colliding(Rectangle bounds,Rectangle target){
        if(CanDamage()==false)return false;
        float distance=0;
        return Collision.CheckAABBvLineCollision(target.TopLeft(),target.Size(),Projectile.Center-new Vector2(22,0),
            Projectile.Center+new Vector2(22,0),16,ref distance);
    }
    public override void AI(){
        int owner=(int)Projectile.ai[2];
        if((uint)owner>=Main.maxNPCs||!Moonfall.Duel||
           Main.npc[owner] is not {active:true,ModNPC:MoonClaw crab}||!crab.DrawingGlass){
            Projectile.Kill();return;
        }
        var n=Main.npc[owner];
        Age=(int)n.ai[1]-51;
        if(Progress>=1){Projectile.Kill();return;}
        float x=136+106*Index+(.11f*(120+(Index*7%5)*12));
        float rise=Math.Clamp((Age-Lift)/14f,0,1);
        float lift=1-(1-rise)*(1-rise);
        float dive=Progress;
        float y=MathHelper.Lerp(n.Center.Y+47-Projectile.ai[0],Height,lift)+Sin(rise*PI)*23f;
        // Leave room to duck below the converging upper rows.
        Projectile.Center=n.Center+new Vector2(Side*MathHelper.Lerp(x+lift*36,36,dive),
            47-MathHelper.Lerp(y,124+Index%3*25,dive*dive));
        Projectile.hide=Age<Lift||Collision.SolidCollision(Projectile.position,20,20);
        float turn=MathHelper.SmoothStep(0,1,Math.Clamp((Age-Recall+16)/14f,0,1));
        Projectile.rotation=-PI*.5f-Side*(turn*PI*.5f-(1-turn)*.28f);
        if(Age==Recall&&!Projectile.hide&&Index%3==0)
            Foredeck.Play("Shatter",Projectile.Center,new Vector2(-Side,0),.57f);
    }
    public override void OnKill(int timeLeft){
        if(Moonfall.Duel&&Progress<1&&!Projectile.hide&&Index%2==0)
            Foredeck.Play("Shatter",Projectile.Center,-Vector2.UnitY,.62f);
    }
    public override bool PreDraw(ref Color lightColor){
        if(Projectile.hide||Age<Lift)return false;
        var b=Main.spriteBatch;
        var at=Projectile.Center-Main.screenPosition;
        var tex=Ink.Art("Moonfall/Shard");
        float pulse=Max(0,1-Abs(Age-Recall+4)/9f);
        var tint=new Color(64,214,255);
        var opacity=Math.Clamp((Age-Lift+1)/9f,0,1);
        float scale=1.42f+Index%3*.14f+Max(0,Min(1,(Age-Recall+5)/5f))*.54f;
        if(Age>=Recall){
            Glass.Stroke(b,at+new Vector2(83*Side,0),at,tint,.67f,12);
            Ink.Haze(b,at,tint,.65f,28);
        }
        b.Draw(tex,at,null,Color.White*opacity,Projectile.rotation,new Vector2(16,6),scale,SpriteEffects.None,0);
        Ink.Cross(b,at,Color.White,34,pulse*Glass.Flash,.13f);
        return false;
    }
}
