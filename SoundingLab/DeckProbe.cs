using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // Rendering fixture only. Temporary inputs, including the orchard and
    // correspondence, are restored in finally. No passage is launched, no
    // encounter advances, and no progression record is saved.
    void DeckChecks()
    {
        if (font == null || device == null) { Write("Deck probe: no active FNA font"); return; }
        Check(!(bool)GetPass("Running"), "Deck requires an empty clock");
        var ui = typeof(TideHud); var c = typeof(Crossing);
        bool zh = (bool)book.GetProperty("Zh", LocalStatic).GetValue(null);
        var names = new [] { "Route","Captain","Age","Step","Elapsed","Stock","Value","Other","Errors",
            "Seed","Storm","Direction","Marker","Carrier","Offshore","LastOffshore","Grove","Recipient","Letter","LastReturn","LastReward","LastTier","LastTime","AnchorNotice" };
        var clockNames = new [] { "flight","identity","tick","lit","seal","oldGrade","pop","loss","stung","nearAt","announced","surge","timer","ox","oy","z" };
        var prior = names.ToDictionary(k => k, GetPass);
        var clockState = clockNames.ToDictionary(k => k, k => ui.GetField(k, LocalStatic).GetValue(null));
        Vector2[] quays = (Vector2[])GetPass("Quays"), restore = quays.ToArray();
        var pos = actor.position;
        int me = T.myPlayer, w = T.screenWidth, h = T.screenHeight;
        bool full = T.mapFullscreen, bag = T.playerInventory;
        int samples = 0, checks = 0, paints = 0;
        float smallest = 1f;
        string shortest = "";
        var glyphs = new HashSet<int>();
        string prefix = "Clocks_" + (zh ? "zh_" : "en_");
        void Put(string key, object value)
        {
            var field = c.GetField(key, LocalStatic);
            if (field != null) field.SetValue(null,value);
            else c.GetProperty(key, LocalStatic).SetValue(null,value);
        }
        object Stage(int i,int s,bool gale,int point)
        {
            Put("Route", i); Put("Step",s); Put("Captain",0);
            Put("Storm",gale); Put("Direction",1); Put("Carrier", i==0 && s%2==1 ? 0 : 255);
            Put("Seed",0); Put("Age", i==1 ? 131 : i==3 ? 117 : i==16 ? 137 : i==17 ? 145 : 348);
            Put("Errors", i%4); Put("Marker", i==0 ? 2 : -1);
            Put("Elapsed",0); Put("Stock", i==0 ? s/2 : i==15 ? (1<<(s%4))-1 : 0);
            Put("Value",0); Put("Other",0);
            if(i==7){Put("Stock",s/4);Put("Other",s/2-s/4);if(s%2==1)Put("Marker",s%4==1?0:1);}
            if(i==9&&s%2==0){Put("Stock",s==0?0:s==2?1:5);Put("Other",(1<<(s/2+1))-1);}
            if(i==19)Put("Recipient",s<=3?-1:1);
            var initial=C("Sample");
            int period=(int)ReadMark(initial,"Ticks");
            int span=Math.Max(1,period*point/100);
            Put("Elapsed",span);
            if ((bool)ReadMark(initial,"Combat")) Put("Stock",Math.Min(period-1,span));
            if(i==18){Put("Value",112);Put("Other",61);}
            else if(i!=0 || s%2==0)Put("Value",span);
            return C("Sample");
        }
        void Inspect(int i,int s,bool gale,int point)
        {
            object q=Stage(i,s,gale,point);
            object reading=Call(ui,"ReadDeck",q,actor);
            int count=(int)ReadMark(reading,"Filled"), total=(int)ReadMark(reading,"Total");
            int icon=(int)ReadMark(reading,"Glyph");
            string action=(string)ReadMark(reading,"Action");
            string goal=(string)ReadMark(reading,"Goal");
            float meter=(float)ReadMark(reading,"Meter");
            string desc=$"reading {i}:{s} {point} {gale} {goal}: {action}";
            Check(!string.IsNullOrEmpty(goal)&&!string.IsNullOrEmpty(action),desc);
            Check(0<=count && count<=total && total is >0 and <=9,desc);
            Check((uint)icon<22 && float.IsFinite(meter) && meter>=-1 && meter<=1,desc);
            Check(!action.Contains("失误")&&!action.Contains("Error"),desc);
            if(i==0)Check(count==s/2 && total==3,"crab progress counts pools");
            if(i==0 && s%2==1 && point==77)
                Check(action.Contains(zh?"跳":"Jump"),"crab jump window");
            if (i==7) Check(count==s/2 && total==4,"roots count pairings, not the opening drops");
            if(i==9&&s%2==0)Check(total==s/2+1,"wind groups count physical vanes");
            if(i==18)Check(total==3,"three balanced tides");
            if(i==19&&s is 3 or 7)Check(total==1,"one address and one overlap, never an escort");
            glyphs.Add(icon);
            float scale= Math.Min(258/Math.Max(1f,font.MeasureString(action).X),
                122/Math.Max(1f,font.MeasureString(goal+"  "+count+"/"+total).X));
            if(scale<smallest){smallest=scale;shortest=desc;}
            samples++;
        }
        void Begin(Matrix transform)
        {
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,transform);
        }
        void Displays()
        {
            device.SetRenderTarget(target);device.Clear(new Color(24,42,50));
            Begin(Matrix.Identity);
            try
            {
                TideWindow.Passage(batch,W,H,T.screenPosition,3,13,1);
                for(int j=0;j<20;j++)
                {
                    NPC npc=new();npc.SetDefaults(Id("Enemy",j));
                    var dial=npc.BossBar as Astrolabe;
                    Check(dial!=null&&npc.ModNPC is TideLord,"dial and owner "+j);
                    // No entities are added to the world. Only the draw parameters vary.
                    int life=j==7?0:j==16?1:10000-385*j;
                    var par = new Terraria.DataStructures.BossBarDrawParams {
                        BarCenter=new Vector2(314+650*(j/10),39+71*(j%10)),
                        BarColor=Color.White,Life=life,LifeMax=10000,ShowText=(j%2)==0
                    };
                    Check(!dial.PreDraw(batch,npc,ref par),"native HP draw "+j);
                    par.ShieldMax=1;
                    Check(dial.PreDraw(batch,npc,ref par),"native shield fallback "+j);
                    paints++;
                }
            }
            finally{Save(prefix+"dials");}
            device.SetRenderTarget(target);device.Clear(new Color(192,204,223));
            Begin(Matrix.Identity);
            try{TideWindow.Passage(batch,W,H,T.screenPosition,6,13,1);}
            finally{batch.End();}
            for(int j=0;j<8;j++)
            {
                int i=new[]{0,7,8,9,11,13,18,19}[j];
                ui.GetField("announced",LocalStatic).SetValue(null,i);
                ui.GetField("surge",LocalStatic).SetValue(null,j%3==1?1:0);
                ui.GetField("timer",LocalStatic).SetValue(null,60);
                Begin(Matrix.CreateTranslation(-315+630*(j%2),-45+162*(j/2),0));
                try{Call(ui,"DrawTitle",W,H);paints++;}
                finally{if(j==7)Save(prefix+"titles");else batch.End();}
            }
        }
        void CheckChoices()
        {
            object Card()=>Call(ui,"ReadDeck",C("Sample"),actor);
            string Action()=>(string)ReadMark(Card(),"Action");
            int variants=0;
            var center=actor.Center;
            foreach(bool field in new[]{false,true})
            foreach(int bed in new[]{-1,0,1})
            foreach(int progress in new[]{0,1,12,23})
            {
                Stage(7,7,false,15);
                Put("Offshore",field); Put("Marker",bed);Put("Value",progress);Put("Stock",0);Put("Other",3);
                string action=Action();
                if(!field)Check(action.Contains(zh?"试栽":"Trial")&&
                    !action.Contains("6")&&!action.Contains("22")&&!action.Contains(zh?"一音":"graze"),
                    "trial orchard promises a reward: "+action);
                if(field&&progress>0&&bed==1)Check(action.Contains(zh?"一音":"graze"),"glass fourth-root sign");
                if(field&&progress>0&&bed==0)Check(action.Contains("6"),"amber-root sign");
                variants++;
            }
            for(int n=1;n<=3;n++)
            {
                Stage(9,(n-1)*2,false,51);
                int required=(1<<n)-1;
                for(int lit=0;lit<=required;lit++)
                {
                    Put("Stock",lit);Put("Other",required);
                    var card=Card();
                    Check((int)ReadMark(card,"Mask")==lit&&(int)ReadMark(card,"Total")==n&&
                        (int)ReadMark(card,"Filled")==System.Numerics.BitOperations.PopCount((uint)lit),
                        $"vane mask {lit}/{required}");
                    variants++;
                }
            }
            Stage(19,7,false,35);
            var place=(Vector2)ReadMark(C("Sample"),"Spot");
            Put("Value",9);
            foreach(int dx in new[]{-124,-30,-29,0,29,30,124})
            {
                actor.Center=place+new Vector2(dx,0);
                string action=Action();
                string cue=Math.Abs(dx)<=29?(zh?"停住":"Hold still"):dx<0?(zh?"向右":"right"):(zh?"向左":"left");
                Check(action.Contains(cue),$"coast register {dx} {cue}: {action}");
                variants++;
            }
            actor.Center=center;
            Write($"Deck: {variants} trial beds, vane-mask and letter alignment boundary checks PASS.");
        }
        void CheckScales()
        {
            var origin=actor.Center;
            int cases=0;
            object Current()=>Call(ui,"ReadDeck",C("Sample"),actor);
            string Verb(object card)=>(string)ReadMark(card,"Action");
            string Tone(object card)=>ReadMark(card,"Call").ToString();
            foreach(bool storm in new[]{true,false})
            foreach(int sign in new[]{-1,1})
            for(int step=0;step<3;step++)
            foreach(int bank in new[]{0,1})
            {
                Stage(18,step,storm,40);Put("Direction",sign);
                Vector2 pan=(Vector2)C("ScalePan",bank),other=(Vector2)C("ScalePan",1-bank);
                Check((bool)Call(ui,"SunOnLeft")==((bank==0?pan:other).X<(bank==0?other:pan).X),
                    "sun must be drawn on its physical side");
                string way=other.X<pan.X?(zh?"左":"Left"):(zh?"右":"Right");
                void Water(int local,int distant)
                {
                    Put("Value",bank==0?local:distant);
                    Put("Other",bank==0?distant:local);
                }
                actor.Center=pan;
                foreach(int level in new[]{1,99,100,145,146,148})
                {
                    Water(level,0);
                    var card=Current();
                    Check(level<146?Tone(card)=="Hold":Tone(card)=="Now"&&Verb(card).Contains(way),
                        "pan: hold through gold then cross "+level+" "+Verb(card));
                    cases++;
                }
                Water(91,108);
                Check(Tone(Current())=="Hold","do not abandon the second pan short of gold");
                Water(0,124);actor.Center=pan+new Vector2(0,84);
                Check(Verb(Current()).Contains(zh?"翅膀":"wings"),"elevated pan");
                actor.Center=pan-new Vector2(0,84);
                Check(Verb(Current()).Contains(zh?"收翅":"Drop"),"pan below");
                Water(142,4);actor.Center=(pan+other)*.5f;
                Check(Verb(Current()).Contains(way),"recover while in transit");
                Water(0,0);
                Check(Verb(Current()).Contains(zh?"选一盘":"either pan"),"equal empty pans");
                cases+=5;
            }
            actor.Center=origin;
            Write($"Deck: {cases} pan checks across three distances, both tides, orientations and approaches PASS.");
        }
        void ScalePrint()
        {
            var origin=actor.Center;
            device.SetRenderTarget(target);device.Clear(new Color(19,31,45));
            Begin(Matrix.Identity);
            try{TideWindow.Passage(batch,W,H,T.screenPosition,18,17f,1);}
            finally{batch.End();}
            for(int j=0;j<10;j++)
            {
                int frame=j/2;
                Stage(18,1,j%2!=0,32);Put("Direction",j%2==0?1:-1);
                Vector2 sun=(Vector2)C("ScalePan",0),moon=(Vector2)C("ScalePan",1);
                actor.Center=frame==0?(sun+moon)*.5f:frame==4?moon:sun;
                Put("Value",new[]{0,60,117,148,114}[frame]);Put("Other",frame==4?86:0);
                Call(ui,"PlaceClock",W,H,false);
                int dx=(j%2==0?90:720)-(int)ui.GetField("ox",LocalStatic).GetValue(null);
                int dy=j/2*137+14-(int)ui.GetField("oy",LocalStatic).GetValue(null);
                Begin(Matrix.CreateTranslation(dx,dy,0));
                try{Call(ui,"DrawVoyage",W,H);paints++;}
                finally{if(j==9)Save(prefix+"pans");else batch.End();}
            }
            actor.Center=origin;
        }
        void CheckReceipts()
        {
            int cases=0;
            foreach(int i in new[]{7,19})
            foreach(bool kept in new[]{true,false})
            foreach(int grade in new[]{0,1,2,3})
            foreach(int old in new[]{0,1})
            {
                Put("LastOffshore",kept);
                // Deliberately poison the *live* state with the opposite trip.
                Put("Offshore",!kept);Put("Recipient",1-old);
                Put("Grove",old*4);Put("Letter",old);
                string line=(string)Call(ui,"VoyageFooter",i,grade);
                if(grade==0)Check(line.Contains(zh?"再次启航":"try again"),"withdrawal looked final: "+line);
                else if(!kept)
                    Check(line.Contains(zh?"未变":"unchanged")&&!line.Contains("24")&&!line.Contains("316"),
                        "local receipt claims old world choices: "+line);
                else if(i==7)
                    Check(line.Contains(old==0?"316":"228"),"field trees not read from world: "+line);
                else
                    Check(line.Contains((string)Call(ui,"Addressee",old)),"stale address on receipt "+line);
                cases++;
            }
            foreach(int step in new[]{1,3,5})
            {
                object q=Stage(9,step,false,31);
                string call=(string)ReadMark(Call(ui,"ReadDeck",q,actor),"Action");
                Check(call.Contains(zh?"城":"City")&&call.Contains(zh?"鲸虱":"lice")&&!call.Contains("泊船")&&
                    !call.Contains("Berth"),"city still offers a ferry: "+call);
                cases++;
            }
            Write($"Deck: {cases} tests of restored world, local/field receipts, withdrawals and city guards PASS.");
        }
        void ReceiptPrint()
        {
            device.SetRenderTarget(target);device.Clear(new Color(19,31,45));
            Begin(Matrix.Identity);
            try{TideWindow.Passage(batch,W,H,T.screenPosition,19,9.2f,1);}
            finally{batch.End();}
            for(int j=0;j<10;j++)
            {
                bool receipt=j>=4;
                int route=j switch {0 or 4 or 5=>7,1=>9,_=>19};
                Stage(route,j switch {0=>7,1=>5,2 or 3=>3,_=>0},false,70);
                Put("Offshore",j is 1 or 2);
                if(j==0)Put("Marker",0);
                if(j==2)Put("Marker",-1);
                if(j==3)Put("Marker",1);
                if(receipt)
                {
                    Put("LastOffshore",j%2==0);Put("LastReturn",route);Put("LastTime",2758);
                    Put("LastTier",j==9?0:j<6?3:2);Put("LastReward",j==9?0:j<6?8:5);
                    Put("Grove",4);Put("Letter",j>=8?1:0);Put("AnchorNotice",300);
                }
                Call(ui,"PlaceClock",W,H,receipt);
                int dx=(j%2==0?90:720)-(int)ui.GetField("ox",LocalStatic).GetValue(null);
                int dy=j/2*137+14-(int)ui.GetField("oy",LocalStatic).GetValue(null);
                Begin(Matrix.CreateTranslation(dx,dy,0));
                try{Call(ui,receipt?"DrawInvitation":"DrawVoyage",W,H);paints++;}
                finally{if(j==9)Save(prefix+"receipts");else batch.End();}
            }
        }
        void KeepsakePrint()
        {
            var center=actor.Center;
            device.SetRenderTarget(target);device.Clear(new Color(19,31,45));
            Begin(Matrix.Identity);
            try{TideWindow.Passage(batch,W,H,T.screenPosition,7,9.2f,1);}
            finally{batch.End();}
            for(int j=0;j<10;j++)
            {
                actor.Center=center;
                int route=j<2?7:j<4?9:19;
                int step=j switch {0=>1,1=>7,2=>2,3=>4,4=>3,5 or 6=>7,_=>8};
                object stage=Stage(route,step,false,61);
                Put("Offshore",true);
                if(j==1){Put("Stock",0);Put("Other",3);Put("Marker",1);}
                if(j==3){Put("Stock",4);Put("Marker",2);}
                if(j is 5 or 6)
                {
                    Put("Recipient",j-5);Put("Value",j==6?14:0);
                    actor.Center=(Vector2)ReadMark(stage,"Spot")+new Vector2(j==5?68:0,0);
                }
                bool receipt=j>=8;
                if(receipt)
                {
                    Put("LastOffshore",true);Put("LastReturn",7);Put("LastTime",2813);Put("LastTier",j==8?2:3);
                    Put("Grove",j==8?2:0);Put("LastReward",j==8?5:8);Put("AnchorNotice",300);
                }
                Call(ui,"PlaceClock",W,H,receipt);
                int dx=(j%2==0?90:720)-(int)ui.GetField("ox",LocalStatic).GetValue(null);
                int dy=j/2*137+14-(int)ui.GetField("oy",LocalStatic).GetValue(null);
                Begin(Matrix.CreateTranslation(dx,dy,0));
                try{Call(ui,receipt?"DrawInvitation":"DrawVoyage",W,H);paints++;}
                finally{if(j==9)Save(prefix+"choices");else batch.End();}
            }
            actor.Center=center;
        }
        void ContactPrint(int sheet)
        {
            device.SetRenderTarget(target);device.Clear(new Color(19,31,45));
            Begin(Matrix.Identity);
            try{TideWindow.Passage(batch,W,H,T.screenPosition,4+sheet*5,13,1);}
            finally{batch.End();}
            for(int j=0;j<10;j++){
                int i=sheet*10+j;
                int s=i switch {0=>5,1=>3,2=>4,3=>2,4=>2,5=>3,6=>2,7=>5,8=>3,9=>2,10=>2,11=>3,
                    12=>4,13=>5,14=>3,15=>6,16=>3,17=>3,18=>1, _=>8};
                Put("Route",i); Stage(i,Math.Min(s,ActiveStat("Goal")-1),i%3==0,i==0?77:63);
                Call(ui,"PlaceClock",W,H,false);
                int dx=(j%2==0?90:720)-(int)ui.GetField("ox",LocalStatic).GetValue(null);
                int dy=(j/2)*137+14-(int)ui.GetField("oy",LocalStatic).GetValue(null);
                Begin(Matrix.CreateTranslation(dx,dy,0));
                try { Call(ui,"DrawVoyage",W,H); paints++; }
                finally { if(j==9)Save(prefix+(sheet==0?"01":"11")); else batch.End(); }
            }
        }
        try {
            T.myPlayer=0;T.screenWidth=W;T.screenHeight=H;T.mapFullscreen=T.playerInventory=false;
            for(int j=0;j<5;j++)quays[j]=actor.Center+new Vector2((j-2)*166,0);
            for(int i=0;i<20;i++)
            {
                Put("Route",i);int length=ActiveStat("Goal");
                foreach(bool storm in new[]{false,true})
                    for(int s=0;s<length;s++)
                        foreach(int n in new[]{12,62,77,94})Inspect(i,s,storm,n);
            }
            foreach(bool storm in new[]{false,true})for(int bad=0; bad<=4; bad++)
                foreach(int age in new[]{1,749,750,751,996}) {
                    int expected = storm ? bad<=2 ? 3:2 : bad<=1&&age<=750 ? 2:1;
                    Check((int)Call(ui,"SailRank",storm,bad,age,1000)==expected,"sail boundary");
                    checks++;
                }
            CheckChoices();CheckReceipts();CheckScales();Put("Offshore",false);
            Displays();ContactPrint(0);ContactPrint(1);KeepsakePrint();ReceiptPrint();ScalePrint();
            // Same live layer at a small UI scale plus the two settlement plates.
            foreach(int tier in new[]{-2,-1,0,3}){
                device.SetRenderTarget(target);device.Clear(new Color(16,30,53));Begin(Matrix.Identity);
                try{
                    if(tier==-2){
                        Stage(0,3,false,76);
                        Call(ui,"DrawVoyage",800,600);
                    }else{
                        Put("LastReturn",0);Put("LastTier",tier);Put("LastTime",1758);Put("LastReward",tier==3?8:0);Put("AnchorNotice",240);
                        Call(ui,"DrawInvitation",W,H);
                    }
                    paints++;
                }finally{Save(prefix+"return"+tier);}
            }
            Write($"Deck {prefix}: {samples} stage/phase readings in 40 route variants, {glyphs.Count} objective stamps, {checks} rank edges, {paints} actual FNA overlays. Smallest type capacity {smallest:F3}, {shortest}. PASS");
        }finally{
            foreach(var kv in prior)Put(kv.Key,kv.Value);
            foreach(var kv in clockState)ui.GetField(kv.Key,LocalStatic).SetValue(null,kv.Value);
            restore.CopyTo(quays,0);actor.position=pos;T.myPlayer=me;T.screenWidth=w;T.screenHeight=h;
            T.mapFullscreen=full;T.playerInventory=bag;
        }
    }
}
