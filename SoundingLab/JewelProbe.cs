using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // Standalone wearers and foes; never writes Main.player, Main.npc, world
    // completion, the local client's counter, active recipes, inventory or saves.
    readonly record struct Tap(int t, int dx = 10, int dy = 0, int x = 0, int y = 0,
        int vx = 0, int vy = 0, int mana = 80, int paid = 0, int mark = 0,
        int drift = 0, int other = 0, int hurt = 0);
    readonly record struct JewelTake(string Gift, int Power, int Span, int Cycle, Tap[] Hits);

    // BEGIN JEWEL WITNESSES (Tools/jewel_audit.py --probe)
    static readonly JewelTake[] JewelTakes = {
        new("Wane", 36, 120, 300, new[] { new Tap(0, dx: 7), new Tap(30, dx: 4, x: 3) }), // 潮声响板
        new("Thread", 18, 120, 300, new[] { new Tap(0, dx: 9), new Tap(35, dx: 15, x: -6) }), // 守浪浮铃
        new("Rill", 13, 150, 300, new[] { new Tap(0), new Tap(32, dx: 9, mana: 72, paid: 8) }), // 汐银指套
        new("Bond", 26, 150, 300, new[] { new Tap(0), new Tap(38, mark: 1) }), // 双螯搭扣
        new("Guard", 14, 150, 360, new[] { new Tap(0, dx: 4, dy: -6), new Tap(39, dx: 6, dy: -2, vy: 3) }), // 挑灯簪
        new("Post", 24, 150, 330, new[] { new Tap(0, dx: 9, dy: 6), new Tap(30, dx: 9, dy: 8, y: -2) }), // 垂灯结
        new("Rise", 40, 150, 300, new[] { new Tap(0), new Tap(34, dy: 6, y: -6, mana: 63, paid: 17) }), // 灯油透镜
        new("Thread", 19, 150, 300, new[] { new Tap(0, dx: 7, dy: -6), new Tap(69, dx: 8, dy: -2) }), // 夜巡苇笼
        new("Wind", 18, 120, 300, new[] { new Tap(0, dx: 8, vx: 5), new Tap(35, dx: 5, x: 3, vx: -5) }), // 折羽戒
        new("Trail", 26, 180, 330, new[] { new Tap(0, dx: 18), new Tap(42, dx: 9, x: 9, vx: 5) }), // 放线辘
        new("Glass", 30, 150, 300, new[] { new Tap(0, dx: 7, dy: -6, vy: -4), new Tap(60, dx: -5, dy: -3, x: 12, vy: 4) }), // 半帆风信
        new("Post", 24, 180, 360, new[] { new Tap(0, vx: 4), new Tap(39, dx: 6, x: 4) }), // 折翼燕旗
        new("Glass", 26, 150, 330, new[] { new Tap(0, dx: 8), new Tap(77, dx: 9) }), // 开片手钏
        new("Breach", 15, 120, 300, new[] { new Tap(0, dx: 15, dy: -7), new Tap(39, dx: 15, dy: -1, y: -6) }), // 离釉胸针
        new("Rill", 24, 150, 300, new[] { new Tap(0, mana: 54), new Tap(29, mana: 45, paid: 9) }), // 漆金瓷泪
        new("Spill", 32, 180, 330, new[] { new Tap(0), new Tap(22, dx: 9, other: 1) }), // 白瓷梭
        new("Breach", 17, 150, 330, new[] { new Tap(0, dx: 4, dy: 4, vy: 5), new Tap(26, dx: 4) }), // 涌火扣
        new("Wane", 42, 150, 330, new[] { new Tap(0, dx: 14, drift: -1), new Tap(52, drift: 1) }), // 岩浆垂星
        new("Rise", 44, 180, 360, new[] { new Tap(0, dx: 8), new Tap(55, dx: 14, mana: 62, paid: 18) }), // 余炭怀坠
        new("Pool", 28, 150, 300, new[] { new Tap(0), new Tap(63, dx: 13) }), // 玄武岩摇篮
        new("Guard", 23, 150, 300, new[] { new Tap(0, dx: 14), new Tap(48, dx: 6, x: 8) }), // 留霜栉
        new("Bell", 31, 180, 360, new[] { new Tap(0, dx: 16, vx: 4), new Tap(42, dx: 9, x: 7) }), // 霜迹靴刺
        new("Rill", 20, 150, 360, new[] { new Tap(0), new Tap(35, dx: 15, x: -5, vx: -5, mana: 68, paid: 12) }), // 雾凇项圈
        new("Thread", 28, 150, 330, new[] { new Tap(0, dx: 8), new Tap(54, dx: -7, x: 1) }), // 初雪蹄印
        new("Beat", 42, 180, 360, new[] { new Tap(0, dx: 8), new Tap(39, dx: 7) }), // 止逆棘圈
        new("Bell", 33, 180, 360, new[] { new Tap(0), new Tap(41, dx: 17) }), // 铜绿擒纵器
        new("Breach", 16, 120, 300, new[] { new Tap(0), new Tap(56, mana: 64, paid: 16) }), // 角分刻石
        new("Glass", 33, 180, 390, new[] { new Tap(0, mark: 1), new Tap(66) }), // 失齿小星
        new("Post", 27, 180, 360, new[] { new Tap(0, dx: 8), new Tap(75, dx: 6, x: 2) }), // 支柱根绳
        new("Spill", 34, 180, 360, new[] { new Tap(0), new Tap(55, dx: -5) }), // 逐水翼果
        new("Rill", 17, 180, 360, new[] { new Tap(0), new Tap(40, dx: 9, x: 1, mana: 65, paid: 15) }), // 胎生珠
        new("Trail", 31, 180, 360, new[] { new Tap(0, dx: 18, mark: 1), new Tap(65, dx: 7, x: 11) }), // 探潮气根
        new("Beat", 48, 180, 360, new[] { new Tap(0, dx: 5, dy: -5), new Tap(37, dx: 5, dy: 3, y: -8) }), // 餮日面饰
        new("Glass", 32, 180, 360, new[] { new Tap(0, dx: 18), new Tap(60, dx: 7, x: 11), new Tap(144, dx: 17, x: 1) }), // 半影领夹
        new("Rise", 50, 180, 360, new[] { new Tap(0, mana: 32), new Tap(120, mana: 71) }), // 珠母日冕
        new("Bond", 30, 180, 360, new[] { new Tap(0), new Tap(43, dx: 6, dy: -3, mark: 1) }), // 晦甲扣
        new("Flight", 20, 180, 360, new[] { new Tap(0, dx: 9, vy: 4), new Tap(56, dx: 9, dy: 7, y: -7) }), // 浮港钥匙
        new("Wane", 48, 180, 360, new[] { new Tap(0, dx: 16, dy: 4, vy: -3), new Tap(63, dx: 3, dy: 7, x: 13, y: -3, vy: 3) }), // 临渊栈桥
        new("Rill", 21, 150, 330, new[] { new Tap(0, dx: 13, dy: 9), new Tap(56, dx: 13, dy: 4, y: 5, mana: 58, paid: 22) }), // 蓄雨瓮
        new("Wind", 22, 180, 360, new[] { new Tap(0, dx: 22), new Tap(64, dx: 13, x: 9) }), // 系城缆
        new("Pier", 25, 180, 360, new[] { new Tap(0, dx: 9, dy: 4), new Tap(35, dx: 2, dy: 4, x: 7) }), // 井心虹膜
        new("Trail", 32, 180, 360, new[] { new Tap(0, dx: 2, dy: -8), new Tap(57, dx: 14, dy: -8, x: -12) }), // 量深石
        new("Breach", 22, 180, 360, new[] { new Tap(0, dx: 8, dy: -4), new Tap(58, dx: 8, dy: 5, y: -9, mana: 62, paid: 18) }), // 井口棱镜
        new("Pool", 32, 180, 330, new[] { new Tap(0, mark: 1), new Tap(54, dx: 9, dy: -8, mark: 1) }), // 合瞳珠
        new("Guard", 24, 180, 360, new[] { new Tap(0, dx: 8), new Tap(98, dx: 6) }), // 守烛链
        new("Glass", 30, 180, 360, new[] { new Tap(0, dx: 9), new Tap(70, dx: 22, x: -13) }), // 未燃香炉
        new("Rill", 20, 180, 330, new[] { new Tap(0, mana: 46), new Tap(32, mana: 34, paid: 12) }), // 落灰圣匣
        new("Bond", 36, 180, 360, new[] { new Tap(0, mark: 1), new Tap(45), new Tap(91, mark: 1) }), // 双掌蜡印
        new("Post", 34, 180, 360, new[] { new Tap(0, dx: 11), new Tap(42, dx: 4, x: 7), new Tap(94, x: 1) }), // 倒走胸表
        new("Wane", 48, 180, 360, new[] { new Tap(0), new Tap(74, dx: 9) }), // 迟潮袖扣
        new("Rise", 52, 180, 360, new[] { new Tap(0), new Tap(62, mana: 59, paid: 21) }), // 借来的秒针
        new("Thread", 32, 180, 360, new[] { new Tap(0), new Tap(57, dx: 19), new Tap(110, dx: 12) }), // 回针尾环
        new("Beat", 56, 180, 360, new[] { new Tap(0, dx: 7, dy: 5, vy: 4), new Tap(36, dx: 7, y: 5), new Tap(75, dx: 7, dy: 6, y: -1, vy: -4) }), // 踏音环
        new("Bell", 40, 180, 360, new[] { new Tap(0), new Tap(56) }), // 止音簧
        new("Rise", 56, 180, 360, new[] { new Tap(0), new Tap(42), new Tap(103) }), // 青蓝延音
        new("Spill", 42, 180, 360, new[] { new Tap(0, mark: 1), new Tap(40), new Tap(131) }), // 交替唱针
        new("Guard", 25, 180, 360, new[] { new Tap(0, dx: 12), new Tap(36, dx: 5, x: 7), new Tap(83, dx: -4, x: 16) }), // 刺玫舞扣
        new("Breach", 20, 180, 360, new[] { new Tap(0), new Tap(30, vy: -4), new Tap(70, vy: 4) }), // 绯绸颈结
        new("Glass", 35, 180, 360, new[] { new Tap(0, vx: 4), new Tap(44, dx: 5, x: 5, vx: -5), new Tap(77, dx: 9, x: 1) }), // 棘冠花押
        new("Thread", 33, 180, 360, new[] { new Tap(0, dx: 16), new Tap(36, dx: 14, mark: 1), new Tap(80, dx: 9, mark: 1) }), // 欠一支舞
        new("Flight", 25, 180, 360, new[] { new Tap(0), new Tap(34, vy: -4), new Tap(70, dx: 9, dy: 7, y: -7) }), // 泥中月
        new("Post", 33, 180, 360, new[] { new Tap(0, dx: 8), new Tap(56, dx: 17, x: -9, vx: -4), new Tap(87, dx: 19, x: -11) }), // 藏露叶盘
        new("Rill", 25, 180, 360, new[] { new Tap(0, mana: 67), new Tap(63, mana: 38, paid: 29) }), // 夜明花蕊
        new("Spill", 44, 180, 360, new[] { new Tap(0), new Tap(67, dx: 8), new Tap(105, dx: 21) }), // 授粉舟
        new("Pier", 29, 180, 360, new[] { new Tap(0, dx: 3, dy: -8), new Tap(39, dx: 8, dy: -2) }), // 无字六分仪
        new("Trail", 36, 180, 360, new[] { new Tap(0, dx: 17), new Tap(52, dx: 7, x: 10), new Tap(91, dx: 7, dy: 7, x: 10, y: -7) }), // 推航砝码
        new("Pool", 35, 180, 360, new[] { new Tap(0, dx: 8, dy: -6), new Tap(62, dx: 8, dy: 4, y: -10) }), // 漂移轴坠
        new("Bond", 37, 180, 360, new[] { new Tap(0, dx: 8, dy: -8), new Tap(50, dx: 3, dy: 1, mark: 1), new Tap(94, dx: -4, dy: 6, mark: 1) }), // 四方绳结
        new("Guard", 26, 180, 360, new[] { new Tap(0, dx: 6, drift: 1), new Tap(61, dx: 8, drift: -1) }), // 白骨灯扉
        new("Beat", 56, 180, 360, new[] { new Tap(0, dx: 11), new Tap(43, dx: 2), new Tap(79, dx: -9) }), // 叠光灯片
        new("Breach", 23, 180, 360, new[] { new Tap(0, dx: 21), new Tap(64, dx: 14, mana: 57, paid: 23) }), // 雾中灯眼
        new("Wind", 27, 180, 360, new[] { new Tap(0, dx: 13), new Tap(72, dx: 11, x: 2, mark: 1), new Tap(120, dx: 5, x: 8) }), // 无名者的骨瓮
        new("Wane", 58, 180, 360, new[] { new Tap(0, vx: 4), new Tap(44, dx: 8, vx: -5), new Tap(91, dx: 7) }), // 至日对扣
        new("Thread", 32, 180, 360, new[] { new Tap(0, dx: 9, drift: -1), new Tap(74, dx: -9, drift: 1) }), // 两分鱼鳞
        new("Flight", 26, 180, 360, new[] { new Tap(0), new Tap(42, y: -6), new Tap(83, y: 1) }), // 双弧珠链
        new("Bond", 38, 180, 360, new[] { new Tap(0, dx: 18, mark: 1), new Tap(58, dx: 9, x: 9), new Tap(128, dx: 17, x: 1) }), // 随月鱼佩
        new("Guard", 27, 180, 360, new[] { new Tap(0, dx: 9), new Tap(52, dx: -4), new Tap(116, dx: 6) }), // 万河归玦
        new("Trail", 38, 180, 360, new[] { new Tap(0, dx: 21), new Tap(71, dx: 8, x: 13), new Tap(145, dx: 19, x: 2) }), // 归帆龙骨
        new("Rill", 26, 180, 360, new[] { new Tap(0, mana: 94), new Tap(72, mana: 62, paid: 32), new Tap(117, mana: 51, paid: 11) }), // 掌中沧海
        new("Spill", 46, 180, 360, new[] { new Tap(0), new Tap(49, mark: 1), new Tap(83) }), // 归川合音
    };
    // END JEWEL WITNESSES

    void JewelChecks()
    {
        Check(JewelBook.For(-1,0) == 0 && JewelBook.For(20,0) == 0 &&
            JewelBook.For(0,-1) == 0 && JewelBook.For(0,4) == 0 &&
            JewelBook.Hint(20,0) == "" && JewelBook.Hint(0,-1) == "", "jewel index bounds");
        var ids = new HashSet<int>();
        var names = new HashSet<string>();
        var hints = new HashSet<string>();
        var shelf = new Item[80];
        var plans = T.recipe.Take(Recipe.numRecipes).ToLookup(r => r.createItem.type);
        var p = new Player { active = true, dead = false, ghost = false, whoAmI = T.myPlayer == 0 ? 1 : 0 };
        var relay = p.GetModPlayer<JewelRelay>();
        var boots = new Item(ItemID.HermesBoots);
        for (int slot = 0; slot < shelf.Length; ++slot) {
            int b = slot / 4, s = slot % 4;
            int id = JewelBook.For(b,s);
            var item = shelf[slot] = new Item(id);
            Check(ids.Add(id) && item.accessory && item.maxStack == 1 &&
                item.ModItem is TideJewel j && j.Slot == slot, "jewel item " + slot);
            Check(!item.Name.StartsWith("Mods.") && names.Add(item.Name) &&
                hints.Add(JewelBook.Hint(b,s)), "jewel localization " + slot);
            var recipes = plans[id].ToList();
            Check(recipes.Count == 1, "single jewel recipe " + slot);
            var recipe = recipes[0];
            int forge = b < 5 ? TileID.Anvils : b < 10 ? TileID.MythrilAnvil : TileID.LunarCraftingStation;
            Check(recipe.requiredItem.Count(x => !x.IsAir) == 2 &&
                recipe.requiredItem.Any(x => x.type == Heritage.Seal(b) && x.stack == 1) &&
                recipe.requiredItem.Any(x => x.type == Id("Material",b / 5) && x.stack == 2) &&
                recipe.requiredTile.Contains(forge) && recipe.Conditions.Count > 0 &&
                recipe.Conditions.All(c => c.IsMet()) == Voyage.Cleared(b), "jewel seal gate " + slot);
            Check(item.ModItem.CanAccessoryBeEquippedWith(boots, item, p), "jewel accepts unrelated accessory " + slot);
            for (int k = 0; k <= slot; ++k)
                Check(!item.ModItem.CanAccessoryBeEquippedWith(shelf[k],item,p) &&
                    !item.ModItem.CanAccessoryBeEquippedWith(item,shelf[k],p), "jewel pair exclusion " + k + "/" + slot);
            if (device != null) {
                var tex = maps["Jewels/" + item.ModItem.Name];
                Check(tex.Width is >= 28 and <= 52 && tex.Height is >= 28 and <= 52,
                    "jewel texture " + slot);
            }
        }

        NPC Foe(int id) => new NPC {
            type = NPCID.BlueSlime, active = true, whoAmI = id, friendly = false,
            width = 18, height = 18, life = 30000, lifeMax = 30000
        };
        var first = Foe(1);
        var second = Foe(2);
        var kinds = new[] { DamageClass.Melee, DamageClass.Ranged, DamageClass.Magic, DamageClass.Summon };
        void Wear(Item jewel, int ticks = 1, Item duplicate = null, bool hide = false)
        {
            for (int k = 0; k < ticks; ++k) {
                relay.ResetEffects();
                p.moveSpeed = 1f;
                jewel?.ModItem.UpdateAccessory(p,hide);
                duplicate?.ModItem.UpdateAccessory(p,false);
                relay.PostUpdateEquips();
            }
        }
        static bool Near(float x, float y) => Math.Abs(x - y) < .02f;

        Wear(shelf[79], duplicate: shelf[0]);
        Check(relay.Slot == 0, "forced mixed jewels, descending");
        Wear(shelf[0], duplicate: shelf[79]);
        Check(relay.Slot == 0, "forced mixed jewels, ascending");

        int opens = 0;
        // Repeat inverted, hidden and left-facing. Disabling the visual cannot
        // disable gameplay. Use exact mod hooks rather than a second C# evaluator.
        foreach (int gravity in new[] { 1, -1 })
        for (int slot = 0; slot < shelf.Length; ++slot) {
            var take = JewelTakes[slot];
            var item = shelf[slot];
            bool hidden = gravity < 0;
            var other = shelf[(slot + 1) % shelf.Length];
            string label = item.Name + " g=" + gravity;
            var kind = kinds[slot % 4];
            var strike = new Item { DamageType = kind };
            var shot = new Projectile { owner = p.whoAmI, friendly = true, DamageType = kind };
            var wrong = new Item { DamageType = kinds[(slot + 1) % 4] };
            p.gravDir = gravity;
            p.direction = gravity;
            p.statManaMax2 = 100;
            p.wingTimeMax = 80;
            p.wingTime = 55;
            relay.OnEnterWorld();
            Wear(item,hide:hidden);

            int now = 0, total = 0;
            NPC target = first;
            for (int j = 0; j < take.Hits.Length; ++j) {
                Tap tap = take.Hits[j];
                Wear(item, tap.t - now, hide:hidden);
                now = tap.t;
                p.Center = new Vector2(2000 + 16 * tap.x, 2000 + gravity * 16 * tap.y);
                p.velocity = new Vector2(tap.vx, gravity * tap.vy);
                p.statMana = tap.mana;
                target = tap.other == 0 ? first : second;
                target.Center = p.Center + new Vector2(16 * tap.dx, gravity * 16 * tap.dy);
                target.velocity = (target.Center - p.Center).SafeNormalize(Vector2.UnitX) * (5 * tap.drift);
                p.MinionAttackTargetNPC = tap.mark == 0 ? -1 : target.whoAmI;
                if (tap.paid > 0) {
                    relay.OnConsumeMana(strike,tap.paid);
                    total += tap.paid;
                }
                if (tap.hurt != 0) relay.OnHurt(new Player.HurtInfo { Damage = 1 });
                if (j == 0) {
                    relay.OnHitNPCWithItem(wrong,target,default,10);
                    relay.OnHitNPCWithItem(strike,target,default,0);
                    shot.owner = 11;
                    relay.OnHitNPCWithProj(shot,target,default,10);
                    shot.owner = p.whoAmI;
                    target.friendly = true;
                    relay.OnHitNPCWithItem(strike,target,default,10);
                    target.friendly = false;
                    Check(relay.Stage == 0, "spurious opening " + label);
                }
                if ((j + slot) % 2 == 0) relay.OnHitNPCWithProj(shot,target,default,10);
                else relay.OnHitNPCWithItem(strike,target,default,10);
                if (j + 1 < take.Hits.Length) {
                    for (int repeat = 0; repeat < 12; ++repeat) relay.OnHitNPCWithProj(shot,target,default,10);
                    Check(relay.Stage == j + 1 && relay.Cooldown == 0, "jewel step " + j + " " + label);
                }
            }
            Check(relay.Cooldown > 0 && relay.Window == 0, "jewel queues next tick " + label);
            Wear(item,hide:hidden);
            Check(relay.Stage == 0 && relay.Window == take.Span && relay.Cooldown == take.Cycle,
                "jewel span " + label);
            ++opens;

            float Bonus(Item test)
            {
                var mod = new NPC.HitModifiers();
                relay.ModifyHitNPCWithItem(test,target,ref mod);
                return mod.FinalDamage.ApplyTo(100f) - 100f;
            }
            if (take.Gift == "Rill")
                Check(p.statMana == Math.Min(100,take.Hits[^1].mana + Math.Min(16,total / 3)),
                    "only paid mana returned " + label);
            if (take.Gift == "Flight") Check(Near(p.wingTime,73), "spent flight " + label);
            if (take.Gift == "Wind") Check(Near(p.moveSpeed,1.18f), "wind " + label);
            if (take.Gift == "Rise") {
                Check(Near(Bonus(strike),0), "rising start " + label);
                Wear(item,take.Span-1,hide:hidden);
            }
            if (take.Gift == "Trail") {
                Check(Near(Bonus(strike),0), "trail start " + label);
                p.Center += new Vector2(160,0);
            }
            if (take.Gift == "Bond") p.MinionAttackTargetNPC = target.whoAmI;
            float peak = take.Gift == "Spill" ? take.Power * .5f : take.Power;
            Check(Near(Bonus(wrong),0) && Near(Bonus(strike),peak), "jewel final modifier " + label);
            var projectileMod = new NPC.HitModifiers();
            relay.ModifyHitNPCWithProj(shot,target,ref projectileMod);
            Check(Near(projectileMod.FinalDamage.ApplyTo(100f) - 100,peak), "projectile parity " + label);
            if (take.Gift == "Post") {
                p.Center += new Vector2(113,0);
                Check(Near(Bonus(strike),0), "post radius " + label);
            }
            if (take.Gift == "Pool") {
                target.Center += new Vector2(145,0);
                Check(Near(Bonus(strike),0), "pool radius " + label);
            }
            if (take.Gift is "Thread" or "Spill") {
                target = ReferenceEquals(first,target) ? second : first;
                Check(Near(Bonus(strike),take.Gift == "Thread" ? 0 : take.Power), "jewel subject " + label);
            }
            if (take.Gift == "Bond") {
                p.MinionAttackTargetNPC = -1;
                Check(Near(Bonus(strike),peak/2), "jewel unmarked " + label);
            }
            if (take.Gift == "Bell") {
                relay.OnHitNPCWithProj(shot,target,default,10);
                Wear(item,17);
                Check(Near(Bonus(strike),0), "bell rests " + label);
                Wear(item);
                Check(Near(Bonus(strike),peak), "bell returns " + label);
            }
            if (take.Gift == "Beat") {
                Wear(item,30);
                Check(Near(Bonus(strike),0), "offbeat " + label);
            }
            if (take.Gift == "Guard") {
                var guard = new Player.HurtModifiers();
                relay.ModifyHurt(ref guard);
                Check(Near(guard.FinalDamage.ApplyTo(100f),82f), "one ward " + label);
                relay.OnHurt(new Player.HurtInfo { Damage = 1 });
                guard = new Player.HurtModifiers();
                relay.ModifyHurt(ref guard);
                Check(Near(guard.FinalDamage.ApplyTo(100f),100f), "ward consumed " + label);
            }
            if (take.Gift == "Glass") {
                relay.OnHurt(new Player.HurtInfo { Damage = 1 });
                Check(relay.Window == 0 && Near(Bonus(strike),0), "glass broke " + label);
            }
            int before = relay.Cooldown;
            Wear(other);
            Check(relay.Window == 0 && relay.Stage == 0 && relay.Cooldown == before - 1, "no swap refresh " + label);
            Wear(null);
            Check(relay.Slot == -1 && relay.Cooldown == before - 2, "off slot recovery " + label);
            Wear(item,before - 2);
            Check(relay.Cooldown == 0 && relay.Window == 0 && relay.Stage == 0, "clean rearms " + label);
        }
        relay.UpdateDead();
        Check(relay.Slot == -1 && relay.Window == 0 && relay.Stage == 0, "death clears jewel state");
        Write($"JEWEL CHECK: {ids.Count} distinct jewels, {opens} gravity/combat takes, {hints.Count} hints; slots, recipes, item/projectile, utility & cooldown checks passed");
    }
}
