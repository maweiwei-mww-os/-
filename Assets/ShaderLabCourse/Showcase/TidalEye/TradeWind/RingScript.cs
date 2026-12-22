using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase
{
    // Two lines, written from the outside and the inside. Black Speech uses
    // a vowel over the NEXT consonant, a bar for pre-nasalization and two
    // right curls for long u. See https://at.boktypografen.se/teng_general_black_speech.htm
    // This is a small original pen alphabet for these lines, not a general typesetter.
    internal sealed class RingScript
    {
        internal const string Outer="Ash nazg durbatulûk, ash nazg gimbatul";
        internal const string Inner="Ash nazg thrakatulûk, agh burzum-ishi krimpatul";

        // S/G = extended sh/gh, Z = inverted esse, R = rómen, H = súle.
        // A capital vowel doubles the curl. A bar belongs to the base below it.
        const string AshNazg="Sa n Za g ";
        const string First=AshNazg+"d ru b ta lu kU : "+AshNazg+"g bi- ta lu :";
        const string Second=AshNazg+"H R ka ta lu kU : Ga b ru z mu Si |i k R pi- ta lu :";

        const int Width=2048,Height=256;
        readonly byte[] pixels=new byte[Width*Height];
        float scale,left,mid;

        internal static Texture2D Create()
        {
            var script=new RingScript();
            script.Write(First,64);
            script.Write(Second,192);
            var texture=new Texture2D(Width,Height,TextureFormat.R8,true,true)
            {
                name="Black Speech / outer and inner arcs",hideFlags=HideFlags.HideAndDontSave,
                filterMode=FilterMode.Trilinear,wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp
            };
            texture.SetPixelData(script.pixels,0);
            texture.Apply(true,true);
            return texture;
        }

        static float Advance(char ch)
        {
            switch(ch)
            {
                case 'G': case 'g': case 'd': case 'b': case 'n': case 'm':return 1.31f;
                case '|':return .48f;
                case ':':return 1.05f;
                case 'l':case 'R':return 1.08f;
                default:return .94f;
            }
        }
        void Write(string text,float y)
        {
            string[] run=text.Split(' ');
            float length=0;
            foreach(string syllable in run)length+=Advance(syllable[0]);
            left=0;mid=y;scale=Width/length;
            foreach(string syllable in run)
            {
                char ch=syllable[0];
                float w=Advance(ch);
                Letter(ch,w);
                if(syllable.Length>1)Mark(syllable[1],w*.49f,syllable.Length==3);
                left+=w*scale;
            }
        }

        // The nib writes in a sheared local frame. The same stem and bows
        // build a whole series, preserving the contrast between the letters.
        void Letter(char ch,float w)
        {
            if(ch==':'){Dot(.48f,.16f);Dot(.48f,-.15f);return;}
            if(ch=='Z' || ch=='z')
            {
                float s=ch=='z'?1:-1;
                Pen(0,-.07f*s,.60f,1.36f*s,1.08f,.34f*s,.57f,.06f*s);
                Pen(.57f,.06f*s,-.31f,-.32f*s,.46f,-.64f*s,.95f,.13f*s);
                Pen(.40f,.18f*s,.31f,.71f*s,.93f,.99f*s,1,.99f*s,.041f);
                return;
            }
            if(ch=='l')
            {
                Pen(-.04f,.21f,.16f,.31f,.54f,.28f,.96f,.25f,.052f);
                Pen(.91f,.26f,1.10f,-.84f,-.31f,-1.05f,.18f,-.07f);
                Pen(.18f,-.07f,.38f,.19f,.85f,-.42f,1.08f,-.20f,.043f);
                return;
            }
            if(ch=='R')
            {
                Pen(.0f,.32f,.34f,-.72f,.91f,.04f,.88f,.39f);
                Pen(.88f,.39f,.66f,.33f,.53f,-1.31f,.06f,-.79f);
                Pen(.06f,-.79f,-.18f,-.49f,.59f,-.06f,1.11f,-.27f,.04f);
                return;
            }
            bool mirror=ch=='k'||ch=='g'||ch=='S'||ch=='G';
            bool raised=ch=='H'||ch=='G'||ch=='S';
            bool shortStem=ch=='n'||ch=='m'||ch=='r'||ch=='H';
            bool closed=ch=='k'||ch=='g'||ch=='G'||ch=='b'||ch=='p'||ch=='m';
            int count=w>1.2f?2:1;
            float side=mirror?-1:1;
            float x=mirror?w-.18f:.16f;
            float top=raised?.91f:.30f,bottom=shortStem?-.26f:-.91f;
            Pen(x-.14f,top-.08f,x+.18f,top+.35f,x-.13f,bottom+.14f,x+.09f,bottom,.070f);
            if(ch=='|')return;
            float span=(w-.37f)/count;
            for(int i=0;i<count;i++)
            {
                float a=x+side*i*span,b=a+side*span;
                float s=mirror?-1:1;
                Pen(a,.03f*s,a+.09f*side,.42f*s,b+.10f*side,.40f*s,b,-.18f*s);
                Pen(b,-.18f*s,b-.02f*side,-.23f*s,b-.09f*side,-.25f*s,b-.14f*side,-.27f*s,.043f);
            }
            if(closed)
                Pen(x,-.246f*side,x+.22f*side,-.29f*side,x+side*span*count,-.25f*side,x+side*(span*count+.11f),-.16f*side,.045f);
        }
        void Mark(char ch,float x,bool nasal)
        {
            if(nasal)Pen(x-.45f,.47f,x-.26f,.59f,x+.18f,.38f,x+.43f,.5f,.048f);
            float y=nasal?.79f:.57f;
            if(ch=='a'){Dot(x-.155f,y);Dot(x+.155f,y);Dot(x,y+.22f);}
            if(ch=='i')Dot(x,y);
            if(ch=='u'||ch=='U')
            {
                Curl(ch=='U'?x-.132f:x);
                if(ch=='U')Curl(x+.132f);
            }
        }
        void Curl(float x)
        {
            Pen(x+.15f,.81f,x-.21f,.94f,x-.26f,.51f,x+.12f,.46f,.057f);
        }
        void Dot(float x,float y)=>Stamp(x,y,4.2f);
        void Pen(float a,float b,float c,float d,float e,float f,float g,float h,float size=.061f)
        {
            for(int i=0;i<=112;i++)
            {
                float u=i/112f,v=1-u;
                float x=a*v*v*v+3*c*v*v*u+3*e*v*u*u+g*u*u*u;
                float y=b*v*v*v+3*d*v*v*u+3*f*v*u*u+h*u*u*u;
                Stamp(x,y,53*size*(.28f+3.30f*u*v));
            }
        }
        void Stamp(float x,float y,float radius)
        {
            float cx=left+scale*(x+.31f*y),cy=mid+53*y;
            int r=CeilToInt(radius+.5f);
            for(int j=(int)cy-r;j<=(int)cy+r;j++)
            for(int i=(int)cx-r;i<=(int)cx+r;i++)
            {
                float a=i-cx,b=j-cy;
                int p=j*Width+(i&(Width-1));
                if((uint)p>=pixels.Length)continue;
                float coverage=Clamp01(radius+.5f-Sqrt(a*a+b*b));
                pixels[p]=(byte)Max(pixels[p],RoundToInt(coverage*255));
            }
        }
    }
}
