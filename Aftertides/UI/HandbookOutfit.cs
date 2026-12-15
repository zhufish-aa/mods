using System;
using Terraria;

namespace Aftertides;

// One ledger for a real player's next outfit. This is advice only: no giving
// items, applying stats, changing a save, or bypassing a forge or world gate.
public sealed partial class TideHud
{
    readonly record struct Cost(int Seals, int Ore, int Thread)
    {
        public static Cost operator +(Cost a, Cost b) => new(a.Seals+b.Seals, a.Ore+b.Ore, a.Thread+b.Thread);
        public Cost ShortOf(Cost pack) => new(Math.Max(0,Seals-pack.Seals), Math.Max(0,Ore-pack.Ore), Math.Max(0,Thread-pack.Thread));
    }
    enum Receipt { Seal, Passage, Bench }
    readonly record struct Quote(Cost Bill, bool Found);
    readonly record struct Ledger(Quote Hat, Quote Coat, Quote Legs, Quote Charm, Quote Tool, Quote Refit, Quote Press);
    readonly record struct CourseBill(Cost Bill, Cost Missing, int MakeSeals, bool Refit)
    {
        // Never ask for another trip when an alternative can be made right now.
        // Break ties by number of missing seals, ore and whole fair voyages,
        // then prefer spending less thread. A refit must not take the seal set
        // aside for a missing armor part merely because the weapon is cheaper.
        public (int,int,int,int,int,int) Order => (Missing.Seals,Missing.Ore>0?1:0,
            (Missing.Thread+3)/4,Missing.Thread,Missing.Ore,Bill.Thread);
    }
    readonly record struct FitPlan(int Count, int Inspect, bool Standard, bool Trophy, Cost Pack, CourseBill Course);
    static Ledger?[] kitRates;
    static int registeredCount;

    static Quote IngredientList(int i, int type, Receipt basis)
    {
        int seal=Heritage.Seal(i), ore=Atlas.Material(i/5), thread=Soundings.Spool(i/5);
        for(int n=0;n<Recipe.numRecipes;n++)
        {
            var recipe=Main.recipe[n];
            if(recipe.Disabled || recipe.createItem.type!=type || recipe.createItem.stack!=1) continue;
            int seals=0, rocks=0, line=0;
            bool unknown=false;
            foreach(var req in recipe.requiredItem)
            {
                if(req.type==seal)seals+=req.stack;
                else if(req.type==ore)rocks+=req.stack;
                else if(req.type==thread)line+=req.stack;
                else { unknown=true; break; }
            }
            if(unknown)continue;
            bool fits=basis switch
            {
                Receipt.Seal=>seals>0 && line==0 && rocks>0,
                Receipt.Passage=>line>0 && seals==0 && rocks>0,
                _=>line>0 && seals==0 && rocks==0
            };
            if(fits)return new(new(seals,rocks,line),true);
        }
        return default;
    }
    static Ledger ReadLedger(int i, int branch)
    {
        if(kitRates==null || registeredCount!=Recipe.numRecipes)
        {
            kitRates=new Ledger?[Atlas.Count*4];
            registeredCount=Recipe.numRecipes;
        }
        int slot=i*4+branch;
        if(kitRates[slot] is Ledger known)return known;
        Quote Armor(int part)=>IngredientList(i,Wardrobe.Piece(i,branch,part),Receipt.Seal);
        int tool=WakeBook.For(i,branch);
        bool forged=WakeBook.Valid(slot);
        var rates=new Ledger(Armor(0),Armor(1),Armor(2),IngredientList(i,JewelBook.For(i,branch),Receipt.Seal),
            forged ? IngredientList(i,tool,Receipt.Passage) : default,
            forged ? IngredientList(i,tool,Receipt.Seal) : default,
            IngredientList(i,Heritage.Seal(i),Receipt.Bench));
        kitRates[slot]=rates;
        return rates;
    }
    static CourseBill PriceOption(Cost total, Cost pack, int rate, bool refit)
    {
        int convert=rate>0?Math.Max(0,total.Seals-pack.Seals):0;
        var bill=new Cost(total.Seals-convert,total.Ore,total.Thread+rate*convert);
        return new(bill,bill.ShortOf(pack),convert,refit);
    }
    // Bit 0: weapon. 1,2,3: armor. 4: matching jewel. The same routine is
    // exercised in SoundingLab at the one-kill and one-voyage boundaries.
    static FitPlan FitBudget(int i,int branch,int mask,int seals,int ore,int line,bool field,bool press)
    {
        var rates=ReadLedger(i,branch);
        var pack=new Cost(seals,ore,line);
        int inspect=0,owned=0;
        bool standard=true;
        Cost outfit=default;
        for(int part=1;part<=4;part++)
        {
            if((mask&(1<<part))!=0){owned++;continue;}
            if(inspect==0)inspect=part;
            var q=part switch {1=>rates.Hat,2=>rates.Coat,3=>rates.Legs,_=>rates.Charm};
            standard&=q.Found;
            outfit+=q.Bill;
        }
        bool armed=(mask&1)!=0;
        if(armed)owned++;
        bool make=!armed && WakeBook.Valid(i*4+branch);
        int exchange=press&&rates.Press.Found?rates.Press.Bill.Thread:0;
        var best=PriceOption(outfit+(make?rates.Tool.Bill:default),pack,exchange,false);
        if(make && field && rates.Refit.Found)
        {
            var other=PriceOption(outfit+rates.Refit.Bill,pack,exchange,true);
            if(!rates.Tool.Found || other.Order.CompareTo(best.Order)<0)best=other;
        }
        standard&=!make||best.Refit||rates.Tool.Found;
        return new(owned,inspect,standard,!armed&&!make,pack,best);
    }
    static FitPlan PackPlan(int i)
    {
        var p=Main.LocalPlayer;
        int worn=0;
        for(int part=0;part<=4;part++)
            if(Owned(p,Portfolio(i,school,part)))worn|=1<<part;
        return FitBudget(i,school,worn,p.CountItem(Heritage.Seal(i),9999),p.CountItem(Atlas.Material(i/5),9999),
            p.CountItem(Soundings.Spool(i/5),9999),Landfall.Has(i),ShoreBook.Done(i));
    }
    static string Summary(Cost cost,int i)
    {
        string answer="";
        void Add(string name,int n)
        {
            if(n<=0)return;
            if(answer!="")answer+=" · ";
            answer+=name+" ×"+n;
        }
        Add(S("航印","Seal"),cost.Seals);
        Add(Lang.GetItemNameValue(Atlas.Material(i/5)),cost.Ore);
        Add(Soundings.SpoolName(i/5),cost.Thread);
        return answer==""?S("无需材料","Nothing required"):answer;
    }
    static bool OpenBagFirst(FitPlan plan,int i) => plan.Count<5 && Main.LocalPlayer.HasItem(Atlas.Cache(i)) &&
        (plan.Trophy || plan.Course.Missing!=default);
    static string KitStatus(FitPlan plan,int i)
    {
        if(plan.Count==5)return S("五件已齐，查看装备效果","All five owned. Check their effects.");
        if(OpenBagFirst(plan,i))return S("先右键打开背包里的宝藏袋","Right-click the treasure bag first");
        if(!plan.Standard)return S("配方有变，请查看图纸","Check current recipes in Patterns");
        if(plan.Course.Missing!=default)return S("还差 ","Need ")+Summary(plan.Course.Missing,i);
        if(plan.Course.MakeSeals>0)return S($"材料齐，先到工作台换 {plan.Course.MakeSeals} 枚印",
            $"Ready: make {plan.Course.MakeSeals} seal(s) at a bench");
        if(plan.Trophy)return S("主手由潮主直接掉落","Weapon drops from this boss");
        if(plan.Course.Refit)return S("材料齐，可凭航印改制主手","Ready to refit with a seal");
        return S("材料齐，去","Ready at ")+ForgeName(i/5);
    }
    static string KitHint(FitPlan plan,int i)
    {
        string tip=Wardrobe.Perk(i,school)+"\n";
        if(!plan.Standard)return tip+S("图纸有变，请按图纸核对配方。","Check the individual patterns for changed recipes.");
        var cost=plan.Course;
        if(plan.Count<5)
        {
            tip+=S("补齐五件：","To finish this kit: ")+Summary(cost.Bill,i)+"\n";
            if(plan.Trophy)tip+=S("主手是潮主必掉品，不用在砧边制作。","The weapon is a guaranteed boss prize, not crafted.")+"\n";
            if(cost.MakeSeals>0)
            {
                int rate=ReadLedger(i,school).Press.Bill.Thread;
                tip+=S($"先到工作台，用 {rate*cost.MakeSeals} 份{Soundings.SpoolName(i/5)}换 {cost.MakeSeals} 枚本页航印。用量已计入总数。",
                    $"At a workbench, turn {rate*cost.MakeSeals} {Soundings.SpoolName(i/5)} into {cost.MakeSeals} seal(s). Included above.")+"\n";
            }
            if(cost.Refit)tip+=S("实地已盖印，主手按改制图纸计算。","Port stamped: the total uses the refit recipe.")+"\n";
            if(OpenBagFirst(plan,i))tip+=S("先右键开宝藏袋，再回来核对材料。","Open the treasure bag, then check these totals again.")+"\n";
            else if(cost.Missing.Seals>0)tip+=S("实地顺风再得 1 枚本页航印。完成本页拾遗后也能用章材在工作台补印。","Sail at this port for an extra seal. This errand unlocks seal-making at the workbench.")+"\n";
            if(cost.Missing.Thread>0)tip+=S("同卷任意顺风航线都给 4–5 份章材。","Any fair voyage in this chapter pays 4–5 materials.")+"\n";
        }
        return tip+S("只算背包和实装，箱子、时装栏不计。制作地点：","Pack and equipped gear only. Craft at ")+ForgeName(i/5);
    }
}

