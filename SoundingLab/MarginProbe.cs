using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T=Terraria.Main;
using TA=Terraria.GameContent.TextureAssets;

namespace SoundingLab;

public sealed partial class Probe
{
    static bool MarginsWanted => Environment.GetEnvironmentVariable("AFTERTIDES_MARGIN")=="1";
    // Test the normal path from the starter item, not text construction in
    // isolation. Observe the installed loader and Terraria's item-tooltip draw.
    // No tag writes outside memory, no networking, no character movement.
    void CheckMargins(bool empty)
    {
        Check(T.dedServ && T.netMode==NetmodeID.Server && T.myPlayer==255 && actor==T.player[0]
            && actor.active && !actor.dead && !T.ActiveWorldFileData.IsCloudSave &&
            Netplay.Clients?.Any(c=>c?.Socket?.IsConnected()==true)!=true &&
            (empty ? T.worldName=="DriftglassTrail" && !DeepReef.Present &&
                Path.GetFullPath(T.ActiveWorldFileData.Path).Equals(Path.Combine(Lab,"Worlds","DriftglassTrail.wld"),
                StringComparison.OrdinalIgnoreCase) : ReefFixtureReady() && DeepReef.Present && !DeepReef.Upwelling && !DeepReef.Chorus),
            "only isolated active or untouched legacy coasts");
        var system=ModContent.GetInstance<DeepReef>();
        var raw=JipBytes(system.NetSend);
        var save=new TagCompound();
        system.SaveWorldData(save);
        string natural=empty?"Bed":DeepReef.Cap==DeepReef.Mouth?"Buried":"Crown";
        var atlas=actor.inventory.First(i=>i?.ModItem is TideAtlas);
        var wood=new Item(ItemID.Wood);
        var position=actor.position;
        ulong tick=T.GameUpdateCount;
        int mode=T.netMode,me=T.myPlayer;
        bool enabled=T.mapEnabled,menu=T.gameMenu,ded=T.dedServ;
        marginHits=marginRenders=0;
        bool changed=false;
        void Accept(byte[] bytes)
        {
            using var r=new BinaryReader(new MemoryStream(bytes,false));
            system.NetReceive(r);
        }

        try
        {
            T.mapEnabled=true;T.myPlayer=actor.whoAmI;T.gameMenu=false;T.dedServ=false;
            T.netMode=NetmodeID.SinglePlayer;
            ReportAtlas(wood,null);
            ReportAtlas(atlas,natural,true);
            if(!empty)
            {
                T.mapEnabled=false;ReportAtlas(atlas,"Bearing",true);T.mapEnabled=true;
                T.netMode=NetmodeID.MultiplayerClient;
                ReportAtlas(atlas,"Waiting",true); // local data alone is not a host reply
                changed=true;
                system.ClearWorld();
                system.PostWorldLoad();
                ReportAtlas(atlas,"Waiting");
                Accept(raw[..^1]);ReportAtlas(atlas,"Waiting");
                Accept(new byte[]{2});ReportAtlas(atlas,"Waiting");
                Accept(new byte[]{0});ReportAtlas(atlas,"Bed");
                Accept(raw[..^2]);ReportAtlas(atlas,"Bed");
                Accept(raw);ReportAtlas(atlas,natural);
                Accept(raw[..^1]);ReportAtlas(atlas,natural);
                Check(JipBytes(system.NetSend).SequenceEqual(raw),"truncation discarded the last valid chart");
                system.OnWorldUnload();ReportAtlas(atlas,"Waiting");
                T.netMode=NetmodeID.SinglePlayer;
                system.ClearWorld();ReportAtlas(atlas,"Waiting");
                system.PostWorldLoad();ReportAtlas(atlas,"Bed");
                system.LoadWorldData(new TagCompound{["downsea.v1"]=raw[..^1]});
                system.PostWorldLoad();ReportAtlas(atlas,"Unclear",true);
                system.LoadWorldData(new TagCompound{["downsea.v1"]="damaged"});ReportAtlas(atlas,"Unclear");
                system.LoadWorldData(save);ReportAtlas(atlas,natural);
            }
        }
        finally
        {
            T.netMode=mode;T.myPlayer=me;T.gameMenu=menu;T.mapEnabled=enabled;T.dedServ=ded;
            if(changed)system.LoadWorldData(save);
        }
        Check(T.GameUpdateCount==tick && actor.position==position && actor.inventory.Contains(atlas)
            && T.player[0]==actor && JipBytes(system.NetSend).SequenceEqual(raw) && (empty || ReefFixtureReady()),
            "survey and actor restored after margins");
        Write($"MARGIN-PASS world={T.worldName} natural={natural} cases={marginHits} frames={marginRenders} other=wood authority=true packets=memory join=false writes=0");
    }

    // Re-enter the exact item hover at eight live points in a real guided
    // walk. The server keeps its own actor, clock, world, and inventory.
    readonly HashSet<string> marginLegs=new();
    int marginHits,marginRenders;
    void ReadMarginOnWalk(int tick,Player player)
    {
        if(marginLegs.Count==8)return;
        bool Near(Point cell,int size=23) => Vector2.DistanceSquared(player.Center,new Vector2(cell.X*16+8,cell.Y*16+8))<=size*size;
        string want=null;
        if(marginLegs.Count==0)want="Crown";
        else if(Math.Abs(player.Center.X-(DeepReef.Cap.X*16+8))<54 && player.Center.Y>(DeepReef.Cap.Y+2)*16 &&
            player.Center.Y<(DeepReef.Mouth.Y-6)*16)want="Shaft";
        else if(Near(DeepReef.Mouth))want="Roots";
        else if(!T.hardMode&&Near(DeepReef.Midpoint))want="Sea";
        else if(T.hardMode&&!DeepReef.Upwelling&&player.wet&&Near(DeepReef.Vent,40))want="Spring";
        else if(DeepReef.Upwelling && !DeepReef.Chorus && Near(DeepReef.Heart))
            want=NPC.downedMoonlord ? "Chimes" : "Sleep";
        else if(DeepReef.Chorus && Near(DeepReef.Rib(2)))want="Return";
        if(want==null||!marginLegs.Add(want))return;
        Check(ReefFixtureReady() && Environment.GetEnvironmentVariable("AFTERTIDES_TREK")=="reefrise" &&
            player==actor && T.dedServ && T.netMode==NetmodeID.Server && T.myPlayer==255,"margin visible only on the active laboratory coast");
        var system=ModContent.GetInstance<DeepReef>();
        byte[] before=JipBytes(system.NetSend);
        var atlas=actor.inventory.First(i=>i?.ModItem is TideAtlas);
        var moment=(actor.position,actor.velocity,actor.selectedItem,actor.statLife,T.GameUpdateCount,T.hardMode,NPC.downedMoonlord);
        int mode=T.netMode,me=T.myPlayer;
        bool enabled=T.mapEnabled,menu=T.gameMenu,ded=T.dedServ;
        try
        {
            T.mapEnabled=true;T.myPlayer=actor.whoAmI;T.gameMenu=false;T.dedServ=false;T.netMode=NetmodeID.SinglePlayer;
            Write($"MARGIN-LEG t={tick} expect={want} here={player.Center/16} wet={player.wet} hard={T.hardMode} rise={DeepReef.Upwelling} moon={NPC.downedMoonlord} song={DeepReef.Chorus}");
            ReportAtlas(atlas,want,true);
        }
        finally
        {
            T.netMode=mode;T.myPlayer=me;T.gameMenu=menu;T.mapEnabled=enabled;T.dedServ=ded;
        }
        Check(moment.Equals((actor.position,actor.velocity,actor.selectedItem,actor.statLife,T.GameUpdateCount,T.hardMode,NPC.downedMoonlord)) &&
            actor.inventory.Contains(atlas) && T.player[0]==actor && before.SequenceEqual(JipBytes(system.NetSend)), "hover changed active trek");
        if(marginLegs.Count==8)
            Write($"MARGIN-ROUTE-PASS t={tick} world={T.worldName} marks={marginHits} renders={marginRenders} simulatedGates=2 socket=0 disk=0");
    }

    string ReportAtlas(Item item,string expected,bool render=false)
    {
        int logo=-1,study=-1,lines=1;
        int count=30+(item.ToolTip?.Lines??0);
        string[] text=new string[count],names=new string[count];
        bool[] prefix=new bool[count],bad=new bool[count];
        T.MouseText_DrawItemTooltip_GetLinesInfo(item,ref logo,ref study,item.knockBack,
            ref lines,text,prefix,bad,names,out int index);
        string[] baseLines=text.Take(lines).ToArray();
        var all=ItemLoader.ModifyTooltips(item,ref lines,names,ref text,ref prefix,ref bad,ref logo,out var colors,index);
        var led=all.Where(l=>l.Mod=="Aftertides" && l.Name.StartsWith("Downsea",StringComparison.Ordinal)).ToArray();
        Check(baseLines.SequenceEqual(text.Take(baseLines.Length))&&text[0]==item.HoverName,"starter text was replaced");
        if(expected==null)
        {
            Check(led.Length==0,"a non-atlas item received a survey");
            return null;
        }
        int added=expected is "Waiting" or "Unclear" or "Busy"?1:2;
        Check(led.Length==added && led[0].Name=="Downsea"+expected &&
            (added==1 || led[1].Name==led[0].Name+"Detail") && led.All(l=>l.OverrideColor!=null && l.Text.Length>=4),
            $"native tooltip expected {expected} got {string.Join(',',led.Select(l=>l.Name))} at net={T.netMode}");
        int longest=(int)Math.Ceiling(led.Max(l=>font.MeasureString(l.Text).X));
        Check(longest<695,"field line wider than the inventory");
        marginHits++;
        Write($"MARGIN-READ n={marginHits} type={expected} native={baseLines.Length} added={added} width={longest} " +
            $"mode={T.netMode} individual={T.worldName} text={string.Join(" / ",led.Select(l=>l.Text))}");
        if(render)
        {
            RenderMargin(item,expected);
            marginRenders++;
        }
        return expected;
    }

    void RenderMargin(Item atlas,string kind)
    {
        Check(T.instance!=null&&device!=null&&batch!=null&&font!=null,"hidden FNA and main instance required");
        var method=typeof(T).GetMethod("MouseText_DrawItemTooltip",BindingFlags.Instance|BindingFlags.NonPublic)!;
        var cache=Activator.CreateInstance(method.GetParameters()[0].ParameterType)!;
        var oldTargets=device.GetRenderTargets();
        var background=TA.InventoryBack13;
        bool box=T.SettingsEnabled_OpaqueBoxBehindTooltips;
        int w=T.screenWidth,h=T.screenHeight;
        byte pulse=T.mouseTextColor;
        var hover=T.HoverItem;
        var oldBatch=T.spriteBatch;
        const int width=736,height=286;
        using var frame=new RenderTarget2D(device,width,height);
        string lang=Terraria.Localization.Language.ActiveCulture.Name;
        string id=$"TideAtlas_{lang}_{T.worldName}_{(marginLegs.Count>0 ? "Walk_":"")}{kind}";
        try
        {
            T.screenWidth=width;T.screenHeight=height; T.HoverItem=atlas;T.spriteBatch=batch;
            T.SettingsEnabled_OpaqueBoxBehindTooltips=true;T.mouseTextColor=255;
            TA.InventoryBack13=Native("Inventory_Back13");
            Check(TA.InventoryBack13?.Value!=null,"installed tooltip panel");
            device.SetRenderTarget(frame);device.Clear(Color.Transparent);
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
            try {method.Invoke(T.instance,new object[]{cache,atlas.rare,(byte)0,width-24,height-24});}
            finally {batch.End();}
            device.SetRenderTarget(null);
            var pix=new Color[width*height];frame.GetData(pix);
            int lit=pix.Count(c=>c.A>=100 && c.R>136 && c.G>136);
            Check(lit>120,"native atlas hover returned no visible type");
            using(var file=File.Create(Path.Combine(Log,"FNA",id+".png")))frame.SaveAsPng(file,width,height);
            Write($"MARGIN-FNA {id} size={width}x{height} lit={lit} native=MouseText_DrawItemTooltip hover=lowerRight");
        }
        finally
        {
            T.screenWidth=w;T.screenHeight=h;T.mouseTextColor=pulse;T.SettingsEnabled_OpaqueBoxBehindTooltips=box;
            T.HoverItem=hover;T.spriteBatch=oldBatch;TA.InventoryBack13=background;
            if(oldTargets.Length==0)device.SetRenderTarget(null);else device.SetRenderTargets(oldTargets);
        }
    }
}
