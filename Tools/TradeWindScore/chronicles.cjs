/*
 * ASH AND THE GREEN DOOR  ·  烬与绿门
 * An original miniature for the twelve-card film. 32 bars, 12/8, dotted
 * quarter = 80. The three notes of bar 1 reappear as a woodwind air,
 * an open horn call, a low choral march and, finally, a major third.
 * Run node Tools/TradeWindScore/chronicles.cjs. Uses the same Windows
 * DLS reader as film.cjs. No clips or premixed music are embedded.
 */
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const project = path.resolve(__dirname,'../..');
const out = path.join(project,'output/TradeWind/Chronicles/Score.wav');

const bank = fs.readFileSync(process.env.TIDE_DLS ||
    path.join(process.env.WINDIR || 'C:/Windows', 'System32/drivers/gm.dls'));
const rate = 48000, seconds = 96, frames = rate * seconds, tau = 2*Math.PI;
const {sin, cos, exp, min, max, sqrt, abs, round, floor} = Math;
let seed = 0x32515627;
function random() {
    seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
    return seed / 4294967296;
}
const signed = () => 2*random()-1;
const array = n => new Float32Array(n);
const stereo = () => [array(frames), array(frames)];


// Minimal mono PCM sampler for DLS. Region tuning corrections are in cents.
// Decode the cue table instead of assuming a particular wave-pool order.
const ascii = at => bank.toString('ascii',at,at+4);
const u32 = at => bank.readUInt32LE(at), u16 = at => bank.readUInt16LE(at);
function chunks(start,end) {
    const list=[];
    for (let i=start;i+8<=end;) {
        const type=ascii(i), length=u32(i+4), at=i+8;
        if(at+length>end) throw new Error('Corrupt DLS chunk '+type);
        if(type==='RIFF'||type==='LIST')
            list.push({type:ascii(at),at,children:chunks(at+4,at+length)});
        else list.push({type,at,length});
        i=at+length+(length&1);
    }
    return list;
}
const find=(obj,type)=>obj.children.find(item=>item.type===type);
const root=chunks(0,bank.length)[0];
const pool=find(root,'wvpl'), cues=find(root,'ptbl').at;
const gm=new Map(), regions=new Map();
for(const inst of find(root,'lins').children) {
    const h=find(inst,'insh').at;
    if(u32(h+4)===0) gm.set(u32(h+8),find(inst,'lrgn').children);
}
function sample(program,note) {
    const key=128*program+note;
    if(regions.has(key)) return regions.get(key);
    const region=gm.get(program).find(r=>{
        const k=find(r,'rgnh').at;
        return note>=u16(k)&&note<=u16(k+2);
    });
    const cue=u32(find(region,'wlnk').at+8);
    const offset=u32(cues+u32(cues)+4*cue);
    const wave=pool.children.find(w=>w.at===pool.at+12+offset);
    const b=(find(region,'wsmp')||find(wave,'wsmp')).at;
    const format=find(wave,'fmt ').at, data=find(wave,'data');
    if(u16(format)!==1||u16(format+2)!==1||u16(format+14)!==16)
        throw new Error('Expected 16-bit mono PCM in the GM DLS bank');
    const pcm=new Int16Array(bank.buffer,bank.byteOffset+data.at,data.length/2);
    const len=u32(b+16)?u32(b+32):0;
    const stop=len?u32(b+28)+len:pcm.length;
    const step=u32(format+4)/rate * 2**((note-u16(b+4)+bank.readInt16LE(b+6)/100)/12);
    let power=0;
    for(let i=0;i<stop;i++) power+=pcm[i]*pcm[i];
    const result={pcm,len,stop,step,level:1/sqrt(power/stop)};
    regions.set(key,result);
    return result;
}

// One score unit is one eighth note. The landmarks are locked to each
// picture change while individual attacks lean ahead and behind the pulse.
const melodic=stereo(), strings=stereo(), horns=stereo(), chapel=stereo(), harp=stereo(), drums=stereo();
const clamp=x=>max(0,min(1,x));
function ease(x) { x=clamp(x);return x*x*(3-2*x); }
function span(stem,start,length,pan,fn) {
    const offset=round(start*rate),n=round(length*rate);
    const l=sqrt(.5-.5*pan),r=sqrt(.5+.5*pan);
    for(let i=max(0,-offset);i<n && offset+i<frames;i++) {
        const v=fn(i/rate,i/n);
        stem[0][offset+i]+=v*l;
        stem[1][offset+i]+=v*r;
    }
}
const clock=(bar,eighth=0)=>bar*3+eighth*.25;
const freq=n=>440*2**((n-69)/12);
// Program, rise, release, corner frequency, decay rate and vibrato in cents.
const flute=[73,.052,.115,2900,0,6], reed=[69,.081,.19,1640,0,6],
    celli=[42,.139,.36,1710,0,6],bass=[43,.123,.42,1010,0,3],
    bows=[48,.218,.39,3150,0,6], soft=[49,.43,.57,2010,0,5],
    marcato=[42,.039,.157,2370,2.54,4],trem=[44,.16,.28,2810,0,5],
    violin=[40,.153,.31,2250,0,9],horn=[60,.138,.33,2080,0,4],roundHorn=[60,.242,.43,1260,0,3],
    bone=[57,.112,.32,1130,0,4],tuba=[58,.084,.293,850,0,3],
    chant=[52,.32,.44,2070,0,6], vox=[53,.36,.48,1440,0,4],
    gut=[46,.004,.57,4910,1.92,0],lute=[24,.006,.29,3140,2.68,0],
    bell=[8,.003,.69,3500,1.57,0], felt=[0,.004,.48,2310,1.92,0],
    kettle=[47,.003,.48,1780,1.5,0];

function play(stem,patch,note,b,q,len,gain,pan=0,cents=0,early=0) {
    const [program,rise,release,cutoff,fall,vib]=patch;
    const {pcm,len:loop,stop,step,level}=sample(program,note);
    const duration=.25*len, start=clock(b,q)+signed()*(fall?.008:.017)-early;
    const speed=step*2**((cents+signed()*1.2)/1200);
    const attack=min(duration*.61,rise*(1+.14*signed()));
    const brightness=1-exp(-tau*cutoff*(1+.14*signed())/rate);
    const flutter=4.98+signed()*.43,phase=random()*tau;
    const volume=gain*level*(1+.055*signed());
    let cursor=0, low=0, warm=0;
    span(stem,start,duration+release,pan,(t,u)=>{
        if(cursor>=stop) {
            if(!loop)return 0;
            cursor-=loop;
        }
        const i=floor(cursor), f=cursor-i;
        const next=i+1===stop?(loop?pcm[stop-loop]:0):pcm[i+1];
        const x=pcm[i]+f*(next-pcm[i]);
        let env=ease(t/attack)*ease((duration+release-t)/release);
        if(fall)env*=exp(-fall*t);
        else env*=.65+.35*sin(Math.PI*u)+.042*sin(6.3*t+phase);
        low+=brightness*(x-low)*(.64+.36*env);
        warm+=brightness*(low-warm);
        cursor+=speed*(1+.000578*vib*min(1,t*3.4)*sin(tau*flutter*t+phase));
        return (.43*low+.57*warm)*env*volume;
    });
}
// A breath-driven fipple over a quiet sampled bore. The fingers can open
// a note from below, or briefly cut across the top of it.
function whistle(b,q,n,len,gain,cut) {
    const f=freq(n),ph=random()*tau,vib=4.62+random()*.72;
    const start=clock(b,q), duration=len*.25;
    let x=0,breath=0,silk=0;
    const up=.041+random()*.025;
    span(melodic,start,duration+.11,-.124,(t,u)=>{
        const env=ease(t/up)*ease((duration+.11-t)/.145);
        const ache=.0063*sin(tau*t*vib+ph)*ease((t-.123)/.47);
        const slide=cut?(2**(cut/12)-1)*ease(1-t/.081):0;
        const pressure=.77+.166*sin(Math.PI*u)+.044*cos(9.91*t+ph)+.029*sin(tau*vib*t);
        x+=tau*f*(1+ache+slide-.009*exp(-21*t)-.0035*ease((u-.82)/.16))/rate;
        breath+=.41*(signed()-breath);
        silk+=.121*(breath-silk);
        const w=x+.022*breath,air=(breath-silk)*(.115+.275*exp(-22*t));
        const tone=sin(w)+pressure*(.212*sin(2*w-.47)+.119*sin(3*w+.51)+.035*sin(4*w)+.031*sin(5*w));
        return gain*env*pressure*(air+.82*tone);
    });
    play(melodic,flute,n,b,q,len,gain*.34,-.091,-3,.022);
    play(melodic,[75,.099,.14,2290,0,4],n,b,q,len,gain*.127,-.156,3,.016);
}
// Independent vowel spectra and breaths keep the choir far behind the
// principal desks. Resonators are centred on an open 'ah' or darker 'oh'.
function singers(b,q,n,len,gain,pan,open,men) {
    const duration=len*.25,start=clock(b,q);
    const group=men?1:1.17;
    for(const side of [-1,1]) {
        const f=freq(n)*2**((side*6.8+signed()*3)/1200),vib=4.7+signed()*.41;
        const formants=(open?[730,1165,2540]:[490,882,2380]).map(x=>x*(1+.05*signed())*group);
        const k=formants.map(x=>2*sin(Math.PI*x/rate));
        const ph=random()*tau;
        let phase=random(),x=0,y=0,z=0,v=0,w=0,r=0;
        span(chapel,start-.125+.031*signed(),duration+.61,pan+.139*side,(t,u)=>{
            const env=ease(t/min(.47,duration*.5))*ease((duration+.61-t)/.55);
            phase+=f/rate*(1+.0044*sin(t*vib*tau+ph)-.013*exp(-16*t)+.0025*sin(5.4*t+ph));
            if(phase>=1)phase-=1;
            // Rounded glottal pulse followed by a quiet closed phase.
            const glottis=phase<.59?(1-phase)*sin(tau*phase/.59):0;
            const a=glottis+signed()*(.022+.062*exp(-17*t));
            x+=k[0]*v; v+=k[0]*(a-x-.17*v);
            y+=k[1]*w; w+=k[1]*(a-y-.132*w);
            z+=k[2]*r; r+=k[2]*(a-z-.094*r);
            return (glottis*.55+v*.55+w*.31+r*.126)*env*gain*(.87+.13*sin(4.39*t+ph));
        });
    }
    play(chapel,open?chant:vox,n,b,q,len,gain*.63,pan,1,.19);
    play(chapel,open?vox:chant,n,b,q,len,gain*.29,-pan,-4,.12);
}

// Bass, cello, inner desks, violins and a high pedal or ninth.
// Dynamic arcs let an exposed horn stay in front of a broad string choir.
const chords=[
  [40,47,52,55,59,66], [36,48,55,59,64,67], [38,45,50,57,62,69],
  [31,43,50,59,62,67], [36,48,55,59,64,67], [38,45,54,57,62,69],
  [40,47,52,55,59,67], [33,45,52,57,61,64], [36,48,55,59,64,74], [38,50,57,62,66,76],
  [31,43,50,59,62,67], [42,50,57,62,66,69],
  [40,47,52,59,64,67], [36,48,55,59,64,67], [38,50,57,62,66,69],
  [33,45,52,57,60,64], [29,41,48,53,57,64], [35,47,54,59,63,66],
  [40,47,52,59,64,67], [41,48,53,57,60,65], [40,47,52,59,64,67], [36,43,48,55,60,67],
  [33,45,52,57,60,64], [35,47,54,59,62,66], [36,48,55,59,64,67], [35,47,54,59,63,66],
  [40,47,52,59,64,67], [36,48,55,60,64,67], [35,47,54,59,63,66],
  [40,47,52,55,59,66], [36,48,55,59,64,67], [40,47,52,56,59,64]
];
const arc=[.39,.5,.5, .32,.45,.48,.57,.61,.54,.67, .9,.84,.91,.93,1,.79,.81,.96,
           .67,.58,.81,.83,.78,.73,.34,.62, 1.19,1.23,1.31, .82,.59,.69];
const choir=[.35,.42,.25, 0,0,0,.21,.27,.64,.77, .6,.48,.55,.61,.66,.64,.65,.65,
            .38,.43,.66,.59,.41,.45,.14,.43, 1.04,1.08,1.13, .66,.46,.47];

function roll(b,q,notes,g,lag=.15) {
    for(let k=0;k<notes.length;k++) {
        play(harp,gut,notes[k],b,q+lag*k,6,g*(1-k*.038),-.45+.064*k);
    }
}
function support(b) {
    const c=chords[b],g=arc[b],far=b<3||b===24||b>=29;
    const gate=b===31?3.61:b===28?9.58:b===2?10.39:b===17?10.61:b===25?10.76:11.91;
    const weight=far?.85:1;
    // Front desks draw quicker bows; the back desks ease in before the bar.
    play(strings,bass,c[0],b,0,gate,.119*g,.16,-1,.082);
    play(strings,celli,c[1],b,0,gate,.123*g,.31,1,.058);
    for(let i=1;i<6;i++) {
        const pan=[0,.4,.17,-.09,-.54,.28][i];
        const amp=[0,.085,.118,.095,.072,.042][i]*g*weight;
        play(strings,soft,c[i],b,0,gate+.29,amp,pan,3.7,.181);
        play(strings,bows,c[i],b,0,gate,amp*.75,pan-.15,-4.2,.096);
    }
    if(b>=10 && b<24||b>=26 && b<=29) {
        const low=g*(b>=18&&b<29?1:.67);
        play(horns,tuba,c[0],b,0,gate-.64,low*.074,.028,1,.035);
        play(horns,roundHorn,c[1],b,0,gate-.33,low*.086,.31,3,.148);
        play(horns,horn,c[2],b,0,gate-.7,low*.078,-.33,-4,.051);
    }
    if(choir[b]) {
        const high=b>=8&&b<=14;
        const men=b>=15&&b<=23;
        const open=b===9||b>=10&&b<=17||b>=26&&b<29;
        for(let j=0;j<4;j++) {
            const n=(high?[c[2],c[3],c[4],c[3]+12]:men?c.slice(1,5):[c[1],c[2],c[4],c[3]+12])[j];
            const length=gate-(men?1.54:.53);
            singers(b,.041*j,n,length,choir[b]*(j===3?.074:.089),(j-1.5)*.36,open,j<2);
        }
    }
    if(b>=3&&b<=9) {
        const rhythm=b%2?[1,2,3,4,3,2,1,2,4,3,2,3]:[1,2,4,3,4,2,1,3,2,5,4,2];
        for(let i=0;i<12;i++) {
            if(i===2||b===9&&i>9)continue;
            const a=i===0?.151:i===6?.114:i%3===0?.09:.055;
            play(harp,gut,c[rhythm[i]],b,i+.061*(i%3),3.69,a,-.345);
            if(i%3===0)play(harp,lute,c[rhythm[i]],b,i+.06,2.8,a*.49,.33,-1);
        }
    } else if(b<3||b>=29||b===24) {
        roll(b,-.03,[c[0],c[1],c[2],c[3],c[4],c[5]],b===31?.126:.115,.215);
        play(harp,felt,c[1],b,0,7.5,.109,.16);
        play(harp,bell,c[4]+12,b,1.12,5.2,.034,.29);
        if(b!==31)roll(b,6,[c[3],c[4],c[3]+12],.064,.276);
    } else if(b<18||b>=26) {
        roll(b,-.15,c.slice(1,5),.078);
        roll(b,5.87,[c[2],c[4],c[3]+12],.066);
    }
}
for(let b=0;b<32;b++)support(b);
roll(2,7.1,[50,57,62,66,69,74],.072,.29);
roll(9,9.23,[50,57,62,66,69,74,76,78],.062,.31);
roll(28,7.55,[47,54,59,63,66,71,75],.096,.254);
roll(31,1,[59,64,68,71,76,83],.076,.39);

// Melody. [onset in eighths, MIDI note, length, weight, optional grace].
function air(b,notes,voice,gain=1) {
    for(const [q,n,len,loudness=1,cut=0] of notes) {
        const g=loudness*gain;
        if(voice==='wind')whistle(b,q,n,len,.332*g,cut);
        if(voice==='cello') {
            play(melodic,celli,n,b,q,len,.209*g,.153,2,.076);
            play(melodic,reed,n+12,b,q,len,.099*g,.05,-3,.045);
            play(strings,bows,n+12,b,q,len,.076*g,-.39,1,.082);
        }
        if(voice==='call') {
            play(horns,horn,n,b,q,len,.218*g,-.243,2,.092);
            play(horns,roundHorn,n,b,q,len,.138*g,.13,-4,.126);
            play(horns,roundHorn,n-12,b,q,len,.094*g,.23,2,.076);
            play(strings,bows,n+12,b,q,len,.123*g,-.41,-3,.116);
            play(strings,soft,n+12,b,q,len,.083*g,.25,4,.182);
        }
        if(voice==='choir') {
            singers(b,q,n,len,g*.172,-.29,true,n<57);
            singers(b,q,n+12,len,g*.107,.32,true,n<50);
            play(strings,soft,n+12,b,q,len,.102*g,-.21,-3,.129);
        }
        if(voice==='march') {
            play(horns,bone,n,b,q,len,.158*g,.22,-1,.054);
            play(horns,horn,n+12,b,q,len,.136*g,-.26,2,.082);
            play(strings,celli,n,b,q,len,.175*g,.078,1,.074);
            play(strings,bows,n+12,b,q,len,.082*g,-.38,2,.117);
        }
        if(voice==='descant') {
            play(strings,violin,n,b,q,len,.061*g,-.361,2,.104);
            play(strings,bows,n,b,q,len,.099*g,-.52,-3,.089);
            play(strings,soft,n,b,q,len,.081*g,.31,4,.185);
        }
    }
}
// Ring. In the first three bars the call opens out from B through E to G.
air(0,[[1.3,47,3.58,.73],[5,52,4.76,.95],[10,55,5.21,1],[15.43,54,1.41,.71],
       [17,52,3.47,.79],[20.7,47,3.12,.72],[24,50,5.03,.96],[29.16,45,4.08,.72]],'cello',.87);
air(1,[[5.6,76,5.79,.81],[12,74,7.84,.69]],'choir',.39);
// An ornamental pickup carries the picture into the green door.
air(3,[[-1.39,74,1.24,.65],[0,79,4.25,.89,-2],[4.48,81,1.22,.76],[6,83,3.45,1],
       [9.68,81,1.02,.78],[10.9,79,1.01,.68],[12,76,4.24,.93,3],[16.46,74,1.33,.79],
       [18,71,1.94,.78],[20.15,74,.72,.58],[21.1,76,2.78,.79,-2],
       [24,78,3.42,.91],[27.6,76,1.1,.62],[29,74,2.68,.81],[31.95,69,1.78,.65],
       [34,71,1.96,.74]],'wind',1.05);
air(6,[[0,52,3.77,.83],[4,55,1.9,.77],[6,59,5.7,1],[12,57,4.66,.94],
       [17,52,2.9,.88],[20.2,49,3.72,.74],[24,48,5.61,.84]],'cello');
air(6,[[0,76,5.64,.78,-2],[6,79,2.38,.81],[8.55,78,1.23,.66],[10,76,1.55,.69],
       [12,73,2.81,.76],[15,76,4.81,.69]],'wind',.68);
// Elven voices and the eagle's ascent.
air(8,[[0,67,3.88,.8],[4.1,71,1.87,.86],[6,76,5.83],[12,74,6.21,.98],
       [18.71,69,2.57,.79],[21.42,71,2.18,.67]],'choir',.99);
air(8,[[.14,79,3.78],[4.21,83,1.64],[6,88,5.43],[12,86,5.36],[18,81,2.88],[21,83,2.33]],'descant',.62);
air(10,[[-1.36,62,1.29,.72],[0,67,5.85,1.09],[6,71,3.73],[9.95,69,1.9,.83],
        [12,66,4.57,.93],[16.62,64,1.3,.85],[18,62,3.74,.94],[22,57,1.78,.77]],'call',1.11);
// Two harmonised answers, sword blade and crown.
air(12,[[0,59,3.73,.87],[4,64,4.73,1.08],[9,67,5.82,1.17],[15,66,1.5,.82],
        [16.64,64,3.21,.95],[20,59,3.7,.81],[24,62,4.32,1.01],[28.53,64,1.4,.83],
        [30,66,5.79,1.12]],'call',1.12);
air(12,[[0,76,5.55,.83],[6,74,5.81],[12,72,8.58],[21,71,2.88],[24,69,5.8],[30,74,5.82]],'descant',.92);
const forge=[[0,45,2.88],[3,52,5.63,1.1],[9,48,2.79,.85],[12,53,5.64,1.1],
             [18,48,2.79,.88],[21,45,2.41,.84],[24,47,6.19,1.21],[30.46,42,3.52,.86]];
air(15,forge,'march',1.11);
air(15,forge,'choir',.93);
// Orcs and trolls. An answering semitone pushes against the descending bass.
air(18,[[0,40,2.84],[3,47,2.6],[7,47,1.69,.81],[9,52,2.7],[12,53,4.68,1.13],
        [17,48,1.84,.77],[19.2,45,3.44,.92],[24,40,2.69],[27,47,2.54],[31,52,1.79,.85],
        [33,55,2.72,1.06],[36,48,4.74,1.17],[41.69,43,2.65],[45,48,2.39,.83]],'march',1.08);
air(20,[[0,59,4.29],[4.56,64,4.32],[9.15,67,5.55],[15,64,2.71,.89],[18,60,4.79,.92]],'choir',.82);
// Distant pursuit. Let the web hang for a bar before the last climb.
air(22,[[0,69,2.71],[3,72,1.21],[4.5,71,1.24],[6,69,2.9],[9,76,2.53,1.12],
        [12,74,5.84,1.02],[18,71,4.12,.86]],'descant',1.21);
air(22,[[0,45,4.55],[5,52,3.79,.83],[9,48,2.66],[12,47,8.66]],'march',.91);
air(24,[[.53,83,2.41,.61],[3.9,84,1.15,.53],[5.7,83,4.84,.67],[12,78,3.38,.72],[15.97,75,2.93,.62]],'wind',.6);
air(25,[[0,47,2.67],[3,51,2.61],[6,54,4.05,1.07]],'march',.87);
// Dragon, then the ring. A high counter-line vaults over the principal brass.
const crest=[[0,59,2.94,.95],[3,64,5.66,1.05],[9,67,5.8,1.15],[15,71,5.76,1.26],
             [21,67,2.77],[24,66,4.36,1.07],[28.5,63,4.41,1.15]];
air(26,crest,'call',1.22);
air(26,crest.map(([q,n,d,g])=>[q,n-12,d,g]),'choir',1.04);
air(26,[[0,83,5.76],[6,81,2.74],[9,79,2.76],[12,76,5.81],[18,79,5.7],[24,78,8.79]],'descant',1.09);
air(29,[[0,64,7.21],[7.59,59,4.07,.79],[12,60,4.42,.74],[16.6,59,5.1,.66],[24,64,3.04,.75]],'call',.76);
air(29,[[.03,71,3.69,.69],[4,76,4.79,.81,-2],[9,79,5.21,.82],[14.52,78,1.36,.72],
        [16.09,76,3.39,.69],[19.95,71,3.83,.63],[24,76,3.93,.74]],'wind',.96);

// A gradually subdividing bow figure. The low strings and upper desks
// alternate strokes, leaving spaces for the drum skins to speak.
for(let b=8;b<=28;b++) {
    const c=chords[b],g=arc[b];
    const figures=b<10?[0,6,9]:b<15?[0,3,5,6,9,11]:b<18?[0,2,3,6,8,9,10.5]:
            b<22?[0,1.5,3,5,6,7.5,9,10.5]:b<24?[0,1,2,3,4.5,6,7,8,9,10.5]:
            b===24?[]:b===25?[0,3,5,6,7,8,9.5]:[0,1,2,3,4,5,6,7,8,9,10.5];
    for(const [index,q] of figures.entries()) {
        if((b===17||b===28)&&q>8)continue;
        const accent=q%3===0,gain=g*(accent?1:.67);
        const p=accent?c[1]:c[2];
        play(strings,marcato,p,b,q,accent?1.33:.72,.148*gain,.26,-1.3,.032);
        play(strings,[48,.043,.112,3290,2.19,5],c[accent?2:3],b,q+.043,accent?1.32:.84,.105*gain,-.29,2.5,.034);
        if(b>=18||b===14) {
            play(strings,[48,.036,.127,4100,1.97,4],c[accent?4:index%2?5:3],b,q,.72,.076*gain,-.48,-3,.027);
        }
    }
    if([14,17,19,21,23,24,25,26,27,28].includes(b)) {
        const gate=b===28?9.48:b===17?10.5:11.82;
        play(strings,trem,c[4]+12,b,0,gate,b===24?.049:.067*g,.33,1.4,.065);
        play(strings,soft,c[5]+12,b,0,gate,b===24?.024:.037*g,-.33,-3.2,.157);
    }
}
// Deep frame drum, low hide, kettle rolls, cymbal swells.
function strike(b,q,power,deep=true) {
    const time=clock(b,q)+signed()*.008;
    const note=deep?40:47;
    play(drums,kettle,note,b,q,5.2,.153*power,-.22,1,.009);
    const f0=deep?48:74;
    let lp=0,lo=0;
    span(drums,time,2.07,.064,(t,u)=>{
        lp+=.39*(signed()-lp);lo+=.051*(lp-lo);
        const p=tau*(f0*t+.85*(1-exp(-34*t)));
        const x=.62*sin(p)+.26*sin(1.51*p+.21)*exp(-3*t)+1.41*lo*exp(-7*t)+.83*lp*exp(-45*t);
        return x*power*.69*ease(t*381)*exp(-4.51*t)*(1-u);
    });
}
const pulses=[
 [0,0,.46],[2,0,.42],[3,0,.18],[6,0,.28],[8,0,.33],[9,6,.36],[10,0,1.18],[10,6,.52],
 [11,0,.7],[11,9,.54],[12,0,.94],[12,6,.58],[13,0,.84],[13,9,.71],[14,0,1.09],[14,6,.7],
 [15,0,1.21],[15,3,.79],[15,9,.72],[16,0,1.28],[16,6,.71],[17,0,1.29],[17,6,.92],
 [18,0,1.35],[18,3,.63],[18,7,.8],[18,9,.98],[19,0,1.17],[19,6,.87],[19,9,.6],
 [20,0,1.46],[20,3,.78],[20,7,.69],[20,9,1.01],[21,0,1.27],[21,6,.85],[21,9,.87],[21,11,.71],
 [22,0,1.32],[22,3,.74],[22,6,.92],[22,9,.72],[22,10.5,.47],[23,0,1.17],[23,6,.79],[23,9,.7],
 [24,0,.47],[25,0,.62],[25,6,.72],[26,0,1.62],[26,3,.8],[26,6,.91],[26,9,1.07],[26,11,.69],
 [27,0,1.52],[27,3,1.07],[27,6,.91],[27,9,1.18],[27,10.5,.77],[28,0,1.79],[28,4.5,1.09],
 [29,0,1.19],[30,0,.43],[31,0,.41]
];
for(const [b,q,p] of pulses)strike(b,q,p,q===0||q===6);
for(const [b,begin,n,peak] of [[9,7.1,13,.38],[14,8.1,11,.39],[17,6.5,10,.43],[25,4.1,18,.6],[28,5.72,9,.41]]) {
    for(let i=0;i<n;i++)strike(b,begin+i*.369,.036+peak*(i/n)**2,false);
}
function shimmer(time,rise,decay,gain) {
    for(const side of [-1,1]) {
        let lp=0,hi=0,base=0;
        span(drums,time-rise,rise+decay,.71*side,(t,u)=>{
            const s=signed(),d=t-rise;
            lp+=.61*(s-lp);hi+=.241*(lp-hi);base+=.013*(hi-base);
            const env=d<0?ease(t/rise)**2:exp(-3.8*d/decay)*ease((1-u)*5);
            return ((lp-hi)*.77+base*.69)*env*gain;
        });
    }
}
for(const [b,amp] of [[3,.047],[8,.055],[10,.143],[12,.087],[15,.116],[18,.091],[20,.086],
                      [22,.067],[24,.054],[26,.17],[28,.118],[29,.114],[31,.052]]) {
    shimmer(clock(b),1.52,3.86,amp);
}

// Eight scattering paths per group. Short, early reflections are strongest
// for the principal instruments; the choir gets the longest, darkest return.
function hall([l,r],wet,feedback,damp) {
    const lines=[1699,1853,2099,2297,2423,2797,2939,3119].map(array);
    const s=array(8),read=new Uint16Array(8);
    for(let t=0;t<frames;t++) {
        let sum=0;
        for(let k=0;k<8;k++) {
            s[k]+=damp*(lines[k][read[k]]-s[k]);
            sum+=s[k];
        }
        for(let k=0;k<8;k++) {
            const input=k%2?l[t]:r[t];
            lines[k][read[k]]=(k&2?-input:input)*.317+feedback*(s[k]-.25*sum);
            if(++read[k]===lines[k].length)read[k]=0;
        }
        l[t]+=wet*(s[0]-s[2]+s[4]+s[6]);
        r[t]+=wet*(s[1]+s[3]-s[5]+s[7]);
    }
}
const db=x=>(20*Math.log10(x+1e-12)).toFixed(1);
const cuts=[0,9,18,24,30,36,45,54,60,66,72,78,87,96];
function report(label,track) {
    const stats=[];
    for(let k=1;k<cuts.length;k++) {
        const a=cuts[k-1]*rate,b=cuts[k]*rate;
        let sum=0;
        for(const ch of track)for(let i=a;i<b;i++)sum+=ch[i]*ch[i];
        stats.push(db(sqrt(sum/(2*(b-a)))));
    }
    console.log(label,stats.join(' '));
}
const master=stereo();
const seats=[
    ['wind',melodic,1.08,.405,.898,.46],
    ['pluck',harp,1.05,.313,.849,.54],
    ['bow',strings,.97,.346,.862,.46],
    ['horn',horns,.98,.387,.888,.41],
    ['choir',chapel,1.06,.533,.913,.361],
    ['drum',drums,1.13,.36,.854,.453]
];
for(const [label,track,g,wet,fb,damp] of seats) {
    hall(track,wet,fb,damp);
    for(let ch=0;ch<2;ch++)for(let i=0;i<frames;i++) {
        const early=i>1277?track[1-ch][i-1277]:0;
        master[ch][i]+=g*(track[ch][i]+.077*early);
    }
    report(label,track);
}
report('pre',master);
// Phrase automation compensates for seat count without levelling out the crescendos.
const trim=[.89,.9,.83, 1.12,1.12,1.07,1.01,.98,1,.96, .87,.87,.87,.86,.87,.84,.86,.85,
            .94,.94,.93,.94,.99,.98,.97,.96, .89,.93,.97, .83,.86,.85,.84];
const wav=Buffer.alloc(44+frames*4);
wav.write('RIFF');wav.writeUInt32LE(wav.length-8,4);
wav.write('WAVEfmt ',8);wav.writeUInt32LE(16,16);wav.writeUInt16LE(1,20);
wav.writeUInt16LE(2,22);wav.writeUInt32LE(rate,24);wav.writeUInt32LE(rate*4,28);
wav.writeUInt16LE(4,32);wav.writeUInt16LE(16,34);wav.write('data',36);
wav.writeUInt32LE(frames*4,40);
let detector=0,gain=1,peak=0;
const slow=[0,0];
for(let i=0;i<frames;i++) {
    const t=i/rate,b=floor(t/3);
    const boost=trim[b]+(trim[b+1]-trim[b])*ease(t-b*3-1.83);
    const level=boost*ease(t/.173)*ease((seconds-t)/2.28);
    const power=.5*(master[0][i]**2+master[1][i]**2)*level*level;
    detector+=(power-detector)*(power>detector?.0011:.000077);
    const tgt=(1+detector/.057)**(-.112);
    gain+=(tgt-gain)*(gain>tgt?.0024:.000069);
    for(let j=0;j<2;j++) {
        slow[j]+=.0034*(master[j][i]-slow[j]);
        const s=(master[j][i]-slow[j])*level;
        const v=.856*Math.tanh(.651*gain*s);
        if(!Number.isFinite(v))throw Error('Non-finite audio at '+t);
        peak=max(peak,abs(v));
        master[j][i]=v;
        wav.writeInt16LE(round(v*32767+.5*signed()),44+4*i+2*j);
    }
}
report('mix',master);
console.log('Peak',db(peak),'dBFS',seconds+' s',out);
fs.mkdirSync(path.dirname(out),{recursive:true});
fs.writeFileSync(out,wav);
