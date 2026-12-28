using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

public sealed partial class MoonClaw
{
    // The server chooses a pair for the next exchange. A used opener
    // cannot open the next one. Clients only need the committed movement.
    int opening, lastFollow=-1;
    bool finale;
    bool Submerged=>Act==Move.Burrow&&Age>=16&&Age<length;
    bool Rising=>Act==Move.Breach&&Age is >=2 and <=16;
    bool LastStand=>Broken&&NPC.life<=NPC.lifeMax/4;
    void NextExchange(Player p,int face){
        if(!Authority)return;
        if(Broken){
            // One active offence between successive recalls. The first
            // introduces the ricochet, the second covers a different lane.
            if(LastStand&&!finale){lastFollow=2;EclipseStart(p,face);return;}
            int choice=lastFollow<0?0:(lastFollow+Main.rand.Next(1,3))%3;
            lastFollow=choice;
            if(choice==0)Begin(Move.Mortar,109,NPC.Center,face);
            if(choice==1)Begin(Move.Cannon,135,NPC.Center,face);
            if(choice==2)EclipseStart(p,face);
        }else if(opening++%2==0)LockDown(p,face);
        else Begin(Move.Mortar,109,NPC.Center,face);
    }
    void EclipseStart(Player p,int face){
        // The entire salvo locks to one point before the first glint.
        if(LastStand)finale=true;
        Begin(Move.MoonfallCast,LastStand?189:136,Limit(Perch(p.Center),780),face);
    }
    void Dive(Player p,int face){
        var land=Limit(Perch(p.Center),930);
        int x=(int)land.X/16,y=(int)(land.Y+52)/16;
        if(!WorldGen.InWorld(x,y,12)||!WorldGen.SolidTile(x,y)){
            if(Broken)WindUp(p,face);else Begin(Move.Raise,32,NPC.Center,face);
            return;
        }
        Begin(Move.Burrow,74+(int)(Abs(land.X-NPC.Center.X)/20),land,face);
    }
    float DrawGun=>Act==Move.Cannon?Ease(Age/19f)*(1-Ease((Age-111)/21f)):0;
    float RaiseGun=>Ease((Age-58)/22f)*(1-Ease((Age-111)/21f));
    float Kick(int fire)=>Ease((Age-fire)/4f)*(1-Ease((Age-fire-4)/12f));
    float Dig=>Act==Move.Burrow?Ease(Age/16f):0;
    float Catapult(int sign){
        if(Act!=Move.Mortar)return 0;
        int t=Age-(sign==Side?0:29);
        return Ease(t/27f)*(1-Ease((t-36)/27f));
    }
    Vector2 Bore(int s){
        var hand=Hand(s);
        return (hand.Tip+hand.Tooth)*.5f;
    }
    void ShootJet(int sign){
        if(!Authority)return;
        // Start inside the open jaw so the jet stays in contact on recoil.
        var nozzle=Bore(sign)-new Vector2(sign*18,0);
        // Clip the water at the first solid wall, before creating the ray.
        int reach=0;
        for(;reach<1200;reach+=8){
            var midpoint=nozzle+new Vector2(sign*(reach+4),0);
            if(!WorldGen.InWorld((int)midpoint.X/16,(int)midpoint.Y/16,5)||
                Collision.SolidCollision(midpoint-new Vector2(4,8),8,16))break;
        }
        if(reach<24)return;
        Projectile.NewProjectile(NPC.GetSource_FromAI(),nozzle,Vector2.Zero,
            ModContent.ProjectileType<ClawJet>(),NPC.defDamage/2,0,Main.myPlayer,sign*reach);
    }
    void Lob(int sign){
        var muzzle=Bore(sign);
        Pulse("Hurl","Cast",muzzle,new Vector2(sign,-1),.84f);
        if(!Authority)return;
        for(int i=0;i<3;i++){
            var v=new Vector2(sign*(4.2f+i*3.15f),-7.2f-i*1.65f);
            Projectile.NewProjectile(NPC.GetSource_FromAI(),muzzle,v,ModContent.ProjectileType<SkipMine>(),
                NPC.defDamage/2,0,Main.myPlayer);
        }
    }
    void Shaft(int k,int delay){
        if(!Authority)return;
        var aim=goal+new Vector2(k*152,0);
        int x=(int)aim.X/16,mid=(int)aim.Y/16;
        if(!WorldGen.InWorld(x,mid,24))return;
        int y=mid-13;
        while(y<mid+22&&!WorldGen.SolidTile(x,y))y++;
        if(y==mid+22)return;
        var floor=new Vector2(aim.X,y*16);
        int height=0;
        for(;height<864; height+=8){
            var at=floor-new Vector2(12,height+8);
            if(at.Y<32||Collision.SolidCollision(at,24,8))break;
        }
        if(height<112)return;
        Projectile.NewProjectile(NPC.GetSource_FromAI(),floor,Vector2.Zero,
            ModContent.ProjectileType<MoonShaft>(),NPC.defDamage/2,0,Main.myPlayer,-delay,height);
    }
    void Breakwater(Player p,int face){
        switch(Act){
            case Move.Cannon:
                if(Age is 9 or 68)DeckSound.Play("Charge",NPC.Center,.74f);
                if(Age is 23 or 81){
                    Foredeck.Play("Nacre",Bore(Side),new Vector2(Side,0),1);
                    if(length>135)Foredeck.Play("Nacre",Bore(-Side),new Vector2(-Side,0),1);
                }
                if(Age is 38 or 96){
                    ShootJet(Side);
                    if(length>135)ShootJet(-Side);
                    DeckSound.Play("Spout",Bore(Side),.94f);
                }
                if(Age>=length){
                    if(!Broken)Begin(Move.Raise,32,NPC.Center,face);
                    else if(length>135)WindUp(p,face);
                    else Hold(Move.Heave,164);
                }
                break;
            case Move.Mortar:
                if(Age is 6 or 35)DeckSound.Play("Latch",NPC.Center,.64f);
                if(Age==32)Lob(Side);
                if(Age==61)Lob(-Side);
                if(Age>=length){
                    if(Broken)EclipseStart(p,face);
                    else Dive(p,face);
                }
                break;
            case Move.Burrow:
                if(Age==1)Pulse("Tiller","Rigging",start+new Vector2(0,46),-Vector2.UnitY,.82f);
                float travel=Glide(Math.Clamp((Age-15f)/(length-42),0,1));
                Fly(travel,-26);
                if(Age>=16&&Age<length-26&&Age%6==0){
                    var trail=Perch(NPC.Center)+new Vector2(0,47);
                    Foredeck.Play("Chalk",trail,new Vector2(-Side,-.24f),.92f);
                }
                if(Age==length-25)Pulse("Tiller","Depth",goal+new Vector2(0,47),-Vector2.UnitY,1.12f);
                if(Age>=length){
                    // Keep the arc fixed even if terrain changes mid-leap.
                    int rise=0;
                    for(;rise<222;rise+=6)
                        if(Collision.SolidCollision(goal-new Vector2(49,rise+39),98,8))break;
                    Begin(Move.Breach,64,goal-new Vector2(0,rise));
                }
                break;
            case Move.Breach:
                if(Age==1){
                    var root=start+new Vector2(0,48);
                    Pulse("Tiller","Boom",root,-Vector2.UnitY,1.42f);
                    for(int s=-1;s<=1;s+=2){
                        Fracture("Reefbreak",root+new Vector2(s*98,0),s,1.4f);
                        if(!Authority)continue;
                        for(int j=0;j<5;j++)
                            Projectile.NewProjectile(NPC.GetSource_FromAI(),root,new Vector2(s*(6+j*2.4f),-15+j*2f),
                                ModContent.ProjectileType<MoonShard>(),NPC.defDamage/2,0,Main.myPlayer,.39f);
                    }
                }
                // Fast takeoff, apex, then land at the committed point.
                float u=Math.Clamp(Age/49f,0,1);
                Fly(4*u*(1-u));
                if(Age==50)Pulse("Tiller","Hammer",start+new Vector2(0,46),-Vector2.UnitY,.93f);
                if(Age>=length){
                    if(Broken)WindUp(p,face);
                    else Begin(Move.Raise,32,NPC.Center,face);
                }
                break;
            case Move.MoonfallCast:
                if(Age==1)DeckSound.Play("Bell",NPC.Center,.94f);
                if(Age==22){
                    // Two ranks close in from the flanks. Walk into a lane
                    // just vacated by the first before the middle falls.
                    for(int k=-6;k<=6;k++)if(k!=0)Shaft(k,35+(6-Math.Abs(k))*7);
                }
                if(Age==64){
                    Shaft(0,43);
                    DeckSound.Play("Tension",NPC.Center,.77f);
                }
                if(length>136&&Age==103){
                    for(int k=-5;k<=5;k++)if(k!=0)Shaft(k,28+Math.Abs(k)*6);
                    DeckSound.Play("Bell",NPC.Center,.76f);
                }
                if(Age>=length)Hold(Move.Heave,164);
                break;
        }
    }
}
