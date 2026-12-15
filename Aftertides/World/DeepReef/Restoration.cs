using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.Atlas;

namespace Aftertides;

// A wall fragment is its original unsafe material. There is no new paid
// currency, proprietary repair tool, work order or change to the save format.
// Both the hand placement and removal go through vanilla wall manipulation.
public abstract class NaturalPanel : ModItem
{
    public abstract int Shelf { get; }
    public override string Texture => "Aftertides/Assets/DeepReef/Panel"+Shelf;
    public override void SetStaticDefaults()=>Item.ResearchUnlockCount=400;
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableWall(DeepReef.Veil(Shelf));
        Item.width=18;Item.height=18;Item.value=0;
    }
    public override void AddRecipes()
    {
        int block=Shelf switch {
            0=>ModContent.ItemType<RootReefBlock>(),
            1=>ModContent.ItemType<BreathstoneBlock>(),
            _=>ModContent.ItemType<WhaleBoneBlock>()
        };
        CreateRecipe(4).AddIngredient(block).AddTile(TileID.WorkBenches).Register();
    }
}
public sealed class RootVeilPanel : NaturalPanel { public override int Shelf=>0; }
public sealed class LagoonVeilPanel : NaturalPanel { public override int Shelf=>1; }
public sealed class OssuaryVeilPanel : NaturalPanel { public override int Shelf=>2; }

public sealed partial class DeepReef
{
    internal static int Panel(int band) => band switch {
        0=>ModContent.ItemType<RootVeilPanel>(),
        1=>ModContent.ItemType<LagoonVeilPanel>(),
        _=>ModContent.ItemType<OssuaryVeilPanel>()
    };

    enum Defect : byte { Intact, Veil, Bed, Blocked, Dry, Flooded }
    readonly record struct Repair(Point Tile,int Zone,Defect Need);

    static Repair Keystone(Point foot,int zone)
    {
        if(!Open(foot.X,foot.Y))return new(foot,zone,Defect.Blocked);
        if(WallBand(foot.X,foot.Y)!=zone)return new(foot,zone,Defect.Veil);
        Point bed=new(foot.X,foot.Y+1);
        if(StoneBand(Main.tile[bed.X,bed.Y])!=zone)return new(bed,zone,Defect.Bed);
        return default;
    }

    // Used by both the input check and the player-facing repair hint.
    // A hidden patch of missing wall may be well above the pearl. Name
    // exactly the first bad tile, then inspect again after each real repair.
    static Repair InspectSpring()
    {
        Point eye=Vent,lip=new(eye.X,Source.Y);
        if(!Open(lip.X,lip.Y-1))return new(new Point(lip.X,lip.Y-1),1,Defect.Blocked);
        for(int y=lip.Y;y<=eye.Y+3;y++)
        {
            Point at=new(lip.X,y);
            if(!Open(at.X,y))return new(at,1,Defect.Blocked);
            if(WallBand(at.X,y)!=1)return new(at,1,Defect.Veil);
            var cell=Main.tile[at.X,y];
            if(y==lip.Y)
            {
                if(cell.LiquidAmount>=64)return new(at,1,Defect.Flooded);
            }
            else if(cell.LiquidType!=LiquidID.Water || cell.LiquidAmount<110)
                return new(at,1,Defect.Dry);
        }
        Point bed=new(eye.X,lip.Y+14);
        if(StoneBand(Main.tile[bed.X,bed.Y])!=1)return new(bed,1,Defect.Bed);
        return default;
    }

    internal static bool HasPod(Point foot)
    {
        if(!Survives(foot,0))return false;
        var tip=(World(foot)-new Vector2(0,66)).ToTileCoordinates();
        return Open(tip.X,tip.Y) && WallBand(tip.X,tip.Y)==0;
    }

    static Repair Scar(Player p)
    {
        if(!Present)return default;
        if(Close(p,Mouth,11,9))
        {
            var baseStone=Keystone(Mouth,0);
            if(baseStone.Need!=Defect.Intact)return baseStone;
            if(!HasPod(Mouth))
            {
                var tip=(World(Mouth)-new Vector2(0,66)).ToTileCoordinates();
                return new(tip,0,Open(tip.X,tip.Y)?Defect.Veil:Defect.Blocked);
            }
        }
        if(Close(p,Vent,17,15))return InspectSpring();
        for(int n=0;n<3;n++)
        {
            Point rib=Rib(n);
            if(Close(p,rib,12,9))return Keystone(rib,2);
        }
        return default;
    }

    // Once the text has faded, only the matching implement keeps the mark.
    // Swapping to a weapon, a fishing rod or an unrelated building block
    // leaves the player's view clear.
    static bool RepairReady(Cue cue, Item item)
    {
        if(cue.MendAt==default || item==null || item.IsAir)return false;
        int zone=(cue.Code-30)/8;
        if((uint)zone>=3)return false;
        return (Defect)((cue.Code-30)%8) switch {
            Defect.Veil => item.createWall==Veil(zone) || item.hammer>0,
            Defect.Bed => item.createTile==Stone(zone) || item.pick>0,
            Defect.Blocked => item.pick>0,
            Defect.Dry => item.type is ItemID.WaterBucket or ItemID.BottomlessBucket,
            Defect.Flooded => item.type is ItemID.EmptyBucket or ItemID.SuperAbsorbantSponge,
            _ => false
        };
    }

    static Cue Mend(Repair issue)
    {
        string what=issue.Need switch {
            Defect.Veil when issue.Zone==0=>L("缺风根岩幕 · 工作台用风根礁制墙","Windroot Veil: cut Windroot Reef at a bench"),
            Defect.Veil when issue.Zone==1=>L("缺吐息海壁 · 工作台用息孔石制墙","Breathing Sea Wall: cut Breathstone at a bench"),
            Defect.Veil=>L("缺鲸眠岩壁 · 工作台用鸣骨岩制墙","Whalefall Wall: cut Singing Bone at a bench"),
            Defect.Bed when issue.Zone==0=>L("风种少了床岩 · 补一块风根礁","Plant one Windroot Reef under the seed"),
            Defect.Bed when issue.Zone==1=>L("蚌床破了 · 用息孔石补上","Seal the shell bed with Breathstone"),
            Defect.Bed=>L("蓝钟少了座岩 · 补一块鸣骨岩","Set Singing Bone beneath the chimes"),
            Defect.Dry=>L("泉水断了 · 封住缺口，再补清水","Seal the leaks, then refill with fresh water"),
            Defect.Flooded=>L("水淹没了气腔 · 舀走多余的水","Scoop water out until the air pocket returns"),
            _=>L("这里被挡住了 · 给它留一格空隙","Unblock this spot and leave the space open")
        };
        return new("MendMark",what,Reed,30+8*issue.Zone+(int)issue.Need){MendAt=issue.Tile};
    }
}
