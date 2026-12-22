#ifndef TRADEWIND_LEGENDS
#define TRADEWIND_LEGENDS
#include "FreeVale.hlsl"
#include "GreenDoor.hlsl"
#include "IronChronicles.hlsl"
#include "WildChronicles.hlsl"

float3 chapterDye(int id)
{
    if(id==5)return float3(.52,.83,.31);
    if(id==6)return float3(.37,1.,.41);
    if(id==7)return float3(1.,.83,.47);
    if(id==8)return float3(1.,.21,.068);
    if(id==9)return float3(.40,.73,1.);
    if(id==10)return float3(1.,.39,.055);
    if(id==11)return float3(.36,.94,1.);
    return float3(.78,.42,1.);
}

// An etched astrolabe on the reverse. The plate is fixed and the nested
// wheels turn in opposite directions. Its guiding star follows the pointer.
float3 chapterCompass(float2 p,float3 dye,float t,int id,float pix)
{
    float fire=_Kindle;
    float2 m=_CardTouch.xy;
    float angle=atan2(p.y,p.x+.00001);
    float radius=length(p);
    float n=id+0.;
    float phase=.13*t+fire*.96;
    float aim=atan2(m.y,m.x+.00001);
    float2 guide=lerp(float2(cos(phase),sin(phase)),float2(cos(aim),sin(aim)),_CardTouch.z);
    float2 orbit=guide*(.402+.105*fire);
    float2 f=goldRotate(p,-phase);
    float rings=abs(radius-.38-.076*sin(n*(angle-phase)));
    float inner=abs(radius-.39-.086*cos(n*(angle+phase*.58)));
    float lineSize=1./max(.0019,pix);
    float etch=soft(rings*lineSize)+soft(inner*lineSize);
    etch+=.53*soft((radius-.317)*lineSize)+soft((radius-.522)*lineSize*.66);
    etch+=soft((radius-.541)*lineSize)*.64;
    float ticks=abs(frac((angle+.24*phase)*60./TWO_PI+.5)-.5);
    etch+=soft(ticks*13.)*soft((radius-.50)*58.);
    float2 corner=abs(p)-float2(.60,.88);
    float border=length(max(corner,0.))+min(0.,max(corner.x,corner.y));
    etch+=soft((border-.038)*310.)+.49*soft((border-.025)*450.);
    float leaf=abs(length(corner)-.144);
    etch+=soft(leaf*264.)*step(max(corner.x,corner.y),.0);
    float spec=.65+.35*sin(4.*angle+2.*t);
    float3 gold=lerp(float3(.98,.59,.21),dye,.23);
    float3 field=float3(.019,.019,.031)+dye*(.051+.077*soft((radius-.41)*6.));
    field+=gold*etch*(.51+.36*spec);
    float2 d=(p-orbit);
    float points=soft((frac((angle-phase)*n/TWO_PI+.5)-.5)*9.)*soft((radius-.38)*47.);
    field+=dye*points*(1.+fire);
    field+=dye*(soft(length(d)*22.)+.18*soft(length(d)*7.));
    float band=soft((radius-.257-.028*sin(angle*4.+t))*72.);
    float star=soft(length(f*float2(8.,166.)))+soft(length(f*float2(166.,8.)));
    float core=soft(radius*13.)+soft(radius*5.)*.42;
    float2 v=goldRotate(p,.49*t);
    float nebula=cloud(v*18.+cloud(v*9.-t*.55));
    float gate=smoothstep(.0,.8,fire);
    field+=dye*(star+core+band*.35+gate*soft(radius*4.)*(.3+nebula));
    field+=soft(radius*65.)+star*.56;
    field+=.63*cinders(p,t*.83,11.)*gold;
    return field;
}

float3 entFace(float2 p,float3 ray,float pix,float3 paper,float t)
{
    // The Ent seed retains the original amber material and growing shoot.
    float2 q=p-float2(0.,.22);
    float3 dye=chapterDye(6);
    float2 mouse=p-_CardTouch.xy;
    float heat=_Kindle;
    float mist=cloud(float2(q.x*4.-.17*t,q.y*8.)+.42*cloud(7.*p+.28*t));
    float rays=soft((q.x+.6*q.y+.13+.13*sin(.62*t))*5.);
    float sky=soft(length(q)*2.1);
    float pull=soft(length(mouse)*7.)*_CardTouch.z;
    float hits=soft((length(mouse)-.29*frac(t*.72))*60.)*_CardTouch.z*(1.-frac(t*.72));
    float3 c=paper+dye*(.19+.31*heat)*sky*(mist+.53*rays);
    c+=dye*(.13*pull+.072*hits);
    c+=dye*cinders(p,t*.61,11.)*(.54+heat);
    return FreeVale(p,ray,pix,c);
}

float3 chapterFace(float2 p,float3 ray,float pix,float3 paper,int id,float t)
{
    float3 colour=paper;
    [branch] if(id==5)colour=GreenDoor(p,ray,pix,paper);
    else if(id==6)colour=entFace(p,ray,pix,paper,t);
    else if(id==7 || id>=11)colour=WildChronicles(p,ray,pix,paper,id);
    else colour=IronChronicles(p,ray,pix,paper,id);
    return colour;
}
#endif
