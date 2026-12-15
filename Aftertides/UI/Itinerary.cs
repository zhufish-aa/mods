using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

public sealed partial class TideHud
{
    static bool worldChart, outfitting, fromBoss;
    static int school, readPart;
    static string Distance(int n)=>S(n+" 格",n+" tiles");
    static void WorldPage(bool click)
    {
        var actor=Main.LocalPlayer;
        int i=selected;
        float t=Main.GlobalTimeWrappedHourly;
        bool field=Landfall.Site(i,out var goal);
        bool here=field&&Landfall.Here(actor.Center,goal);
        bool traced=Landfall.Tracked==i;
        bool voyage=Voyage.Cleared(i);
        bool stamped=Landfall.Has(i);
        var c=Atlas.Data[i].Pearl;
        var heading=S($"航印   {Landfall.Stamps} / 20",$"SEALS   {Landfall.Stamps} / 20");
        bool back=Over(31,210,107,37);
        Button(31,210,107,37,Mist,viewingGrove&&selected==7?S("< 第09战","< FIGHT 09"):S("< 返回","< BACK"),true,back,.70f);
        if(back&&click){if(BackToNine())return;passage=worldChart=tempest=false;SoundEngine.PlaySound(SoundID.MenuTick);return;}
        Txt(S("实地海图","CHART"),152,217,.8f,Sea,0,102);
        bool coastward=Over(255,210,132,37);
        Button(255,210,132,37,Bone,S("岸上支线  >","SHORE  >"),true,coastward,.72f);
        if(coastward&&click){VisitDistrict(i);return;}
        Txt(heading,537,217,.78f,Bone,1,146);
        // A geographical section, not a drawing of a pretend continent. Preserve
        // XY, indicate depth as three differently hatched strata and outline the coast.
        const int L=31,W=506,T=252,H=211;
        const int ax=L+16,bx=L+W-16,MapHeight=140,ay=T+15,by=T+MapHeight-16;
        int px(float x)=>Math.Clamp(ax+(int)MathF.Round((bx-ax)*x/Main.maxTilesX),ax,bx);
        int py(float y)=>Math.Clamp(ay+(int)MathF.Round((by-ay)*y/Main.maxTilesY),ay,by);
        Vector2 locate(Vector2 p)=>new(px(p.X/16),py(p.Y/16));
        int surface=py((float)Main.worldSurface),stone=py((float)Main.rockLayer);
        // Reserve a footer; old full-height geography put the deepest marks
        // behind the region buttons and made them unreachable with the mouse.
        ChartSections(L,T,W,MapHeight,surface,stone,ax,bx,T+MapHeight-3,ay,by);
        var baseAt=locate(new Vector2(Main.spawnTileX,Main.spawnTileY)*16);
        Patch(Station,320,260,18,20,(int)baseAt.X-5,(int)baseAt.Y-17,Color.White);
        if(Over((int)baseAt.X-4,(int)baseAt.Y-16,14,16))Main.instance.MouseText(S("出生点","Spawn"));
        var a=locate(actor.Center);
        // Squashed world coordinates often put rooms in the same pixel.
        // The four region selectors and marker hit cycling make every port reachable.
        Span<int> known=stackalloc int[4];
        Span<int> seen=stackalloc int[4];
        known.Clear();seen.Clear();
        float nearest=12*12;
        int hovered=-1;
        bool mouth=Landfall.Approach(actor,i,out var entry);
        var g=locate(goal);
        for(int offset=1;offset<=20;offset++){
            int j=(i+offset)%20;
            if(!Landfall.Site(j,out var at))continue;
            int region=Landfall.Region(j);
            known[region]++;if(Landfall.Has(j))seen[region]++;
            var q=locate(at);
            float dx=(Main.mouseX-ox)/z-q.X,dy=(Main.mouseY-oy)/z-q.Y;
            float score=dx*dx+dy*dy;
            if(score<nearest){nearest=score;hovered=j;}
            if(field&&Vector2.DistanceSquared(q,g)<96)continue;
            var dot=Landfall.Has(j)?Bone:Voyage.Cleared(j)?Sea:Mist;
            Patch(Station,342,260,10,10,(int)q.X-5,(int)q.Y-5,dot);
        }
        if(field){
            if(mouth){
                var prior=g;g=locate(entry);
                GuideMarks(g,prior,t,true);
                Patch(Station,358,260,10,10,(int)prior.X-5,(int)prior.Y-5,Bone);
            }
            GuideMarks(a,g,t,false);
            Ink.Haze(Batch,V(g.X,g.Y),c,.60f,39*z);
            CameoAt(V(g.X,g.Y),.47f);
            Crossing.Sign(Batch,i,V(g.X,g.Y),z*.43f);
        }
        if(!here)Patch(Station,296,260,18,18,(int)a.X-9,(int)a.Y-9,Color.White);
        if(hovered>=0){
            Main.instance.MouseText((hovered+1).ToString("00")+" · "+Landfall.Place(hovered));
            if(click){chapter=hovered/5;selected=hovered;tempest=false;SoundEngine.PlaySound(SoundID.MenuTick);return;}
        }
        for(int region=0;region<4;region++){
            int x=L+8+region*123,y=T+H-65;
            int first=-1,nextPort=-1;
            for(int k=1;k<=20;k++){
                int idx=(i+k)%20;
                if(Landfall.Region(idx)!=region)continue;
                if(first<0)first=idx;
                if(Landfall.Site(idx,out _)){nextPort=idx;break;}
            }
            if(nextPort<0)nextPort=first;
            bool cur=region==Landfall.Region(i),hot=Over(x,y,120,32);
            TabFace(x,y,120,32,cur,hot);
            Txt(Landfall.Area(first)+"  "+seen[region]+"/"+known[region],x+60,y+7,.65f,cur?Bone:White,.5f,112);
            if(hot){
                Main.instance.MouseText(S("切换地点：","Cycle port: ")+Landfall.Place(nextPort));
                if(click){selected=nextPort;chapter=nextPort/5;tempest=false;SoundEngine.PlaySound(SoundID.MenuTick);return;}
            }
        }
        Txt(S("西","W"),L+8,T+H-26,.77f,Mist);
        Txt(S("东","E"),L+W-8,T+H-26,.77f,Mist,1);
        string key=S("星 你    ·    旗 出生点    ·    航标 实地目的地","You · Flag: spawn · Crest: destination");
        string travel=field&&!here&&!stamped?i switch{
            1=>S("沿山肩架绳，分段搭平台落脚补给。","Use hillside ropes with platform rest stops."),
            2=>S("带木材和绳，沿高处搭平台过谷。","Bring wood and rope. Bridge the valleys."),
            _ when mouth=>S("带绳和平台。断坡分段下，进井后跟绳走。","Pack rope and platforms. Descend in stages, then follow the well rope."),
            _ => key
        }:key;
        Txt(travel,L+W/2,T+H-26,.69f,White,.5f,W-69);
        if(Over(L+32,T+H-30,W-64,27))Tooltip(key+"\n"+S("多站重叠时，重复点击对应地区可逐站选择。","For overlapping landmarks, click the region repeatedly to cycle."));

        var target=field?(mouth?KarstWorld.Direction(actor):Landfall.Direction(actor,goal)):S("本世界未找到此站。可选下方就地航线。","Port not present here. Use the local route.");
        Txt(target,L,468,.78f,here?Bone:Sea,0,W-1);
        bool marker=Over(31,501,154,46),ferry=Over(197,501,159,46),practice=Over(367,501,170,46);
        bool taxi=field&&stamped&&!here&&Landfall.CanFerry(actor,i);
        bool obstructed=taxi&&Main.netMode!=NetmodeID.MultiplayerClient&&!Landfall.SafeLanding(actor,goal);
        if(obstructed)taxi=false;
        Button(31,501,154,46,Sea,traced?S("取消指引","UNPIN"):S("标记航向","TRACK"),field||traced,marker,.79f);
        Button(197,501,159,46,Bone,S("搭乘渡船","FERRY"),taxi,ferry,.79f);
        Button(367,501,170,46,Mist,S("就地航线","LOCAL ROUTE"),true,practice,.79f);
        if(marker)Main.instance.MouseText(S("在小地图和屏幕标记实地位置。首次须亲自抵达。","Mark the port on the map and HUD. Reach it yourself on the first trip."));
        if(ferry)Tooltip(!field?S("本世界没有可用码头。","This port has no usable berth here."):
            !stamped?S("在此完成实地远征后可乘船重访。","Complete the passage here to unlock return trips."):
            here?S("已经到站。","You are already here."):
            obstructed?S("落脚处被挡，请先清理码头。","Clear the landing before sailing."):
            !Landfall.Berth(actor)?S("请到出生点或任一已盖印的站点上船。","Board at spawn or any stamped port."):
            taxi?S("立刻乘船到这处码头。","Sail to this berth now."):Landfall.CannotSail);
        if(practice)Tooltip(LocalCourse(i,S("原地展开任务，同样获得材料与勋章，但不会盖实地航印。","Play here. Earn materials and medals but no landmark stamp.")));
        Rule(552,216,330,true);
        Txt(Landfall.Area(i),571,217,.77f,Sea,0,194);
        Txt(!field?S("未设站","NO PORT"):stamped?S("已盖印","STAMPED"):S("待探访","UNSTAMPED"),869,217,.70f,stamped?Bone:Mist,1,101);
        Txt(Landfall.Place(i),571,242,1.09f,White,0,297);
        var route=Soundings.At(i);
        Txt(route.Title+"   /   "+CourseSize(i),571,278,.8f,c,0,296);
        Para(field?route.Notes:LocalCourse(i,route.Notes),571,305,296,.72f,Bone,19);
        Rule(571,384,296);
        // Do not advertise an unobtainable port stamp in a pre-expansion world.
        Stamp(field?Ink.Art("Heritage/"+Atlas.Data[i].Key):ChapterThread(i/5),591,413,39);
        string cargo=field?Lang.GetItemNameValue(Heritage.Seal(i))+"  ×"+(tempest?2:1):
            Soundings.SpoolName(i/5)+"  ×"+(tempest?"7–8":"4–5");
        Txt(cargo,620,392,.76f,Bone,0,250);
        bool choice=field&&HasKeepsake(i);
        Txt(!field?S("就地仍有材料，不盖实地印","Local materials, no stamp"):choice?FieldNote(i):S("实地归航后可凭印改制武器","Field victory lets you refit weapons"),
            620,414,.67f,choice?Sea:Mist,0,250);
        if(Over(568,386,301,55))
        {
            string benefit=S("实地盖印后，1 枚本页航印和 2 份矿材可改制武器。",
                "Stamp this port to refit a weapon for 1 matching seal and 2 ore.");
            Tooltip(!field?LocalCourse(i,S("点左下方「就地航线」获取本章材料和勋章。","Choose Local route for chapter materials and medals.")):
                choice?FieldStory(i)+"\n"+benefit:benefit);
        }
        bool gear=Over(571,445,142,41),mode=Over(723,445,146,41),action=Over(571,496,298,51);
        bool stop=Crossing.Running&&Crossing.Captain==Main.myPlayer;
        bool ok=stop||!Crossing.Running&&voyage&&field&&!Atlas.Busy();
        bool switchMode=Crossing.Stars(i)>0&&!Crossing.Running;
        Button(571,445,142,41,Bone,S("职业图纸","OUTFITS"),true,gear,.78f);
        Button(723,445,146,41,Sea,tempest?S("逆风","GALE"):S("顺风","FAIR"),switchMode,mode,.78f);
        string next=stop?S("收帆","WITHDRAW"):Crossing.Running?S("正在远征","UNDERWAY"):!voyage?S("先击败此潮主","CLEAR THIS BOSS"):
            Atlas.Busy()?S("战斗中","IN BATTLE"):!field?S("未发现此站","NO PORT HERE"):here?S("从本站出发","SET SAIL HERE"):S("追踪目的地","SHOW THE WAY");
        Button(571,496,298,51,c,next,ok,action,.91f);
        if(mode)Tooltip(!switchMode?S("先完成一次顺风远征。","Finish one fair passage first."):
            field?S("逆风航时更短，额外获得一枚航印。","Gale: less time, one more seal."):
            S("逆风航时更短，就地归航可得 7–8 份材料。","Gale: less time, 7–8 materials on a local return."));
        if(!click)return;
        if(gear){outfitting=true;school=Math.Clamp(school,0,3);readPart=0;}
        else if(mode&&switchMode)tempest=!tempest;
        else if(practice)worldChart=false;
        else if(ferry&&taxi){Close();Landfall.Request(actor,i);return;}
        else if(marker&&(traced||field)){
            Landfall.Track(actor,i);tracking=false;
            if(!traced){Close();return;}
        }else if(action&&ok){
            Close();
            if(stop)Crossing.Withdraw(actor);
            else if(here)Crossing.Request(actor,i,tempest,true);
            else{Landfall.Tracked=i;tracking=false;Crossing.AnchorNotice=0;}
            return;
        }else return;
        SoundEngine.PlaySound(SoundID.MenuTick);
    }
    static void SailingCompass(int w,int h)
    {
        var player=Main.LocalPlayer;
        int i=Landfall.Tracked;
        if(player.dead||!player.active||!player.HasItem(ModContent.ItemType<TideAtlas>())||Main.playerInventory)return;
        if(!Landfall.Site(i,out var goal)){Landfall.Tracked=-1;return;}
        if(Landfall.Region(i)==0 && Descent(player,out var waypoint))
        {
            ShowBearing(w,h,waypoint.At-player.Center,false,waypoint.Name,Travel(player,waypoint),route:i);
            return;
        }
        bool mouth=Landfall.Approach(player,i,out var entry);
        if(mouth)goal=entry;
        var g=goal-player.Center;
        bool here=Landfall.Here(player.Center,goal);
        ShowBearing(w,h,g,here,Landfall.Area(i)+" · "+(mouth?Landfall.EntranceLabel:Landfall.Place(i)),
            mouth&&here?S("沿吊索向下，寻找井室","Descend the rope to the well"):Landfall.Direction(player,goal),route:i);
    }
}
