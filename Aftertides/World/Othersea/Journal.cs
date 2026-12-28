using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using static Aftertides.Atlas;
using static Aftertides.Othersea;
using Plate = Aftertides.TideHud.Plate;

namespace Aftertides;

internal static partial class OtherseaUI
{
    // Keep hit testing, artwork and type in the same logical coordinates.
    readonly struct Page
    {
        readonly SpriteBatch batch;
        readonly Vector2 origin;
        public readonly float Scale;
        public Vector2 At(float x,float y)=>origin+new Vector2(x,y)*Scale;
        public Rectangle Rect(int x,int y,int width,int height){
            var a=At(x,y);var b=At(x+width,y+height);
            return new((int)a.X,(int)a.Y,(int)b.X-(int)a.X,(int)b.Y-(int)a.Y);
        }
        public bool Over(int x,int y,int width,int height)=>Rect(x,y,width,height).Contains(Main.mouseX,Main.mouseY);
        public void Tile(Plate kind,int x,int y,int width,int height,float alpha=1)
            =>TideHud.Surface(batch,Rect(x,y,width,height),Scale,kind,Color.White*alpha);
        public void Label(string text,float x,float y,Color color,float size,float width,float align=0){
            var v=At(x,y);
            Text(batch,text,v.X,v.Y,size*Scale,color,width*Scale,align);
        }
        public void Icon(string name,float x,float y,float size){
            var tex=Ink.Art(name);
            batch.Draw(tex,At(x,y),null,Color.White,0,tex.Size()*.5f,size*Scale/Math.Max(tex.Width,tex.Height),SpriteEffects.None,0);
        }
        public Page(SpriteBatch b,float w,float h){
            batch=b;
            Scale=TideHud.PageScale(w,h);
            origin=new((int)((w-TideHud.PageWidth*Scale)/2),(int)((h-TideHud.PageHeight*Scale)/2));
            TideHud.Binding(b,Rect(0,0,TideHud.PageWidth,TideHud.PageHeight),Scale);
            Main.LocalPlayer.mouseInterface=true;
        }
        public bool Header(string name,string icon,bool back=false){
            Icon(icon,50,39,36);
            Label(name,80,40,Gold,1.16f,202);
            if(Button(675,20,148,39,back?L("返回","Back"):GuideTitle)){
                field=!back;
                SoundEngine.PlaySound(SoundID.MenuTick);
                return true;
            }
            bool close=Over(834,16,48,46);
            batch.Draw(TideHud.Station,At(858,39),new Rectangle(close?146:104,260,34,34),Color.White,0,new Vector2(17),Scale,SpriteEffects.None,0);
            if(close&&Pressed){Toggle();return true;}
            return false;
        }
        public bool Button(int x,int y,int width,int height,string caption,bool primary=false,string icon=null,bool enabled=true){
            bool hot=enabled&&Over(x,y,width,height);
            Tile(!enabled?Plate.Locked:hot?Plate.Hover:primary?Plate.Chosen:Plate.Key,x,y,width,height);
            int inset=icon==null?0:33;
            if(icon!=null){
                float textWidth=Math.Min(width-18-inset,Terraria.GameContent.FontAssets.MouseText.Value.MeasureString(caption).X*.86f);
                Icon(icon,x+(width-textWidth-10)/2-13,y+height/2,26);
            }
            Label(caption,x+(width+inset)/2,y+height/2+1,!enabled?Sea:hot?Color.White:primary?Gold:Foam,.86f,width-18-inset,.5f);
            return hot&&Pressed;
        }
    }

    static bool Pressed=>Main.mouseLeft&&Main.mouseLeftRelease;
    static string SwitchLabel(Player p)=>Shining(p)?L("收灯","Lower"):L("举灯","Raise");
    static bool Leave(Page page,Player p){
        if(page.Button(461,511,190,44,SwitchLabel(p),false,"Othersea/Lamp",HasLamp(p))){
            Request(ReachOrder.Shade);Toggle();return true;
        }
        if(page.Button(665,511,212,44,L("返航","Return home"),false,"Othersea/Pennon")){
            Toggle();Cross(p);return true;
        }
        return false;
    }

    static void Chart(SpriteBatch b,float w,float h){
        var p=Main.LocalPlayer;
        var page=new Page(b,w,h);
        if(page.Header(L("彼岸航海簿","Othersea Logbook"),"Gear/TideAtlas"))return;
        void Stat(string icon,int x,string label,int current,int total){
            page.Icon("Othersea/"+icon,x,39,26);
            page.Label(label,x+20,29,Foam,.68f,83);
            page.Label($"{current} / {total}",x+20,49,Color.White,.82f,83);
        }
        Stat("Lamp",313,L("灯火","Lights"),Count(),Ports.Length);
        Stat("Bottle",430,L("瓶中信","Bottles"),Echoes,Islets.Length);
        Stat("Cache",550,L("密库","Vaults"),Caches,Ports.Length);

        const int x=29,y=76,width=848,height=352;
        Vector2 Project(Vector2 world)=>page.At(x+width*world.X/(Width*16),y+height*world.Y/(Height*16));
        b.Draw(Ink.Art("UI/Othersea"),page.Rect(x,y,width,height),new Color(219,223,242));
        page.Tile(Plate.Rim,x-2,y-2,width+4,height+4);
        void Region(int r,int top,string boon,int cost){
            bool hover=page.Over(34,top-15,98,31);
            page.Label(RegionName(r),44,top,Hue(r),.82f,96);
            if(hover)Main.instance.MouseText($"{boon}   {Math.Min(cost,Count(r))}/{cost}");
        }
        Region(2,98,L("下 + 跳跃平飞","Down + Jump to glide"),2);
        Region(0,184,L("乘风加速","Sailing speed"),3);
        Region(1,285,L("升力提升","Lift"),2);

        float s=page.Scale;
        var eye=Project(p.Center);
        float beat=Glass.Quiet?0:MathF.Sin(Main.GameUpdateCount*.055f);
        var mouse=new Vector2(Main.mouseX,Main.mouseY);
        int hover=-1;
        float best=19*19*s*s;
        for(int i=0;i<Ports.Length;i++){
            float distance=Vector2.DistanceSquared(mouse,Project(Ports[i].At));
            if(distance<best){hover=i;best=distance;}
        }
        if(Pressed&&hover>=0&&chosen!=hover){chosen=hover;SoundEngine.PlaySound(SoundID.MenuTick);}
        if(Route>=0){
            var target=Project(SeekingVault(Route)?Vault(Route):Ports[Route].At);
            var span=target-eye;
            float length=span.Length()/s;
            for(float t=16;t<length-20;t+=12)
                b.Draw(TideHud.Station,eye+span*(t/length),new Rectangle(278,260,12,12),Color.White*.86f,0,new Vector2(6),.65f*s,SpriteEffects.None,0);
        }
        bool docked=false;
        for(int i=0;i<Ports.Length;i++){
            var port=Ports[i];var v=Project(port.At);
            bool lit=IsLit(i),focus=i==chosen||i==hover;
            docked|=Vector2.DistanceSquared(eye,v)<19*19*s*s;
            var color=lit||focus?Gold:Hue(port.Region);
            Ink.Haze(b,v,color,focus?.57f+.07f*beat:lit?.36f:.20f,s*(focus?32:19));
            if(lit||i==End){
                var texture=Ink.Art(Route==i&&SeekingVault(i)?"Othersea/Cache":lit?"Othersea/Lamp":"Othersea/Medal");
                float size=s*(focus?30:25)/texture.Height;
                b.Draw(texture,v,null,Color.White,0,texture.Size()*.5f,size,SpriteEffects.None,0);
            }else{
                var star=new Rectangle(296,260,18,18);
                b.Draw(TideHud.Station,v,star,Color.Lerp(color,Color.White,.45f),0,new Vector2(9),s*(focus?1.54f:1.10f),SpriteEffects.None,0);
            }
            if(focus||Route==i)TideHud.TargetClasp(b,v,s*(focus?44:36),Route==i?Foam:Color.White);
        }
        // At a port, lift the pointer clear of its icon. Away from ports
        // keep the arrowhead at the exact world position, even at the edges.
        bool high=eye.Y<page.At(x,y+44).Y;
        b.Draw(TideHud.Station,eye-new Vector2(0,(high?-1:1)*(docked?22+2*beat:0)*s),new Rectangle(106,360,52,22),
            Color.White,high?-MathHelper.PiOver2:MathHelper.PiOver2,new Vector2(44,11),.50f*s,SpriteEffects.None,0);

        int index=hover>=0?hover:chosen;
        var stop=Ports[index];
        var d=(SeekingVault(index)?Vault(index):stop.At)-p.Center;
        string badge=stop.Kind switch {
            Inquiry.Letter=>"Letter",Inquiry.Chimes=>"Bell",Inquiry.Rescue=>"Echo",
            Inquiry.Siege or Inquiry.Dawn=>"Medal",_=>"Pennon"
        };
        page.Icon("Othersea/"+badge,54,468,38);
        page.Label(stop.Name,90,453,Gold,1.06f,302);
        string state=IsLit(index)?L("已点亮","Lit"):L("未点亮","Unlit");
        if(IsLit(index))state+="    "+Secret(index);
        if(d.LengthSquared()>=64*64)state=DirectionText(d)+"    "+state;
        page.Label(state,872,453,IsLit(index)?Foam:Muted,.83f,465,1);
        page.Label(Instruction(index),90,484,Color.White,.89f,782);
        string track=Route==chosen?L("取消追踪","Untrack"):SeekingVault(chosen)?L("追踪密库","Track vault"):L("追踪","Track");
        if(page.Button(29,511,211,44,track,true,"Othersea/Sextant")){
            Route=Route==chosen?-1:chosen;Toggle();return;
        }
        bool fromGate=IsLit(Nearest(p.Center,100));
        if(!fromGate&&IsLit(chosen)&&page.Over(254,511,193,44))Main.instance.MouseText(L("需从已点亮的门廊出发","Depart from a lit gate"));
        if(page.Button(254,511,193,44,L("传送","Travel"),false,"Othersea/Medal",fromGate&&IsLit(chosen)&&HasLamp(p))){
            Request(ReachOrder.Travel,chosen);Toggle();return;
        }

        Leave(page,p);
    }
}
