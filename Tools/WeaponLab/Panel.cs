using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.UI;

namespace WeaponLab;

public sealed partial class Room
{
    static readonly Color Mint=new(113,236,207), Gold=new(255,215,146), Mist=new(165,191,212),
        Paper=new(236,246,255), Edge=new(56,82,109), Tile=new(24,42,64), Sea=new(15,29,47);
    static readonly Color[] Colors={Mint,new(255,158,128),new(143,222,166),new(143,185,255),new(214,166,255)};
    static readonly string[] Titles={"全部","近战","远程","魔法","召唤"};
    const int W=1000,H=640;
    float scale;
    int x0,y0;
    bool held,editing;
    KeyboardState last;
    static SpriteBatch B=>Main.spriteBatch;
    Vector2 Point(float x,float y)=>new(x0+x*scale,y0+y*scale);
    Rectangle Box(int x,int y,int w,int h)=>new(x0+(int)(x*scale),y0+(int)(y*scale),Math.Max(1,(int)(w*scale)),Math.Max(1,(int)(h*scale)));
    void Fill(int x,int y,int w,int h,Color c)=>B.Draw(TextureAssets.MagicPixel.Value,Box(x,y,w,h),c);
    void Text(string value,int x,int y,float size,Color c,float align=0,int width=1000)
    {
        float fit=Math.Min(size,width/Math.Max(1,FontAssets.MouseText.Value.MeasureString(value).X));
        Utils.DrawBorderString(B,value,Point(x,y),c,fit*scale,align,0);
    }
    bool Hover(int x,int y,int w,int h)=>Box(x,y,w,h).Contains(Main.mouseX,Main.mouseY);
    bool Button(int x,int y,int w,string text,bool selected=false)
    {
        bool over=Hover(x,y,w,36);
        Fill(x,y,w,36,selected?Mint:over?Mist:Edge);
        Fill(x+1,y+1,w-2,34,selected?new Color(25,77,83):over?new Color(40,67,92):Tile);
        Text(text,x+w/2,y+7,.86f,selected?Mint:Paper,.5f,w-8);
        return over;
    }
    void Focus(bool focus)
    {
        if(editing==focus)return;
        editing=focus;
        Main.blockInput=focus;
        if(focus)Main.clrInput();
    }
    void Flip(int direction)
    {
        page=(page+direction+Pages)%Pages;
        Focus(false);
    }
    void ToggleInvincibility()
    {
        Invincible=!Invincible;
        equippedNotice=Invincible?"无敌已开启":"无敌已关闭，恢复正常受伤";
        noticeTicks=100;
    }
    public override void UpdateUI(GameTime gameTime)
    {
        if(Active!=this || Main.gameMenu)return;
        var p=Main.LocalPlayer;
        if(releasing && !Main.mouseLeft && !Main.mouseRight)releasing=false;
        var keys=Main.keyState;
        bool Press(Keys k)=>keys.IsKeyDown(k) && last.IsKeyUp(k);
        bool toggle=Press(Keys.F6),move=Press(Keys.F7),exit=Press(Keys.Escape),bosses=Press(Keys.F8);
        bool prev=Press(Keys.PageUp),next=Press(Keys.PageDown),enter=Press(Keys.Enter),god=Press(Keys.G);
        last=keys;
        if(!p.active || p.dead || Main.mapFullscreen || Main.drawingPlayerChat || Main.editSign || Main.editChest) {
            if(Open)Close();
            return;
        }
        if(god && !editing && !Main.blockInput && !PlayerInput.WritingText)ToggleInvincibility();
        if((toggle || bosses) && (Open || (Main.mouseItem.IsAir && !Main.blockInput))){
            if(Open && showingBosses==bosses)Close();
            else{if(!Open)Show();if(bosses!=showingBosses)BossPanel();}
            return;
        }
        if(!Open){
            if(move && !Main.blockInput && !p.mouseInterface)Place(Main.MouseWorld);
            return;
        }
        p.mouseInterface=true;
        PlayerInput.LockVanillaMouseScroll("WeaponLab/Picker");
        int wheel=PlayerInput.ScrollWheelDeltaForUI;
        if(wheel!=0)Flip(-Math.Sign(wheel));
        if(exit || Main.mouseRight){
            Main.playerInventory=false;
            Close();return;
        }
        if(editing){
            PlayerInput.WritingText=true;
            Main.instance.HandleIME();
            string value=Main.GetInputText(query);
            if(value.Length>32)value=value[..32];
            if(value!=query){query=value;Refresh();}
            if(enter || Main.inputTextEnter){
                Focus(false);
                if(matches.Count==1)Equip(matches[0]);
            }
        }
        if(prev)Flip(-1);
        if(next)Flip(1);
    }
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if(Active!=this)return;
        int i=layers.FindIndex(x=>x.Name=="Vanilla: Mouse Text");
        layers.Insert(i<0?layers.Count:i,new LegacyGameInterfaceLayer("WeaponLab: Arsenal",Draw,InterfaceScaleType.UI));
    }
    bool Draw()
    {
        if(Active!=this || Main.gameMenu || Main.mapFullscreen)return true;
        int sw=Main.screenWidth,sh=Main.screenHeight;
        if(!Open){
            if(!Main.playerInventory && !Main.drawingPlayerChat && !Main.LocalPlayer.dead){
                int bottom=sh-(Fighting?98:38);
                if(noticeTicks>0)Utils.DrawBorderString(B,equippedNotice,new(18,bottom-28),Gold,.85f);
                Utils.DrawBorderString(B,Invincible?"G  无敌开":"G  无敌关",new(18,bottom),Invincible?Mint:Colors[1],.8f);
                Utils.DrawBorderString(B,"F6  武器与配装     F7  移动靶     F8  Boss",new(112,bottom),Mint,.8f);
            }
            return true;
        }
        scale=Math.Min(1.12f,Math.Min((sw-24f)/W,(sh-28f)/H));
        x0=(int)((sw-W*scale)/2);y0=(int)((sh-H*scale)/2);
        bool click=Main.mouseLeft && !held;
        held=Main.mouseLeft;
        if(click && !Hover(576,78,398,36))Focus(false);
        B.Draw(TextureAssets.MagicPixel.Value,new Rectangle(0,0,sw,sh),Color.Black*.46f);
        Fill(5,7,W,H,Color.Black*.42f);
        Fill(0,0,W,H,Edge);
        Fill(2,2,W-4,H-4,Sea);
        Fill(2,2,W-4,3,Mint);
        Text("武器试验场",26,20,1.18f,Paper);
        bool fit=Button(200,18,108,"一键配装") && click;
        if(Button(316,18,126,showingBosses?"武器列表  F6":"召唤 Boss  F8",showingBosses) && click)BossPanel();
        if(Button(450,18,104,Invincible?"G  无敌开":"G  无敌关",Invincible) && click)ToggleInvincibility();
        if(Button(562,18,145,Supplies?"无限魔力和弹药":"正常消耗",Supplies) && click)Supplies=!Supplies;
        if(Button(715,18,130,TargetOn?"移除试验靶":"放置试验靶") && click)ToggleTarget();
        bool close=Button(855,18,119,showingBosses?"关闭  F8":"关闭  F6") && click;
        Fill(26,65,948,1,Edge);
        if(showingBosses){
            DrawOpponents(click);
            if(close)Close();
            else if(fit)FitHeld();
            return true;
        }
        for(int i=0;i<Titles.Length;i++){
            if(Button(26+i*106,78,98,Titles[i],filter==i) && click){
                filter=i;Refresh();status="";
            }
        }
        Fill(576,78,398,36,editing?Mint:Edge);
        Fill(577,79,396,34,new(9,21,36));
        if(Hover(576,78,356,36) && click){Focus(true);status="";}
        bool placeholder=query.Length==0&&!editing;
        Text(placeholder?"搜索名称、英文代号或编号":query+(editing?"|":""),588,85,.86f,placeholder?Mist:Paper,0,332);
        if(query.Length>0 && Button(932,78,42,"×") && click){query="";Refresh();Focus(false);}
        int start=page*PerPage;
        Entry selected=null;
        for(int i=0;i<PerPage && start+i<matches.Count;i++){
            var e=matches[start+i];
            int x=26+i%4*239,y=130+i/4*70;
            bool over=Hover(x,y,231,63);
            var c=Colors[e.Class];
            bool equipped=Main.LocalPlayer.HeldItem.type==e.Item.type;
            Fill(x,y,231,63,over?c:equipped?Gold:Edge);
            Fill(x+1,y+1,229,61,over?new(39,65,89):equipped?new(53,57,61):Tile);
            Fill(x+1,y+1,3,61,c);
            Main.instance.LoadItem(e.Item.type);
            var tex=TextureAssets.Item[e.Item.type].Value;
            var frame=Main.itemAnimations[e.Item.type]?.GetFrame(tex)??tex.Bounds;
            B.Draw(tex,Point(x+33,y+31),frame,Color.White,0,new Vector2(frame.Width,frame.Height)*.5f,
                44*scale/Math.Max(frame.Width,frame.Height),SpriteEffects.None,0);
            Text(e.Item.Name,x+63,y+7,.92f,equipped?Gold:Paper,0,159);
            string kind=e.Class==0?"其他":Titles[e.Class];
            Text($"#{e.Number:D2}   {kind}   {e.Item.damage} 伤害",x+63,y+34,.73f,c,0,159);
            if(over && click)selected=e;
        }
        if(matches.Count==0)Text("没有匹配的武器，试试清空搜索或切换分类",W/2,316,.95f,Mist,.5f);
        Fill(26,557,948,1,Edge);
        if(Button(26,573,103,"上一页") && click)Flip(-1);
        Text($"{page+1} / {Pages}",185,580,.9f,Paper,.5f);
        if(Button(241,573,103,"下一页") && click)Flip(1);
        Text($"共 {matches.Count} 把",365,581,.82f,Mist);
        Text(status.Length>0?status:"点击装备武器    ·    Shift + 点击整套配装    ·    滚轮翻页",
             974,579,.84f,status.Length>0?Gold:Mint,1,500);
        if(close)Close();
        else if(fit)FitHeld();
        else if(selected!=null)Equip(selected,Main.keyState.IsKeyDown(Keys.LeftShift)||Main.keyState.IsKeyDown(Keys.RightShift));
        return true;
    }
}
