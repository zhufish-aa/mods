using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using static Aftertides.Atlas;
using static System.MathF;

namespace Aftertides;

// These tools neither replace an attack nor subscribe to the music mixer.
// The three originals are tools on a workbench, not consumable ingredients.
public abstract class FieldCraft : ModItem
{
    public override string Texture => "Aftertides/Assets/DeepReef/"+Name;
    protected void SetTool(int w,int h,int rarity,int silver,bool accessory=false)
    {
        Item.width=w;Item.height=h;Item.rare=rarity;Item.value=Item.sellPrice(silver:silver);
        Item.maxStack=1;Item.accessory=accessory;
    }
    public override void SetStaticDefaults() => Item.ResearchUnlockCount=1;
    public override bool CanAccessoryBeEquippedWith(Item equipped,Item incoming,Player player)
    {
        // Accessories in separate slots cannot multiply the reserve or kick.
        return !(equipped.ModItem is SeamCase && incoming.ModItem is GustShuttle or Bathybell ||
                 incoming.ModItem is SeamCase && equipped.ModItem is GustShuttle or Bathybell);
    }
    protected static void KeepTemplates(Recipe recipe,int type,ref int count,bool decrafting)
    {
        if(!decrafting && (type==ModContent.ItemType<GustShuttle>() ||
           type==ModContent.ItemType<Bathybell>() || type==ModContent.ItemType<VotiveLamp>() ||
           type==ModContent.ItemType<SeamCase>() || type==ModContent.ItemType<RibChart>()))count=0;
    }
    protected static Recipe AfterSong(Recipe recipe)=>recipe.AddCondition(Condition.DownedMoonLord)
        .AddCondition(Language.GetText("Mods.Aftertides.Items.RibChart.Heard"),()=>DeepReef.HostChart && DeepReef.Chorus)
        .AddTile(TileID.LunarCraftingStation).DisableDecraft();
    public override void ModifyTooltips(List<TooltipLine> lines)
    {
        if(Main.gameMenu || Main.myPlayer>=Main.maxPlayers || Main.LocalPlayer is not {active:true,ghost:false} p)return;
        var journal=p.GetModPlayer<FieldJournal>();
        void Tip(string name,string text) => lines.Add(new TooltipLine(Mod,"Field"+name,text){ OverrideColor=new Color(164,231,213) });
        if(this is Bathybell or SeamCase)
            Tip("Air",L($"随身余气 {journal.Air} / {FieldJournal.Capacity} · 换装不会补满",
                    $"Personal air: {journal.Air} / {FieldJournal.Capacity}. Swapping cannot refill it"));
        if(this is VotiveLamp or SeamCase)
        {
            // Leave room for the native title, rarity and equip lines on
            // the compact tooltip. Show the next step or the live bearing.
            if(this is SeamCase && DeepReef.HostChart && DeepReef.Present && !DeepReef.Chorus && !journal.Lit)
                Tip("Ribs",L("月后在鲸落谷听完三声回音，可制鲸骨图","Hear three ribs after the Moon Lord to bind a Rib Chart"));
            else if(this is SeamCase || journal.Lit || !DeepReef.HostChart || !DeepReef.Present)
                Tip("Signal",journal.LampNotes());
        }
        if(this is DayWhale or RibChart)Tip("Soundings",journal.Legend(this is DayWhale));
    }
}
public sealed class GustShuttle : FieldCraft
{
    public override void SetDefaults()=>SetTool(38,42,ItemRarityID.Blue,9,true);
    public override void UpdateAccessory(Player p,bool hideVisual)=>p.GetModPlayer<FieldJournal>().Shuttle=true;
    public override void AddRecipes()=>CreateRecipe().AddIngredient<Windstitch>().AddIngredient(ItemID.Rope,30)
        .AddRecipeGroup(RecipeGroupID.IronBar,2).AddTile(TileID.WorkBenches).DisableDecraft().Register();
}
public sealed class Bathybell : FieldCraft
{
    public override void SetDefaults()=>SetTool(34,40,ItemRarityID.Green,8,true);
    public override void UpdateAccessory(Player p,bool hideVisual)=>p.GetModPlayer<FieldJournal>().Bell=true;
    public override void AddRecipes()=>CreateRecipe().AddIngredient<BreathVesicle>().AddIngredient(ItemID.Bottle,3)
        .AddIngredient(ItemID.Coral).AddTile(TileID.WorkBenches).DisableDecraft().Register();
}
public sealed class VotiveLamp : FieldCraft
{
    public override void SetDefaults()
    {
        SetTool(36,46,ItemRarityID.Green,7);
        Item.holdStyle=ItemHoldStyleID.HoldLamp;
    }
    // Carry the original sprite by the top ring. The in-world lamp is
    // half the inventory artwork; the grip stays fixed as the case swings.
    // Vanilla HoldLamp omits itemLocation on a server. The same motion,
    // computed from the character rather than Main.screenPosition, also
    // lets the light and the fish originate in the actual glass on clients.
    public override void HoldStyle(Player p,Rectangle heldItemFrame)
    {
        if(!p.CanVisuallyHoldItem(Item) || p.pulley || p.frozen || p.dead)return;
        const Player.CompositeArmStretchAmount reach=Player.CompositeArmStretchAmount.Full;
        float stride=Math.Clamp(p.velocity.X*.045f,-.22f,.22f);
        float angle=-2.10f*p.direction+stride*.22f;
        p.SetCompositeArmBack(true,reach,angle);
        var ring=p.GetBackHandPosition(reach,angle);
        var shift=Main.OffsetsPlayerHeadgear is {Length:>0} frames?
            frames[Math.Clamp(p.bodyFrame.Y/56,0,frames.Length-1)]:Vector2.Zero;
        ring.Y=p.MountedCenter.Y+(ring.Y-p.MountedCenter.Y+shift.Y)*p.gravDir;
        p.itemLocation=ring;
        p.itemRotation=(stride+.044f*Sin(p.miscCounter*.09f+.5f*p.direction))*p.gravDir;
    }
    internal static Vector2 WickAt(Player p)=>p.itemLocation+
        new Vector2(-p.direction,12*p.gravDir).RotatedBy(p.itemRotation);
    public override bool ModifyItemDraw(ref PlayerDrawSet info,ref DrawData data,ref DrawData? dye,ref DrawData? glow)
    {
        var p=info.drawPlayer;
        data.position=(info.ItemLocation-Main.screenPosition).Floor();
        data.origin=new Vector2(p.direction<0?15:21,p.gravDir<0?40:6);
        data.scale*=.5f;
        return true;
    }
    public override void AddRecipes()=>CreateRecipe().AddIngredient<ColdfireWax>().AddIngredient(ItemID.Chain)
        .AddIngredient(ItemID.Torch,5).AddTile(TileID.WorkBenches).DisableDecraft().Register();
}
public sealed class SeamCase : FieldCraft
{
    public override void SetDefaults()=>SetTool(38,44,ItemRarityID.LightRed,30,true);
    public override void UpdateAccessory(Player p,bool hideVisual)
    {
        var f=p.GetModPlayer<FieldJournal>(); f.Kit=f.Shuttle=f.Bell=true;f.Wick=!hideVisual;
    }
    public override void AddRecipes()
    {
        CreateRecipe().AddIngredient<GustShuttle>().AddIngredient<Bathybell>().AddIngredient<VotiveLamp>()
            .AddIngredient(ItemID.SoulofLight,4).AddIngredient(ItemID.SoulofNight,4).AddIngredient(ItemID.Silk,5)
            .AddTile(TileID.TinkerersWorkbench).AddCondition(Condition.Hardmode)
            .AddConsumeIngredientCallback(KeepTemplates).DisableDecraft().Register();
        // A later start, no Goblin Tinkerer and no older tools required.
        CreateRecipe().AddIngredient<Windstitch>(2).AddIngredient<BreathVesicle>(2).AddIngredient<ColdfireWax>(2)
            .AddIngredient(ItemID.SoulofFlight,6).AddTile(TileID.MythrilAnvil)
            .AddCondition(Condition.Hardmode).DisableDecraft().Register();
    }
}
public sealed class RibChart : FieldCraft
{
    public override void SetDefaults()=>SetTool(44,40,ItemRarityID.Red,40);
    public override void AddRecipes()=>AfterSong(CreateRecipe().AddIngredient<WhaleBoneBlock>(8)
        .AddIngredient<ColdfireWax>().AddIngredient(ItemID.FragmentNebula).AddIngredient(ItemID.Silk,2)).Register();
}
public sealed class DayWhale : FieldCraft
{
    public override void SetDefaults()
    {
        SetTool(42,46,ItemRarityID.Red,60);
        Item.useStyle=ItemUseStyleID.HoldUp; Item.useTime=Item.useAnimation=23;
    }
    public override void AddRecipes()=>AfterSong(CreateRecipe().AddIngredient<SeamCase>().AddIngredient<RibChart>()
        .AddIngredient(ItemID.LunarBar,2).AddIngredient(ItemID.FragmentSolar,2))
        .AddConsumeIngredientCallback(KeepTemplates).Register();
    public override bool CanUseItem(Player p)=>FieldJournal.OnFoot(p) &&
        !(p.controlDown && DeepReef.Chorus &&
          (WhaleRider.Standing(p,DeepReef.Mouth)||WhaleRider.Standing(p,DeepReef.Rib(2))));
    public override bool? UseItem(Player p)
    {
        // Only the reader retains a line of travel. No heave, item or world
        // change is requested from the server on a map click.
        if(p.whoAmI==Main.myPlayer && Main.myPlayer<Main.maxPlayers)p.GetModPlayer<FieldJournal>().TurnPage();
        return true;
    }
}

public sealed class LittoralHints : GlobalItem
{
    public override bool AppliesToEntity(Item entity,bool lateInstantiation)=>
        entity.ModItem is TideAtlas or ReefTissue;
    public override void ModifyTooltips(Item item,List<TooltipLine> lines)
    {
        if(Main.gameMenu || Main.myPlayer>=Main.maxPlayers || Main.LocalPlayer is not {active:true,ghost:false} p)return;
        string s=item.ModItem switch {
            Windstitch=>L("海边手持图志，向前跃进水里 · 工作台做纺风梭","Leap into the surf holding the Atlas. Workbench: Gust Shuttle"),
            BreathVesicle=>L("手持图志在海边潜下四格再浮出 · 工作台做鲸息囊","Dive four tiles and surface with the Atlas. Workbench: Bathybell"),
            ColdfireWax=>L("夜里手持图志站在海水边 · 工作台做守蜡灯","Stand by the sea at night with the Atlas. Workbench: Votive Lamp"),
            TideAtlas when FieldJournal.Coastal(p)=>p.GetModPlayer<FieldJournal>().ShoreText(),
            TideAtlas=>L("到海边拿在手里，观察浪花可得行装材料","Hold by the ocean to gather supplies from the surf"),
            _=>null
        };
        if(s!=null)lines.Add(new TooltipLine(Mod,"Littoral",s){OverrideColor=new Color(251,196,124)});
    }
}

public sealed partial class FieldJournal : ModPlayer
{
    internal bool Shuttle,Bell,Wick,Kit;
    internal int Grip,KickAge=99,Side,Air,Charging,Pouring,BubbleAge=99;
    internal const int Capacity=60;
    int still;
    bool kicked,pressed;
    internal Vector2 Nail,Puff;
    readonly Vector2[] hem=new Vector2[12];
    int sewn;
    internal ReadOnlySpan<Vector2> Seam=>hem.AsSpan(0,sewn);
    internal static bool OnFoot(Player p)=>WhaleRider.Quiet(p) && !p.controlHook &&
        !p.controlMount && p.grappling[0]<0 && !p.CCed && !p.tongued;
    static bool Drowning(Player p)=>Collision.DrownCollision(p.position,p.width,p.height,p.gravDir,false);
    static bool Dry(Player p)=> !p.shimmerWet && !p.lavaWet && !p.honeyWet;
    static bool Still(Player p)=> !(p.controlLeft||p.controlRight||p.controlJump||p.controlUp||
        p.controlDown||p.controlUseItem||p.controlUseTile) && Abs(p.velocity.X)<.28f && Abs(p.velocity.Y)<.32f;
    static bool Ground(Player p)=>Abs(p.velocity.Y)<.08f &&
        Collision.SolidCollision(p.BottomLeft+new Vector2(2,0),p.width-4,3,true);
    static bool Own(Player p)=>Main.netMode!=NetmodeID.MultiplayerClient || p.whoAmI==Main.myPlayer;
    static bool Local(Player p)=>!Main.dedServ && p.whoAmI==Main.myPlayer;
    static bool Ritual(WhaleRider w)=>w.Held>0||w.Rising||w.Attending>0||w.Transit>0||w.Drift>0||w.Driven;
    public override void ResetEffects()=>Shuttle=Bell=Wick=Kit=false;
    public override void OnEnterWorld(){ ClearMoment();OpenSurvey(); }
    public override void UpdateDead()=>ClearMoment();
    public override void PlayerDisconnect()=>ClearMoment();

    void ClearMoment()
    {
        ResetEffects();
        Grip=Side=Air=Charging=Pouring=still=sewn=0;
        BubbleAge=KickAge=99;
        kicked=pressed=false;
        ResetCoast();CloseSurvey();CloseLamp();
    }
    // A real, sustained side contact only. Cannot kick from an overhead
    // corner, a background wall, a rope, a platform or an actuated block.
    static bool Press(Player p,int side)
    {
        float x=side>0?p.Right.X:p.Left.X-2;
        Vector2 point=new(x,p.Center.Y-9);
        return Collision.SolidCollision(point,2,5) && Collision.SolidCollision(point+new Vector2(0,14),2,5);
    }
    public override void PreUpdateMovement()
    {
        Player p=Player;
        if(!Own(p))return;
        bool jump=p.controlJump&&!pressed;
        pressed=p.controlJump;
        if(kicked && Ground(p))kicked=false;
        if(!Shuttle || kicked || !OnFoot(p) || p.wet || !Dry(p) || p.velocity.Y<=0 || p.controlDown ||
            p.controlUp || p.spikedBoots>0 || p.slideDir!=0 || p.wingsLogic>0 && p.wingTime>0 ||
            p.rocketBoots>0 && p.rocketTime>0 || p.controlLeft==p.controlRight || p.justJumped)
            {Grip=0;return;}
        var ride=p.GetModPlayer<WhaleRider>();
        if(Ritual(ride)||ride.Wind||DeepReef.Current((int)(p.Center.X/16),(int)(p.Center.Y/16)))
            {Grip=0;return;}
        int side=p.controlRight?1:-1;
        if(!Press(p,side)){Grip=0;return;}
        if(side!=Side)Grip=0;
        Side=side;Grip=Math.Min(12,Grip+1);
        p.velocity.Y=Min(p.velocity.Y,2.75f-.96f*VFXEasing.EaseInCubic(Grip/12f));
        p.fallStart=p.fallStart2=(int)(p.position.Y/16);
        if(!jump || Grip<3 || p.AnyExtraJumpUsable())return;
        kicked=true;Grip=sewn=0;KickAge=-1;
        Nail=p.Center+new Vector2(Side*p.width*.5f,6);
        p.velocity.X=-Side*4.2f;p.velocity.Y=-5.9f;
    }

    void Breathe(Player p,bool calm)
    {
        if(!Bell || !calm || !Dry(p) || p.gills || p.merman || p.suffocating)
            {still=Pouring=Charging=0;return;}
        if(!Drowning(p))
        {
            still=Pouring=0;
            if(Air>=Capacity || p.breath<p.breathMax){Charging=0;return;}
            // Each full second stores one chamber, never a fraction on a
            // single-frame visit to air. A half-used reserve cannot overflow.
            if(++Charging>=60){Charging=0;Air=Math.Min(Capacity,Air+20);}
            return;
        }
        Charging=0;
        if(!p.wet || !Still(p) || Air<=0 || p.breath<=0 || p.breath>=p.breathMax)
            {still=Pouring=0;return;}
        if(still<12){still++;return;}
        if(Pouring==0)
        {
            Pouring=20;BubbleAge=0;
            Puff=p.Center+new Vector2(p.direction*11,-10);
        }
        if((Pouring&1)==0)
        {
            int inc=Math.Min(Math.Min(2,Air),p.breathMax-p.breath);
            p.breath+=inc;Air-=inc;
        }
        if(--Pouring==0)still=0;
    }

    // Movement samples belong to ticks, not draws. Ignore teleport-sized gaps.
    void Stitch(Player p)
    {
        if(KickAge>=24){sewn=0;return;}
        if(sewn>0 && Vector2.DistanceSquared(p.Center,hem[0])>64*64){sewn=0;KickAge=99;return;}
        for(int k=Math.Min(hem.Length-1,sewn);k>0;k--)hem[k]=hem[k-1];
        hem[0]=p.Center;sewn=Math.Min(sewn+1,hem.Length);
    }
    public override void PostUpdate()
    {
        var p=Player;
        if(!Own(p) || Main.gameMenu || !p.active || p.dead || p.ghost)return;
        if(KickAge<99)KickAge++;
        if(BubbleAge<99)BubbleAge++;
        if(Shuttle || sewn>0)Stitch(p);
        if(kicked && Ground(p))kicked=false;
        if(!Bell)still=Pouring=Charging=0;
        bool atlas=p.HeldItem.ModItem is TideAtlas && Coastal(p);
        if(!Bell && !atlas && !Kit && !HasLamp && !Following && !AtSurf && !Lit && SealAge>=30 &&
           p.HeldItem.ModItem is not DayWhale)return;
        bool quiet=OnFoot(p);
        var w=p.GetModPlayer<WhaleRider>();
        bool calm=quiet && !Ritual(w);
        Breathe(p,calm);
        SurveySea(p,atlas && calm && Dry(p) && !p.controlUseItem && p.itemAnimation==0);
        SurveyLeg(p,w,quiet);
        SendLight(p,calm);
    }
}

// Ocean samples are granted by the host. No timer, kill or button alone
// grants material. A day/night turnover opens the next collecting tide.
// Shared across both coasts, survives a reconnect to this running world,
// and never writes a name, position or clock to the save.
public sealed class StrandLedger : ModSystem
{
    readonly Dictionary<string,int> taken=new(StringComparer.Ordinal);
    bool day,ready;
    void Tide()
    {
        if(!ready || Main.dayTime!=day){taken.Clear();ready=true;day=Main.dayTime;}
    }
    public override void PostUpdateTime()=>Tide();
    public override void ClearWorld(){ready=false;taken.Clear();}
    public override void OnWorldUnload()=>ClearWorld();
    internal int Read(Player p)
    {
        Tide();
        return taken.TryGetValue(p.name,out var bits)?bits:0;
    }
    internal bool Salt(Player p,int band)
    {
        int bits=Read(p);
        if((bits&(1<<band))!=0)return false;
        if(Main.netMode!=NetmodeID.MultiplayerClient)
        {
            int type=EstuaryMap.Material(band);
            int id=p.QuickSpawnItem(p.GetSource_Misc("Aftertides:Surf"),type,1);
            if((uint)id>=Main.maxItems || Main.item[id] is not {active:true} drop || drop.type!=type)return false;
        }
        // On a client this only moves the local clue on to the next action.
        // Inventory, material drops and entitlement all belong to the host.
        taken[p.name]=bits|(1<<band);return true;
    }
}
public sealed partial class FieldJournal
{
    internal int Airborne,Plunge,Ember,SurfKind=-1,SurfAge=99;
    internal Vector2 SurfAt;
    Vector2 launch,lastWet;
    int depth;
    bool touched,braced;
    bool AtSurf=>Airborne+Plunge+Ember>0 || touched || braced || SurfAge<26;
    internal static bool Coastal(Player p)
    {
        var t=p.Center.ToTileCoordinates();
        return WorldGen.InWorld(t.X,t.Y,12)&&t.Y<=Main.worldSurface+24&&WorldGen.oceanDepths(t.X,t.Y);
    }
    void ResetCoast()
    {
        Airborne=Plunge=Ember=depth=0;touched=braced=false;
        SurfAge=99;SurfKind=-1;
    }
    internal string ShoreText()=>ShoreText(out _);
    internal string ShoreText(out string emblem)
    {
        int bits=ModContent.GetInstance<StrandLedger>().Read(Player);
        // The printed emblem always names the action in the same line.
        bool nearWax=!Main.dayTime && (bits&4)==0 && (Ember>0 || (bits&3)==3);
        emblem=Plunge>0 && (bits&2)==0?"BreathMark":nearWax?"SongMark":
            (bits&1)==0?"WindMark":(bits&2)==0?"BreathMark":"SongMark";
        if(Plunge>0 && (bits&2)==0)return depth>=4?
            L("潮肺珠 · 回到水面换气","Breath Vesicle · Surface for air"):
            L("潮肺珠 · 从水面潜下四格","Breath Vesicle · Dive four tiles");
        if(nearWax)return
            L("鲸灯蜡 · 夜里在水边站稳，等灯花亮起","Coldfire Wax · Wait by the water at night");
        if((bits&1)==0)return L("纺风绒 · 拿着图志向前跳三格，落进浪里","Windstitch · Leap three tiles into the surf");
        if((bits&2)==0)return L("潮肺珠 · 手持图志下潜四格，再浮出海面","Breath Vesicle · Dive four tiles, then surface");
        return Main.dayTime?L("入夜后，拿图志站在浪边等鲸灯蜡","After dusk, stand by the surf for Coldfire Wax"):
            L("下次天亮，海边可再拾样","Gather by the surf again after dawn");
    }
    static bool Water(int x,int y)
    {
        var t=Main.tile[x,y];
        return t.LiquidType==LiquidID.Water&&t.LiquidAmount>=80&&DeepReef.Open(x,y);
    }
    // Look for a real surface open to the observer, not a water tile on
    // the far side of a retaining wall or hidden directly under dry feet.
    static bool Strand(Player p)
    {
        var foot=p.Bottom.ToTileCoordinates();
        for(int range=0;range<=3;range++)
        for(int sign=-1;sign<=1;sign+=2)
        for(int d=-2;d<=2;d++)
        {
            int x=foot.X+sign*range,y=foot.Y+d;
            if(!Water(x,y)||Water(x,y-1)||!DeepReef.Open(x,y-1))continue;
            if(!Water(x-1,y)&&!Water(x+1,y)&&!Water(x,y+1))continue;
            // CanHitLine reserves a projectile-wide corridor. A two-step
            // beach slope can block that corridor even when the surface is
            // plainly visible from the eye. Trace the short optical ray
            // through actual open cells instead. No submerged wall bypass.
            Vector2 eye=p.Top+new Vector2(0,5);
            Vector2 sea=new(x*16+8,y*16-8);
            int steps=(int)Ceiling(Vector2.Distance(eye,sea)*.5f);
            bool clear=true;
            for(int n=1;n<=steps;n++)
            {
                var t=Vector2.Lerp(eye,sea,n/(float)steps).ToTileCoordinates();
                if(!DeepReef.Open(t.X,t.Y)){clear=false;break;}
            }
            if(clear)return true;
        }
        return false;
    }
    void SurveySea(Player p,bool allowed)
    {
        if(SurfAge<99)SurfAge++;
        if(!allowed){Airborne=Plunge=Ember=depth=0;touched=braced=false;return;}
        var ledger=ModContent.GetInstance<StrandLedger>();
        int bits=ledger.Read(p);
        void Pick(int k)
        {
            if(!ledger.Salt(p,k))return;
            SurfKind=k;SurfAge=0;SurfAt=p.Center+new Vector2(10*p.direction,k==0?13:-9);
        }
        bool under=p.wet&&Drowning(p);
        var feet=(p.Bottom-new Vector2(0,3)).ToTileCoordinates();
        if((bits&1)==0)
        {
            if(!p.wet && Ground(p)) {braced=true;launch=p.Center;Airborne=0;}
            else if(braced && !p.wet && p.velocity.Y< -1.5f && (p.controlJump||p.justJumped))
            { Airborne=1;braced=false; }
            else if(Airborne>0)
            {
                if(++Airborne>68 || Vector2.DistanceSquared(p.Center,launch)>32*32*256)Airborne=0;
                else if(p.wet)
                {
                    if(p.velocity.Y>=0 && Abs(p.Center.X-launch.X)>=48 &&
                        (Water(feet.X,feet.Y)||Water(feet.X,feet.Y+1)))Pick(0);
                    Airborne=0;
                }
            }
            else braced=false;
        }
        if((bits&2)==0)
        {
            if(under)
            {
                if(!touched)
                {
                    var head=(p.Top+new Vector2(0,5)).ToTileCoordinates();
                    // An observation starts at the air/water boundary, never
                    // from switching the hotbar in an already flooded cave.
                    if(Water(head.X,head.Y-1) && Water(head.X,head.Y-2))return;
                    touched=true;lastWet=p.Top;Plunge=depth=0;
                }
                depth=Math.Max(depth,(int)((p.Top.Y-lastWet.Y)/16));
                Plunge=Math.Min(900,Plunge+1);
            }
            else if(touched)
            {
                if(depth>=4 && Plunge is >=12 and <900 &&
                    Vector2.DistanceSquared(lastWet,p.Top)<44*44*256)Pick(1);
                touched=false;Plunge=depth=0;
            }
        }
        if((bits&4)==0 && !Main.dayTime && !under && Still(p) && Ground(p) && Strand(p))
        {
            if(++Ember>=90){Pick(2);Ember=0;}
        }
        else Ember=0;
    }
}

// Survey features on the real shelf, not new coordinates in the save.
// Each eye is an alternative. Keep a fallback only where the world really
// has no second feature; unloaded multiplayer sections aren't proof of loss.
public sealed partial class DeepReef
{
    internal static bool Ear(Point p,int leg)
    {
        if(!HostChart||!Present||!Chorus||!NPC.downedMoonlord)return false;
        if(leg==0)return Aim(p,0).Y<Midpoint.Y*16 && HasPod(p);
        if(leg==1)
        {
            if(!Survives(p,1))return false;
            for(int i=1;i<=3;i++)
            {
                var wet=Main.tile[p.X,p.Y+i];
                if(!Open(p.X,p.Y+i)||wet.LiquidType!=LiquidID.Water||wet.LiquidAmount<96)return false;
            }
            return true;
        }
        return false;
    }
    internal static Vector2 Aim(Point p,int leg)=>World(p)-(leg==0?new Vector2(0,66):Vector2.Zero);
    internal static bool Oxbow(Vector2 here,int leg,out Point cell)
    {
        cell=default;
        if(!Chorus||!NPC.downedMoonlord||!HostChart||leg<0||leg>2)return false;
        float best=float.MaxValue;
        if(leg==2)
        {
            foreach(Rectangle r in Wells)
            {
                if(r.Width!=3)continue;
                int x=r.X+1,run=0;
                for(int y=r.Bottom-1;y>=r.Y;y--)
                {
                    var vine=Main.tile[x,y];
                    bool good=vine.HasUnactuatedTile && vine.TileType==TileID.VineRope &&
                        WallBand(x,y)>=0 && Open(x-1,y) && Open(x+1,y);
                    if(!good){run=0;continue;}
                    if(++run<9)continue;
                    Point near=new(x,y+6);
                    float d=Vector2.DistanceSquared(here,World(near));
                    if(d<best){cell=near;best=d;}
                    break;
                }
            }
        }
        else
        {
            var group=Tracks[leg];
            bool sidePool=false;
            for(int i=1;i<group.Count;i++)
            {
                var p=group[i];
                if(!Ear(p,leg))continue;
                // Distinguish a different pool from a second opening in
                // the pearl's own basin. Keep the latter as a fallback on
                // one-pool or heavily excavated shores.
                bool side=leg==1 && (Math.Abs(p.X-group[0].X)>31 || Math.Abs(p.Y-group[0].Y)>=7);
                if(side && !sidePool){sidePool=true;best=float.MaxValue;}
                else if(!side && sidePool)continue;
                float d=Vector2.DistanceSquared(here,Aim(p,leg));
                if(d<best){best=d;cell=p;}
            }
            if(best==float.MaxValue && group.Count>0 && (group.Count==1||Main.netMode!=NetmodeID.MultiplayerClient)
               && Ear(group[0],leg))cell=group[0];
        }
        return cell!=default;
    }
}

public sealed partial class FieldJournal
{
    internal int Witnessed,SealAge=99,SealLeg;
    internal Vector2 SealAt;
    int swim;
    float startRise;
    Point shaft;
    Guid copiedFrom;
    const string Heard="daywhale.v1";
    const string Book="daywhale.coast";
    Guid Coast=>Main.ActiveWorldFileData?.UniqueId??Guid.Empty;
    // This log grants only the reader's own backtrack marker. It never
    // replaces DeepReef.Answer and grants no materials or passive bonuses.
    public override void SaveData(TagCompound tag)
    {
        if(Witnessed<=0)return;
        tag[Heard]=(byte)(Witnessed&7);
        if(Witnessed!=7)tag[Book]=copiedFrom.ToString("N");
    }
    public override void LoadData(TagCompound tag)
    {
        Witnessed=0;copiedFrom=Guid.Empty;
        if(!tag.ContainsKey(Heard) || tag[Heard] is not byte bits || bits>7)return;
        if(bits==7){Witnessed=7;return;}
        if(tag.ContainsKey(Book) && tag[Book] is string name && Guid.TryParseExact(name,"N",out copiedFrom))
            Witnessed=bits;
    }
    void OpenSurvey()
    {
        if(Witnessed!=7 && copiedFrom!=Coast)Witnessed=0;
        copiedFrom=Coast;
    }
    bool Listening=>Kit && Witnessed!=7 && DeepReef.HostChart && DeepReef.Chorus && NPC.downedMoonlord &&
        Player.HasItem(ModContent.ItemType<DayWhale>());
    internal static string Lesson(int leg)=>leg switch {
        0=>L("跳起碰到这颗风种","Leap into this windseed"),
        1=>L("从水下游到蓝钟旁换气","Surface by this blue bell"),
        _=>L("暂卸翅膀，贴亮藤按住跳跃升四格","Stow wings. Hold jump by the vine and rise four tiles")
    };
    internal int Choose(out Vector2 dest)
    {
        dest=default;int result=-1;
        float least=float.MaxValue;
        for(int i=0;i<3;i++)
        {
            if((Witnessed&(1<<i))!=0||!DeepReef.Oxbow(Player.Center,i,out Point mark))continue;
            var spot=DeepReef.Aim(mark,i);
            float d=Vector2.DistanceSquared(Player.Center,spot);
            if(d<least){dest=spot;result=i;least=d;}
        }
        return result;
    }
    internal string Legend(bool whale)
    {
        if(whale && Witnessed==7)return mode switch {
            1=>L("正在记路 · 再用一次，开始沿原路返航","Recording. Use again to follow the route home"),
            2 when LostTurn(out var bend)=>BearingNote(bend),
            2=>L("循鱼折返 · 再用一次收线","Follow the fish back. Use again to put the line away"),
            _=>L("寻迹已全 · 在干地使用，记下这趟路","All three sounds found. Use on dry ground to start a trail")
        };
        if(!DeepReef.HostChart)return L("正在等这片海的图记","Waiting for this world's chart");
        if(!DeepReef.Chorus||!NPC.downedMoonlord)
            return L("需要在有倒海层的世界听完三声鲸歌","Listen to all three ribs in a world with a Downsea");
        if(!whale)return L("停在图标上读线索；挖掉栖地后标记会消失","Hover to read a clue. Lost habitats lose their marks");
        if(!Kit)return L("装备返潮匣，再带着鲸歌寻迹","Equip the Seam Case and carry the whale");
        int leg=Choose(out _);
        int n=(Witnessed&1)+((Witnessed>>1)&1)+((Witnessed>>2)&1);
        string next=leg<0 ? L("去倒海层查看尚存的支路","Look for surviving branches in the Downsea"):Lesson(leg);
        if(leg==0)
        {
            var rider=Player.GetModPlayer<WhaleRider>();
            if(rider.Wind)next=L("卸下翅膀，下落再跳，先展开旧风种","Stow wings. Jump while falling to use your seed");
            else if(!rider.CanPick)next=L("等琥珀芽再亮起来，跳起接种","Wait for the seed to light up before leaping");
        }
        return L($"听见 {n}/3 · ","Heard "+n+"/3 · ")+next;
    }
    void Witness(int leg,Vector2 spot)
    {
        if((Witnessed&(1<<leg))!=0)return;
        Witnessed|=1<<leg;copiedFrom=Coast;
        SealAt=spot;SealAge=0;SealLeg=leg;
        if(Witnessed==7)Notice(L("鲸歌成篇 · 在干地使用白昼鲸歌记路","Song complete. Use the whale on dry ground"));
        else Notice(leg switch {
            0=>L("记下风种张开的一声","A seed unfurling"),
            1=>L("记下第一口空气","A first breath"),
            _=>L("记下藤井的回流","A vine running upstream")
        });
    }
    void SurveyLeg(Player p,WhaleRider w,bool quiet)
    {
        if(SealAge<99)SealAge++;
        if(!Own(p))return;
        if(Following)Follow(p);
        if(!quiet || !Listening || !DeepReef.Extent.Contains(p.Center.ToTileCoordinates()))
            {swim=0;shaft=default;return;}
        if((Witnessed&1)==0 && w.Wind && w.FlashAge<=1 && w.Tone==0 &&
            DeepReef.Oxbow(p.Center,0,out var root))
        {
            var bud=DeepReef.Aim(root,0);
            if(Vector2.DistanceSquared(bud,w.Echo)<4 && Vector2.DistanceSquared(p.Center,bud)<48*48)Witness(0,bud);
        }
        if((Witnessed&2)==0 && Dry(p))
        {
            if(p.wet&&Drowning(p))swim=Math.Min(swim+1,12);
            else
            {
                if(swim>=6 && DeepReef.Oxbow(p.Top,1,out var bell))
                {
                    var gap=p.Top-DeepReef.World(bell);
                    if(Abs(gap.X)<46 && Abs(gap.Y)<40)Witness(1,DeepReef.World(bell));
                }
                swim=0;
            }
        }
        else swim=0;
        if((Witnessed&4)==0 && w.Driven && p.velocity.Y<0)
        {
            Point cell=p.Center.ToTileCoordinates();
            if(shaft==default || Abs(cell.X-shaft.X)>1 || Abs(cell.Y-shaft.Y)>2)
                startRise=p.Center.Y;
            shaft=cell;
            if(startRise-p.Center.Y>=64 && DeepReef.Current(cell.X,cell.Y))Witness(2,p.Center);
        }
        else shaft=default;
    }

    // Backtracking is literal: keep the bends of the path that the player
    // walked. Crossing a wall, a large teleport or a gap cannot fabricate
    // a shortcut. This scratch line is not saved and has no collision power.
    const int SailLimit=4096;
    readonly List<Vector2> trip=new();
    internal int mode;
    bool Following=>mode!=0;
    Vector2 lastFoot;
    void CloseSurvey(){swim=0;shaft=default;SealAge=99;StopLine();}
    void StopLine(){trip.Clear();mode=0;lastFoot=default;}
    void Notice(string s)
    {
        if(Local(Player))Main.NewText(s,new Color(172,239,219));
    }
    internal void TurnPage()
    {
        var p=Player;
        if(Witnessed!=7){Notice(Legend(true));return;}
        if(mode==0)
        {
            if(!Ground(p)||p.wet){Notice(L("先在干地站稳","Stand on dry ground first"));return;}
            mode=1;trip.Add(p.Center);lastFoot=p.Center;
            Notice(L("落下船锚 · 回头时再用一次","Anchor set. Use again when you turn back"));return;
        }
        if(mode==1 && trip.Count>=3)
        {
            mode=2;Notice(L("循着灯鱼沿原路回去","Follow the lanternfish back"));return;
        }
        StopLine();Notice(L("收好航线","Line packed away"));
    }
    static bool Visible(Player p,Vector2 where)=>Collision.CanHitLine(p.Center-new Vector2(2),4,4,where-new Vector2(2),4,4);
    bool Marker(out Vector2 eye)
    {
        eye=default;
        if(mode!=2||trip.Count==0)return false;
        for(int n=trip.Count-1;n>=Math.Max(0,trip.Count-6);n--)
        {
            var f=trip[n];
            if(Vector2.DistanceSquared(f,Player.Center)>100*100||!Visible(Player,f))break;
            eye=f;
        }
        return eye!=default;
    }
    // The player may back up, miss a turn or close a passage while
    // mining. Do not send a fish through the intervening wall. The map
    // remembers the actual last bend, including with no reef in this world.
    internal bool LostTurn(out Vector2 bend)
    {
        bend=mode==2 && trip.Count>0?trip[^1]:default;
        return bend!=default && !Marker(out _);
    }
    internal string BearingNote(Vector2 bend)
    {
        var gap=(bend-Player.Center)/16;
        int x=(int)Round(Abs(gap.X)),y=(int)Round(Abs(gap.Y));
        string xx=x<1?"":gap.X<0?L($"左{x}格",$"{x} left"):L($"右{x}格",$"{x} right");
        string yy=y<1?"":gap.Y<0?L($"上{y}格",$"{y} up"):L($"下{y}格",$"{y} down");
        string distance=(xx+" "+yy).Trim();
        return L($"上一处足迹在{distance} · 绕回去接线",$"Last turn: {distance}. Rejoin it around the obstacle");
    }
    void Follow(Player p)
    {
        if(!p.HasItem(ModContent.ItemType<DayWhale>()) || Vector2.DistanceSquared(p.Center,lastFoot)>96*96)
        {
            StopLine();Notice(L("航迹中断，站稳后可以重新记路","Trail lost. Start a fresh one on dry ground"));return;
        }
        lastFoot=p.Center;
        if(mode==1)
        {
            if(Vector2.DistanceSquared(p.Center,trip[^1])<18*18)return;
            trip.Add(p.Center);
            if(trip.Count==SailLimit)
            {
                mode=2;
                Notice(L("卷轴已满，灯鱼开始引路","Scroll full. The fish will lead you back"));
            }
            return;
        }
        // A self-crossing only unwinds the most recent bend. Reaching the
        // home marker finishes even if a minor detour skipped a few feet.
        if(Vector2.DistanceSquared(p.Center,trip[0])<22*22 && Visible(p,trip[0]))
        {
            StopLine();Notice(L("回到落锚的地方","Back at your anchor"));return;
        }
        int cut=trip.Count;
        for(int j=trip.Count-1;j>0&&j>=trip.Count-7;j--)
        {
            var f=trip[j];
            if(Vector2.DistanceSquared(f,p.Center)<28*28&&Visible(p,f))cut=j;
        }
        if(cut<trip.Count)trip.RemoveRange(cut,trip.Count-cut);
    }
}
