Shader "Hidden/TradeWind/InkFilm"
{
    Properties { _MainTex ("Print",2D)="white"{} }
    SubShader
    {
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            sampler2D _MainTex;
            float _Glyph;
            struct A { float4 p:POSITION; float4 c:COLOR; float2 t:TEXCOORD0; };
            struct B { float4 p:SV_POSITION; float4 c:COLOR; float2 t:TEXCOORD0; };
            B v(A i){
                B o;
                o.p=float4(i.p.xy*float2(2./1920.,2./1080.)+float2(-1.,-1.),.5,1.);
                o.c=i.c; o.t=i.t;
                return o;
            }
            float4 f(B i):SV_Target
            {
                float4 c=tex2D(_MainTex,i.t);
                return i.c*float4(lerp(c.rgb,1.,_Glyph),c.a);
            }
            ENDHLSL
        }
    }
}
