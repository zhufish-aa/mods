using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ModLoader;
using Terraria.UI;
using WeaponLab;
using Aftertides;
using Terraria.ID;

namespace WeaponLabCheck;

public sealed class WeaponLabCheck : Mod {}
public sealed class InputProbe : ModPlayer
{
    public override bool PreItemCheck()
    {
        if(Probe.Shooting && Player.whoAmI==Main.myPlayer){
            Player.controlUseItem=true;
            Player.mouseInterface=false;
            PlayerInput.Triggers.Current.MouseLeft=true;
            Main.mouseX=Main.screenWidth/2+260;
            Main.mouseY=Main.screenHeight/2-20;
            Main.mouseLeft=true;
        }
        return true;
    }
}
public sealed class HitProbe : GlobalProjectile
{
    public override void OnHitNPC(Projectile projectile,NPC target,NPC.HitInfo hit,int damageDone)
    {
        if(target.ModNPC is PracticeBuoy)Probe.Hits++;
    }
}
public sealed class Probe : ModSystem
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static string Root=>Environment.GetEnvironmentVariable("AT_WEAPON_LAB");
    public static bool Shooting;
    public static int Hits;
    Room room;
    bool active;
    int frame=-1;
    int clicks;
    int captured=-1;
    ulong lastTick;
    readonly HashSet<int> equipped=new();
    Item original;
    readonly HashSet<int> bosses=new();
    T Get<T>(string name)=>(T)typeof(Room).GetField(name,Flags).GetValue(room);
    bool Open=>(bool)typeof(Room).GetProperty("Open",Flags).GetValue(room);
    bool Invincible=>(bool)typeof(Room).GetProperty("Invincible",Flags).GetValue(room);
    void CheckHit(bool expected)
    {
        Player p=Main.LocalPlayer;
        Require(Invincible==expected,"Invincibility switch mismatch");
        // Exclude vanilla respawn and post-hit immunity from both measurements.
        p.immune=false;p.immuneTime=0;Array.Clear(p.hurtCooldowns);
        int before=p.statLife;
        p.Hurt(PlayerDeathReason.ByOther(0),35,0,dodgeable:false);
        Console.WriteLine($"INVINCIBLE={Invincible} hit=35 hp={before}->{p.statLife}");
        Require(expected?p.statLife==before:p.statLife<before,"Unexpected damage");
    }
    public override void PostWorldLoad()
    {
        active=!Main.dedServ && Environment.GetEnvironmentVariable("AT_WEAPON_CHECK")=="1" &&
            Path.GetFullPath(Main.SavePath).TrimEnd('\\','/').Equals(Root,StringComparison.OrdinalIgnoreCase);
        if(!active)return;
        room=ModContent.GetInstance<Room>();
        Main.OnPostDraw+=Capture;
    }
    public override void Unload(){Main.OnPostDraw-=Capture;}
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if(!active)return;
        int i=layers.FindIndex(x=>x.Name=="WeaponLab: Arsenal");
        if(i<0)return;
        // tML resets UI mouse coordinates at every layer boundary. Drive the real
        // draw delegate in the same UI layer, after the zoom transform.
        var draw=typeof(Room).GetMethod("Draw",Flags).CreateDelegate<Func<bool>>(room);
        layers[i]=new LegacyGameInterfaceLayer("WeaponLabCheck: Input",()=>{
            var keys=Main.keyState;
            try{return Inject() && draw();}
            finally{Main.keyState=keys;}
        },InterfaceScaleType.UI);
    }
    static void Require(bool ok,string reason){if(!ok)throw new Exception(reason);}
    void Press(Keys key)
    {
        var keys=Main.keyState;
        Main.keyState=new KeyboardState(key);
        room.UpdateUI(new GameTime());
        Main.keyState=keys;
        room.UpdateUI(new GameTime());
    }
    void Click(int x,int y)
    {
        float z=Get<float>("scale");
        Main.mouseX=Get<int>("x0")+(int)(x*z);
        Main.mouseY=Get<int>("y0")+(int)(y*z);
        Main.mouseLeft=true;
        clicks++;
    }
    void CheckGear(int i)
    {
        var p=Main.LocalPlayer;
        for(int part=0;part<3;part++){
            int type=i>=80?RavelDress.Piece(i%4,part):Wardrobe.Piece(i/4,i%4,part);
            Require(p.armor[part].type==type,$"Wrong armor {i+1} part {part} {p.armor[part].Name}");
        }
        Require(p.armor[0].ModItem.IsArmorSet(p.armor[0],p.armor[1],p.armor[2]),"Armor bonus missing");
        Require(!string.IsNullOrEmpty(p.setBonus),"Actual player set bonus missing");
        Require(p.armor.Skip(3).Take(5).All(x=>x.accessory),"Missing accessory");
        Require(p.armor[3].type==(i>=80?RavelDress.Charm(i%4):JewelBook.For(i/4,i%4)),"Wrong jewel");
        Require(p.armor[4].ModItem is WakeCharm charm && charm.School==i%4,"Wrong class charm");
        Require(p.inventory.Contains(original),"Previous helmet lost");
    }
    void CheckOpponents(int step)
    {
        var choices=Get<NPC[]>("opponents");
        // Keep Rimehart in the world through the intro and into active combat.
        const int hold=5*24+8;
        if(step>=hold && step<hold+180){
            if(step==hold+150){
                var boss=Get<ModNPC>("encounter").NPC;
                var p=Main.LocalPlayer;
                Require(boss.HasValidTarget && boss.target==p.whoAmI,"Boss lost its target");
                p.immune=false;p.immuneTime=0;Array.Clear(p.hurtCooldowns);
                p.Hurt(PlayerDeathReason.ByNPC(boss.whoAmI),10000,1,dodgeable:false);
                Require(!p.dead && p.statLife==p.statLifeMax2,"Lethal damage bypassed immunity");
                Console.WriteLine($"BOSS HIT PASS {boss.TypeName} damage=10000 hp={p.statLife}");
            }
            return;
        }
        if(step>=hold+180)step-=180;
        int index=step/24, phase=step%24;
        if(index==choices.Length){
            Require(bosses.Count==21 && Hits>0,"Incomplete opponent coverage");
            Console.WriteLine($"WEAPON CHECK PASSED weapons={equipped.Count} loadouts=84 bosses={bosses.Count} hits={Hits} clicks={clicks}");
            Environment.Exit(0);
            return;
        }
        if(phase==0 && !Open){
            if(index==0){Press(Keys.F6);Click(427,38);}
            else Press(Keys.F8);
        }
        if(phase==2){
            Require(Open && Get<bool>("showingBosses"),"Boss chooser did not open");
            Click(146+index%3*319,149+index/3*60);
        }
        if(phase==15){
            var n=Get<ModNPC>("encounter");
            Require(!Open && n!=null && n.NPC.active && n.Type==choices[index].type,"Missing boss "+index);
            Require(!Main.npc.Any(x=>x.active && x.ModNPC is PracticeBuoy),"Target stole aggro");
            if(n is Whalebinder whale)Require(Main.npc.Count(x=>x.active && x.ModNPC is WhalebinderSpine)==whale.SegmentCount,"Body incomplete");
            else Require(n.NPC.ai[0]!=0,"Boss did not execute AI");
            if(index==5)Require(n.NPC.ai[0]>0,"Rimehart did not finish intro");
            Console.WriteLine($"BOSS PASS {index+1} {n.Name} life={n.NPC.life} tick={n.NPC.ai[0]}");
            bosses.Add(n.Type);
            Press(Keys.F8);
        }
        if(phase==17)Click(120,149);
        if(phase==19){
            Require(Open && Get<ModNPC>("encounter")?.Type==choices[index].type,"Duplicate boss allowed");
            Click(230,591);
        }
        if(phase==22){
            Require(!Main.npc.Any(x=>x.active && x.ModNPC is TideLord or Whalebinder or WhalebinderSpine),"Boss cleanup failed");
            Require(Main.npc.Any(x=>x.active && x.ModNPC is PracticeBuoy),"Target did not return");
        }
    }
    bool Inject()
    {
        try{
            if(frame>=0 && lastTick==Main.GameUpdateCount)return true;
            lastTick=Main.GameUpdateCount;
            frame++;
            if(Shooting && frame%4==0){
                var p=Main.LocalPlayer;
                Console.WriteLine($"ATTACK {frame} held={p.HeldItem.Name} anim={p.itemAnimation} use={p.controlUseItem} release={p.releaseUseItem} disabled={Main.blockInput} mana={p.statMana} shots={Main.projectile.Count(t=>t.active && t.friendly)}");
            }
            Main.mouseLeft=Main.mouseRight=false;
            if(frame==8) {
                Require(Open,$"Picker not open. pending={Get<bool>("pending")} active={Main.LocalPlayer.active} dead={Main.LocalPlayer.dead} chat={Main.drawingPlayerChat} map={Main.mapFullscreen}");
                var entries=Get<System.Collections.IList>("all");
                Console.WriteLine($"CATALOG {entries.Count} weapons; language={Terraria.Localization.Language.ActiveCulture.Name}");
                foreach(object e in entries){
                    Item item=(Item)e.GetType().GetProperty("Item").GetValue(e);
                    Console.WriteLine($"CATALOG {item.ModItem.Name} {item.Name}");
                }
            }
            if(frame==10)Click(408,94);
            if(frame==12)Require(Get<int>("filter")==3,"magic tab failed");
            if(frame==14)Click(56,94);
            if(frame==16)Click(295,587);
            if(frame==18)Require(Get<int>("page")==1,"next page failed");
            if(frame==20)Click(66,587);
            if(frame==22)Click(654,94);
            if(frame==24){
                Require(Get<bool>("editing"),"search input not focused");
                Press(Keys.G);
                Require(Invincible,"Typing in search toggled invincibility");
                typeof(Room).GetField("query",Flags).SetValue(room,"绯棘");
                typeof(Room).GetMethod("Refresh",Flags).Invoke(room,null);
            }
            if(frame==27)Click(94,153);
            if(frame==29){
                Require(!Open && Main.LocalPlayer.HeldItem.ModItem?.Name=="MantleCup","search or equip failed");
                Console.WriteLine("SEARCH PASS " + Main.LocalPlayer.HeldItem.Name);
                Shooting=true;
            }
            if(frame==64)Shooting=false;
            if(frame==68){CheckHit(true);Press(Keys.F6);}
            if(frame==70)Click(497,36);
            if(frame==72){CheckHit(false);Press(Keys.F6);}
            if(frame==76)Press(Keys.G);
            if(frame==78){
                CheckHit(true);
                var p=Main.LocalPlayer;
                Require(p.statLife==p.statLifeMax2,"Missing heal on enabling");
                p.statLife=0;
                p.KillMe(PlayerDeathReason.ByOther(0),10000,0);
                Require(!p.dead && p.statLife==p.statLifeMax2,"Direct kill guard failed");
                p.AddBuff(BuffID.OnFire,80);
                p.breath=5;
            }
            if(frame==98){
                var p=Main.LocalPlayer;
                Require(p.statLife==p.statLifeMax2 && p.breath==p.breathMax,"Environment damage check failed");
                p.ClearBuff(BuffID.OnFire);
                Console.WriteLine("ENVIRONMENT AND DIRECT KILL PASS");
            }
            if(frame==101) {
                var buoy=Get<NPC>("target");
                var before=buoy.Center;
                Main.LocalPlayer.mouseInterface=false;
                Main.mouseX=Main.screenWidth/2-140;
                Main.mouseY=Main.screenHeight/2-70;
                var expected=Main.MouseWorld;
                Press(Keys.F7);
                Require(buoy.Center==expected && before!=expected,"F7 failed to reposition buoy");
                Console.WriteLine("F7 PASS");
            }
            if(frame==105){
                Main.LocalPlayer.armor[0]=original=new Item(ItemID.CopperHelmet);
                for(int i=0;i<50;i++)
                    if(Main.LocalPlayer.inventory[i].IsAir)Main.LocalPlayer.inventory[i]=new Item(ItemID.DirtBlock);
                Press(Keys.F6);
            }
            if(frame==107)Click(252,36);
            if(frame==109){
                Require(Open && Main.LocalPlayer.armor[0]==original && Get<string>("status").Contains("空位"),"Full inventory lost original helmet");
                for(int i=0;i<50;i++)
                    if(Main.LocalPlayer.inventory[i].type==ItemID.DirtBlock)Main.LocalPlayer.inventory[i].TurnToAir();
                Console.WriteLine("FULL INVENTORY PASS");
            }
            if(frame==112)Click(252,36);
            if(frame==115){
                Require(!Open && Main.LocalPlayer.HeldItem.ModItem is MantleCup,"Fit lost current weapon");
                CheckGear(18);
                Console.WriteLine("FIT HELD PASS");
            }
            if(frame==125){
                Console.WriteLine($"HITS {Hits}");
                Press(Keys.F6);
                Require(Open,"F6 failed");
            }
            if(frame==127)Click(947,90);
            if(frame==129)Click(626,32);
            if(frame>=130){
                if(frame==130)Require(!(bool)typeof(Room).GetProperty("Supplies",Flags).GetValue(room),"supplies toggle failed");
                int n=Get<System.Collections.IList>("all").Count;
                int index=(frame-130)/4, phase=(frame-130)%4;
                if(index>=n){
                    Require(equipped.Count==n,$"Distinct weapons {equipped.Count} expected {n}");
                    Require(Hits>0,"No real attack hit the target");
                    CheckOpponents(frame-130-n*4);
                }
                else if(phase==0){
                    if(!Open)Press(Keys.F6);
                    Require(Open,"Failed to reopen at "+index);
                    if(Get<int>("page")!=index/24)Click(280,584);
                }
                else if(phase==2){
                    Main.keyState=new KeyboardState(Keys.LeftShift);
                    Click(112+index%4*239,155+index%24/4*70);
                }
                else if(phase==3){
                    var item=Main.LocalPlayer.HeldItem;
                    Require(!Open && item.ModItem!=null,"Failed to equip index "+index);
                    CheckGear(index);
                    if(index==16)Require(item.ModItem.Name=="LavaFang","slot 17 mismatch");
                    if(index==18)Require(item.ModItem.Name=="MantleCup","slot 19 mismatch");
                    if(index==81)Require(Main.LocalPlayer.inventory.Any(x=>x.ammo==Terraria.ID.AmmoID.Arrow),"arrows missing");
                    equipped.Add(item.type);
                }
            }
        }catch(Exception e){Console.WriteLine($"CHECK FAILED frame={frame} {e}");Environment.Exit(3);}
        return true;
    }
    void Capture(GameTime time)
    {
        if(!active || Main.gameMenu || captured==frame)return;
        captured=frame;
        if(frame<0 && Main.LocalPlayer.active && Main.GameUpdateCount%120==0)Console.WriteLine("Waiting for panel");
        if(frame is not (8 or 12 or 18 or 25 or 33 or 35 or 36 or 38 or 42 or 48 or 54 or 60 or 74 or 93 or 115 or 376 or 466 or 476 or 482 or 721 or 764 or 1064 or 1136))return;
        var g=Main.instance.GraphicsDevice;
        int w=g.PresentationParameters.BackBufferWidth,h=g.PresentationParameters.BackBufferHeight;
        Color[] data=new Color[w*h];
        g.GetBackBufferData(data);
        using var image=new Texture2D(g,w,h);
        image.SetData(data);
        using var output=File.Create(Path.Combine(Root,$"test-{frame}.png"));
        image.SaveAsPng(output,w,h);
    }
}
