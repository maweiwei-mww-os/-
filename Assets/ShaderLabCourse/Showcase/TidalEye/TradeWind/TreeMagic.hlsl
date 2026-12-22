#ifndef TRADEWIND_TREE_MAGIC
#define TRADEWIND_TREE_MAGIC

// Distance along the tree changes from inward at the roots to outward in
// the crown. The printed gold separates the veins from the mountain etching.
float treePath(float2 p)
{
    float2 a=p-float2(0.,-.268);
    float2 b=p-float2(0., .092);
    float root=.48-length(a*float2(.59,.63));
    float trunk=.48+.82*a.y;
    float branch=.775+length(b*float2(.94,1.02));
    float d=lerp(root,trunk,smoothstep(-.355,-.217,p.y));
    d=lerp(d,branch,smoothstep(-.098,.139,p.y+.32*abs(p.x)));
    return d+.022*sin(21.*p.x+7.*p.y)+.012*sin(31.*p.y-14.*p.x);
}

float treeGlint(float2 p,float aa)
{
    float2 q=abs(p);
    float w=max(.00115,aa*.57);
    float rays=soft(q.x/w)*soft(q.y*22.)+soft(q.y/w)*soft(q.x*28.);
    return .66*rays+.73*soft(length(q)*125.)+.19*soft(length(q)*24.);
}

// A few detached, turning gilt leaves. Offset the whole flow field before
// choosing the cell so leaf tips never snap across a tile boundary.
float3 treeFall(float2 p,float t,float aa,float reach,float heat)
{
    float2 field=p+float2(.044*sin(5.*p.y+1.16*t)+.026*sin(11.*p.y-.43*t),.106*t);
    float2 grid=field*float2(5.,4.85);
    float2 id=floor(grid);
    float k=coin(id+26.87),phase=t*(1.34+k)+43.*k;
    float2 q=(frac(grid)-.26-.48*float2(coin(id),coin(id+7.36)))*.2;
    float2 leaf=goldRotate(q,phase);
    float width=.0025+.0055*abs(cos(.83*phase));
    float d=abs(leaf.x+.12*leaf.y)-width*(1.-pow(saturate(abs(leaf.y)*52.),1.5));
    float blade=1.-smoothstep(-aa,aa,max(d,abs(leaf.y)-.019));
    float gleam=.5+.5*sin(phase*2.);
    float3 gold=lerp(float3(.68,.345,.049),float3(1.,.88,.50),gleam);
    float glint=soft(length(q)*35.)*.24+soft(length(q)*175.);
    float activity=smoothstep(.74-.24*heat-.17*reach,.89,k);
    return activity*(gold*blade+.48*gleam*glint*float3(1.,.75,.28));
}

float3 TreeMagic(float2 p,float t,float heat,float3 ink,float gilt,float2 cursor,float wake)
{
    float aa=clamp(.52*length(fwidth(p)),.00056,.01);
    float2 q=abs(p);
    float frame=1.-smoothstep(.925,.961,max(q.x/.703,q.y));
    float crown=1.-smoothstep(.531,.607,length((p-float2(0.,.219))*float2(.95,1.07)));
    float roots=(1.-smoothstep(-.18,.045,p.y))*(1.-smoothstep(.736,.914,q.x-.61*p.y));
    float tree=max(crown,roots)*frame;
    float metal=saturate(1.36*gilt);
    float d=treePath(p);
    float phase=frac(t*.218);
    float travel=1.95*phase-.263;
    float h=travel-d;
    float ray=soft(h*17.)+.48*soft((h-.19)*31.);
    float tail=soft(h*4.8)*smoothstep(-.06,.12,h);
    float pulse=soft(h*5.5);
    float focus=length(p-cursor);
    float touch=wake*soft(focus*5.8);
    float ripple=wake*soft((focus-.34*frac(t*.94))*39.)*soft(focus*3.9);
    float ignite=soft((d-heat*1.8+.13)*9.)*heat;
    float spark=ray+touch+ripple+ignite;
    float3 honey=float3(1.,.63,.153);
    float3 bright=float3(1.,.88,.46);

    // Restore headroom to the bright plate before lighting the engraved lines.
    float3 c=ink*(1.-tree*metal*float3(.29,.37,.47));
    float wakeLight=.45*tail+.48*pulse+.30*heat+.32*touch;
    c+=tree*metal*(honey*wakeLight+bright*.60*spark);
    c+=tree*(1.-metal)*float3(.175,.088,.015)*(pulse+touch+ignite+.48*tail);
    c+=frame*(.39+.41*heat+.49*touch)*treeFall(p,t,aa,touch,heat);

    // Fixed star locations follow the original foil registration on the plate.
    float2 side=float2(q.x,p.y);
    float star=treeGlint(p-float2(0.,.887),aa);
    star+=treeGlint(side-float2(.265,.799),aa)*(.53+.46*sin(2.6*t+.8));
    star+=treeGlint(side-float2(.575,.572),aa)*(.53+.46*cos(2.1*t));
    star+=treeGlint(side-float2(.596,-.115),aa)*(.53+.46*sin(2.38*t));
    float shining=.32+.20*sin(2.16*t)+.33*heat+touch;
    c+=star*shining*float3(.70,.88,1.);
    float2 sun=p-float2(-.47,.773);
    float2 moon=p-float2(.471,.775);
    c+=(.07+.045*sin(2.1*t)+.16*heat+touch*.32)*soft(length(sun)*9.)*honey;
    c+=(.08+.045*cos(2.1*t)+.15*heat+touch*.32)*soft(length(moon)*10.)*float3(.43,.71,1.);
    // Needle points bloom in sequence at the ends of the engraved branches.
    float2 grid=p*8.;
    float2 id=floor(grid);
    float2 local=(frac(grid)-.29-.42*float2(coin(id+.17),coin(id+3.4)))*.125;
    float bud=treeGlint(local,aa)*step(.53,coin(id+31.32));
    c+=tree*bud*(.52*ray+.36*tail+.65*touch+.32*heat)*bright;
    return c;
}
#endif
