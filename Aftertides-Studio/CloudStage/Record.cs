using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Terraria.ID;
using Aftertides;
using T=Terraria.Main;
namespace CloudStage;
public sealed partial class Studio {
    Player player; Vector2 home;
    static readonly FieldInfo countField=typeof(T).GetField("_gameUpdateCount",All);
    int clock=4000;
    readonly byte[] pixels=new byte[W*H*4];
    static int Weapon(int id)=>id switch {
        81=>ModContent.ItemType<WhalebinderBlade>(),82=>ModContent.ItemType<WhalebinderBow>(),
        83=>ModContent.ItemType<WhalebinderBook>(),84=>ModContent.ItemType<WhalebinderHarp>(),
        _=>(int)Call("WakeBook","For",(id-1)/4,(id-1)%4)
    };
    static int Boss(int id)=>id==21?ModContent.NPCType<Whalebinder>():(int)Call("Atlas","Enemy",id-1);
    void Reset(int id){
        T.myPlayer=0;T.rand=new Terraria.Utilities.UnifiedRandom(3377+id);
        foreach(var p in T.ActiveProjectiles)p.active=false;
        foreach(var n in T.ActiveNPCs)n.active=false;
        Call("TideFX","Reset");Call("AbyssalCinema","Reset");
        Call("SurgeFragments","Replay",true);Call("WakeImpacts","Replay",true);
        T.player[0]=player=new Player();
        player.whoAmI=0;player.name="Studio";player.active=true;player.dead=player.ghost=false;
        player.statLife=player.statLifeMax=player.statLifeMax2=500;
        player.statMana=player.statManaMax=player.statManaMax2=400;
        player.selectedItem=1;player.maxMinions=4;player.Center=home;player.direction=1;player.immune=true;
        player.inventory[54]=new Item(ItemID.WoodenArrow,999);
        T.mouseRight=T.mouseLeft=false;T.screenPosition=home-new Vector2(W/2,H/2);
    }
    void Catalog(){
        var rows=new List<object>();
        for(int id=1;id<=84;id++){
            var item=new Item(Weapon(id));var m=item.ModItem;
            rows.Add(new {id,key=m.Name,name=item.Name,texture=m.Texture,damage=item.damage,mana=item.mana,time=item.useTime,alt=m.AltFunctionUse(player)});
        }
        File.WriteAllText(root+"/catalog.json",System.Text.Json.JsonSerializer.Serialize(rows));
    }
    partial void Run(){
        home=new Vector2(T.spawnTileX*16+8,1600-21);
        for(int x=T.spawnTileX-130;x<T.spawnTileX+130;x++)
        for(int y=45;y<150;y++){
            var tile=T.tile[x,y];tile.ClearEverything();
            if(y==100){tile.HasTile=true;tile.TileType=TileID.Platforms;tile.TileFrameX=18;}
        }
        Reset(0);Catalog();
        string mode=Environment.GetEnvironmentVariable("STUDIO_MODE");
        var names=new List<string>();
        foreach(var key in Environment.GetEnvironmentVariable("STUDIO_SET").Split(',')){
            if(key is "all" or "weapons" or "bosses"){
                if(key!="bosses")names.AddRange(Enumerable.Range(1,84).Select(i=>"w"+i));
                if(key!="weapons")names.AddRange(Enumerable.Range(1,21).Select(i=>"b"+i));
            }else names.Add(key);
        }
        int fail=0;
        foreach(string key in names){
            if(mode=="missing"&&File.Exists(root+"/public/media/"+key+".mp4"))continue;
            try{Clip(key,mode=="test");}
            catch(Exception ex){
                fail++;Log($"ERROR {key} {ex}");T.dedServ=true;
                try{batch.End();}catch{}
                g.SetRenderTarget(null);
            }
        }
        if(fail>0)throw new Exception(fail+" clip errors");
    }
    void Clip(string key,bool test){
        bool boss=key[0]=='b';int id=int.Parse(key.Substring(1));
        Reset(id);
        int family=boss?id:(id+3)/4;
        int type=Boss(boss?id:1);
        var watch=Stopwatch.StartNew();
        var n=T.npc[NPC.NewNPC(player.GetSource_Misc("Stage"),(int)home.X,(int)home.Y,type,1,0,0,1,0,0)];
        n.target=0;
        int distance=boss?290:id switch {49=>123,74=>392,8=>281,28=>274,40=>312,7=>376,10=>392,58=>361,64=>300,80=>339,73=>407,26=>336,71=>284,16=>329,56=>347,33=>512,48=>235,32=>272,39=>235,23=>310,45=>285,57=>112,65=>154,55=>225,68=>244,14=>310,29=>198,41=>145,47=>330,78=>345,3=>204,38=>314,61=>149,63=>226,69=>117,25=>179,46=>286,66=>320,70=>315,1=>109,81=>155,83=>312,30=>331,42=>366,17=>108,19 or 31=>120,_=>id%4==1?94:258};
        // A separate 60 Hz test lane for the greatsword checks two enemies
        // with the same swing. The normal catalog still films one target.
        bool testRange=!boss && id==33 && Environment.GetEnvironmentVariable("STUDIO_MODE")=="detail";
        NPC far=null;
        if(testRange){
            distance=160;
            far=T.npc[NPC.NewNPC(player.GetSource_Misc("Range"),(int)home.X,(int)home.Y,type,1,0,0,1,0,0)];
            far.Center=home+new Vector2(1088,0);
            far.target=0;far.life=far.lifeMax=1500000;far.dontTakeDamage=false;
            far.defense=0;far.noGravity=true;far.knockBackResist=0;
        }
        int closeHits=0,farHits=0;
        n.Center=home+new Vector2(distance,boss?-135:testRange?0:-17);
        if(n.oldPos!=null)Array.Fill(n.oldPos,n.position);
        if(!boss){n.life=n.lifeMax=1500000;n.dontTakeDamage=false;n.defense=0;n.noGravity=true;n.knockBackResist=0;}
        else if(id==21&&!((bool)typeof(Whalebinder).GetMethod("Rig",All).Invoke(n.ModNPC,new object[]{home+new Vector2(869,-208),1})))throw new Exception("Whale rig failed");
        var item=player.inventory[1]=boss?new Item():new Item(Weapon(id));
        int period=Math.Max(item.useTime,item.useAnimation);
        bool summon=!boss&&id%4==0,charge=!boss&&id is 17 or 49;
        bool alt=!boss&&item.ModItem.AltFunctionUse(player);
        int second=id switch {49=>period*3+6,73=>period*3+5,41 or 57=>period*3+9,47=>period*3+14,78=>period*3+28,38=>period*3+6,63=>period*3+23,25 or 66 or 70=>period*3+12,_=>summon?90:Math.Max(96,period*3+10)};
        int start=boss?id>=15&&id<=20?155:88:0;
        int length=boss?310:alt?second+(charge?141:112):summon?208:Math.Max(150,period*4+53);
        int vw=boss?id==21?1584:1152:id switch {49=>838,74=>874,8=>638,28=>654,40=>681,7=>800,10=>857,58=>796,64=>636,80=>695,81=>976,1=>704,83=>904,30=>864,42=>896,73=>1056,26=>853,71=>857,16=>676,56=>676,33=>1056,48=>785,32=>731,39=>764,23=>869,45=>720,57=>816,65=>800,55=>784,68=>704,14=>944,29=>800,41=>656,47=>816,78=>912,3=>704,38=>872,61=>704,63=>856,69=>728,25=>736,46=>800,62=>768,66=>944,70=>864,43=>872,77=>968,5=>824,51 or 54 or 59=>752,35 or 50 or 75 or 79=>800,53 or 67=>976,37=>752,_=>640};
        if(testRange)vw=1504;
        int vh=vw*9/16;T.screenWidth=vw;T.screenHeight=vh;
        Vector2 cam=home+new Vector2(distance*.5f,boss?-100:-36);
        // Frame the complete slash and both sweeps without changing range.
        if(!boss && id is 53 or 67)cam.Y=home.Y-10;
        if(!boss && id==49)cam=home+new Vector2(168,-21);
        if(!boss && id==74)cam=home+new Vector2(248,-43);
        if(!boss && id is 8 or 28 or 40)cam=home+new Vector2(148,id==28?-33:-73);
        if(!boss && id==81)cam=home+new Vector2(239,-18);
        if(!boss && id==1)cam=home+new Vector2(143,-9);
        if(!boss && id==83)cam=home+new Vector2(183,-114);
        if(!boss && id is 30 or 42)cam=home+new Vector2(264,-30);
        if(!boss && id is 7 or 10 or 58)cam=home+new Vector2(id==58?214:222,-32);
        if(!boss && id is 64 or 80)cam=home+new Vector2(id==64?153:197,-39);
        if(!boss && id==73)cam=home+new Vector2(268,-36);
        if(!boss && id==26)cam=home+new Vector2(224,-51);
        if(!boss && id==71)cam=home+new Vector2(155,-121);
        if(!boss && id==16)cam=home+new Vector2(168,-30);
        if(!boss && id==56)cam=home+new Vector2(175,-25);
        if(!boss && id==33)cam=home+new Vector2(testRange?536:322,-69);
        if(!boss && id==48)cam=home+new Vector2(193,-58);
        if(!boss && id==32)cam=home+new Vector2(140,-57);
        if(!boss && id==39)cam=home+new Vector2(128,-73);
        if(!boss && id==23)cam=home+new Vector2(265,-34);
        if(!boss && id==45)cam=home+new Vector2(104,-47);
        if(!boss && id==57)cam=home+new Vector2(119,-39);
        if(!boss && id==65)cam=home+new Vector2(137,-40);
        if(!boss && id==55)cam=home+new Vector2(128,-92);
        if(!boss && id==68)cam=home+new Vector2(164,-53);
        if(!boss && id==14)cam=home+new Vector2(280,-19);
        if(!boss && id==29)cam=home+new Vector2(155,-22);
        if(!boss && id==41)cam=home+new Vector2(119,-33);
        if(!boss && id==47)cam=home+new Vector2(181,-29);
        if(!boss && id==78)cam=home+new Vector2(198,-33);
        if(!boss && id==69)cam=home+new Vector2(129,-50);
        if(!boss && id==61)cam=home+new Vector2(154,-17);
        if(!boss && id==38)cam=home+new Vector2(245,-25);
        if(!boss && id==3)cam=home+new Vector2(102,-57);
        if(!boss && id==63)cam=home+new Vector2(128,-132);
        if(!boss && id==25)cam=home+new Vector2(149,-36);
        if(!boss && id==46)cam.Y=home.Y-26;
        if(!boss && id==66)cam.X=home.X+291;
        if(!boss && id==70)cam=home+new Vector2(184,-68);
        if(!boss && id==77)cam=home;
        if(!boss && id==5)cam=home+new Vector2(77,0);
        if(!boss && id==59)cam.Y=home.Y-105;
        if(!boss && id==51)cam.Y=home.Y-68;
        if(!boss && id==43)cam.Y=home.Y-99;
        if(!boss && id is 50 or 75 or 79)cam.X=home.X+208;
        if(!boss && id==37)cam.X=home.X+110;
        var scale=Matrix.CreateScale(W/(float)vw,H/(float)vh,1);
        var src=new EntitySource_ItemUse_WithAmmo(player,item,0);
        var path=root+"/build/"+key+".mp4";
        bool trace=!test && (boss ? id==14 : id is 49 or 74 or 8 or 28 or 40 or 7 or 10 or 58 or 64 or 80 or 81 or 1 or 83 or 30 or 42 or 73 or 26 or 71 or 16 or 56 or 33 or 48 or 32 or 39 or 23 or 45 or 57 or 65 or 55 or 68 or 14 or 29 or 41 or 47 or 78 or 3 or 38 or 61 or 63 or 69 or 25 or 46 or 62 or 66 or 70 or 5 or 51 or 54 or 59 or 77 or 6 or 9 or 13 or 15 or 17 or 19 or 21 or 22 or 27 or 31 or 34 or 35 or 37 or 43 or 50 or 53 or 67 or 75 or 79);
        // Keep the final emission and recovery, then loop without a long idle tail.
        if(trace&&!boss)length=alt?second+(charge?98:54):period*3+54;
        if(trace&&!boss && id is 25 or 46 or 62 or 66 or 70)
            length=alt?second+42:period*3+(id==62?48:36);
        if(trace&&!boss&&id is 3 or 38 or 61 or 63 or 69)
            length=id switch {38=>second+34,63=>second+55,61=>period*3+15,_=>period*3+period+15};
        if(trace&&!boss&&id is 14 or 29 or 41 or 47 or 78)
            length=id switch {41=>second+34,47=>second+42,78=>second+48,14=>period*3+16,_=>period*4+15};
        // Detail takes retain the hand pose on every logic tick for slow-motion review.
        if(trace&&!boss&&id is 45 or 57 or 65 or 55 or 68)
            length=id switch {57=>second+29,65=>period*3+19,55=>period*3+18,68=>105,_=>period*3+12};
        bool checkClass=!boss && id is 49 or 74 or 8 or 28 or 40 or 7 or 10 or 58 or 64 or 80 or 81 or 1 or 83 or 30 or 42 or 73 or 26 or 71 or 16 or 56 or 33 or 48 or 32 or 39 or 23;
        DamageClass expected=id switch {
            49=>DamageClass.Melee,74=>DamageClass.Ranged,8 or 28 or 40=>DamageClass.Summon,
            7=>DamageClass.Magic,10 or 58=>DamageClass.Ranged,64 or 80=>DamageClass.Summon,
            81 or 1 or 73 or 33=>DamageClass.Melee,30 or 42 or 26=>DamageClass.Ranged,83=>DamageClass.Magic,16 or 56=>DamageClass.Summon,71=>DamageClass.Magic,32 or 48=>DamageClass.Summon,23 or 39=>DamageClass.Magic,_=>null
        };
        if(checkClass){
            if(item.DamageType!=expected)throw new Exception($"Class changed for {key}");
            Log($"Class {key} {expected.Name} mana={item.mana} base={item.damage} period={period}");
            if(trace)length=id switch {49=>second+94,74=>period*6+22,8=>117,28=>120,40=>134,7=>104,10=>103,58=>76,64=>118,80=>154,81=>116,1=>84,83=>93,30=>89,42=>73,73=>second+35,26=>period*3+19,71=>period*3+24,16=>108,56=>129,33=>86,48=>126,32=>108,_=>period*3+15};
        }
        int stride=test?12:trace&&Environment.GetEnvironmentVariable("STUDIO_MODE")=="detail"?1:2;
        if(trace)Call("ParticleTrace","Begin");
        var seen=new HashSet<string>();
        Log($"Begin {key} {(boss?n.ModNPC.Name:item.ModItem.Name)} alt={alt} {length}");
        // Retain uncompressed game pixels until the WebGL pass has finished.
        using var background=trace?File.Create(root+"/build/fx/"+key+".rgba"):null;
        using var proc=trace?null:Process.Start(new ProcessStartInfo("ffmpeg",$"-nostdin -v error -y -f rawvideo -pix_fmt rgba -s {W}x{H} -r 30 -i pipe:0 -an -c:v libx264 -threads 2 -preset veryfast -crf 20 -pix_fmt yuv420p -movflags +faststart {path}"){UseShellExecute=false,RedirectStandardInput=true});
        try{
            for(int k=0;k<start+length;k++){
                clock++;
                countField?.SetValue(countField.IsStatic?null:T.instance,(uint)clock);
                T.timeForVisualEffects=clock;T.GlobalTimeWrappedHourly=clock/60f;
                T.screenPosition=cam-new Vector2(vw/2,vh/2);
                if(boss){
                    if(n.oldPos!=null&&n.oldPos.Length>0){Array.Copy(n.oldPos,0,n.oldPos,1,n.oldPos.Length-1);n.oldPos[0]=n.position;}
                    n.ModNPC.AI();n.position+=n.velocity;
                    if(id!=21)n.ModNPC.FindFrame(maps["Boss/"+n.ModNPC.Name].Width);
                    if(!n.active)throw new Exception("Inactive boss "+k);
                    Vector2 center=Vector2.Lerp(home,n.Center,.54f);
                    cam=Vector2.Lerp(cam,center,.083f);
                    T.screenPosition=cam-new Vector2(vw/2,vh/2);
                }else{
                    player.numMinions=0;player.slotsMinions=0;Array.Clear(player.ownedProjectileCounts);
                    if(n.immune[0]>0)n.immune[0]--;
                    if(player.itemAnimation>0)player.itemAnimation--;
                    if(player.itemTime>0)player.itemTime--;
                    if(testRange){
                        if(far.immune[0]>0)far.immune[0]--;
                        // Step back only after release. Both waves and hit
                        // tests must keep the stationary world-space origin.
                        player.Center=home-new Vector2(70*MathF.Sin(Math.Clamp((k-8)/13f,0,1)*MathF.PI),0);
                    }
                    var aim=n.Center;
                    if(summon&&k<40)aim=home+new Vector2(90,-83);
                    T.mouseX=(int)(aim.X-T.screenPosition.X);T.mouseY=(int)(aim.Y-T.screenPosition.Y);
                    bool right=alt&&k>=second&&k<second+(charge?58:2);
                    bool cast=summon?k==0:k%period==0&&k<(id==74?6:alt?3:4)*period;
                    T.mouseRight=player.controlUseTile=Terraria.GameInput.PlayerInput.Triggers.Current.MouseRight=right;
                    T.mouseLeft=player.controlUseItem=cast;player.channel=right;
                    if(id is 7 or 81 or 1 or 83 or 26 or 71 or 23 or 33 or 39 or 14 or 61 or 45 or 55 or 65 && k>=period*3)cast=false;
                    if(cast||alt&&k==second){
                        player.altFunctionUse=right?2:0;player.statMana=400;
                        if(item.ModItem.CanUseItem(player)){
                            player.itemAnimationMax=player.itemAnimation=item.useAnimation;player.itemTime=item.useTime;
                            var v=(aim-player.Center).SafeNormalize(Vector2.UnitX)*item.shootSpeed;
                            item.ModItem.Shoot(player,src,player.MountedCenter,v,item.shoot,item.damage,item.knockBack);
                        }
                    }
                }
                for(int q=0;q<T.maxProjectiles;q++){
                    var p=T.projectile[q];if(!p.active)continue;
                    int nearLife=n.life,farLife=far?.life??0;
                    seen.Add(p.ModProjectile?.Name??"vanilla");p.Update(q);
                    if(testRange){
                        if(n.life<nearLife){closeHits++;Log($"Near {k} {nearLife-n.life}");}
                        if(far.life<farLife){farHits++;Log($"Far {k} {farLife-far.life}");}
                    }
                    if(checkClass && p.active && p.owner==player.whoAmI &&
                       (p.DamageType!=expected || p.minion!=summon || summon && p.minionSlots!=1f))
                        throw new Exception($"Wrong projectile class or minion slot cost on {key}");
                }
                Call("AbyssalCinema","TickDirector");
                if(trace)Call("ParticleTrace","Tick");
                if(k<start||(k-start)%stride!=0)continue;
                Draw(n,boss,family,k,scale,item,id,far);
                target.GetData(pixels);
                if(trace)background.Write(pixels);
                else proc.StandardInput.BaseStream.Write(pixels);
            }
        }finally{proc?.StandardInput.Close();proc?.WaitForExit();}
        if((proc!=null && proc.ExitCode!=0)||(!boss&&seen.Count==0))throw new Exception("No shot or encoder failed");
        if(testRange && (closeHits!=3 || farHits!=3))
            throw new Exception($"Expected one hit per target per swing, got {closeHits} near and {farHits} far");
        if(trace)Call("ParticleTrace","Finish",root+"/build/fx/"+key+".json",start);
        else if(!test)File.Move(path,root+"/public/media/"+key+".mp4",true);
        Log($"Done {key} {watch.Elapsed.TotalSeconds:0.0}s {n.lifeMax-n.life} {string.Join(",",seen)}");
    }
}
