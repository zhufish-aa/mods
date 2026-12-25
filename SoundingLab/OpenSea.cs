using System;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;

public sealed partial class Probe {
    partial void HighHands(int tick,int id,Player hero,NPC boss,ref int horizontal,ref bool rising);
    partial void MasqueHands(int tick,int id,Player hero,NPC boss,ref int horizontal,ref bool rising);
    // Modernized Mirane CantataNote dodging in Plan() below.
    void Glimpse(Vector2 player,int step){}
    // Third pilot: coast, brake, hop, descend or reverse on real visible silhouettes, every 5 ticks.
    // It has no access to future phase, telegraph timer, AI seed, random number rolls or enemy intent.
    // Check line geometry directly, including loading lanes; sample moving notes at their last displacement.
    // Each candidate is a rough *forecast* only. The chosen action still uses Player.Update on the next tick.
    (int,bool) Plan(Player a,NPC n,Vector2 home,int id,int wish,bool lift,int old,bool oldLift,int step,int school)
    {
        var origin=a.Center;
        if(id==19)Glimpse(origin,step);
        if(Track(id))SeeDial(a,step);
        if(Weaving(id))return WeaveKeys(a,n,home,wish,lift,old,oldLift,school);
        bool grounded=Math.Abs(a.velocity.Y)<.003f&&MathF.Abs(home.Y-origin.Y)<3;
        bool fly=a.wingTimeMax>0&&a.wingTime>6;
        float ceiling=home.Y-(id<5?155:id>=18?365:235);
        Span<Vector2> at=stackalloc Vector2[6];
        float limit=id<4?6f:id<6?7f:8f;
        float xmin=home.X-537,xmax=home.X+537;
        float best=float.MaxValue;
        int chosen=wish;bool jump=lift;
        for(int action=0;action<6;action++){
            int move=action%3-1;bool up=action>=3;
            float cost=(move==old?0:2.2f)+(up==oldLift?0:1)+(move==wish?0:1)+(move==0?1:0);
            Vector2 v=a.velocity,w=origin;
            if(up&&!oldLift&&grounded)v.Y=-5.5f;
            else if(up&&!oldLift&&!fly&&v.Y>0&&origin.Y>home.Y-103)v.Y=-4.35f;
            for(int i=0;i<6;i++){
                for(int j=0;j<5;j++){
                    int t=i*5+j;
                    float accel=(v.X*move<=0&&v.X!=0?.445f:grounded?.168f:.122f);
                    v.X+=Math.Clamp(move*limit-v.X,-accel,accel);
                    if(up&&fly)v.Y=Math.Max(-7.75f,v.Y-.41f);
                    else if(!(up&&v.Y< -4.5f&&t<8))v.Y=Math.Min(10,v.Y+.39f);
                    w+=v;
                    if(w.Y>=home.Y){w.Y=home.Y;v.Y=0;}
                }
                at[i]=w;
                float weight=(7-i)/5f;
                if(w.X<xmin||w.X>xmax)cost+=weight*(21+.4f*Math.Abs(w.X-home.X-537*Math.Sign(w.X-home.X)));
                if(w.Y<ceiling)cost+=weight*((ceiling-w.Y)*.22f+1.5f);
                bool rushing=id==19&&n.velocity.LengthSquared()>18*18;
                bool poised=id==19&&n.velocity.LengthSquared()<1f&&Vector2.DistanceSquared(n.Center,origin)<580*580;
                var h=(n.Center+n.velocity*((i+1)*(rushing?5:4))-w);
                float room=Math.Max(Math.Abs(h.X)-n.width*.5f-18,Math.Abs(h.Y)-n.height*.5f-23);
                if(room<0)cost+=weight*(rushing?42-.65f*room:Track(id)?1.3f:16);
                if(poised){
                    // Step vertically off the visible sightline from a poised dash flank!
                    var sight=origin-n.Center;
                    if(sight.LengthSquared()>400){
                        var u=Vector2.Normalize(sight);
                        float perp=MathF.Abs((w-n.Center).X*(-u.Y)+(w-n.Center).Y*u.X);
                        if(perp<115f)cost+=weight*(115f-perp)*.36f;
                    }
                }
                if(i==5){
                    float d=Vector2.Distance(n.Center,w);
                    cost+=Math.Max(0,d-(school==0?246:355))*.052f;
                    cost+=Math.Abs(w.X-home.X)*.006f;
                    if(!fly&&a.wingTimeMax>0&&w.Y<home.Y-6)cost+=6;
                }
            }
            if(cost>=best)continue;
            if(Track(id))cost+=SeeCost(at,best-cost);
            if(cost>=best)continue;
            foreach(var p in T.ActiveProjectiles){
                if(!p.hostile||p.damage<=0)continue;
                if(p.ModProjectile is CantataNote cn){
                    float weight=0;
                    bool charged=cn.Live;
                    for(int i=0;i<6;i++){
                        Vector2 pos=at[i];
                        Rectangle body=new((int)pos.X-14,(int)pos.Y-22,28,44);
                        float lead=(7-i)/5f;
                        if(cn is SyzygyBeam sb){
                            int dt=(i+1)*5;
                            if(sb.Threatens(body,dt)||sb.Threatens(body,dt+18))weight=Math.Max(weight,lead*(charged?260:145));
                            else { body.Inflate(28,28); if(sb.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?72:42)); }
                        }else if(cn is OssuaryBeam ob){
                            int dt=(i+1)*5;
                            if(ob.Threatens(body,dt)||ob.Threatens(body,dt+18))weight=Math.Max(weight,lead*(charged?260:145));
                            else { body.Inflate(28,28); if(ob.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?72:42)); }
                        }else if(cn is OssuaryPillar op){
                            int dt=(i+1)*5;
                            if(op.Threatens(body,dt)||op.Threatens(body,dt+16))weight=Math.Max(weight,lead*(charged?240:135));
                            else { body.Inflate(24,24); if(op.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?64:36)); }
                        }else if(cn is RubyGrandFan rgf){
                            int dt=(i+1)*5;
                            if(rgf.Threatens(body,dt)||rgf.Threatens(body,dt+14))weight=Math.Max(weight,lead*(charged?250:140));
                            else { body.Inflate(24,24); if(rgf.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?66:34)); }
                        }else if(cn is RubyCoralSpire rcs){
                            int dt=(i+1)*5;
                            if(rcs.Threatens(body,dt)||rcs.Threatens(body,dt+14))weight=Math.Max(weight,lead*(charged?240:135));
                            else { body.Inflate(22,22); if(rcs.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?62:34)); }
                        }else if(cn is RubyVelvetWave rvw){
                            int dt=(i+1)*5;
                            if(rvw.Threatens(body,dt)||rvw.Threatens(body,dt+12))weight=Math.Max(weight,lead*(charged?245:130));
                            else { body.Inflate(22,22); if(rvw.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?60:32)); }
                        }else if(cn is RubyRibbonRope rrr){
                            int dt=(i+1)*5;
                            if(rrr.Threatens(body,dt)||rrr.Threatens(body,dt+12))weight=Math.Max(weight,lead*(charged?250:140));
                            else { body.Inflate(20,20); if(rrr.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?64:34)); }
                        }else if(cn is RubyMarionetteThread rmt){
                            int dt=(i+1)*5;
                            if(rmt.Threatens(body,dt)||rmt.Threatens(body,dt+14))weight=Math.Max(weight,lead*(charged?245:130));
                            else { body.Inflate(20,20); if(rmt.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?58:30)); }
                        }else if(cn is RubyChandelier rch){
                            int dt=(i+1)*5;
                            if(rch.Threatens(body,dt)||rch.Threatens(body,dt+14))weight=Math.Max(weight,lead*(charged?250:140));
                            else { body.Inflate(24,24); if(rch.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?66:34)); }
                        }else if(cn is NoctilucaOpalBeam nob){
                            int dt=(i+1)*5;
                            if(nob.Threatens(body,dt)||nob.Threatens(body,dt+16))weight=Math.Max(weight,lead*(charged?260:145));
                            else { body.Inflate(26,26); if(nob.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?70:38)); }
                        }else if(cn is NoctilucaMoonbud nmb){
                            int dt=(i+1)*5;
                            if(nmb.Threatens(body,dt)||nmb.Threatens(body,dt+14))weight=Math.Max(weight,lead*(charged?225:125));
                            else { body.Inflate(20,20); if(nmb.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?56:30)); }
                        }else if(cn is NoctilucaCalyxJaw ncj){
                            int dt=(i+1)*5;
                            if(ncj.Threatens(body,dt)||ncj.Threatens(body,dt+14))weight=Math.Max(weight,lead*(charged?235:130));
                            else { body.Inflate(22,22); if(ncj.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?60:32)); }
                        }else if(cn is MeridianRhumbSpiral mrs){
                            int dt=(i+1)*5;
                            if(mrs.Threatens(body,dt)||mrs.Threatens(body,dt+16))weight=Math.Max(weight,lead*(charged?260:145));
                            else { body.Inflate(26,26); if(mrs.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?72:40)); }
                        }else if(cn is MeridianLattice ml){
                            int dt=(i+1)*5;
                            if(ml.Threatens(body,dt)||ml.Threatens(body,dt+16))weight=Math.Max(weight,lead*(charged?240:135));
                            else { body.Inflate(20,20); if(ml.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?60:34)); }
                        }else if(cn is MeridianConstellation mc){
                            int dt=(i+1)*5;
                            if(mc.Threatens(body,dt)||mc.Threatens(body,dt+14))weight=Math.Max(weight,lead*(charged?220:120));
                            else { body.Inflate(20,20); if(mc.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?56:30)); }
                        }else if(cn is MeridianSextant ms){
                            int dt=(i+1)*5;
                            if(ms.Threatens(body,dt)||ms.Threatens(body,dt+14))weight=Math.Max(weight,lead*(charged?235:130));
                            else { body.Inflate(22,22); if(ms.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?62:34)); }
                        }else if(cn is MiraneBeam mb){
                            int dt=(i+1)*5;
                            if(mb.Threatens(body,dt)||mb.Threatens(body,dt+18))weight=Math.Max(weight,lead*(charged?260:145));
                            else { body.Inflate(28,28); if(mb.Threatens(body,dt))weight=Math.Max(weight,lead*(charged?72:42)); }
                        }else if(cn is MiraneRift){
                            if(cn.Colliding(p.Hitbox,body)==true)weight=Math.Max(weight,lead*(charged?180:65));
                            else { body.Inflate(22,22); if(cn.Colliding(p.Hitbox,body)==true)weight=Math.Max(weight,lead*(charged?42:18)); }
                        }else{
                            float tt=(i+1)*5f;
                            var q=p.Center+p.velocity*tt-pos;
                            if(Math.Abs(q.X)<32&&Math.Abs(q.Y)<40)weight=Math.Max(weight,lead*(charged?155:48));
                            else if(Math.Abs(q.X)<56&&Math.Abs(q.Y)<64)weight=Math.Max(weight,lead*(charged?28:12));
                        }
                    }
                    cost+=weight;if(cost>=best)break;
                    continue;
                }
                if(p.ModProjectile is not Echo e)continue;
                EchoMode mode=(EchoMode)(int)p.ai[1];
                bool beam=mode is EchoMode.Beam or EchoMode.Compass;
                bool tell=mode==EchoMode.Tell;
                var d=p.Center-origin;
                if(!beam&&!tell&&(Math.Abs(d.X)>W*.5f||Math.Abs(d.Y)>H*.5f))continue;
                bool live=e.CanDamage()!=false;
                Vector2 vel=p.velocity;
                var diff=p.position-p.oldPosition;
                if(diff.LengthSquared() is >.4f and <361f&&mode is EchoMode.Wave or EchoMode.Curl or EchoMode.Orbit)vel=diff;
                float worst=0;
                for(int i=0;i<6;i++){
                    var point=at[i];
                    float frac=(7-i)/5f;
                    if(beam){
                        var box=new Rectangle((int)point.X-13,(int)point.Y-20,26,40);
                        if(e.Colliding(p.Hitbox,box)==true)worst=Math.Max(worst,frac*(live?158:(i<2?15:73)));
                        else {box.Inflate(15,15);if(e.Colliding(p.Hitbox,box)==true)worst=Math.Max(worst,frac*(live?27:16));}
                    }else if(tell){
                        var dir=new Vector2(-vel.Y,vel.X);
                        float edge=n.height*.5f+27-Math.Abs(Vector2.Dot(point-p.Center,dir));
                        if(Vector2.Dot(point-p.Center,vel)>0&&edge>0){
                            if(id==19)worst+=frac*(.4f+edge*.36f)*(i<2?.2f:1);
                            else worst=Math.Max(worst,frac*(i<2?4:62));
                        }
                    }else{
                        float t=(i+1)*5;
                        var q=p.Center+vel*t-point;
                        if(mode==EchoMode.Arc)q.Y+=.5f*p.ai[2]*t*t;
                        float dx=Math.Max(0,Math.Abs(q.X)-Math.Abs(vel.X)*2),dy=Math.Max(0,Math.Abs(q.Y)-Math.Abs(vel.Y)*2);
                        if(dx<21&&dy<30)worst=Math.Max(worst,frac*(live?128:31));
                        else if(dx<40&&dy<49)worst=Math.Max(worst,frac*(live?16:5));
                    }
                }
                cost+=worst;
                if(cost>=best)break;
            }
            if(cost<best){best=cost;chosen=move;jump=up;}
        }
        return(chosen,jump);
    }
    // Isolated FNA evaluation only. Each fixture sets the prior milestones once, not the one under test.
    // No teleport, hit modification, player position edits, health injections or invulnerability after the bell.
    void OpenSea(Vector2 home, Action<Player> collision, string pick){
        const BindingFlags privateInstance=BindingFlags.NonPublic|BindingFlags.Instance;
        var gauge=typeof(Navigator).GetField("Charge",privateInstance);
        var reply=typeof(Navigator).GetMethod("Answer",privateInstance);
        var code=ProgramType("WakeBook");
        int wins=0,total=0;
        Repertoire lastComparison=null;
        foreach(var key in pick.Split(',',StringSplitOptions.RemoveEmptyEntries)){
            var arg=key.Split('.');
            int id=int.Parse(arg[0])-1;
            int school=arg.Length>1?int.Parse(arg[1]):1;
            int kit=arg.Length>2?int.Parse(arg[2]):id-1;
            int lane=arg.Length>3?int.Parse(arg[3]):0;
            dialWatch=Environment.GetEnvironmentVariable("AFTERTIDES_HOURS");
            dialStar=-999;
            int outfit=arg.Length>4?int.Parse(arg[4]):0;
            int difficulty=arg.Length>5?int.Parse(arg[5]):0;
            int seed=arg.Length>6?int.Parse(arg[6]):101;
            int pennant=arg.Length>7?int.Parse(arg[7]):-1;
            var compare=Repertoire.Parse(arg,key,lastComparison);
            lastComparison=null;
            int fit=compare?.Gear??kit;
            T.GameMode=difficulty;
            T.rand=new Terraria.Utilities.UnifiedRandom(seed);
            AdvanceClock(0);
            visualSeed=new Terraria.Utilities.UnifiedRandom(716885);
            T.screenPosition=home-new Vector2(W/2,H/2);
            LocalHands.Sunk=false;LocalHands.Count=0;LocalHands.Chain="";
            bool reprise=compare?.Encore??(kit==19&&id==19);
            bool otherBank=id%5==1&&kit==id+1;
            bool forkFirst=compare==null&&id%5==2&&kit==id-2;
            Check(id>=1&&id<20&&kit>=0&&(kit<id||reprise||otherBank)&&school>=0&&school<4,"selection "+key);
            foreach(var p in T.ActiveProjectiles)p.active=false;
            foreach(var v in T.ActiveItems)v.active=false;
            foreach(var f in T.ActiveNPCs)if(f.ModNPC is TideLord or UndertowShade)f.active=false;
            T.netMode=NetmodeID.Server;T.myPlayer=255;
            var step=ModContent.GetInstance<Voyage>();step.ClearWorld();ModContent.GetInstance<Crossing>().ClearWorld();
            T.hardMode=id>=5;
            NPC.downedBoss1=id>=1;NPC.downedBoss2=id>=3;NPC.downedBoss3=id>=4;
            NPC.downedMechBossAny=id>=6;NPC.downedPlantBoss=id>=8;NPC.downedGolemBoss=id>=9;NPC.downedMoonlord=id>=10;
            for(int z=0;z<id+(reprise?1:0)-(forkFirst?1:0);z++)Voyage.Record(z);
            if(otherBank)Voyage.Record(kit);
            Check(Voyage.Cleared(kit)&&(!forkFirst||!Voyage.Cleared(id-1)),"equipment start "+key);
            actor=T.player[0]=new Player();actor.whoAmI=0;actor.active=true;actor.dead=false;actor.ghost=false;
            int originShift=int.TryParse(Environment.GetEnvironmentVariable("AFTERTIDES_COURT_X"),out int startX)?Math.Clamp(startX,-320,320):0;
            actor.name="Turnglass";actor.Center=home+new Vector2(originShift,0);actor.direction=1;
            actor.ConsumedLifeCrystals=id<2?6:id<3?9:id<4?12:15;
            actor.ConsumedLifeFruit=id<6?0:id<8?8:20;
            actor.ConsumedManaCrystals=id<3?5:9;
            int maxlife=100+actor.ConsumedLifeCrystals*20+actor.ConsumedLifeFruit*5;
            actor.statLife=actor.statLifeMax=actor.statLifeMax2=maxlife;
            actor.statMana=actor.statManaMax=actor.statManaMax2=(actor.ConsumedManaCrystals+1)*20;
            actor.inventory[0]=new Item(ModContent.ItemType<TideAtlas>());
            var g=actor.inventory[1]=new Item((int)Call(code,"For",kit,school));
            actor.selectedItem=1;
            actor.inventory[12]=new Item(id<4?ItemID.LesserHealingPotion:id<7?ItemID.HealingPotion:id<10?ItemID.GreaterHealingPotion:ItemID.SuperHealingPotion,10);
            int blue=outfit>=4&&id>=5 ? (id>=9 ? ItemID.SuperManaPotion : ItemID.GreaterManaPotion) : ItemID.ManaPotion;
            actor.inventory[13]=new Item(blue,120);
            (int,int,int) baseGear=id switch {
                <3=>(ItemID.SilverHelmet,ItemID.SilverChainmail,ItemID.SilverGreaves),
                5=>(ItemID.MoltenHelmet,ItemID.MoltenBreastplate,ItemID.MoltenGreaves),
                6 or 7=>(ItemID.AdamantiteHelmet,ItemID.AdamantiteBreastplate,ItemID.AdamantiteLeggings),
                10 or 11 or 12=>(ItemID.VortexHelmet,ItemID.VortexBreastplate,ItemID.VortexLeggings),
                _=>(0,0,0)
            };
            int ready=id<3?-1:id<5?0:id<8?-1:id<10?1:id<13?-1:id<18?2:3;
            if(ready>=0)for(int part=0;part<3;part++)actor.armor[part]=Suit(ready,part);
            else{actor.armor[0]=new Item(baseGear.Item1);actor.armor[1]=new Item(baseGear.Item2);actor.armor[2]=new Item(baseGear.Item3);}
            actor.armor[3]=new Item(id<4?ItemID.HermesBoots:ItemID.LightningBoots);
            actor.armor[4]=new Item(id<5?ItemID.CloudinaBottle:id<10?ItemID.FairyWings:ItemID.WingsSolar);
            actor.armor[5]=new Item(Id("Trinket",fit));
            if(id>=4)actor.armor[6]=new Item((int)Call(code,"Charm",school));
            if(id>=5)actor.armor[7]=new Item(school==2?ItemID.ManaFlower:ItemID.CharmofMyths);
            if(outfit>0){
                // A second pass with attainable gear, never hidden damage or health multipliers.
                // Set the actual consumables' buffs in the test fixture, to avoid UI-only QuickBuff.
                if(id==3){
                    actor.armor[0]=new Item(ItemID.ShadowHelmet);actor.armor[1]=new Item(ItemID.ShadowScalemail);
                    actor.armor[2]=new Item(ItemID.ShadowGreaves);
                    actor.armor[6]=new Item(ItemID.BandofRegeneration);actor.armor[7]=new Item(ItemID.SharkToothNecklace);
                }
                if(id==6||id==7){
                    if(school==1) actor.armor[0]=new Item(ItemID.AdamantiteMask);
                    if(school==2) actor.armor[0]=new Item(ItemID.AdamantiteHeadgear);
                    if(school==3){
                        actor.armor[0]=new Item(ItemID.SpiderMask);actor.armor[1]=new Item(ItemID.SpiderBreastplate);
                        actor.armor[2]=new Item(ItemID.SpiderGreaves);
                    }
                }
                if(difficulty>=1&&id>=5){
                    actor.extraAccessory=true;
                    actor.armor[8]=new Item(ItemID.CrossNecklace);
                }
                if(difficulty==2){
                    actor.armor[id>=5?9:8]=new Item(id>=5?ItemID.ObsidianShield:ItemID.Shackle);
                }
                if(id==9&&school==1){
                    actor.armor[0]=new Item(ItemID.ShroomiteHeadgear);actor.armor[1]=new Item(ItemID.ShroomiteBreastplate);
                    actor.armor[2]=new Item(ItemID.ShroomiteLeggings);
                    actor.armor[6]=new Item(ItemID.RangerEmblem);
                }
                if(id>=10&&id<=12&&school!=1){
                    (int a,int b,int c)=school switch{
                        0=>(ItemID.SolarFlareHelmet,ItemID.SolarFlareBreastplate,ItemID.SolarFlareLeggings),
                        2=>(ItemID.NebulaHelmet,ItemID.NebulaBreastplate,ItemID.NebulaLeggings),
                        _=>(ItemID.StardustHelmet,ItemID.StardustBreastplate,ItemID.StardustLeggings)
                    };
                    actor.armor[0]=new Item(a);actor.armor[1]=new Item(b);actor.armor[2]=new Item(c);
                }
                if(id==4)actor.armor[7]=new Item(ItemID.ObsidianShield);
                if(id<4&&id!=3){
                    actor.armor[6]=new Item(ItemID.BandofRegeneration);actor.armor[7]=new Item(ItemID.SharkToothNecklace);
                }
                foreach(int buff in new[]{BuffID.Ironskin,BuffID.Regeneration,BuffID.Swiftness,BuffID.WellFed,BuffID.Endurance})
                    actor.AddBuff(buff,60*240,true);
                if(school==2)actor.AddBuff(BuffID.MagicPower,60*240,true);
                if(school==3)actor.AddBuff(BuffID.Summoning,60*240,true);
                if(outfit>=4&&school==2)actor.AddBuff(BuffID.ManaRegeneration,60*240,true);
            }
            if(outfit>=2){
                for(int part=0;part<3;part++)actor.armor[part]=new Item(global::Aftertides.Wardrobe.Piece(fit,school,part));
                if(outfit>=3)actor.armor[5]=new Item(JewelBook.For(fit,school));
            }
            T.screenWidth=W;T.screenHeight=H;T.myPlayer=255;
            actor.Update(0);
            var seam=actor.GetModPlayer<UndertideStitch>();
            var gem=actor.GetModPlayer<JewelRelay>();
            int jewelCount=0, activeJewel=0, lastJewel=0, peakJewel=0, jewelHits=0;
            if(outfit>=3)Check(gem.Slot==fit*4+school,"jewel activation "+key);
            int activeSeam=0, coolSeam=0, accentCount=0, cueMax=0, lastWindow=0;
            if(outfit>=2)Check(actor.setBonus==global::Aftertides.Wardrobe.Perk(fit,school),"suit activation "+key);
            
            // An actual saved relay opening, including its once-only join preference.
            // The relay tests separately traverse and earn both choices in all chapters.
            var charter=ModContent.GetInstance<SkyRelay>();charter.ClearWorld();
            var crew=actor.GetModPlayer<SkyCrew>();
            if(pennant>=0){
                charter.LoadWorldData(new Terraria.ModLoader.IO.TagCompound{["flight"]=(1<<(pennant+1))-1});
                JipSend(0,83,2,0,0,0,0,0,(byte)(pennant+1));
            }
            Check(crew.Style==pennant,"pennant restored at join "+key);
            int replies=0,cuts=0,starts=0,activations=0,priorFlight=0,priorCuts=0,previousStage=0;
            Check(Voyage.Cleared(id)==reprise&&(bool)Ask("TryCall",actor,id),"launch "+id);
            var n=T.npc.First(z=>z.active&&z.ModNPC is TideLord);
            var nav=actor.GetModPlayer<Navigator>();
            ScoreHook.Reset(n);
            Write($"CAST {key} kit={g.Name} armor={actor.armor[0].Name} start={actor.statLife} target={n.life} def={actor.statDefense} damage={actor.GetWeaponDamage(g)} mode={difficulty} kit={outfit} seed={seed}");
            int maximumCrew=0;
            int footTicks=0,footDrops=0;
            int sickness=0, depleted=0,turn=-1,totalTicks=0,losses=0,phase=-1,replyCount=0,travel=0,absent=0,peak=0,maxhurt=0,hurt=0;
            LocalHands.Sunk=false;
            int horizontal=turn;bool rising=false;
            int dashHold=0,hopLock=0,flight=0;
            const int limit=60*245;
            int threshold=actor.inventory[12].healLife;
            bool movie=Environment.GetEnvironmentVariable("AFTERTIDES_POST_FILM")=="yes";
            bool excerpt=int.TryParse(Environment.GetEnvironmentVariable("AFTERTIDES_TAKE"),out int length)&&length is >=120 and <=1800;
            bool snap=movie||excerpt||Environment.GetEnvironmentVariable("AFTERTIDES_STUDY")!="yes";
            lensPrefix=Environment.GetEnvironmentVariable("AFTERTIDES_LENS");
            spriteLens=!string.IsNullOrEmpty(lensPrefix);lensKit=kit;lensJob=school;
            bool heat=spriteLens&&Environment.GetEnvironmentVariable("AFTERTIDES_PREHEAT")=="1";
            int startAt=excerpt&&int.TryParse(Environment.GetEnvironmentVariable("AFTERTIDES_TAKE_OFFSET"),out int offset)?Math.Clamp(offset,0,limit-length):0;
            bool complete=!excerpt;
            if((excerpt&&startAt==0)||movie){
                Check(!excerpt||spriteLens,"excerpt requires a named lens");
                paceFilm=true;
                OpenMovie(excerpt?$"{lensPrefix}-{id+1:00}-K{kit:00}C{school}":(string.IsNullOrWhiteSpace(lensPrefix)?"Wide":lensPrefix+"-Wide")+"-"+key,60);
            }
            if(snap){Call(ProgramType("TideFX"),"Reset"); Call(ProgramType("AbyssalCinema"),"Reset"); Call(ProgramType("SurgeFragments"),"Replay",true); Call(ProgramType("WakeImpacts"),"Replay",true);}
            using var measure=Meter.Start(Log,key,actor,n);
            try{
            var courtLabel=Environment.GetEnvironmentVariable("AFTERTIDES_COURT");
            if(id==19&&courtLabel!=null&&courtLabel.All(char.IsLetterOrDigit)&&courtLabel.Length is >0 and <32)
                currentCourt=new CourtRun(Log,courtLabel,key,lane,s=>Write(s),ProgramType("TideFX"),originShift);
            compare?.Start(actor,n,g,home);
            for(int k=0;k<limit&&n.active&&!actor.dead&&!LocalHands.Sunk;k++){
                currentCourt?.Begin(k,actor);
                AdvanceClock(k);ScoreHook.tick=k;
                float hgt=home.Y-actor.Center.Y,x=actor.Center.X-home.X;
                var delta=n.Center-actor.Center;
                T.myPlayer=0;
                T.screenPosition=actor.Center-new Vector2(W/2,H/2);
                int far=id<4?342:id<8?400:488;
                if(school==0)far-=72;
                if(x< -far)turn=1;if(x>far)turn=-1;
                int beats=id<5?118:id<8?151:168;
                int timing=(k+29*(currentCourt!=null&&lane is 7 or 9?2:lane==17?16:lane))%beats;
                bool up=id<5?(timing<18||timing>=30&&timing<46):timing<(id<8?55:68)&&hgt<310;
                if(lane>0){
                    // Optional short-horizon evasion. The path planner only reads objects now visible in its viewport.
                    int dtime=id<5?8:11;
                    var likely=actor.Center+actor.velocity*dtime;
                    int risk=0;float north=0;
                    foreach(var bullet in T.ActiveProjectiles){
                        if(!bullet.hostile||bullet.damage<=0||Vector2.DistanceSquared(bullet.Center,actor.Center)>280*280)continue;
                        var gap=bullet.Center+bullet.velocity*dtime-likely;
                        if(Math.Abs(gap.X)>41||Math.Abs(gap.Y)>65)continue;
                        risk++;
                        north+=gap.Y;
                    }
                    if(dashHold>0)dashHold--;
                    if(risk>0&&dashHold==0&&hopLock==0&&hgt<280){
                        dashHold=11;hopLock=21;
                        flight=north>0||hgt<18?1:-1;
                    }
                    if(hopLock>0)hopLock--;
                    if(dashHold>0)up=flight>0;
                    if(hgt>325)up=false;
                    if(id>=5&&actor.wingTime<8&&hgt>12)up=false;
                }
                if(Math.Abs(x)>580)turn=x<0?1:-1;
                if(lane>=2){
                    if(k%5==0)(horizontal,rising)=Plan(actor,n,home,id,turn,up,horizontal,rising,k,school);
                    if(Math.Abs(x)>546)horizontal=x<0?1:-1;
                    if(hgt>267||actor.wingTimeMax>0&&actor.wingTime<7&&hgt>15)rising=false;
                }else{horizontal=turn;rising=up;}
                if(lane==3){
                    // Deliberate suit input trials: hold ground then launch; later draw a right angle.
                    int pose=k%492;
                    if(kit==1){
                        if(pose<58){horizontal=0;rising=false;}
                        else if(pose<103){horizontal=x>64?-1:1;rising=false;}
                    }
                    if(kit==16){
                        if(pose<60){horizontal=0;rising=false;}
                        else if(pose<98){horizontal=x>144?-1:1;rising=false;}
                        else if(pose<142){horizontal=0;rising=true;}
                    }
                }
                if(lane==4 && (outfit<3 || jewelCount==0 || accentCount==0)){
                    // Each of these is a human reproducible input phrase, never an equipment override.
                    // Pick a small cost to take the phrase, then go back to evasion once it has fired.
                    int pulse=k%107;
                    switch(kit*4+school){
                        case 0: // step through the closing gap on the same creature, leaving after a half beat.
                            if(MathF.Abs(x)<474&&delta.LengthSquared()<280*280){
                                horizontal=Math.Sign(delta.X);
                                rising=delta.Y< -56&&pulse<52&&(pulse<19||pulse>=26);
                            }
                            break;
                        case 5: // start up, spend the bottle while the mark is below.
                            rising=gem.Stage>0 ? (pulse%12>1 && hgt<245) : (pulse<17||pulse>=23&&pulse<40);
                            break;
                        case 6: // make a high-mana cast on the pier and climb 4 tiles while it travels.
                            rising=gem.Stage>0&&(pulse<18||pulse>=24&&pulse<44);
                            break;
                        case 8: // double jump, change sides over the deck.
                            rising=pulse<18||pulse>=23&&pulse<41;
                            if(pulse<53&&Math.Abs(x)<440)horizontal=(x<0?1:-1)*(pulse<14?1:-1);
                            break;
                        case 42: // cast upwards from below; then climb through the horizontal.
                            rising=gem.Stage>0 && hgt<395 && actor.wingTime>7;
                            break;
                    }
                }
                currentCourt?.Control(ref horizontal,ref rising);
                HighHands(k,id,actor,n,ref horizontal,ref rising);
                MasqueHands(k,id,actor,n,ref horizontal,ref rising);
                ReadClockKeys(k,id,actor,n,home,ref horizontal,ref rising);
                // A second route. Release the movement keys after the sand
                // seal has been on the screen for two ticks. No mutation of
                // velocity, the target, the seal age, or the response flag.
                if(lane==17&&id==12&&n.ModNPC is TideLord cantor){
                    var sign=cantor.CanticleReply();
                    if(sign.invite==1&&sign.age>=2&&sign.age<=27&&sign.answer==0){
                        horizontal=0;rising=false;
                    }
                }
                actor.controlRight=horizontal>0;
                actor.controlLeft=horizontal<0;
                // Explicit key-release lane. The locomotor can request lift
                // repeatedly; an actuator physically releases jump before a new press.
                if((lane==16||lane==17) && actor.controlJump && Math.Abs(actor.velocity.Y)<.01f && hgt<5)rising=false;
                actor.controlJump=rising;

                // A dedicated server has no module to receive the ten-minion offline achievement.
                // Preserve all equipped slots, but cap pilot commands at eight in headless runs: earlier triggers may count two incoming summons.
                actor.controlUseItem=(school!=3||actor.slotsMinions<Math.Min(8,actor.maxMinions))&&k%3!=0;
                int forecast=school==0?5:school==3?1:Math.Min(21,(int)(delta.Length()/18f));
                if(lane>=2&&school!=3){
                    float speed=g.ModItem is Gift?Math.Max(g.shootSpeed,11f):38f;
                    forecast=(int)Math.Clamp(delta.Length()/speed,4,g.ModItem is Gift?22:14);
                }
                var lead=delta+n.velocity*forecast;
                if(currentCourt!=null)lead=currentCourt.Aim(lead);
                T.mouseX=(int)(W/2+Math.Clamp(lead.X,-W/2+1,W/2-1));T.mouseY=(int)(H/2+Math.Clamp(lead.Y,-H/2+1,H/2-1));
                compare?.Control(k);
                if(compare==null&&school==3&&outfit>=3&&k%96==65&&ProjectileID.Sets.MinionTargettingFeature[g.shoot]&&MathF.Abs(delta.X)<W*.47f&&MathF.Abs(delta.Y)<H*.47f){
                    int mx=T.mouseX,my=T.mouseY;
                    var pickAim=lane is 13 or 14 or 15 && currentCourt!=null ? lead : delta;
                    T.mouseX=(int)(W*.5f+pickAim.X);T.mouseY=(int)(H*.5f+pickAim.Y);
                    actor.MinionNPCTargetAim(false);
                    T.mouseX=mx;T.mouseY=my;
                }
                if(lane==4&&school==2&&(kit==1||kit==8)&&gem.Stage==1&&2*actor.statMana<actor.statManaMax2&&k%18==0)actor.QuickMana();
                if(school==2&&actor.statMana<Math.Max(g.mana*2,15)&&k%7==0)actor.QuickMana();
                if(actor.statLife<=maxlife-threshold&&actor.potionDelay<=0&&k%9==0)actor.QuickHeal();
                if(Environment.GetEnvironmentVariable("AFTERTIDES_SHOWCASE")=="1"){
                    if(actor.statLife<maxlife*0.42f)actor.statLife=maxlife;
                }
                int hp=actor.statLife;
                T.myPlayer=255;actor.Update(0);T.myPlayer=255;
                if(seam.Window>0)activeSeam++;
                if(gem.Window>0)activeJewel++;
                if(gem.Window>lastJewel)jewelCount++;
                peakJewel=Math.Max(gem.Stage,peakJewel);
                lastJewel=gem.Window;
                int shotsBefore=ScoreHook.hits;
                if(seam.Rest>0)coolSeam++;
                cueMax=Math.Max(cueMax,seam.Stage);
                if(seam.Window>lastWindow)accentCount++;
                lastWindow=seam.Window;
                if((int)gauge.GetValue(nav)>=5 && (bool)reply.Invoke(nav,null)){replyCount++;if(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AFTERTIDES_TINES")))Write($"TINES V id={id+1} t={k}");}
                if(crew.Flight>priorFlight){starts++;priorCuts=previousStage=0;}
                if(crew.Flight>0){
                    activations++;
                    if(crew.Stage==2&&previousStage!=2)replies++;
                    cuts+=Math.Max(0,crew.Cuts-priorCuts);
                    priorCuts=crew.Cuts;previousStage=crew.Stage;
                }
                priorFlight=crew.Flight;
                n.UpdateNPC(n.whoAmI);
                if(id is 0 or 5 or 17&&n.ModNPC is TideLord shoe){
                    var sole=shoe.ReadHeel();
                    if(sole.ground)footTicks++;
                    if(sole.impact>2){
                        footDrops++;
                        Write($"SOLE {key} k={k} foot={n.Bottom.X:F1},{n.Bottom.Y:F1} phase={n.ai[1]} a={n.ai[0]-2} impact={sole.impact:F2} charge={sole.contact}");
                    }
                }
                if(id is 17 or 18 or 19)Call(ProgramType("AbyssalCinema"),"TickDirector");
                T.myPlayer=0;
                try{T.netMode=NetmodeID.SinglePlayer;collision(actor);}finally{T.netMode=NetmodeID.Server;}
                int hostile=0;
                for(int z=0;z<T.maxProjectiles;z++){
                    if(LocalHands.Sunk)break;
                    var q=T.projectile[z];if(!q.active)continue;
                    T.myPlayer=0;
                    try{if(q.hostile){T.netMode=NetmodeID.SinglePlayer;hostile++;}q.Update(z);}
                    finally{T.netMode=NetmodeID.Server;}
                }
                if(lastJewel>0)jewelHits+=ScoreHook.hits-shotsBefore;
                if(kit==10&&lane==4&&school==2&&k<900&&(ScoreHook.hits>shotsBefore||k%60==0)) {
                    var paid=gem.GetType().GetField("spent",privateInstance).GetValue(gem);
                    Write($"PRISM {k} dx={(int)delta.X} dy={(int)delta.Y} h={(int)hgt} mana={actor.statMana} stage={gem.Stage} spent={paid} strikes={ScoreHook.hits-shotsBefore}");
                }
                if(n.active&&(int)n.ai[1]!=phase){phase=(int)n.ai[1];Write($"CUE {id+1:00}.{phase} {k} hp={actor.statLife} boss={n.life}");}
                T.myPlayer=255;
                if(snap&&(movie||n.active&&!actor.dead&&!LocalHands.Sunk)){
                    bool record=spriteLens?(n.active&&StudyCel(id,n,k)):k==332||k==942||k==1600||k==2850||k==3730||movie&&k%2==0;
                    if(excerpt&&k==startAt&&startAt>0){
                        Check(spriteLens,"excerpt requires a named lens");paceFilm=true;
                        OpenMovie($"{lensPrefix}-{id+1:00}-K{kit:00}C{school}-at{startAt}",60);
                    }
                    if(excerpt&&k==length+startAt){
                        FinishMovie();paceFilm=false;Check(captured==length,"noncontinuous take");complete=true;
                        Write($"TAKE {key} continuous={captured}Hz60 first={startAt} last={k-1}");
                    }
                    if(paceFilm) {
                        clipOnly=!record;
                        try{ActorTest(n,k,id);}finally{clipOnly=false;}
                    }
                    else if(record)ActorTest(n,k,id);
                    else if(excerpt&&k>=startAt-38&&k<startAt){
                        clipOnly=true;try{ActorTest(n,k,id);}finally{clipOnly=false;}
                    }
                    else if(heat&&!paceFilm&&!excerpt){
                        for(int pre=1;pre<=38;pre++)if(StudyCel(id,n,k+pre,pre)){
                            clipOnly=true;
                            try {ActorTest(n,k,id);} finally {clipOnly=false;}
                            break;
                        }
                    }
                }
                currentCourt?.Sample(n);
                measure?.Add(k);
                maximumCrew=Math.Max(maximumCrew,(int)actor.slotsMinions);totalTicks++;
                if(actor.HasBuff(BuffID.ManaSickness))sickness++;
                if(actor.statMana < g.mana)depleted++;
                if(actor.statLife<hp){losses++;hurt+=hp-actor.statLife;maxhurt=Math.Max(maxhurt,hp-actor.statLife);}
                travel=Math.Max(travel,(int)Math.Abs(x));
                if(delta.LengthSquared()>660*660)absent++;
                peak=Math.Max(peak,hostile);
                Check(Math.Abs(hgt)<1000&&Math.Abs(x)<(Environment.GetEnvironmentVariable("AFTERTIDES_EXTEND")=="1"?1400:970),"escaped pier "+key);
                if(compare?.Observe()==true)break;
            }
            // Show the real final hit and the native projectiles finishing,
            // not a held pre-kill screen. Preserve the encounter result.
            if(movie&&paceFilm&&!n.active&&n.life<=0&&!actor.dead&&!LocalHands.Sunk&&Voyage.Cleared(id)){
                int h=actor.statLife;
                int tail=0;
                int caches=0;float maximumDrift=0;
                var spawnPoint=Vector2.Zero;
                for(;tail<(id==19&&difficulty>0?98:54)&&!actor.dead&&!LocalHands.Sunk;tail++){
                    int k=totalTicks+tail;
                    if(id==19&&difficulty>0)foreach(var drop in T.ActiveItems){
                        if(drop.ModItem is not LastTideCache)continue;
                        if(caches==0)spawnPoint=drop.Center;
                        drop.UpdateItem(drop.whoAmI);
                        if(caches<86)maximumDrift=Math.Max(maximumDrift,Vector2.Distance(drop.Center,spawnPoint));
                        caches++;
                    }
                    AdvanceClock(k); ScoreHook.tick=k;
                    T.myPlayer=255;
                    actor.controlUseItem=actor.controlUseTile=false;
                    actor.controlLeft=actor.controlRight=actor.controlJump=false;
                    actor.Update(0);
                    foreach(var guard in T.ActiveNPCs)if(guard.ModNPC is UndertowShade)guard.UpdateNPC(guard.whoAmI);
                    if(id is 17 or 18 or 19)Call(ProgramType("AbyssalCinema"),"TickDirector");
                    for(int z=0;z<T.maxProjectiles;z++){
                        var pending=T.projectile[z];if(!pending.active)continue;
                        T.myPlayer=0;
                        try{if(pending.hostile)T.netMode=NetmodeID.SinglePlayer;pending.Update(z);}
                        finally{T.netMode=NetmodeID.Server;T.myPlayer=255;}
                    }
                    clipOnly=true;
                    try{ActorTest(n,k,id);}finally{clipOnly=false;}
                }
                if(id==19&&difficulty>0)Write($"DAWN-CACHE {key} activeItemTicks={caches} origin={spawnPoint} peakDrift86={maximumDrift:F2}");
                Write($"AFTER-CUE {key} real post-kill ticks={tail} health={h}>{actor.statLife}");
            }
            }finally{
                currentCourt?.Dispose();currentCourt=null;
                compare?.Stop();
                if(snap){
                    var shards=ProgramType("SurgeFragments");
                    Call(ProgramType("WakeImpacts"),"Replay",false);
                    try {
                        string hits=string.Join("/",Enumerable.Range(0,5).Select(i=>(int)Call(shards,"ReplayCount",i)));
                        Write($"LIVE-MOTES {key}: fire/break/player/drop/boss={hits} overflow={ProgramType("TideFX").GetProperty("Overflow", System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).GetValue(null)}");
                    }finally{Call(shards,"Replay",false);}
                }
            }
            if(paceFilm){
                FinishMovie();paceFilm=false;
                if(excerpt&&captured==length&&totalTicks>=length+startAt){
                    complete=true;Write($"TAKE {key} continuous={captured}Hz60 first={startAt} last={startAt+captured-1}");
                }
            }
            Check(complete,"incomplete take / run ended before requested endpoint");
            if(compare!=null){
                Write(compare.WriteRun());
                if(compare.CanReplay)lastComparison=compare;
                continue;
            }
            if(outfit>=3)Write($"LINK {key} style={kit+1}.{school} gem={actor.armor[5].Name} active={activeJewel}/{totalTicks} activations={jewelCount} peak={peakJewel} inside={jewelHits}");
            if(outfit>=2)Write($"RAIMENT {key} style={kit+1}.{school} battle={(reprise?"encore":"progress")} head={actor.armor[0].Name} body={actor.armor[1].Name} legs={actor.armor[2].Name} jewel={actor.armor[5].Name} active={activeSeam}/{totalTicks} rest={coolSeam} activations={accentCount} peak={cueMax}");
            bool win=Voyage.Cleared(id)&&(!reprise||!n.active&&n.life<=0&&ScoreHook.damage>0)&&!LocalHands.Sunk&&!actor.dead;if(win)wins++;total++;
            Write($"PENNANT {key} style={pennant} flights={starts} joins={replies} echo-cuts={cuts} time={activations}t");
            Write($"CHAIN {key}{LocalHands.Chain}");
            if(id is 0 or 5 or 17)Write($"FEET {key} grounded={footTicks}/{totalTicks} landings={footDrops}");
            Write($"TEST {key} {(win?"won":actor.dead||LocalHands.Sunk?"loss":"draw")} t={totalTicks/60f:F1} hp={(LocalHands.Sunk?0:Math.Max(0,actor.statLife))} boss={Math.Max(0,n.life)}/{n.lifeMax} to={phase} dps={ScoreHook.damage*60/totalTicks} hurt={hurt}/{losses} big={maxhurt} hits={ScoreHook.hits} crew={maximumCrew}/{actor.maxMinions} mana={120-actor.inventory[13].stack} capacity={actor.statManaMax2} blues={blue} sickness={sickness*100/totalTicks}% depleted={depleted*100/totalTicks}% replies={replyCount} far={absent*100/totalTicks}% peak={peak} width={travel} heals={10-actor.inventory[12].stack}");
        }
        if(total>0)Write($"SEA-RESULT {wins}/{total} achieved on projected controls, no invulnerability or strength override. Probe completion is NOT a win.");
    }
}