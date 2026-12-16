/*
 * THE TIDE CLOCK / 潮汐之钟
 * Original 32-bar score for three additive, sample-synchronous stems.
 * From the project root run: node Tools/TradeWindScore/render.cjs
 * Node built-ins only. The sampler uses the local Windows GM instrument bank.
 * To supply an alternate compatible GM DLS bank, set TIDE_DLS to its full path.
 * No instrument bank files or isolated instrument samples are exported.
 */
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const destination = path.resolve(__dirname,
    '../../Assets/ShaderLabCourse/Showcase/TidalEye/TradeWind/Resources/TradeWindScore');
const bank = fs.readFileSync(process.env.TIDE_DLS ||
    path.join(process.env.WINDIR || 'C:/Windows', 'System32/drivers/gm.dls'));
const rate = 32000, seconds = 64, frames = rate * seconds, tau = 2*Math.PI;
const {sin, cos, exp, min, max, sqrt, abs, round, floor} = Math;
let seed = 0x5553aa91;
function random() {
    seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
    return seed / 4294967296;
}
const signed = () => 2*random()-1;
const array = n => new Float32Array(n);
const stereo = () => [array(frames), array(frames)];
const base = stereo(), flow = stereo(), glory = stereo();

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
        const frame=(position+i+frames)%frames, t=i/rate;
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
        stem[0][frame]+=low*env*left;
        stem[1][frame]+=low*env*right;
        cursor+=speed*(1+.000578*vibrato*min(1,t*3.5)*sin(tau*flutter*t+phase));
    }
}

// Harmony: D major, B minor, borrowed G minor. Each voicing is ordered
// bass / lower divisi / inner voice / upper voice / colour / top.
const chords={
    D:[38,50,57,62,66,69], A6:[37,52,57,61,64,69],
    Bm:[35,54,59,62,66,69], G:[31,50,55,59,62,66],
    D6:[30,50,57,62,66,69], Em:[40,52,55,59,62,66],
    As:[33,52,57,62,64,69], A:[33,52,57,61,64,69],
    B6:[38,50,54,59,62,66], Gm:[34,50,55,58,62,67],
    D5:[33,50,57,62,66,69], A7:[33,52,55,61,64,69]
};
const progression=[
    'D','A6','Bm','G','D6','Em','As','A',
    'Bm','G','D6','A','Em','B6','G','A',
    'D','A6','Bm','G','D6','Gm','As','A7',
    'Bm','G','D5','A','G','Em','As','A'
];
// Six eighths per bar, dotted quarter = 60. Triples are onset, length,
// pitch. Breaths and pickups carry phrases over the barline.
const air=[
    [0,2,69, 2,1,74, 3,2,76, 5,1,78],
    [0,3,76, 3,2,73, 5,1,69],
    [0,3,71, 3,1,73, 4,2,74],
    [0,4.5,71, 5,1,69],
    [0,2,66, 2,1,69, 3,2,74, 5,1,76],
    [0,2,79, 2,1,78, 3,2.7,76],
    [0,3.6,74, 4,1,71, 5,1,69],
    [0,4.7,73],
    [0,2,66, 2,1,71, 3,2,74, 5,1,78],
    [0,2,79, 2,1,78, 3,2,74, 5,1,71],
    [0,3,69, 3,2,66, 5,1,69],
    [0,4.3,76, 5,1,73],
    [0,1,71, 1,1,73, 2,1,74, 3,2,76, 5,1,79],
    [0,3,78, 3,2,74, 5,1,71],
    [0,2.8,74, 3,2.6,79],
    [0,3.8,76, 4,1,69, 5,1,73],
    [0,2,74, 2,1,76, 3,2,78, 5,1,81],
    [0,2,83, 2,1,81, 3,2,76, 5,1,73],
    [0,2,74, 2,1,76, 3,3,78],
    [0,2,79, 2,1,78, 3,2.6,74],
    [0,3,69, 3,2,74, 5,1,78],
    [0,2.5,79, 3,2,82, 5,1,79],
    [0,3,81, 3,2,76, 5,1,74],
    [0,3.8,73, 4,1,71, 5,1,69],
    [0,2,71, 2,1,73, 3,2,74, 5,1,78],
    [0,3,79, 3,1,78, 4,2,74],
    [0,3,69, 3,2,74, 5,1,76],
    [0,3.8,73, 4,1,69, 5,1,66],
    [0,3,67, 3,2,71, 5,1,74],
    [0,2,76, 2,1,74, 3,3,71],
    [0,3,69, 3,2.7,74],
    [0,3.8,73, 5,1,64]
];

// Tempo breath is shared by every stem. Each phrase ends on an exact bar.
function beat(n) {
    const u=n/6;
    return 2*u+.057*sin(tau*u/8)+.014*sin(tau*u/2);
}
const intensity=[
    .64,.62,.71,.66,.75,.81,.76,.53,
    .7,.72,.66,.83,.81,.89,.93,.84,
    .96,.98,1,.92,.84,.78,.91,.75,
    .89,.8,.74,.77,.7,.63,.52,.46
];
const fingers=[[1,3,4,5,4,3],[1,2,3,4,5,4],[2,3,5,4,3,2],[1,3,4,5,2,4]];
const response=[
    [62,64],[61,57],[54,57],[59,62],
    [62,57],[59,62],[64,62],[61,64],
    [62,59],[55,59],[57,62],[64,61],
    [59,55],[54,59],[62,67],[64,61],
    [66,69],[69,64],[66,62],[59,62],
    [57,62],[62,58],[57,62],[61,55],
    [54,59],[55,59],[62,66],[64,61],
    [62,59],[55,59],[57,64],[61,57]
];
for(let i=0;i<32;i++) {
    const a=chords[progression[i]], weight=intensity[i], section=floor(i/8);
    const line=air[i], at=x=>beat(6*i+x), start=at(0);
    const note=(stem,patch,pitch,pos,len,amp,pan,detune)=>
        play(stem,patch,pitch,at(pos),at(pos+len)-at(pos),amp*weight,pan,detune);

    // Base: warm opening, bowed legs under the melody and a central lyrical voice.
    note(base,piano,a[0]+12,0,4.1,.39,.06);
    note(base,piano,a[3],.08,3.45,.2,-.09);
    note(base,piano,a[4],.15,3.39,.15,-.1);
    note(base,bass,a[0],-.16,5.87,.244,.13);
    note(base,cello,a[1],-.08,5.7,.127,.27,-2);
    for(let j=2;j<5;j++) {
        const gain=[0,0,.146,.134,.105][j];
        note(base,violin,a[j],-.48+j*.023,6.29,gain,-.52+j*.2,-5);
        note(base,violin,a[j],-.36+j*.034,6.18,gain*.76,.65-j*.29,5);
    }
    for(let j=0;j<line.length;j+=3) {
        const [x,d,n]=line.slice(j,j+3);
        const patch=section===1?reed:i>=28?clarinet:flute;
        note(base,patch,n,x,d-.12,.325*(j===0?1.1:.97),-.14);
        if(section===2) note(base,violin,n-12,x-.12,d,.104,.24,-2);
        if(d>=2.5 || j===0) note(base,harp,n,x+.09,min(2.7,d),.102,.29);
        // Glory: the low horn takes up the call as first violins answer above.
        note(glory,horn,n-12,x-.14,d+.08,.291,-.29,-2);
        note(glory,violin,n,x-.26,d+.19,.17,-.52,5);
        note(glory,violin,n,x-.19,d+.15,.124,.47,-4);
    }

    // Flow: a rippling harp ostinato passes to pizzicato violas and cor anglais.
    const pattern=fingers[(i+section)%4];
    for(let k=0;k<6;k++) {
        const strength=[1,.66,.81,.96,.59,.73][k];
        const pitch=a[pattern[k]];
        note(flow,harp,pitch,k,2.85,.335*strength,-.43);
        if(k===0||k===3) note(flow,pizz,a[k===0?1:2],k+.045,1.46,.271,.42);
        if(k===2||k===5) note(flow,piano,pitch+12,k-.015,2.18,.127,.52);
        if((i%4===1 && k===3)||(k===5 && i%4===2))
            note(flow,harp,a[4]+12,k+.53,1.96,.157,.3);
    }
    const [lo,hi]=response[i];
    note(flow,cello,lo,0,2.91,.195,.36,-4);
    note(flow,cello,hi,3,2.97,.179,.36,-4);
    if(i%4===3 || i%4===1) {
        note(flow,clarinet,hi,2.88,2.04,.124,.13);
        note(flow,clarinet,lo,4.94,1.09,.107,.13);
    }

    note(glory,bass,a[0],0,3.67,.28,.01);
    note(glory,horn,a[2],-.2,5.25,.168,.28,4);
    note(glory,violin,a[4]+12,-.24,5.85,.076,.62,-6);
    for(const k of [0,2,3,5]) {
        const down=k%3===0;
        note(glory,cello,a[down?1:2],k-.06,down?1.42:.69,down?.214:.15,.26);
        if(i%4!==3 || k===0)
            note(glory,pizz,a[down?2:3],k+.02,1.32,.182,-.24);
    }
    if(i%2===0 || i%8===5) {
        note(glory,timp,a[0],0,2.8,i%8===0?.71:.48,-.03);
        if(i%4===2) note(glory,timp,a[0]+7,3,1.95,.29,.02);
    }
    if(i%8===7) {
        for(let j=0;j<4;j++) note(glory,timp,40,4+j*.5,1,.084+j*.041,.02);
    }
    if(i%8===0) {
        // Brushed cymbal that swells into a new section and trails over its downbeat.
        for(let ear=0;ear<2;ear++){
            let smooth=0,low=0;
            for(let j=-rate*2;j<rate*3;j++) {
                const t=j/rate,x=signed();
                smooth+=.68*(x-smooth); low+=.21*(smooth-low);
                const env=t<0?exp(t*1.96):exp(-t*1.38);
                glory[ear][(frames+round(start*rate)+j)%frames]+=(smooth-low)*env*.091;
            }
        }
    }
}

// Stereo hall with eight damped, mutually coupled delay lines. Render the
// preceding period first so all reflections are continuous across the join.
function hall(stem) {
    const [l,r]=stem, delays=[1153,1297,1511,1601,1747,1879,2039,2143].map(array);
    const state=array(8), idx=new Uint32Array(8);
    const [wetL,wetR]=stereo();
    for(let k=-frames;k<frames;k++) {
        const t=(k+frames)%frames, a=l[t], b=r[t];
        let sum=0;
        for(let i=0;i<8;i++) {
            const x=delays[i][idx[i]];
            state[i]+=.54*(x-state[i]);
            sum+=state[i];
        }
        for(let i=0;i<8;i++) {
            const dl=delays[i];
            const input=i%2?a:b;
            dl[idx[i]]=(i&2?-input:input)*.327+.82*(state[i]-.25*sum);
            if(++idx[i]>=dl.length) idx[i]=0;
        }
        if(k>=0) {
            wetL[k]=state[0]-state[2]+state[4]+state[6];
            wetR[k]=state[1]+state[3]-state[5]+state[7];
        }
    }
    for(let k=0;k<frames;k++) {
        l[k]+=.292*wetL[k];
        r[k]+=.292*wetR[k];
    }
    for(const channel of stem) {
        let dc=0;
        for(let i=-rate;i<frames;i++) {
            const x=channel[(frames+i)%frames];
            dc+=.0043*(x-dc);
            if(i>=0) channel[i]=x-dc;
        }
    }
}

function rms([l,r]) {
    let power=0;
    for(let k=0;k<frames;k++) power+=l[k]*l[k]+r[k]*r[k];
    return sqrt(power/(2*frames));
}
function scale(stem,mult) {
    for(const side of stem)
        for(let k=0;k<frames;k++) side[k]*=mult;
}
function wav(name,stem) {
    const bytes=frames*4, wav=Buffer.alloc(44+bytes);
    wav.write('RIFF'); wav.writeUInt32LE(bytes+36,4);
    wav.write('WAVEfmt ',8); wav.writeUInt32LE(16,16);
    wav.writeUInt16LE(1,20); wav.writeUInt16LE(2,22);
    wav.writeUInt32LE(rate,24); wav.writeUInt32LE(rate*4,28);
    wav.writeUInt16LE(4,32); wav.writeUInt16LE(16,34);
    wav.write('data',36); wav.writeUInt32LE(bytes,40);
    for(let i=0;i<frames;i++) for(let ear=0;ear<2;ear++) {
        const sample=round(stem[ear][i]*32767+.5*(random()-random()));
        wav.writeInt16LE(sample,44+4*i+ear*2);
    }
    fs.writeFileSync(path.join(destination,name+'.wav'),wav);
    console.log(name,frames,'stereo frames, RMS dBFS', (20*Math.log10(rms(stem))).toFixed(2));
}
const stems=[base,flow,glory], names=['Base','Flow','Glory'];
for(let k=0;k<3;k++) {
    hall(stems[k]);
    scale(stems[k],[1,.62,.81][k]/rms(stems[k]));
}
// Bound every stem combination, including crossfades, without hard limiting.
let peak=0;
for(let ear=0;ear<2;ear++) for(let i=0;i<frames;i++) {
    const a=base[ear][i],b=flow[ear][i],c=glory[ear][i];
    peak=max(peak,max(0,a)+max(0,b)+max(0,c),-min(0,a)-min(0,b)-min(0,c));
}
if(!Number.isFinite(peak)||peak<1) throw new Error('Invalid master bus');
fs.mkdirSync(destination,{recursive:true});
for(let k=0;k<3;k++) {
    scale(stems[k],.794/peak);
    wav(names[k],stems[k]);
}
