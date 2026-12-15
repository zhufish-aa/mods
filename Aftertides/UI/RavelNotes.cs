using Terraria;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
namespace Aftertides;
public sealed partial class TideHud
{
    static bool readingWhale;
    static void WhalePage(bool click)
    {
        bool back=Over(31,210,102,38);
        Button(31,210,102,38,Mist,S("< 手记","< NOTES"),true,back,.74f);
        if(back&&click){readingWhale=false;TickPage();return;}
        Txt(S("绾潮   /   解结之歌","Ravel   /   The untying"),147,216,.90f,Sea,0,225);
        bool complete=WhalebinderWorld.Downed;
        Txt(complete?S("已解结","Unbound"):S("支线","Optional"),477,219,.74f,complete?Bone:Mist,1,95);
        Rule(491,217,336,true);
        int whistle=ModContent.ItemType<WhalebinderCall>();
        int scale=ModContent.ItemType<WhalebinderScale>();
        int ink=ModContent.ItemType<OctaveInk>();
        int crystal=ModContent.ItemType<HarmonicShard>();
        var p=Main.LocalPlayer;
        bool call=Over(31,256,446,82);
        Leaf(31,256,446,82,Sea,call);
        PatternIcon(whistle,62,297,46);
        Txt(Lang.GetItemNameValue(whistle),94,261,.87f,White,0,218);
        Txt(p.HasItem(whistle)?S("已携带","In pack"):S("可重复使用","Reusable"),468,263,.72f,Bone,1,138);
        Txt(Lang.GetItemNameValue(ink)+" ×6  ·  "+Lang.GetItemNameValue(crystal)+" ×3",94,289,.69f,Sea,0,365);
        Txt(S("秘银或山铜砧","Mythril / Orichalcum Anvil")+(DeepReef.Present?"":S("  ·  或用飞翔之魂 ×3 替代共鸣片","  ·  Shards or 3 Souls of Flight")),94,312,.66f,Mist,0,365);
        if(call)Tooltip(S("月亮领主与沉管乐团已退场，吹响绳哨。\n支线胜负不锁主航线，远离其他潮主再启航。","Use the whistle after the Moon Lord and the Orchestra.\nLeave other encounters first. This branch is optional."));
        Txt(S("追着蛇头读弯道，鳞片张开时切断它的回身。","Watch the head turn. Strike the lifted scale to open a route."),32,345,.74f,White,0,443);
        Txt(S("同一座砧  ·  主手 8 鳞，冠、甲、靴、饰各 2 鳞。","Same anvil: weapon costs 8 scales, each other piece 2."),32,373,.72f,Mist,0,443);
        for(int j=0;j<4;j++){
            int x=31+j*113;bool hot=Over(x,407,106,36);
            if(hot&&click){school=j;choseSchool=true;TickPage();}
            TabFace(x,407,106,36,j==school,hot);
            Txt(Soundings.School(j),x+53,414,.74f,j==school?Bone:hot?White:Mist,.5f,99);
        }
        for(int j=0;j<5;j++){
            int type=j==0?RavelDress.Instrument(school):j==4?RavelDress.Charm(school):RavelDress.Piece(school,j-1);
            int x=31+90*j;bool hot=Over(x,451,85,66);
            bool own=Owned(p,type);
            Leaf(x,451,85,66,own?Sea:Mist,hot);
            PatternIcon(type,x+42,474,38);
            Txt(own?S("已备","Owned"):"×"+(j==0?8:2),x+42,493,.70f,own?Sea:Bone,.5f,79);
            if(hot)Tooltip(Lang.GetItemNameValue(type)+"\n"+Lang.GetItemNameValue(scale)+" ×"+(j==0?8:2)+"\n"+RavelDress.Label(school));
        }
        Txt(S("套装：","Set: ")+RavelDress.Label(school),32,529,.71f,Bone,0,445);
    }
}
