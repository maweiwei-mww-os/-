Shader "ShaderLabCourse/Showcase/Starfoil"
{
    Properties
    {
        _Artwork ("Front print",2D) = "white" {}
        _Reverse ("Engraved back",2D) = "black" {}
        _Landscape ("Realm",2D) = "black" {}
        _Passage ("Turn",Range(0,1)) = 0
        _Relic ("Artifact print",Float) = 0
        _Kindle ("Fire",Range(0,1)) = 0
        _MoveSpeed ("Foil flow (UV / second)",Vector) = (.08,.03,0,0)
        _GlintPeriod ("Gilt sweep (seconds)",Range(2,9)) = 4.2
        [HideInInspector] _GlintOffset ("Gilt phase (cycles)",Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Background" }
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            sampler2D _Artwork, _Reverse, _Landscape;
            float _Relic, _Kindle, _Passage;
            float4 _MoveSpeed;
            float4x4 _ViewToCard;
            float4 _CardView; // aspect, magnification, time, foil
            float4 _CardTouch;
            sampler2D _Script;
            float _Read;
            float _Postcard;
            struct Varyings {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
            float coin(float2 p)
            {
                float3 n=frac(p.xyx*float3(.1031,.1030,.0973));
                n+=dot(n,n.yzx+33.33);
                return frac((n.x+n.y)*n.z);
            }
            float soft(float x){return exp2(-x*x);}
            float cloud(float2 p)
            {
                float2 id=floor(p), f=frac(p);
                f=f*f*(3.-2.*f);
                return lerp(lerp(coin(id),coin(id+float2(1,0)),f.x),
                            lerp(coin(id+float2(0,1)),coin(id+1.),f.x),f.y);
            }

            Varyings realmVert(float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.uv=uv;
                o.pos=float4(uv*2.-1.,UNITY_NEAR_CLIP_VALUE,1.);
                #if UNITY_UV_STARTS_AT_TOP
                    o.pos.y=-o.pos.y;
                #endif
                return o;
            }
        ENDHLSL

        Pass
        {
            Name "Collector print"
            Cull Off ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma fragment frag
            static const float2 cardSize=float2(5./7.,1.);
            static const float cardDepth=.0055;
            static const float corner=.059;

            Varyings vert(float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.pos=float4((uv*2.-1.)*float2(1.,_Postcard>.5?-1.:_ProjectionParams.x),UNITY_NEAR_CLIP_VALUE,1.);
                o.uv=uv;
                return o;
            }
            float distCard(float2 p)
            {
                float2 q=abs(p)-cardSize+corner;
                return length(max(0.,q))+min(max(q.x,q.y),0.)-corner;
            }
            float3 spectrumAt(float h)
            {
                float3 bands=.5+.5*cos(TWO_PI*(h+float3(0.,-.33333,.33333)));
                return .055+.945*bands*bands;
            }
            // A low-contrast velvet field with defocused glints, behind the print.
            float3 studio(float2 uv,float2 px,float2 tilt)
            {
                float3 col=float3(.015,.025,.069);
                float2 p=uv+float2(.45,-.34)+tilt*.13;
                col+=float3(.068,.24,.31)*exp2(-dot(p,p)*1.55);
                p=uv-float2(.56,-.30)+tilt*.1;
                col+=float3(.22,.117,.27)*exp2(-dot(p,p)*2.55);
                p=uv+float2(.77,.57);
                col+=float3(.04,.052,.141)*exp2(-dot(p,p)*5.);
                float2 st=uv*8.4+tilt*.18;
                float2 tile=floor(st);
                float2 d=frac(st)-.22-.56*float2(coin(tile),coin(tile+1.24));
                float k=coin(tile+8.472);
                float z=length(d);
                float m=coin(tile-2.85);
                float dust=soft(z*lerp(42.,8.,m))*.17+
                    (1.-smoothstep(.055,.16,z))*.056*step(.77,m);
                col+=dust*pow(k,6.)*lerp(float3(.45,.84,1.),float3(1.,.75,.43),m);
                return col+(coin(px)-.5)*.017;
            }

            // Glitter grains have independent facet directions. They are fixed in paper
            // space and light up only when a facet catches the strip light.
            float grains(float2 p,float2 tilt,float density)
            {
                float2 cell=p*density;
                float2 id=floor(cell);
                float u=coin(id), v=coin(id+19.17);
                float2 micro=tilt+float2(u-.5,v-.5)*1.34;
                float spot=exp2(-dot(micro,micro)*63.);
                float2 q=frac(cell)-.5;
                return spot*soft(length(q)*4.8);
            }
            float starbursts(float2 p,float2 tilt)
            {
                float2 grid=p*9.2,id=floor(grid);
                float2 q=abs(frac(grid)-.22-.56*float2(coin(id),coin(id+.374)));
                float2 facet=float2(coin(id+38.74),coin(id-1.87))-.5;
                float2 slope=tilt+facet*1.3;
                float flash=exp2(-dot(slope,slope)*65.);
                float d=length(q);
                float crossLight=soft(q.x*72.)*soft(q.y*5.4)+soft(q.y*70.)*soft(q.x*6.9);
                return flash*(soft(d*16.)+crossLight*.64+soft(d*5.7)*.35);
            }
            // Concentric etching around the moon, breaking into flowing curves
            // near the waves. Keep its fine grooves below the Nyquist limit.
            float emboss(float2 p,float2 tilt)
            {
                float2 r=p-float2(.18,.62);
                float arc=length(r);
                float tide=p.y+.095*sin(p.x*6.+p.y*2.)+.032*sin(12.*p.x-3.*p.y);
                float a=lerp(tide,arc,smoothstep(-.21,.36,p.y));
                float phase=dot(tilt,float2(4.,-2.))+a*26.;
                float groove=a*74.+.68*sin(phase*.45);
                float lineAA=1.-smoothstep(.20,.57,fwidth(groove));
                return (.5+.5*sin(phase))*(.43+.57*lineAA*cos(TWO_PI*groove));
            }
            // The colour comes from the eye direction. Two independent coordinates
            // drive the travelling light pools so the illustration never slides.
            float haloField(float2 p,float2 tilt)
            {
                float2 drift=_MoveSpeed.xy*_CardView.z;
                float2 st=p+drift+tilt*1.46;
                float2 ripple=float2(cloud(st*2.3-drift*4.),cloud(st*3.1+drift*2.+5.32));
                st=(st+.15*(ripple-.5))*float2(1.27,1.04);
                float2 cell=floor(st), q=frac(st);
                float nearest=2.;
                [unroll] for(int i=-1;i<=1;i++)
                [unroll] for(int j=-1;j<=1;j++)
                {
                    float2 n=float2(i,j),id=cell+n;
                    float2 seed=.18+.64*float2(coin(id+23.718),coin(id+71.32));
                    float2 d=n+seed-q;
                    nearest=min(nearest,dot(d,d));
                }
                return .78*exp2(-nearest*30.)+.22*exp2(-nearest*6.);
            }
            float3 facePrint(float2 p,float2 tilt,float3 spectrum,float streak,float light,float edge,float halo)
            {
                float2 uv=p/(2.*cardSize)+.5;
                float3 ink=tex2D(_Artwork,uv).rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    ink=LinearToSRGB(ink);
                #endif
                if(_CardView.w<.5)return ink;
                // Separate warm metallic ink, cool enamel and cream lettering.
                float gold=smoothstep(.11,.35,ink.r-ink.b)*smoothstep(.26,.63,ink.g);
                float blue=smoothstep(.03,.38,ink.b-ink.r);
                float ivory=smoothstep(.61,.86,min(ink.g,ink.r));
                float band=1.-.74*smoothstep(.59,.68,abs(p.y+.08));
                float depth=saturate(.08+.87*blue+.31*gold-.18*ivory);
                float curve=emboss(p,tilt);
                float pix=length(fwidth(p));
                float flakes=grains(p,tilt,94.)*(1.-smoothstep(.005,.013,pix));
                flakes+=.67*grains(p+9.17,tilt,179.)*(1.-smoothstep(.002,.007,pix));
                float bright=starbursts(p,tilt);
                float foil=depth*(.52+.48*band)*(.043+.26*light+.26*curve+.50*halo);
                float shade=.96-.24*smoothstep(0.,.13,edge);
                float3 c=ink*(shade+.025*curve);
                // Subtractive ink over reflective stock, plus a clear dielectric coat.
                c*=1.-foil*(1.-spectrum)*.25;
                c+=(1.-c)*spectrum*foil*.76;
                c+=gold*float3(1.,.77,.29)*(.12*light+.06*streak+.11*curve);
                c+=flakes*lerp(1.,spectrum,.51)*(.16+depth)*(.25+halo+light*.34);
                c+=bright*float3(1.,.976,.85)*(.15+depth)*band;
                c+=streak*(.016+.05*depth)*float3(.85,.92,1.);
                c+=halo*(.17+.60*spectrum)*(.74+.26*light)*(1.-.47*ivory);
                c+=edge*float3(.06,.09,.13);
                return c;
            }

            #include "../../Foundry.hlsl"
            sampler2D _SoftFocus;
            float _GlintPeriod, _GlintOffset;

            // Final clear coat. Keep the grain attached to the print while the
            // reflected strip moves, including on a perfectly stationary card.
            float3 travellingFoil(float3 ink,float2 p,float2 tilt,float margin,float pix)
            {
                float cycle=frac(_CardView.z/max(1.,_GlintPeriod)+_GlintOffset+.19);
                float2 axis=float2(.89,-.456);
                float view=dot(tilt,float2(1.24,-.78))-.16*_CardTouch.z*dot(_CardTouch.xy,axis);
                float grain=cloud(p*10.7);
                float u=dot(p,axis)+view+.046*p.y*p.y+.016*(grain-.5);
                float d=(frac(u/2.36-cycle)-.5)*2.36;
                float broad=soft(d*5.7);
                float narrow=soft(d*23.)+.37*soft((d+.116)*47.);
                float luminance=dot(ink,float3(.25,.63,.12));
                float metal=smoothstep(.14,.66,luminance)+.25*saturate((ink.r-ink.b)*3.);
                float relief=saturate(length(float2(ddx(luminance),ddy(luminance)))*4.);
                float coat=.26+.47*metal+.37*relief+.12*grain;
                float3 gold=float3(1.,.78,.41);
                float3 pearl=lerp(float3(1.,.89,.67),spectrumAt(.095+1.58*d+.18*p.y+.38*view),.62);
                float3 light=coat*(.39*broad*pearl+.26*narrow*float3(1.,.95,.8));

                float2 facet=tilt+.34*float2(sin(TWO_PI*cycle),cos(TWO_PI*cycle));
                float dust=grains(p,facet,88.)*(1.-smoothstep(.004,.011,pix));
                light+=(.06+broad)*(.46*dust+1.6*starbursts(p,facet))*float3(1.,.94,.72);

                // Two moving catches on the bevel. A periodic coordinate wraps
                // across the rounded corners and keeps the gilding continuous.
                float angle=atan2(p.y,p.x/cardSize.x+.00001);
                float arc=sin(.5*(angle+TWO_PI*cycle+view));
                float spark=soft(arc*24.)+.54*soft(arc*7.);
                float chase=soft(cos(.5*(angle+TWO_PI*cycle+view))*12.);
                float edge=soft((margin-.006)*105.);
                float inlay=soft(margin*15.)*(.18+.63*metal+.47*relief);
                light+=gold*(spark+.6*chase+.58*broad)*(edge+inlay);
                return ink+(1.-saturate(ink))*saturate(light*(1.+.24*_Kindle)*(1.-.84*_Read));
            }

            float3 renderCard(float2 uv,float2 px)
            {
                float aspect=_CardView.x;
                float2 screen=(uv-.5)*float2(aspect,1.);
                float2 q=(screen-float2(0.,.015))*2.40*max(1.,.76/aspect)/_CardView.y;
                const float lens=4.4;
                float3x3 basis=(float3x3)_ViewToCard;
                float3 cam=mul(basis,float3(0.,0.,lens));
                float3 ray=mul(basis,float3(q,-lens));
                float3 N=cam/lens;
                float3 bg;
                [branch] if(_Relic>.5)bg=tex2Dlod(_SoftFocus,float4(uv,0.,0.)).rgb;
                else bg=studio(screen*2.,px,N.xy);
                float2 shadow=q+float2(-.055,.086)-N.xy*.07;
                shadow.x/=max(.17,length(N.yz));
                shadow.y/=max(.42,length(N.xz));
                float edgeDistance=distCard(shadow);
                bg*=.44+.56*smoothstep(-.18,.34,edgeDistance);
                if(_Relic>.5)
                {
                    // A diffuse spill from the metal edge, confined to the air behind it.
                    float3 sheen=_Relic<1.5?float3(1.,.53,.21):(_Relic<2.5?float3(.56,.73,1.):
                                  (_Relic<3.5?float3(.35,.93,.83):float3(1.,.66,.28)));
                    float bounce=soft(edgeDistance*5.2)*(.67+.33*sin(2.*q.x+3.1*q.y+_CardView.z*.61));
                    bg+=sheen*bounce*(.065+.049*_Kindle)*abs(N.z);
                    bg+=.004*(coin(px)-.5);
                }

                // Intersect the camera ray with the print's finite thickness.
                // Find the closest point in that segment to the inner round-rect.
                // At grazing angles the front disappears, leaving the paper edge.
                float3 inv=(step(0.,ray)*2.-1.)/max(abs(ray),.000001);
                float3 lower=(-float3(cardSize,cardDepth)-cam)*inv;
                float3 upper=( float3(cardSize,cardDepth)-cam)*inv;
                float3 nearHit=min(lower,upper),farHit=max(lower,upper);
                float first=max(nearHit.x,max(nearHit.y,nearHit.z));
                float last=min(farHit.x,min(farHit.y,farHit.z));
                float aa=length(fwidth(q))*.54;
                if(last<first-aa)return bg;
                float2 atFront=cam.xy+ray.xy*nearHit.z;
                float2 hit=cam.xy+ray.xy*first;
                float2 inner=clamp(hit,corner-cardSize,cardSize-corner);
                float t=clamp(dot(inner-hit,ray.xy)/max(.000001,dot(ray.xy,ray.xy)),0.,max(0.,last-first));
                float solid=1.-smoothstep(-aa,aa,distCard(hit+ray.xy*t));
                float margin=-distCard(atFront);
                float cover=smoothstep(-aa,aa,margin);
                float3 rim=lerp(float3(.19,.24,.32),float3(.82,.79,.67),.5+.5*sin(570.*(cam.z+ray.z*first)));
                if(cover<.001)return lerp(bg,rim,solid);

                bool front=cam.z>0.;
                float2 p=atFront*float2(front?1.:-1.,1.);
                float side=1.-abs(N.z);
                float2 tilt=N.xy*float2(front?1.:-1.,1.);
                float2 angle=tilt-p/lens;
                float2 key=angle+float2(.065,-.049);
                float u=dot(key,float2(.87,.49));
                float v=dot(key,float2(-.49,.87));
                float stripe=soft(u*7.9)*soft(v*2.2);
                float light=.83*soft(u*3.7)*soft(v*1.64)+.53*soft((u-.46)*8.)+.53*soft((u+.44)*8.);
                float3 spectrum=spectrumAt(.065+2.13*angle.x+.31*angle.y+.032*sin(12.*v));
                float pix=max(.0002,length(fwidth(p))*.67);
                float halo=0.;
                float3 col;
                if(_Relic>.5 || !front)
                {
                    col=giltPrint(p,ray,tilt,margin,pix,spectrum,light,front);
                    float3 trim=lerp(float3(.105,.077,.057),float3(.92,.744,.431),
                        saturate(.33+.32*cos(4.*p.y+2.8*p.x-9.*u)+.31*light));
                    trim+=soft((margin-.004)*610.)*float3(.47,.39,.23);
                    col=lerp(trim,col,smoothstep(.012-aa,.012+aa,margin));
                    if(_Relic>.5 && _CardView.w>.5)
                        col=travellingFoil(col,p,tilt,margin,pix);
                    return lerp(bg,lerp(rim,col,cover),max(cover,solid));
                }
                halo=_CardView.w*haloField(p,tilt);
                col=facePrint(p,tilt,spectrum,stripe,light,side,halo);
                // Metallic trapping, a pair of hairlines, then the cut bevel.
                float tint=.43+.32*cos(5.*p.y+3.*p.x-8.*u)+.17*cos(10.*p.x-6.*v);
                float3 metal=lerp(float3(.25,.28,.37),float3(1.,.98,.85),saturate(tint+.23*light));
                metal=lerp(metal,spectrum,.40*light*_CardView.w);
                metal+=halo*(.24+.62*spectrum);
                metal+=.48*stripe+.38*soft((margin-.004)*635.);
                metal*=1.-.49*soft((margin-.017)*770.);
                col=lerp(metal,col,smoothstep(.023-aa,.023+aa,margin));
                return lerp(bg,lerp(rim,col,cover),max(cover,solid));
            }
            float4 frag(Varyings i):SV_Target
            {
                float3 rgb=saturate(renderCard(i.uv,i.pos.xy));
                if(_Read>.5)
                {
                    float plate=1.-smoothstep(.15,.26,i.uv.y)+smoothstep(.86,.99,i.uv.y);
                    rgb=lerp(rgb,float3(.029,.018,.014),plate*.98);
                    rgb+=float3(.62,.38,.16)*soft((i.uv.y-.138)*830.)*soft((i.uv.x-.5)*6.);
                }
                if(_Passage>0.)
                {
                    float feather=cloud(i.uv*float2(6.,4.)+_CardView.z*.19);
                    float veil=smoothstep(.14,1.,_Passage+(feather-.5)*.49*(1.-_Passage));
                    float3 fire=float3(1.,.72,.36)*soft((i.uv.x-.5)*6.)*.46;
                    rgb=lerp(rgb,float3(.041,.025,.020)+fire*(.44+feather),veil);
                }
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    rgb=SRGBToLinear(rgb);
                #endif
                return float4(rgb,1.);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Landscape and weather"
            Tags { "LightMode"="TradeWindLandscape" }
            Cull Off ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex realmVert
            #pragma fragment drawLandscape
            #include "../../Realms.hlsl"
            float4 drawLandscape(Varyings i):SV_Target
            {
                float2 screen=(i.uv*2.-1.)*float2(_CardView.x,1.);
                float2 tilt=mul((float3x3)_ViewToCard,float3(0.,0.,1.)).xy;
                return float4(realmLight(screen,tilt),1.);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Separable Gaussian"
            Tags { "LightMode"="TradeWindDefocus" }
            Cull Off ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex realmVert
            #pragma fragment gaussian
            sampler2D _BlurSource;
            float2 _BlurAxis;

            float3 pairAt(float2 uv,float offset)
            {
                float2 d=offset*_BlurAxis;
                return tex2D(_BlurSource,uv+d).rgb+tex2D(_BlurSource,uv-d).rgb;
            }
            float4 gaussian(Varyings i):SV_Target
            {
                // Normalized 17-tap kernel, sigma 2.85. Each off-centre bilinear
                // lookup combines two adjacent samples at their weighted mean.
                float2 uv=i.uv;
                float3 c=tex2D(_BlurSource,uv).rgb*.14036147;
                c+=pairAt(uv,1.453963)*.24170830;
                c+=pairAt(uv,3.393911)*.13307766;
                c+=pairAt(uv,5.336902)*.04542753;
                c+=pairAt(uv,7.284274)*.00960579;
                return float4(c,1.);
            }
            ENDHLSL
        }
    }
}
