using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // One helm throughout the excursion. No chapter selector or activity cards.
    internal sealed partial class SailingPanel
    {
        static readonly string[] BayKeys={"回车","W   S","A   D","空格","E","拖动","C   F","T   Y","P   H","K","F9","R"};
        static readonly string[] BayActions={"进入箱庭","扬帆与收帆","左右掌舵","借风冲刺","回声与平流","环绕取景","镜头与回正","光照与天气","暂停与隐藏","声音开关","观景或回船","回到码头"};

        public void DrawBay(Voyage v,bool paused,bool chart,bool hidden,TideScore score,TideJourney journey,StarPassage route,bool diving=false,bool following=false,bool port=false)
        {
            if(hidden && !paused)return;
            scale=TideOverlay.Scale;
            if(scale<=0)return;
            if(type==null)Prepare();
            mouse=TideOverlay.Pointer(scale);
            width=Screen.width/scale;height=Screen.height/scale;
            alpha=1;sea=true;wash=Wash[0];now=Time.unscaledTime;
            muted=score.Muted;
            Color prior=GUI.color;
            GUI.color=Color.white;
            if(paused)
            {
                float y=height*.5f;
                Shadow(width*.5f,0,-800,height*2,.87f);Shadow(width*.5f,0,800,height*2,.87f);
                Portrait(width*.5f,y-99,116,0);
                Text(width*.5f,y,"暂 泊",40,Cream,title);
                MedalButton(TideAction.Resume,"继 续   P",true);
            }
            else if(chart)BayMap(journey,route);
            else if(port && !route.InShot)
                Caption("拖动  环视     滚轮  远近     T  昼夜     H  隐藏     O  回船",height-48);
            else if(diving && !route.InShot)
            {
                Caption(following ? "拖动  环绕水母     滚轮  远近     E  回声     T  昼夜     H  隐藏     V  回船":
                    "V  上浮    G  水母群    拖动  环视    滚轮  深度    W S  控帆    A D  转舵    E  回声    T  昼夜    H  隐藏",height-48);
            }
            else if(route.Active)LoomPanel(v,route);
            else Helm(v,journey,route);
            if(score.Notice>0)Caption(muted?"声音已关闭":"声音已开启",69,true);
            ShowInk();GUI.color=prior;
        }

        void PuzzleSeal(TideJourney journey,Voyage v)
        {
            var area=TideOverlay.BayDoor;
            int n=journey.Log.Current,gate=journey.Beacon;
            bool near=gate>=0 && Vector2.Distance(v.Position,(Vector2)v.Stamps[gate])<12;
            float hot=Hover(TideAction.Enter,area);
            float x=area.x+42+6*hot,y=area.center.y;
            Shadow(0,y-76,498,176,.97f);
            Shadow(0,y+73,473,-152,.90f);
            Portrait(x,y,72+8*hot,n+1,near || hot>0);
            Text(x+53,y-17,"箱庭解谜",24,hot>.2f?Mint:Cream,title,TextAnchor.MiddleLeft);
            Pennant(x+192,y-17,1,70);
            Text(x+192,y-18,"回车",17,Ink,body,TextAnchor.MiddleCenter,false);
            string subtitle=hot>.25f?"进入   "+TideChapter.All[n].Name:
                near?"潮门已开启":Roman[n]+"    "+TideChapter.All[n].Name;
            Text(x+54,y+19,subtitle,18,Gold,body,TextAnchor.MiddleLeft);
        }
        static string Course(Voyage v,Vector2 target)
        {
            float turn=Vector2.SignedAngle(v.Forward,target-v.Position);
            return Abs(turn)<10?"保持航向":turn>0?"A 左转":"D 右转";
        }
        static string PortName(StarPassage route)
            =>route.Destination==3?"星鳐织海":TideChapter.All[route.Destination].Name;

        void LoomPanel(Voyage v,StarPassage route)
        {
            wash=Wash[2];
            float time=route.TimeHere;
            if(route.InShot)
            {
                if(route.Finale>3)
                {
                    alpha=SmoothStep(0,1,route.Finale-3)*SmoothStep(0,1,9-route.Finale);
                    Text(width*.5f,height-113,"星   鳐   初   飞",44,Cream,title);
                    Text(width*.5f,height-65,"第 四 章     ·     织 海 完 成",19,Gold);
                }
                return;
            }
            bool ring=route.Phase==2;
            float amount=ring?route.Progress:route.Thread;
            var c=width*.5f;
            if(time<3.3f)
            {
                alpha=SmoothStep(0,1,time*2)*SmoothStep(0,1,(3.3f-time)*1.7f);
                Shadow(0,height,792,-550,.96f);
                Text(84,height-260,"C H A P T E R     I V",21,Gold,number,TextAnchor.MiddleLeft);
                Text(79,height-193,"星 鳐 织 海",61,Cream,title,TextAnchor.MiddleLeft);
                Text(85,height-119,"沿着发光的潮带，收集散落的星光",23,Mint,body,TextAnchor.MiddleLeft);
                return;
            }
            ShadeCorners();
            float x=53,y=height-105;
            string name=route.Released?"星 鳐 初 飞":ring?"绕 花 织 环":"随 潮 采 光";
            Text(x,55,"I V     /     星 鳐 织 海",20,Gold,title,TextAnchor.MiddleLeft);
            Text(x,110,name,38,Cream,title,TextAnchor.MiddleLeft);
            for(int i=0;i<12;i++)
            {
                float fill=Clamp01(amount*12-i);
                Symbol(x+10+22*i,164,13,21,Ink);
                Symbol(x+10+22*i,164,13,15,Color.Lerp(new Color32(73,115,148,255),ring?Gold:Mint,fill));
            }
            Text(x+292,164,FloorToInt(100*amount)+"%",24,Cream,number,TextAnchor.MiddleLeft);
            Text(81,y+12,RoundToInt(v.Speed*1.94384f).ToString("00"),50,Cream,number);
            Text(81,y+59,"航速  /  节",16,Gold);
            Gauge(158,y+4,v.Canvas,15,Mint);Gauge(158,y+40,v.Charge,14,Gold);
            Sound();
            Token(TideAction.Camera,6,"视角","C");Token(TideAction.Map,7,"海图","M");
            string guide=route.Released?"星鳐已苏醒    ·    W 继续航行    R 回港":
                v.Impact>0?"靠近花心或岸边了   ·   转舵后按 W 扬帆":
                v.Canvas<.06f?"按住 W 扬帆，A D 掌舵":
                route.Rejoin?"驶回金色线头    ·    "+Course(v,route.Aim(v.Position)):
                ring?"绕花一周，接合金线    ·    "+Course(v,route.Aim(v.Position)):
                route.Thread>=1?"星光已满，驶入花心外的光环    ·    "+Course(v,route.Aim(v.Position)):
                (route.Aligned?"沿亮纹航行":"回到青色潮带")+"    ·    "+Course(v,route.Aim(v.Position));
            Shadow(c,height,-560,-205,.96f);Shadow(c,height,560,-205,.96f);
            if(!route.Released)
            {
                string bell=route.Delay>0?"回响   "+route.Delay.ToString("0.0")+" s":"借潮引航   E";
                MedalButton(TideAction.Ping,bell,route.Delay<=0);
            }
            Text(c,height-(route.Released?65:24),guide,20,route.Rejoin?Gold:Cream);
        }
        void Helm(Voyage v,TideJourney journey,StarPassage route)
        {
            var r=v.Rescue;
            bool escort=r.Phase==RescueStep.Home;
            ShadeCorners();
            string place=route.Seeking?"回 声 海 湾":r.Won?"鲸 歌 湾":escort?"引 鲸 归 港":"回 声 海 湾";
            bool offshore=!escort && v.Position.sqrMagnitude>275*275;
            float gap=0;
            if(offshore)place=Archipelago.NearbyGroup(v.Position,out gap);
            ChapterMark(0,0,place,false);
            string nav=r.Won?"幼鲸已归群  ·  自由航行":!r.Located?"等待海面回应":Bearing(v);
            if(route.Seeking)nav=PortName(route)+"    "+RoundToInt(Vector2.Distance(v.Position,route.Gate))+" m     "+Course(v,route.Gate);
            if(offshore)nav="距最近岛岸   "+RoundToInt(gap)+" m     ·     M  海图";
            Text(184,135,nav,19,Mint,body,TextAnchor.MiddleLeft);
            var rect=TideOverlay.Area(TideAction.Weather,width,height,true);
            float f=Hover(TideAction.Weather,rect);
            Shadow(0,155,526,140,.86f);
            Symbol(60,205,10,39+5*f,Mint,-Atan2(v.Wind.y,v.Wind.x)*Rad2Deg);
            Text(88,204,"Y   "+v.Weather.Label+"     "+RoundToInt(4+v.Weather.Storm*8+v.Weather.Gust*9)+" m/s",
                18,f>.4f?Gold:Mint,body,TextAnchor.MiddleLeft);
            if(!route.Seeking)PuzzleSeal(journey,v);
            float y=height-81;
            Text(80,y-10,RoundToInt(v.Speed*1.94384f).ToString("00"),57,Cream,number);
            Text(80,y+37,"航速  /  节",16,Gold);
            Gauge(158,y-21,v.Canvas,15,Mint);Gauge(158,y+16,v.Charge,14,Gold);
            Sound();
            Token(TideAction.Camera,6,"视角","C");Token(TideAction.Map,7,"海图","M");
            Shadow(width/2,height,-580,-244,.91f);Shadow(width/2,height,580,-244,.91f);
            string bell=r.Cool>.01f?"回响   "+r.Cool.ToString("0.0")+" s":escort?"平息涡流   E":"鸣响船铃   E";
            if(route.Seeking)
            {
                Text(width*.5f,height-107,(v.Departed?"驶入潮门":"W  扬帆前往")+"   ·   "+PortName(route),28,Gold,title);
                Rule(width*.5f,height-75,286);
            }
            else MedalButton(TideAction.Ping,bell,r.Cool<=0);
            string tip=!v.Departed?"W  扬帆    A D  掌舵    S  收帆    V  下潜    G  水母群    M  海图    T  昼夜    F9  观景":
                v.Impact>0?"靠岸了，转舵后扬帆":v.Torrent>.06f?"落水推开了船头，朝水流外侧掌舵":
                v.AtEdge?"前方是外海，转舵返航":r.TooFar?"按 S 收帆，等等幼鲸":
                escort?"避开涡心，护送幼鲸进入灯塔旁的金色水域":
                !r.Located?"按 E 寻找幼鲸    ·    M 海图":r.Won?"T  切换光照     Y  天气     H  隐藏界面":"跟着蓝光靠近幼鲸    ·    空格借风";
            if(route.Seeking)tip="A D 掌舵    S 收帆    V 下潜    E 引鲸    M 选章    F9 观景";
            if(offshore && v.AtEdge)tip="已到外海边缘，转舵返航    ·    M  海图    R  回港";
            tip+="    O 望港    J 夜航鲸歌    N 观云    B 逐日裂谷";
            Text(width*.5f,height-25,tip,18,Cream);
            if(!route.Seeking && r.NoticeLeft>0)Caption(r.Notice,66,true);
        }
        static string Bearing(Voyage v)
        {
            var r=v.Rescue;
            Vector2 d=r.Goal-v.Position;
            float turn=Vector2.SignedAngle(v.Forward,d);
            return (r.Phase==RescueStep.Home?"灯塔":"幼鲸")+"   "+RoundToInt(d.magnitude)+" m    "+
                (Abs(turn)<9?"保持航向":turn>0?"A  左转":"D  右转");
        }
        void BayMap(TideJourney journey,StarPassage route)
        {
            float left=TideOverlay.ChartWing(width),right=width-left,mid=height*.5f;
            alpha=SmoothStep(0,1,(now-mapOpened)/.36f);
            Text(left,mid-310,"水 城 箱 庭",38,Cream,title);
            Text(left,mid-263,"点击已开启的章节    ·    B 返航",18,Gold);
            Rule(left,mid-224,245);
            ChapterSeals(journey,alpha);
            Rule(left,mid+219,244);
            Text(left,mid+263,route.Complete?"IV    星鳐织海    ·    已通关":journey.Log.Cleared==3?"IV    星鳐织海    ·    已开启":"IV    通过星轨天穹后开启",20,Gold);
            Text(left,mid+304,route.Active?"沿青色潮带采光，绕花织环":route.Seeking?"沿金线驶入潮门，自动开启":"护送幼鲸到金色圆环",18,Mint);
            Text(left,mid+341,route.Active?"E 借潮辅助    R 回港":route.Seeking?"E 引鲸    ·    回车 重玩箱庭":"E 平息涡流    R 回港",18,Cream);
            Text(right,mid-309,"掌 舵 手 册",36,Cream,title);
            Rule(right,mid-250,250);
            for(int i=0;i<BayKeys.Length;i++)
            {
                float y=mid-205+i*40;
                Text(right-38,y,BayKeys[i],20,Gold,body,TextAnchor.MiddleRight);
                Text(right+8,y,BayActions[i],20,Cream,body,TextAnchor.MiddleLeft);
            }
            Rule(right,mid+282,262);
            Token(TideAction.Map,7,"合起","M");
        }
    }
}
