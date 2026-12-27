// Dense mixed attacks. Stage the entrances on a measured deck, then leave
// the actors, linked warnings, player contact and hostile rounds to the mod.
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;

public sealed partial class Studio
{
    void Boarding()
    {
        SetPier();
        for(int k=0;k<3;k++) {
            string key="w"+(20+k);
            if(!Take(key))continue;
            ClearActors();
            displayPlatform=false;
            Set("Season",Key("Watch",new[]{"Fog","Rain","Lights"}[k]));
            Set("Wave",k==2?3:1);
            Set("Points",3);
            Set("Remaining",15300);
            T.dayTime=k!=2;
            sailor.direction=1;
            sailor.Center=new Vector2(anchor*16+8,pier*16-21);
            T.screenPosition=sailor.Center-new Vector2(477,370);
            var p=sailor.Center;
            var cast=new List<NPC>();
            var acted=new HashSet<int>();
            void Entry<A>(float x,float y) where A:FleetFoe {
                var who=Spawn<A>(p+new Vector2(x,y));
                if(!who.noGravity)who.Bottom=new Vector2(who.Center.X,pier*16);
                cast.Add(who);
            }
            NPC box=null;
            Clip(key,k switch { 0=>202,1=>267,_=>240 },f=>{
                if(k==0) {
                    if(f==0) {
                        Entry<CargoHermit>(-231,0);
                        Entry<LanternMedusa>(194,-166);
                        box=Spawn<DriftParcel>(p+new Vector2(86,6));
                        box.ai[0]=930;
                    }
                    if(f==39)Entry<ShardDoll>(381,0);
                    if(f==31){
                        Invoke("Pry",sailor,box.whoAmI,930);
                        Check(!box.active,"open parcel");
                    }
                } else if(k==1) {
                    if(f==0) {
                        Entry<Kitefish>(362,-73);
                        Entry<FloatBattery>(-415,-215);
                    }
                    if(f==33)Entry<BrassMariner>(394,-161);
                    if(f==73)Entry<SailVulture>(-223,-240);
                } else {
                    if(f==0)Entry<WakeGunner>(339,-68);
                    if(f==23)Entry<WakeSailor>(-258,-29);
                    if(f==48)Entry<NightBearer>(218,-232);
                }
                AdvanceCast();
                foreach(var n in cast)
                    if(n.ai[0]==2 && acted.Add(n.type))Log($"Crew {key} {n.ModNPC.Name} tick {f} @ {n.Center-T.screenPosition}");
                View(f,k,()=>{
                    DrawPier(k);
                    if(box is { active:true }) {
                        var image=maps["Harbour/DriftParcel"];
                        batch.Draw(image,box.Center-T.screenPosition,null,Color.White,0,image.Size()*.5f,1,SpriteEffects.None,0);
                    }
                    Avatar();DrawActors(f);
                });
            });
            Check(acted.Count==cast.Count && cast.Count==(k==1?4:3),"crew coverage "+key);
        }
    }
}
