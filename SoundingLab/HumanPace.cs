using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;

public sealed class LocalHands:ModPlayer {
    public static bool Rig,Sunk;
    public override bool PreKill(double damage,int hitDirection,bool pvp,ref bool playSound,ref bool genGore,ref Terraria.DataStructures.PlayerDeathReason damageSource){
        if(!Rig||Player.whoAmI!=0||string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AFTERTIDES_POST")))return true;
        // A fatal result terminates this fixture as defeat. There is no player file to save in headless mode.
        Sunk=true;Player.statLife=1;return false;
    }
    public override bool PreItemCheck(){if(Rig&&Player.whoAmI==0)T.myPlayer=0;return true;}
    public override void PostItemCheck(){if(Rig&&Player.whoAmI==0)T.myPlayer=255;}
    public static string Chain="";
    public static int Count;
    void Note(string source,Player.HurtInfo info)
    {
        if(!Rig||Player.whoAmI!=0)return;
        Meter.Note(source,info.Damage);
        if(Count++>=10)return;
        Chain+=$" {ScoreHook.tick}:{source}/{info.Damage}";
    }
    public override void OnHitByNPC(NPC npc,Player.HurtInfo info)=>Note("hull",info);
    public override void OnHitByProjectile(Projectile proj,Player.HurtInfo info)
        =>Note(proj.ModProjectile is CantataNote c?c.Voice:proj.ModProjectile is Echo?((EchoMode)(int)proj.ai[1]).ToString():"other"+proj.type,info);
    public override void OnHurt(Player.HurtInfo info) { if(Rig&&Player.whoAmI==0)Console.WriteLine("LIVE dmg "+info.Damage);}
}

public sealed partial class Probe {
    // QA only. Never compiled in the mod itself. We pick one empty strip above spawn, 
    // and build a row of platforms there on the in-memory test world. No saves.
    Vector2 EmptyPier(){
        int x=T.spawnTileX;
        int reach=Environment.GetEnvironmentVariable("AFTERTIDES_EXTEND")=="1"?96:48;
        for(int y=(int)T.worldSurface-22;y>=82;y--){
            bool clear=true;
            for(int j=x-reach;j<=x+reach&&clear;j++)
                for(int k=y-28;k<=y;k++) if(T.tile[j,k].HasTile||T.tile[j,k].LiquidAmount>0){clear=false;break;}
            if(!clear)continue;
            for(int j=x-reach;j<=x+reach;j++){
                var tile=T.tile[j,y];tile.HasTile=true;tile.TileType=TileID.Platforms;tile.TileFrameX=18;tile.TileFrameY=0;
            }
            if(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AFTERTIDES_CRAFT"))){
                for(int dy=7;dy<=28;dy+=7)for(int j=x-reach;j<=x+reach;j++){
                    var tile=T.tile[j,y+dy];if(tile.HasTile||tile.LiquidAmount>0)continue;
                    tile.HasTile=true;tile.TileType=TileID.Platforms;tile.TileFrameX=18;tile.TileFrameY=0;
                }
            }
            return new Vector2(x*16+8,y*16-21);
        }
        throw new Exception("No empty test strip");
    }


    void HumanPace(){
        try{
            T.GameViewMatrix=new Terraria.Graphics.SpriteViewMatrix(device);var home=EmptyPier();
            var collision=typeof(Player).GetMethod("Update_NPCCollision",(System.Reflection.BindingFlags)60)!.CreateDelegate<Action<Player>>();
            var step=ModContent.GetInstance<Voyage>();step.ClearWorld();
            int slot=0;
            if(int.TryParse(Environment.GetEnvironmentVariable("AFTERTIDES_BAY"),out int bay))T.GameMode=Math.Clamp(bay,0,2);
            actor=T.player[slot]=new Player();
            actor.whoAmI=slot;actor.active=true;actor.dead=false;actor.ghost=false;
            for(int j=0;j<T.combatText.Length;j++)T.combatText[j]??=new CombatText();
            Terraria.GameContent.FontAssets.CombatText=new[]{Supply(font),Supply(font)};
            LocalHands.Rig=true;actor.ConsumedLifeCrystals=5;actor.ConsumedManaCrystals=2;
            actor.name="Stowaway";actor.direction=1;actor.Center=home;
            actor.statLife=actor.statLifeMax=actor.statLifeMax2=200;
            actor.statMana=actor.statManaMax=actor.statManaMax2=60;
            actor.inventory[0]=new Item(ModContent.ItemType<TideAtlas>());
            var g=actor.inventory[1]=new Item(ItemID.SilverBow);
            actor.inventory[54]=new Item(ItemID.FrostburnArrow,999);
            actor.armor[0]=new Item(ItemID.SilverHelmet);actor.armor[1]=new Item(ItemID.SilverChainmail);actor.armor[2]=new Item(ItemID.SilverGreaves);
            actor.armor[3]=new Item(ItemID.HermesBoots);actor.armor[4]=new Item(ItemID.CloudinaBottle);
            actor.selectedItem=1;
            T.screenWidth=W;T.screenHeight=H;
            if(Environment.GetEnvironmentVariable("AFTERTIDES_WEAPON") is string spec){WeaponStudio(home,spec);return;}
            string extended=Environment.GetEnvironmentVariable("AFTERTIDES_POST");
            if(extended=="whalebinder"){WhaleAtSea(home,collision);return;}
            if(!String.IsNullOrWhiteSpace(extended)){OpenSea(home,collision,extended);return;}
            Write($"Pier {home} real Player.Update trial, no immune flags/damage scaling/position changes");
            Check((bool)Ask("TryCall",actor,0),"first encounter");
            var n=T.npc.First(n=>n.active && n.ModNPC is TideLord);
            ScoreHook.Reset(n);
            bool completePrologue=Environment.GetEnvironmentVariable("AFTERTIDES_PROLOGUE")=="1";
            using var measure=Meter.Start(Log,$"1.1.0.2.0.{T.GameMode}.101",actor,n);
            paceFilm=System.Environment.GetEnvironmentVariable("AFTERTIDES_INPUT_FILM")=="yes";
            lensPrefix=Environment.GetEnvironmentVariable("AFTERTIDES_LENS");
            spriteLens=!string.IsNullOrEmpty(lensPrefix);
            bool review=Environment.GetEnvironmentVariable("AFTERTIDES_REVIEW")=="1";
            bool riposte=Environment.GetEnvironmentVariable("AFTERTIDES_ECHO")=="1";
            if(riposte){review=paceFilm=spriteLens=false;}
            if(review){paceFilm=true;OpenMovie(lensPrefix+"-Full",60);}
            else if(paceFilm)OpenMovie((lensPrefix??"")+"Motion-A");
            int prevPhase=-1;
            int turn=-1,losses=0,high=0,steps=0,footTicks=0,footDrops=0;
            for(int k=0;k<7200&&n.active&&!actor.dead;k++){
                AdvanceClock(k);ScoreHook.tick=k;
                if(actor.Center.X-home.X<-305)turn=1;
                if(actor.Center.X-home.X>305)turn=-1;
                T.myPlayer=0;
                actor.controlRight=turn>0;
                actor.controlLeft=turn<0;
                actor.controlJump=k%116<18||k%116>=30&&k%116<46;
                actor.controlUseItem=k%3!=0;
                T.screenPosition=actor.Center-new Vector2(W/2,H/2);
                var delta=n.Center-actor.Center;
                var lead=delta+n.velocity*Math.Clamp(delta.Length()/(g.shootSpeed+3),0f,26f);
                T.mouseX=(int)(lead.X+W/2);T.mouseY=(int)(lead.Y+H/2);
                int hp=actor.statLife;
                T.myPlayer=255;actor.Update(slot);
                T.myPlayer=255;
                n.UpdateNPC(n.whoAmI);
                if(completePrologue&&n.ModNPC is TideLord crab){
                    var heel=crab.ReadHeel();if(heel.ground)footTicks++;
                    if(heel.impact>2){
                        footDrops++;
                        Write($"SOLE k={k} foot={n.Bottom.X:F1},{n.Bottom.Y:F1} vx={n.velocity.X:F2} vy={n.velocity.Y:F2} phase={n.ai[1]} a={n.ai[0]-2} impact={heel.impact:F2} charge={heel.contact}");
                    }
                }
                T.myPlayer=0;
                try{T.netMode=NetmodeID.SinglePlayer;collision(actor);}
                finally{T.netMode=NetmodeID.Server;}
                for(int i=0;i<T.maxProjectiles;i++){
                    var p=T.projectile[i];if(!p.active)continue;
                    T.myPlayer=0;
                    if(k<3)Write($"projectile owner={p.owner} name={p.Name} v={p.velocity}");
                    try{if(p.hostile)T.netMode=NetmodeID.SinglePlayer;
                        p.Update(i);
                    }finally{T.netMode=NetmodeID.Server;}
                }
                if(n.active&&(int)n.ai[1]!=prevPhase){prevPhase=(int)n.ai[1];Write($"CUE 01.{prevPhase} {k}");}
                if(!completePrologue&&review&&k==548){FinishMovie();paceFilm=false;Write("REVIEW continuous="+captured+" rate=60");}
                bool cel=spriteLens?(review?k<548&&StudyCel(0,n,k):StudyCel(0,n,k)):k==332||k==942||k==1600||k==1830||k==2150;
                if(cel||paceFilm&&(review||k%2==0)){clipOnly=review&&!cel;ActorTest(n,k);clipOnly=false;}
                measure?.Add(k);
                steps++;
                if(actor.statLife<hp)losses++;
                int up=(int)(home.Y-actor.Center.Y);high=Math.Max(up,high);
                if(k%150==0||actor.statLife<hp||k==31)Write($"t={k} x={actor.Center.X-home.X:F1} y={up} hp={actor.statLife} def={actor.statDefense} ammo={actor.inventory[54].stack} boss={n.life} hits={ScoreHook.hits}");
                Check(Math.Abs(up)<1000,"escaped pier");
            }
            if(paceFilm)FinishMovie();
            if(completePrologue)Write($"FEET grounded={footTicks}/{steps} landings={footDrops}");
            Write($"Outcome ticks={steps} hearts={actor.statLife} won={Voyage.Cleared(0)} damage-taken events={losses}, jump={high}, hits={ScoreHook.hits}");
            if(completePrologue){Check(high>22&&ScoreHook.hits>1&&actor.inventory[54].stack<995,"real input");return;}
            Check(high>22&&ScoreHook.hits>1&&actor.inventory[54].stack<995&&Voyage.Cleared(0),"input loop");
            if(int.TryParse(Environment.GetEnvironmentVariable("AFTERTIDES_CRAFT"),out var branch)){
                if(Voyage.Cleared(0))Gather(home,6900);
                if(riposte){BellAgain(home,collision);return;}
                PilotRoutes(home,collision,true);
                Gather(home,9800);
                Commission(home,branch);
                return;
            }
            PilotRoutes(home,collision);
            Wardrobe(home);
        }finally{LocalHands.Rig=false;T.myPlayer=255;}
    }
}
