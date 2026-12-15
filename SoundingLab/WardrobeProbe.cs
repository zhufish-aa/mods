using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;
using TA=Terraria.GameContent.TextureAssets;
namespace SoundingLab;

public sealed partial class Probe {
    static readonly string[,] Tailors={
        {"ShorebellHat","ShorebellCoat","ShorebellWaders"},
        {"RimepostHelm","RimepostJacket","RimepostSpurs"},
        {"GlasshourVeil","GlasshourHabit","GlasshourSlippers"},
        {"LastLetterCrown","LastLetterMantle","LastLetterSabatons"}
    };
    Item Suit(int v,int piece)=>new Item(ModContent.Find<ModItem>("Aftertides/"+Tailors[v,piece]).Type);
    void Wardrobe( Vector2 home ){
        foreach(var p in T.ActiveProjectiles)p.active=false;
        foreach(var v in T.ActiveItems)v.active=false;
        T.myPlayer=255;
        var step=ModContent.GetInstance<Voyage>();
        step.ClearWorld();
        for(int i=0;i<4;i++) {
            int first=i*5;
            Item[] set={Suit(i,0),Suit(i,1),Suit(i,2)};
            for(int slot=0;slot<3;slot++){
                var item=set[slot];
                var plans=T.recipe.Take(Recipe.numRecipes).Where(a=>a.createItem.type==item.type).ToList();
                Check(plans.Count==1&&plans[0].Conditions.Count>0,"tailor recipe "+item.Name);
                Check(!item.Name.StartsWith("Mods."),"tailor localization "+item.type);
            }
            void Gate(int mask){
                int actual=0;
                for(int j=0;j<3;j++){
                    var r=T.recipe.Take(Recipe.numRecipes).First(r=>r.createItem.type==set[j].type);
                    if(r.Conditions.All(c=>c.IsMet())) actual|=1<<j;
                }
                Check(actual==mask,$"garment mask chapter {i}: expected {mask}, saw {actual}");
            }
            Gate(0);Voyage.Record(first);Gate(4);Voyage.Record(first+1);Gate(5);Voyage.Record(first+2);Gate(7);
            Voyage.Record(first+3);Voyage.Record(first+4);
            Check(set[0].ModItem.IsArmorSet(set[0],set[1],set[2]),"coordinated outfit "+i);
            for(int j=0;j<4;j++)if(j!=i){
                Check(!set[0].ModItem.IsArmorSet(set[0],Suit(j,1),set[2]),"unrelated top "+i);
                Check(!set[0].ModItem.IsArmorSet(set[0],set[1],Suit(j,2)),"unrelated boots "+i);
            }
            actor=T.player[0]=new Player();actor.whoAmI=0;actor.active=true;actor.dead=actor.ghost=false;
            actor.name="Fitting";actor.Center=home;actor.direction=1;actor.ConsumedLifeCrystals=5;
            actor.statLife=actor.statLifeMax=actor.statLifeMax2=200;
            actor.armor[0]=set[0];actor.armor[1]=set[1];actor.armor[2]=set[2];
            actor.inventory[1]=new Item(ModContent.ItemType<TideAtlas>());actor.selectedItem=0;
            var sew=actor.GetModPlayer<PassageTailor>();
            int Status(string name)=>(int)typeof(PassageTailor).GetProperty(name,(System.Reflection.BindingFlags)60).GetValue(sew);
            int blast=0,wind=0,needle=0;
            for(int k=0;k<240;k++){
                T.myPlayer=255;
                AdvanceClock(k);
                actor.controlRight=k>=43&&k<(i==1?152:102);
                actor.controlLeft=k>=(i==1?182:110)&&actor.Center.X-home.X>7;
                actor.controlJump=i==1?(k>=140&&k<156||k>=163&&k<179):i!=2&&(k>=96&&k<116||k>=122&&k<136);
                actor.controlUseItem=false;
                actor.Update(0);
                if(k==40){
                    Write($"TAILOR {i+1} = {actor.head}/{actor.body}/{actor.legs}, def={actor.statDefense}, bonus={actor.setBonus}");
                    Check(actor.setBonus.Length>0&&!actor.setBonus.StartsWith("Mods."),"native suit set "+i);
                    Check(actor.head>0&&actor.body>0&&actor.legs>0,"equipment registration "+i);
                    TA.ArmorHead[actor.head]=Supply(maps["Outfits/"+Tailors[i,0]+"_Head"]);
                    TA.ArmorBodyComposite[actor.body]=Supply(maps["Outfits/"+Tailors[i,1]+"_Body"]);
                    TA.ArmorLeg[actor.legs]=Supply(maps["Outfits/"+Tailors[i,2]+"_Legs"]);
                }
                if(k==40||k==90||k==129||k==158)ActorTest(null,k,first,true,true);
                wind=Math.Max(wind,Status("Wind"));blast=Math.Max(blast,Status("Lift"));needle=Math.Max(needle,Status("Stitched"));
            }
            Write($"TAILOR motion {i+1} spool={wind} lift={blast} backstitch={needle}");
            if(i==1)Check(wind==120&&blast==24,"short jump under sail");
            if(i==2)Check(needle==360,"backstitch return");
            if(i==0){
                actor.wet=true;
                for(int x=0;x<30;x++)sew.PostUpdateEquips();
                Check(Status("Pearl")==720&&actor.findTreasure&&actor.accFlipper,"shell charged in water");
                actor.wet=false;
                for(int x=0;x<720;x++)sew.PostUpdateEquips();
                Check(Status("Pearl")==0,"shell expiry");
            }
            actor.armor[1]=new Item();
            T.myPlayer=255;actor.Update(0);
            Check(string.IsNullOrEmpty(actor.setBonus)&&Status("Stitched")==0&&Status("Wind")==0,"set break "+i);
        }
    }
}


// The fitting above is deliberately retained for the four original passage
// outfits. This isolated check has no dependency on world tiles or graphics.
public sealed partial class Probe
{
    static void ReplayStitch(int set, int gravity)
    {
        var f = new StitchMotion();
        int b = set / 4;
        f.Begin(set);
        Vector2 pos = Vector2.Zero;

        void Tick(int x = 0, int y = 0, int count = 1, bool answer = false)
        {
            for (int i = 0; i < count; i++) {
                var vel = new Vector2(x, y * gravity);
                pos += vel;
                f.Tick(pos, vel, gravity, true, answer);
            }
        }
        void Strike(int x = 100, int y = 0, bool kill = false) =>
            f.Strike(pos, pos + new Vector2(x, y * gravity), gravity, kill);

        switch (b) {
            case 0: Tick(0,-4,8); Tick(0,4,8); Tick(); break;
            case 1: Tick(0,0,29); Tick(3);
                Check(f.Active == 0, "no wick before half a second");
                Tick(0,0,30); Tick(3); break;
            case 2: Tick(3,-3); Tick(-3,-2); break;
            case 3:
                Strike(); Strike(); Strike();
                Check(f.Pips == 1, "no duplicate thread on a single tick");
                Tick(0,0,15); Strike(); Tick(0,0,15); Strike(); Tick(); break;
            case 4: Strike(); Tick(); Strike(); Tick(0,0,30); break;
            case 5: Tick(8,0,29); break;
            case 6: Strike(); Strike(); Check(f.Pips == 1, "one sector"); Strike(0,120); Tick(); break;
            case 7: Strike(); Tick(-7,0,16); break;
            case 8: Tick(0,-2); Tick(0,1); Strike(); Tick(); break;
            case 9: Tick(); Tick(0,8,16); Tick(0,-4,16); break;
            case 10: Strike(192); Strike(-190); Check(f.Pips == 1, "inner iris"); Strike(193); Tick(); break;
            case 11: Strike(-80); Strike(80); Tick(); break;
            case 12: Strike(); Tick(2,0,64); Tick(0,0,56); break;
            case 13: Strike(); Tick(0,0,44); Strike(); Tick();
                Check(f.Active == 0, "early beat"); Strike(); Tick(); break;
            case 14: Strike(); Strike(-90); Strike(0,-100); Tick(); break;
            case 15: Strike(0,90); Check(f.Pips == 0, "not underneath"); Strike(0,-90); Tick(0,-8,20); break;
            case 16: Tick(); Tick(8,0,16); Tick(0,8,16); break;
            case 17: Strike(); Tick(0,0,251); Strike(); f.Hurt(); Tick(0,0,49);
                Check(f.Active == 0, "interrupted lighthouse");
                Strike(); Tick(0,0,264); Strike(); Tick(0,0,36); break;
            case 18: Strike(0,70); Strike(0,-70); Tick(); break;
            case 19: Strike(); Tick(8,0,16); Strike(); Tick(-8,0,16); Strike();
                Check(f.Pips == 2, "cannot revisit the first point");
                Tick(0,-8,16); Strike(); Tick(); break;
        }

        int[] spans = {120,180,150,180,180,180,240,240,240,240,240,240,240,240,300,300,300,300,300,360};
        Check(f.Active == spans[b] && f.Opened && f.Pips == 0, "gesture " + set + "/" + gravity);
        Tick(0,0,spans[b] - 1);
        Check(f.Active == 1 && !f.Opened, "activation is not repeated");
        Tick();
        int rest = (b is 0 or 1 or 2 or 4 ? 180 : b == 17 ? 300 : 240);
        Check(f.Active == 0 && f.Rest == rest, "exact rest " + set);
        Strike(60,-64,true); Tick(0,0,rest - 1,true);
        Check(f.Rest == 1 && f.Active == 0, "no early refill");
        f.Begin(-1); Strike(); Tick();
        Check(f.Active == 0 && f.Rest == 0 && f.Pips == 0, "unequip reset " + set);
        if (b == 1) {
            f.Begin(set); Tick(4); Tick(-4); Tick(4);
            Check(f.Active == 0, "no two-tap lantern");
            f.Begin(set); Tick(4); Tick(-4,0,18); Tick(4);
            Check(f.Opened, "swinging lantern");
            f.Begin(set); Tick(0,0,15); Tick(4); Tick(0,0,15); Tick(4);
            Check(f.Opened, "split rest");
        }
        if (b == 19) {
            f.Begin(set); Tick(0,0,1,true);
            Check(f.Opened, "countertide route");
        }
    }

    void WardrobeChecks()
    {
        uint before = Voyage.Completed;
        var roster = new Item[80,3];
        var names = new System.Collections.Generic.HashSet<string>();
        var types = new System.Collections.Generic.HashSet<int>();
        var plans = T.recipe.Take(Recipe.numRecipes).ToLookup(r => r.createItem.type);
        static void MaskForTest(uint mask) {
            using var input = new System.IO.MemoryStream(BitConverter.GetBytes(mask));
            using var reader = new System.IO.BinaryReader(input);
            ModContent.GetInstance<Voyage>().NetReceive(reader);
        }
        try {
            Check(global::Aftertides.Wardrobe.Piece(20,0,0) == 0 &&
                  global::Aftertides.Wardrobe.Piece(0,4,0) == 0 &&
                  global::Aftertides.Wardrobe.Piece(0,0,-1) == 0, "wardrobe bounds");
            for (int k = 0; k < 80; k++) {
                int b = k / 4, s = k % 4;
                int seal = Heritage.Seal(b);
                int ore = Id("Material", b / 5);
                string name = global::Aftertides.Wardrobe.Name(b,s);
                string perk = global::Aftertides.Wardrobe.Perk(b,s);
                Check(!String.IsNullOrWhiteSpace(name) && !name.StartsWith("Mods.") && names.Add(name), "wardrobe name " + k);
                Check(!String.IsNullOrWhiteSpace(perk) && !perk.StartsWith("Mods."), "wardrobe perk " + k);

                for (int j = 0; j < 3; j++) {
                    int type = global::Aftertides.Wardrobe.Piece(b,s,j);
                    var piece = roster[k,j] = new Item(type);
                    Check(types.Add(type) && piece.ModItem is TidalRaiment r && r.Serial == k*3+j,
                        $"wardrobe identity {k}/{j}");
                    Check(!piece.Name.StartsWith("Mods.") && piece.defense > 0, "wardrobe piece " + type);
                    int slot = j == 0 ? piece.headSlot : j == 1 ? piece.bodySlot : piece.legSlot;
                    Check(slot > 0, "native armor slot " + type);
                    var recipes = plans[type].ToList();
                    Check(recipes.Count == 1, "one outfit recipe " + type);
                    var a = recipes[0];
                    Check(a.requiredItem.Count(v => !v.IsAir) == 2 &&
                        a.requiredItem.Any(v => v.type == seal && v.stack == 1) &&
                        a.requiredItem.Any(v => v.type == ore && v.stack == (j == 1 ? 2 : 1)), "outfit costs " + type);
                    MaskForTest(0xfffffu & ~(1u << b));
                    Check(a.Conditions.Any(c => !c.IsMet()), "own boss gate " + type);
                    MaskForTest(1u << b);
                    Check(a.Conditions.All(c => c.IsMet()), "one seal opens own recipe " + type);
                    if (device != null) {
                        string key = "Wardrobe/" + piece.ModItem.Name;
                        var plate = maps[key + (j == 0 ? "_Head" : j == 1 ? "_Body" : "_Legs")];
                        Check(plate.Width == (j == 1 ? 360 : 40) && plate.Height == (j == 1 ? 224 : 1120),
                              "FNA armor sheet " + type);
                        Check(maps[key].Width == 40 && maps[key].Height == 40, "FNA armor icon " + type);
                    }
                }
                var p = new Player();
                p.active = true; p.dead = p.ghost = false;
                p.whoAmI = 0;
                var seam = p.GetModPlayer<UndertideStitch>();
                for (int j = 0; j < 3; j++) {
                    p.armor[j] = roster[k,j];
                    p.armor[j].ModItem.UpdateEquip(p);
                }
                roster[k,0].ModItem.UpdateArmorSet(p);
                seam.PostUpdateEquips();
                Check(p.setBonus == perk, "instanced set text " + k);
                seam.ResetEffects(); seam.PostUpdateEquips();
                Check(seam.Window == 0 && seam.Stage == 0, "set break " + k);
                ReplayStitch(k,1);
                ReplayStitch(k,-1);
            }
            int accepted = 0;
            for (int h=0; h<80; h++) for (int c=0; c<80; c++) for (int f=0; f<80; f++) {
                bool ok = roster[h,0].ModItem.IsArmorSet(roster[h,0], roster[c,1], roster[f,2]);
                if (ok != (h == c && c == f)) throw new Exception($"Wrong outfit: {h}/{c}/{f}");
                if (ok) ++accepted;
            }
            Check(accepted == 80, "armor matching");
            Write("ATELIER 240 native items and recipes; 512000 triplets / 80 matched; " +
                  "160 gesture + cooldown replays including reverse gravity; FNA checks=" + (device!=null));
        }
        finally { MaskForTest(before); }
    }
}
