using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.ID;
using static Aftertides.Atlas;
namespace Aftertides;

public sealed partial class ShoreHand
{
    internal int EchoTime, EchoCount, EchoRange, EchoSource=-1;
    internal int LastLetter=-1;
    internal bool Half;
    internal int SelectedLetter=>ShoreBook.Signed(LastLetter)?LastLetter:ShoreBook.NextLetter(-1,true);
    internal int NextSource{
        get{
            if(Worn!=19||SelectedLetter<0)return Worn;
            int pair=ShoreWalk.LetterCode(SelectedLetter);
            int first=pair&-pair;
            // Each landscape is associated with one region. Use its real
            // growth radius, not the chapter of the terminal page.
            return (Half?pair^first:first) switch {1=>6,2=>3,4=>1,_=>0};
        }
    }
    internal Vector2 EchoCenter;
    internal readonly record struct EchoSpot(Vector2 At, string What, Color Tint);
    EchoSpot[] spots;
    internal EchoSpot Reading(int n)=>spots[n];

    // This is an occasional observation in the player's own streamed section.
    // It never supplies a tile coordinate to the host, changes map lighting,
    // reveals chest contents or supports looking up someone else's inventory.
    internal void Sound()
    {
        if(Main.dedServ||!Sweep(ShoreBook.Shift))return;
        Soundboard.Chime(Player.Center,EchoCount==0?1:4);
    }
    bool Sweep(bool change)
    {
        if(Page>=0||EchoTime>236||!ShoreBook.Done(Worn))return false;
        if(Worn==19&&ShoreBook.Letters>0){
            int pick=SelectedLetter;
            if(change){pick=ShoreBook.NextLetter(pick,true);Half=false;}
            LastLetter=pick;
        }
        EchoSource=NextSource;
        if(Worn==19)Half=!Half;
        Flash=0;EchoTime=290;
        EchoCount=0;
        spots??=new EchoSpot[4];
        EchoCenter=Player.Center;
        EchoRange=ShoreBook.Radius(EchoSource);
        int school=Landfall.Region(EchoSource);
        int reach=EchoRange*16;
        var gold=new Color(255,215,136);
        var blue=new Color(135,229,251);
        var green=new Color(140,245,178);
        var rose=new Color(255,164,153);
        void Sample(Vector2 point,string text,Color tint){
            float d=Vector2.DistanceSquared(EchoCenter,point);
            if(d>reach*reach)return;
            int join=-1;
            for(int j=0;j<EchoCount;j++){
                if(Vector2.DistanceSquared(spots[j].At,point)>72*72)continue;
                if(d>=Vector2.DistanceSquared(EchoCenter,spots[j].At))return;
                join=j;break;
            }
            int idx=join>=0?join:EchoCount;
            if(idx==spots.Length){
                idx--;
                if(d>=Vector2.DistanceSquared(EchoCenter,spots[idx].At))return;
            }
            if(idx==EchoCount)EchoCount++;
            while(idx>0 && Vector2.DistanceSquared(EchoCenter,spots[idx-1].At)>d){
                spots[idx]=spots[idx-1];idx--;
            }
            spots[idx]=new(point,text,tint);
        }
        if(school==1){
            foreach(var n in Main.ActiveNPCs)
                if(n.life>0 && (n.townNPC || n.type is NPCID.BoundGoblin or NPCID.BoundMechanic or NPCID.BoundWizard
                    or NPCID.WebbedStylist or NPCID.SleepingAngler or NPCID.BartenderUnconscious))
                    Sample(n.Center,n.FullName,gold);
        }else{
            int px=(int)(EchoCenter.X/16),py=(int)(EchoCenter.Y/16);
            for(int x=px-EchoRange;x<=px+EchoRange;x++)
            for(int y=py-EchoRange;y<=py+EchoRange;y++){
                if(!WorldGen.InWorld(x,y,4))continue;
                Tile t=Main.tile[x,y];var at=new Vector2(16*x+8,16*y+8);
                if(school==2) {
                    if(t.LiquidAmount<65||Main.tile[x,y-1].LiquidAmount>=65||WorldGen.SolidTile(x,y-1))continue;
                    switch(t.LiquidType){
                        case LiquidID.Lava:Sample(at,L("熔岩","Lava"),rose);break;
                        case LiquidID.Honey:Sample(at,L("蜂蜜","Honey"),gold);break;
                        case LiquidID.Shimmer:Sample(at,L("微光","Shimmer"),new Color(203,179,255));break;
                        default:Sample(at,L("清水","Water"),blue);break;
                    }
                    continue;
                }
                if(!t.HasUnactuatedTile||t.IsTileInvisible)continue;
                int k=t.TileType;
                if(school==0 && TileID.Sets.Ore[k]){
                    int kind=-1;
                    for(int chapter=0;chapter<4;chapter++)if(k==Seam(chapter)){kind=chapter;break;}
                    Sample(at,kind<0?L("矿脉","Ore"):Lang.GetItemNameValue(Material(kind)),kind<0?gold:Data[kind*5].Pearl);
                }else if(school==3 && ShoreGround.Herbs(k)){
                    string name=k switch{
                        TileID.BloomingHerbs=>L("开花草药","Blooming herb"),
                        TileID.MatureHerbs=>L("成熟草药","Mature herb"),
                        TileID.DyePlants=>L("染料植物","Dye plant"),
                        _=>L("幼株","Seedling")
                    };
                    Sample(at,name,k==TileID.BloomingHerbs?gold:green);
                }
            }
        }
        return true;
    }
}
