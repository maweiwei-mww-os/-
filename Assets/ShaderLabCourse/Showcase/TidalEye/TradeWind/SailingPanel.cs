using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // A single original atlas contains all the enamelwork. Artwork coordinates use a top-left origin.
    internal sealed partial class SailingPanel : System.IDisposable
    {
        static readonly Color Cream=new Color32(255,248,217,255);
        static readonly Color Gold=new Color32(255,213,138,255);
        static readonly Color Mint=new Color32(122,255,230,255);
        static readonly Color Ink=new Color32(9,20,44,255);
        static readonly Color Shade=new Color32(4,12,31,208);
        static readonly Color[] Wash={new Color32(7,33,52,255),new Color32(37,19,52,255),new Color32(15,13,51,255)};
        static readonly string[] Roman={"I","II","III"};
        static readonly string[] ChapterName={"日 轮 悬 庭","暮 金 水 苑","星 轨 天 穹"};
        GUIStyle type;
        Font body,title,number;
        Texture2D art;
        float scale,width,height,now,alpha;
        Color wash;
        bool sea,muted;
        Vector2 mouse;
        readonly float[] hover=new float[(int)TideAction.Count];
        readonly GUIContent content=new GUIContent();

        void Prepare()
        {
            Font Face(params string[] names)
            {
                var font=Font.CreateDynamicFontFromOSFont(names,32);
                if(font) font.hideFlags=HideFlags.HideAndDontSave;
                return font;
            }
            body=Face("Microsoft YaHei UI","Microsoft YaHei","PingFang SC","Noto Sans CJK SC","Arial");
            title=Face("STZhongsong","华文中宋","STKaiti","KaiTi","Songti SC","SimSun","Microsoft YaHei");
            number=Face("Georgia","Baskerville Old Face","Times New Roman","Arial");
            type=new GUIStyle{wordWrap=false,clipping=TextClipping.Overflow};
            art=Resources.Load<Texture2D>("WindAtlas");
        }
        static Color A(Color c,float t) {c.a*=t;return c;}
        void Text(float x,float y,string text,int size,Color color,Font font=null,
                  TextAnchor anchor=TextAnchor.MiddleCenter,bool shadow=true)
        {
            type.font=font?font:body;
            type.fontSize=Max(10,RoundToInt(scale*size));
            type.alignment=anchor;
            content.text=text;
            float offset=anchor==TextAnchor.MiddleLeft?0:anchor==TextAnchor.MiddleRight?500:250;
            var pos=new Rect(Round((x-offset)*scale),Round((y-45)*scale),Round(500*scale),Round(90*scale));
            if(shadow)
            {
                pos.y+=2;
                type.normal.textColor=A(Shade,alpha*color.a);
                GUI.Label(pos,content,type);
                pos.y-=2;
            }
            type.normal.textColor=A(color,alpha);
            GUI.Label(pos,content,type);
        }
        void Stamp(float x,float y,float w,float h,int u,int v,int sw,int sh,Color tint,float angle=0)
        {
            if(!art) return;
            var original=GUI.matrix;
            if(angle!=0) GUIUtility.RotateAroundPivot(angle,new Vector2(x,y)*scale);
            GUI.color=A(tint,alpha);
            GUI.DrawTextureWithTexCoords(new Rect((x-w*.5f)*scale,(y-h*.5f)*scale,w*scale,h*scale),art,
                new Rect(u/2048f,1-(v+sh)/2048f,sw/2048f,sh/2048f));
            GUI.color=Color.white;
            if(angle!=0) GUI.matrix=original;
        }
        // One soft quadrant with mirrored UVs never adds a visible edge to the frame.
        void Shadow(float x,float y,float w,float h,float opacity)
        {
            int u=w<0?1524:780,v=h<0?2036:1292;
            Stamp(x+w/2,y+h/2,Abs(w),Abs(h),u,v,w<0?-744:744,h<0?-744:744,A(wash,opacity));
        }
        void ShadeCorners()
        {
            Shadow(0,0,750,353,1);
            Shadow(0,0,686,355,.94f);
            Shadow(0,height,675,-265,.95f);
            if(sea) Shadow(0,height,560,-224,.78f);
            Shadow(width,height,-670,-281,1);
            Shadow(width,height,-548,-206,.65f);
            if(!sea) Shadow(width,0,-485,256,.82f);
        }
        void Symbol(float x,float y,int id,float size,Color color,float angle=0)
            => Stamp(x,y,size,size,256*(id%8),512+id/8*256,256,256,color,angle);
        void Shine(float x,float y,float size,float phase)
        {
            float a=.5f+.5f*Cos(phase+now*2.43f);
            Symbol(x,y,12,size*(.55f+.45f*a),A(Cream,.36f+.64f*a),phase+now*16);
        }
        void Rule(float x,float y,float w)
            => Stamp(x,y,w,w*.5f,1024,1024,512,256,Color.white);
        void Portrait(float x,float y,float size,int id,bool glint=true)
        {
            Stamp(x,y,size*1.35f,size*1.35f,0,1280,768,768,A(Gold,.92f),now*3);
            Stamp(x,y,size,size,id*512,0,512,512,Color.white);
            if(!glint) return;
            Shine(x+size*.305f,y-size*.35f,size*.22f,.5f);
            Shine(x-size*.33f,y+size*.29f,size*.13f,4.2f);
        }
        void ChapterMark(int icon,int chapter,string caption,bool preview)
        {
            Portrait(94,94,125,icon);
            string kicker=sea?"T R A D E    W I N D":"C H A P T E R     "+Roman[chapter];
            Text(184,45,kicker,16,Gold,number,TextAnchor.MiddleLeft);
            if(preview) Text(365,45,"练习",16,Mint,body,TextAnchor.MiddleLeft);
            Text(181,88,caption,42,Cream,title,TextAnchor.MiddleLeft);
        }
        float Hover(TideAction id,Rect rect)
        {
            int i=(int)id;
            hover[i]=MoveTowards(hover[i],rect.Contains(mouse)?1:0,Time.unscaledDeltaTime*7);
            return SmoothStep(0,1,hover[i]);
        }
        void Token(TideAction action,int symbol,string label,string key,bool accent=false,float angle=0)
        {
            Rect rect=TideOverlay.Area(action,width,height,sea);
            float f=Hover(action,rect);
            float x=rect.center.x,y=rect.center.y-9-6*f;
            float size=Min(rect.width,rect.height)*(accent?.96f:.88f)*(1+.125f*f);
            if(accent || f>0)
            {
                float r=size*1.36f;
                Stamp(x,y,r,r,0,1280,768,768,A(Gold,Max(f,accent?.82f:0)),now*9);
                Shine(x+size*.32f,y-size*.29f,24,1.5f);
            }
            float press=Spring(action);
            float spin=angle+9*f+17*press;
            if(f>.02f) Symbol(x+4*f,y+4*f,symbol,size,A(new Color32(249,80,64,255),f),spin);
            Stamp(x,y+4*press,size*(1+.09f*press),size*(1-.26f*press),
                256*(symbol%8),512+256*(symbol/8),256,256,Color.white,spin);
            if(f>.01f) Pennant(x,rect.yMax-5,f,label.Length>2?114:90);
            if(f>.48f) Text(x,rect.yMax-6,label+" "+key,17,Ink,body,TextAnchor.MiddleCenter,false);
            else Text(x,rect.yMax-5,label,18,accent?Gold:Cream);
        }
        void MedalButton(TideAction action,string label,bool primary)
        {
            Rect r=TideOverlay.Area(action,width,height,sea);
            float f=Hover(action,r);
            float impulse=Spring(action);
            float x=r.center.x,y=r.center.y-3*f+5*impulse, w=r.width*(1+f*.04f-.075f*impulse);
            bool light=primary || f>.32f;
            if(f>.001f) Stamp(x,y,w*1.33f,147,1536,1792,512,256,A(new Color32(233,72,46,255),f),-5*f);
            Stamp(x,y,w,r.height*(1.63f-.29f*impulse),light?512:0,1024,512,256,Color.white);
            Text(x,y-1,label,primary?25:22,light?Ink:Cream,title,TextAnchor.MiddleCenter,!light);
            if(primary) Shine(x-w*.35f,y-r.height*.37f,25,1);
        }
        void Sound() => Token(TideAction.Sound,muted?5:4,muted?"静音":"声音","K");
        void Caption(string message,float y,bool urgent=false)
        {
            float c=width*.5f;
            float edge=y>height*.5f?height:0;
            float h=edge==0?252:-252;
            Shadow(c,edge,-591,h,1);
            Shadow(c,edge,591,h,1);
            Text(c,y,message,22,urgent?Gold:Cream);
            Rule(c,y+(edge==0?31:-31),226);
        }
        public void TourAudioNotice(string message)
        {
            scale=TideOverlay.Scale;
            if(scale<=0)return;
            if(type==null)Prepare();
            alpha=1;
            Text(Screen.width/(2*scale),60,message,22,Cream);
        }
        public void TourHint(bool clouds=false,bool song=false,bool held=false)
        {
            scale=TideOverlay.Scale;
            if(scale<=0)return;
            if(type==null)Prepare();
            width=Screen.width/scale;
            height=Screen.height/scale;
            alpha=1;
            wash=Wash[0];
            var previous=GUI.color;
            if(song)
            {
                float mid=width*.5f;
                Shadow(mid,height,-764,-156,.94f);Shadow(mid,height,764,-156,.94f);
                Text(mid,height-61,held?"夜 航 鲸 歌    /    时 间 静 止":"夜 航 鲸 歌",23,Gold,title);
                Text(mid,height-28,held?"空格  继续      C  换镜      拖动  环视      WASD  飞行      Q E  升降      H  隐藏      J  返回":
                    "点海面  唤潮      C  换镜      WASD  飞行      空格  定格      R  重播      H  隐藏      J  返回",19,Cream);
            }
            else Caption(clouds?"C  换高度    拖动  环视    WASD  飞行    Q E  升降    T  昼夜    Y  天气    空格  定格    H  隐藏    N  返回":
                "自动运镜     ·     拖动鼠标自由取景     ·     F9  返回帆船",height-56);
            GUI.color=previous;
        }
        public void Draw(Voyage v,bool paused,bool chart,bool hidden,TideJourney game,TideScore score)
        {
            if((hidden && !paused) || game.Curtain>.12f || game.Phase==TidePhase.Curtain) return;
            scale=TideOverlay.Scale;
            if(scale<=0) return;
            if(type==null) Prepare();
            mouse=TideOverlay.Pointer(scale);
            width=Screen.width/scale;
            height=Screen.height/scale;
            now=Time.unscaledTime;
            alpha=1-game.Curtain/.12f;
            sea=!game.Active;
            wash=Wash[sea?0:game.Chapter];
            muted=score!=null && score.Muted;
            Color previous=GUI.color;
            GUI.color=Color.white;
            if(!sea) DrawTides(game);
            else if(chart) DrawChart(v,game);
            else if(paused)
            {
                float y=height*.5f;
                Shadow(width*.5f,0,-800,height*2,.84f);
                Shadow(width*.5f,0,800,height*2,.84f);
                Portrait(width*.5f,y-99,116,0);
                Text(width*.5f,y,game.Trail.Active?"休 整":"暂 泊",40,Cream,title);
                MedalButton(TideAction.Resume,"继 续   P",true);
            }
            else DrawSea(v,game);
            if(score!=null && score.Notice>0)
                Caption(score.Message,67,true);
            ShowInk();
            GUI.color=previous;
        }

        public void Dispose()
        {
            DisposeScope();
            foreach(var f in new[]{body,title,number})
            {
                if(!f) continue;
                if(Application.isPlaying) Object.Destroy(f); else Object.DestroyImmediate(f);
            }
        }
    }
}
