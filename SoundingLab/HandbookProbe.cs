using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // Only called by the opt-in Driftglass harness, after Prepare/ReadFont.
    // Use the actual item entry, input edges and FNA draw, not a second mock UI.
    void HandbookProbe()
    {
        if (font == null || device == null) { Write("Logbook probe skipped: FNA or font not ready"); return; }
        var ui = typeof(TideHud);
        var v = ModContent.GetInstance<Voyage>();
        var c = ModContent.GetInstance<Crossing>();
        var p = ModContent.GetInstance<IsletPost>();
        var sh = ModContent.GetInstance<ShoreBook>();
        var saveV = new TagCompound(); v.SaveWorldData(saveV);
        var saveC = new TagCompound(); c.SaveWorldData(saveC);
        var saveP = new TagCompound(); p.SaveWorldData(saveP);
        var saveSh = new TagCompound(); sh.SaveWorldData(saveSh);
        bool zh = (bool)book.GetProperty("Zh", LocalStatic).GetValue(null);
        string prefix = "Notes_" + (zh ? "zh_" : "en_");
        var data = (Array)book.GetField("Data", LocalStatic).GetValue(null);
        string Key(int i) { var row = data.GetValue(i); return (string)row.GetType().GetProperty("Key").GetValue(row); }
        object Get(string name) => ui.GetField(name, LocalStatic).GetValue(null);
        void Set(string name, object x) => ui.GetField(name, LocalStatic).SetValue(null, x);
        object Do(string method) => ui.GetMethod(method, LocalStatic).Invoke(null, null);
        FieldInfo Sea(string name) => typeof(Crossing).GetField(name, LocalStatic);
        var states = new [] { "open", "closing", "held", "selected", "chapter", "tracking", "habitat", "passage", "worldChart", "outfitting",
            "fromBoss", "school", "tempest", "readPart", "choseSchool", "ashore", "beforeShore", "beforeMap", "notebook", "viewingGrove",
            "unread", "lastRead", "shorePin", "posted", "tourStarted", "tryChapter", "phrase", "z", "ox", "oy" }.ToDictionary(k => k, Get);
        var anchor = new [] { "AnchorNotice", "LastTier", "LastReturn", "LastOffshore" }.ToDictionary(k => k, k => Sea(k).GetValue(null));
        var trace = typeof(Landfall).GetField("Tracked", LocalStatic);
        object oldTrace = trace.GetValue(null);
        bool menu = T.gameMenu, down = T.mouseLeft, capture = actor.mouseInterface;
        int prev = T.myPlayer, w = T.screenWidth, h = T.screenHeight, x0 = T.mouseX, y0 = T.mouseY;
        bool eye = NPC.downedBoss1, mech = NPC.downedMechBossAny, plant = NPC.downedPlantBoss, hard = T.hardMode;
        Item first = actor.inventory[0];
        int taps = 0, draws = 0;
        void Draw(int x = 12, int y = 12, bool pressed = false, string image = null)
        {
            T.mouseX = (int)Get("ox") + (int)(x * (float)Get("z"));
            T.mouseY = (int)Get("oy") + (int)(y * (float)Get("z"));
            T.mouseLeft = pressed;
            device.SetRenderTarget(target); device.Clear(new Color(18, 32, 49));
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null);
            try {
                Do("DrawHud"); draws++;
            } finally {
                if (image == null) { batch.End(); device.SetRenderTarget(null); }
                else Save(prefix + image);
            }
        }
        void Tap(int x, int y) { Draw(x, y); Draw(x, y, true); taps++; }
        void Use()
        {
            Set("open", false);
            // The sole client-only branch exercised with this override is
            // TideAtlas.UseItem => Open. Restore BEFORE drawing or clicking.
            bool server = T.dedServ;
            try {
                T.dedServ = false;
                Check(actor.inventory[0].ModItem is TideAtlas && actor.inventory[0].ModItem.UseItem(actor) == true, "use journal item");
            } finally { T.dedServ = server; }
            Check((bool)Get("open"), "Atlas item opens logbook");
            Draw();
        }
        void History(int n, params (int id, int rank)[] stars)
        {
            v.LoadWorldData(new TagCompound { ["charted"] = Enumerable.Range(0, n).Select(Key).ToList() });
            c.LoadWorldData(new TagCompound { ["passages.v1"] = stars.Select(pair =>
                new TagCompound { ["key"] = Key(pair.id), ["medal"] = pair.rank, ["count"] = 1 }).ToList() });
        }
        void Mail(int page, int tier = -1)
        {
            Sea("LastReturn").SetValue(null, page);
            Sea("LastTier").SetValue(null, tier);
            Sea("AnchorNotice").SetValue(null, 535);
            Do("RememberLetter"); Sea("AnchorNotice").SetValue(null, 0);
            Use();
            Check((int)Get("notebook") == page && (int)Get("selected") == page && !(bool)Get("passage"), "post-clear focus " + page);
        }
        void Saved(string name) => Draw(image: name);
        void CheckNoteWidths()
        {
            int texts=0;
            foreach(int index in new[]{7,19})
            {
                string original=(string)Call(ui,"FieldStory",index);
                foreach(int width in new[]{260,370,576,630})
                {
                    string formatted=(string)Call(ui,"WrapNote",original,width,zh);
                    string cached=(string)Call(ui,"WrapNote",original,width,zh);
                    Check(object.ReferenceEquals(formatted,cached),"hover cache must reuse its measured text");
                    string Flatten(string text)=>new string(text.Where(k=>!char.IsWhiteSpace(k)).ToArray());
                    Check(Flatten(original)==Flatten(formatted),"wrapped note loses characters");
                    foreach(var row in formatted.Split('\n'))
                    {
                        Check(font.MeasureString(row).X<=width,$"note spills at {width}: {row}");
                        if(zh&&row.Length>0)Check(!"，。！？；：、）】」".Contains(row[0]),"detached Chinese punctuation");
                    }
                    texts++;
                }
            }
            Write($"Logbook: {texts} native width, preserving and cache checks PASS");
        }
        void CheckKeepsakes()
        {
            History(20);
            bool site=Landfall.Site(7,out _);
            for(int warm=-1;warm<=4;warm++)
            {
                var tag=new TagCompound();
                if(warm>=0)tag["orchard"]=warm;
                c.LoadWorldData(tag);
                string arrival=(string)Call(ui,"GroveArrival");
                Check((int)GetPass("Grove")==warm,"grove save "+warm);
                if(warm>=0)
                {
                    int reach=228+(4-warm)*22;
                    Check(arrival.Contains(reach.ToString()),"first tide radius "+arrival);
                    Check(warm==0?arrival.Contains(zh?"一音":"1 graze"):arrival.Contains((6*warm).ToString()),
                        "first tide benefit "+arrival);
                }
                if(warm is not (0 or 2 or 4))continue;
                Mail(7);
                Tap(90,410);
                Check((bool)Get("passage")&&!(bool)Get("worldChart"),"root local route");
                if(warm==2)Saved("grove_local");
                if(site)
                {
                    Tap(166,493);
                    Check((bool)Get("worldChart"),"root local-to-field link");
                    if(warm==2)Saved("grove_field");
                    Tap(73,225);
                    Check((int)Get("notebook")==7&&!(bool)Get("passage"),"same post-clear note");
                }
                else Tap(482,506);
                Mail(8);Tap(75,224);
                Check((int)Get("selected")==8&&(int)Get("notebook")<0,"back to the ninth boss");
                if(site)
                {
                    Saved("grove_"+warm);
                    Tap(615,554);
                    Check((bool)Get("worldChart")&&(int)Get("selected")==7&&(bool)Get("viewingGrove"),
                        "ninth boss opens the grove without starting");
                    Tap(75,226);
                    Check(!(bool)Get("passage")&&(int)Get("selected")==8&&!(bool)Get("viewingGrove"),
                        "grove returns to the ninth battle");
                }
                Check(!(bool)GetPass("Running")&&!(bool)Ask("Busy")&&(int)GetPass("Grove")==warm,
                    "preview must not launch or overwrite the grove");
            }
            Write($"Logbook: five grove mixes, fresh world, return to ninth battle where present. Field present = {site}. PASS");
        }
        void CheckSavedMail()
        {
            History(20);
            bool port=Landfall.Site(19,out _);
            foreach(int i in new[]{7,19})
            {
                string trial=(string)Call(ui,"LocalCourse",i,"field only");
                Check(trial.Contains(zh?(i==7?"试栽":"试寄"):"trial",StringComparison.OrdinalIgnoreCase),
                    "trial marked before embarking: "+trial);
                Check(!trial.Contains("field only"),"local help reused field benefits");
            }
            foreach(int to in new[]{-1,0,1})
            {
                var tag=new TagCompound();
                if(to>=0)tag["letter"]=to;
                c.LoadWorldData(tag);
                string read=(string)Call(ui,"FiledLetter");
                string text=(string)Call(ui,"FieldStory",19);
                Check((int)GetPass("Letter")==to,"letter load "+to);
                foreach(int reader in new[]{0,1})
                {
                    string body=(string)C("ReadLetter",reader);
                    Check(read.Contains(body)==(reader==to)&&text.Contains(body)==(reader==to),
                        "a receipt must show exactly one saved letter, never the other");
                }
                Mail(19);Tap(90,410);
                Check((bool)Get("passage")&&!(bool)Get("worldChart"),"letter local route");
                Saved(to<0?"unwritten":"letter_"+to);
                if(port)
                {
                    Tap(166,493);
                    Check((bool)Get("worldChart"),"letter link to the shore");
                    Tap(73,225);
                }
                else Tap(482,506);
                Check((int)Get("notebook")==19&&!(bool)Get("passage")&&!((bool)GetPass("Running"))&&
                    (int)GetPass("Letter")==to,"reading must not overwrite or launch");
            }
            Write($"Logbook: two trial labels, fresh page, both saved letters and no cross-spoilers. Port present = {port}. PASS");
        }
        void CheckRopes()
        {
            if(!KarstWorld.Present||KarstWorld.Buried)
            {
                Write("Guide: no open rope gallery in this fixture. Rope directions not exercised.");
                return;
            }
            var origin=actor.position;
            var original=trace.GetValue(null);
            var oldOpen=Get("open");var oldGuide=Get("tracking");var oldPin=Get("shorePin");
            Point first=KarstWorld.Entrance;
            int mouth=(int)ProgramType("KarstPlan").GetField("Mouth",LocalStatic).GetValue(null);
            var inlet=(Point)Call(typeof(KarstWorld),"TileAt",new Point(mouth,0));
            Vector2 Target()
            {
                object[] args={actor,null};
                Check((bool)Call(ui,"PinOnMap",args),"rope waypoint missing "+actor.Center);
                var target=(Vector2)ReadMark(args[1],"At");
                Check(!string.IsNullOrEmpty((string)Call(ui,"MapCue",actor,args[1])),"rope caption");
                return target;
            }
            try
            {
                Set("open",false);Set("tracking",false);Set("shorePin",-1);trace.SetValue(null,0);
                var entry=first.ToVector2()*16+new Vector2(8,0);
                actor.Center=entry;
                if(first.Y<inlet.Y-5)
                {
                    var floor=Target();
                    Check(Math.Abs(floor.X-entry.X)<.5f&&floor.Y>entry.Y,"first rope vertical");
                    Saved("rope_down");
                    actor.Center=floor;
                }
                else actor.Center=new Vector2(entry.X,(inlet.Y-3)*16);
                if(Math.Abs(first.X-inlet.X)>=4)
                {
                    var turn=Target();
                    Check(Math.Abs(turn.X-inlet.X*16-8)<.5f&&Math.Abs(turn.Y-actor.Center.Y)<16f,"gallery crosses before descent");
                    Saved("rope_turn");
                    actor.Center=turn;
                }
                var below=Target();
                Check(Math.Abs(below.X-inlet.X*16-8)<.5f&&below.Y>actor.Center.Y,"second rope vertical");
                Saved("rope_second");
                actor.Center=below;
                object[] tail={actor,null};
                Check(!(bool)Call(ui,"Descent",tail),"guide yields to the final berth at the landing");
                Write($"Guide: actual map needle {entry} via inlet {inlet} down to {below}. PASS");
            }
            finally
            {
                actor.position=origin;trace.SetValue(null,original);
                Set("tracking",oldGuide);Set("open",oldOpen);Set("shorePin",oldPin);
            }
        }
        void CheckBudget()
        {
            int records=0, direct=0, refits=0;
            int Qty(object line,string name)=>(int)ReadMark(line,name);
            for(int i=0;i<20;i++)
            {
                int drops=0;
                int thread=new[]{1,2,2,3,4}[i%5];
                int minimumOre=9+i%5;
                for(int k=0;k<4;k++)
                {
                    object Budget(int mask,int seals,int ore,int yarn,bool field=false,bool press=false)
                        =>Call(ui,"FitBudget",i,k,mask,seals,ore,yarn,field,press);
                    object Plan(object fit)=>ReadMark(fit,"Course");
                    object Line(object fit,string key="Bill")=>ReadMark(Plan(fit),key);
                    bool prize=(int)Call(ui,"Portfolio",i,k,0)==Id("Tool",i);
                    if(prize){direct++;drops++;}
                    for(int mask=0;mask<32;mask++)
                    {
                        int sealCount=4-System.Numerics.BitOperations.PopCount((uint)mask>>1);
                        int oreCount=6-((mask>>1)&1)-((mask>>2)&1)*2-((mask>>3)&1)-((mask>>4)&1)*2;
                        bool maker=!prize&&(mask&1)==0;
                        object plan=Budget(mask,4,minimumOre,4);
                        Check((bool)ReadMark(plan,"Standard"),$"registered recipes {i}/{k} mask {mask}");
                        var line=Line(plan);
                        Check(Qty(line,"Seals")==sealCount && Qty(line,"Ore")==oreCount+(maker?thread+2:0)
                            && Qty(line,"Thread")== (maker?thread:0),$"outfit spend {i}/{k} mask {mask}");
                        var delta=Line(plan,"Missing");
                        Check(Qty(delta,"Seals")+Qty(delta,"Ore")+Qty(delta,"Thread")==0,
                            $"minimum kill and fair reward cover materials {i}/{k}");
                        Check(Qty(plan,"Count")==System.Numerics.BitOperations.PopCount((uint)mask),"pack ownership");
                        records++;
                    }
                    // Held weapon + missing armor. Two chapter materials replace
                    // one short seal only if this world's errand is signed.
                    var no=Budget(1,3,6,2);
                    var yes=Budget(1,3,6,2,false,true);
                    Check(Qty(Line(no,"Missing"),"Seals")==1 && Qty(Line(no),"Thread")==0,"cannot forge a locked stamp");
                    Check(Qty(Plan(yes),"MakeSeals")==1 && Qty(Line(yes),"Seals")==3 &&
                        Qty(Line(yes),"Thread")==2 && Qty(Line(yes,"Missing"),"Thread")==0,"bench seal conversion");
                    if(prize)continue;
                    var ready=Budget(0,5,8,0,true);
                    var reserved=Budget(0,4,minimumOre,4,true);
                    var locked=Budget(0,5,8,0,false);
                    Check((bool)ReadMark(Plan(ready),"Refit") && Qty(Line(ready),"Ore")==8 && Qty(Line(ready),"Seals")==5,
                        "spare seal funds refit");
                    Check(!(bool)ReadMark(Plan(locked),"Refit") && !(bool)ReadMark(Plan(reserved),"Refit"),
                        "refit requires field stamp and does not spend suit seal");
                    refits++;
                }
                Check(drops==1,$"exactly one guaranteed weapon school {i}");
            }
            Write($"Outfit: {records} ownership masks, {direct} drops, {refits} stamped vs locked refits and 80 workbench unlocks PASS");
        }
        try {
            T.myPlayer = 0; T.screenWidth = W; T.screenHeight = H; T.gameMenu = false;
            actor.inventory[0] = new Item(ModContent.ItemType<TideAtlas>());
            trace.SetValue(null, -1); Set("tracking", false);
            Do("ResetHandbook"); Do("ForgetPassage");
            CheckBudget();
            History(0); sh.ClearWorld(); Sea("AnchorNotice").SetValue(null, 0);
            NPC.downedBoss1 = false;
            Use(); Saved("cover");
            Tap(120,47); Saved("reef"); Tap(120,47);
            Tap(605, 340); Check((int)Get("notebook") == 0 && !Voyage.Cleared(0), "new player opening");
            Saved("start");
            Tap(620, 298); Check(!(bool)Ask("Busy") && (bool)Get("open") && (int)Get("notebook") == -1, "no automatic boss summon");
            History(1); Mail(0); Saved("first");
            Tap(400, 278); Check(!(bool)Get("open"), "shore action reached from log; server ignores local toggle");
            NPC.downedBoss1 = true; T.hardMode = NPC.downedMechBossAny = true; NPC.downedPlantBoss = false;
            for (int chapter = 0; chapter < 4; chapter++) {
                int i = chapter * 5;
                History(i + 1); Mail(i);
                for (int k = 0; k < 4; k++) {
                    Tap(145 + 94*k, 477);
                    Check((int)Get("school") == k, "logbook school " + k);
                    Draw();
                    if (i == 10 && k == 2) Saved("prism");
                    Tap(763, 230); Draw();
                    Check((bool)Get("outfitting") && (int)Get("school")==k && (int)Get("readPart")==4 &&
                        (int)Get("selected")==i,"linked jewel on the corresponding page");
                    if(i==10 && k==2)Saved("prism_link");
                    Tap(85,229);Draw();
                    Check(!(bool)Get("passage") && (int)Get("notebook")==i,"jewel returns to notes");
                }
                Tap(415, 526);
                Check((bool)Get("outfitting") && (int)Get("school") == 3, "matching pattern " + i);
                if (i == 10) Saved("outfit");
                Tap(85, 229); Draw();
                Check(!(bool)Get("passage") && (int)Get("notebook") == i, "pattern return");
                Tap(146, 408);
                Check((bool)Get("passage") && !(bool)Get("worldChart"), "local route link");
                if (i == 0 || i == 10) Saved("passage_" + i);
                Tap(482, 507); Draw(); Check(!(bool)Get("passage") && (int)Get("notebook") == i, "local return");
                Tap(316, 411); Check((bool)Get("worldChart"), "field route link");
                if (i == 0 || i == 10) Saved("world_" + i);
                Tap(310, 225); Check((bool)Get("ashore"), "shore from chart");
                Tap(76, 232); Check((bool)Get("worldChart") && (int)Get("selected") == i, "shore to same chart");
                Tap(78, 224); Draw(); Check(!(bool)Get("passage") && (int)Get("notebook") == i, "chart return");
                Tap(145 + 94*2, 477); Tap(600, 283); int picked = (int)Get("selected");
                Check((picked == i+1 || picked == i+2) && !(bool)Ask("Busy"), "branch choice preview only");
                if (i == 10) Check(picked == 12, "well prism chooses the ray");
            }
            History(7); Mail(6); Saved("silver"); Tap(660, 402);
            Check((bool)Get("passage") && (int)Get("selected") == 5, "silver starts with 06");
            History(7, (5, 1)); Mail(6, 1); Tap(660, 402);
            Check((bool)Get("passage") && (int)Get("selected") == 6, "silver needs 07");
            History(7, (5, 1), (6, 2)); Mail(6, 2); Tap(640, 310);
            Check((int)Get("selected") == 8 && Why(8) != "" && !Voyage.Cleared(7), "Plantera remains mandatory");
            p.LoadWorldData(new TagCompound { ["letters"] = 3 });
            History(12); Mail(11); Tap(605, 399); Check((bool)Get("ashore"), "mail opens actual guide");
            Saved("legacy");
            p.LoadWorldData(saveP);
            History(17, (0, 3), (5, 3), (15, 1)); Mail(16); Saved("gold"); Tap(625, 400);
            Check((bool)Get("passage") && (bool)Get("tempest") && (int)Get("selected") == 15, "gale route from hidden meridian");
            History(20);
            for (int i = 0; i < 20; i++) {
                Mail(i); Draw(389, 276);
                Tap(705, 505);
                Check((bool)Get("ashore"), "district " + i);
                Draw();
                Tap(79, 228); Draw();
                Check(!(bool)Get("ashore") && (int)Get("selected") == i, "district return " + i);
            }
            Mail(19); Saved("epilogue");
            Tap(640, 505);
            for (int a = 0; a < 4; a++) {
                Tap(230 + a * 185, 229);
                Saved("coast_" + a);
                for (int k = 0; k < (a == 1 ? 4 : a == 0 ? 2 : 5); k++) {
                    Tap(99, 324 + k * 51); Draw(676, 476);
                }
            }
            bool hasAddress = false;
            Tap(413, 225);
            for (int k = 0; k < 4; k++) {
                if (IsletPost.Origin(k) == default) continue;
                Tap(120, 322 + k*51); Tap(723, 525); Draw();
                Check(!(bool)Get("open") && (int)Get("shorePin") >= 0, "pin an existing sky post");
                Saved("pinned");
                Use(); Check((bool)Get("ashore"), "pin reopens field guide");
                Tap(720, 527); Check((int)Get("shorePin") == -1, "remove compass");
                hasAddress = true; break;
            }
            CheckRopes();
            CheckKeepsakes();
            CheckSavedMail();
            CheckNoteWidths();
            T.screenWidth = 800; T.screenHeight = 600;
            History(11); Mail(10); Tap(330, 476); Draw(); Saved("small");
            Tap(665, 301); Check((int)Get("selected") == 12 && !(bool)Ask("Busy"), "800x600 logbook edges");
            Write($"Logbook {prefix}: actual Atlas UseItem, {draws} FNA frames, {taps} clicks: first/20 letters, four schools and coasts, local/map/pattern returns, gated and alternative courses PASS. Sky post pin = {hasAddress}.");
        } finally {
            v.LoadWorldData(saveV); c.LoadWorldData(saveC); p.LoadWorldData(saveP); sh.LoadWorldData(saveSh);
            foreach (var kv in states) Set(kv.Key, kv.Value);
            foreach (var kv in anchor) Sea(kv.Key).SetValue(null, kv.Value);
            trace.SetValue(null, oldTrace);
            T.gameMenu = menu; T.myPlayer = prev; T.screenWidth = w; T.screenHeight = h;
            T.mouseX = x0; T.mouseY = y0; T.mouseLeft = down; actor.mouseInterface = capture; actor.inventory[0] = first;
            NPC.downedBoss1 = eye; NPC.downedMechBossAny = mech; NPC.downedPlantBoss = plant; T.hardMode = hard;
        }
    }
}
