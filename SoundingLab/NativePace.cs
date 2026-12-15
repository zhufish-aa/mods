using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.GameContent;
using ReLogic.Content;
using System;
using System.IO;
using System.Linq;
using Aftertides;
using T=Terraria.Main;
using TA=Terraria.GameContent.TextureAssets;
namespace SoundingLab;

// For private validation ONLY. Load resources in memory through the user's installed
// FNA content manager. No vanilla asset files are copied into this mod or source tree.
public sealed partial class Probe {
    readonly string nativeRoot=@"D:\steam\steamapps\common\Terraria\Content\Images";
    Asset<Texture2D> Native(string key) {
        if(!File.Exists(Path.Combine(nativeRoot,key+".xnb")))return null;
        return Supply(content.Load<Texture2D>("Images\\"+key));
    }
    // This isolated server has no world illumination or sky. The test uses a constant
    // key light for legibility, retaining actual player frames, equipment and arm poses.
    sealed class StudyLight : Terraria.Graphics.Light.ILightingEngine {
        public void Rebuild(){}
        public void Clear(){}
        public void AddLight(int x,int y,Vector3 v){}
        public void ProcessArea(Rectangle rect){}
        public Vector3 GetColor(int x,int y)=>new Vector3(.82f,.85f,.92f);
    }
    bool setupNative=false;
    void ActorTextures(){
        if(!setupNative){
            setupNative=true;
            Lighting.Initialize();
            T.PixelShaderRef=new Terraria.Ref<Effect>(content.Load<Effect>("PixelShader"));
            T.ScreenShaderRef=new Terraria.Ref<Effect>(content.Load<Effect>("ScreenShader"));
            Lighting.Mode=Terraria.Graphics.Light.LightMode.Color;
            typeof(Lighting).GetField("_activeEngine",(System.Reflection.BindingFlags)60)!.SetValue(null,new StudyLight());
            TA.Players=new Asset<Texture2D>[12,24];
            for(int i=0;i<24;i++)TA.Players[0,i]=Native($"Player_0_{i}");
            TA.Item[0]??=TA.MagicPixel;
            TA.PlayerHair[0]=Native("Player_Hair_1");TA.PlayerHairAlt[0]=Native("Player_HairAlt_1");
            T.GameViewMatrix.Zoom=Vector2.One;
        }
        var a=actor;
        a.hair=0;a.skinVariant=0;
        if(a.armor[0].ModItem is TidalRaiment && a.head>0 && a.body>0 && a.legs>0){
            TA.ArmorHead[a.head]=Supply(maps["Wardrobe/"+a.armor[0].ModItem.Name+"_Head"]);
            TA.ArmorBodyComposite[a.body]=Supply(maps["Wardrobe/"+a.armor[1].ModItem.Name+"_Body"]);
            TA.ArmorLeg[a.legs]=Supply(maps["Wardrobe/"+a.armor[2].ModItem.Name+"_Legs"]);
        }
        if(a.head>0)TA.ArmorHead[a.head]??=Native("Armor_Head_"+a.head);
        if(a.body>0)TA.ArmorBodyComposite[a.body]??=Native("Armor\\Armor_"+a.body);
        if(a.legs>0)TA.ArmorLeg[a.legs]??=Native("Armor_Legs_"+a.legs);
        if(a.waist>0)TA.AccWaist[a.waist]??=Native("Acc_Waist_"+a.waist);
        if(a.back>0)TA.AccBack[a.back]??=Native("Acc_Back_"+a.back);
        if(a.neck>0)TA.AccNeck[a.neck]??=Native("Acc_Neck_"+a.neck);
        if(a.shield>0)TA.AccShield[a.shield]??=Native("Acc_Shield_"+a.shield);
        if(a.shoe>0)TA.AccShoes[a.shoe]??=Native("Acc_Shoes_"+a.shoe);
        if(a.wings>0)TA.Wings[a.wings]??=Native("Wings_"+a.wings);
        if(a.handon>0){
            TA.AccHandsOn[a.handon]??=Native("Acc_HandsOn_"+a.handon);
            TA.AccHandsOnComposite[a.handon]??=Native("Accessories\\Acc_HandsOn_"+a.handon);
        }
        if(a.handoff>0){
            TA.AccHandsOff[a.handoff]??=Native("Acc_HandsOff_"+a.handoff);
            TA.AccHandsOffComposite[a.handoff]??=Native("Accessories\\Acc_HandsOff_"+a.handoff);
        }
        if(a.face>0)TA.AccFace[a.face]??=Native("Acc_Face_"+a.face);
        if(a.front>0)TA.AccFront[a.front]??=Native("Acc_Front_"+a.front);
        if(a.balloon>0)TA.AccBalloon[a.balloon]??=Native("Acc_Balloon_"+a.balloon);
        var g=a.HeldItem;
        if(g.type>0 && (TA.Item[g.type]?.Value==null||g.ModItem!=null&&TA.Item[g.type].Value.Width<3)){
            TA.Item[g.type]=g.ModItem==null?Native("Item_"+g.type):Supply(maps[g.ModItem.Texture["Aftertides/Assets/".Length..]]);
        }
    }
    ReturningSeaSky miraneSky;
    bool paceFilm;
    static readonly System.Reflection.FieldInfo countField=typeof(T).GetField("_gameUpdateCount",(System.Reflection.BindingFlags)60);
    void AdvanceClock(int k){
        T.GlobalTimeWrappedHourly=(k/60f)%3600f;
        T.timeForVisualEffects=k;
        if(countField!=null)countField.SetValue(countField.IsStatic?null:T.instance, (uint)k);
    }
    void PaintPrivatePier(){
        // Only the test strip we constructed. No private world is loaded.
        int cx=(int)(actor.Center.X/16),cy=(int)(actor.Center.Y/16);
        var t=TA.Tile[Terraria.ID.TileID.Platforms]??=Native("Tiles_"+Terraria.ID.TileID.Platforms);
        for(int x=cx-41;x<=cx+41;x++)
        for(int y=cy-1;y<=cy+25;y++){
            var tile=T.tile[x,y];
            if(!tile.HasTile||tile.TileType!=Terraria.ID.TileID.Platforms)continue;
            batch.Draw(t.Value,new Vector2(x*16,y*16)-T.screenPosition,new Rectangle(tile.TileFrameX,tile.TileFrameY,16,16),Color.White);
        }
    }
    void NativeShot(Projectile p,ref Color white){
        if(p.ModProjectile!=null){
            if(!p.ModProjectile.PreDraw(ref white))return;
            if(p.ModProjectile.Texture.StartsWith("Aftertides/Assets/")&&maps.TryGetValue(p.ModProjectile.Texture["Aftertides/Assets/".Length..],out var own))batch.Draw(own,p.Center-T.screenPosition,null,white,p.rotation,own.Size()*.5f,p.scale,SpriteEffects.None,0);
            p.ModProjectile.PostDraw(white);return;
        }
        var t=TA.Projectile[p.type]??=Native("Projectile_"+p.type);
        if(t==null)return;
        var map=t.Value;
        int h=map.Height/Math.Max(1,T.projFrames[p.type]);
        batch.Draw(map,p.Center-T.screenPosition,new Rectangle(0,p.frame*h,map.Width,h),p.GetAlpha(white),p.rotation,new Vector2(map.Width/2,h/2),p.scale,SpriteEffects.None,0);
    }
    bool spriteLens;
    int lensKit,lensJob;
    bool clipOnly;
    string lensPrefix;
    static bool StudyCel(int id,NPC n,int k,int future=0){
        int a=(int)n.ai[0]-1+future;
        if(a<0)return false;
        if(id==0&&Environment.GetEnvironmentVariable("AFTERTIDES_POLISH")=="1"&&k>=78&&k<=540)return true;
        if(id==0&&Environment.GetEnvironmentVariable("AFTERTIDES_REVIEW")=="1" && (a is 24 or 62 or 80 or 88 or 104 or 112 or 116 or 125 or 132 or 139 or 309 or 365 or 375 or 398))return true;
        if(Environment.GetEnvironmentVariable("AFTERTIDES_SPRAY")=="1"){
            int phase=(int)n.ai[1];

            if(id==9 && a is 76 or 92 or 347 or 382)return true;
            if(id==13 && a is 61 or 68)return true;
            if(id==0 && a is 86 or 87 or 88 or 89 or 104 or 111 or 112 or 116 or 132 or 135)return true;
            if(id==7 && a is 261 or 282 or 289 or 291 or 293 or 305 or 323)return true;
            if(id==12 && a is 319 or 343)return true;
            if(id==13 && a==54)return true;
            if(id==15 && a is 42)return true;
            if(id==18 && a is 317 or 344 or 369 or 383)return true;
            if(id==1)return a is 21 or 22 or 44 or 63 or 64 or 65 or 72 or 82 or 270 or 292;
            if(id==2)return a is 36 or 55 or 67 or 68 or 70 or 80 or 96 or 106;
            if(id==3)return a is 11 or 36 or 54 or 56 or 57 or 66 or 78 or 490 or 511;
            if(id==4)return a is 244 or 254 or 260 or 261 or 264 or 301 or 357 or 372;
            if(id==5)return a is 45 or 69 or 76 or 77 or 95 or 119 or 121 or 126 or 135 or 328 or 342 or 360 or 374 or 390 or 400;
            if(id==6)return a is 13 or 36 or 47 or 48 or 49 or 78 or 89 or 90 or 91 or 98;
            if(id==7)return a is 20 or 45 or 60 or 61 or 62 or 63 or 64 or 65 or 86 or 87 or 88 or 89 or 90 or 91 or 92 or 93 or 94 or 95;
            if(id==8)return a is 8 or 32 or 50 or 52 or 53 or 54 or 65 or 77;
            if(id==9)return a is 44 or 65 or 75 or 76 or 88 or 115 or 132 or 330 or 347 or 348 or 78 or 79;
            if(id==10)return a is 3 or 24 or 44 or 47 or 48 or 49 or 61 or 83 or 402 or 475 or 650;
            if(id==11)return a is 1 or 20 or 36 or 38 or 39 or 40 or 48 or 49 or 61 or 89 or 405 or 443;
            if(id==12)return a is 8 or 48 or 62 or 63 or 64 or 76 or 85 or 86 or 87 or 88 or 91 or 98;

            if(id==14)return a is 7 or 25 or 34 or 47 or 61 or 88 or 106 or 417 or 438 or 458 or 623 or 668 or 722 or 767;
            if(id==15)return a is 3 or 22 or 44 or 45 or 46 or 69 or 71 or 72 or 73 or 79 or 103;
            if(id==16)return a is 15 or 34 or 35 or 46 or 52 or 53 or 60 or 61 or 62 or 71;
            if(id==17)return a is 25 or 48 or 67 or 69 or 70 or 71 or 83 or 95 or 400 or 441 or 442 or 443 or 454;

            if(id==19) {
                int age=a+1-(phase switch{0=>4,1=>7,2=>15,_=>7});
                return phase switch {
                    0=>age is 3 or 19 or 34 or 38 or 105 or 118 or 132 or 143 or 155 or 186 or 51 or 53 or 54 or 56 or 66 or 89 or 101 or 116 or 157 or 172 or 190 or 199,
                    1=>age is 2 or 14 or 49 or 62 or 64 or 67 or 81 or 91 or 102 or 119 or 128 or 138 or 160,
                    2=>age is 2 or 19 or 45 or 58 or 60 or 62 or 65 or 71 or 73 or 78 or 95 or 131,
                    _=>age is 2 or 27 or 52 or 74 or 77 or 78 or 80 or 91 or 105 or 115 or 122 or 132 or 142 or 150 or 166 or 192 or 234
                };
            }
            if(id==13)return phase==0?a is 6 or 24 or 32 or 48 or 50 or 51 or 52 or 64 or 85 or 137 or 160 or 192 or 235 or 255 or 270 or 280:a is 24 or 52 or 160 or 270;
            if(id==18 && (phase is 0 or 2) && a is 98 or 124 or 320 or 345 or 353 or 355 or 356 or 378 or 394 or 418 or 628 or 631)return true;
            if(id==18)return phase==0?a is 2 or 22 or 42 or 62 or 80 or 92 or 110 or 124 or 130 or 317 or 345 or 353 or 355 or 356 or 394 or 473 or 600 or 631 or 632 or 648:a is 88 or 98 or 124 or 138 or 356 or 394 or 473 or 600 or 628 or 631 or 648;
        }
        if(id==0)return a is 80 or 100 or 116 or 139 or 365 or 398;
        if(id==13&&a/128 is 0 or 1 or 3 or 4)return a%128 is 32 or 64;
        return a is 132 or 256 or 360;
    }
    void DrawTestActor(){
        var data=new Terraria.DataStructures.PlayerDrawSet();
        var rows=new System.Collections.Generic.List<Terraria.DataStructures.DrawData>();
        var dust=new System.Collections.Generic.List<int>();
        var gore=new System.Collections.Generic.List<int>();
        data.BoringSetup(actor,rows,dust,gore,actor.position,0,actor.fullRotation,actor.fullRotationOrigin);
        foreach(var glow in new[]{data.headGlowMask,data.legsGlowMask,data.bodyGlowMask,data.armGlowMask})
            if(glow>=0 && glow<TA.GlowMask.Length)TA.GlowMask[glow]??=Native("Glow_"+glow);
        foreach(var layer in PlayerDrawLayerLoader.GetDrawLayers(data))layer.DrawWithTransformationAndChildren(ref data);

        foreach(var entry in rows)if(entry.texture!=null)entry.Draw(batch);
    }
    Terraria.Utilities.UnifiedRandom visualSeed=new(716885);
    void ActorTest(NPC n,int k,int id=0,bool route=false,bool outfit=false){
        // Rendering in the preview server must not consume the combat RNG.
        var old=T.rand;
        int me=T.myPlayer;
        Vector2 eye=T.screenPosition;
        try{
            T.rand=visualSeed;
            PaintTake(n,k,id,route,outfit);
        }finally{T.rand=old;T.myPlayer=me;T.screenPosition=eye;}
    }
    void PaintTake(NPC n,int k,int id,bool route,bool outfit){
        T.myPlayer=0;
        T.screenWidth=W;T.screenHeight=H;
        ActorTextures();
        T.screenPosition=actor.Center-new Vector2(W/2,H/2);
        T.screenPosition=new((int)T.screenPosition.X,(int)T.screenPosition.Y);
        device.SetRenderTarget(target);
        device.Clear(new Color(19,28,45));
        batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
        T.tileColor=new Color(227,227,247);
        if(route){
            Call(typeof(TideWindow),"Passage",batch,W,H,T.screenPosition,id,k/60f,1f);
        } else {
            TideWindow.Paint(batch,W,H,T.screenPosition,id,(int)n.ai[1],k/60f,1,0);
            if(id==19){
                miraneSky??=new ReturningSeaSky();
                if(!miraneSky.IsActive())miraneSky.Activate(actor.Center);
                miraneSky.Update(new GameTime(TimeSpan.FromSeconds(k/60.0),TimeSpan.FromSeconds(1.0/60.0)));
                miraneSky.Draw(batch,-1f,0f);
            }
        }
        PaintPrivatePier();
        if(!route)Call(ProgramType("CounterpointInk"),"Paint",batch,T.screenPosition,W,H);
        if(route)C("DrawWaters",batch,T.screenPosition);
        batch.End();
        Call(ProgramType("TidalRenderer"),"Back",device,Matrix.Identity,T.screenPosition);
        batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
        foreach(var foe in T.ActiveNPCs)if(foe.ModNPC is UndertowShade or TideLord)foe.ModNPC.PreDraw(batch,T.screenPosition,Color.White);
        foreach(var p in T.ActiveProjectiles){var white=Color.White;NativeShot(p,ref white);}
        batch.End();Call(ProgramType("SurgeFragments"),"Impacts",T.screenPosition);
        Call(ProgramType("AbyssalCinema"),"SubmitFront",T.screenPosition);
        Call(ProgramType("TideFX"),"Flush",device,Matrix.Identity);
        batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
        DrawTestActor();
        Call(ProgramType("CinematicDirector"),"DrawScreenOverlay",batch);
        if(route)Call(typeof(TideHud),"DrawVoyage",W,H);
        else if(n.active){ShowDial(n);}
        batch.End();device.SetRenderTarget(null);
        if(clipOnly){/* continuously encoded below */}
        else if(route&&spriteLens){
            using var plate=File.Create(Log+"FNA\\"+lensPrefix+$"-Trip{id+1:00}-{k:0000}.png");
            target.SaveAsPng(plate,W,H);
        }else if(!route&&!outfit&&spriteLens){
            string path=Log+"FNA\\"+lensPrefix+$"-{id+1:00}-K{lensKit:00}C{lensJob}-P{(int)n.ai[1]}-{k:0000}-A{(int)n.ai[0]-1:0000}.png";
            using var plate=File.Create(path);target.SaveAsPng(plate,W,H);
        }else if(outfit){
            using var detail=File.Create(Log+"FNA\\Fit"+(id/5+1)+"_"+k+".png");target.SaveAsPng(detail,W,H);
        }else if(k==332||k==942||k==1600||k==1830||k==2150||k==2850||k==3730){
            string file=Log+"FNA\\"+(route?"RouteMotion":"ActorMotion")+$"{id+1:00}_{k:0000}.png";
            using var img=File.Create(file);target.SaveAsPng(img,W,H);
        }
        if(paceFilm&&encoder!=null)Frame();CheckAperture();
    }
}
