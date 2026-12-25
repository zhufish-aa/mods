using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using Aftertides.Effects;
using T=Terraria.Main;

namespace SoundingLab;

// Server builds skip the client mouse interpreter. Use Terraria's own
// interpreter, not a fabricated altFunctionUse or a synthetic projectile.
public sealed class StudioInput:ModPlayer {
    internal static Action<Player> ReadRight;
    public override bool PreItemCheck(){
        if(ReadRight==null||!LocalHands.Rig||Player.whoAmI!=0)return true;
        int saved=T.myPlayer;
        try{T.myPlayer=0;if(Player.mount.Type!=8)ReadRight(Player);}
        finally{T.myPlayer=saved;}
        return true;
    }
}

public sealed partial class Probe {
    int StudioType(int id)=>id switch {
        81=>ModContent.ItemType<WhalebinderBlade>(),82=>ModContent.ItemType<WhalebinderBow>(),
        83=>ModContent.ItemType<WhalebinderBook>(),84=>ModContent.ItemType<WhalebinderHarp>(),
        _=>(int)Call(ProgramType("WakeBook"),"For",(id-1)/4,(id-1)%4)
    };

    void WeaponStudio(Vector2 home,string spec){
        int[] args=spec.Split('.').Select(int.Parse).ToArray();
        Check(args.Length==4&&device!=null,"weapon preview requires four fields and FNA");
        int id=args[0],action=args[1],scene=args[2],gap=args[3];
        string stem=Environment.GetEnvironmentVariable("AFTERTIDES_LENS");
        Check(id is >=1 and <=84 && action is >=0 and <=2 && scene is >=0 and <=3 &&
            gap is >=0 and <=3 && !string.IsNullOrEmpty(stem) && stem.Length<100 &&
            stem.All(c=>char.IsAsciiLetterOrDigit(c)||c=='-'||c=='_'),"invalid weapon preview input");
        T.rand=new Terraria.Utilities.UnifiedRandom(713+id);
        visualSeed=new Terraria.Utilities.UnifiedRandom(716885);
        bool summon=id%4==0,charge=id is 17 or 49;
        int distance=gap switch{
            1=>88,2=>256,3=>464,
            _=>id switch{1=>225,17 or 49 or 81=>108,19 or 31 or 63=>120,_=>id%4==1?94:258}
        };
        actor.ConsumedLifeCrystals=15;actor.ConsumedManaCrystals=9;
        actor.statLife=actor.statLifeMax=actor.statLifeMax2=400;
        actor.statMana=actor.statManaMax=actor.statManaMax2=200;
        var item=actor.inventory[1]=new Item(StudioType(id));
        actor.inventory[54]=new Item(ItemID.WoodenArrow,999);
        Check(item.ModItem!=null,"missing weapon");
        Check((bool)Ask("TryCall",actor,0),"training fixture");
        NPC foe=T.npc.First(n=>n.active && n.ModNPC is TideLord);
        foe.life=foe.lifeMax=1500000;foe.dontTakeDamage=false;
        foe.velocity=Vector2.Zero;foe.Center=home+new Vector2(distance,-18);
        if(foe.oldPos!=null)Array.Fill(foe.oldPos,foe.position);
        ScoreHook.Reset(foe);T.myPlayer=0;
        T.screenPosition=home-new Vector2(W/2-distance/2,H/2+24);
        ActorTextures();ClearSoloStage();
        Call(ProgramType("WakeImpacts"),"Replay",true);
        StudioInput.ReadRight=typeof(Player).GetMethod("ItemCheck_ManageRightClickFeatures",
            (System.Reflection.BindingFlags)60,null,Type.EmptyTypes,null)!.CreateDelegate<Action<Player>>();
        int period=Math.Max(item.useTime,item.useAnimation);
        bool reply=action!=1;
        // Commands, clasps and paired leaves need an actual precursor.
        bool primary=action!=2||summon||id is 81 or 83;
        int altStart=!primary?14:id switch{
            81=>57,83=>81,_=>summon?88:Math.Max(95,3*period+24)
        };
        int frames=reply?altStart+(charge?174:154):summon?235:Math.Max(186,3*period+115);
        int start=-1,alt=-1,hit=-1,hits=0,activity=0;
        var observed=new HashSet<string>();
        Write($"WEAPON BEGIN {spec} {item.ModItem.Name} frames={frames} gap={distance}");
        EffectManager.BindOffscreen(ModContent.GetInstance<Aftertides.Aftertides>(),device);
        try{
            OpenMovie(stem+"-Full",60);
            for(int k=0;k<frames;k++){
                AdvanceClock(1000+k);ScoreHook.tick=k;
                if(foe.immune[0]>0)foe.immune[0]--;
                int life=foe.life;
                bool left=primary&&(summon||id==81?k==14:id==83?k==14||k==47:k>=14&&k<14+2*period+4);
                bool right=reply&&k>=altStart&&k<altStart+(charge?58:2);
                Vector2 aim=foe.Center;
                if(summon&&k<44)aim=home+new Vector2(90,-83);
                if(id==83&&k<altStart)aim+=k<44?new Vector2(-94,-70):new Vector2(85,-29);
                T.mouseX=(int)(aim.X-T.screenPosition.X);T.mouseY=(int)(aim.Y-T.screenPosition.Y);
                actor.controlUseItem=left;actor.controlUseTile=right;
                T.mouseLeftRelease=!T.mouseLeft;T.mouseLeft=left;
                T.mouseRightRelease=!T.mouseRight;T.mouseRight=right;
                Terraria.GameInput.PlayerInput.Triggers.Current.MouseRight=right;
                T.myPlayer=255;actor.Update(0);T.myPlayer=0;
                if(actor.itemAnimation>0){
                    activity++;
                    if(start<0)start=k;
                    if(actor.altFunctionUse==2&&alt<0)alt=k;
                }
                for(int i=0;i<T.maxProjectiles;i++){
                    var p=T.projectile[i];if(!p.active)continue;
                    T.myPlayer=0;
                    observed.Add(p.ModProjectile?.Name??"vanilla");
                    p.Update(i);
                }
                if(foe.life<life){hits++;if(hit<0)hit=k;}
                EffectManager.TickOffscreen();
                WeaponFrame(foe,scene,k);
                if(k%60==59)Write($"WEAPON FRAME {captured}/{frames}");
            }
            FinishMovie();
            Write($"WEAPON END {spec} {item.ModItem.Name} frames={captured} gap={distance} start={start} alt={alt} hit={hit} hits={hits} active={activity} shots={string.Join(',',observed)}");
            Check(captured==frames&&start>=0&&activity>1,"no valid action in weapon preview");
        }finally{
            EffectManager.ClearOffscreen();
            StudioInput.ReadRight=null;
            T.mouseLeft=T.mouseRight=false;T.mouseLeftRelease=T.mouseRightRelease=true;
            Terraria.GameInput.PlayerInput.Triggers.Current.MouseRight=false;
            FinishMovie();ClearSoloStage();ScoreHook.opponent=null;T.myPlayer=255;
        }
    }

    void WeaponFrame(NPC foe,int scene,int k){
        var rng=T.rand;bool server=T.dedServ;
        try{
            T.rand=visualSeed;T.myPlayer=0;ActorTextures();T.dedServ=false;
            device.SetRenderTarget(target);device.Clear(new Color(16,22,33));
            if(scene==2){
                batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,
                    Matrix.CreateTranslation(-W*.29f,-H*.94f,0));
                TideWindow.Clouds(batch,W*2,H*2,T.screenPosition,k/60f,1,true);
                batch.End();
            }
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
            T.tileColor=new Color(227,227,247);
            if(scene==0||scene==3)TideWindow.Paint(batch,W,H,T.screenPosition,0,0,k/60f,1,0);
            PaintPrivatePier();batch.End();
            Call(ProgramType("TidalRenderer"),"Back",device,Matrix.Identity,T.screenPosition);
            EffectManager.BeginOffscreenFrame();
            EffectManager.RenderOffscreen(EffectRenderLayer.BehindNPCs,Matrix.Identity);
            EffectManager.RenderOffscreen(EffectRenderLayer.WorldEffects,Matrix.Identity);
            EffectManager.RenderOffscreen(EffectRenderLayer.BehindProjectiles,Matrix.Identity);
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
            // Clean views hide the target sprite, never the contact geometry or impacts.
            if(scene==0||scene==2)foe.ModNPC.PreDraw(batch,T.screenPosition,Color.White);
            foreach(var p in T.ActiveProjectiles){var white=Color.White;NativeShot(p,ref white);}
            batch.End();
            Call(ProgramType("SurgeFragments"),"Impacts",T.screenPosition);
            Call(ProgramType("AbyssalCinema"),"SubmitFront",T.screenPosition);
            Call(ProgramType("TideFX"),"Flush",device,Matrix.Identity);
            EffectManager.RenderOffscreen(EffectRenderLayer.FrontProjectiles,Matrix.Identity);
            EffectManager.RenderOffscreen(EffectRenderLayer.BehindPlayers,Matrix.Identity);
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
            DrawTestActor();batch.End();
            EffectManager.RenderOffscreen(EffectRenderLayer.FrontPlayers,Matrix.Identity);
            EffectManager.RenderOffscreen(EffectRenderLayer.ForegroundEffects,Matrix.Identity);
            device.SetRenderTarget(null);Frame();
        }finally{T.rand=rng;T.dedServ=server;}
    }
}
