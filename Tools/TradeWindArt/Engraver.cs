using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using static System.Math;

// Each ornament is drawn in its own local coordinate frame. No type or third-party icons.
public sealed class Engraver
{
    readonly Graphics g;
    const string ivory="FFF5D3", gold="F9CE80", bright="FFF2AA", teal="45E1C6",
        sea="087E88", blue="0E3650", rust="BE5039", red="FF7351", ink="0A1A34", shadow="84091429";
    Engraver(Graphics graphics) { g=graphics; g.SmoothingMode=SmoothingMode.AntiAlias; }
    static Color C(string c) { return Color.FromArgb(unchecked((int)Convert.ToUInt32(c.Length==6?"FF"+c:c,16))); }
    static PointF[] P(float[] coords)
    {
        var pts=new PointF[coords.Length/2];
        for(int j=0;j<pts.Length;j++) pts[j]=new PointF(coords[2*j],coords[2*j+1]);
        return pts;
    }
    static Pen Stroke(string color,float w) => new Pen(C(color),w){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round};
    void Poly(string fill,params float[] p) { using(var b=new SolidBrush(C(fill))) g.FillPolygon(b,P(p)); }
    void Line(string c,float w,params float[] p) {using(var b=Stroke(c,w))g.DrawLines(b,P(p));}
    void Curl(string c,float w,params float[] p) {using(var b=Stroke(c,w)) g.DrawBeziers(b,P(p));}
    void Petal(string c,params float[] p)
    {
        using(var path=new GraphicsPath()) using(var b=new SolidBrush(C(c)))
        {path.AddBeziers(P(p));path.CloseFigure();g.FillPath(b,path);}
    }
    void Disc(string color,float x,float y,float r)
    { using(var b=new SolidBrush(C(color))) g.FillEllipse(b,x-r,y-r,2*r,2*r); }
    void Disc(string a,string b,float r)
    { using(var f=new LinearGradientBrush(new PointF(0,-r-1),new PointF(0,r+1),C(a),C(b))) g.FillEllipse(f,-r,-r,2*r,2*r); }
    void Ring(string c,float w,float r,float h=0,float x=0,float y=0)
    { if(h<=0) h=r;using(var p=Stroke(c,w))g.DrawEllipse(p,x-r,y-h,2*r,h*2); }
    void Arc(string c,float w,float r,float a,float b)
    { using(var p=Stroke(c,w))g.DrawArc(p,-r,-r,r*2,r*2,a,b); }
    void Local(float x,float y,float angle,Action act,float scale=1)
    { var save=g.Save(); g.TranslateTransform(x,y);g.RotateTransform(angle);g.ScaleTransform(scale,scale);act();g.Restore(save); }
    void Repeat(int n,Action<int> act)
    { var save=g.Save();for(int i=0;i<n;i++){act(i);g.RotateTransform(360f/n);}g.Restore(save); }
    void Star(string c,float x,float y,float r)
    {
        Local(x,y,0,()=>{Repeat(4,i=>Petal(c,0,-r,.12f*r,-.21f*r,.21f*r,-.12f*r,r,0,r*.5f,r*.3f,0,0,0,0));});
        Disc(c,x,y,r*.245f);
    }
    void Gem(string c,float x,float y,float r)
    {Poly(c,x-r,y,x,y-r*1.38f,x+r,y,x,y+r*1.38f);}
    void Boat(bool mono)
    {
        Poly(mono?ivory:red,-11,-62,-13,17,-64,17);
        Poly(mono?gold:rust,-11,-62,-28,11,-64,17);
        Poly(ivory,-4,-46,42,12,-4,17);
        Poly(gold,-4,-46,42,12,28,8);
        Line(ivory,3,-8,-73,-8,29);
        Poly(gold,-7,-72,26,-69,-7,-59);
        Poly(mono?gold:ink,-66,23,61,16,36,42,-39,42);
        Line(ivory,3,-60,24,56,17);
        if(!mono) {Star(bright,-31,-2,11);Line(rust,4,-45,35,34,31);}
    }
    void Seal(int id)
    {
        Disc(shadow,0,6,107);
        Disc(ink,0,0,108);Disc("FFF1AB","B47641",105);Disc(ink,0,0,100);
        Ring(gold,1.6f,92);
        Repeat(60,i=>{Line(i%5==0?ivory:gold,i%5==0?2.7f:1.1f,0,-94,0,-98);});
        Disc(new[]{"185475","F56739","431857","101836"}[id],new[]{"3CE7CF","FFDA76","FF977A","5657CE"}[id],87);
        var state=g.Save();
        using(var p=new GraphicsPath()){p.AddEllipse(-87,-87,174,174);g.SetClip(p);}
        if(id<2)
        {
            Local(id==0?38:0,id==0?-28:-6,0,()=>{
                Repeat(20,i=>{ Poly(id==0?"77FFF3AD":gold,-3,-36,0,i%2==0?-72:-52,3,-36); });
                Disc(ivory,0,0,31);Ring(bright,2,35);
            },id==0?.66f:1.03f);
            if(id==0) Boat(false);
            else
            {
                Poly(ink,-67,33,-67,11,-41,11,-41,-7,0,-48,41,-7,41,11,67,11,67,46,-67,46);
                Poly(gold,-47,-6,0,-52,47,-6);
                Poly(rust,-36,-9,0,-44,36,-9);
                Line(bright,4,-41,-3,41,-3);
                for(int i=-2;i<=2;i++)if(i!=0)Line(gold,6,i*16,1,i*16,31);
                Gem(ivory,0,-24,6);
                Line(red,5,-60,32,60,32);
                Star(ivory,0,15,13);
            }
        }
        else if(id==2)
        {
            Disc(gold,0,-29,41);Disc("773864",13,-39,40);
            Star(ivory,38,-40,11);Star(gold,-48,-54,7);
            for(int i=3;i>=0;i--) for(int side=-1;side<=1;side+=2)
            {
                int j=i;
                Local(0,36,side*i*25,()=>{
                    Petal(ink,0,0,-28,-16,-24,-52,0,-83,24,-52,28,-16,0,0);
                    Petal(j%2==0?"FFD6BA":"FF7491",0,-4,-23,-19,-22,-47,0,-78,21,-47,23,-19,0,-4);
                    Petal(j%2==0?"FE8F90":"DC416F",0,-6,-3,-30,-6,-46,0,-77,20,-47,21,-20,0,-6);
                },1-i*.057f);
            }
            Star(bright,0,0,12);
        }
        else
        {
            Star(gold,-54,-37,11);Star(ivory,38,-53,12);
            Local(0,-6,-23,()=>{
                Ring(teal,2.3f,77,25);
                Local(0,0,30,()=>{Ring("978DFC",2,71);Disc(gold,0,-71,6);});
                Disc("FFDDAB","FF72A1",46);
                Arc("CB5195",5,42,20,126);
                Curl(gold,7,-76,-3,-76,35,76,35,76,-3);
                Curl(ivory,2,-71,-5,-71,26,71,26,71,-5);
                Star(ivory,-10,-18,15);
            });
        }
        for(int i=0;i<4;i++)
        {
            int h=42+i*14;
            Local((i%2==0?-10:9),h,0,()=>{
                Petal(i%2==1?blue:sea,-130,60,-130,60,-130,3,-130,3,-81,-24,-65,20,-21,0,28,-21,43,15,83,0,110,-9,130,0,130,60);
                Curl(id>1?gold:ivory,3,-130,3,-81,-24,-65,20,-21,0,28,-21,43,15,83,0);
            });
        }
        g.Restore(state);Ring(gold,2,88);
        Repeat(4,i=>{
            Gem(ink,0,-99,15);Gem(gold,0,-99,12);Gem(i%2==0?red:teal,0,-99,7);
            Poly(ivory,-7,-99,0,-109,0,-99);
        });
    }
    void Tool(int id)
    {
        if(id==12) { Star("FFFFFF",0,0,55);return; }
        if(id==13) { Gem("FFFFFF",0,0,38);return; }
        if(id==14 || id==15)
        {
            if(id==14)
            {
                for(int i=0;i<3;i++) Local(-i*5,i*21-21,0,()=>Curl(ivory,6,-42,0,-15,-19,15,19,39,-1));
            }
            else {Poly(ivory,-5,-44,-5,32,-42,32); Poly(ivory,1,-24,37,26,1,32);Line(gold,5,-38,41,35,37);}
            return;
        }
        bool lit=id==2;
        string fg=lit?ink:ivory;
        string hue=id==8?teal:id==9?"FF8998":gold;
        Disc(shadow,0,3,54);
        Disc(ink,0,0,54);
        Disc(lit?ivory:id==8?"138580":id==9?"B03857":"214459",lit?"F1A83E":"111832",47);
        Ring(hue,1.8f,50);
        Arc(lit?rust:"B3FBE8BD",1.65f,44,193,113);
        Arc(lit?rust:"8AFBE8BD",1.65f,44,13,113);
        Repeat(4,i=>{Gem(ink,0,-50,5);Gem(hue,0,-50,4);});
        switch(id)
        {
            case 0:
                Curl(fg,5,-22,-6,20,-14,35,16,2,22);Line(fg,5,-7,-21,-23,-6,-5,6);break;
            case 1:
                Arc(fg,4.5f,20,-77,284);Poly(gold,-23,-2,-32,-19,-10,-15);Star(gold,0,0,10);break;
            case 2:
                Ring(fg,3.4f,7,7,0,-23);
                Poly(fg,-22,-10,0,-23,22,-10);
                Line(fg,4,-15,-8,-11,15,11,15,15,-8);
                Line(fg,4,-14,21,14,21);Gem(fg,0,25,4);Star(rust,0,2,11);break;
            case 3: Local(3,2,0,()=>Boat(true),.44f);break;
            case 4: case 5:
                Disc(fg,-14,14,8);Disc(fg,13,7,8);
                Line(fg,4,-8,14,-8,-15,19,-21,19,6);
                Line(gold,4,-7,-9,19,-15);
                if(id==5){Line(ink,10,-21,-21,21,21);Line(red,5,-21,-21,21,21);}break;
            case 6:
                Ring(fg,4,11);Ring(gold,3,22);Repeat(6,i=>Line(fg,3,0,-11,18,-12));break;
            case 7:
                Line(fg,3.6f,-23,-14,-7,-21,8,-14,24,-21,24,14,8,21,-7,14,-23,21,-23,-14);
                Line(gold,3,-7,-21,-7,14);Line(gold,3,8,-14,8,21);break;
            case 8: case 9:
                Line(fg,4,-24,11,-24,-6,24,-6,24,11);
                Curl(fg,4,-15,11,-15,-6,15,-6,15,11);
                Curl(hue,4,-21,18,-9,10,9,26,21,17);
                Line(hue,4,-11,-14,0,-23,11,-14);break;
            case 10: Line(ivory,4,-10,-19,10,0,-10,19);break;
            case 11: Star(gold,0,0,32);Local(0,0,45,()=>Star(ivory,0,0,21));Disc(ink,0,0,5);break;
        }
    }
    void Ornament(int type)
    {
        if(type<2)
        {
            for(int i=0;i<4;i++)
            {
                string col=i==0?ink:i==1?gold:i==2?(type==0?blue:"F4BC60"):type==0?"112B42":ivory;
                float d=3-i*1.6f,h=28+d;
                Poly(col,-121-d,0,-103-d,-14,-97-d,-h,-19,-h,0,-h-4,19,-h,97+d,-h,103+d,-14,121+d,0,
                    103+d,14,97+d,h,19,h,0,h+4,-19,h,-97-d,h,-103-d,14);
            }
            Repeat(2,i=>{Gem(type==0?gold:rust,99,0,5);Disc(type==0?ivory:ink,89,0,1.5f);});
        }
        if(type==2)
        {
            Star(ivory,0,0,11);
            Repeat(2,i=>{
                Poly(gold,14,0,38,-.98f,123,0,38,.98f);
                Gem(gold,26,0,3);
                Curl(gold,.8f,34,0,64,-12,71,7,103,0);
                Disc(gold,112,0,1.8f);
            });
        }
    }
    void Halo()
    {
        Repeat(96,i=>{Line(i%4==0?ivory:gold,.9f,0,-137,0,-(i%4==0?166:i%2==0?145:142));});
        Ring(gold,1,129);Ring(gold,.9f,135);Ring(gold,.9f,159);
        Repeat(8,i=>{
            Gem(gold,0,-158,6);Gem(ink,0,-158,4);Star(bright,0,-158,4);
            Curl(gold,1.2f,0,-160,18,-145,55,-129,111,-113);
            Curl(ivory,1.2f,0,-160,23,-127,74,-112,111,-113);
        });
    }
    // Tapered, broken brush arcs, built from thin overlapping radial wedges.
    void Splash()
    {
        for(int j=0;j<3;j++)
        {
            int sweep=j==0?116:j==1?97:62;
            for(int i=0;i<sweep;i++)
            {
                float thickness=(float)(Sin(PI*i/sweep)*9)+.8f;
                Local(0,0,(j==0?0:j==1?124:256)+i,()=>Poly("FFFFFF",-1,-95,3,-95,3,-95+thickness,-1,-95+thickness));
            }
        }
        Repeat(12,i=>{if(i%3!=0) Poly("FFFFFF",-2,-102,2,-102,0,-(i%2==0?123:112));});
    }
    void Helm()
    {
        Repeat(8,i=>{
            Line(ink,10,0,-93,0,-119);Line(gold,6,0,-94,0,-116);
            Disc(ink,0,-117,7);Disc(red,0,-117,4);
        });
        Ring(ink,17,94);
        Ring(gold,12,94);
        Ring(blue,9,94);
        Repeat(64,i=>Line(i%4==0?bright:gold,i%4==0?2.7f:1.2f,0,-98,0,i%4==0?-90:-94));
        Repeat(8,i=>{Gem(ink,0,-94,8);Gem(gold,0,-94,5.5f);Gem(teal,0,-94,3);});
        Ring(ink,3,79); Ring(ivory,1.5f,79);
    }
    public static void Build(string path)
    {
        using(var a=new Bitmap(2048,2048,PixelFormat.Format32bppArgb))
        using(var canvas=Graphics.FromImage(a))
        {
            var e=new Engraver(canvas);
            for(int i=0;i<4;i++) e.Local(256+i*512,256,0,()=>e.Seal(i),2);
            for(int i=0;i<16;i++) e.Local(128+i%8*256,640+i/8*256,0,()=>e.Tool(i),2);
            for(int i=0;i<3;i++) e.Local(256+i*512,1152,0,()=>e.Ornament(i),2);
            e.Local(384,1664,0,e.Halo,2);
            e.Local(1792,1536,0,e.Splash,2);
            e.Local(1664,1152,0,e.Helm);
            e.Local(1792,1920,0,()=>{
                e.Poly("FFFFFF",-117,-18,111,-25,92,-8,125,0,87,7,82,23,-117,19,-96,4);
            },2);
            // Gradient ink wash for relief under text. The tint is supplied by the chapter.
            for(int j=0;j<768;j++)for(int i=0;i<768;i++) {
                double u=i/767.0,v=j/767.0;
                double x=Max(0,1-u*u-v*v);
                a.SetPixel(i+768,j+1280,Color.FromArgb((int)(255*x*x*x),255,255,255));
            }
            a.Save(path,ImageFormat.Png);
        }
    }
}
