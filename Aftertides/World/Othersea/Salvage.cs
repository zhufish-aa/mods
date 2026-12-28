using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.Atlas;
using static Aftertides.Othersea;

namespace Aftertides;

public sealed class GlassSextant : ModItem
{
    public override string Texture=>"Aftertides/Assets/Othersea/Sextant";
    public override void SetDefaults(){
        Item.width=36;Item.height=36;Item.rare=ItemRarityID.LightPurple;Item.value=Item.sellPrice(gold:2);
    }
    public override void AddRecipes()=>CreateRecipe().AddIngredient<WindowGlass>(6).AddIngredient(ItemID.FallenStar,2)
        .AddTile(TileID.WorkBenches).Register();
}

public sealed class WindPennon : ModItem
{
    public override string Texture=>"Aftertides/Assets/Othersea/Pennon";
    public override void SetDefaults(){
        Item.width=38;Item.height=44;Item.rare=ItemRarityID.Red;Item.value=Item.sellPrice(gold:6);Item.accessory=true;
    }
    public override void UpdateAccessory(Player p,bool hideVisual){
        p.wingTimeMax+=50;p.jumpSpeedBoost+=1.25f;p.noFallDmg=true;
        p.GetModPlayer<Lightkeeper>().Sail=true;
    }
    public override void AddRecipes()=>CreateRecipe().AddIngredient<WindowGlass>(14).AddIngredient<OctaveInk>(6)
        .AddIngredient(ItemID.SoulofFlight,10).AddTile(TileID.MythrilAnvil).Register();
}

public sealed class OtherseaSoundscape : ModSceneEffect
{
    public override SceneEffectPriority Priority=>SceneEffectPriority.BiomeHigh;
    public override float GetWeight(Player p)=>.98f;
    public override bool IsSceneEffectActive(Player p)=>Active&&!Reflection.Here&&!Main.dedServ&&!Main.gameMenu&&
        !Crossing.Running&&!Busy()&&!ModContent.GetInstance<Songbook>().IsSceneEffectActive(p);
    public override int Music {
        get {
            if(Main.dedServ||Main.gameMenu||Main.myPlayer>=Main.maxPlayers)return -1;
            var y=Main.LocalPlayer.Center.Y/16;
            return MusicLoader.GetMusicSlot(Mod,y<480?"Music/InverseSea":y>920?"Music/InverseWhale":"Music/DriftReef");
        }
    }
}

public sealed partial class Othersea
{
    internal static int Opened;
    internal static bool Claimed(int i)=>(uint)i<Ports.Length&&(Opened&(1<<i))!=0;
    internal static int Caches=>System.Numerics.BitOperations.PopCount((uint)Opened);
    internal static Vector2 Vault(int i){
        var a=Ports[i];return a.Floor+new Vector2(-a.Side*(12+a.Leading*4)*16,62*16-21);
    }
    internal const int BeaconRadius=174,VaultReach=92;
    // Stand on the far side, clear of both the portable lamp and the loot.
    // A snapped beacon is reachable from the coffer even after it opens.
    static Vector2 Stand(int i,int side)=>Vault(i)+new Vector2(60*side,-22);
    internal static bool CanRetrieve(Vector2 from,Vector2 post){
        if(post==default)return false;
        if(Vector2.DistanceSquared(post,from)<86*86)return true;
        if(Reflection.Here)return false;
        for(int i=0;i<Ports.Length;i++){
            if(!NeedsPost(i)||Vector2.DistanceSquared(Vault(i),from)>=VaultReach*VaultReach)continue;
            if(post==Stand(i,1)||post==Stand(i,-1))return true;
        }
        return false;
    }
    internal static bool WithinBeacon(Vector2 post,Vector2 point)
        =>Vector2.DistanceSquared(post,point)<BeaconRadius*BeaconRadius;
    internal static bool NeedsPost(int i)=>Ports[i].Region==1&&i!=End;
    internal static bool Power(int i){
        if(!NeedsPost(i))return true;
        foreach(var post in Posts)if(post!=default&&WithinBeacon(post,Vault(i)))return true;
        return false;
    }
    internal enum Seal { Ready, Opened, Gate, Orchestra, Beacon, Duchess }
    // A lit gate gives access to the local vault. In the deep, a beacon
    // can also light an ordinary gate from below. Never bypass a watch.
    internal static Seal VaultState(int i){
        if(Claimed(i))return Seal.Opened;
        var port=Ports[i];
        bool deep=NeedsPost(i);
        if(!IsLit(i)&&(!deep||port.Kind==Inquiry.Siege))return Seal.Gate;
        if(port.Region==2&&Tier<3)return Seal.Duchess;
        if(deep&&Tier<2)return Seal.Orchestra;
        if(deep&&!Power(i))return Seal.Beacon;
        return Seal.Ready;
    }
    internal static bool SeekingVault(int i)=>IsLit(i)&&VaultState(i) is Seal.Ready or Seal.Beacon;
    internal static Vector2 Shaft(int i){
        var a=Ports[i];
        return a.Floor+new Vector2(a.Side*(24+a.Leading*4)*16,46*16);
    }
    // From the upper landing point to the open shaft, then follow the
    // gallery to the chest. A player already below can use the side door.
    internal static Vector2 Waypoint(int i,Vector2 from){
        if(!SeekingVault(i))return Ports[i].At;
        var shaft=Shaft(i);
        // A travelling player needs headroom below the lowest lintel before
        // turning. Don't send a diver sideways into the shaft wall.
        if(from.Y<shaft.Y-96)return shaft;
        if(from.Y<Vault(i).Y-32){
            if(Math.Abs(from.X-shaft.X)<48)return new Vector2(shaft.X,Vault(i).Y);
            if(from.Y<shaft.Y+10*16)return shaft;
        }
        return Vault(i);
    }
    internal static int NearVault(Vector2 v,float reach){
        for(int i=0;i<Ports.Length;i++)if(!Claimed(i)&&Vector2.DistanceSquared(v,Vault(i))<reach*reach)return i;
        return -1;
    }
    static void Unseal(Player p,int id){
        if(!Bright(Vault(id)))return;
        switch(VaultState(id)){
            case Seal.Gate: Tell(p,Letter.Unlit,id);return;
            case Seal.Orchestra: Tell(p,Letter.Later,id);return;
            case Seal.Beacon: Tell(p,Letter.Latch,id);return;
            case Seal.Duchess: Tell(p,Letter.Moon,id);return;
            case Seal.Ready: break;
            default: return;
        }
        if(!IsLit(id))Light(p,id,fromVault:true);
        Opened|=1<<id;
        Give(p,ModContent.ItemType<WindowGlass>(),5);
        Give(p,Material(id==End||Ports[id].Region==2?3:2),id==End?30:12);
        if(id==0)Give(p,ModContent.ItemType<GlassSextant>(),1);
        if(id==12)Give(p,ModContent.ItemType<WindPennon>(),1);
        if(id==7)Give(p,ItemID.BottomlessBucket,1);
        if(id==End)Give(p,ItemID.RodofDiscord,1);
        Give(p,ItemID.GoldCoin,3);
        Publish();Tell(p,Letter.Vault,id);
    }
    // Each ruin has a lower floor with a side entrance and a roof well.
    // Background art is clipped by the actual lintel. Jump up the shaft
    // from the vault to the open air, even without a pickaxe.
    static void Carve(Mooring a,ushort stone){
        for(int x=-32;x<=48;x++){
            int tx=a.X+x*a.Side;
            int ceiling=55-(int)(2*MathF.Cos((x+15)*.142f));
            if(Math.Abs(x-24-a.Leading*4)<4)ceiling=46;
            for(int y=ceiling;y<62;y++)Main.tile[tx,a.Y+y].ClearTile();
            if(x<=32)for(int y=62;y<=64;y++)Main.tile[tx,a.Y+y].ResetToType(stone);
        }
    }
}

// Protect only authored mechanisms and their landing pads. Their collision
// remains repeatable even if a world is revisited with endgame tools.
public sealed class OtherseaFixtures : GlobalTile
{
    public override bool CanPlace(int i,int j,int type){
        if(!Active)return true;
        if(Reflection.Here)return false;
        foreach(var a in Ports){
            int x=(i-a.X)*a.Side, y=j-a.Y;
            if(y>=-5&&y<1&&x>=-3&&x<=26 || y>=45&&y<62&&x>=-32&&x<=47)return false;
            for(int k=0;k<3;k++){
                var d=a.Offset(k);
                if(Math.Abs(i-a.X-d.X)<3&&Math.Abs(y-d.Y)<5)return false;
            }
        }
        foreach(var q in Islets)if(Math.Abs(i-q.X)<3&&Math.Abs(j-q.Y)<5)return false;
        return true;
    }
}

internal static partial class OtherseaArt
{
    internal static void Crypts(SpriteBatch b,bool old){
        for(int i=0;i<Ports.Length;i++){
            var a=Ports[i];var v=Vault(i)-Main.screenPosition;
            if(!InFrame(v,814))continue;
            Color c=old?Gold:Hue(a.Region);
            // A rusted arcade beyond the hole in the rock.
            for(int q=-1;q<=4;q++){
                Vector2 arch=v+new Vector2(138*a.Side*q,21);
                Landmark(b,arch,1,old,.254f,.49f,q%2==0);
            }
            if(Claimed(i))continue;
            float time=Clock;
            bool dark=NeedsPost(i)&&!Power(i);
            Ink.Haze(b,v,dark?Hue(1):c,dark?.21f:.43f+.13f*MathF.Sin(time*3),62);
            if(old||failed&&Bright(Vault(i))){
                Icon(b,"Cache",v,.96f,0,dark?.57f:1);
                if(dark)Icon(b,"Lamp",v-new Vector2(0,44+2*MathF.Sin(time*2)),.52f,0,.86f);
            }else Ink.Cross(b,v,c,11,.84f,time);
        }
    }
    static void Needle(SpriteBatch b){
        var p=Main.LocalPlayer;
        if(!p.HasItem(ModContent.ItemType<GlassSextant>())||Busy())return;
        int nearby=Nearest(p.Center,1450);
        int bottle=NearBottle(p.Center,float.MaxValue);
        bool vault=nearby>=0&&SeekingVault(nearby);
        if(!vault&&bottle<0)return;
        Vector2 aim=vault?Waypoint(nearby,p.Center):Bottle(bottle);
        var dir=aim-p.Center;
        if(dir.LengthSquared()<(vault&&aim!=Vault(nearby)?28*28:VaultReach*VaultReach))return;
        dir.Normalize();
        var v=p.Center-Main.screenPosition;
        Color c=vault?Gold:Hue(1);
        var tip=v+dir*(78+4*MathF.Sin(Clock*3));
        Ink.Haze(b,tip,c,.52f,26);
        foreach(int d in new[]{1,-1})Ink.Line(b,tip,tip-dir.RotatedBy(.59f*d)*12,2,c);
        Ink.Line(b,tip-dir*6,tip-dir*24,1.6f,Ink.Add(c,.74f));
    }
}
