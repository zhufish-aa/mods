using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.Atlas;

namespace Aftertides;

// Keep the item's original name, use hint, control rebinding and flavour.
// Register only on the atlas: no general inventory scan or update hook.
public sealed class AtlasMargin : GlobalItem
{
    public override bool AppliesToEntity(Item item,bool lateInstantiation) =>
        item.type>0 && item.type==ModContent.ItemType<TideAtlas>();

    public override void ModifyTooltips(Item item,List<TooltipLine> tooltips)
    {
        if(Main.gameMenu || Main.myPlayer>=Main.maxPlayers || item.ModItem is not TideAtlas ||
            Main.LocalPlayer is not {active:true,dead:false,ghost:false} reader)return;
        if(Othersea.Active)return;
        var (key,caption,detail,color)=DeepReef.Margin(reader);
        if(key=="Busy")return;
        tooltips.Add(new TooltipLine(Mod,"Downsea"+key,caption){OverrideColor=color});
        if(!string.IsNullOrEmpty(detail))
            tooltips.Add(new TooltipLine(Mod,"Downsea"+key+"Detail",detail){OverrideColor=new Color(195,217,224)});
    }
}

public sealed partial class DeepReef
{
    internal static bool HostChart => Main.netMode!=NetmodeID.MultiplayerClient || coastEvidence==Evidence.Reply;

    internal static (string Key,string Caption,string Detail,Color Color) Margin(Player p)
    {
        if(!HostChart || !Present && coastEvidence==Evidence.None)
            return ("Waiting",L("倒海层 · 正在同步世界，暂不标出井口",
                "Downsea · Waiting for the world's survey"),null,Pearl);
        if(coastEvidence==Evidence.Unreadable)
            return ("Unclear",L("倒海层 · 图记未能读出，暂时无法指路",
                "Downsea · The survey could not be read"),null,Reed);
        if(!Present)
            return ("Bed",L("本世界没有倒海航标 · 可自建风根床",
                         "No Downsea marker here. Grow a Windroot bed"),
                L("工作台：64 石块、10 木材、2 橡实，制成后铺 16 × 4",
                  "At a bench: 64 Stone, 10 Wood, 2 Acorns. Lay 16 × 4"),Mint);

        if(Crossing.Running || ShoreBook.Current>=0 || Landfall.Tracked>=0)
            return ("Busy",L("倒海层 · 结束当前追踪或航程后再看航标",
                "Downsea · Finish this outing to see the mark"),null,Pearl);

        // The atlas marks the region. The keeper lamp is earned separately
        // and can point out the actual pod, air pocket or next living rib.
        if(Cap!=Mouth && InCut(p))
            return ("Shaft",L("风根井 · 从琥珀根下方分段开挖",
                              "Windwell · Dig below the amber in stages"),
                L("沿井壁铺回程绳，先在平台落脚","Line the wall with rope. Rest on the ledges"),Reed);
        var cell=p.Center.ToTileCoordinates();
        int zone=SurveyBand(cell.X,cell.Y);
        if(zone==0)
            return ("Roots",L("风根林 · 跳起接风种，落下时再按住跳跃",
                             "Windroots · Leap for a seed. Hold jump again as you fall"),
                L("顺着藤梯下行，找倒悬海的干岸","Follow the vines down to the dry shore"),Reed);
        if(zone==1 && Main.hardMode && !Upwelling)
            return ("Spring",L("倒悬海 · 跳离岸藤，潜到大蚌的珍珠旁",
                              "Inverted Sea · Leave the vine and dive to the pearl"),
                L("珍珠旁松开方向键和跳跃",
                  "At the signal, let go of movement and Jump"),Mint);
        if(zone==1)
            return ("Sea",L("倒悬海 · 蓝花下有空气，沿干岸也能往下走",
                            "Inverted Sea · Breathe under blue bells"),
                Upwelling ? L("按住跳跃，可借亮藤旁的逆流上行","Hold jump by a lit vine to ride the current") :
                L("记住大蚌的位置，进入困难模式再来",
                  "Remember the shell. Return in Hardmode"),Mint);
        if(zone==2)
        {
            if(!Upwelling || !NPC.downedMoonlord)
                return ("Sleep",L("鲸落谷 · 记住鲸首、肋骨和鲸尾",
                                  "Whalefall · Find the skull, ribs and tail"),
                    !Upwelling ? L("困难模式先去倒悬海唤醒涌泉","Wake the spring in the Inverted Sea in Hardmode") :
                    L("击败月亮领主后再来听鲸歌","Return after the Moon Lord falls"),Pearl);
            return Chorus ?
                ("Return",L("鲸歌已通 · 在鲸尾或风根落点站稳按住下键",
                            "Stand at the tail or Windroot landing. Hold down"),
                    L("两端都要安全，才能循歌往返","Both landings must be safe to travel"),Pearl) :
                ("Chimes",L("鲸落谷 · 从鲸首走向鲸尾，在三丛珊瑚旁停步",
                            "Whalefall · From head to tail, pause by three corals"),
                    L("等每一声响起再往前走","Listen for each note before moving on"),Pearl);
        }

        bool surface=Cap!=Mouth;
        string digging=surface ?
            L("先备绳，从琥珀根下分段凿开，留好回路",
              "Bring rope. Dig below the amber roots in stages") :
            L("这里没有地表井盖 · 备绳，分段挖到地下风根林",
              "No surface shaft. Dig in stages with rope");
        if(!Main.mapEnabled)
        {
            int delta=Cap.X-cell.X;
            string direction=delta==0 ? L("同一纵线","same column") :
                delta>0 ? L($"往东 {delta} 格",$"{delta} tiles east") : L($"往西 {-delta} 格",$"{-delta} tiles west");
            string where=surface ? L("地表风根井","Windwell at the surface") : L("地下风根林","Windroots below ground");
            return ("Bearing",where+" · "+direction,digging,Reed);
        }
        return surface ?
            ("Crown",L("倒海层 · 随身带图志，开全屏地图找琥珀风种",
                       "Downsea · Carry this atlas. Find amber on the full map"),digging,Reed) :
            ("Buried",L("倒海层 · 全屏地图上的琥珀风种藏在地下",
                        "Downsea · The amber mark lies underground"),digging,Reed);
    }
}
