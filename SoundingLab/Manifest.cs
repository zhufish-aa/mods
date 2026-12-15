using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;
public sealed partial class Probe {
    // Query item and recipe registrations in the playable assembly, NOT the generator data.
    void InventoryMatrix(){
        var wake=ProgramType("WakeBook");
        var data=(Array)book.GetField("Data",LocalStatic)!.GetValue(null);
        var recipes=T.recipe.Take(Recipe.numRecipes).Where(r=>!r.Disabled).ToLookup(r=>r.createItem.type);
        var registered=new HashSet<int>();
        var chart=typeof(TideHud);
        var lines=new List<string>{"序\t潮主\t流派\t职业\t图纸位置\t内名\t名称\t获取\t工作台\t常规配方\t实地改制\t特性"};
        int gifts=0,options=0,garments=0,jewels=0;
        string Clean(string s)=>s.Replace("\n"," / ").Replace("\r","").Replace("\t"," ").Trim();
        string Cost(Recipe r)=>string.Join(" + ",r.requiredItem.Where(i=>!i.IsAir).Select(i=>i.Name+" ×"+i.stack));
        for(int i=0;i<20;i++){
            object row=data.GetValue(i)!;
            string name=(string)row.GetType().GetProperty("Zh")!.GetValue(row);
            int seal=Heritage.Seal(i),ore=Id("Material",i/5),material=(int)Call(wake,"Mat",i/5);
            int station=i<5?TileID.Anvils:i<10?TileID.MythrilAnvil:TileID.LunarCraftingStation;
            string forge=i<5?"铁砧或铅砧":i<10?"秘银砧或山铜砧":"远古操纵机";
            for(int c=0;c<4;c++){
                int need=0,paid=0;
                for(int j=0;j<5;j++){
                    int type=j switch {0=>(int)Call(wake,"For",i,c),4=>JewelBook.For(i,c),_=>global::Aftertides.Wardrobe.Piece(i,c,j-1)};
                    Check(type>0&&registered.Add(type)&&type==(int)Call(chart,"Portfolio",i,c,j),"chart matches registration for "+type);
                    var item=new Item(type);
                    string source,table=forge,normal="",refit="";
                    bool free=j==0&&type==Id("Tool",i);
                    Check(item.ModItem!=null&&!item.Name.StartsWith("Mods."),"translated "+type);
                    if(j==0){
                        Check(item.damage>0&&item.DamageType.CountsAsClass((DamageClass)Call(wake,"Class",c)),"matching class "+type);
                        if(c==3)Check(ProjectileID.Sets.MinionTargettingFeature[item.shoot],"minion focus "+type);
                    }
                    var all=recipes[type].ToArray();
                    if(free){
                        Check(item.ModItem is Gift,"direct award");gifts++;table="";
                        source="本体掉落 / 专家及大师宝藏袋";
                    } else {
                        source="击败后制作";
                        Check(all.Length==(j==0?2:1),"recipe count "+item.Name);
                        var plan=all.Single(r=>j!=0||r.requiredItem.Any(a=>a.type==material));
                        Check(plan.requiredTile.Contains(station)&&plan.Conditions.Count>0,"forge "+type);
                        normal=Cost(plan);need+=plan.requiredItem.Where(i=>i.type==ore).Sum(i=>i.stack);
                        paid+=plan.requiredItem.Where(i=>i.type==seal).Sum(i=>i.stack);
                        if(j==0){
                            var alt=all.Single(r=>r!=plan);
                            Check(alt.requiredTile.Contains(station)&&alt.requiredItem.Any(q=>q.type==seal&&q.stack==1)
                                &&alt.requiredItem.Any(q=>q.type==ore&&q.stack==2)&&alt.Conditions.Count>0,"refit "+item.Name);
                            refit=Cost(alt);options++;
                        }else if(j==4)jewels++;else garments++;
                    }
                    var hint=(string)Call(chart,"ClassNotes",i,c,j);
                    Check(!string.IsNullOrWhiteSpace(hint),"usable detail "+item.Name);
                    lines.Add(string.Join("\t",i+1,name,c,new[]{"近战","远程","魔法","召唤"}[c],
                        new[]{"主手","头","身","腿","首饰"}[j],item.ModItem.Name,item.Name,source,table,normal,refit,Clean(hint)));
                }
                Check(need<=9+i%5&&paid==4,"materials for one outfit "+i+" / "+c);
            }
        }
        Check(gifts==20&&options==60&&garments==240&&jewels==80,"complete gear grid");
        string lang=Terraria.Localization.Language.ActiveCulture.Name;
        File.WriteAllLines(Log+"Atelier-"+lang+".tsv",lines,new UTF8Encoding(true));
        Write($"ATLAS-MATRIX {lang} {registered.Count} item records: {gifts} direct, {options} dual-route weapons, {garments} armour, {jewels} trinkets.");
    }
}