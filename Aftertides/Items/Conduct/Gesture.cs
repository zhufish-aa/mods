using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal sealed partial class Lead
{
    // Work at 60 updates/s. All choices are locked to a discrete event. There is no
    // continuous ownership of the aim, no companion projectile, no per-tick packet.
    static int Length(int n)=>n switch{
        3=>58,7=>59,11=>54,15=>73,19=>62,
        23=>66,27=>67,31=>74,35=>61,39=>60,
        43=>60,47=>68,51=>69,55=>71,59=>65,
        63=>80,67=>67,71=>70,75=>79,79=>84,_=>0
    };
    void ResetGesture(){
        grounded=departed=crouch=false;
        feature=marksUsed=0;
        berth=spur=root=tip=aim;
        heading=SignOr(q.velocity.X,side);
        if(slot is 19 or 51){
            marks??=new Vector2[7];
            marks[0]=stand;
            marksUsed=1;
        }
    }
    // Vanilla lock-on may snap to an NPC nowhere near an empty click. Preserve
    // that vanilla lock for regular summons; only fork this order on a real tap.
    NPC ConfirmedRetap(bool same=false){
        var t=Choice(same);
        if(t==null)return null;
        if(Terraria.GameInput.PlayerInput.UsingGamepad)return t;
        var area=t.Hitbox;
        area.Inflate(13,13);
        return area.Contains(Main.MouseWorld.ToPoint())?t:null;
    }
    NPC Marked(){
        if((uint)mark>=Main.maxNPCs)return null;
        var t=Main.npc[mark];
        return t.type==kind&&Available(t,captain)?t:null;
    }
    Vector2 Echo(int ticks,float reach=155)=>aim+Bound(drift*ticks,reach);
    Vector2 ReadAim(Vector2 basePoint,float len){
        Vector2 delta=Main.MouseWorld-basePoint;
        return Finite(delta)?Bound(delta,len):Vector2.Zero;
    }
    static Vector2 FloorGrip(Vector2 foot,int reach,out bool found){
        // Surface search. Do not jump a wall, wrap a world edge, or invent ground over air.
        var p=foot-new Vector2(5,10);
        found=false;
        if(!WorldGen.InWorld((int)p.X/16,(int)p.Y/16,6)||Collision.SolidCollision(p,10,10))return foot;
        for(int i=0;i<reach;i+=8){
            float move=Min(8,reach-i);
            float step=Collision.TileCollision(p,Y*move,10,10).Y;
            if(step<move-.01f){
                found=step>=-.01f;
                return found?p+new Vector2(5,10+step):foot;
            }
            p+=Y*step;
            if(!WorldGen.InWorld((int)p.X/16,(int)p.Y/16,6))return foot;
        }
        return foot;
    }
    void HitTip(Vector2 current,Vector2 prior,int note,float size){
        From=prior;To=current;Note=note;Breadth=size;
    }
    void RecordPath(){
        if(Age%5!=0||marksUsed>=7)return;
        marks[marksUsed++]=stand+Bound(captain.MountedCenter-stand,352);
    }
    Vector2 Trace(float t){
        if(marksUsed<2)return stand;
        float f=Unit(t)*(marksUsed-1);
        int i=Math.Min(marksUsed-2,(int)f);
        return Mix(marks[i],marks[i+1],f-i);
    }
    static Vector2 Skim(Vector2 tail,Vector2 head,float length,float u,float bias){
        var d=(head-tail).SafeNormalize(Vector2.UnitX);
        return Mix(tail,head+d*length,Glide(u))+Normal(d)*(bias*Sin(PI*Unit(u)));
    }
    // Outside the contact window use a follow-through, not another silent hit or teleport.
    void Release(Vector2 seat,Vector2 motion,int start){
        float t=U(Age,start,duration);
        here=seat+motion*EaseOutExpo(t)-Y*(S(t)*16);
    }
}
