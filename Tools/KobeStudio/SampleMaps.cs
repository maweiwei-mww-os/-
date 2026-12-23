// Offline material sampling tool for the look development project.
// Input images remain in tmp. Outputs encode material-space measurements, not camera frames.
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using KobeStudio;


internal sealed class SampleMaps
{
    readonly string source, output;
    readonly int id;
    readonly Planform plan;
    const int W=1280, H=512;
    sealed class ImageData
    {
        public readonly int n;
        readonly byte[] p;
        public ImageData(string path)
        {
            using(var pic=new Bitmap(path))
            {
                n=pic.Width;
                if(pic.Height!=n) throw new InvalidDataException(path);
                var bits=pic.LockBits(new Rectangle(0,0,n,n),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                p=new byte[n*n*4];
                Marshal.Copy(bits.Scan0,p,0,p.Length);
                pic.UnlockBits(bits);
            }
        }
        public Color At(float x,float y)
        {
            int u=(int)Math.Max(0,Math.Min(n-2,x)),v=(int)Math.Max(0,Math.Min(n-2,y));
            int a=(u+n*v)*4,b=a+4,c=a+4*n,d=c+4;
            float dx=x-u,dy=y-v;
            int blue=Channel(a,b,c,d,dx,dy);
            return Color.FromArgb(Channel(a+2,b+2,c+2,d+2,dx,dy),Channel(a+1,b+1,c+1,d+1,dx,dy),blue);
        }
        int Channel(int a,int b,int c,int d,float x,float y)
        {
            return Byte((p[a]*(1-x)+p[b]*x)*(1-y)+(p[c]*(1-x)+p[d]*x)*y);
        }
    }
    static int Byte(float v) {return (int)Math.Max(0,Math.Min(255,v+.5f));}
    static float Fade(float a,float b,float v){return Math.Min(1,Math.Max(0,(v-a)/(b-a)));}
    static float Level(Color a){return .32f*a.R+.44f*a.G+.24f*a.B;}
    SampleMaps(int model,string root,string target)
    {
        id=model; source=root; output=target;
        plan=new Planform(id);
    }
    ImageData Load(int num){ return new ImageData(Path.Combine(source,id+"-"+num+".jpg")); }
    void Save(string name,int w,int h,Func<float,float,Color> sample)
    {
        var pixels=new byte[w*h*4];
        for(int j=0;j<h;j++) for(int i=0;i<w;i++)
        {
            Color c=sample((i+.5f)/w,(j+.5f)/h);
            int k=((h-1-j)*w+i)*4;
            pixels[k]=c.B;pixels[k+1]=c.G;pixels[k+2]=c.R;pixels[k+3]=c.A;
        }
        using(var result=new Bitmap(w,h,PixelFormat.Format32bppArgb))
        {
            var bits=result.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
            Marshal.Copy(pixels,0,bits.Scan0,pixels.Length);
            result.UnlockBits(bits);
            result.Save(Path.Combine(output,name+id+".bytes"),ImageFormat.Png);
        }
    }

    void Tread()
    {
        ImageData photo=Load(id==5?7:1);
        // Project each outsole onto a rectangular parameterization. Both edges
        // follow the measured perimeter, not an ellipse or the edge of the image.
        Save("Tread",W,H,(u,v)=>{
            float x=plan.Toe+plan.Span*(.0025f+.995f*u);
            float width=plan.Width(u);
            float y=plan.Mid+plan.Span*(plan.Center(u)+width*(v*2-1)*.972f);
            float d=plan.Span*.0049f;
            Color c=photo.At(x,y);
            float local=Level(c);
            float avg=(Level(photo.At(x-d,y))+Level(photo.At(x+d,y))+Level(photo.At(x,y-d))+Level(photo.At(x,y+d)))*.25f;
            float high=(local-avg)/(avg+21);
            float edge=Fade(.006f,.042f,Math.Min(v,1-v))*Fade(0,.023f,Math.Min(u,1-u));
            float h=high*(id==6?4.9f:id==4?3.7f:2.32f);
            if(id==6) h+=(c.G-47)*.011f;
            if(id==5 && c.R>96)h+=(c.R-185)*.009f;
            float gain=id==5?1.09f:1.025f;
            if(id==4 && u>.43f && u<.7f && v>.7f)gain*=.94f;
            return Color.FromArgb(Byte(128+110*h*edge),Byte(c.R*gain),Byte(c.G*gain),Byte(c.B*gain));
        });
    }

    void Heel()
    {
        var photo=Load(id==5?5:4);
        float cx=id==4?946:id==5?718:501;
        float floor=id==4?1105:id==5?829:1106;
        float size=id==5?875:1194;
        Save("Rear",512,640,(u,v)=>{
            float y=v*.5f,z=(u-.5f)*.4f;
            Color c=photo.At(cx+z*size,floor-y*size);
            float ink;
            if(id==4) ink=Fade(.054f,.067f,z)*Fade(.144f,.121f,z)*Fade(.123f,.132f,y)*Fade(.181f,.17f,y)*Fade(70,156,c.G);
            else if(id==5) ink=Fade(.094f,.076f,Math.Abs(z))*Fade(.129f,.147f,y)*Fade(.205f,.196f,y)*Fade(168,69,c.R);
            else ink=Fade(.091f,.067f,Math.Abs(z))*Fade(.128f,.14f,y)*Fade(.203f,.191f,y)*Fade(46,133,c.G);
            // Preserve a local patch of heel material around the emboss.
            if(Math.Abs(z)>.157f || y<.083f || y>.324f) return Color.Transparent;
            return Color.FromArgb(Byte(255*ink),c);
        });
    }

    void Shell()
    {
        var outer=Load(id==5?1:0);
        var inner=Load(2);
        Save("Panel",W,W,(u,v)=>{
            bool medial=v>=.5f;
            float h=medial?v-.5f:v;
            if(h<.058f||h>.398f||u<.011f||u>.982f)return Color.Transparent;
            float width=id==5?880:id==4&&medial?1168:1175;
            float x=medial?(id==5?979:1308)-u*width:(id==5?100:130)+u*width;
            float y=(id==5?830:id==6?1106:1104)-h*width;
            var image=medial?inner:outer;
            Color c=image.At(x,y);
            // Mask out free-standing lace strands, lining, background and the sole.
            float a=Fade(.05f,.15f,u)*Fade(.98f,.89f,u);
            if(id==4)
            {
                if(c.G>186 && c.B-c.R<28 && (h>.217f||u<.402f))a=0;
                if(c.R>c.B+15 && (u<.42f||h>.235f)) a=0;
                if(c.R>218&&c.G>219&&c.B>215 && (u>.85f||h>.26f||h<.099f)) a=0;
            }
            if(id==5 && (c.R>120 && h>.25f || c.R>204&&c.B>185)) a=0;
            if(id==6 && (c.G>c.R-10&&c.G>132 || c.G>196&&c.B>196))a=0;
            // The alpha mask is specific to each material. It also prevents
            // bottom and eyestay transitions being applied a second time.
            return a<.01f?Color.Transparent:Color.FromArgb(Byte(a*255),c);
        });
        // Wrap the two sidewalls independently. The patterned insert, molded
        // lettering and color breaks never share coordinates with the tread.
        Save("Rubber",1536,640,(u,v)=>{
            bool medial=v>=.5f;
            float h=(medial?v-.5f:v)*.42f;
            float width=id==5?880:1175;
            float x=medial?(id==5?979:1308)-u*width:(id==5?100:130)+u*width;
            float y=(id==5?830:id==6?1106:1104)-h*width;
            ImageData img=medial?inner:outer;
            Color c=img.At(x,y);
            float local=Level(c);
            float r=width*.004f;
            float ambient=.25f*(Level(img.At(x-r,y))+Level(img.At(x+r,y))+Level(img.At(x,y-r))+Level(img.At(x,y+r)));
            float high=(local-ambient)/(35+ambient);
            bool paper=c.R>223 && c.G>223 && c.B>223;
            if(paper||h<.003f||u<.002f||u>.998f)return Color.FromArgb(0,0,0,0);
            return Color.FromArgb(Math.Max(1,Byte(128+446*high)),c);
        });
        var top=Load(3);
        Save("Deck",W,H,(u,v)=>{
            float tr=id==5?882:1182;
            // Sample the shoe facing the same direction as the modeled foot.
            // In image space the lateral border is on the right of the photo.
            float center=id==4?914+14*u:id==5?684+6*u:914+8*u;
            float x=center-(plan.Center(u)+(v-.5f)*2*plan.Width(u)*.965f)*tr;
            float y=(id==5?980:1310)-tr*u;
            Color c=top.At(x,y);
            if(u>.247f&&u<.72f || u>.943f || u<.015f)return Color.Transparent;
            if(u<.31f && (c.R>210&&c.G>203&&c.B>199||c.G>c.R+24&&id==6))return Color.Transparent;
            if(u>.7f && Math.Abs(v-.5f)>.315f)return Color.Transparent;
            if(u>.75f && c.R>218 && c.G>218 && c.B>218)return Color.Transparent;
            return c;
        });
    }
    static void Main(string[] args)
    {
        Directory.CreateDirectory(args[1]);
        for(int id=4;id<=6;id++)
        {
            var sampler=new SampleMaps(id,args[0],args[1]);
            sampler.Tread();
            sampler.Heel();
            sampler.Shell();
            Console.WriteLine("Material batch complete: "+id);
        }
    }
}
