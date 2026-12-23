#ifndef KOBE_STUDIO_LACING_INCLUDED
#define KOBE_STUDIO_LACING_INCLUDED

// UVs wrap exactly once around each woven cord. Suppress frequencies above
// the pixel footprint so the individual threads merge into the yarn at range.
float laceResolution(float2 cells)
{
    float2 span = fwidth(cells);
    return 1.0 - smoothstep(.29,.83,max(span.x,span.y));
}

float laceKnit(float2 cells)
{
    float2 waves = cos(6.2831853 * float2(cells.x+cells.y,cells.x-cells.y));
    return (.6 * waves.x + .4 * waves.y) * laceResolution(cells);
}

void LaceDetail(int id,int part,float3 p,float2 uv,inout float3 base,inout float bump,inout float gloss)
{
    if(part==20)
    {
        // Cotton tape with two diagonal sets of yarn, including the repeated
        // short crimson threads running through the white Philly flat laces.
        float2 cells = uv*float2(id==4 ? 48. : 39.,id==4 ? 12. : 9.);
        float braid = laceKnit(cells);
        float nap = laceKnit(cells*2.);
        if(id==4)
        {
            float2 q = uv*float2(32.,11.);
            float aa = laceResolution(q);
            float alternating = 2.*frac(.5*floor(q.y));
            float dy = frac(q.y)-.5;
            float dx = frac(q.x+.5*alternating+.34*dy)-.5;
            float fleck = abs(dx)*1.21+abs(dy)*.72;
            float red = lerp(.364,1.-smoothstep(.301,.475,fleck),aa);
            base = lerp(base,base*float3(.66,.04,.124),red);
        }
        float ridges=laceKnit(float2(cells.x*.22,cells.y*1.64));
        float glint=pow(saturate((braid+.41*nap+.065)*1.15),2.);
        base *= .932+.184*braid+.061*nap+.041*ridges;
        base += float3(.054,.049,.035)*glint;
        bump = .00049*braid+.000089*nap;
        gloss = .134+.12*braid+.207*glint;
    }
    if(part==21)
    {
        float across=2.*uv.y-1.;
        float seam=p.x-(id==5?.537:.546)-.023*across*across;
        float cap=smoothstep(-.002,.001,seam);
        float rib=laceKnit(uv*float2(129.,57.));
        float2 q=uv*(id==4?float2(25.,13.):id==5?float2(39.,18.):float2(35.,20.));
        float visible=laceResolution(q);
        q.y+=.17*q.x;
        q.x+=frac(.5*floor(q.y));
        float2 cell=abs(frac(q)-.5);
        float radius=max(.75*cell.x+cell.y*.552,cell.y*1.06);
        float vent=lerp(.31,1.-smoothstep(.181,.329,radius),visible);
        float border=(1.-smoothstep(.023,.098,abs(radius-.302)))*visible;
        float weave=.957-(id==5?.544:.797)*vent+.106*border+.124*rib;
        float finish=.996+(id==6?.083:.026)*rib;
        float groove=1.-smoothstep(.0009,.0031,abs(seam));
        if(id==5) base=lerp(base,float3(1.,.917,.641),(.575+.233*rib)*border*(1.-cap));
        float recess=1.-.32*smoothstep(.754,.98,abs(across))*(1.-cap);
        base*=lerp(weave,finish,cap)*(1.-.24*groove)*recess;
        bump=(1.-cap)*(.00041*border-.00111*vent)+.00019*rib-.0012*groove;
        gloss=lerp(.078,id==5?.386:id==4?.315:.163,cap);
    }
    if(part==22 || part==26)
    {
        float edge=min(min(uv.x,uv.y),min(1.-uv.x,1.-uv.y));
        float bevel=1.-smoothstep(.0,.081,edge);
        base*=1.-.213*bevel;
        if(id==5) base+=.081*bevel*step(.48,uv.y);
        bump=-.00032*bevel;
        gloss=part==22?.827:.432;
    }
    if(part==23 || part==29)
    {
        float pile=laceKnit(uv*(part==29?float2(116.,53.):float2(116.,5.)));
        base*=.973+.094*pile;
        bump=.0002*pile;
        gloss=.128;
    }
    if(part==24) gloss=id==5?.46:id==6?.781:.479;
    if(part==25) {base*=.58; gloss=.038;}
    if(part==27)
    {
        float binding=laceKnit(uv*float2(244.,6.));
        base*=.955+.045*binding;
        bump=.00012*binding;
        if(id==5)
        {
            float grain=laceKnit(uv*float2(61.,6.));
            base*=1.-.235*smoothstep(.734,1.,uv.y)+.072*grain;
            bump+=.00021*grain;
        }
        gloss=id==6?.22:.317;
    }
    if(part==28)
    {
        float phase=uv.x*106.;
        float gap=(1.-smoothstep(.046,.167,abs(frac(phase)-.5)))*laceResolution(float2(phase,0.));
        base*=1.08-.59*gap;
        bump=-.0008*gap;
        gloss=.148;
    }
}
#endif
