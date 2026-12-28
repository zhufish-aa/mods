using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Aftertides;

public sealed class MarrowVein : ModTile
{
    public override string Texture=>ShoreReagent.Art+Name;
    public override void SetStaticDefaults(){
        Main.tileSolid[Type]=Main.tileBlockLight[Type]=Main.tileLighted[Type]=true;
        Main.tileSpelunker[Type]=TileID.Sets.Ore[Type]=true;
        Main.tileOreFinderPriority[Type]=580;
        Main.tileShine[Type]=950;
        MinPick=210;MineResist=1.65f;HitSound=SoundID.Tink;DustType=DustID.Bone;
        RegisterItemDrop(ModContent.ItemType<AbyssalMarrow>());
        AddMapEntry(new Color(255,178,93),CreateMapEntryName());
    }
    public override bool CanExplode(int i,int j)=>false;
    public override bool CanReplace(int i,int j,int type)=>false;
    public override void ModifyLight(int i,int j,ref float r,ref float g,ref float b){
        float energy=.20f+.06f*MathF.Sin((i+j)*.72f+Main.GameUpdateCount*.036f);
        r=energy;g=energy*.53f;b=energy*.19f;
    }
    // Keep the host visible between the bone and amber. On a painted or
    // hammered block the ordinary opaque tile respects Terraria's masking.
    public override bool PreDraw(int i,int j,SpriteBatch batch){
        var t=Main.tile[i,j];
        if(t.IsTileInvisible||t.IsActuated||t.IsHalfBlock||t.Slope!=SlopeType.Solid||
            t.TileColor!=0||t.HasActuator||!WorldGen.InWorld(i,j,2))return true;
        Color tint=t.IsTileFullbright?Color.White:Lighting.GetColor(i,j);
        var at=GalleryWall.DrawAt(i,j);
        if(Othersea.Active){
            tint=Color.Lerp(tint,Color.White,TwoShores.Living(i,j)?.92f:.68f);
            DrawBasalt(batch,i,j,at,tint);
        }else{
            if(ModContent.GetInstance<WhaleBone>().PreDraw(i,j,batch))return true;
            Inlay(batch,i,j,at,tint);
        }
        return false;
    }
    internal static void DrawBasalt(SpriteBatch batch,int i,int j,Vector2 at,Color tint){
        var face=Thalassite.Face(i,j);
        batch.Draw(Ink.Art("Othersea/Cliff"),at,new Rectangle(face.X,face.Y,16,16),tint);
        Inlay(batch,i,j,at,tint);
    }
    static void Inlay(SpriteBatch batch,int i,int j,Vector2 at,Color tint)=>
        batch.Draw(Ink.Art("Othersea/Forge/Inlay"),at,new Rectangle((i&7)*16,(j&7)*16,16,16),tint);
    public override bool TileFrame(int i,int j,ref bool resetFrame,ref bool noBreak){
        var t=Main.tile[i,j];
        t.TileFrameX=(short)((i&7)*16);t.TileFrameY=(short)((j&7)*16);
        return false;
    }
    public override void SetDrawPositions(int i,int j,ref int width,ref int offsetY,ref int height,
        ref short tileFrameX,ref short tileFrameY){
        tileFrameX=(short)((i&7)*16);tileFrameY=(short)((j&7)*16);
    }
}

// Each world owns a single west-to-east pass. The frontier is committed
// together with its tiles so a mined seam stays mined across visits.
public sealed class MarrowBeds : ModSystem
{
    const string SaveKey="marrowFront.v1";
    int next;
    public override void ClearWorld()=>next=0;
    public override void SaveWorldData(TagCompound tag){
        if(next>0)tag[SaveKey]=next;
    }
    public override void LoadWorldData(TagCompound tag)=>next=Math.Clamp(tag.GetInt(SaveKey),0,Main.maxTilesX);
    public override void PostUpdateWorld(){
        if(Main.netMode==NetmodeID.MultiplayerClient||!Voyage.Cleared(13)||Reflection.Here)return;
        bool islands=Othersea.Active;
        if(!islands&&(!DeepReef.Present||!DeepReef.Chorus))return;
        var region=islands?new Rectangle(80,960,Othersea.Width-160,670):DeepReef.Extent;
        if(next>=region.Right)return;
        next=Math.Max(next,region.Left);
        int host=islands?ModContent.TileType<Thalassite>():DeepReef.Stone(2);
        int wall=islands?0:DeepReef.Veil(2);
        // Budget the search across ticks. Each pass can send at most one tile square.
        for(int n=0;n<8&&next<region.Right;n++,next++){
            int x=next;
            uint salt=unchecked((uint)(x*1103515245+Main.ActiveWorldFileData.Seed));
            int offset=(int)((salt>>8)%(uint)region.Height);
            for(int k=0;k<region.Height;k++){
                int y=region.Top+(offset+k)%region.Height;
                if(!Native(x,y,host,wall,islands)||!Exposed(x,y))continue;
                if(!Mineralize(x,y,region,host,wall,islands))continue;
                next+=islands?128:24;
                return;
            }
        }
    }

    static bool Exposed(int x,int y)=>!Main.tile[x,y-1].HasTile||!Main.tile[x,y+1].HasTile||
        !Main.tile[x-1,y].HasTile||!Main.tile[x+1,y].HasTile;

    static bool Native(int x,int y,int host,int wall,bool islands){
        if(!WorldGen.InWorld(x,y,10))return false;
        var t=Main.tile[x,y];
        if(!t.HasUnactuatedTile||t.TileType!=host||t.WallType!=wall||t.HasActuator||t.IsHalfBlock||
            t.Slope!=SlopeType.Solid||t.RedWire||t.GreenWire||t.BlueWire||t.YellowWire||
            t.TileColor!=0||t.WallColor!=0||t.IsTileInvisible||t.IsTileFullbright)return false;
        if(islands)return !Othersea.Reserved(x,y);
        if(DeepReef.Whale.Contains(x,y))return false;
        foreach(var rib in DeepReef.Signs(2))
            if(Math.Abs(rib.X-x)<=6&&Math.Abs(rib.Y-y)<=5)return false;
        return true;
    }

    // Flood through a narrow, sloping strip of connected host rock. Commit
    // only complete clusters, preserving the surrounding walls and fluids.
    static bool Mineralize(int x,int y,Rectangle region,int host,int wall,bool islands){
        Span<Point> cells=stackalloc Point[14];
        cells[0]=new Point(x,y);
        int count=1,grade=((x+y)&1)==0?1:-1;
        ReadOnlySpan<Point> steps=stackalloc Point[]{new(1,0),new(0,grade),new(0,-grade),new(-1,0)};
        for(int n=0;n<count&&count<cells.Length;n++){
            foreach(var step in steps){
                Point p=cells[n]+step;
                int dx=p.X-x,dy=p.Y-y;
                if(dx<0||dx>7||Math.Abs(grade*dy*3-dx)>4||!region.Contains(p)||
                    cells[..count].Contains(p)||!Native(p.X,p.Y,host,wall,islands))continue;
                cells[count++]=p;
                if(count==cells.Length)break;
            }
        }
        if(count<6)return false;
        ushort type=(ushort)ModContent.TileType<MarrowVein>();
        foreach(var cell in cells[..count]){
            var t=Main.tile[cell.X,cell.Y];
            t.TileType=type;
            WorldGen.TileFrame(cell.X,cell.Y,true);
        }
        if(Main.netMode==NetmodeID.Server)NetMessage.SendTileSquare(-1,x,y-4,8,9);
        return true;
    }
}
