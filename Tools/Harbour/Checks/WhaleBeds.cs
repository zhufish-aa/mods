using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader.IO;
using Aftertides;
using static Terraria.ModLoader.ModContent;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    // The normal-world route must work with Subworld Library absent.
    static void WhaleBeds(){
        Check(DeepReef.Present,"this seed needs a deep reef");
        var beds=GetInstance<MarrowBeds>();
        T.netMode=NetmodeID.SinglePlayer;
        T.hardMode=NPC.downedMoonlord=true;
        var area=DeepReef.Extent;
        int bone=TileType<WhaleBone>(),ore=TileType<MarrowVein>();
        var before=new int[area.Width,area.Height];
        for(int x=0;x<area.Width;x++)for(int y=0;y<area.Height;y++){
            Tile t=T.tile[x+area.Left,y+area.Top];
            before[x,y]=t.HasTile?t.TileType:-1;
        }
        void Song(bool yes)=>typeof(DeepReef).GetProperty("Chorus",All).SetValue(null,yes);
        void Locked(string name){
            for(int i=0;i<area.Width;i++)beds.PostUpdateWorld();
            var tag=new TagCompound();beds.SaveWorldData(tag);
            Check(tag.Count==0,name);
        }
        Mark(0x3fff);
        Song(false);Locked("Orchestra before chorus");
        typeof(DeepReef).GetProperty("Upwelling",All).SetValue(null,true);
        Call("DeepReef","Answer",true);
        Check(DeepReef.Chorus,"all three original ribs answer");
        Mark(0x1fff);Locked("chorus before Orchestra");
        Mark(0x3fff);
        for(int i=0;i<area.Width;i++)beds.PostUpdateWorld();
        int count=0;Point at=default;
        for(int x=0;x<area.Width;x++)for(int y=0;y<area.Height;y++){
            Tile t=T.tile[x+area.Left,y+area.Top];
            if(before[x,y]==(t.HasTile?t.TileType:-1))continue;
            Check(t.HasTile&&t.TileType==ore&&before[x,y]==bone,"only ossuary rock changes");
            count++;at=new Point(x+area.Left,y+area.Top);
        }
        Log($"Whale beds {area} yield {count} cells");
        Check(count>=23,"enough for one full set, accessory and instrument");
        for(int i=0;i<3;i++)Check((bool)Call("DeepReef","Survives",DeepReef.Rib(i),2),"choir platforms preserved");
        var tag=new TagCompound();beds.SaveWorldData(tag);
        int initial=Loot<AbyssalMarrow>();
        WorldGen.KillTile(at.X,at.Y);
        Check(Loot<AbyssalMarrow>()==initial+1,"harvest in home world");
        beds.ClearWorld();beds.LoadWorldData(tag);
        for(int i=0;i<area.Width;i++)beds.PostUpdateWorld();
        Check(!T.tile[at.X,at.Y].HasTile,"empty after reloading frontier");
        // No subworld is loaded. Blow the horn on an actual bone bed.
        var p=T.player[0]=new Player{active=true,whoAmI=0,name="Siren"};
        T.myPlayer=0;T.gameMenu=false;
        p.inventory[0].SetDefaults(ItemType<WhaleHorn>());
        p.Center=DeepReef.Rib(0).ToVector2()*16-new Vector2(0,24);
        var hunt=GetInstance<Whalesong>();
        Mark(0x1fff);
        Check(!(bool)Call("Whalesong","CanCall",p),"premature horn");
        Mark(0x3fff);
        Check((bool)Call("Whalesong","CanCall",p),"lower Deep Reef accepts horn");
        Call("Whalesong","Request",p);
        int score=0;
        NPC lead=null;
        for(int i=0;i<1590&&lead==null;i++){
            hunt.PostUpdateEverything();
            foreach(var n in T.ActiveNPCs){
                if(n.ModNPC is AbyssShoal school){school.OnKill();score++;n.active=false;}
                if(n.ModNPC is LanternMoray)lead=n;
            }
        }
        Check(score==38&&lead!=null,"home shoals and moray");
        int links=0;
        foreach(var n in T.ActiveNPCs)if(n.ModNPC is MorayScale){
            Check(n.realLife==lead.whoAmI,"spine owner");links++;
        }
        Check(links==8,"articulated hitboxes");
        var moves=new System.Collections.Generic.HashSet<int>();
        int previous=-1,repeat=0,actions=0;
        for(int i=0;i<5500;i++){
            if(i==1450)lead.life=lead.lifeMax/2;
            if(i==3320)lead.life=lead.lifeMax/4;
            lead.UpdateNPC(lead.whoAmI);
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is AbyssCast cast){
                cast.AI();if(cast.ShouldUpdatePosition())q.position+=q.velocity;
                if(--q.timeLeft<=0)q.Kill();
            }
            if(lead.ai[1]!=0)continue;
            int move=(int)lead.ai[0];
            moves.Add(move);
            if(move==2)continue;
            if(move==previous)repeat++;
            actions++;previous=move;
        }
        Check(moves.Count>=12&&actions>=28&&repeat==0,"multiple rotations without repeated opener");
        Log($"Reef: {score} kills, {links} scale links, {actions} casts");
        p.dead=true;
        for(int j=0;j<182;j++)hunt.PostUpdateEverything();
        foreach(var n in T.ActiveNPCs)Check(n.ModNPC is not (MorayScale or LanternMoray),"orphan");
        foreach(var shot in T.ActiveProjectiles)Check(shot.ModProjectile is not AbyssCast,"orphan shot");
        // Run the engine death / drop path on a rematch after a wipe.
        p.dead=false;lead=null;
        Call("Whalesong","Request",p);
        for(int tick=0;tick<1590&&lead==null;tick++){
            hunt.PostUpdateEverything();
            foreach(var n in T.ActiveNPCs){
                if(n.ModNPC is AbyssShoal)Defeat(n);
                if(n.ModNPC is LanternMoray)lead=n;
            }
        }
        Check(lead!=null,"re-summon after wipe");
        int marrow=Count(ItemType<AbyssalMarrow>()),sacs=Count(ItemType<PhosphorSac>());
        Defeat(lead,ItemType<LanternRoe>(),ItemType<RibHeart>(),ItemType<AbyssalMarrow>(),ItemType<PhosphorSac>());
        int a=Count(ItemType<AbyssalMarrow>())-marrow,b=Count(ItemType<PhosphorSac>())-sacs;
        Check(a is >=30 and <=39&&b is >=12 and <=17,"moray guaranteed materials");
        Check((bool)Call("Whalesong","CanCall",p),"victory permits another hunt");
        Log($"Moray loot: light pet, heart, {a} marrow and {b} sacs");
        Log("Real deep reef choir, mineral host, drops and saved frontier passed");
    }
}
