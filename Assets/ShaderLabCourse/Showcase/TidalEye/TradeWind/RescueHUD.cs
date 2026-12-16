using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    internal sealed partial class SailingPanel
    {
        void DrawTrail(CliffRun r)
        {
            float c=width*.5f;
            ChapterMark(0,0,r.Won?"日 冕 重 燃":r.Ended?"风 已 停 息":"踏 风 登 屿",false);
            Text(182,135,"浮岛  "+(r.Checkpoint+1)+" / 7     风灵  "+r.Defeats+" / 2",19,Mint,body,TextAnchor.MiddleLeft);
            MedalButton(TideAction.Leave,"返航  B",false);
            Sound();
            Shadow(width,0,-510,241,.88f);
            Text(width-118,64,r.Age.ToString("0.0")+" s",29,Gold,number);
            for(int k=0;k<7;k++)
            {
                float x=width-208+k*30;
                Symbol(x,107,13,18,k<=r.Checkpoint?Mint:Ink);
                if(k==r.Checkpoint)Shine(x,107,32,0);
            }
            for(int i=0;i<3;i++)Symbol(62+43*i,height-75,12,43,i<r.Lives?Gold:Ink);
            Text(width-100,height-76,"F   回正镜头",17,Cream);
            if(r.Ended)
            {
                Caption(r.Won?"抵达日冕神殿     ·     落水 "+r.Falls+" 次":"风灵夺走了火种",67,true);
                MedalButton(TideAction.Again,"重新登岛   R",true);
                return;
            }
            if(r.Combat)
            {
                Caption(r.Telegraph>=0?"风灵扑击  ·  跳起或避开红圈":"风灵封印   × "+r.GuardHP+"     靠近后按 E 震退",65,true);
                MedalButton(TideAction.Ping,r.Lock>0?"回气  "+r.Lock.ToString("0.0")+" s":"风鸣   E",r.Lock<=0);
            }
            else
            {
                string tip=r.Climbing?"正在攀上崖壁":r.Gliding?"按住空格滑翔，松开落地":
                    r.Checkpoint==3?"向青色风柱起跳，按住空格乘风越谷":
                    r.Checkpoint==6?"走进拱门下的金光":r.Checkpoint==1 || r.Checkpoint==4?"向岩壁起跳，持续前进自动攀爬":
                    "W A S D   移动      空格   跳跃      长按空格   滑翔";
                Caption(r.Notice>0?r.Line:tip,height-61,r.Notice>0);
            }
        }

        void RescueChart(float left,float right,float mid)
        {
            Text(left,mid-176,"雾 海 救 鲸",40,Cream,title);
            Rule(left,mid-112,243);
            Text(left,mid-48,"薄荷菱形  ·  幼鲸",22,Mint);
            Text(left,mid+12,"金色圆环  ·  灯标",22,Gold);
            Text(left,mid+72,"红色空圈  ·  涡流",22,Cream);
            Text(left,mid+132,"红色菱形  ·  巨鳐",22,Cream);
            Text(right,mid-176,"护 航 手 册",36,Cream,title);
            Rule(right,mid-112,238);
            Text(right,mid-48,"E  探测与反击",22,Mint);
            Text(right,mid+12,"空格  借风冲刺",22,Cream);
            Text(right,mid+72,"R  重新出航",22,Cream);
            Text(right,mid+132,"B  退出任务",22,Cream);
            Token(TideAction.Map,7,"合起","M");
        }
        void DrawRescue(Voyage v)
        {
            var r=v.Rescue;
            bool search=r.Phase==RescueStep.Listen, guard=r.Phase==RescueStep.Guard;
            float c=width*.5f;
            ChapterMark(0,0,r.Ended?(r.Won?"鲸 歌 响 起":"信 号 中 断"):search?"雾 中 寻 鲸":guard?"守 护 灯 标":"风 暴 护 航",false);
            string subtitle=guard?"击退巨鳐  "+r.Deflected+" / 2":r.Ended?"雾海救鲸":v.Weather.Name+"    "+r.Time.ToString("0.0")+" s";
            Text(183,135,subtitle,20,Mint,body,TextAnchor.MiddleLeft);
            MedalButton(TideAction.Leave,"返航  B",false);
            Sound();
            Token(TideAction.Camera,6,"视角","C");
            Token(TideAction.Map,7,"海图","M");
            if(r.Ended)
            {
                Caption(r.Won?"幼鲸安全抵达   ·   "+r.Time.ToString("0.0")+" 秒    "+(r.Record?"新纪录":"最佳 "+r.Best.ToString("0.0")+" 秒"):"护航失败  ·  等红圈亮起再发声波",77,true);
                MedalButton(TideAction.Again,"重新出航   R",true);
                return;
            }
            for(int i=0;i<3;i++) Symbol(61+i*43,height-105,12,46,i<r.Lives?Gold:Ink);
            Text(44,height-56,"船体   "+r.Lives+" / 3     "+RoundToInt(v.Speed*1.944f)+" 节",18,Cream,body,TextAnchor.MiddleLeft);
            if(r.Windup>=0)
            {
                Caption(guard?"巨鳐逼近  ·  按 E 反击":"巨鳐扑击  ·  按 E 或驶离红圈",66,true);
                Pennant(c,140,1,300);
                Text(c,139,"扑击倒计时   "+((1-r.Windup)*Lifeline.Warning).ToString("0.0")+" s",21,Ink,body,TextAnchor.MiddleCenter,false);
            }
            else if(!r.Located) Caption(r.Radius>=0?"声波搜索中…":"按 E 定位幼鲸",66);
            else if(guard) Caption("已系泊   ·   红圈出现时按 E",66);
            else
            {
                Vector2 d=r.Goal-v.Position;
                float turn=Vector2.SignedAngle(v.Forward,d);
                string dir=Abs(turn)<9?"保持航向":turn>0?"A  左转":"D  右转";
                Caption((search?"幼鲸":"灯标")+"     "+RoundToInt(d.magnitude)+" m     "+dir,67);
            }
            string tip=r.NoticeLeft>0?r.Notice:search?"W  扬帆    A D  掌舵    靠近幼鲸接应":
                guard?"等巨鳐蓄势，连续击退两次":v.Impact>0?"触礁了，转向后按 W":r.TooFar?"按 S 减速，等待幼鲸":"绕开漩涡，驶入金色光圈    空格  借风";
            Caption(tip,height-163,r.NoticeLeft>0);
            MedalButton(TideAction.Ping,r.Cool>0?"充能   "+r.Cool.ToString("0.0")+" s":"声 波   E",r.Cool<=0);
        }
    }
}
