using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Audio;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.GameInput;
using Terraria.GameContent.ItemDropRules;
using Terraria.DataStructures;
using static Aftertides.Atlas;

namespace Aftertides;

public sealed class InnerLantern : ModItem
{
    public override string Texture=>"Aftertides/Assets/Othersea/Lamp";
    public override void SetDefaults(){
        Item.width=26;Item.height=38;Item.rare=ItemRarityID.Cyan;
        Item.useStyle=ItemUseStyleID.HoldUp;Item.useAnimation=Item.useTime=28;
        Item.UseSound=SoundID.Item4;Item.value=0;
    }
    public override void AddRecipes()=>CreateRecipe().AddIngredient(ItemID.Glass,6).AddIngredient(ItemID.Torch,3)
        .AddIngredient(ItemID.FallenStar).AddTile(TileID.WorkBenches).AddCondition(Condition.DownedMoonLord).Register();
    public override void ModifyTooltips(System.Collections.Generic.List<TooltipLine> lines){
        void Tip(string name,string text)=>lines.Add(new TooltipLine(Mod,name,text));
        if(!Othersea.Available){Tip("Library",L("需启用 Subworld Library","Requires Subworld Library"));return;}
        if(!Othersea.Active){
            Tip("Cross",L("左键穿越至现实，海岸右键前往彼岸群岛","Use to cross to the mainland. Right-click at a coast to sail."));
            return;
        }
        string key=Othersea.Bind(Othersea.Touch),book=Othersea.Bind(Othersea.Journal);
        Tip("Inspect",L($"[左键 / {key}] 调查    [上 + {key}] 收放提灯    [{book}] "+(Reflection.Here?"地志":"航海簿"),
            $"[Use / {key}] Inspect    [Up + {key}] Toggle light    [{book}] "+(Reflection.Here?"Habitats":"Logbook")));
        Tip("Return",L("按住下再左键返航","Down + use to return")+(Othersea.Tier>=2?L("    右键收放灯柱","    Right-click to toggle a beacon"):""));
        if(!Reflection.Here)Tip("Sail",L("按住跳跃乘风","Hold jump to sail"));
    }
    public override bool AltFunctionUse(Player player)=>Othersea.Active||NPC.downedMoonlord;
    public override bool? UseItem(Player p){
        if(Main.dedServ||p.whoAmI!=Main.myPlayer)return true;
        if(p.altFunctionUse==2&&Othersea.Active)Othersea.Request(ReachOrder.Moor);
        else if(Othersea.Active&&!p.controlDown)Othersea.Request(p.controlUp?ReachOrder.Shade:ReachOrder.Inspect);
        else Othersea.Cross(p,p.altFunctionUse==2);
        return true;
    }
}

public sealed class WindowGlass : ModItem
{
    public override string Texture=>"Aftertides/Assets/Othersea/Glass";
    public override void SetDefaults(){
        Item.width=24;Item.height=24;Item.maxStack=Item.CommonMaxStack;
        Item.rare=ItemRarityID.LightPurple;Item.value=Item.sellPrice(silver:35);
    }
}

public sealed class SeaOfStars : ModItem
{
    public override string Texture=>"Aftertides/Assets/Othersea/Medal";
    public override void SetDefaults(){
        Item.width=38;Item.height=36;Item.accessory=true;Item.rare=ItemRarityID.Red;
        Item.value=Item.sellPrice(gold:10);
    }
    public override void UpdateAccessory(Player p,bool hideVisual){
        p.GetModPlayer<Lightkeeper>().Awake=true;
        p.noFallDmg=true;p.moveSpeed+=.10f;
    }
    public override void AddRecipes()=>CreateRecipe().AddIngredient<WindowGlass>(16).AddIngredient<HomingQuartz>(6)
        .AddTile(TileID.LunarCraftingStation)
        .AddCondition(new Condition(Terraria.Localization.Language.GetOrRegister("Mods.Aftertides.OtherseaForge"),
            ()=>Othersea.Active&&Othersea.IsLit(Othersea.End))).Register();
}

public sealed class OldRoute : GlobalItem
{
    // An optional way to take an early favourite on the last voyage.
    public override void ModifyWeaponDamage(Item item,Player player,ref StatModifier damage){
        if(item.ModItem is not WakeArt art||!player.GetModPlayer<Lightkeeper>().Awake)return;
        damage*=art.Slot switch {5 or 8 or 12 or 14=>2.8f,18 or 20 or 21 or 30 or 33=>1.72f,_=>1f};
    }
}

public sealed class LampReward : GlobalNPC
{
    // The Bestiary and the actual roll share these mutually exclusive
    // conditions. A second light cannot multiply the bonus again.
    sealed class Exposure(bool lit) : IItemDropRuleCondition
    {
        public bool CanDrop(DropAttemptInfo info)=>!info.IsInSimulation&&!info.npc.SpawnedFromStatue&&
            Othersea.Active&&Othersea.Bright(info.npc.Center)==lit;
        public bool CanShowItemDropInUI()=>true;
        public string GetConditionDescription()=>lit?L("灯光下","In lamplight"):L("暗处","In darkness");
    }
    public override void ModifyNPCLoot(NPC npc,NPCLoot loot){
        if(npc.type==NPCID.MoonLordCore)loot.Add(ItemDropRule.Common(ModContent.ItemType<InnerLantern>()));
        int material=npc.ModNPC switch {
            Forager animal=>Wildlife.Reagent(animal.Kind),
            DuskRay=>Wildlife.Reagent(Wildlife.Species.Skate),
            _=>0
        };
        if(material==0)return;
        loot.Add(ItemDropRule.ByCondition(new Exposure(false),material,4));
        loot.Add(ItemDropRule.ByCondition(new Exposure(true),material,2));
    }
    public override void EditSpawnPool(System.Collections.Generic.IDictionary<int,float> pool,NPCSpawnInfo info)
        =>Wildlife.Populate(pool,info);
    public override void EditSpawnRate(Player player,ref int spawnRate,ref int maxSpawns){
        if(Othersea.Active){spawnRate=420;maxSpawns=3;}
    }
}

public sealed partial class Othersea
{
    internal static bool AtSea(Player p)=>p.Center.X<6200 || p.Center.X>Main.maxTilesX*16-6200;
    internal static void Cross(Player p,bool expedition=false){
        if(Main.dedServ||p.whoAmI!=Main.myPlayer||p.dead)return;
        void Say(string zh,string en)=>Main.NewText(L(zh,en),Gold);
        if(!Available){Say("请启用 Subworld Library 后再渡海。","Enable Subworld Library to sail beyond the seal.");return;}
        if(Busy()||Crossing.Running){Say("先结束战斗或远征。","End the encounter or expedition first.");return;}
        if(Active){Library.Call("Exit");return;}
        if(!NPC.downedMoonlord){Say("月亮还照着这片海。","The moon still watches this sea.");return;}
        if(!HasLamp(p)||expedition&&!AtSea(p)){Say("远航请在任一海岸右键。左键可就地跨界。","Right-click at either coast to sail. Use anywhere to cross.");return;}
        string key=Reflection.WorldKey(Main.maxTilesX,Main.maxTilesY);
        if(!expedition&&key==null){Say("非常规世界尺寸。可前往海岸右键远航。","Custom world size. Right-click at a coast to sail.");return;}
        Reflection.ReturnPoint=!expedition&&Main.netMode==NetmodeID.SinglePlayer?p.Center:default;
        if(Library.Call("Current") is string||Library.Call("Enter",expedition?Address:"Aftertides/"+key) is not true){
            Reflection.ReturnPoint=default;
            Say("先回到自己的世界，再启程。","Return to your home world before sailing.");
        }
    }
    internal static string Bind(ModKeybind key){
        if(Main.dedServ||key==null)return "";
        var keys=key.GetAssignedKeys();
        return keys.Count>0?keys[0]:L("未绑定","Unbound");
    }
}

public sealed class Lightkeeper : ModPlayer
{
    internal int Delay,Focus;
    internal bool Lowered;
    internal bool Awake,Sail;
    int intro,approach=-1;
    bool seen;
    public override void ResetEffects()=>Awake=Sail=false;
    public override void SaveData(TagCompound tag){if(seen)tag["moonbreak"]=true;}
    public override void LoadData(TagCompound tag)=>seen=tag.GetBool("moonbreak");
    public override void OnEnterWorld(){
        Delay=Focus=0;Lowered=false;intro=0;approach=-1;
        if(Player.whoAmI==Main.myPlayer&&!Main.dedServ)OtherseaUI.Reset();
    }
    public override void ProcessTriggers(TriggersSet triggers){
        if(Main.dedServ||Main.drawingPlayerChat||Main.editSign||Main.editChest||Main.gameMenu||Player.dead)return;
        if(!Othersea.Active)return;
        if(TideHud.Reading||SkyRelay.LedgerVisible)return;
        if(Othersea.Journal.JustPressed&&!Main.playerInventory&&!Main.mapFullscreen)OtherseaUI.Toggle();
        if(OtherseaUI.Open||Main.playerInventory||Main.mapFullscreen)return;
        if(!Othersea.Touch.JustPressed)return;
        if(!Othersea.HasLamp(Player))return;
        Othersea.Request(Player.controlUp?ReachOrder.Shade:Player.controlDown?ReachOrder.Moor:ReachOrder.Inspect);
    }
    public override void PreUpdate(){
        if(Delay>0)Delay--;
        if(Othersea.Active){
            if(Reflection.Here&&Reflection.ReturnPoint!=default&&Main.netMode==NetmodeID.SinglePlayer&&Player.whoAmI==Main.myPlayer){
                var origin=Reflection.ReturnPoint;Reflection.ReturnPoint=default;
                // Illuminate the arrival area first. Never teleport into rock.
                Vector2 safe=Player.Center;Player.Center=origin;TwoShores.Refresh();
                // In an excavated void the old coordinates may be hundreds
                // of tiles above the rebuilt ground. Use the new safe spawn.
                for(int d=0;d<=60&&(Reflection.Recovered&Reflection.Rebuilt)==0;d++){
                    var pos=origin-Player.Size*.5f-new Vector2(0,16*d);
                    if(pos.Y<720||Collision.SolidCollision(pos,Player.width,Player.height))continue;
                    if(!Collision.SolidCollision(pos+new Vector2(0,Player.height),Player.width,16*8))continue;
                    safe=pos+Player.Size*.5f;break;
                }
                Player.Center=safe;Player.velocity=Vector2.Zero;Player.fallStart=(int)(safe.Y/16);
                Main.screenPosition=safe-new Vector2(Main.screenWidth/2,Main.screenHeight/2);
            }
            bool raise=!Lowered&&(Player.HeldItem.ModItem is InnerLantern||Player.HeldItem.pick>0&&Othersea.HasLamp(Player))&&Player.velocity.LengthSquared()<1.5f&&!Atlas.Busy();
            Focus=Math.Clamp(Focus+(raise?1:-3),0,78);
        }else{Lowered=false;Focus=0;}
        if(Main.dedServ||Player.whoAmI!=Main.myPlayer||Player.dead)return;
        OtherseaUI.Tick();
        if(!Othersea.Active){
            if(!NPC.downedMoonlord||seen||Atlas.Busy()||++intro<90)return;
            seen=true;OtherseaArt.Revelation=420;
            if(!Othersea.HasLamp(Player))Main.NewText(L("工作台可制作里世提灯。","Craft the lantern at a work bench."),Othersea.Hue(0));
            if(!Othersea.Available)Main.NewText(L("跨界需要启用 Subworld Library。","Enable Subworld Library to travel."),Othersea.Gold);
            return;
        }
        int id=Othersea.Nearest(Player.Center,1150);
        if(id>=0&&id!=approach)OtherseaUI.Arrival(id);
        approach=id;
    }
    public override void PreUpdateMovement(){
        var p=Player;
        if(!Othersea.Active||!p.active||p.dead||p.ghost)return;
        // Air currents between shelves. A player with no wings can also sail
        // vertically. A held jump catches an updraft, down releases it.
        if(!Othersea.HasLamp(p)||p.mount.Active||p.grappling[0]>=0||p.pulley||p.CCed)return;
        p.noFallDmg=true;
        if(Atlas.Busy()||p.gravDir!=1)return;
        if(p.controlJump&&p.controlDown&&(Sail||Reflection.Here||Othersea.Count(2)>=2)){
            p.velocity.Y*=.75f;
            if(Math.Abs(p.velocity.Y)<1)p.velocity.Y=0;
            p.fallStart=(int)(p.position.Y/16);
        }
        if(p.controlJump&&!p.controlDown&&p.Center.Y>1200){
            float speed=Sail||Othersea.Count(1)>=2?15:10;
            if(p.velocity.Y> -speed)p.velocity.Y=MathHelper.Lerp(p.velocity.Y,-speed,.085f);
            p.fallStart=(int)(p.position.Y/16);
        }
        if(p.controlJump&&p.controlRight!=p.controlLeft){
            float wind=(Sail?23:Othersea.Count(0)>=3?18:12)*(p.controlRight?1:-1);
            if(Math.Abs(p.velocity.X)<Math.Abs(wind))p.velocity.X=MathHelper.Lerp(p.velocity.X,wind,.057f);
        }
    }
    public override void PostUpdate(){
        if(!Othersea.Active||Main.dedServ||!Othersea.Shining(Player))return;
        Lighting.AddLight(Othersea.Flame(Player),1f,.67f,.3f);
    }
}
