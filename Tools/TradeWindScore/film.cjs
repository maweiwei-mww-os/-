/*
 * TIDE VOYAGE • 潮汐航路. Original 128 s music and sound design.
 * Run node Tools/TradeWindScore/film.cjs from the project root.
 * Movement I uses the three existing Tide Clock game stems. Movement II
 * is separately scored, played by the same local GM-DLS sampler technique
 * as render.cjs. No extracted samples or third-party recordings are output.
 */
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const project = path.resolve(__dirname,'../..');
const files = path.join(project,'Assets/ShaderLabCourse/Showcase/TidalEye/TradeWind/Resources/TradeWindScore');
const out = path.join(project,'output/TradeWind/Film/TideVoyage.wav');

const bank = fs.readFileSync(process.env.TIDE_DLS ||
    path.join(process.env.WINDIR || 'C:/Windows', 'System32/drivers/gm.dls'));
const rate = 48000, seconds = 128, frames = rate * seconds, tau = 2*Math.PI;
const {sin, cos, exp, min, max, sqrt, abs, round, floor} = Math;
let seed = 0x5553aa91;
function random() {
    seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
    return seed / 4294967296;
}
const signed = () => 2*random()-1;
const array = n => new Float32Array(n);
const stereo = () => [array(frames), array(frames)];
const music=stereo(), counterpoint=stereo(), fx=stereo(), air=stereo();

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

// GM program, attack, release, high-frequency damping, decay rate, vibrato depth.
const piano=[0,.003,.37,4100,2.42,0], harp=[46,.003,.36,5200,2.79,0];
const violin=[48,.31,.39,3250,0,4], cello=[42,.14,.24,1700,0,7];
const bass=[43,.085,.24,1050,0,2], pizz=[45,.003,.15,2900,4.1,0];
const flute=[73,.046,.145,4800,0,10], reed=[69,.082,.16,2250,0,8];
const clarinet=[71,.076,.157,2100,0,7], horn=[60,.126,.245,1850,0,5];
const timp=[47,.002,.38,1350,1.2,0];
function play(stem,patch,note,start,duration,gain,pan,cents=0) {
    const [instrument,rise,decay,cutoff,fall,vibrato]=patch;
    const {pcm,len,stop,step,level}=sample(instrument,note);
    const position=round((start+signed()*.009)*rate);
    const speed=step*2**((cents+signed()*1.2)/1200);
    const attack=min(duration*.42,rise*(1+.13*signed()));
    const brightness=1-exp(-tau*cutoff*(1+.12*signed())/rate);
    const vol=gain*level*(1+.05*signed());
    const left=sqrt(.5-.5*pan)*vol, right=sqrt(.5+.5*pan)*vol;
    const flutter=4.87+signed()*.39, phase=random()*tau;
    let cursor=0, low=0;
    const end=round((duration+decay)*rate);
    for(let i=0;i<end;i++) {
        const frame=position+i, t=i/rate;
        if(frame>=frames) break;
        if(cursor>=stop) {
            if(!len) break;
            cursor-=len;
        }
        const k=floor(cursor), frac=cursor-k;
        const x=pcm[k]+frac*((pcm[k+1]||0)-pcm[k]);
        low+=brightness*(x-low);
        const ramp=min(1,t/attack), tail=max(0,(t-duration)/decay);
        let env=(ramp*ramp*(3-2*ramp))*(1-tail*tail*(3-2*tail));
        if(fall) env*=exp(-fall*t);
        else env*=.74+.26*sin(Math.PI*t/(duration+decay));
        if(frame>=0) {
            stem[0][frame]+=low*env*left;
            stem[1][frame]+=low*env*right;
        }
        cursor+=speed*(1+.000578*vibrato*min(1,t*3.5)*sin(tau*flutter*t+phase));
    }
}



const clamp=x=>max(0,min(1,x));
const lerp=(a,b,u)=>a+(b-a)*u;
function smooth(x) {
    const u=clamp(x);
    return u*u*(3-2*u);
}
function bus(positions) {
    let i=0;
    return t=>{
        while(i<positions.length-2 && positions[i+1][0]<=t) i++;
        const [s,a]=positions[i], [e,b]=positions[i+1];
        return lerp(a,b,smooth((t-s)/(e-s)));
    };
}
function place(stem,time,duration,fn) {
    const begin=round(time*rate), count=round(duration*rate);
    for(let i=0;i<count && i+begin<frames;i++) {
        if(i+begin>=0) fn(i/rate, i/count, begin+i);
    }
}
function add(stem,i,v,pan) {
    stem[0][i]+=v*sqrt(.5-.5*pan);
    stem[1][i]+=v*sqrt(.5+.5*pan);
}

// Celeste, a soft divided string choir, stopped horns and birds' responses
// in the upper keyboard. The low open fifths leave room for stone movement.
const celeste=[8,.003,.55,4200,1.31,0];
const divisi=[49,.31,.52,3050,0,5];
const cor=[60,.17,.31,2100,0,4];
const dolce=[73,.071,.185,3560,0,9];
const pulse=[42,.045,.125,2160,.69,7];
const glass=[10,.004,.34,3220,2.6,0];
const set={
    D:  [38,50,57,62,66,69],
    D6: [30,50,57,62,66,69],
    D5: [33,50,57,62,66,69],
    D9: [38,50,57,64,66,69],
    B:  [35,47,54,59,62,66],
    B6: [38,50,54,59,62,66],
    G:  [31,50,55,59,62,67],
    G7: [31,50,55,59,62,66],
    Em: [40,52,55,59,64,67],
    E6: [32,52,56,59,64,68],
    F:  [30,49,54,58,61,64],
    F6: [34,49,54,58,61,64],
    Fm: [33,49,54,57,61,66],
    A:  [33,52,57,61,64,69],
    A7: [33,52,55,61,64,69],
    As: [33,52,57,62,64,69],
    A6: [37,52,57,61,64,69]
};
const harmonicMap=[
    'D','A6','B','G','D6','Em','As','A',
    'B','G','D6','A','Em','B6','G','A',
    'D','A6','B','G','D6','G','As','A7',
    'B','G','D5','A','G','Em','As','A',
    'D9','F','B','Fm','G7','Em','F6','B',
    'G','Em','B6','F','B','D5','E6','A7',
    'D','G','B','A','D','Fm','G7','D6',
    'Em','B6','G','As','G','A7','D','D'
];
const harmony=t=>set[harmonicMap[min(63,max(0,floor(t*.5)))]];
// The Observatory: counter-melody phrases in sixes. Offset, length and MIDI note.
const nocturne=[
    [0,4.5,74], [1,2,73,3,2,70,5,1,66],
    [0,2.65,71,3,2,66,5,1,62], [0,3.5,61,4,1,64,5,1,66],
    [0,2.9,67,3,1,71,4,1.9,74], [0,2,76,2,1,74,3,2.5,71],
    [0,2,70,2,1,66,3,2,73,5,1,76], [0,3.5,74,4,1,73,5,1,71],
    [0,2,67,2,1,71,3,1,74,4,2,79], [0,3,76,3,2,71,5,1,67],
    [0,2,66,2,1,71,3,2,74,5,1,78], [0,3,76,3,1,73,4,2,70],
    [0,2,71,2,1,73,3,2,74,5,1,78], [0,3,81,3,2,78,5,1,74],
    [0,1,71,1,1,76,2,1,78,3,2,80,5,1,83], [0,2,81,2,1,79,3,1,76,4,2,73],
    [0,2,74,2,1,76,3,2,78,5,1,81], [0,3,83,3,1,81,4,1,79,5,1,78],
    [0,3,74,3,1.75,71,5,1,74], [0,3.5,76,4,1,73,5,1,69],
    [0,2,69,2,1,74,3,2,76,5,1,78], [0,2,81,2,1,78,3,2,73,5,1,69],
    [0,2,71,2,1,74,3,2,79,5,1,83], [0,3,81,3,2,78,5,1,74],
    [0,2,76,2,1,79,3,2,83,5,1,86], [0,3,83,3,2,78,5,1,74],
    [0,2,71,2,1,74,3,2,79,5,1,83], [0,4,81,4,1,76,5,1,74],
    [0,3,71,3,2,74,5,1,79], [0,2,76,2,1,74,3,2.78,73],
    [0,7.8,74],[]
];
function movementTwo(){
    // Countersubject, miniature harp cells and a different rhythmic grid
    // emerge under the final cadence of the original three stems.
    const lineWeight=[
        .74,.61,.61,.55,.59,.57,.67,.54,
        .54,.56,.61,.67,.68,.75,.86,.96,
        1,.95,.87,.86,.82,.89,.94,.86,
        .96,.94,.87,.78,.7,.78,.82,.36
    ];
    for(let bar=0;bar<32;bar++) {
        const start=64+2*bar, notes=nocturne[bar], chord=harmony(start);
        const on=(patch,key,u,d,a,pan=0,detune=0)=>{
            const seconds=start+u/3+.018*sin(Math.PI*u/3);
            play(counterpoint,patch,key,seconds,d/3,a*lineWeight[bar],pan,detune);
        };
        const bright=bar>=12 && bar<=27, resolve=bar===30;
        if(bar===31) {
            on(celeste,81,0,3.85,.109,-.3);
            on(harp,86,.27,3.4,.111,.29);
            break;
        }
        const span=resolve?9.25:6.21;
        // Bowed bass, warm string cushion in sixths, piano left hand.
        on(bass,chord[0],-.13,span-.4,.207,.07);
        on(cello,chord[1],-.16,span-.22,.151,.39,-3);
        on(piano,chord[0]+12,.015,4.5,.257,-.21);
        for(let j=2;j<=4;j++){
            const p=(j-3)*.39;
            on(divisi,chord[j],-.39+j*.041,span,.117,p+.12,-4);
            on(violin,chord[j],-.29+j*.021,span,.104,-p,5);
        }
        if(bright||resolve) {
            on(cor,chord[2],-.15,span-.52,.11,.3,-3);
            on(divisi,chord[4]+12,-.32,span,.056,.59,6);
            if(bar%2===0) on(timp,chord[0],0,3.68,.431,-.16);
            if(!resolve){
                for(const u of [0,1.5,3,4,5]) {
                    on(pulse,chord[u===0||u===3?1:2],u-.09,.97,.147,-.53,2);
                    if(u===1.5||u===4) on(pizz,chord[3],u,.99,.134,.42);
                }
                if(bar===15 || bar===19 || bar===23) {
                    for(let j=0;j<4;j++) on(timp,chord[0]+7,4+j*.5,1.1,.117+j*.043,-.04);
                }
            }
        }
        // 3+3 becomes a 3+2+3 arpeggio across the last bridge.
        const pattern=bar%2===0?[1,3,4,5,4,3,2,4]:[1,2,4,3,5,4,3,2];
        for(let j=0;j<8;j++) {
            const pitch=chord[pattern[j]];
            if(!bright && (j===2||j===6)) continue;
            on(harp,pitch,.75*j,2.72,.219*(j%3===0?1:.71),-.44);
            if(j===0 || j===3 || j===5) {
                const high=pitch+12;
                on(celeste,high,.75*j+.11,2.87,bright? .071:.114,.44);
            }
        }
        for(let i=0;i<notes.length;i+=3) {
            const [u,d,k]=notes.slice(i,i+3);
            if(bar<8){
                on(clarinet,k,u,d-.12,.273,-.17);
                on(piano,k,u+.045,d+.14,.171,-.29);
                if(i===0) on(glass,k+12,u+.054,3.14,.049,.44);
            } else if(bar<12) {
                on(reed,k,u,d-.12,.222,.06);
                on(violin,k-12,u-.21,d+.22,.164,-.3);
            } else {
                const top=bar>=24&&bar<27;
                on(dolce,k,u,d-.09,top? .178:.21,.19);
                on(violin,k,u-.19,d+.22,.204,-.46,4);
                on(divisi,k,u-.2,d+.17,.16,.41,-4);
                on(cor,k-12,u-.09,d+.12,bright? .265:.146,-.24);
                if((bar%2===0 && i===0)||resolve) on(piano,k,u+.047,4,.174,-.06);
            }
        }
        if(resolve){
            for(let j=0;j<6;j++) on(harp,[50,57,62,66,69,74][j],.23*j,4.5,.224,.07*j);
            on(timp,38,0,5,.49,.01);
        }
    }
}


// ==========================  Surface and mechanism  ==========================
const frequency=note=>440*2**((note-69)/12);
function seaBed(){
    const coastal=bus([[0,.94],[4,.73],[11,1],[16,.68],[19,.24],[43,.27],[49,.18],
        [67,.3],[73,.12],[93,.16],[102,.39],[106,1],[119,.88],[124,.63],[128,.3]]);
    const wind=bus([[0,.64],[8,1],[17,.92],[21,.46],[41,.43],[64,.48],[90,.27],
        [104,.86],[115,1],[128,.28]]);
    // Synchronized lower swell plus two independent granular wave fronts.
    const sea=array(frames), gust=array(frames);
    for(let i=0;i<frames;i++) {
        const t=i/rate;
        sea[i]=coastal(t); gust[i]=wind(t);
    }
    for(let side=0;side<2;side++){
        let murmur=0,foam=0,sub=0,breeze=0,far=0,mid=0;
        for(let i=0;i<frames;i++) {
            const t=i/rate, white=signed(),x=signed();
            murmur+=.038*(white-murmur); sub+=.005*(murmur-sub);
            foam+=.41*(white-foam); mid+=.139*(white-mid);
            breeze+=.016*(x-breeze); far+=.005*(x-far);
            const front=.5+.5*sin(1.48*t+.68*sin(.94*t+side)+.51*side);
            const surf=front**1.86;
            const spray=(.82+.18*sin(5.7*t+.83*sin(10.1*t+side)));
            const wash=(murmur-sub)*(.128+.221*surf)+(foam-mid)*(.023+.051*surf*spray);
            const airBand=(breeze-far)*(.163+.057*sin(t*.56)+.027*cos(1.61*t));
            air[side][i]+=sea[i]*wash*.67+gust[i]*airBand*.67;
        }
    }
}
// Inharmonic bronze overtones make the long notes decay differently from the keys.
function bell(time,note,level=.113,pan=0,ring=1) {
    const f=frequency(note);
    const tones=[[1,1,1.95],[1.003,.37,2.12],[2.002,.294,3.56],[2.71,.131,4.18],
        [4.041,.092,5.9],[5.32,.039,8.63]];
    for(const [ratio,amplitude,loss] of tones) {
        const hz=f*ratio;
        if(hz>10900) continue;
        const phase=random()*tau;
        place(fx,time,3.17*ring,(t,_,i)=>{
            const env=(1-exp(-t*730))*exp(-loss*t/ring);
            add(fx,i,level*env*amplitude*sin(hz*tau*t+phase),pan);
        });
    }
}
function ink(time,pan,strength=1){
    let a=0,b=0;
    place(fx,time,.24,(t,_,i)=>{
        const n=signed();
        a+=.41*(n-a); b+=.072*(n-b);
        const woody=.064*sin(tau*t*573)+.103*sin(tau*(287*t-52*t*t));
        const pair=exp(-65*t)+.57*exp(-134*abs(t-.04));
        add(fx,i,strength*((a-b)*.29+woody)*pair*(1-exp(-1600*t)),pan);
    });
}
function thud(time,gain,pan=0){
    let low=0,high=0;
    place(fx,time,1.62,(t,u,i)=>{
        const n=signed();
        low+=.013*(n-low); high+=.144*(n-high);
        const s=sin(tau*(49*t+2.4*(1-exp(-13*t))))+.24*sin(tau*91*t);
        const click=high*exp(-29*t)*.94, rumble=low*5.6*exp(-6.1*t);
        const hit=(.75*s*exp(-5.83*t)+rumble+click)*(1-exp(-350*t));
        add(fx,i,hit*gain,pan);
    });
}
function rush(time,seconds,level,from,to,kind='foam') {
    let bp=0,lp=0,lo=0,rumble=0;
    const stone=kind==='stone', wind=kind==='air', sweep=kind==='sweep';
    place(fx,time,seconds,(t,u,i)=>{
        const n=signed();
        const center=wind? .49:sweep? .68:stone? .26:.19;
        const arc=u<center?smooth(u/center):1-smooth((u-center)/(1-center));
        const grain=.86+.09*sin(t*8+2*sin(3*t))+.05*cos(50*t);
        const flutter=stone? .63+.37*sin(t*52+1.49*sin(14*t)):1;
        const color=stone? .051:wind? .14:sweep? .09+.39*arc:.48;
        bp+=color*(n-bp); lp+=.023*(bp-lp); lo+=.004*(lp-lo);
        rumble+=.075*(n-rumble);
        const sand=stone?(bp-lp)*2.6*flutter:wind?(bp-lp)*.54:(bp-rumble)*.44;
        const value=(sand+(lp-lo)*(stone?4.8:2.61))*arc*level*grain;
        add(fx,i,value,lerp(from,to,smooth(u)));
    });
}
function wake(time,duration,level=.165){
    rush(time,duration,level,-.22,-.92);
    rush(time+.15,duration*1.08,level*.92,.04,.91);
    for(let j=0;j<32;j++){
        const angle=signed(), pitch=680+1930*random();
        const delay=random()*duration, levelDrop=level*(.033+random()*.087);
        place(fx,time+delay,.09,(t,u,i)=>{
            const x=sin(tau*pitch*(t+2.76*t*t))*exp(-76*t)*(1-exp(-1100*t));
            add(fx,i,x*levelDrop,angle);
        });
    }
}
// Two slightly desynchronized vocal folds, an airy onset and a descending glide.
function gull(time,duration,level,pan,shift=1) {
    let phase=0,airborne=0;
    place(fx,time,duration,(t,u,i)=>{
        const arc=smooth(u*5), sweep=smooth((u-.21)/.79);
        const freq=(775+351*arc-541*sweep+13*sin(t*59)+5*signed())*shift;
        phase+=tau*freq/rate;
        airborne+=.39*(signed()-airborne);
        const call=sin(phase)+.33*sin(phase*2.002+.3)+.19*sin(phase*3.01)+.12*airborne;
        const env=smooth(u*11)*(1-.42*u)*smooth((1-u)*4.3)*(.85+.15*cos(t*57));
        add(fx,i,level*env*call,lerp(pan,-pan*.22,u));
    });
}
function flock(time,pan) {
    gull(time,.54,.034,pan);
    gull(time+.67,.36,.022,pan*.4,1.08);
    gull(time+1.37,.64,.019,-pan*.8,.89);
}
function flare(time,lead=1.15,level=.095) {
    rush(time-lead,lead+.54,level,-.72,.67,'sweep');
    const tones=harmony(time+.06);
    for(let j=0;j<5;j++)
        bell(time+.115*j,tones[j+1]+12,.72*level*(1-j*.103),-.59+.24*j,1.12);
}
function rising(time,c){
    const v=[.89,.98,1.13][c];
    thud(time,.171*v);
    rush(time-.17,1.36,.142,-.67,.75,'sweep');
    rush(time+.12,3.84,.146*v,.071,-.09,'stone');
    wake(time+.39,2.79,.133*v);
    for(let j=0;j<4;j++) {
        const u=j*.43;
        ink(time+.38+u,(-.51+j*.32),.58);
        bell(time+.48+u,harmony(time+.48+u)[j+2]+12,.067*v,.48-.3*j,1.21);
    }
    thud(time+3.07,.092);
}
function turn(time,idx,bridge=false) {
    const pan=.47*sin(idx*2.3);
    ink(time,pan,.97);
    if(bridge) {
        rush(time,.69,.103,-pan,pan,'stone');
        thud(time+.42,.128,pan);
    } else {
        rush(time-.014,.389,.093,-pan,pan,'air');
    }
    const t=time+(bridge? .47:.242);
    const chord=harmony(t);
    bell(t,chord[2+(idx*2)%3]+(bridge?0:12),bridge? .099:.075,pan,.51);
}
function unlock(time,c) {
    thud(time,.18);
    ink(time+.09,.16);
    ink(time+.21,-.15);
    rush(time+.12,1.78,.183,-.31,.32,'stone');
    for(let j=0;j<5;j++) ink(time+.26+j*.19,.31*sin(j),.41);
    wake(time+.47,1.94,.146);
    thud(time+1.28,.207);
    flare(time+1.33,.91,.14+.02*c);
}


// ============================= Picture cues ==============================
// Time, base, counterpoint, brass. The last A chord resolves directly into
// the separate D-add-nine chord played by movement II at 64 seconds.
const mixCues=[
    [0,0,0,0],[.44,.8,.29,.15],[4,.87,.34,.27],[7,.82,.41,.28],
    [8.65,.62,.33,.12],[11.82,.67,.42,.09],[12.53,.82,.57,.19],
    [15.5,.85,.71,.68],[17.89,.88,.71,.84],[19.2,.82,.62,.76],
    [22.5,.66,.32,.15],[23.65,.63,.19,.08],[28.7,.69,.45,.14],
    [30.23,.73,.56,.29],[32.5,.86,.74,.91],[36.5,.86,.81,.82],
    [39.5,.76,.63,.48],[40.5,.78,.56,.38],[42.8,.83,.68,.76],
    [45.8,.76,.58,.61],[47.7,.64,.34,.18],[50.01,.61,.41,.14],
    [53.6,.74,.49,.26],[56.7,.74,.59,.37],[57.81,.89,.73,.93],
    [61.6,.91,.81,.95],[63.48,.88,.76,.8],[64,0,0,0]
];
function story() {
    // Cast off, open the chart and accelerate under a fair wind.
    wake(.13,3.79,.084);
    flock(.88,-.89);
    gull(5.81,.51,.024,.76,.91);
    rush(8.17,.57,.158,-.82,.92,'sweep');
    ink(8.5,.07,.89);
    bell(8.53,81,.073,.24,.84);
    rush(11.78,.52,.13,.78,-.75,'air');
    ink(12,-.4,.62);
    wake(12.45,2.57,.11);
    rush(14.62,1.22,.23,-.87,.92,'sweep');
    thud(15.45,.17);
    wake(15.48,2.49,.182);

    // Sun court, including the helm demonstration and undo.
    rush(17.71,.9,.114,.7,-.65,'air');
    rising(18.7,0);
    bell(23.8,81,.085,.3,.81);
    ink(24.9,-.22);
    rush(24.91,.35,.088,-.23,.6,'sweep');
    ink(25.3,-.63,.57);
    ink(26.1,.61,.57);
    turn(26.7,0);
    rush(27.43,.36,.113,.5,-.47,'sweep');
    ink(27.7,.12,.68);
    [28.7,30.2,31.8].forEach((time,j)=>turn(time,j+1));
    unlock(32.4,0);
    wake(33.52,3.1,.063);
    wake(36.47,2.5,.066);
    flare(40.45,.77,.119);

    // Amber gardens, two stone bridges, then five smaller moves.
    rush(41.56,1.15,.181,-.68,.75,'sweep');
    rising(42.7,1);
    turn(48.2,0,true);
    turn(49.55,1,true);
    [51.1,52.6,54.1,55.6,57.2].forEach((time,j)=>turn(time,j));
    unlock(57.8,1);
    wake(58.89,3.94,.075);
    wake(61.68,2.58,.063);
    flare(64.85,.78,.132);

    // The moon mechanism: bell tones answer the new woodwind theme.
    rush(67.52,1.16,.198,.87,-.78,'sweep');
    rising(68.7,2);
    for(let i=0;i<15;i++) turn(74.5+1.1*i,i);
    rush(88.23,2.91,.109,-.75,.72,'air');
    unlock(90.5,2);
    wake(91.5,3.73,.079);
    wake(94.72,4.4,.076);
    wake(98.53,2.47,.067);
    flare(101.45,1.52,.148);

    // Return to open sea, through the wreck, falls and windmill.
    rush(102.88,1.21,.179,.83,-.85,'sweep');
    wake(103.46,4.12,.133);
    flock(104.18,.94);
    rush(107.48,1.04,.116,.13,-.76,'air');
    wake(107.82,3.87,.168);
    rush(108.45,3.47,.124,.79,.37);
    for(let i=0;i<4;i++)
        rush(112.18+i*.83,.72,.097,-.52,.55,'air');
    thud(116.05,.136);
    rush(116.11,3.67,.103,-.39,.35,'stone');
    flare(118.2,1.62,.162);
    gull(119.77,.48,.025,-.68);
    wake(120.32,1.13,.116);
    wake(121.09,.87,.107);
    thud(122.27,.137);
    wake(122.24,1.92,.184);
    // Final D-major landing and the last trace of the crest's bell.
    bell(124.08,74,.104,-.12,1.32);
    bell(124.37,81,.064,.35,1.44);
    bell(124.74,86,.054,.18,1.52);
    wake(124.15,3.72,.043);
}


// ==========================  Stage and mix  ================================
function hall(stem,send,feedback,damp) {
    const [l,r]=stem;
    const taps=[1699,1853,2099,2297,2423,2797,2939,3119].map(array);
    const s=array(8), read=new Uint16Array(8);
    // Householder diffusion with a different damping constant for foley.
    for(let t=0;t<frames;t++) {
        let sum=0;
        for(let k=0;k<8;k++) {
            s[k]+=damp*(taps[k][read[k]]-s[k]);
            sum+=s[k];
        }
        for(let k=0;k<8;k++) {
            const input=k%2?l[t]:r[t];
            taps[k][read[k]]=(k&2?-input:input)*.317+feedback*(s[k]-.25*sum);
            if(++read[k]===taps[k].length) read[k]=0;
        }
        l[t]+=send*(s[0]-s[2]+s[4]+s[6]);
        r[t]+=send*(s[1]+s[3]-s[5]+s[7]);
    }
}
function movementOne() {
    // Cubic interpolation resamples the 32 kHz game mix to the 48 kHz film bus.
    const layers=['Base','Flow','Glory'].map(name=>{
        const buffer=fs.readFileSync(path.join(files,name+'.wav'));
        if(buffer.readUInt32LE(24)!==32000 || buffer.readUInt32LE(40)!==64*32000*4)
            throw Error('Unexpected stem length or sample rate: '+name);
        return new Int16Array(buffer.buffer,buffer.byteOffset+44,64*32000*2);
    });
    const gains=[0,1,2].map(j=>bus(mixCues.map(a=>[a[0],a[j+1]])));
    for(let k=0;k<layers.length;k++){
        const gain=gains[k], pcm=layers[k], size=pcm.length;
        for(let i=0;i<64*rate;i++) {
            const pos=i*2/3,j=floor(pos),u=pos-j;
            const amp=gain(i/rate)/32768;
            for(let ear=0;ear<2;ear++){
                const index=2*j+ear;
                const a=pcm[(index+size-2)%size],b=pcm[index],
                      c=pcm[(index+2)%size],d=pcm[(index+4)%size];
                const sample=b+.5*u*((c-a)+u*((2*a-5*b+4*c-d)+u*(3*b-a-3*c+d)));
                music[ear][i]+=amp*sample;
            }
        }
    }
    hall(music,.07,.829,.42);
}

function rms(stem,begin=0,end=seconds) {
    let n=0;
    for(const side of stem)
        for(let j=round(begin*rate);j<round(end*rate);j++) n+=side[j]*side[j];
    return sqrt(n/(2*(end-begin)*rate));
}
function db(x) {return (20*Math.log10(max(.000000001,x))).toFixed(2);}
function print() {
    const next=.094/rms(counterpoint,64,126);
    const amplitude=bus([[0,.92],[64,.92],[67,.81],[70,.92],[80,.85],[90,.93],
        [97,.99],[103,1.08],[110,.93],[116,1.04],[122,.96],[126,.93],[128,.73]]);
    const levels=array(frames);
    for(let t=0;t<frames;t++) levels[t]=amplitude(t/rate);
    for(let ear=0;ear<2;ear++) {
        let low=0;
        for(let i=0;i<frames;i++){
            const t=i/rate;
            const score=music[ear][i]+counterpoint[ear][i]*next;
            const envelope=smooth(t/.072)*smooth((128-t)/1.33);
            const raw=score*levels[i]+.98*fx[ear][i]+.79*air[ear][i];
            low+=.00248*(raw-low);
            music[ear][i]=(raw-low)*envelope;
        }
    }
    // Stereo-linked, 10 ms anticipatory peak control; leave 1.9 dB sample headroom.
    const boost=.138/rms(music);
    const ceiling=.801, detector=levels;
    let env=0;
    for(let i=frames-1;i>=0;i--) {
        env=max(abs(music[0][i])*boost,abs(music[1][i])*boost,env*.9982);
        detector[i]=env;
    }
    let held=0, peak=0, reduction=1;
    for(let i=0;i<frames;i++) {
        held=max(detector[i],.999866*held);
        const scale=min(1,ceiling/max(.00001,held));
        reduction=min(reduction,scale);
        for(const side of music) {
            side[i]*=scale*boost;
            peak=max(peak,abs(side[i]));
        }
    }
    console.log('master',db(rms(music)),'dBFS RMS; peak',db(peak),'dBFS; gain control',db(reduction),'dB');
    console.log('8 s sections',Array.from({length:16},(_,i)=>db(rms(music,8*i,8*i+8))));
    if(peak>.81 || !Number.isFinite(peak)) throw Error('Invalid film bus');
    const bytes=frames*4, wav=Buffer.alloc(bytes+44);
    wav.write('RIFF'); wav.writeUInt32LE(bytes+36,4); wav.write('WAVEfmt ',8);
    wav.writeUInt32LE(16,16); wav.writeUInt16LE(1,20); wav.writeUInt16LE(2,22);
    wav.writeUInt32LE(rate,24); wav.writeUInt32LE(rate*4,28);
    wav.writeUInt16LE(4,32); wav.writeUInt16LE(16,34);
    wav.write('data',36); wav.writeUInt32LE(bytes,40);
    for(let i=0;i<frames;i++)
        for(let ear=0;ear<2;ear++){
            const value=round(music[ear][i]*32767+(random()-random())*.5);
            wav.writeInt16LE(value,44+4*i+ear*2);
        }
    fs.mkdirSync(path.dirname(out),{recursive:true});
    fs.writeFileSync(out,wav);
    console.log('PCM-16 stereo,',rate,'Hz,',frames,'frames:',out);
}

movementOne();
movementTwo();
hall(counterpoint,.37,.848,.42);
seaBed();
story();
hall(fx,.267,.786,.365);
print();
