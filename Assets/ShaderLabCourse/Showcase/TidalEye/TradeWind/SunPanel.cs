using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    internal sealed partial class SailingPanel
    {
        static readonly Color Saffron=new Color32(255,182,48,255),Vermilion=new Color32(255,87,52,255);
        void Stripe(float x,float y,float length,float thick,float degrees,Color c)
        {
            Matrix4x4 old=GUI.matrix;
            if(degrees!=0)GUIUtility.RotateAroundPivot(degrees,new Vector2(x,y)*scale);
            GUI.color=c;
            GUI.DrawTexture(new Rect((x-length*.5f)*scale,(y-thick*.5f)*scale,length*scale,Max(1,thick*scale)),Texture2D.whiteTexture);
            GUI.color=Color.white;
            if(degrees!=0)GUI.matrix=old;
        }
        void Crest(float x,float y,float radius,Color c)
        {
            for(int i=0;i<12;i++)
            {
                float a=30*i+now*2;
                Stripe(x+radius*Cos(a*Deg2Rad),y+radius*Sin(a*Deg2Rad),i%3==0?radius*.52f:radius*.24f,2,a,c);
            }
            Symbol(x,y,12,radius*1.87f,c,now*4);
        }
        void SunHint(string hint,Color color)
        {
            float mid=width*.5f;
            Shadow(mid,height-73,-460,165,.91f);Shadow(mid,height-73,460,165,.91f);
            Shadow(mid,height-73,-460,-123,.81f);Shadow(mid,height-73,460,-123,.81f);
            Text(mid,height-73,hint,26,color);
        }
        public void DrawSun(SunRun r,int best,TideScore audio,bool portrait)
        {
            if(r.Hidden && !r.Paused)return;
            scale=TideOverlay.Scale;
            if(scale<=0)return;
            if(type==null)Prepare();
            Color prior=GUI.color;GUI.color=Color.white;
            width=Screen.width/scale;height=Screen.height/scale;
            sea=false;wash=Wash[1];alpha=1;now=r.Time;
            float mid=width*.5f,cy=height*.5f;
            bool start=!r.Started;
            if(portrait)
            {
                if(!r.Hidden)SunHint("拖动旋转     滚轮拉近     H  隐藏     C  返回",Cream);
                GUI.color=prior;
                return;
            }
            if(r.Paused || r.Won)
            {
                Stripe(mid,cy,width,height,0,new Color(.035f,.018f,.096f,.55f));
                Shadow(mid,cy,-690,-610,.83f);Shadow(mid,cy,690,-610,.83f);
                Shadow(mid,cy,-690,610,.83f);Shadow(mid,cy,690,610,.83f);
                Crest(mid,cy-204,47,Gold);
                Text(mid,cy-122,r.Paused?"途 中 休 整":"穿 过 日 冕",54,Cream,title);
                Rule(mid,cy-76,398);
                if(r.Paused)
                {
                    Text(mid,cy-35,"F  上下板      徒步时 WASD 移动      鼠标右键环视      E  唤醒风铃花",23,Gold);
                    Text(mid,cy+10,"W  提速      S  减速      A / D  转向      Shift  加速      长按空格滑翔",22,Cream);
                    Text(mid,cy+55,"空中 E 翻转，Q 破风。穿过金燕群可再冲刺，F 落地后下板",22,Cream);
                    Text(mid,cy+140,"K  声音      H  界面      B  海湾      R  重来",20,Gold);
                    Text(mid,cy+207,"P   继续",34,Mint,title);
                }
                else
                {
                    Text(mid,cy-15,(r.Rank==3?"S":r.Rank==2?"A":"B")+"   /   "+r.Score.ToString("N0"),62,Saffron,number);
                    Text(mid,cy+58,"金羽  "+r.Feathers+"     翻转  "+r.Tricks+"     擦身  "+r.CloseCalls+"     共鸣  "+r.Surges+"     燕群  "+r.WindLinks+"     重试  "+r.Drops,24,Cream);
                    Text(mid,cy+112,r.Seconds.ToString("0.0")+"  秒      ·      最高分  "+Max(best,r.Score),22,Gold);
                    Text(mid,cy+202,"R   再跑一次        B   回到海湾",27,Mint,title);
                }
            }
            else
            {
                ShadeCorners();
                Crest(80,77,33,Gold);
                Text(135,48,"V    /    S U N C H A S E R",16,Gold,number,TextAnchor.MiddleLeft);
                Text(132,89,r.OnFoot?"林 间 漫 步":start?"逐 日 裂 谷":r.Z<670?"风 蚀 原":r.Z<1320?"悬 空 林":"日 冕 城",39,Cream,title,TextAnchor.MiddleLeft);
                if(r.OnFoot)
                {
                    Text(52,145,"沙暴与计时暂停     /     金羽  "+r.Feathers,20,Gold,body,TextAnchor.MiddleLeft);
                    Text(width-52,55,"右键拖动  环视      C  近景      F  上板      P  操作",21,Cream,body,TextAnchor.MiddleRight);
                    bool near=r.NearestBloom>=0;
                    string hint=r.Charged?"空格   借风起飞":near?"E   唤醒风铃花":"E   林间回声";
                    if(r.Notice>0 && !r.Charged)hint=r.Caption;
                    Shadow(mid,height,-812,-254,1);Shadow(mid,height,812,-254,1);
                    Text(mid,height-109,hint,31,r.Charged?Mint:near?Gold:Cream,title);
                    Text(mid,height-56,"W A S D   移动       Shift   奔跑       "+(r.Charged?"升空后按 Q 破风":"空格   跳跃"),21,Cream);
                }
                else if(start)
                {
                    Text(width-52,54,"O  望港    G  水母群    J  夜航鲸歌    N  观云    V  下潜    C  近景    B  前四章    P  操作    K  声音",20,Cream,body,TextAnchor.MiddleRight);
                    if(best>0)Text(width-52,95,"个人最佳    "+best.ToString("N0"),21,Gold,body,TextAnchor.MiddleRight);
                    Shadow(mid,height,-890,-236,1);Shadow(mid,height,890,-236,1);
                    Shadow(mid,height,-806,-231,1);Shadow(mid,height,806,-231,1);
                    float y=height-116;
                    float move=5*Sin(now*3);
                    Stripe(mid-126-move,y,92,2,0,Gold);Stripe(mid+126+move,y,92,2,0,Gold);
                    Stripe(mid-80-move,y,10,10,45,Saffron);Stripe(mid+80+move,y,10,10,45,Saffron);
                    Text(mid,y,"W   "+(r.Drops>0?"再出发":"出 发"),33,Cream,title);
                    Text(mid,height-51,"F  下板探索       A / D  转向       长按空格  滑翔       Q  破风       Shift  加速",22,Gold);
                    Text(50,145,r.Drops>0?"已返回路标   /   还剩 "+CeilToInt(SunRun.Finish-r.Z)+" 米":"越过五道断崖，赶在沙暴前抵达日冕城",21,Cream,body,TextAnchor.MiddleLeft);
                }
                else
                {
                    float z=r.Z/SunRun.Finish;
                    Shadow(mid,0,-420,139,.78f);Shadow(mid,0,420,139,.78f);
                    Stripe(mid,51,381,4,0,A(Ink,.69f));Stripe(mid-190+190*z,51,380*z,4,0,Gold);
                    foreach(int lip in SunRun.Lips)
                        Stripe(mid-190+380*lip/SunRun.Finish,51,9,9,45,r.Z>lip?Gold:Cream);
                    Stripe(mid-190+380*z,51,13,13,45,Mint);
                    Text(mid,83,"终点  "+CeilToInt(SunRun.Finish-r.Z)+" m     /     沙暴落后  "+CeilToInt(Max(0,r.Lead))+" m",19,r.Danger>.46f?Saffron:Cream);
                    Text(width-49,59,r.Score.ToString("N0"),48,Cream,number,TextAnchor.MiddleRight);
                    Text(width-51,105,"金羽  "+r.Feathers+"     连击  ×"+r.Combo,22,Gold,body,TextAnchor.MiddleRight);
                    Text(51,height-111,RoundToInt(3.6f*r.Speed).ToString(),61,Cream,number,TextAnchor.MiddleLeft);
                    Text(177,height-97,"km/h",22,Gold,number,TextAnchor.MiddleLeft);
                    for(int i=0;i<12;i++)
                        Stripe(59+17*i,height-57,21,12,-68,i+.4f<r.Energy*12?r.Boost>.4f?Mint:Saffron:A(Cream,.28f));
                    Text(width-44,height-54,(r.LandingRequested?"F  取消预约":r.Air?"F  预约下板":"F  下板")+"    /    P  操作    /    H  隐藏",19,Cream,body,TextAnchor.MiddleRight);
                    if(r.Retry>0)SunHint(r.Caption,Cream);
                    else if(r.LandingRequested)SunHint("着陆后下板    ·    再按 F 取消",Gold);
                    else if(!r.Air && r.NextLip<68)SunHint(r.NextLip<.7f*r.Speed?"现在起跳  ·  按住空格":"前方断崖    "+CeilToInt(r.NextLip)+" m",r.NextLip<.7f*r.Speed?Mint:Gold);
                    else if(r.Air && r.Alt>2 && r.Roll==0)
                        SunHint((r.GaleReady?"Q  破风     ":"")+"E  翻转     "+(r.NextBird<82?"燕群  "+CeilToInt(r.NextBird)+" m":"长按空格  展翼"),r.GaleReady?Mint:Gold);
                    else if(Abs(r.Lane)>10)SunHint("路肩减速，回到中间",Gold);
                    else if(r.Danger>.63f)SunHint("风暴逼近    Shift  冲刺",Saffron);
                    else if(r.Flight>.1f)
                    {
                        SunHint("跟住日隼的青色风道     "+FloorToInt(r.Draft)+" / 36 m",Mint);
                        Stripe(mid,height-39,242,3,0,A(Ink,.8f));
                        Stripe(mid-121+121*r.Draft/36,height-39,242*r.Draft/36,4,0,Mint);
                    }
                    else if(r.Z<82)SunHint("收集金羽，按 Shift 冲刺",Gold);
                    else if(r.Z<126)SunHint("避开红岩，擦身可补能",Gold);
                    else if(r.Z<185)SunHint("冲向青色风柱，借风升空",Mint);
                    if(r.Notice>0 && r.Retry<=0)Text(mid,172-25*(1-r.Notice),r.Caption,28,r.Impact>0?Saffron:Cream,title);
                }
            }
            if(audio.Notice>0)Text(mid,129,audio.Muted?"声音已关闭":"声音已开启",21,Mint);
            GUI.color=prior;
        }
    }
}
