using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Aftertides;
using TA=Terraria.GameContent.TextureAssets;
using T=Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // Optional equipment-hook and real PlayerDrawLayer fixture. NO simulated
    // victories here: known inputs and sentinel hits isolate the owner and
    // renderer checks which the server-only driftglass controls cannot see.
    void RavelFitting()
    {
        Check(T.dedServ && T.netMode==NetmodeID.Server && actor.whoAmI==0 &&
            !T.player.Take(T.maxPlayers).Skip(1).Any(p=>p?.active==true) &&
            !T.projectile.Take(T.maxProjectiles).Any(p=>p.active),"isolated ravel fitting");
        Check(device!=null&&font!=null,"fitting requires FNA and actor assets");
        var kept=actor;var list=T.player[0];var random=T.rand;var camera=T.screenPosition;
        int me=T.myPlayer,mode=T.netMode;bool dedicated=T.dedServ;
        var display=ModContent.GetInstance<global::Aftertides.Display>();
        bool dim=display.LowFlash,quiet=display.QuietTrails;
        var fx=ProgramType("TideFX");
        int Meter(string name)=>(int)fx.GetProperty(name,LocalStatic).GetValue(null);
        var snapshots=new HashSet<string>();
        int stride=0,clock=36600,peak=0;
        var dye=47;
        void Image(string label,bool hint,bool pulse,bool low=false)
        {
            var a=actor;
            int view=T.myPlayer;
            var old=T.screenPosition;
            bool saved=T.dedServ;
            string stamp=$"Ravel-{label}"+(low?"-Quiet":"");
            Check(snapshots.Add(stamp),"unique fitting label");
            try
            {
                T.myPlayer=0;
                T.screenPosition=a.Center-new Vector2(W/2,H/2);
                display.QuietTrails=display.LowFlash=low;
                T.dedServ=false;
                Call(fx,"Reset");
                device.SetRenderTarget(target);
                device.Clear(new Color(14,23,41));
                batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                try{TideWindow.Paint(batch,W,H,T.screenPosition,13,1,(clock/60f),1,0);}
                finally{batch.End();}
                SaltKnots.Submit(T.screenPosition);
                int count=Meter("Count");
                Check(pulse?count>=4:count==0,"knot queue "+stamp+" "+count);
                peak=Math.Max(peak,count);
                var bs=device.BlendState;var rs=device.RasterizerState;var ds=device.DepthStencilState;
                Call(fx,"Flush",device,Matrix.Identity);
                Check(Meter("Count")==0&&Meter("Overflow")==0&&device.BlendState==bs&&
                    device.RasterizerState==rs&&device.DepthStencilState==ds,"fitting draw state "+stamp);
                var data=new PlayerDrawSet();
                var rows=new List<DrawData>();
                data.BoringSetup(a,rows,new List<int>(),new List<int>(),a.position,0,a.fullRotation,a.fullRotationOrigin);
                data.cBody=dye;
                foreach(var layer in PlayerDrawLayerLoader.GetDrawLayers(data))layer.DrawWithTransformationAndChildren(ref data);
                var silk=rows.Where(d=>d.texture==maps["Ravel/Silk"]).ToArray();
                var icon=maps[a.GetModPlayer<SaltKnots>().Pattern switch{
                    0=>"Ravel/WhaleFang",1=>"Ravel/Feather",2=>"Ravel/Pearl",_=>"Ravel/Bell"}];
                Check(silk.Length==2 && silk.All(r=>r.shader==dye),"two dyed lappets "+stamp+" "+silk.Length);
                Check(rows.Count(d=>d.texture==icon&&d.shader==0)==(hint?1:0),"owner-only hint "+stamp);
                Check(rows.Any(d=>d.texture==TA.ArmorHead[a.head].Value) &&
                    rows.Any(d=>d.texture==TA.ArmorBodyComposite[a.body].Value) &&
                    rows.Any(d=>d.texture==TA.ArmorLeg[a.legs].Value),"real slots "+stamp);
                batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                try{foreach(var row in rows)if(row.texture!=null)row.Draw(batch);}
                finally{batch.End();}
                device.SetRenderTarget(null);
                using var image=File.Create(Log+"FNA\\"+stamp+".png");
                target.SaveAsPng(image,W,H);
            }
            finally
            {
                device.SetRenderTarget(null);T.myPlayer=view;T.dedServ=saved;T.screenPosition=old;
                display.LowFlash=dim;display.QuietTrails=quiet;
            }
        }
        try
        {
            T.rand=new Terraria.Utilities.UnifiedRandom(231);
            T.myPlayer=0;T.netMode=NetmodeID.SinglePlayer;
            Check(Language.Exists("Mods.Aftertides.Buffs.WhaleSkein.DisplayName") &&
                Language.Exists("Mods.Aftertides.Ravel.Set3"),"knot bilingual keys");
            for(int role=0;role<4;role++)
            {
                var a=actor=T.player[0]=new Player{whoAmI=0,name="Silk",active=true,direction=role%2==0?1:-1};
                var k=a.GetModPlayer<SaltKnots>();
                var top=a.armor[0]=new Item(RavelDress.Piece(role,0));
                var chest=a.armor[1]=new Item(RavelDress.Piece(role,1));
                var legs=a.armor[2]=new Item(RavelDress.Piece(role,2));
                var jewel=a.armor[3]=new Item(RavelDress.Charm(role));
                Check(top.ModItem.IsArmorSet(top,chest,legs),"suit-"+role);
                foreach(var r in a.armor.Take(4))
                {
                    Check(WhaleRecipeCost(r.type)==2 && Language.Exists("Mods.Aftertides.Items."+r.ModItem.Name+".Tooltip"),
                        "support craft "+r.ModItem.Name);
                }
                a.ConsumedManaCrystals=9;a.statMana=90;a.statManaMax2=a.statManaMax=200;
                var v=new Vector2(T.spawnTileX*16+8,T.spawnTileY*16-a.height*.5f);
                bool support=false;
                for(int dy=-48;dy<=86;dy++)
                {
                    var s=v+new Vector2(0,dy*16);
                    var pt=s-new Vector2(a.width,a.height)*.5f;
                    if(Collision.SolidCollision(pt,a.width,a.height)||
                        !Collision.SolidCollision(pt+new Vector2(1,a.height),a.width-2,3,true))continue;
                    v=s;support=true;break;
                }
                Check(support,"natural landing tile");
                a.Center=v+(role==2?new Vector2(0,-48):Vector2.Zero);
                a.gravDir=1;
                void Equip(Vector2 step,bool full=true,bool hidden=false)
                {
                    AdvanceClock(++clock);stride++;
                    a.velocity=step;a.Center+=step;
                    a.controlLeft=step.X<0;a.controlRight=step.X>0;
                    a.controlDown=step.Y>0;a.controlJump=step.Y<0;
                    a.ResetEffects();k.ResetEffects();
                    if(full)
                    {
                        foreach(var part in a.armor.Take(3))part.ModItem.UpdateEquip(a);
                        top.ModItem.UpdateArmorSet(a);
                    }
                    jewel.ModItem.UpdateAccessory(a,hidden);
                    k.PostUpdateEquips();
                    a.head=top.headSlot;a.body=chest.bodySlot;a.legs=legs.legSlot;
                    a.bodyFrame=new Rectangle(0,step.Y!=0?5*56:0,40,56);
                    a.legFrame=new Rectangle(0,step.Y!=0?5*56:step.X!=0?10*56:0,40,56);
                }
                Equip(Vector2.Zero);
                Check(a.head>0&&a.body>0&&a.legs>0&&k.Pattern==role&&
                    !string.IsNullOrWhiteSpace(a.setBonus)&&!a.setBonus.StartsWith("Mods."),"wearable labels "+role);
                var priorHead=TA.ArmorHead[a.head];var priorBody=TA.ArmorBodyComposite[a.body];var priorLeg=TA.ArmorLeg[a.legs];
                int h=a.head,b=a.body,l=a.legs;
                TA.ArmorHead[h]=Supply(maps["Ravel/"+top.ModItem.Name+"_Head"]);
                TA.ArmorBodyComposite[b]=Supply(maps["Ravel/WhaleMantle_Body"]);
                TA.ArmorLeg[l]=Supply(maps["Ravel/WhaleSoles_Legs"]);
                try
                {
                    ActorTextures();
                    var kind=role switch{0=>DamageClass.Melee,1=>DamageClass.Ranged,2=>DamageClass.Magic,_=>DamageClass.Summon};
                    var enemy=new NPC{active=true,width=20,height=20,life=500,lifeMax=500};
                    enemy.Center=a.Center+new Vector2(100,0);
                    var q=new Projectile{active=true,type=ProjectileID.WoodenArrowFriendly,owner=1,DamageType=kind,minion=role==3};
                    void Hit()=>k.OnHitNPCWithProj(q,enemy,default,50);
                    Hit();
                    Check(k.Stage==0&&k.JewelStage(role)==0,"foreign projectile rejected");
                    q.owner=0;Hit();
                    Check(k.Stage==1&&k.JewelStage(role)==1,"first knot "+role);
                    Image($"{role}-Tie",true,false);
                    int n=role==1?8:6;
                    for(int i=0;i<n;i++)
                    {
                        var step=role switch{0=>new Vector2(-8,0),1=>new Vector2(8,-4),2=>new Vector2(0,8),_=>new Vector2(8,0)};
                        Equip(step);
                        if(i==2)
                        {
                            if(role==2)Check(a.manaCost<.9f,"bookmark discount");
                            Image($"{role}-Hint",true,false);
                        }
                    }
                    if(role==2)Equip(Vector2.Zero);
                    if(role==3){Check(k.Stage==2,"minion answer missing");Hit();Equip(Vector2.Zero);}
                    int origin=a.statMana;
                    for(int i=1;i<=24;i++)
                    {
                        Equip(Vector2.Zero);
                        if(i==6)Image($"{role}-Coil",false,true);
                        if(i==9)
                        {
                            Check(k.Window>0&&k.JewelWindow(role)>0,"suit and accessory open together "+role);
                            if(role==0)Check(a.noKnockback&&a.endurance>=.149f,"fang guard");
                            if(role==1)Check(!k.CanConsumeAmmo(new Item(ModContent.ItemType<WhalebinderBow>()),new Item(ItemID.WoodenArrow)),"shuttle saves ammo");
                            if(role==2)Check(a.statMana-origin==30,"merged owner mana "+(a.statMana-origin));
                            if(role==3)
                            {
                                var mod=new NPC.HitModifiers();
                                k.ModifyHitNPCWithProj(q,enemy,ref mod);
                                Check(mod.ArmorPenetration.Value==12&&mod.FinalDamage.ApplyTo(100)>116,"existing minion enhanced");
                            }
                            Image($"{role}-Open",false,true);
                            Image($"{role}-Open",false,true,true);
                        }
                        if(i==16)Image($"{role}-Unwind",false,true);
                    }
                    Check(k.Rest==135,"cannot pile fresh knots");
                    Equip(Vector2.Zero,false,true);
                    Check(k.Pattern<0&&k.Window==0&&k.Rest>0,"unequip keeps debt");
                    k.UpdateDead();
                    Check(k.JewelWindow(role)==0&&k.JewelStage(role)==0,"clear on death");
                    Write($"RAVEL-HOOK role={role} name={top.ModItem.Name} hiddenAccessory=true scriptedHits=true ownerMana={a.statMana-origin} dyeMetadata={dye} images={snapshots.Count}");
                }
                finally{TA.ArmorHead[h]=priorHead;TA.ArmorBodyComposite[b]=priorBody;TA.ArmorLeg[l]=priorLeg;}
            }
            Write($"RAVEL-HOOK PASS ticks={stride} frames={snapshots.Count} peakQueue={peak} fixedInputs=true liveClient=false");
        }
        finally
        {
            Call(fx,"Reset");
            T.player[0]=list;actor=kept;T.myPlayer=me;T.netMode=mode;T.dedServ=dedicated;
            T.rand=random;T.screenPosition=camera;display.QuietTrails=quiet;display.LowFlash=dim;
        }
    }
}
