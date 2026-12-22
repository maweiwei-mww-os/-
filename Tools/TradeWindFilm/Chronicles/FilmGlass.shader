Shader "Hidden/ChronicleGlass"
{
    SubShader
    {
        Cull Off ZTest Always ZWrite Off
        HLSLINCLUDE
        #include "UnityCG.cginc"
        #pragma target 4.0
        struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
        V vert(float2 uv:TEXCOORD0)
        {
            V o;
            o.uv=uv;
            o.pos=float4((uv*2.-1.)*float2(1,-1),0.,1.);
            return o;
        }
        sampler2D _Main, _Next, _L, _R, _LL, _RR, _Title, _Glow;
        float4 _Edit; // time, dissolve, exposure, warm particulate intensity
        float4 _Words; // centre, width in screen heights, opacity
        float4 _Fan; // near and far opacities, horizontal tracking, background falloff
        float4 plate(sampler2D tex, float2 uv)
        {
            float4 c=tex2D(tex,uv);
            #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb=LinearToGammaSpace(c.rgb);
            #endif
            return c;
        }
        float4 outputColour(float3 c)
        {
            c=saturate(c);
            #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(c);
            #endif
            return float4(c,1);
        }
        float randomAt(float2 p)
        {
            float3 n=frac(p.xyx*float3(.1031,.103,.0973));
            n+=dot(n,n.yzx+33.33);
            return frac((n.x+n.y)*n.z);
        }
        float motes(float2 p,float time,float density,float radius,float speed)
        {
            float2 s=p*density+time*speed*float2(.21,-.52);
            float2 id=floor(s);
            float a=randomAt(id), b=randomAt(id+2.64);
            float2 q=frac(s)-.23-.54*float2(a,b)
                     +.128*float2(cos(time*.8+6.*a),sin(time*.61+13.*b));
            float r=dot(q,q)/(radius*radius);
            return smoothstep(.52,.95,a)*(.54+.46*sin(b*32.+time*(.54+a)))*
                   (exp2(-r)+.115*exp2(-r*.12));
        }
        // Recessed cards are independent game renders, never cropped screenshots.
        float3 layer(float3 under,float4 card,float strength,float light)
        {
            return lerp(under,card.rgb*light,card.a*strength);
        }
        float4 compose(V i):SV_Target
        {
            float2 uv=i.uv;
            float2 p=(uv-.5)*float2(1.777778,1.);
            float t=_Edit.x;
            float4 centre=plate(_Main,uv);
            float3 c=centre.rgb;
            if(_Fan.x>0.)
            {
                float k=1.-centre.a;
                float3 behind=c;
                if(_Fan.y>0.)
                {
                    behind=layer(behind,plate(_LL,uv),_Fan.y,.58);
                    behind=layer(behind,plate(_RR,uv),_Fan.y,.58);
                }
                behind=layer(behind,plate(_L,uv),_Fan.x,.82);
                behind=layer(behind,plate(_R,uv),_Fan.x,.82);
                c=lerp(c,behind,k*(.64+.36*smoothstep(.24,.50,abs(p.x-_Fan.z))));
            }
            if(_Edit.y>0.)c=lerp(c,plate(_Next,uv).rgb,_Edit.y);
            float paper=centre.a*(1.-_Edit.y);
            float vignette=smoothstep(.17,1.13,length(p*float2(.95,1.23)));
            c*=1.-vignette*(.27-.17*paper);
            if(_Words.w>0.)
            {
                float2 offset=(p-_Words.xy)/_Words.z;
                float2 st=offset*float2(1.,8./3.)+.5;
                float cover=exp2(-dot(offset*float2(1.92,3.18),offset*float2(1.92,3.18)));
                c*=1.-.73*cover*_Words.w;
                float4 ink=plate(_Title,st);
                float glint=p.x+.26*p.y+1.08-.30*fmod(t,9.);
                ink.rgb+=exp2(-glint*glint*74.)*float3(.23,.24,.24);
                c=lerp(c,ink.rgb,_Words.w*ink.a*step(max(abs(st.x-.5),abs(st.y-.5)),.5));
            }
            float dust=motes(p,t,13.,.012,1.2)+.33*motes(p+.43,t,5.,.019,.59);
            float bokeh=motes(p-2.6,t*.73,3.4,.045,.55);
            float3 tint=lerp(float3(.79,.84,1.),float3(1.,.58,.23),_Edit.w);
            c+=(1.-saturate(c))*(dust*.65+.14*bokeh)*tint*(1.-.91*paper)*(.61+.48*_Edit.w);
            return outputColour(c);
        }
        float4 down(V i):SV_Target
        {
            float2 d=float2(1./1920.,1./1080.)*1.35;
            float3 sum=plate(_Main,i.uv+d).rgb+plate(_Main,i.uv-d).rgb+
                       plate(_Main,i.uv+float2(d.x,-d.y)).rgb+plate(_Main,i.uv+float2(-d.x,d.y)).rgb;
            return float4(max(0.,sum*.25-.55)*2.,1.);
        }
        float4 finish(V i):SV_Target
        {
            float3 c=plate(_Main,i.uv).rgb;
            float3 bloom=0.;
            [unroll] for(int j=0;j<12;j++)
            {
                float a=j*2.4;
                float2 st=i.uv+float2(cos(a)*.5625,sin(a))*(.0036+j*.00196);
                bloom+=tex2D(_Glow,st).rgb;
            }
            c+=bloom*(1.-c)*float3(.023,.018,.016);
            float grain=randomAt(i.pos.xy+floor(_Edit.x*30.)*float2(.12,9.17))-.5;
            c+=grain*.012;
            return outputColour(c*_Edit.z);
        }
        ENDHLSL
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment compose
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment down
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment finish
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment shutter
            float4 shutter(V i):SV_Target
            {
                return .25*(tex2D(_Main,i.uv)+tex2D(_L,i.uv)+tex2D(_R,i.uv)+tex2D(_Next,i.uv));
            }
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment steady
            float4 steady(V i):SV_Target
            {
                float4 c=plate(_Main,i.uv);
                if(_Edit.y>0.)c.rgb=lerp(c.rgb,plate(_Next,i.uv).rgb,_Edit.y*(1.-c.a));
                return outputColour(c.rgb*_Edit.z);
            }
            ENDHLSL
        }
    }
}
