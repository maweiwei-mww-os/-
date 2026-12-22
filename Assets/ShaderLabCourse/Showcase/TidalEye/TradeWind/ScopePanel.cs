using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    internal sealed partial class SailingPanel
    {
        const int ScopeSize=192;
        static readonly Color32 ScopeHidden=new Color32(255,126,87,255);
        static readonly Color32 ScopeOutside=new Color32(137,169,202,255);
        static readonly Color32 ScopeSea=new Color32(11,34,52,255);
        Texture2D scopeChart;
        Color32[] coastPixels,scopePixels;

        void DisposeScope()
        {
            if(!scopeChart)return;
            if(Application.isPlaying)Object.Destroy(scopeChart);else Object.DestroyImmediate(scopeChart);
            scopeChart=null;coastPixels=scopePixels=null;
        }

        // Chart coordinates point north, as do rows in the pixel buffer.
        void DrawScopeChart(CoastVisibility v,bool frozen)
        {
            const int n=ScopeSize;
            const float middle=(n-1)*.5f;
            float unit=middle/(Voyage.Limit+86);
            void Dot(Color32[] data,float x,float y,float r,Color32 c)
            {
                int left=Max(0,CeilToInt(x-r)),right=Min(n-1,FloorToInt(x+r));
                int low=Max(0,CeilToInt(y-r)),high=Min(n-1,FloorToInt(y+r));
                for(int j=low;j<=high;j++)
                for(int i=left;i<=right;i++)
                    if((i-x)*(i-x)+(j-y)*(j-y)<=r*r)data[j*n+i]=c;
            }
            if(!scopeChart)
            {
                scopeChart=new Texture2D(n,n,TextureFormat.RGBA32,false){
                    name="Trade Wind / visibility chart",hideFlags=HideFlags.HideAndDontSave,
                    wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                coastPixels=new Color32[n*n];scopePixels=new Color32[n*n];
                var grid=new Color32(20,49,67,255);
                var line=new Color32(44,76,93,255);
                float rim=Voyage.Limit*unit;
                for(int j=0;j<n;j++)
                for(int i=0;i<n;i++)
                {
                    float x=i-middle,y=j-middle;
                    bool ring=Abs(Sqrt(x*x+y*y)-rim)<.56f;
                    coastPixels[j*n+i]=ring?line:(i%24==0 || j%24==0)?grid:ScopeSea;
                }
                foreach(var rock in Archipelago.Reefs)
                    Dot(coastPixels,middle+rock.x*unit,middle+rock.y*unit,Max(2,rock.z*unit),line);
            }
            // A horizontal bearing guide only. Dot states come from the actual 3D tests.
            Vector2 Point(Vector3 p)=>new Vector2(middle+p.x*unit,middle+p.z*unit);
            Vector2 origin=Point(v.TestEye);
            var f=new Vector2(v.TestForward.x,v.TestForward.z).normalized;
            float sa=Sin(v.HalfAngle),ca=Cos(v.HalfAngle);
            Color32 guide=frozen?Gold:Mint;
            Color32 fan=Color.Lerp(ScopeSea,guide,.21f);
            for(int j=0,k=0;j<n;j++)
            for(int i=0;i<n;i++,k++)
            {
                float x=i-origin.x,y=j-origin.y;
                float z=x*f.x+y*f.y;
                float edge=z*sa-Abs(x*f.y-y*f.x)*ca;
                var coast=coastPixels[k];
                bool inside=z>0 && z<710*unit;
                if(inside && Abs(edge)<.64f)coast=guide;
                else if(inside && edge>0)
                    coast=new Color32((byte)(coast.r+fan.r-ScopeSea.r),(byte)(coast.g+fan.g-ScopeSea.g),
                        (byte)(coast.b+fan.b-ScopeSea.b),255);
                scopePixels[k]=coast;
            }
            // An occluded batch must stay visible on the chart even if another
            // batch at the same longitude and latitude was submitted.
            for(int layer=0;layer<3;layer++)
            {
                int state=layer==0?1:layer==1?0:2;
                Color32 color=state==1?ScopeOutside:state==0?(Color32)Mint:ScopeHidden;
                for(int i=0;i<v.Count;i++)
                {
                    if(v.States[i]!=state)continue;
                    var p=Point(v.Centers[i]);
                    Dot(scopePixels,p.x,p.y,1.35f+.54f*layer,color);
                }
            }
            if(frozen)Dot(scopePixels,origin.x,origin.y,3.7f,Gold);
            var eye=Point(v.Eye);
            Dot(scopePixels,eye.x,eye.y,3.9f,Ink);
            Dot(scopePixels,eye.x,eye.y,2.7f,Color.white);
            scopeChart.SetPixels32(scopePixels);
            scopeChart.Apply(false,false);
        }

        void DetailPanel(CoastVisibility v,float range)
        {
            const TextAnchor left=TextAnchor.MiddleLeft,right=TextAnchor.MiddleRight;
            Color back=new Color32(6,23,39,231);
            var accent=v.FullDetail?Gold:Mint;
            Stripe(191,200,334,350,0,back);
            Stripe(191,26,334,2,0,accent);
            Text(42,54,"主港钟楼",22,Cream,title,left,false);
            Text(340,54,RoundToInt(range)+" 米",20,Cream,body,right,false);
            string level=v.HarborLevel==0?"近景":v.HarborLevel==1?"中景":"远景";
            Text(42,88,v.FullDetail?"固定最高细节":"自动切换细节",16,accent,body,left,false);
            Text(340,88,level+"   LOD "+v.HarborLevel,17,accent,body,right,false);
            Stripe(191,112,296,1,0,new Color32(79,105,125,255));
            void Row(float y,string caption,int faces,Color tint)
            {
                Text(42,y,caption,17,tint,body,left,false);
                Text(340,y,faces.ToString("N0"),20,Cream,number,right,false);
            }
            Text(42,138,"港镇  当前 / 最高",15,Cream,body,left,false);
            Text(340,138,v.HarborSubmitted.ToString("N0")+" / "+v.HarborOriginal.ToString("N0"),18,accent,number,right,false);
            Stripe(191,164,296,1,0,new Color32(79,105,125,255));
            Text(42,187,"全景统计",15,ScopeOutside,body,left,false);
            Text(340,187,"三角形数",15,ScopeOutside,body,right,false);
            Row(219,"视锥外跳过",v.OutsideFull,ScopeOutside);
            Row(251,"被实体挡住",v.HiddenFull,ScopeHidden);
            Row(283,"远近分级省下",v.DetailSaved,accent);
            Stripe(191,309,296,1,0,new Color32(79,105,125,255));
            Row(338,"实际提交",v.MainSubmitted,Cream);
            string toggle=v.FullDetail?"F4  恢复自动":"F4  对照最高细节";
            if(width>=714)
            {
                Stripe(width/2,height-41,687,44,0,back);
                Text(width/2,height-41,"L  换距离       滚轮  推拉镜头       "+toggle+"       Esc  回船",18,Cream,body,TextAnchor.MiddleCenter,false);
            }
            else
            {
                Stripe(width/2,height-46,340,62,0,back);
                Text(width/2,height-58,"L  换距离     滚轮  推拉镜头",17,Cream);
                Text(width/2,height-33,toggle+"     Esc  回船",17,Cream);
            }
        }

        public void Scope(CoastVisibility views,bool free,bool frozen,float range=0)
        {
            scale=TideOverlay.Scale;
            if(scale<=0)return;
            if(type==null)Prepare();
            scale=Min(Min(Screen.height/510f,Screen.width/400f),Max(.72f,scale));
            width=Screen.width/scale;height=Screen.height/scale;
            alpha=1;
            Color previous=GUI.color;
            if(range>0)
            {
                DetailPanel(views,range);
                GUI.color=previous;
                return;
            }
            Color bg=new Color32(5,20,37,233);
            Color accent=views.Reference?(Color)ScopeHidden:frozen?Gold:Mint;
            const TextAnchor left=TextAnchor.MiddleLeft,right=TextAnchor.MiddleRight;
            // These markers show the projected centres of actually rejected
            // groups through the wall. They are not a guess based on depth.
            if(!frozen && !views.Reference)
            {
                for(int i=0;i<views.Count;i++)
                {
                    if(views.States[i]!=2)continue;
                    var p=views.Centers[i];
                    Vector4 q=views.Observer*new Vector4(p.x,p.y,p.z,1);
                    if(q.w<=0 || Abs(q.x)>q.w || Abs(q.y)>q.w)continue;
                    float x=(1+q.x/q.w)*width*.5f,y=(1-q.y/q.w)*height*.5f;
                    Stripe(x,y,11,11,45,Ink);
                    Stripe(x,y,8,8,45,ScopeHidden);
                    Stripe(x,y,2,2,45,Color.white);
                }
            }
            Stripe(191,216,334,382,0,bg);
            Stripe(191,26,334,2,0,accent);
            Text(42,52,"主相机视野",21,Cream,title,left,false);
            Text(340,52,views.Reference?"全量绘制":frozen?"锁定视锥":"实时剔除",17,accent,body,right,false);
            DrawScopeChart(views,frozen);
            GUI.DrawTexture(new Rect(41*scale,80*scale,175*scale,175*scale),scopeChart);
            Text(53,92,"N",14,Gold,number,TextAnchor.MiddleCenter,false);
            void Key(float y,string label,int groups,Color color)
            {
                Stripe(235,y,7,7,0,color);
                Text(248,y,label,15,color,body,left,false);
                Text(339,y+23,groups+" 组",17,Cream,body,right,false);
            }
            Key(92,views.Reference?"预计可见":"已提交",Max(0,views.Count-views.Outside-views.Hidden),Mint);
            Key(149,"视野外",views.Outside,ScopeOutside);
            Key(206,"被遮挡",views.Hidden,ScopeHidden);
            Text(41,273,views.Reference?"色点为开启剔除时的预测结果":frozen?"白点为相机位置，金线为锁定范围":"橙色菱形标出被挡住的分组中心",15,ScopeOutside,body,left,false);
            float ratio=Clamp01(views.MainSubmitted/(float)Max(1,views.MainTotal));
            Stripe(191,292,298,4,0,new Color32(49,76,99,255));
            if(ratio>0)Stripe(42+149*ratio,292,298*ratio,4,0,accent);
            Text(42,315,"提交三角形 / 统计总数",15,Cream,body,left,false);
            Text(340,315,"减少 "+(100*(1-ratio)).ToString("0.0")+"%",16,accent,body,right,false);
            Text(42,346,views.MainSubmitted.ToString("N0")+"  /  "+views.MainTotal.ToString("N0"),23,Cream,number,left,false);
            Text(42,381,views.Reference?"恢复绘制被遮挡三角形":"其中遮挡剔除三角形",15,ScopeHidden,body,left,false);
            Text(340,381,views.HiddenTriangles.ToString("N0"),19,Cream,number,right,false);

            float mid=width*.5f;
            string lockHint=frozen?"F3  回到原视角":"F3  锁定看侧面";
            string modeHint=views.Reference?"F4  恢复剔除":"F4  全量对比";
            bool narrow=width<708;
            int rows=(narrow?2:1)+(free?1:0);
            float y0=height-38-(rows-1)*25;
            Stripe(mid,y0+(rows-1)*12.5f,narrow?350:676,rows*25+16,0,bg);
            void Hint(string s,Color color)
            {
                Text(mid,y0,s,17,color,body,TextAnchor.MiddleCenter,false);
                y0+=25;
            }
            string a="F2  隐藏面板     "+lockHint,b=modeHint+"     F5  切换样例     L  远近";
            if(narrow){Hint(a,Cream);Hint(b,Cream);}else Hint(a+"      "+b,Cream);
            if(free)Hint(frozen?"锁定中，画面缺口代表原视角未提交的区域     F4  对比     Esc  退出":
                "WASD  移动     Q E  升降     拖动环视     Esc  回船",Mint);
            GUI.color=previous;
        }
    }
}
