using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

public sealed partial class Crossing
{
    static readonly Spectrum AirGold=new(new(44,32,56),new(249,172,83),new(255,254,205));
    static readonly Spectrum RoseSeal=new(new(23,33,51),new(252,143,104),new(255,248,222));
    static readonly Spectrum ReedSeal=new(new(23,33,51),new(134,226,201),new(255,248,222));
    static bool VisibleKeepsake(int n,Vector2 camera,out Vector2 origin){
        origin=default;
        if((Running&&Offshore&&Route==n)||(n==19?Letter<0:!Landfall.Has(9)))return false;
        return Landfall.Site(n,out origin)&&TideFX.InRange(origin-camera,665);
    }
    static void StampObject(SpriteBatch b,string name,Vector2 pivot,Vector2 origin,Vector2 scale,Color tint,float angle=0,bool mirror=false)
        =>b.Draw(Ink.Art("Passages/"+name),pivot,null,tint,angle,origin,scale,
          mirror?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    static void WhaleWatch(SpriteBatch b,Vector2 anchor,float rise,bool working)
    {
        float t=Main.GlobalTimeWrappedHourly;
        float phase=t*.59f;
        float scale=working?.74f:.59f;
        float sx=working?0:176*Sin(.11f*t);
        float v=working?.84f:.72f;
        var berth=anchor+new Vector2(sx+17*Cos(phase),30-257*rise+9*Sin(phase));
        float roll=.022f*Cos(phase*.97f);
        var material=new Color(169,188,225)*v;
        StampObject(b,"CloudWhale",berth,new Vector2(215,311),new Vector2(scale),material,roll);
        var glass=Color.Lerp(new Color(106,124,155),Color.White,rise);
        StampObject(b,"CloudTown",berth-new Vector2(0,3),new Vector2(128,212),new Vector2(1.39f*scale),glass*v,roll);
        if(!working&&Glass.Quiet)return;
        for(int i=0;i<3;i++){
            float amount=EaseInOutQuint(3*rise-i);
            var window=berth+new Vector2((i-1)*81,-(i==0?88:i==1?43:54))*scale;
            TideFX.Stamp(Sigil.SoftGlow,window,new Vector2(39,31)*scale,.01f,
               AirGold,(.66f+.19f*Sin(1.8f*t+3*i))*amount,phase);
        }
    }
    static int observedSails=-1,levelAtWatch=-1,lastSession=-1,justChanged;
    static uint changedAt;
    static void Airfield(SpriteBatch b,Vector2 camera,Wake token)
    {
        bool stage=token.Kind==TaskKind.Vane;
        float climb=stage?0:EaseInOutQuint((Elapsed+24)/80f);
        float t=Sway;
        var place=Center-camera;
        WhaleWatch(b,place,(Step/2+climb)/3f,true);
        if(!stage)return;
        if(Session!=lastSession||levelAtWatch!=Step){
            observedSails=Stock;levelAtWatch=Step;lastSession=Session;justChanged=0;
        }
        if(observedSails!=Stock){
            justChanged=observedSails^Stock;observedSails=Stock;
            changedAt=Main.GameUpdateCount;
        }
        int age=(int)(Main.GameUpdateCount-changedAt);
        Span<Vector2> wind=stackalloc Vector2[21];
        for(int j=0;j<Sails;j++){
            var pivot=VaneAt(j)-camera;
            bool lit=(Stock&(1<<j))!=0;
            bool turn=(justChanged&(1<<j))!=0&&age<28;
            float opening=turn?EaseOutBack(age/13f):1;
            var theme=lit?AirGold:ClearSpring;
            float tint=lit?.97f:.82f;
            float cant=Sin(t*1.5f+j*3.2f)*.063f;
            var refpoint=new Vector2(64,lit?72:66);
            StampObject(b,lit?"OpenVane":"ClosedVane",pivot,refpoint,
                new Vector2(.39f+.28f*opening,.71f-.04f*opening),Color.White*tint,cant);
            float charge=EaseInCubic((Elapsed+22)/28f);
            for(int k=0;k<wind.Length;k++){
                float phase=k/20f;
                wind[k]=pivot+new Vector2(Sin(t*1.8f+phase*5.2f)*10*Sin(phase*PI),
                    33+73*phase);
            }
            TideFX.Trail(wind,10+3*Sin(t+.9f*j),theme,.5f*charge,t*.55f,.08f);
            if(lit){
                float lift=1-(Step/2f+.35f)/3;
                var deck=place-new Vector2(0,220-219*lift);
                for(int k=0;k<wind.Length;k++){
                    float x=k/20f;
                    wind[k]=Vector2.Lerp(pivot,deck,x)+new Vector2(15*Sin(t+5*x),-72)*Sin(x*PI);
                }
                TideFX.Trail(wind,12,theme,.53f,t*.77f,.09f);
            }
            if(!turn)continue;
            float expand=EaseOutExpo((age+1)/16f),burn=EaseInCubic(age/28f);
            TideFX.Stamp(Sigil.SmokePuff,pivot+new Vector2(0,9),new Vector2(83,66),-.24f,theme,.38f,-t,burn);
            TideFX.Stamp(Sigil.TornRing,pivot,new Vector2(102,67)*expand,.25f+burn,theme,.73f,t*.28f,burn,true);
            TideFX.Stamp(Sigil.Crest,pivot-new Vector2(0,39*expand),new Vector2(77,51)*expand,-1.5f+burn,theme,.56f,-t*.36f,burn,true);
            if(age<3){
                TideFX.Flash(pivot,65,theme,age,.8f);
                TideFX.Spray(0x672000+Session*19+Step*3+j,pivot,new Vector2(0,-2.9f),Sigil.Feather,theme,9,4.85f,26,11,.105f);
            }
        }
    }

    // In the last chapter the island is printed as two registering plates. A
    // previous expedition changes the composition, not just its progress label.
    static void Keepsake(SpriteBatch b,Vector2 amber,int recipient,bool active)
    {
        float t=Main.GlobalTimeWrappedHourly;
        Vector2 center=amber-new Vector2(0,active?84:113+3*Sin(t*.85f));
        bool adjusting=active&&Step==7;
        float delta=0;
        if(adjusting){
            Player observer=Main.myPlayer<Main.maxPlayers?Main.LocalPlayer:Main.player[Captain];
            if(!AtSea(observer))observer=Main.player[Captain];
            delta=Math.Clamp((observer.Center.X-At((recipient==0?-.76f:.76f)*Direction).X)/160f,-1,1);
            delta=CopySign(Max(0,Abs(delta)-29/160f),delta);
        }
        float open=active?Step<4?.23f:Step==4?.41f:Step==5?.63f:Step==6?.78f:1:.88f;
        float w=.59f*open;
        var coast=Ink.Art("Passages/FoldedCape");
        for(int side=0;side<2;side++){
            float sign=side*2-1;
            var crop=new Rectangle(side*256,214,256,298);
            var offset=new Vector2(sign*Abs(delta)*61,sign*delta*43);
            var ink=active&&Step<7?Color.Lerp(new Color(75,131,181),new Color(228,217,153),open):Color.White;
            b.Draw(coast,center+offset,crop,ink*(active?.93f:.79f),sign*delta*.089f,
              new Vector2(side==0?256:0,279),new Vector2(w,.51f*open),SpriteEffects.None,0);
        }
        var paper=recipient==0?RoseSeal:ReedSeal;
        var stamp=center+new Vector2(recipient==0?-131:132,-61)*open;
        if(recipient>=0)StampObject(b,recipient==0?"SealBird":"SealBoat",stamp,new Vector2(64),new Vector2(.32f*open),Color.White*.91f,Sin(t*.6f)*.07f);
        if(Abs(delta)>.03f)return;
        if(Landfall.Has(0))Sign(b,0,center+new Vector2(-64,-9)*open,.54f*open,-.08f,.96f);
        if(Grove>=0){
            for(int j=0;j<4;j++){
                float sz=(.126f+.015f*Cos(j*1.9f))*open;
                StampObject(b,j<Grove?"WarmRoot":"ClearRoot",center+new Vector2(14+j*21,-32-j*3)*open,new Vector2(128,250),new Vector2(sz),Color.White*.89f,Sin(t+j)*.044f,(j&1)==1);
            }
        }
        if(Landfall.Has(9)){
            var port=center+new Vector2(23+16*Sin(t*.39f),-123+4*Cos(t*.95f))*open;
            StampObject(b,"CloudWhale",port,new Vector2(215,311),new Vector2(.143f*open),Color.White*.95f);
            StampObject(b,"CloudTown",port,new Vector2(128,212),new Vector2(.197f*open),Color.White*.95f);
        }
        var lantern=center+new Vector2(-55,-121)*open;
        TideFX.Stamp(Sigil.SoftGlow,lantern,new Vector2(37,26)*open,.02f,paper,.83f,t*.7f);
    }
    static void Exposures(SpriteBatch b,Vector2 camera,Wake token)
    {
        var anchor=Center-camera;
        var point=token.Spot-camera;
        float f=Main.GlobalTimeWrappedHourly;
        bool bird=Recipient==0;
        var paper=bird?RoseSeal:ReedSeal;
        if(Step>=4)Keepsake(b,anchor,Recipient,true);
        if(token.Kind==TaskKind.Post){
            StampObject(b,"FlyingLetter",point+new Vector2(0,5*Sin(f*2)),new Vector2(64,82),new Vector2(.73f),Color.White,.08f*Sin(f));
            for(int k=0;k<3;k++){
                var phase=f*1.7f+k*2.095f;
                TideFX.Stamp(Sigil.Feather,point+new Vector2(49*Cos(phase),25*Sin(phase)),new Vector2(16,28),phase,RoseSeal,.68f,phase*.3f);
            }
        }
        if(token.Kind==TaskKind.Seal){
            StampObject(b,"FlyingLetter",anchor-new Vector2(0,109+5*Sin(f*2)),new Vector2(64,82),new Vector2(.9f),Color.White);
            for(int j=0;j<2;j++){
                var wax=(j==0?token.Spot:token.Guide)-camera;
                float press=Marker==j?EaseInCubic(Value/24f):0;
                StampObject(b,j==0?"SealBird":"SealBoat",wax,new Vector2(64),new Vector2(.62f+press*.12f),Color.White,Sin(f+j*PI)*.08f);
                TideFX.Stamp(Sigil.TornRing,wax,new Vector2(117-26*press,96-11*press),j==0?f*.57f:-f*.57f,
                    j==0?RoseSeal:ReedSeal,.61f+.3f*press,.2f*f,.18f-.14f*press,true);
            }
        }
        if(token.Kind==TaskKind.Shadow){
            var u=token.Fraction;
            var moonColor=new Spectrum(new(22,19,65),new(92,106,193),new(212,246,251));
            TideFX.Stamp(Sigil.SmokePuff,point,new Vector2(175,104),.05f,moonColor,.9f,.13f*f,.025f);
            TideFX.Stamp(Sigil.Crest,point,new Vector2(148,92),.15f,moonColor,.62f,-.28f*f,.09f,true);
            TideFX.Stamp(Sigil.TornRing,point,new Vector2(173,111),.21f-Sin(PI*u)*.19f,moonColor,.61f+.3f*EaseInCubic(u),-.5f*f,.1f,true);
            var eye=token.Guide-camera;
            TideFX.Stamp(Sigil.SlashArc,eye,new Vector2(51,64),u*PI,AirGold,.86f,.5f*f,.05f,true);
            if(Elapsed>=token.Ticks-3&&Elapsed<token.Ticks)TideFX.Flash(eye,54,AirGold,Elapsed-token.Ticks+3,.7f);
        }
        if(token.Kind is TaskKind.Register or TaskKind.Letter){
            float strength=token.Kind==TaskKind.Letter?.96f:.46f+.36f*EaseInCubic(Value/24f);
            StampObject(b,"FlyingLetter",point-new Vector2(0,38),new Vector2(64,82),new Vector2(.44f),Color.White*.95f);
            TideFX.Stamp(Sigil.Crest,point,new Vector2(88,36),.17f,paper,strength,f*.3f,.11f,true);
            TideFX.Stamp(Sigil.Feather,point-new Vector2(0,44),new Vector2(29,51),.72f,paper,strength,-f*.45f,.08f);
        }
        if(Step is not (4 or 8))return;
        int age=Elapsed+(Step==4?38:35);
        if((uint)age>=31)return;
        float u0=age/31f,x=EaseOutExpo((age+1)/21f);
        var pressAt=(Step==4?At((bird?-1.1f:1.1f)*Direction):At((bird?-.76f:.76f)*Direction))-camera;
        TideFX.Stamp(Sigil.SmokePuff,pressAt,new Vector2(91,51),.23f,paper,.49f,f*.3f,u0*u0);
        if(age<3){
            TideFX.Flash(pressAt,79,paper,age,.89f);
            TideFX.Spray(0x680000+Session*9+Step,pressAt,new Vector2(0,-2),Sigil.Feather,paper,12,4.9f,29,11,.12f);
        }
        TideFX.Stamp(Sigil.TornRing,pressAt,new Vector2(141,68)*x,-.1f+u0*.57f,paper,.56f,f*.6f,u0*u0,true);
        if(age>2)TideFX.Stamp(Sigil.Petal,pressAt-new Vector2(0,x*24),new Vector2(97,87)*x,u0*1.49f,paper,.73f,-f*.74f,u0*u0);
        if(Step==4)StampObject(b,"FlyingLetter",Vector2.Lerp(pressAt,anchor-new Vector2(0,106),EaseInOutQuint(u0)),new Vector2(64,82),
              new Vector2(.78f-.39f*x,.78f-.44f*Sin(PI*u0)),Color.White,.23f*x);
    }
}
