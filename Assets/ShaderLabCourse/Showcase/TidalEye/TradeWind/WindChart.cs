using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    internal sealed partial class SailingPanel
    {
        void Gauge(float x,float y,float amount,int glyph,Color c)
        {
            Symbol(x,y,glyph,31,c);
            for(int i=0;i<7;i++)
            {
                float fill=Clamp01(7*amount-i);
                float px=x+29+i*15;
                Symbol(px,y,13,18,Ink);
                Symbol(px,y,13,14,Color.Lerp(new Color32(84,108,121,255),c,fill));
            }
        }
        void DrawSea(Voyage v,TideJourney g)
        {
            ShadeCorners();
            if(g.Trail.Active){DrawTrail(g.Trail);return;}
            if(v.Rescue.Active){DrawRescue(v);return;}
            int n=g.Log.Current;
            int target=g.Beacon>=0?g.Beacon:v.Nearest;
            ChapterMark(0,n,g.Beacon<0?"追 风 群 岛":ChapterName[n],false);
            string line=target<0?"群岛探索完成":Voyage.Names[target]+"   ·   "+
                RoundToInt(Vector2.Distance(v.Position,(Vector2)v.Stamps[target]))+" m";
            Text(184,134,line,19,Cream,body,TextAnchor.MiddleLeft);
            var weather=TideOverlay.Area(TideAction.Weather,width,height,true);
            float highlight=Hover(TideAction.Weather,weather);
            Shadow(0,155,513,145,.78f);
            Symbol(60,205,10,39+7*highlight,Mint,-Atan2(v.Wind.y,v.Wind.x)*Rad2Deg);
            Text(88,204,"Y   "+v.Weather.Label+"    "+RoundToInt(4+v.Weather.Storm*7+v.Weather.Gust*9)+" m/s",
                18,highlight>.4f?Gold:Mint,body,TextAnchor.MiddleLeft);
            for(int i=0;i<v.Stamps.Length;i++)
            {
                float x=width-.131f*height+(i-2)*26;
                float y=.25f*height+4-Abs(i-2)*4;
                Symbol(x,y,12,31,Ink);
                Symbol(x,y,12,22,i<v.Count?Gold:new Color32(151,180,185,255));
            }
            float y0=height-81;
            Text(80,y0-10,RoundToInt(v.Speed*1.94384f).ToString("00"),57,Cream,number);
            Text(80,y0+37,"航速  /  节",16,Gold);
            Gauge(158,y0-21,v.Canvas,15,Mint);
            Gauge(158,y0+16,v.Charge,14,Gold);
            Sound();
            Token(TideAction.Camera,6,"视角","C");
            Token(TideAction.Map,7,"海图","M");
            if(v.TimeSinceStamp<3.5f && v.Last!=g.Beacon)
                Caption(v.Count==5?"集齐罗盘星，鎏金帆已展开":Voyage.Names[v.Last]+"   ·   收到罗盘星",66,true);
            if(!v.Departed)
            {
                Shadow(width/2,height,-650,-250,.86f);Shadow(width/2,height,650,-250,.86f);
                MedalButton(TideAction.Rescue,"雾海救鲸  J",false);
                MedalButton(TideAction.Land,"登岛冒险  L",true);
                MedalButton(TideAction.Enter,"水城解谜  回车",false);
                Text(width/2,height-27,"W S  收放帆     A D  掌舵     空格  借风     M  海图     F9  观景",17,Cream);
            }
            else if(v.AtEdge) Caption("前方是外海，转舵或按 R 回港",height-54);
            else if(v.Impact>0) Caption("触礁了，转向后按 W 扬帆",height-54,true);
            else if(v.Boost>0) Caption("借 风 疾 行",height-54,true);
        }

        static readonly string[] Keys={"W   S","A   D","空格","C   F","拖动","T    Y","H   P","K","J","L","回车","F9","R"};
        static readonly string[] Actions={"扬帆与收帆","左右掌舵","借风加速","切换视角","环绕观察","昼夜与天气","隐藏与暂停","声音开关","雾海救鲸","登岛冒险","水城解谜","进入或退出观景","返回港口"};
        void ChapterSeals(TideJourney g,float t)
        {
            for(int i=0;i<TideChapter.All.Length;i++)
            {
                var id=TideAction.Chapter1+i;
                Rect r=TideOverlay.Area(id,width,height,true);
                bool open=i<=g.Log.Current;
                float hot=open?Hover(id,r):0;
                float x=r.center.x-81+hot*7-(1-t)*(i+1)*20;
                float y=r.center.y;
                alpha=t*(open?1:.56f);
                Portrait(x,y,99+hot*14,i+1,open);
                Text(x+76,y-19,ChapterName[i],26,hot>0?Gold:Cream,title,TextAnchor.MiddleLeft);
                string sub=!open?"尚未开启":g.Log.Best(i)>0?"最佳  "+g.Log.Best(i)+" 步":"开始航程";
                Text(x+77,y+24,sub,18,open?Gold:Cream,body,TextAnchor.MiddleLeft);
            }
            alpha=t;
        }
        void DrawChart(Voyage v,TideJourney g)
        {
            float left=TideOverlay.ChartWing(width),right=width-left,mid=height*.5f;
            float t=SmoothStep(0,1,(now-mapOpened)/.36f);
            alpha*=t;
            if(v.Rescue.Active){RescueChart(left,right,mid);return;}
            Text(left,mid-324,"航 海 图 册",39,Cream,title);
            Text(left,mid-270,"T H E    W I N D W A R D    I S L E S",14,Gold,number);
            Rule(left,mid-232,260);
            ChapterSeals(g,t);
            Rule(left,mid+225,269);
            Text(left,mid+275,"罗盘星    "+v.Count+" / 5",21,Cream);
            Text(left,mid+319,"金环标记下一座潮门",18,Gold);
            Text(right,mid-324,"掌 舵 手 册",36,Cream,title);
            Rule(right,mid-259,262);
            for(int i=0;i<Keys.Length;i++)
            {
                float y=mid-207+i*37;
                Text(right-38,y,Keys[i],20,Gold,body,TextAnchor.MiddleRight);
                Text(right+8,y,Actions[i],19,Cream,body,TextAnchor.MiddleLeft);
            }
            Rule(right,mid+280,262);
            Token(TideAction.Map,7,"合起","M");
        }
    }
}
