#ifndef TRADE_WIND_OUTER_COAST
#define TRADE_WIND_OUTER_COAST
// Eight groups of three. These are the very same discs as the CPU keel test.
float4 _OuterRocks[24]; // x, z, waterline radius, altitude
float _OuterLimit;
float outerShore(float2 p,float inner)
{
    [branch] if(dot(p,p)>255.*255. && _OuterLimit>300.)
    {
        [unroll] for(int i=0;i<24;i+=3)
        {
            float2 delta=p-_OuterRocks[i].xy;
            [branch] if(dot(delta,delta)<170.*170.)
            {
                inner=min(inner,length(delta)-_OuterRocks[i].z);
                inner=min(inner,distance(p,_OuterRocks[i+1].xy)-_OuterRocks[i+1].z);
                inner=min(inner,distance(p,_OuterRocks[i+2].xy)-_OuterRocks[i+2].z);
            }
        }
    }
    return inner;
}
#endif
