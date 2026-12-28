using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static Aftertides.Effects.EffectRenderLayer;

namespace Aftertides.Effects;

[Autoload(Side=ModSide.Client)]
public sealed class EffekseerSystem : ModSystem
{
    public override void Load()
    {
        EffectManager.Owner=Mod;
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Flux.efkpack","Flux",100,1600);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/LavaFang.efkpack","Fang",100,480);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Overture.efkpack","Overture",100,1350);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Undertow.efkpack","Undertow",100,1350);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Surge.efkpack","Surge",100,1350);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Jet.efkpack","Jet",100,1350);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Impact.efkpack","Impact",100,1350);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Rush.efkpack","Rush",100,1350);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Breakers.efkpack","Breakers",100,1350);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Tempest.efkpack","Tempest",100,1350);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Flare.efkpack","Flare",100,1350);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Breakwater.efkpack","Breakwater",100,1350);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Swell.efkpack","Swell",100,1350);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Shoal.efkpack","Shoal",100,1350);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Crest.efkpack","Crest",100,1350);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Harbour.efkpack","Harbour",100,950);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Moonfall.efkpack","Moonfall",100,400);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Whalesong.efkpack","Whalesong",100,400);
        EffectManager.Configure("Moonfall/Riptide",1100);
        EffectManager.Configure("Whalesong/Voltaic",1480);
        EffectManager.Configure("Moonfall/Skylight",910);
        EffectManager.RegisterPack(Mod,"Assets/Effekseer/Stormtide.efkpack","Stormtide",100,1100);
        foreach(string optional in new[]{"Flurry","Stardust","SilkWake","Wake"})
            EffectManager.Configure("Flux/"+optional,1200,true);
        On_Main.DoDraw_DrawNPCsOverTiles+=NPCs;
        On_Main.DrawProjectiles+=Projectiles;
        On_Main.DrawPlayers_AfterProjectiles+=Players;
        On_Main.DrawDust+=Dust;
    }
    // Each hook sits outside the SpriteBatch owned by the vanilla method.
    static void NPCs(On_Main.orig_DoDraw_DrawNPCsOverTiles orig,Main self)
    {
        EffectManager.BeginFrame();
        EffectManager.Render(BehindNPCs);
        orig(self);
    }
    public override void PostDrawTiles()=>EffectManager.Render(WorldEffects);
    static void Projectiles(On_Main.orig_DrawProjectiles orig,Main self)
    {
        EffectManager.Render(BehindProjectiles);
        orig(self);
        EffectManager.Render(FrontProjectiles);
    }
    static void Players(On_Main.orig_DrawPlayers_AfterProjectiles orig,Main self)
    {
        EffectManager.Render(BehindPlayers);
        orig(self);
        EffectManager.Render(FrontPlayers);
    }
    static void Dust(On_Main.orig_DrawDust orig,Main self)
    {
        orig(self);
        EffectManager.Render(ForegroundEffects);
    }
    // Content loading itself runs on a worker. Warm the weapon on the first client tick,
    // before input and outside of the draw hooks, so its material compilation cannot stall a swing.
    bool warm;
    public override void OnWorldLoad()=>warm=true;
    public override void PreUpdatePlayers()
    {
        if(!warm)return;
        warm=false;
        foreach(string key in EffectManager.Registered)
            if(key.StartsWith("Overture/",System.StringComparison.Ordinal) ||
               key.StartsWith("Undertow/",System.StringComparison.Ordinal) ||
               key.StartsWith("Rush/",System.StringComparison.Ordinal) ||
               key.StartsWith("Breakers/",System.StringComparison.Ordinal) ||
               key.StartsWith("Tempest/",System.StringComparison.Ordinal) ||
               key.StartsWith("Flare/",System.StringComparison.Ordinal) ||
               key.StartsWith("Breakwater/",System.StringComparison.Ordinal) ||
               key.StartsWith("Swell/",System.StringComparison.Ordinal) ||
               key.StartsWith("Shoal/",System.StringComparison.Ordinal) ||
               key.StartsWith("Crest/",System.StringComparison.Ordinal) ||
               key.StartsWith("Moonfall/",System.StringComparison.Ordinal) ||
               key.StartsWith("Whalesong/",System.StringComparison.Ordinal) ||
               key.StartsWith("Harbour/",System.StringComparison.Ordinal) ||
               key.StartsWith("Impact/",System.StringComparison.Ordinal) ||
               key.StartsWith("Jet/",System.StringComparison.Ordinal) ||
               key.StartsWith("Surge/",System.StringComparison.Ordinal))EffectManager.Preload(key);
        EffectManager.Preload("Fang/LavaFang");
        EffectManager.Preload("Fang/Backdraft");
        EffectManager.Preload("Fang/Kindle");
        foreach(string fx in new[]{"Mallet","Shale","Rime","Frostchip","Flurry","Copper","Clink",
            "Blunder","Cinder","Thread","Lace","SilkWake","Briar","Quill","Thickets",
            "Pearl","Spray","Wake","Bramble","Rosette","Wisp","Stardust","Geode"})
            EffectManager.Preload("Flux/"+fx);
    }
    public override void PostUpdateEverything()=>EffectManager.Tick();
    public override void PostDrawInterface(SpriteBatch spriteBatch)=>EffectDebug.Hud(spriteBatch);
    public override void OnWorldUnload()=>EffectManager.Reset(false);
    public override void Unload()
    {
        On_Main.DoDraw_DrawNPCsOverTiles-=NPCs;
        On_Main.DrawProjectiles-=Projectiles;
        On_Main.DrawPlayers_AfterProjectiles-=Players;
        On_Main.DrawDust-=Dust;
        EffectManager.Reset(true);
        EffectManager.Owner=null;
    }
}
