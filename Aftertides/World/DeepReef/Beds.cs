using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

public abstract class LivingBank : ModTile
{
    public abstract int Shelf { get; }
    public override string Texture => "Aftertides/Assets/DeepReef/Face" + Shelf;

    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = true;
        Main.tileBlockLight[Type] = true;
        Main.tileLighted[Type] = true;
        Main.tileMergeDirt[Type] = true;
        AddMapEntry(Shelf switch {
            0 => new Color(158,119,77), 1 => new Color(49,154,168), _ => new Color(189,182,172)
        },CreateMapEntryName());
        MineResist = Shelf switch { 0 => .85f, 1 => 1.08f, _ => 1.48f };
        MinPick = 0;
        HitSound = Shelf == 0 ? SoundID.Dig : SoundID.Tink;
        DustType = Shelf switch { 0 => DustID.WoodFurniture, 1 => DustID.Stone, _ => DustID.Bone };
        RegisterItemDrop(Shelf switch {
            0 => ModContent.ItemType<RootReefBlock>(), 1 => ModContent.ItemType<BreathstoneBlock>(),
            _ => ModContent.ItemType<WhaleBoneBlock>()
        });
    }

    static readonly string[] Body = { "DeepReef/Bank0","DeepReef/Bank1","DeepReef/Bank2" };
    static readonly string[] Edge = { "DeepReef/Lip0","DeepReef/Lip1","DeepReef/Lip2" };
    static int Facing(int i,int j) =>
        (DeepReef.Open(i,j-1) ? 1 : 0) | (DeepReef.Open(i,j+1) ? 2 : 0)
        | (DeepReef.Open(i-1,j) ? 4 : 0) | (DeepReef.Open(i+1,j) ? 8 : 0);
    // Only the new, unpainted material can carry the contact crust. Don't
    // replace, tint or draw over a single host block, foreign structure,
    // liquid, deposit, ore, slope or trap. A lone vein is not a fault line.
    static bool MotherRock(int i,int j)
    {
        var t=Main.tile[i,j];
        return t.HasUnactuatedTile && !t.IsTileInvisible && t.TileColor==0 &&
            t.TileType is TileID.Dirt or TileID.Stone or TileID.Mud or TileID.ClayBlock;
    }
    static float Contact(int i,int j,int bank)
    {
        if (!DeepReef.Present || !DeepReef.Extent.Contains(i,j) || !WorldGen.InWorld(i,j,9))return 0;
        float best=0;
        foreach(var step in FaultAxis)
        {
            int x=i,y=j;
            for(int d=1;d<=5;d++)
            {
                x+=step.X;y+=step.Y;
                var t=Main.tile[x,y];
                if(!t.HasUnactuatedTile)break;
                if(t.TileType==bank)continue;
                if(!MotherRock(x,y))break;
                // A fault must have real thickness or width. Offsets stay
                // entirely outside the drawn tile; all terrain reads only.
                int joins=0;
                for(int s=-2;s<=2;s++)
                {
                    int a=x+step.Y*s,c=y-step.X*s;
                    if(MotherRock(a,c))joins++;
                    if(MotherRock(a+step.X,c+step.Y))joins++;
                }
                if(joins>=4)
                {
                    float fold=MathF.Sin(x*.31f+y*.21f)+.62f*MathF.Sin(x*.73f-y*.56f);
                    float w=MathHelper.Clamp((5.2f+fold-d)*.23f,0,1);
                    best=Math.Max(best,w*(.63f+.035f*joins));
                }
                break;
            }
        }
        return best;
    }
    static readonly Point[] FaultAxis={new(0,1),new(0,-1),new(1,0),new(-1,0)};
    static readonly Color[] OreShade={new(241,214,193),new(179,234,249),new(243,228,242)};

    public override bool PreDraw(int i,int j,SpriteBatch b)
    {
        var t=Main.tile[i,j];
        if (!WorldGen.InWorld(i,j,2) || t.IsTileInvisible || t.IsActuated || t.IsHalfBlock ||
            t.Slope!=0 || t.TileColor!=0 || t.HasActuator) return true;
        var at=GalleryWall.DrawAt(i,j);
        var tint=t.IsTileFullbright?Color.White:Lighting.GetColor(i,j);
        b.Draw(Ink.Art(Body[Shelf]),at,new Rectangle((i&63)*8,(j&63)*8,8,8),tint,
            0,Vector2.Zero,2f,SpriteEffects.None,0);
        float edge=Contact(i,j,Type);
        if(edge>.018f)
        {
            Color zone=new Color(tint.ToVector3()*OreShade[Shelf].ToVector3());
            b.Draw(Ink.Art("DeepReef/Breccia"),at,new Rectangle((i&31)*8,(j&31)*8,8,8),
                zone*edge,0,Vector2.Zero,2f,SpriteEffects.None,0);
        }
        int rim=Facing(i,j);
        if (rim!=0)
            b.Draw(Ink.Art(Edge[Shelf]),at,new Rectangle(((i*3+j*5)&15)*16,rim*16,16,16),tint);
        return false;
    }
    public override void SetDrawPositions(int i,int j,ref int width,ref int offsetY,ref int height,
        ref short tileFrameX,ref short tileFrameY)
    {
        if (!WorldGen.InWorld(i,j,2)) return;
        int rim = Facing(i,j);
        tileFrameX = (short)(18 * (i % 12));
        tileFrameY = (short)(18 * (j % 7 + rim * 7));
    }
    public override void PostDraw(int i,int j,SpriteBatch batch)
    {
        // A natural well crown has a removable central plug. Its silhouette
        // disappears as soon as that plug has actually been excavated.
        if (Shelf!=0 || !DeepReef.Present || DeepReef.Cap==DeepReef.Mouth ||
            DeepReef.Cap.X!=i || DeepReef.Cap.Y+1!=j) return;
        var plug=Main.tile[i,j];
        if (!plug.HasUnactuatedTile || plug.IsTileInvisible || plug.TileColor!=0 ||
            plug.WallType!=DeepReef.Veil(0) || !DeepReef.Open(i,j-1)) return;
        var pos=GalleryWall.DrawAt(i,j);
        var light=plug.IsTileFullbright ? Color.White : Lighting.GetColor(i,j-1);
        var paint=Color.Lerp(light,new Color(255,220,165),.2f);
        batch.Draw(Ink.Art("DeepReef/Crown"),new Rectangle((int)pos.X-32,(int)pos.Y-72,80,80),paint);
    }
    public override void ModifyLight(int i,int j,ref float r,ref float g,ref float b)
    {
        int k = (i * 131 + j * 53) & 15;
        if (k > 1 || !WorldGen.InWorld(i,j,2)) return;
        if (!(DeepReef.Open(i,j-1) || DeepReef.Open(i,j+1))) return;
        if (Shelf == 0) { r = .21f; g = .128f; b = .063f; }
        if (Shelf == 1) { r = .032f; g = .18f; b = .22f; }
        if (Shelf == 2) { r = .119f; g = .164f; b = .256f; }
    }
}

public sealed class RootReef : LivingBank { public override int Shelf => 0; }
public sealed class Breathstone : LivingBank { public override int Shelf => 1; }
public sealed class WhaleBone : LivingBank { public override int Shelf => 2; }

public abstract partial class SeaVeil : ModWall
{
    public abstract int Shelf { get; }
    public override string Texture => "Aftertides/Assets/DeepReef/Lining" + Shelf;
    // Let vanilla perform the wall manipulation and its normal authority
    // broadcast. A predicting client must not invent a second panel.
    public override bool Drop(int i,int j,ref int type)
    {
        if(Main.netMode==NetmodeID.MultiplayerClient || !WorldGen.InWorld(i,j) || Main.tile[i,j].WallType!=Type)
        {
            type=0;return false;
        }
        type=DeepReef.Panel(Shelf);
        return true;
    }
    public override void SetStaticDefaults()
    {
        // Natural, unsafe walls. Removing one must also lift the relief on it.
        Main.wallHouse[Type] = false;
        RegisterItemDrop(DeepReef.Panel(Shelf));
        DustType = DustID.Stone;
        AddMapEntry(Shelf switch {
            0 => new Color(62,55,58), 1 => new Color(26,61,83), _ => new Color(35,33,63)
        },CreateMapEntryName());
    }
}
public sealed class RootVeil : SeaVeil { public override int Shelf => 0; }
public sealed class LagoonVeil : SeaVeil { public override int Shelf => 1; }
public sealed class OssuaryVeil : SeaVeil { public override int Shelf => 2; }

public abstract class TidebedBlock : ModItem
{
    public abstract int Shelf { get; }
    public override string Texture => "Aftertides/Assets/DeepReef/Block" + Shelf;
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 100;
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(DeepReef.Stone(Shelf));
        Item.width = 16; Item.height = 16;
        Item.value = 0;
    }
    public override void AddRecipes()
    {
        // For legacy worlds, a full 16 x 4 starter bed needs no new-world drop.
        var r = CreateRecipe(64).AddIngredient(ItemID.StoneBlock,64);
        if (Shelf == 0) r.AddRecipeGroup(RecipeGroupID.Wood,10).AddIngredient(ItemID.Acorn,2);
        if (Shelf == 1) r.AddIngredient(ItemID.Coral,2).AddIngredient(ItemID.BottledWater,3);
        if (Shelf == 2) r.AddIngredient(ItemID.Bone,8).AddIngredient(ItemID.FallenStar,1);
        r.AddTile(TileID.WorkBenches).Register();
    }
}
public sealed class RootReefBlock : TidebedBlock { public override int Shelf => 0; }
public sealed class BreathstoneBlock : TidebedBlock { public override int Shelf => 1; }
public sealed class WhaleBoneBlock : TidebedBlock { public override int Shelf => 2; }
