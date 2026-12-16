using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Single source of truth for hit tests, chart anchors and scaled game views.
    internal static class TideOverlay
    {
        public static float Scale => Min(Screen.height/900f,Screen.width/1260f);
        public static Vector2 Pointer(float s) => new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y)/s;
        public static float Wing(float w) => Min(362,w*.205f);
        // Reserve the middle of the chart for the expanding compass, even at 4:3.
        public static float ChartWing(float w) => Min(362,w*.136f);
        static Rect Box(float cx,float cy,float w,float h) => new Rect(cx-w*.5f,cy-h*.5f,w,h);
        public static Rect Area(TideAction id,float w,float h,bool sea=false)
        {
            float c=w*.5f, p=Wing(w);
            switch(id)
            {
                case TideAction.Sound: return sea?Box(w-231,h-87,74,87):Box(w-143,64,66,80);
                case TideAction.Camera: return Box(w-148,h-87,74,87);
                case TideAction.Map: return Box(w-65,h-87,74,87);
                case TideAction.Resume: return Box(c,h*.5f+81,244,62);
                case TideAction.Enter: return Box(c+237,h-81,215,60);
                case TideAction.Rescue: return Box(c-237,h-81,215,60);
                case TideAction.Land: return Box(c,h-81,236,68);
                case TideAction.Weather: return Box(173,205,272,58);
                case TideAction.Ping: return Box(c,h-76,241,64);
                case TideAction.Leave: return Box(122,205,184,56);
                case TideAction.Again: return Box(c,h-95,270,68);
                case TideAction.Chapter1: case TideAction.Chapter2: case TideAction.Chapter3:
                    return Box(ChartWing(w),h*.5f-136+(id-TideAction.Chapter1)*136,295,115);
                case TideAction.Back: return Box(w-62,64,72,80);
                case TideAction.Flood: return Box(82,h*.5f-70,120,110);
                case TideAction.Ebb: return Box(82,h*.5f+70,120,110);
                case TideAction.Undo: return Box(w-252,h-91,87,102);
                case TideAction.Reset: return Box(w-164,h-91,87,102);
                case TideAction.Hint: return Box(w-70,h-92,92,104);
                case TideAction.Skip: return Box(w-111,h-48,186,56);
                case TideAction.Replay: return Box(p,h*.5f+215,233,61);
                case TideAction.Next: return Box(p,h*.5f+132,293,73);
                default: return new Rect();
            }
        }
        public static bool Hover(TideAction id,bool sea=false)
        {
            float s=Scale;
            return s>0 && Area(id,Screen.width/s,Screen.height/s,sea).Contains(Pointer(s));
        }
        public static TideAction RoomHit(TidePhase phase,int chapter)
        {
            if(phase==TidePhase.Curtain) return TideAction.None;
            if(phase==TidePhase.Rise || phase==TidePhase.Crossing)
                return Hover(TideAction.Skip)?TideAction.Skip:TideAction.None;
            if(Hover(TideAction.Back)) return TideAction.Back;
            if(Hover(TideAction.Sound)) return TideAction.Sound;
            if(phase==TidePhase.Clear)
                return Hover(TideAction.Next)?TideAction.Next:Hover(TideAction.Replay)?TideAction.Replay:TideAction.None;
            if(chapter==1)
            {
                if(Hover(TideAction.Flood)) return TideAction.Flood;
                if(Hover(TideAction.Ebb)) return TideAction.Ebb;
            }
            if(Hover(TideAction.Undo)) return TideAction.Undo;
            if(Hover(TideAction.Reset)) return TideAction.Reset;
            return Hover(TideAction.Hint)?TideAction.Hint:TideAction.None;
        }
        public static Rect BayDoor => Box(178,296,292,92);
        public static TideAction BayHit(bool paused,bool chart,bool hidden,int unlocked,StarPassage route)
        {
            if(paused)return Hover(TideAction.Resume,true)?TideAction.Resume:TideAction.None;
            if(hidden)return TideAction.None;
            if(Hover(TideAction.Map,true))return TideAction.Map;
            if(chart)
            {
                for(int i=0;i<=unlocked;i++)
                    if(Hover(TideAction.Chapter1+i,true))return TideAction.Chapter1+i;
                return TideAction.None;
            }
            if(route.Escort && Scale>0 && BayDoor.Contains(Pointer(Scale)))return TideAction.Enter;
            if(Hover(TideAction.Sound,true))return TideAction.Sound;
            if(Hover(TideAction.Camera,true))return TideAction.Camera;
            if(!route.Active && Hover(TideAction.Weather,true))return TideAction.Weather;
            if(!route.Seeking && !route.Released && Hover(TideAction.Ping,true))return TideAction.Ping;
            float s=Scale;
            if(s>0 && Vector2.Distance(Pointer(s),new Vector2(Screen.width/s-.131f*Screen.height/s,.131f*Screen.height/s))<.105f*Screen.height/s)
                return TideAction.Map;
            return TideAction.None;
        }

        public static TideAction Hit(TideJourney game,Voyage v,bool paused,bool chart,bool hidden)
        {
            if(game.Curtain>.12f || (hidden && !paused) || game.Helm.Held) return TideAction.None;
            if(game.Active) return RoomHit(game.Phase,game.Chapter);
            if(game.Trail.Active)
            {
                if(paused) return Hover(TideAction.Resume,true)?TideAction.Resume:TideAction.None;
                if(Hover(TideAction.Leave,true))return TideAction.Leave;
                if(Hover(TideAction.Sound,true))return TideAction.Sound;
                if(game.Trail.Ended && Hover(TideAction.Again,true))return TideAction.Again;
                if(game.Trail.Combat && Hover(TideAction.Ping,true))return TideAction.Ping;
                return TideAction.None;
            }
            if(chart)
            {
                if(Hover(TideAction.Map,true)) return TideAction.Map;
                if(v.Rescue.Active)return TideAction.None;
                for(int i=0;i<=game.Log.Current;i++)
                    if(Hover(TideAction.Chapter1+i,true)) return TideAction.Chapter1+i;
                return TideAction.None;
            }
            if(paused) return Hover(TideAction.Resume,true)?TideAction.Resume:TideAction.None;
            if(Hover(TideAction.Map,true)) return TideAction.Map;
            if(Hover(TideAction.Sound,true)) return TideAction.Sound;
            if(Hover(TideAction.Camera,true)) return TideAction.Camera;
            if(v.Rescue.Active)
            {
                if(Hover(TideAction.Leave,true)) return TideAction.Leave;
                if(v.Rescue.Ended && Hover(TideAction.Again,true)) return TideAction.Again;
                if(!v.Rescue.Ended && Hover(TideAction.Ping,true)) return TideAction.Ping;
            }
            else
            {
                if(Hover(TideAction.Weather,true)) return TideAction.Weather;
                if(!v.Departed && Hover(TideAction.Enter,true)) return TideAction.Enter;
                if(!v.Departed && Hover(TideAction.Rescue,true)) return TideAction.Rescue;
                if(!v.Departed && Hover(TideAction.Land,true)) return TideAction.Land;
            }
            float scale=Scale;
            if(scale>0 && Vector2.Distance(Pointer(scale),new Vector2(Screen.width/scale-.131f*Screen.height/scale,.131f*Screen.height/scale))<.105f*Screen.height/scale)
                return TideAction.Map;
            return TideAction.None;
        }
    }

    internal sealed partial class SailingPanel
    {
        static readonly string[] Verses={"让海水穿过日轮，唤醒沉睡的城","让三座支池同时映出月亮","连成双环，让星鲸游过夜空"};
        static readonly string[] Tasks={"点击箭头石台引水，长按可拨舵预演","调平两组桥面，将水引入所有支池","同色星印反向联动，接通两道环流"};
        static readonly string[] Endings={"日轮已升","水莲初绽","群星归航"};
        void WingShade()
        {
            float reach=Min(width*.78f,1240);
            Shadow(0,0,reach,3.1f*height,1);
            Shadow(0,height,reach,-3.1f*height,1);
            Shadow(0,height,reach*.83f,-2.6f*height,.82f);
        }
        void Skip()
        {
            var r=TideOverlay.Area(TideAction.Skip,width,height);
            float f=Hover(TideAction.Skip,r);
            Symbol(r.xMax-22+4*f,r.center.y,10,44,Color.white);
            Text(r.center.x-21,r.center.y,"空格   跳过",18,f>.25f?Gold:Cream);
        }
        void DrawTides(TideJourney g)
        {
            var b=g.Board;
            int n=g.Chapter;
            float mid=height*.5f,p=TideOverlay.Wing(width);
            if(g.Phase==TidePhase.Rise)
            {
                float fade=SmoothStep(0,1,(g.Age-.49f)/.68f)*(1-SmoothStep(0,1,(g.Age-3.42f)/.85f));
                alpha*=fade;
                WingShade();
                float x=p-(1-fade)*52;
                Portrait(x,mid-103,184+fade*18,n+1);
                Text(x,mid+45,"C H A P T E R     "+Roman[n],18,Gold,number);
                Text(x,mid+110,ChapterName[n],53,Cream,title);
                Rule(x,mid+159,298);
                Text(x,mid+201,Verses[n],22,Cream,title);
                alpha=1;
                Skip();
                return;
            }
            if(g.Phase==TidePhase.Crossing)
            {
                Skip();
                return;
            }
            if(g.Phase==TidePhase.Clear)
            {
                float t=SmoothStep(0,1,g.Age/.65f);
                alpha=t;
                WingShade();
                float y=mid-166+53*(1-t);
                Portrait(p,y,185+20*Sin(t*PI),n+1);
                for(int j=0;j<14;j++)
                {
                    float phase=2*PI*j/14+now*.08f;
                    float d=132+27*Sin(now*1.6f+j*14);
                    Shine(p+Cos(phase)*d,y+Sin(phase)*d*.8f,12+j%3*7,j);
                }
                Text(p,mid-23,Endings[n],47,Cream,title);
                string record=g.Practice?"练习航程":g.NewRecord?"新纪录":"最佳 "+g.Log.Best(n)+" 步";
                Text(p,mid+33,b.Moves+" 步     ·     提示 "+g.Hints+" 次     ·     "+record,19,Gold);
                Rule(p,mid+76,277);
                if(g.PassageTo>=0)
                {
                    string port=g.Last?"星鳐织海":TideChapter.All[n+1].Name;
                    Text(p,mid+114,"下一站   "+port,24,Cream,title);
                    Text(p,mid+153,"自动扬帆   "+CeilToInt(Max(0,3.4f-g.Age)),18,Mint);
                }
                else MedalButton(TideAction.Next,g.Last?"返回帆船":"前往"+TideChapter.All[n+1].Name,true);
                MedalButton(TideAction.Replay,"再试一次   R",false);
            }
            else
            {
                ShadeCorners();
                ChapterMark(n+1,n,ChapterName[n],g.Practice);
                Symbol(191,135,14,26,Mint);
                Text(212,134,b.WetCount+" / "+b.Total,21,Mint,number,TextAnchor.MiddleLeft);
                Text(311,134,"漏口  "+b.LeakCount,18,Cream,body,TextAnchor.MiddleLeft);
                if(n==1)
                {
                    Shadow(0,mid,335,-325,.78f);Shadow(0,mid,335,325,.78f);
                    bool a=b.BridgeRaised(1),r=b.BridgeRaised(2);
                    Token(TideAction.Flood,8,a?"降青桥":"升青桥","1",g.BridgeHint==1,a?180:0);
                    Token(TideAction.Ebb,9,r?"降红桥":"升红桥","2",g.BridgeHint==2,r?180:0);
                }
                Text(76,height-90,b.Moves.ToString("00"),56,Cream,number);
                Text(76,height-41,"步 数",16,Gold);
                Symbol(141,height-78,13,10,Gold);
                Text(169,height-96,"左键  顺转",18,Cream,body,TextAnchor.MiddleLeft);
                Text(169,height-61,"右键  逆转",18,Cream,body,TextAnchor.MiddleLeft);
                Token(TideAction.Undo,0,"撤销","Z");
                Token(TideAction.Reset,1,"重来","R");
                Token(TideAction.Hint,2,"提示","H",true);
                if(g.Helm.Open) Wheel(g.Helm,b.Total);
                else if(g.MessageTime>0) Caption(g.Message,height-61,true);
                else if(b.Moves==0) Caption(Tasks[n],height-61);
                else if(n==2 && b.Partner(g.Selected)>=0) Caption("同色的另一枚星印会反向旋转",height-61);
                else if(g.Selected>=0 && !b.Fixed(g.Selected)) Caption("长按或按 G 拨舵，预演水路",height-61);
            }
            Sound();
            Token(TideAction.Back,3,"返航","B");
        }
    }
}
