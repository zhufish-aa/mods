using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.WorldBuilding;
using Terraria.GameContent.Generation;

namespace Aftertides;

public sealed partial class Othersea : ModSystem
{
    // Register via the published Mod.Call interface. A missing library must
    // never prevent an existing player from loading their home world.
    internal const string Address="Aftertides/OtherseaReach";
    internal static Mod Library;
    internal static bool Active {get; private set;}
    internal static bool Available => Library!=null;
    static Action<string,object> copy;
    static Func<string,int> read;
    internal static ModKeybind Touch, Journal;
    public override void Load() {
        Touch=KeybindLoader.RegisterKeybind(Mod,"Kindle","G");
        Journal=KeybindLoader.RegisterKeybind(Mod,"Logbook","J");
        if(!Main.dedServ) On_Main.DoDraw_WallsTilesNPCs+=OtherseaArt.BeforeTiles;
        if(!ModLoader.TryGetMod("SubworldLibrary",out var sw))return;
        // The library exposes Register/Enter/Exit via Call but shares custom
        // progression through two public static methods. Bind only at load.
        var type=sw.Code.GetType("SubworldLibrary.SubworldSystem");
        copy=type?.GetMethod("CopyWorldData")?.CreateDelegate<Action<string,object>>();
        read=type?.GetMethod("ReadCopiedWorldData")?.MakeGenericMethod(typeof(int)).CreateDelegate<Func<string,int>>();
        if(copy==null||read==null){Mod.Logger.Warn("Subworld Library data API unavailable");return;}
        var tasks=new List<GenPass>{new PassLegacy("Aftertides: Othersea",Generate)};
        object result=sw.Call("Register",Mod,"OtherseaReach",Width,Height,tasks,null,-1,
            true,false,false,false, null,null,null,
            (Action)Share,(Action)Share,(Action)Read,(Action)Read,(Action)Arrive,(Action)Depart);
        if(result is string){
            Library=sw;
            Reflection.Survey=type.GetMethod("ReadCopiedWorldData").MakeGenericMethod(typeof(byte[])).CreateDelegate<Func<string,byte[]>>();
            foreach((int w,int h) in new[]{(4200,1200),(6400,1800),(8400,2400)}){
                var relief=new List<GenPass>{new PassLegacy("Aftertides: Two Shores",Reflection.Generate)};
                if(sw.Call("Register",Mod,Reflection.WorldKey(w,h),w,h,relief,null,-1,
                    true,false,false,false,null,null,null,null,(Action)Share,null,(Action)Read,(Action)Arrive,(Action)Depart)
                    is not string)Mod.Logger.Warn("Could not register the reflection for width "+w);
            }
        }
        else Mod.Logger.Warn("Subworld Library rejected OtherseaReach");
    }
    static void Share(){
        copy("Aftertides.Voyage",(int)Voyage.Completed);
        copy("Aftertides.Restored",Reflection.Saved);
        Reflection.Capture(copy);
    }
    static void Read(){
        // Carry only earned boss marks. Houses, structures and quest locations
        // belong to their own world, never to the other side of the crossing.
        Voyage.MergeCharts((uint)read("Aftertides.Voyage"));
        Reflection.Saved|=read("Aftertides.Restored")&65534;
    }
    static void Arrive(){Reflection.Here=Reflection.IsWorld;TwoShores.Forget();Active=true; Main.time=Reflection.Here?25700:16200;Main.dayTime=Reflection.Here;}
    static void Depart(){Reflection.Here=false;TwoShores.Forget();Active=false; OtherseaUI.Reset();}
    public override void OnWorldLoad(){
        Reflection.Here=Reflection.IsWorld;
        Active=Reflection.Here||Library?.Call("IsActive",Address) is true;
        OtherseaUI.Reset();
    }
    public override void OnWorldUnload()=>Depart();
    public override void Unload(){
        if(!Main.dedServ){On_Main.DoDraw_WallsTilesNPCs-=OtherseaArt.BeforeTiles;OtherseaArt.Release();}
        Touch=Journal=null;Reflection.Survey=null;Reflection.Clear();copy=null;read=null;Library=null;Active=false;
    }

    // A world is generated once. No repeated writes when a light moves.
    internal static readonly Point[] Islets;
    static Othersea(){
        Islets=BuildIslets();
        Beats=new byte[Ports.Length];Pending=new int[Ports.Length];
    }
    static Point[] BuildIslets(){
        var sites=new List<Point>();
        for(int r=0;r<3;r++)
            for(int i=0;i<19;i++) {
                int x=170+i*213+(r*41+i*29)%71;
                int y=(r==0?709:r==1?1290:300)+((i*97+r*149)%299-149);
                if(Nearest(new Vector2(x*16,y*16),152*16)>=0) continue;
                sites.Add(new Point(x,y));
            }
        return sites.ToArray();
    }
    internal static bool Reserved(int x,int y){
        foreach(var a in Ports)if(Math.Abs(a.X-x)<64 && y-a.Y<67 && y-a.Y> -29)return true;
        foreach(var p in Islets)if(Math.Abs(p.X-x)<16 && Math.Abs(p.Y-y)<14)return true;
        return false;
    }
    static void Generate(GenerationProgress progress,GameConfiguration settings) {
        // Never reuse this pass in ModifyWorldGenTasks for the parent world.
        if(Library?.Call("IsActive",Address) is not true || Main.maxTilesX!=Width || Main.maxTilesY!=Height)
            throw new InvalidOperationException("Othersea generation requires its own dimension.");
        BuildCoast(progress);
    }

    internal static void BuildCoast(GenerationProgress progress) {
        progress.Message=Atlas.L("潮水记起了陆地","The sea remembers land");
        var rand=new Terraria.Utilities.UnifiedRandom(Main.ActiveWorldFileData.Seed^0x523b);
        Main.worldSurface=Height-70;
        Main.rockLayer=Height-46;
        Main.spawnTileX=Ports[0].X;Main.spawnTileY=Ports[0].Y-1;
        ushort stone=(ushort)ModContent.TileType<Thalassite>();
        void Block(int x,int y,ushort block){
            if(x<44||x>=Width-44||y<44||y>=Height-42)return;
            Main.tile[x,y].ResetToType(block);
        }
        // A lip of masonry, tapering strata cut by salt galleries and
        // outcrops of existing post-Moon resources. Sides are never solid walls.
        void Shelf(int cx,int cy,int radius,int depth,int flat,bool mine) {
            ushort ore=(ushort)Atlas.Seam(cy>965?3:2);
            double phase=rand.NextDouble()*4;
            for(int dx=-radius;dx<=radius;dx++) {
                int x=cx+dx;
                double f=dx/(double)radius;
                int height=(int)(depth*Math.Pow(1-f*f,.62)*(1+.15*Math.Sin(.42*dx+phase)))+2;
                int top=cy+(int)(Math.Max(0,Math.Abs(dx)-flat)*.20*(1+Math.Sin(dx*.22+phase)));
                for(int j=0;j<height;j++) {
                    if(mine && j>5 && j<height-3 && Math.Abs(j-depth*.45-Math.Sin(dx*.1)*5)<5)continue;
                    Block(x,top+j,stone);
                }
            }
            if(!mine)return;
            if(!Reserved(cx,cy))TwoShores.Island(cx,cy,radius,depth,flat,stone);
            for(int k=0;k<radius/8;k++){
                int x=cx+rand.Next(-radius*2/3,radius*2/3),y=cy+rand.Next(5,Math.Max(6,depth-5));
                for(int u=-2;u<=2;u++)for(int v=-2;v<=2;v++){
                    var tile=Main.tile[x+u,y+v];
                    if(u*u+v*v<=rand.Next(3,8)&&tile.HasTile&&tile.TileType==stone)Block(x+u,y+v,ore);
                }
            }
        }
        for(int x=42;x<Width-42;x++){
            int floor=1684+(int)(Math.Sin(x*.023)*12+Math.Sin(x*.071)*6+Math.Sin(x*.19)*3);
            for(int y=floor;y<Height-42;y++)Block(x,y,stone);
        }
        for(int i=0;i<9;i++) {
            for(int x=90+rand.Next(88);x<Width-88;x+=rand.Next(68,159)) {
                int y=120+i*179+rand.Next(-45,72);
                if(Reserved(x,y))continue;
                bool clear=true;
                foreach(var a in Ports)if(Math.Abs(x-a.X)<144 && Math.Abs(y-a.Y)<130)clear=false;
                foreach(var p in Islets)if(Math.Abs(x-p.X)<93 && Math.Abs(y-p.Y)<87)clear=false;
                if(clear)Shelf(x,y,rand.Next(14,55),rand.Next(17,53),rand.Next(6,17),true);
            }
            progress.Set(.05f+.50f*i/9);
        }
        foreach(var p in Islets)Shelf(p.X,p.Y,rand.Next(13,22),rand.Next(11,23),8,false);
        foreach(var a in Ports) {
            Shelf(a.X,a.Y,12,7+a.X/10%6,12,false);
            for(int k=0;k<3;k++){
                Point offset=a.Offset(k);
                Shelf(a.X+offset.X,a.Y+offset.Y,k==0?11:8,k==0?13:7+a.Y%10,12,false);
            }
            // A second route under the apparent dead end, visible from below.
            Shelf(a.X-3*a.Side,a.Y+50,48,23,32,true);
            Shelf(a.X+53*a.Side,a.Y-38,19,20,13,true);
            Carve(a,stone);
        }
        TwoShores.Write();
        HarbourWorld.StarPools();
        progress.Set(.72f);
        for(int x=44;x<Width-44;x++){
            for(int y=44;y<Height-42;y++){
                Tile t=Main.tile[x,y];
                if(!t.HasTile)continue;
                if(t.TileType==stone)Thalassite.Stamp(x,y,t);
                else if(TileLoader.GetTile(t.TileType) is not ShoreLayer)WorldGen.TileFrame(x,y,true);
            }
            if(x%64==0)progress.Set(.72f+.27f*x/Width);
        }
        progress.Set(1);
    }
}

public sealed class Thalassite : ModTile
{
    public override string Texture=>"Aftertides/Assets/Othersea/Cliff";
    public override void SetStaticDefaults(){
        Main.tileSolid[Type]=true;Main.tileBlockLight[Type]=true;Main.tileLighted[Type]=true;
        MineResist=1.3f;MinPick=200;
        DustType=DustID.BlueCrystalShard;HitSound=SoundID.Tink;
        AddMapEntry(new Color(54,94,134),CreateMapEntryName());
        RegisterItemDrop(ItemID.StoneBlock);
    }
    // Ordinary solid tile frames are not serialized by Terraria. Recover the
    // artwork from the visible neighbours even on the first frame after load.
    internal static Point Face(int x,int y){
        int band=y<480?2:y>920?1:0;
        int row=!Main.tile[x,y-1].HasUnactuatedTile?16+(y&3):
            !Main.tile[x,y+1].HasUnactuatedTile?22:
            !Main.tile[x-1,y].HasUnactuatedTile?20:!Main.tile[x+1,y].HasUnactuatedTile?21:y%16;
        return new Point(x%24*16,(row+24*band)*16+(TwoShores.Living(x,y)?1152:0));
    }
    internal static void Stamp(int x,int y,Tile t){
        var f=Face(x,y);t.TileFrameX=(short)f.X;t.TileFrameY=(short)f.Y;
    }
    public override void SetDrawPositions(int i,int j,ref int width,ref int offsetY,ref int height,
        ref short tileFrameX,ref short tileFrameY){
        if(!WorldGen.InWorld(i,j,2))return;
        var f=Face(i,j);tileFrameX=(short)f.X;tileFrameY=(short)f.Y;
    }
    public override bool TileFrame(int i,int j,ref bool resetFrame,ref bool noBreak){
        if(WorldGen.InWorld(i,j,2))Stamp(i,j,Main.tile[i,j]);return false;
    }
    public override bool CanKillTile(int i,int j,ref bool blockDamaged)=>!Othersea.Active||!Othersea.Reserved(i,j);
    public override bool CanReplace(int i,int j,int type)=>!Othersea.Active||!Othersea.Reserved(i,j);
    public override bool CanExplode(int i,int j)=>!Othersea.Active||!Othersea.Reserved(i,j);
    public override void ModifyLight(int i,int j,ref float r,ref float g,ref float b) {
        if(j>1&&!Main.tile[i,j-1].HasUnactuatedTile){r=.36f;g=.54f;b=.66f;}
    }
    public override void DrawEffects(int i,int j,Microsoft.Xna.Framework.Graphics.SpriteBatch spriteBatch,ref Terraria.DataStructures.TileDrawInfo drawData){
        drawData.tileLight=Color.Lerp(drawData.tileLight,Color.White,TwoShores.Living(i,j)?.92f:.68f);
    }
}
