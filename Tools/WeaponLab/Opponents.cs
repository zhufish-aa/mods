using System;
using System.Linq;
using System.Reflection;
using Aftertides;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace WeaponLab;

public sealed partial class Room
{
    // The side boss needs its full official segmented body before its first AI tick.
    // Bind the existing internal routines only in the isolated test mod.
    const BindingFlags Internal=BindingFlags.NonPublic|BindingFlags.Instance;
    static readonly Func<Whalebinder,Vector2,int,bool> Rig=typeof(Whalebinder)
        .GetMethod("Rig",Internal).CreateDelegate<Func<Whalebinder,Vector2,int,bool>>();
    static readonly Action<Whalebinder,bool> Unrig=typeof(Whalebinder)
        .GetMethod("Unrig",Internal).CreateDelegate<Action<Whalebinder,bool>>();

    NPC[] opponents=Array.Empty<NPC>();
    bool showingBosses,endRequested;
    ModNPC encounter;
    NPC requested;
    Vector2? savedBuoy;
    int serial;
    bool Fighting=>encounter!=null && encounter.NPC.active && encounter.NPC.ModNPC==encounter;

    void SetupOpponents()
    {
        opponents=ContentSamples.NpcsByNetId.Values
            .Where(n=>n.ModNPC is TideLord or Whalebinder)
            .OrderBy(n=>n.ModNPC is TideLord boss?boss.Index:int.MaxValue).ToArray();
    }
    void ResetMatch()
    {
        opponents=Array.Empty<NPC>();
        showingBosses=endRequested=false;
        requested=null;encounter=null;savedBuoy=null;
    }
    void BossPanel()
    {
        Focus(false);
        status="";
        showingBosses=!showingBosses;
    }

    void UpdateMatch(Player p)
    {
        if(endRequested && Fighting){
            if(encounter is Whalebinder whale)Unrig(whale,true);
            else{
                int id=encounter.NPC.whoAmI;
                foreach(var shot in Main.ActiveProjectiles)
                    if(shot.ModProjectile is Echo or CantataNote or LowCall && (int)shot.ai[0]==id)
                        shot.active=false;
                encounter.NPC.active=false;
            }
            status="本次对战已结束";
        }
        endRequested=false;
        if(encounter!=null && !Fighting){
            encounter=null;
            if(savedBuoy is Vector2 pos && !TargetOn)Place(pos);
            savedBuoy=null;
        }
        if(requested==null)return;
        var choice=requested;
        requested=null;
        if(!p.active || p.dead || p.ghost || Main.netMode!=NetmodeID.SinglePlayer)return;
        foreach(var npc in Main.ActiveNPCs)
            if(npc.boss || npc.ModNPC is TideLord or Whalebinder){
                status="已有 Boss 在场，请先结束当前对战";
                return;
            }
        bool segmented=choice.ModNPC is Whalebinder;
        bool early=choice.ModNPC is TideLord {Index:<5};
        int side=p.direction;
        if(segmented)side=p.Center.X<2560?1:p.Center.X>Main.maxTilesX*16-2560?-1:side;
        var at=p.Center+new Vector2(side*(segmented?869:early?280:425),segmented?-208:early?-165:-235);
        at=Vector2.Clamp(at,new Vector2(320,segmented?420:320),
            new Vector2((Main.maxTilesX-20)*16,(Main.maxTilesY-30)*16));
        if(++serial>4000000)serial=1;
        int slot=NPC.NewNPC(p.GetSource_Misc("WeaponLab"),(int)at.X,(int)at.Y,choice.type,
            1,0,0,segmented?serial:0,0,p.whoAmI);
        if((uint)slot>=Main.maxNPCs || !Main.npc[slot].active || Main.npc[slot].type!=choice.type){
            status="NPC 数量已达上限，召唤失败";return;
        }
        var boss=Main.npc[slot].ModNPC;
        if(boss is Whalebinder head && !Rig(head,at,side)){
            Unrig(head,true);
            status="空间不足，无法生成完整支线 Boss";return;
        }
        encounter=boss;
        if(TargetOn){savedBuoy=target.Center;target.active=false;}
        equippedNotice=$"开始对战   ·   {choice.TypeName}   ·   F8 可结束";
        noticeTicks=140;
        Mod.Logger.Info($"Lab summon {boss.Name} slot={slot}");
        Close();
    }

    void DrawOpponents(bool click)
    {
        var held=Main.LocalPlayer.HeldItem;
        var weapon=all.Find(e=>e.Item.type==held.type);
        Text("选择首领",26,84,.96f,Gold);
        Text(weapon==null?"可先返回武器页选择武器":$"当前武器   {held.Name}",166,86,.82f,Mist,0,400);
        Text("点击召唤    ·    无需前置进度    ·    开战自动收靶",974,86,.78f,Mint,1,400);
        for(int i=0;i<opponents.Length;i++){
            var npc=opponents[i];
            int x=26+i%3*319,y=125+i/3*60;
            bool over=Hover(x,y,310,54);
            bool live=Fighting && encounter.Type==npc.type;
            var accent=live?Gold:over?Mint:Edge;
            Fill(x,y,310,54,accent);
            Fill(x+1,y+1,308,52,live?new Color(63,53,38):over?new Color(31,68,81):Tile);
            int face=npc.GetBossHeadTextureIndex();
            if(face>=0 && face<TextureAssets.NpcHeadBoss.Length){
                var icon=TextureAssets.NpcHeadBoss[face].Value;
                B.Draw(icon,Point(x+28,y+27),null,Color.White,0,icon.Size()*.5f,
                    39*scale/Math.Max(icon.Width,icon.Height),SpriteEffects.None,0);
            }
            Text(npc.TypeName,x+56,y+5,.9f,live?Gold:Paper,0,247);
            string tag=npc.ModNPC is TideLord lord?$"#{lord.Index+1:D2}":"支线";
            Text(live?"对战中":$"{tag}    {npc.lifeMax:N0} 生命",x+56,y+29,.69f,live?Gold:Mist);
            if(click && over)requested=npc;
        }
        Fill(26,557,948,1,Edge);
        if(Button(26,573,145,"返回武器") && click)BossPanel();
        if(Fighting && Button(187,573,174,"结束当前对战",true) && click)endRequested=true;
        Text(status!=""?status:Fighting?"结束测试不触发击杀和掉落":"实战击败会记录在试验场存档",
            974,580,.82f,status!=""?Gold:Mist,1,570);
    }
}
