using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    internal sealed partial class SailingPanel
    {
        // Keep impacts in display space so the cursor and the splash cannot drift apart.
        struct Impact
        {
            public Vector2 position;
            public float born;
            public int direction;
            public bool onBoard;
        }
        readonly Impact[] impacts=new Impact[4];
        readonly float[] pressed=new float[(int)TideAction.Count];
        int slot;
        float mapOpened=-5;
        bool wasOpen;
        public float MapOpen { get; private set; }

        public void Respond(TideAction action,TideJourney g,bool chart)
        {
            if(chart && !wasOpen) mapOpened=Time.unscaledTime;
            wasOpen=chart;
            MapOpen=MoveTowards(MapOpen,chart?1:0,Time.unscaledDeltaTime*3.4f);
            if(!Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1)) return;
            bool board=action==TideAction.None;
            if(board && (g==null || g.Phase!=TidePhase.Turn || g.Stage.Pick(Input.mousePosition)<0 ||
                TideOverlay.RoomHit(g.Phase,g.Chapter)!=TideAction.None)) return;
            if(TideOverlay.Scale<=0) return;
            slot=(slot+1)%impacts.Length;
            impacts[slot]=new Impact{position=TideOverlay.Pointer(TideOverlay.Scale),born=Time.unscaledTime,
                direction=Input.GetMouseButtonDown(1)?-1:1,onBoard=board};
            pressed[(int)action]=Time.unscaledTime;
        }
        float Spring(TideAction action)
        {
            float when=pressed[(int)action],t=now-when;
            if(when<=0 || t>.48f) return 0;
            // squash for 55 ms, rebound through the resting pose, then settle
            return t<.055f?SmoothStep(0,1,t/.055f):Cos((t-.055f)*31)*Exp(-(t-.055f)*9);
        }
        void ShowInk()
        {
            foreach(var mark in impacts)
            {
                if(mark.direction==0) continue;
                float t=(now-mark.born)/.53f;
                if(t>=1 || t<0) continue;
                float pop=1-Pow(1-t,3),fade=1-t*t;
                float size=(mark.onBoard?191:151)*(.22f+.78f*pop);
                Color color=mark.onBoard?Mint:Gold;
                float x=mark.position.x,y=mark.position.y,spin=mark.direction*pop*112;
                void Sweep(float w,float angle,Color c) => Stamp(x,y,w,w,1536,1280,512,512,A(c,fade),angle);
                Sweep(size+4,spin+5,A(Ink,.7f));Sweep(size,spin,color);Sweep(.77f*size,spin-76,Cream);
                for(int i=0;i<9;i++)
                {
                    float angle=PI*2*i/9+mark.direction*pop*.54f;
                    float dist=size*(.38f+.097f*(i%4));
                    float px=x+Cos(angle)*dist,py=y+Sin(angle)*dist-18*pop+28*t*t;
                    Symbol(px,py,i%2==0?12:13,(16+(i%3)*9)*(1-t),A(i%2==0?Cream:color,fade),angle*Rad2Deg);
                }
            }
        }
        void Wheel(TideHelm helm,int total)
        {
            float t=Clamp01(helm.Age/.19f);
            float bounce=1-Pow(1-t,3)+Sin(t*PI)*.14f;
            float size=247*bounce;
            float x=helm.Center.x,y=helm.Center.y;
            float pull=helm.Pull;
            float opacity=alpha;
            alpha*=SmoothStep(0,1,t*2);
            for(int i=-1;i<=1;i+=2)
                for(int j=-1;j<=1;j+=2) Shadow(x,y,i*354,j*331,.66f);
            Stamp(x,y,size,size,1536,1024,256,256,Color.white,pull*48-32*(1-t));
            for(int i=-1;i<=1;i+=2)
            {
                bool selected=helm.Direction==i;
                float px=x+i*113*bounce;
                float d=selected?76:57;
                Symbol(px,y,10,d,selected?Mint:Color.white,i>0?0:180);
                if(selected) Shine(px+i*29,y-20,28,1);
            }
            Symbol(x+pull*53,y,11,52,Color.white,pull*45);
            bool active=helm.Direction!=0;
            string status=active?"通水  "+helm.Wet+" / "+total+"      漏口  "+helm.Leaks:"预 演 水 路";
            float sy=y-137*bounce;
            Stamp(x,sy,284,102,512,1024,512,256,Color.white,-1);
            Text(x,sy-1,status,20,Ink,body,TextAnchor.MiddleCenter,false);
            float below=y+132*bounce;
            Pennant(x,below,1,221);
            Text(x,below-1,active?(helm.Direction>0?"顺转  90°":"逆转  90°"):"左逆转   右顺转",18,Ink,body,TextAnchor.MiddleCenter,false);
            alpha=opacity;
            Caption(helm.Keyboard?"方向键拨舵    回车确认    Esc 取消":"松手转动    拉回舵心取消",height-61);
        }

        // A two-ink screen-print tab springs out behind the key hint on hover.
        void Pennant(float x,float y,float f,float width)
        {
            float w=width*(.36f+.64f*f);
            Stamp(x+2,y+3,w,67,1536,1792,512,256,A(Ink,f),-4);
            Stamp(x-3,y,w,67,1536,1792,512,256,A(new Color32(245,95,66,255),f),-4);
            Stamp(x,y-1,w-5,57,1536,1792,512,256,A(Gold,f),-2);
        }
    }
}
