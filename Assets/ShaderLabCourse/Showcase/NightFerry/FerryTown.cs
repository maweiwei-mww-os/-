using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace NightFerry
{
    // One bay is expressed in a local carpenter's frame. The negative Z side is
    // always the side looking out on the street, even for the riverside shops.
    internal static class FerryTown
    {
        public static void Build(InkMesh m)
        {
            var town = new Carpenter(m);
            town.Portal();
            town.Inn(true);
            town.Inn(false);
            town.Alley();
            town.Pagoda();
        }

        sealed class Carpenter
        {
            readonly InkMesh m;
            V o;
            Quaternion q;
            const int Ink=0x192331, Timber=0x663B31, Wood=0x452D2B, Dark=0x2A2226;
            const int Red=0x99392B, Brick=0x77372B, Gold=0xC08C4C, Brass=0x996E41;
            const int Tile=0x354854, Glaze=0x607786, Wall=0xB0A595, Moss=0x52636A;

            public Carpenter(InkMesh mesh){m=mesh;}
            void Frame(V root, float yaw=0){o=root; q=Quaternion.Euler(0,yaw,0);}
            V P(float x,float y,float z)=>o+q*new V(x,y,z);
            void B(float x,float y,float z,float w,float h,float d,int c,float g=0)
                =>m.Box(P(x,y,z),new V(w,h,d),q,c,g);
            void T(V a,V b,float r,int c,int n=6,float g=0)
                =>m.Tube(a,b,r,r,n,c,g);
            void Rect(float x,float y,float z,float w,float h,int c,float g=0)
            {
                float a=x-w*.5f,b=x+w*.5f,k=y-h*.5f,l=y+h*.5f;
                m.Quad(P(a,k,z),P(a,l,z),P(b,l,z),P(b,k,z),c,g);
            }
            void Stroke(V a,V b,float width,int c,float g=0)
            {
                V s=V.Cross(q*V.forward,b-a).normalized*(width*.5f);
                m.Quad(a-s,a+s,b+s,b-s,c,g);
            }
            void Cable(V a,V b,float sag,int n,int count)
            {
                V At(float u)=>V.Lerp(a,b,u)-V.up*(4*sag*u*(1-u));
                V last=a;
                for(int j=1;j<=n;j++){
                    V current=At((float)j/n);
                    T(last,current,.014f,Dark,4); last=current;
                }
                for(int j=0;j<count;j++){
                    float u=(j+1f+.24f*Sin(j*3.81f))/(count+1);
                    Lantern(At(u),.126f+.026f*Cos(j*5),false,false);
                }
            }

            // Curved tiled hips sweep upwards along the four arrises. Detail
            // falls off with distance. Each rib is actual silhouette geometry.
            void Roof(float y,float rx,float rz,float ridge,float height,float lift,int quality)
            {
                int rows=quality==3?6:quality==2?4:quality==1?3:2;
                V Point(int face,float u,float s)
                {
                    float d=1-s;
                    float a=rx*d+ridge*s, b=rz*d;
                    float xv=face==0?u*a:face==1?a:face==2?-u*a:-a;
                    float zv=face==0?-b:face==1?u*b:face==2?b:-u*b;
                    float v=u*u;
                    float curve=lift*v*v*d*d;
                    return P(xv,y+height*s*(.35f+.65f*s)+curve,zv);
                }
                float band=Min(.192f,.083f+rx*.027f);
                for(int f=0;f<4;f++){
                    bool longitudinal=(f%2==0);
                    bool tiled=quality==3 || (quality==2 && f<2);
                    int n=tiled?Clamp(CeilToInt((longitudinal?rx:rz)*9.7f),8,42):quality>0?10:4;
                    if(!longitudinal && ridge<.01f) n=quality>1?12:6;
                    float delta=2f/n;
                    for(int i=0;i<n;i++){
                        float a=-1+i*delta,b=a+delta;
                        V ev=Point(f,a,0), ew=Point(f,b,0);
                        V down=V.down*band;
                        m.Quad(ev,ew,ew+down,ev+down,Ink);
                        if(quality>0){
                            V outset=q*(f==0?V.back:f==1?V.right:f==2?V.forward:V.left)*.009f;
                            m.Quad(ev+outset,ew+outset,ew+outset+.27f*down,ev+outset+.27f*down,Glaze);
                            if(quality>=2)
                                m.Quad(ev+outset+.74f*down,ew+outset+.74f*down,ew+outset+.89f*down,ev+outset+.89f*down,Brass);
                        }
                        if(tiled){
                            // End caps seat along the upturned edge of the eaves.
                            V mid=(ev+ew)*.5f+down*.73f;
                            V outDir=q*(f==0?V.back:f==1?V.right:f==2?V.forward:V.left);
                            V tang=(ew-ev).normalized;
                            float radius=Min(.081f,(ew-ev).magnitude*.47f);
                            V center=mid+outDir*.043f;
                            for(int k=0;k<10;k++){
                                V Ray(int index){
                                    float angle=index*PI*.2f;
                                    return (Cos(angle)*tang+Sin(angle)*V.up)*radius;
                                }
                                V u=Ray(k),v=Ray(k+1);
                                m.Quad(mid+u,center+u,center+v,mid+v,Tile);
                                m.Quad(center+u,center+v,center+v*.72f,center+u*.72f,k<5?Glaze:Tile);
                                m.Tri(center,center+u*.72f,center+v*.72f,Ink);
                            }
                        }
                        for(int j=0;j<rows;j++){
                            float s=(float)j/rows, t=(j+1f)/rows;
                            V left=Point(f,a,s),right=Point(f,b,s), upper=Point(f,a,t), end=Point(f,b,t);
                            int tile=(i*17+j*31)%13;
                            int tone=tile<3?0x3E525D:tile<7?Tile:tile==10?0x435865:0x304350;
                            if(j==rows-1&&(!longitudinal||ridge<=0))m.Tri(left,upper,right,tone);
                            else m.Quad(left,upper,end,right,tone);
                            if(tiled){
                                V peak=left+V.up*(.045f*(1-.5f*s)),far=upper+V.up*(.045f*(1-.5f*t));
                                m.Quad(left,upper,far,peak,Ink);
                                m.Quad(peak,far,V.Lerp(upper,end,.31f),V.Lerp(left,right,.31f),tile<5?0x506671:0x435969);
                            }
                        }
                    }
                    var corner=Point(f,-1,0);
                    if(quality>0){
                        V last=corner;
                        for(int j=1;j<=rows;j++){
                            V next=Point(f,-1,(float)j/rows);
                            if(quality>=2)T(last,next,.079f,Glaze,5);
                            else{
                                V d=V.up*.075f;
                                m.Quad(last,last+d,next+d,next,Glaze);
                            }
                            last=next;
                        }
                        // Hooked swallow-tail cap and a brass bell.
                        V outDir=(corner-P(0,y+lift,0)).normalized;
                        V tip=corner+outDir*.21f+V.up*.24f;
                        m.Tube(corner-outDir*.03f,tip,.11f,.026f,5,Glaze);
                        if(quality>=2){
                            T(corner+downY(.15f),corner+downY(.45f),.011f,Brass,4);
                            m.Tube(corner+downY(.34f),corner+downY(.48f),.033f,.078f,6,Gold);
                            T(corner+downY(.48f),corner+downY(.57f),.014f,Red,4);
                        }
                    }
                }
                V downY(float distance)=>V.down*distance;
                B(0,y-band-.03f,0,rx*1.82f,.12f,rz*1.82f,Dark);
                if(ridge>.04f){
                    float crest=y+height;
                    B(0,crest+.02f,0,ridge*2+.18f,.18f,.19f,Ink);
                    B(0,crest+.12f,0,ridge*2+.26f,.061f,.23f,Glaze);
                    if(quality>0)for(int side=-1;side<=1;side+=2){
                        V a=P(side*(ridge-.07f),crest+.05f,0),b=P(side*(ridge+.13f),crest+.22f,0);
                        V c=P(side*(ridge+.19f),crest+.44f,0);
                        m.Tube(a,b,.136f,.10f,6,Tile);
                        m.Tube(b,c,.103f,.04f,6,Glaze);
                        if(quality>=2){
                            m.Ball(c,new V(.042f,.07f,.05f),6,3,Gold);
                            m.Tube(b,b+V.up*.15f-q*V.right*side*.17f,.083f,.028f,5,Brass);
                        }
                    }
                }
            }

            void Lantern(V hook,float r,bool hot,bool close=true)
            {
                int n=close?12:8;
                V p=hook-V.up*(2.08f*r);
                T(hook,p+V.up*r,.014f,Dark,4);
                // Smoked crimson top, glowing rice paper and a ribbed bottom.
                int rings=close?6:4;
                V paperAxis=new V(-p.x,0,-6.8f-p.z).normalized;
                for(int i=0;i<rings;i++){
                    float s=-1f+2f*i/rings, t=-1f+2f*(i+1)/rings;
                    float Radius(float k)=>r*Sqrt(1-.8f*k*k);
                    V a=p+V.up*(s*1.18f*r),b=p+V.up*(t*1.18f*r);
                    float k0=Abs(s+t)*.5f;
                    // Backlight is strongest through the centre of the paper.
                    // The thin longitudinal ribs have no end caps inside the lantern.
                    for(int j=0;j<n;j++){
                        float u=j*2*PI/n,v=(j+1)*2*PI/n;
                        V ua=new V(Cos(u),0,Sin(u)),ub=new V(Cos(v),0,Sin(v));
                        float edgelight=Abs(V.Dot((ua+ub)*.5f,paperAxis));
                        int paper=k0>.62f?0xC01C14:k0>.28f?0xFF3418:0xFF752C;
                        float light=(k0>.62f?.81f:k0>.28f?1.25f:1.66f)*(.66f+.34f*edgelight)*(hot?.89f:.69f);
                        V aa=a+ua*Radius(s),ab=a+ub*Radius(s);
                        V ba=b+ua*Radius(t),bb=b+ub*Radius(t);
                        if(close){
                            V endA=V.Lerp(aa,ab,.052f),endB=V.Lerp(ba,bb,.052f);
                            m.Quad(aa,ba,endB,endA,0xC94A21,.66f);
                            aa=endA;ba=endB;
                        }
                        m.Quad(aa,ba,bb,ab,paper,light);
                    }
                    if(close && i>0)T(a-V.up*.005f,a+V.up*.005f,Radius(s)*1.012f,0xB34C22,n,.41f);
                }
                for(int side=-1;side<=1;side+=2){
                    V cap=p+V.up*(side*1.19f*r);
                    T(cap-V.up*(r*.126f),cap+V.up*(r*.126f),.49f*r,Wood,n);
                    if(close)T(cap-V.up*.011f,cap+V.up*.011f,.52f*r,Gold,n,.41f);
                }
                V tassel=p-V.up*(1.34f*r);
                if(close)m.Ball(tassel-V.up*.043f,V.one*.056f,6,3,Gold,.52f);
                if(close){
                    for(int i=0;i<7;i++){
                        V top=tassel+new V((i-3)*.008f,-.053f,0);
                        V end=tassel+new V((i-3)*.019f+.049f,-r*(1.08f+.035f*Cos(i*4)),.035f);
                        m.Face(top-V.right*.005f,top+V.right*.005f,end+V.right*.011f,end-V.right*.011f,
                            i%3==0?0xD14323:0xA92419,.21f,0,0,.39f,.39f);
                    }
                }else m.Tube(tassel,tassel+new V(.045f,-1.05f*r,.032f),.031f,.051f,5,Red,.14f,.22f);
                if(hot)m.Light(p,2.1f+r*4,0xFF8637,1.06f);
            }

            void Bracket(float x,float y,float z,float sign=1)
            {
                B(x,y,z,.35f,.14f,.31f,Brick);
                B(x,y+.13f,z-.07f*sign,.46f,.13f,.59f,0x28504D);
                B(x,y+.22f,z-.16f*sign,.88f,.09f,.18f,Gold);
                B(x,y+.32f,z-.21f*sign,1.05f,.14f,.26f,Red);
                for(int i=-1;i<=1;i+=2){
                    B(x+i*.38f,y+.24f,z-.26f*sign,.16f,.158f,.62f,Wood);
                    B(x+i*.38f,y+.405f,z-.26f*sign,.24f,.11f,.34f,0x3D6961);
                }
            }

            void Rail(float x,float y,float z,float w,int n)
            {
                B(x,y+.72f,z,w+.14f,.092f,.12f,Wood);
                B(x,y+.1f,z,w,.076f,.086f,Timber);
                for(int j=0;j<=n;j++){
                    float at=x-w*.5f+w*j/n;
                    B(at,y+.41f,z,.096f,.82f,.096f,Brick);
                    B(at,y+.83f,z,.128f,.067f,.128f,Brass);
                    if(j==n)break;
                    float d=w/n;
                    for(int b=1;b<=3;b++)B(at+b*d*.25f,y+.4f,z,.051f,.62f,.051f,Wood);
                    B(at+d*.5f,y+.52f,z,d,.058f,.067f,Timber);
                }
            }

            // Closed shutters, cold paper and lit rooms are independent of the lattice.
            void Window(float x,float y,float w,float h,int seed,bool hero,bool circle,bool lit=false)
            {
                float ww=w*.43f,hh=h*.44f;
                Rect(x,y,-.008f,w,h,Dark);
                if(!hero)lit=seed%13==0;
                int paper=lit?(seed%2==0?0xD68042:0xDE934E):(seed%3==0?0x49514F:0x334449);
                float glow=lit?(hero?.45f:.28f):0;
                if(circle){
                    const int n=32;
                    V mid=P(x,y,-.026f);
                    float r=Min(ww,hh);
                    for(int j=0;j<n;j++){
                        V Point(float a)=>q*new V(Cos(a),Sin(a),0);
                        V a=Point(2*PI*j/n),b=Point(2*PI*(j+1)/n);
                        m.Tri(mid,mid+a*r,mid+b*r,paper,glow);
                        m.Quad(mid+a*r,mid+b*r,mid+b*(r+.062f),mid+a*(r+.062f),Wood);
                        V ll=mid-q*V.forward*.018f;
                        m.Quad(ll+a*r,ll+b*r,ll+b*(r+.013f),ll+a*(r+.013f),Brass);
                    }
                    for(int j=-3;j<=3;j++){
                        float e=j*r*.265f,size=2*Sqrt(r*r-e*e);
                        if(hero){
                            B(x+e,y,-.057f,.027f,size,.052f,Wood);
                            if(j%2==0)B(x,y+e,-.058f,size,.04f,.044f,Timber);
                        }else Rect(x+e,y,-.046f,.035f,size,Wood);
                    }
                    if(hero)for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                        float d=.53f*r;
                        Stroke(P(x+d*i,y,-.086f),P(x,y+d*j,-.086f),.033f,Brass);
                        Stroke(P(x+d*i*1.65f,y,-.086f),P(x,y+d*j*1.65f,-.086f),.02f,Timber);
                    }
                }else{
                    int bars=hero?((seed%3)*2+6):4;
                    float cell=ww*2/bars;
                    for(int i=0;i<bars;i++){
                        float e=x-ww+(i+.5f)*cell;
                        Rect(e,y,-.016f,cell+.001f,hh*2,paper,glow*(i%5==2?.66f:.94f));
                        Rect(e,y+hh*.71f,-.02f,cell+.001f,hh*.58f,lit?0xF0AB54:0x45595A,glow);
                        Rect(e,y-hh*.74f,-.021f,cell+.001f,hh*.52f,lit?0xBA632B:0x313739,glow*.67f);
                        if(i>0){
                            float xx=e-cell*.5f;
                            if(hero)B(xx,y,-.052f,i==bars/2?.068f:.028f,hh*2,.05f,Wood);
                            else Rect(xx,y,-.032f,.046f,hh*2,Wood);
                        }
                        if(!hero)continue;
                        for(int s=-1;s<=1;s+=2){
                            float top=y+hh*.705f*s;
                            float dx=cell*.458f,dy=hh*.217f;
                            if(seed%2==0){
                                Stroke(P(e-dx,top,-.071f),P(e,top+dy,-.071f),.023f,Timber);
                                Stroke(P(e,top+dy,-.071f),P(e+dx,top,-.071f),.023f,Timber);
                                Stroke(P(e-dx,top,-.071f),P(e,top-dy,-.071f),.023f,Timber);
                                Stroke(P(e,top-dy,-.071f),P(e+dx,top,-.071f),.023f,Timber);
                            }else{
                                float offset=(i%2==0?-1:1)*dx;
                                Rect(e+offset*.5f,top,-.063f,dx,.032f,Timber);
                                Rect(e,top+s*dy*.45f,-.063f,.025f,dy,Timber);
                            }
                        }
                    }
                    for(int i=-1;i<=1;i+=2){
                        if(hero){
                            B(x+i*ww,y,-.064f,.075f,h,.092f,Timber);
                            B(x,y+i*hh*.46f,-.066f,ww*2,.045f,.048f,Wood);
                            B(x,y+i*hh*.385f,-.056f,ww*2,.018f,.041f,Timber);
                        }else Rect(x,y+i*hh*.47f,-.035f,ww*2,.058f,Wood);
                    }
                    // A half-lowered bamboo blind, including the frayed knots.
                    if(hero&&!lit&&seed%3!=1){
                        int rows=seed%3==2?17:9;
                        for(int i=0;i<rows;i++){
                            float cy=y+hh-i*.043f;
                            B(x,cy,-.133f,ww*2+.037f,.035f,.03f,(i+seed)%4==0?0x71513C:0x997552);
                        }
                        float end=y+hh-rows*.043f;
                        B(x,end,-.133f,w*.94f,.055f,.057f,Wood);
                        for(int i=-1;i<=1;i+=2){
                            float cord=x+i*ww*.816f;
                            T(P(cord,y+hh,-.162f),P(cord,end,-.162f),.009f,Dark,4);
                            T(P(cord,end,-.162f),P(cord+i*.023f,end-.127f,-.161f),.012f,Brick,4);
                        }
                    }
                }
                B(x,y-hh-.054f,-.064f,w+.084f,.083f,.16f,Wood);
                if(hero)B(x,y+hh+.054f,-.068f,w+.12f,.10f,.192f,Timber);
            }

            // Quadratic ink strokes in a ten-unit square. Every new stroke has its
            // own pressure curve, including the narrow exits on the hooks.
            void Letter(char glyph,float x,float y,float z,float size)
            {
                float d=size*.1f;
                V Tip(float u,float v)=>P(x+d*(u-5),y+d*(5-v),z);
                void S(float ax,float ay,float bx,float by,float cx,float cy,
                    float start=.55f,float center=.85f,float finish=.15f)
                {
                    V a=Tip(ax,ay),b=Tip(bx,by),c=Tip(cx,cy);
                    V lastL=a,lastR=a;
                    for(int i=0;i<=6;i++){
                        float t=i/6f;
                        V u=V.Lerp(a,b,t),v=V.Lerp(b,c,t),p=V.Lerp(u,v,t);
                        float radius=.5f*d*Lerp(Lerp(start,center,t),Lerp(center,finish,t),t);
                        V side=V.Cross(q*V.forward,v-u).normalized*radius;
                        if(i!=0)m.Quad(lastL,p-side,p+side,lastR,0xE1B574,.39f);
                        lastL=p-side;lastR=p+side;
                    }
                }
                if(glyph=='茶'){
                    S(.4f,2,4.1f,1.85f,9.3f,1.16f,.27f,.68f,.65f);
                    S(2.5f,.39f,2.85f,1.46f,3.41f,3,.81f,.61f,.36f);
                    S(7.05f,.04f,6.64f,1.82f,5.93f,2.77f,.92f,.72f,.08f);
                    S(5.19f,2.38f,3.86f,4.65f,.05f,5.93f,.96f,.86f,.06f);
                    S(4.62f,2.89f,6.85f,4.83f,9.78f,5.01f,.34f,.84f,1.03f);
                    S(1.62f,6.39f,5.94f,5.88f,8.16f,5.83f,.44f,.63f,.63f);
                    S(4.79f,4.72f,5.18f,6.53f,4.95f,9.63f,.79f,.67f,.79f);
                    S(5.08f,9.49f,4.46f,9.11f,3.63f,8.73f,.75f,.61f,.03f);
                    S(3.43f,7.01f,2.76f,8.13f,.83f,9.12f,.85f,.78f,.11f);
                    S(6.29f,6.91f,8.1f,7.41f,8.87f,8.71f,.14f,.98f,.83f);
                }else if(glyph=='酒'){
                    S(.45f,.32f,1.9f,.93f,2.11f,1.63f,.19f,1.12f,.73f);
                    S(.08f,3.04f,1.17f,3.42f,1.59f,4.29f,.21f,1.12f,.65f);
                    S(.26f,7.6f,1.08f,7.84f,1.22f,9.33f,.31f,.86f,.76f);
                    S(1.18f,8.68f,1.55f,6.37f,2.36f,4.53f,.71f,.38f,.04f);
                    S(2.53f,1.33f,6.19f,.82f,9.65f,.61f,.38f,.65f,.85f);
                    S(3.08f,2.66f,3.31f,5.56f,3.24f,9.47f,.75f,.52f,.73f);
                    S(3.21f,3.13f,5.84f,2.79f,9.08f,2.56f,.53f,.58f,.72f);
                    S(8.84f,2.37f,8.92f,6.88f,8.68f,9.53f,.87f,.55f,.91f);
                    S(5.12f,1.09f,5.6f,5.15f,3.69f,5.9f,.62f,.69f,.09f);
                    S(6.88f,.91f,6.35f,4.73f,6.98f,5.23f,.67f,.58f,.6f);
                    S(6.85f,5.12f,7.51f,5.28f,8.17f,4.98f,.56f,.67f,.48f);
                    S(3.63f,6.89f,5.54f,6.75f,8.13f,6.43f,.41f,.52f,.59f);
                    S(3.34f,9.01f,5.63f,8.73f,8.73f,8.54f,.46f,.61f,.67f);
                }else if(glyph=='听'){
                    S(.44f,2.36f,.71f,4.24f,.91f,7.21f,.89f,.61f,.66f);
                    S(.6f,2.94f,1.57f,2.53f,3.47f,2.43f,.47f,.66f,.76f);
                    S(3.16f,2.32f,3.23f,4.5f,2.99f,6.51f,.86f,.48f,.73f);
                    S(.83f,6.5f,1.55f,6.28f,3.34f,6.11f,.56f,.75f,.54f);
                    S(8.72f,.51f,7.48f,1.43f,4.95f,1.97f,1.01f,.86f,.24f);
                    S(4.83f,1.39f,5.66f,6.78f,2.32f,9.64f,.72f,1.04f,.12f);
                    S(4.93f,4.45f,6.65f,4.02f,9.89f,3.89f,.46f,.86f,.67f);
                    S(7.46f,4.14f,7.64f,6.16f,7.37f,9.94f,.99f,.78f,.41f);
                }else if(glyph=='雨'){
                    S(.17f,1.49f,3.76f,.9f,9.69f,.67f,.37f,.89f,.76f);
                    S(.91f,2.78f,1.18f,4.99f,.95f,9.35f,.78f,.62f,.69f);
                    S(1.11f,3.44f,5.57f,2.82f,9.02f,2.77f,.53f,.61f,.84f);
                    S(8.87f,2.47f,9.12f,7.05f,8.65f,9.48f,.79f,.58f,.88f);
                    S(8.75f,9.28f,7.85f,8.79f,7.11f,8.12f,.66f,.58f,.02f);
                    S(4.89f,1.11f,5.09f,5.22f,4.73f,9.46f,.81f,.68f,.54f);
                    for(int i=0;i<2;i++)for(int j=0;j<2;j++){
                        float u=2.09f+3.64f*i,v=4.41f+j*2.04f-.37f*i;
                        S(u,v,u+1.06f,v+.27f,u+1.5f,v+1.04f,.15f,.91f,.57f);
                    }
                }
            }

            public void Portal()
            {
                Frame(new V(0,0,14.5f));
                for(int s=-1;s<=1;s+=2){
                    float x=s*2.14f;
                    B(x,-.51f,0,.81f,1.14f,2.50f,Tile);
                    for(int j=-1;j<=1;j+=2){
                        float z=.83f*j;
                        B(x,.12f,z,.72f,.24f,.72f,Moss);
                        B(x,.31f,z,.56f,.2f,.56f,0x76807F);
                        m.Tube(P(x,.39f,z),P(x,.59f,z),.34f,.23f,8,Glaze);
                        T(P(x,.55f,z),P(x,3.54f,z),.195f,Red,12);
                        foreach(float y in new[]{.62f,.70f,2.93f,3.13f})
                            T(P(x,y-.03f,z),P(x,y+.03f,z),.207f,Brass,12);
                        Bracket(x,3.38f,z,-j);
                        T(P(x,2.73f,z),P(x-s*.69f,3.28f,z),.097f,Brick);
                        T(P(x,2.81f,z),P(x,3.37f,0),.084f,Wood);
                    }
                    B(x,3.26f,0,.36f,.25f,2.86f,Brick);
                    B(x,3.72f,0,.3f,.24f,2.69f,Dark);
                    B(x,1.12f,0,.24f,.59f,1.53f,Brick);
                    B(x,1.47f,0,.32f,.11f,1.58f,Gold);
                    // Plastered wing walls with a dark tiled drip edge.
                    B(s*3.48f,-.41f,0,2.46f,1.73f,.5f,Moss);
                    B(s*3.48f,1.27f,0,2.38f,1.72f,.35f,0x928B81);
                    B(s*3.48f,2.12f,0,2.64f,.17f,.72f,Wood);
                    B(s*3.48f,2.24f,0,2.71f,.15f,.84f,Tile);
                    for(int i=0;i<14;i++){
                        float xx=s*(2.18f+i*.198f);
                        T(P(xx,2.27f,-.47f),P(xx,2.43f,0),.056f,Glaze,5);
                    }
                    B(s*4.54f,1.30f,0,.33f,2.18f,.54f,Timber);
                    B(s*4.54f,2.46f,0,.52f,.18f,.68f,Ink);
                    Lantern(P(s*1.62f,3.68f,-1.34f),.278f,true);
                }
                for(int j=-1;j<=1;j+=2){
                    B(0,3.28f,.83f*j,5.63f,.28f,.28f,Brick);
                    B(0,3.43f,.85f*j,5.81f,.082f,.31f,Gold);
                    B(0,3.64f,.84f*j,5.8f,.34f,.27f,0x24514D);
                    B(0,3.84f,1.3f*j,6.14f,.22f,.24f,Red);
                    for(int i=-5;i<=5;i++)
                        B(i*.358f,3.65f,.995f*j,.066f,.32f,.11f,Timber);
                }
                for(int i=-9;i<=9;i++)B(i*.321f,3.93f,0,.12f,.142f,3.36f,Wood);
                B(0,3.51f,-1.16f,2.21f,.89f,.25f,Dark);
                B(0,3.51f,-1.30f,2.07f,.77f,.049f,Brass);
                B(0,3.51f,-1.33f,1.98f,.7f,.042f,0x1B3437);
                Letter('听',-.342f,3.51f,-1.374f,.535f);
                Letter('雨',.325f,3.51f,-1.374f,.569f);
                Rect(.686f,3.346f,-1.373f,.088f,.117f,0xAA3923,.23f);
                for(int s=-1;s<=1;s+=2){
                    Rect(s*.847f,3.51f,-1.36f,.052f,.234f,Brass,.12f);
                    for(int i=-1;i<=1;i+=2)
                        B(s*.97f,3.51f+i*.345f,-1.362f,.148f,.124f,.044f,Gold);
                }
                Roof(4.16f,3.71f,1.79f,1.73f,1.25f,.72f,3);
                for(int s=-1;s<=1;s+=2){
                    V point=P(s*3.71f,4.34f,-1.79f);
                    // A lacquered pendant and a thin streamer below each wind bell.
                    T(point,point-V.up*.24f,.012f,Red,4);
                    V knot=point-V.up*.238f;
                    for(int side=-1;side<=1;side+=2){
                        V corner=knot+new V(.106f*side,-.134f,0);
                        T(knot,corner,.021f,Gold,4,.53f);
                        T(corner,knot-V.up*.266f,.021f,Red,4,.48f);
                    }
                    V a=knot-V.up*.26f,b=knot-V.up*.83f+V.right*.092f;
                    m.Face(a-V.right*.044f,a+V.right*.044f,b+V.right*.046f,b-V.right*.046f,
                        0xDB3822,.33f,0,0,.61f,.61f);
                }
            }

            void Ring(float x,float y,float z,float radius,float thickness,int color)
            {
                V At(float a)=>P(x+radius*Cos(a),y+radius*Sin(a),z);
                for(int i=0;i<14;i++)T(At(i*PI/7),At((i+1)*PI/7),thickness,color,5);
            }

            void Door(float x,float step,bool tea)
            {
                B(x,.095f,-.142f,step,.19f,.326f,Moss);
                B(x,1.095f,-.054f,step*.895f,1.977f,.097f,Dark);
                for(int s=-1;s<=1;s+=2){
                    float cx=x+s*step*.219f;
                    float inset=s<0&&tea?-.044f:0;
                    B(cx,1.095f,inset-.105f,step*.417f,1.95f,.059f,Wood);
                    for(int i=-2;i<=2;i++){
                        float px=cx+i*step*.069f;
                        B(px,.585f,inset-.137f,step*.065f,.758f,.019f,i%2==0?0x603F33:0x512F27);
                        Rect(px,1.501f,inset-.143f,step*.067f,.89f,tea?0x79523B:0x343E41,tea?.085f:0);
                        B(px,1.5f,inset-.159f,.019f,.904f,.033f,Wood);
                    }
                    B(cx,1.714f,inset-.172f,step*.374f,.033f,.03f,Wood);
                    B(cx,1.791f,inset-.172f,step*.374f,.024f,.03f,Wood);
                    for(int j=0;j<3;j++){
                        float py=.223f+j*.822f;
                        B(cx,py,inset-.154f,step*.389f,.082f,.047f,Timber);
                        B(x+s*step*.398f,py,inset-.18f,step*.135f,.078f,.039f,Ink);
                        for(int k=0;k<2;k++)
                            m.Ball(P(x+s*step*(.37f+.056f*k),py,inset-.205f),V.one*.019f,6,3,Brass);
                    }
                    float xx=x+s*step*.065f;
                    m.Tube(P(xx,1.007f,inset-.182f),P(xx,1.007f,inset-.203f),.096f,.077f,8,Brass);
                    m.Ball(P(xx,1.023f,inset-.213f),V.one*.041f,8,4,Gold);
                    Ring(xx,.947f,inset-.241f,.078f,.013f,Gold);
                }
            }

            void Front(float width,bool tea,bool side)
            {
                int bays=side?2:3;
                float step=width/bays;
                for(int j=0;j<=bays;j++){
                    float x=-width*.5f+step*j;
                    B(x,2.53f,-.034f,.17f,5.12f,.19f,Wood);
                    B(x,.175f,-.048f,.24f,.35f,.2f,Moss);
                    Bracket(x,4.78f,-.074f);
                    B(x,2.14f,-.25f,.15f,.15f,.73f,Timber);
                    T(P(x,1.81f,-.11f),P(x,2.27f,-.58f),.073f,Wood,5);
                    if(j==bays)break;
                    x+=step*.5f;
                    if(!side&&j==1)Door(x,step,tea);
                    else{
                        bool lit=tea?(!side&&j==0):(side&&j==0);
                        Window(x,1.323f,step*.84f,1.35f,(tea?2:5)+j+(side?6:0),true,
                            side&&j==1&&tea,lit);
                        for(int i=-3;i<=3;i++)
                            Rect(x+i*step*.118f,.323f,-.032f,step*.112f,.59f,i%2==0?Wood:Timber);
                    }
                    Window(x,3.915f,step*.854f,1.447f,(side?7:4)+j+(tea?0:5),true,
                        !tea&&!side&&j==1,!side&&j==(tea?2:1));
                }
                foreach(float y in new[]{.08f,.601f,2.13f,2.87f,3.13f,4.73f,5.02f}){
                    if(!side&&y>.5f&&y<1)continue;
                    B(0,y,-.066f,width+.18f,.136f,.133f,y>4?Timber:Wood);
                }
                B(0,2.75f,-.32f,width+.46f,.14f,.81f,Dark);
                Rail(0,2.82f,-.689f,width+.266f,bays*2);
                for(int j=0;j<bays*2+1;j++){
                    float x=(j/(bays*2f)-.5f)*width;
                    B(x,2.643f,-.381f,.116f,.13f,.974f,Timber);
                }
                if(side){
                    if(tea)Lantern(P(1.57f,2.621f,-.636f),.203f,true);
                    else Lantern(P(-1.19f,4.989f,-.578f),.247f,true);
                }else{
                    for(int i=-1;i<=1;i+=2)
                        B(i*width*.46f,4.084f,-.69f,.105f,1.926f,.098f,Red);
                    if(tea){
                        Cable(P(-width*.46f,4.893f,-.721f),P(width*.46f,5.012f,-.721f),.396f,15,1);
                    }else{
                        T(P(-step*.57f,2.23f,-.591f),P(-step*.57f,2.681f,-.591f),.013f,Dark);
                        Lantern(P(-step*.57f,2.23f,-.591f),.163f,true);
                        Lantern(P(step*.52f,2.59f,-.591f),.228f,true);
                    }
                }
            }

            // Stoneware jars sealed with red cloth, and a tray of celadon tea cups.
            void Earthenware(float x,float y,float z,float size,int tone)
            {
                V basePoint=P(x,y,z);
                V At(float h)=>basePoint+V.up*(h*size);
                m.Tube(At(0),At(.52f),size*.31f,size*.43f,12,tone);
                m.Tube(At(.52f),At(.74f),size*.43f,size*.36f,12,tone);
                m.Tube(At(.74f),At(.82f),size*.36f,size*.207f,12,Glaze);
                T(At(.8f),At(.93f),size*.202f,Ink,12);
                m.Tube(At(.79f),At(.99f),size*.331f,size*.23f,10,0xA53527);
                T(At(.864f),At(.902f),size*.311f,Brass,10);
                T(At(.969f),At(1),size*.165f,Brick,10);
            }

            void TeaStall()
            {
                const float x=-1.771f;
                B(x,.599f,-.432f,1.468f,.097f,.512f,Timber);
                B(x,.441f,-.432f,1.334f,.22f,.436f,Wood);
                for(int s=-1;s<=1;s+=2){
                    B(x+s*.56f,.247f,-.432f,.104f,.553f,.406f,Timber);
                    Rect(x+s*.436f,.446f,-.656f,.348f,.06f,Brass);
                }
                B(x,.182f,-.432f,1.302f,.067f,.345f,Wood);
                Earthenware(x+.446f,.64f,-.422f,.466f,0x396065);
                Earthenware(x+.146f,.647f,-.488f,.252f,0x826249);
                Earthenware(-.97f,.01f,-.4f,.56f,0x734736);
                Earthenware(1.69f,0,-.48f,.713f,0x3B575A);
                Earthenware(2.122f,0,-.43f,.51f,Wood);
                B(x-.304f,.675f,-.428f,.536f,.047f,.356f,Brass);
                for(int j=0;j<3;j++){
                    float cx=x-.485f+j*.179f;
                    m.Tube(P(cx,.699f,-.432f),P(cx,.821f,-.432f),.039f,.073f,9,0x95B4AF);
                    T(P(cx,.819f,-.432f),P(cx,.826f,-.432f),.061f,Wood,9);
                }
            }

            public void Inn(bool left)
            {
                float w=left?5.4f:5.8f, yaw=left?-90:90;
                V root=new V(left?-5.73f:6.7f,left?.12f:.52f,left?3.5f:7.1f);
                Frame(root,yaw);
                V front=P(0,0,-2.05f), side=P((left?-1:1)*w*.5f,0,0);
                if(left){
                    B(0,-.78f,0,w+.4f,1.50f,4.48f,Moss);
                    B(0,-.107f,-.36f,w+.55f,.19f,5.02f,Glaze);
                    for(int j=0;j<2;j++)
                        B(0,-.16f-j*.16f,-2.94f-j*.18f,2.46f-j*.24f,.21f,.62f,Tile);
                    for(int i=0;i<10;i++)
                        B((i-4.5f)*.58f,-.37f,-2.284f,.566f,.368f,.105f,i%3==0?Glaze:Tile);
                }else{
                    // Exposed braced piles and a planked landing over the water.
                    for(int i=0;i<=4;i++){
                        float x=(i/4f-.5f)*w;
                        foreach(float z in new[]{-2.85f,-1.05f,1.92f}){
                            T(P(x,-2.32f,z),P(x,0,z),.119f,Wood,8);
                            T(P(x,-.61f,z),P(x,-.47f,z),.132f,Brass,8);
                        }
                        B(x,-.19f,-.31f,.2f,.246f,5.57f,Dark);
                        if(i==4)continue;
                        T(P(x,-1.24f,-2.85f),P(x+w*.25f,-.16f,-2.85f),.083f,Timber);
                    }
                    for(int i=0;i<23;i++)
                        B(0,-.064f,-3.02f+i*.24f,w+.47f,.116f,.23f,i%4==0?Timber:Wood);
                    Rail(-1.91f,0,-3.03f,2.21f,3);
                    Rail(1.91f,0,-3.03f,2.21f,2);
                    // Mooring post, knotted line and a coil drying over the rail.
                    T(P(.597f,-2.4f,-3.18f),P(.597f,.66f,-3.18f),.093f,Timber,9);
                    for(int k=0;k<4;k++){
                        float h=.389f+k*.046f;
                        T(P(.597f,h,-3.18f),P(.597f,h+.036f,-3.18f),.116f,Brass,10);
                        Ring(1.343f,.553f,-3.149f-k*.028f,.189f+k*.009f,.021f,k%2==0?Brass:0x805E3D);
                    }
                    T(P(.499f,.46f,-3.22f),P(-.073f,.288f,-3.18f),.023f,Brass);
                    T(P(-.073f,.288f,-3.18f),P(-.809f,.376f,-3.036f),.023f,Brass);
                }
                B(0,2.59f,0,w,5.18f,4.1f,left?Wall:0x9E8A76);
                Roof(5.47f,w*.5f+.92f,left?3.04f:3.19f,left?1.41f:2.09f,left?1.444f:1.17f,left?.67f:.39f,3);
                Roof(2.542f,w*.5f+.85f,2.98f,1.38f,.792f,left?.378f:.285f,2);
                Frame(front,yaw);
                Front(w,left,false);
                if(left)TeaStall();
                else{
                    Earthenware(-2.19f,0,-.491f,.717f,Tile);
                    Earthenware(-1.63f,0,-.39f,.532f,0x744139);
                }
                Frame(side);
                Front(4.1f,left,true);
                // A perpendicular hanging pennant catches the breeze over the jetty.
                float sign=left?1:-1;
                B(sign*1.83f,2.575f,-.47f,.086f,.104f,.907f,Wood);
                T(P(sign*1.83f,2.16f,-.045f),P(sign*1.83f,2.575f,-.73f),.041f,Timber);
                Frame(side+new V(0,-.58f,-.58f));
                float hx=sign*(left?2.53f:2.83f);
                B(sign*2.36f,3.17f,-.242f,1.51f,.076f,.068f,Timber);
                for(int j=-1;j<=1;j+=2)
                    T(P(hx+j*.226f,3.17f,-.242f),P(hx+j*.226f,2.96f,-.242f),.012f,Brass);
                B(hx,2.96f,-.242f,.844f,.048f,.072f,Gold);
                B(hx,2.46f,-.235f,.673f,.96f,.064f,left?0x62271E:0x1A3D41);
                if(!left)B(hx,1.967f,-.243f,.758f,.077f,.079f,Brass);
                Letter(left?'茶':'酒',hx,2.48f,-.281f,left?.52f:.548f);
                Rect(hx+.205f,2.122f,-.28f,.063f,.087f,0xA73421,.19f);
                for(int j=-1;j<=1;j+=2)Rect(hx+j*.293f,2.469f,-.273f,.011f,.883f,Gold);
                if(left)for(int i=0;i<9;i++){
                    float x=hx+(i-4)*.067f;
                    m.Tri(P(x-.0334f,1.99f,-.25f),P(x+.0334f,1.99f,-.25f),
                        P(x,1.893f-.061f*Cos(i*1.61f),-.26f),left?Red:0x185358,.04f,.325f);
                }
            }

            void House(float x,float z,float yaw,float w,float d,float h,int seed,bool near)
            {
                Frame(new V(x,0,z),yaw);
                B(0,-.8f,0,w+.39f,1.96f,d+.42f,Tile);
                B(0,.17f,0,w+.51f,.18f,d+.51f,Moss);
                B(0,h*.5f,0,w,h,d,seed%2==0?Wall:0x847E79);
                Roof(h+.23f,w*.5f+.61f,d*.5f+.67f,w*.267f,1.11f,.436f,near?1:0);
                if(h>4.65f&&near)
                    Roof(h-2.22f,w*.5f+.55f,d*.5f+.59f,w*.28f,.8f,.34f,1);
                V front=P(0,0,-d*.5f);
                V side=P((x<0?-1:1)*w*.5f,0,0);
                for(int face=0;face<(near?2:1);face++){
                    float width=face==0?w:d;
                    Frame(face==0?front:side,face==0?yaw:yaw+(x<0?90:-90));
                    int count=face==0?(seed==9?4:3):2;
                    B(0,h-.136f,-.04f,width+.24f,.27f,.15f,Wood);
                    B(0,.49f,-.025f,width+.08f,.48f,.128f,Wood);
                    if(h>4.65f)B(0,h-2.5f,-.031f,width+.16f,.18f,.141f,Timber);
                    for(int i=0;i<=count;i++){
                        float cx=width*(i/(float)count-.5f);
                        B(cx,h*.5f,-.045f,.141f,h,.157f,Timber);
                        if(i==count)break;
                        cx+=width*.5f/count;
                        Window(cx,h-1.28f,width*.754f/count,1.32f,seed+i+face,false,
                            near&&i==1&&face==1&&seed%2==0);
                        if(!near&&z>30&&i==(seed==9?2:0)){
                            Door(cx,width/count,false);
                            B(cx,.201f,-.432f,width/count,.154f,.641f,Moss);
                            B(cx,2.32f,-.405f,width/count+.238f,.139f,1.12f,Tile);
                            for(int r=-1;r<=1;r+=2){
                                float at=cx+r*width/count*.408f;
                                B(at,1.24f,-.764f,.111f,2.13f,.109f,Wood);
                                T(P(at,1.88f,-.764f),P(at-.388f*r,2.27f,-.764f),.058f,Timber);
                            }
                            if(seed==9)Lantern(P(cx-.604f,2.194f,-.846f),.132f,false,false);
                        }else if(h>4.65f&&(near||z>30))
                            Window(cx,1.56f,width*.788f/count,1.44f,seed+i+4,false,false);
                    }
                    if(near&&face==0&&(seed==3||seed==6)){
                        B(0,h-.12f,-.34f,width,.112f,.47f,Dark);
                        Lantern(P((x<0?-1:1)*width*.368f,h-.15f,-.463f),.166f,seed<5,false);
                    }
                }
            }

            public void Alley()
            {
                House(-6.71f,16.9f,-85,5.25f,4.35f,5.36f,2,true);
                House(6.78f,17.4f,87,5.78f,4.34f,3.073f,3,true);
                House(-6.11f,23.59f,-87,6.41f,4.48f,3.44f,4,true);
                House(6.41f,24.09f,89,6.09f,4.41f,4.93f,5,true);
                House(-6.7f,30.77f,-89,5.8f,5,5.17f,6,true);
                House(5.77f,30.98f,87,5.32f,4.2f,3.41f,7,true);
                House(-2.01f,37.31f,-17,7.53f,4.28f,4.67f,9,false);
                House(6.37f,38.04f,14,7.81f,5.12f,5.32f,8,false);
                House(-13.78f,14.61f,-12,7.1f,4.32f,4.32f,17,false);
                House(-12.64f,21.21f,-22,5.51f,5.18f,6.49f,12,false);
                House(13.71f,16.18f,17,7.21f,4.56f,4.49f,13,false);
                House(14.55f,24.34f,8,7.84f,4.7f,6.12f,11,false);
                Cable(new V(-4.75f,4.52f,17.8f),new V(4.79f,2.96f,19.01f),.65f,24,0);
                Cable(new V(-4.21f,3.13f,24.35f),new V(4.5f,4.244f,26.61f),.57f,21,3);
            }

            public void Pagoda()
            {
                // Framed by the sweep of the maple and the gate's right hip.
                V root=new V(5.65f,6,46);
                Frame(root,-18);
                B(0,-3.9f,0,6.81f,8.05f,6.81f,Tile);
                B(0,.065f,0,7.13f,.241f,7.13f,Moss);
                B(0,.247f,0,5.99f,.235f,5.99f,Glaze);
                for(int level=0;level<5;level++){
                    float y=.338f+level*1.63f;
                    float r=2.086f-level*.27f;
                    Frame(root,-18);
                    B(0,y+.794f,0,r*2,1.62f,r*2,Brick);
                    B(0,y+.11f,0,r*2+.24f,.165f,r*2+.24f,Ink);
                    B(0,y+1.245f,0,r*2+.35f,.131f,r*2+.35f,Brass);
                    Roof(y+1.557f,r+.931f,r+.931f,0,level==4?1.17f:.895f,.521f,1);
                    for(int face=0;face<4;face++){
                        Frame(root,-18+90*face);
                        B(0,y+.737f,-r-.021f,r*1.89f,.86f,.092f,Dark);
                        for(int i=-3;i<=3;i++){
                            float x=i*r*.256f;
                            bool lit=(i+level*3+face+15)%6<2&&level!=3;
                            Rect(x,y+.745f,-r-.074f,r*.175f,.674f,
                                lit?0xF29848:0x33474A,lit?.59f:0);
                            Rect(x,y+.752f,-r-.084f,.032f,.695f,Wood);
                        }
                        B(0,y+.845f,-r-.084f,r*2,.054f,.055f,Dark);
                        B(-r,y+.72f,-r,.14f,1.44f,.14f,Red);
                        B(0,y+.45f,-r-.26f,r*2+.614f,.081f,.093f,Red);
                        for(int i=-2;i<=2;i++)
                            B(i*(r+.26f)*.5f,y+.265f,-r-.26f,.061f,.54f,.063f,Dark);
                    }
                }
                Frame(root,-18);
                m.Tube(P(0,9.43f,0),P(0,11.31f,0),.128f,.014f,8,Brass);
                for(int i=0;i<6;i++){
                    float radius=.298f-i*.031f;
                    m.Tube(P(0,9.59f+i*.182f,0),P(0,9.69f+i*.182f,0),radius,.09f,8,Gold);
                }
                m.Ball(P(0,10.816f,0),V.one*.136f,8,5,0xFFC668,1.55f);
            }
        }
    }
}
