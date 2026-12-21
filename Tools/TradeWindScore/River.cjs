/*
 * The Drowned Road | 沉没的古道
 * Original 24-bar loop. Synthesizer and score in concert pitch, no samples.
 * Render from the repository root with Node and an FFmpeg build with libvorbis:
 *   node Tools/TradeWindScore/River.cjs [path/to/ffmpeg]
 * The second optional argument overrides the .ogg destination.
 */
'use strict';
const path = require('node:path');
const fs = require('node:fs');
const {spawnSync} = require('node:child_process');
const {min, max, ceil, round, exp, sin, cos, sqrt, PI} = Math;
const tau = 2*PI, sampleRate = 48000;
const bars = [3.96,3.87,3.61,3.92,3.73,3.54,3.51,3.87,
              3.41,3.25,3.32,3.92,3.67,3.49,3.43,3.45,
              3.49,3.63,3.70,3.92,3.92,3.89,4.03,4.29];
const down = [0];
for (const duration of bars) down.push(down.at(-1)+duration);
const frames = round(sampleRate*down.at(-1));
const array = n => new Float32Array(n);
const stereo = () => [array(frames),array(frames)];
const winds = stereo(), strings = stereo(), choir = stereo(), brass = stereo(), skins = stereo();
const times = (b,p=0) => {
    const k = b+Math.floor(p/4);
    if (k<0) return (4*b+p)*bars[0]/4;
    if (k>=bars.length) return down.at(-1)+(4*(b-bars.length)+p)*bars.at(-1)/4;
    return down[k]+bars[k]*(b+p/4-k);
};
const clamp = x => min(1,max(0,x));
const smooth = x => {const t=clamp(x); return t*t*(3-2*t);};
const wrap = n => (n+frames)%frames;
let seed = 413854;
function random() {
    seed = (Math.imul(seed,1664525)+1013904223)>>>0;
    return seed/4294967296;
}
const rand = () => 2*random()-1;
const pitch = n => 440*2**((n-69)/12);
const bell = (hz,center,width) => exp(-.5*((hz-center)/width)**2);

// Spectral envelopes. Each player gets a different set of body resonances.
// The two endpoints of a table pair are phase-locked so crescendi can
// brighten a held note without retriggering or phasing out the fundamental.
const size=1024;
function tables(type,f) {
    const warm=array(size+1), forte=array(size+1);
    const shift=1+.04*rand();
    let rms=0;
    for (let h=1;h<=min(105,12000/f);h++) {
        const hz=h*f*shift, peak=(c,w)=>bell(hz,c,w);
        let v, brightness;
        switch(type) {
            case 'bow':
                v=(.32+.75*peak(295,48)+.9*peak(453,71)+.62*peak(570,100)
                    +.47*peak(1290,290)+1.05*peak(2610,510)+.71*peak(3480,515))
                   *h**(-.87)*(.88+.34*rand());
                brightness=exp(-hz/2170);
                break;
            case 'horn':
                v=(.68+1.1*peak(465,235)+.52*peak(1160,450))*h**(-.51)*exp(-hz/1860);
                brightness=exp(-hz/565);
                break;
            case 'alto':
                v=(.025+.64*peak(361,94)+.7*peak(842,163)+.23*peak(2400,140)
                   +.11*peak(3320,260))*h**(-.5);
                brightness=.28+.94*peak(330,165);
                break;
            case 'open':
                v=(.023+.73*peak(714,142)+.69*peak(1130,127)+.22*peak(2510,197)
                   +.1*peak(3120,180))*h**(-.58);
                brightness=.26+.75*peak(625,192);
                break;
            case 'cor':
                v=(.32+1.15*peak(480,220)+1.22*peak(1190,275)+.36*peak(2100,467)
                   +.16*peak(3480,220))*h**(-.76)*(h===2?.62:1);
                brightness=exp(-hz/1200);
                break;
            case 'silver':
                v=exp(-1.25*(h-1))+(h===3?.12:0);
                brightness=1/h;
                break;
            default: throw Error(type);
        }
        const aa=v*brightness, bb=v*exp(-hz/9100);
        rms+=.5*(aa*.35+.65*bb)**2;
        const offset=tau*random();
        for(let j=0;j<size;j++) {
            const w=cos(j*h*tau/size+offset);
            warm[j]+=w*aa;
            forte[j]+=w*bb;
        }
    }
    warm[size]=warm[0]; forte[size]=forte[0];
    return [warm,forte,1/sqrt(rms)];
}

// type, section, players, attack, release, spread, pitch scatter, vibrato,
// breath/bow noise, brightness. A section's envelopes and vibrati are independent.
const desks = {
    pedal:  ['bow',strings,3,.43,.58,.28,4,.6,.032,.28],
    divisi: ['bow',strings,5,.53,.47,.39,7,6,.037,.35],
    line:   ['bow',strings,7,.235,.30,.45,7,9,.037,.62],
    pulse:  ['bow',strings,3,.074,.17,.39,6,4,.047,.41],
    solo:   ['cor',winds,1,.138,.129,0,.8,12,.067,.31],
    echo:   ['silver',winds,1,.13,.163,0,.9,9,.15,.49],
    call:   ['horn',brass,4,.18,.26,.41,4,3,.018,.84],
    shade:  ['horn',brass,3,.45,.41,.34,3,2,.012,.23],
    choir:  ['alto',choir,6,.53,.48,.47,10,13,.038,.50],
    song:   ['open',choir,7,.43,.43,.58,10,15,.055,.73]
};
function note(key,n,start,stop,gain,pan=0,expression=1) {
    const [type,track,count,attack,release,width,scatter,vib,air,pressure]=desks[key];
    for (let k=0;k<count;k++) {
        const dur=stop-start;
        const rise=min(dur*.54,attack*(1+.12*rand()));
        const tail=min(.38*dur+.05,release*(1+.18*rand()));
        const s=round((start-rise*.55+min(.06,rise*.13)*rand())*sampleRate);
        const length=round((dur+(rise+tail)*.55)*sampleRate);
        const seat=pan+width*((k+.5)*2/count-1);
        const f=pitch(n+rand()*scatter/100);
        const [a,b,compensate]=tables(type,f);
        const left=sqrt((1-seat)*.5),right=sqrt((1+seat)*.5);
        const level=compensate*gain*(1+.08*rand())/sqrt(count);
        const vibrato=(4.98+.63*rand())*tau,depth=vib*(1+.36*rand())*.00057762;
        const bow=1.1+rand()*.33, breath=tau*random(), phase=tau*random();
        const scoop=(key==='solo'?.017:key==='call'?.006:.009)*(.84+.3*rand());
        const bowAccent=type==='bow' || key==='call' ? .32 : .10;
        let cursor=random()*size,low=0,high=0;
        let index=wrap(s);
        for (let i=0;i<length;i++) {
            const t=i/sampleRate,u=i/length;
            const wave=sin(vibrato*t+breath+.33*sin(4.7*t+phase));
            const lean=sin(PI*u);
            const attackPressure=bowAccent*(1-smooth((t-rise)/.22));
            const pressureNow=.61+.37*lean+.078*sin(tau*bow*t+phase)+.035*wave+attackPressure;
            const env=smooth(t/rise)*smooth((length-i)/(sampleRate*tail));
            const tint=clamp(pressure*pressureNow*expression*(.60+.4*env));
            const q=cursor|0, frac=cursor-q;
            const x=a[q]+(a[q+1]-a[q])*frac,y=b[q]+(b[q+1]-b[q])*frac;
            high+=.5*(rand()-high); low+=.17*(high-low);
            const hiss=(high-low)*air*(1+1.74*(1-env));
            const signal=(x+(y-x)*tint+hiss/compensate)*level*env*pressureNow;
            track[0][index]+=signal*left;
            track[1][index]+=signal*right;
            const ratio=1+depth*wave*smooth(t/.35)+.0011*sin(5.7*t+phase)
                         -scoop*(1-smooth(t/rise))-.002*(1-env);
            cursor+=size*f/sampleRate*ratio;
            if(cursor>=size)cursor-=size;
            if(++index===frames)index=0;
        }
    }
}

// Struck membrane modes are weakly inharmonic. A pitch drop and a mallet
// transient keep the attack clear of sustained double bass fundamentals.
function drum(time,n,gain) {
    const start=round(time*sampleRate), duration=2.85;
    const fundamental=pitch(n);
    let low=0,mid=0;
    for (let i=0;i<duration*sampleRate;i++) {
        const t=i/sampleRate;
        const x=tau*fundamental*(t+.0033*(1-exp(-25*t)));
        low+=.032*(rand()-low); mid+=.14*(low-mid);
        const hit=(low-mid)*3.8*exp(-23*t)+mid*2*exp(-8*t);
        const skin=.85*sin(x)*exp(-1.83*t)+.54*sin(1.495*x)*exp(-2.5*t)
               +.38*sin(2.02*x)*exp(-3.3*t)+.24*sin(2.42*x)*exp(-4.67*t)
               +.13*sin(3.48*x)*exp(-7*t);
        const v=(hit+skin)*gain*smooth(t/.006)*smooth((duration-t)/.5);
        const j=wrap(start+i);
        skins[0][j]+=v*.66;
        skins[1][j]+=v*.74;
    }
}
function suspended(time,gain) {
    for (let c=0;c<2;c++) {
        let lo=0,hi=0;
        for(let i=0;i<6*sampleRate;i++){
            const t=i/sampleRate-2;
            hi+=.71*(rand()-hi); lo+=.21*(hi-lo);
            const env=t<0?smooth((2+t)/2)**2:exp(-1.5*t)*smooth(4-t);
            skins[c][wrap(round(time*sampleRate)-2*sampleRate+i)]+=(hi-lo)*env*gain;
        }
    }
}

// A single plucked course rings through adjacent pitches of the harmony.
function harp(b,beat,tones,volume) {
    for(let k=0;k<tones.length;k++) {
        const at=round(sampleRate*(times(b,beat)+.074*k+rand()*.008));
        const f=pitch(tones[k]), pan=-.39+.04*k;
        const length=round(sampleRate*4.2);
        for(let harmonic=1;harmonic<=14;harmonic++) {
            const w=tau*f*harmonic*(1+.000058*harmonic*harmonic)/sampleRate;
            const damping=exp(-(.55+.004*f+.47*harmonic)/sampleRate);
            let gain=volume*sin(harmonic*.68)*1.65/harmonic**1.27;
            for(let i=0;i<length && Math.abs(gain)>.00001;i++) {
                const v=sin(w*i)*gain*smooth(i/145)*smooth((length-i)/24000);
                const idx=wrap(at+i);
                winds[0][idx]+=v*(.65-pan*.35);
                winds[1][idx]+=v*(.65+pan*.35);
                gain*=damping;
            }
        }
    }
}

// Quarter-note positions, concert MIDI pitches. In the opening phrase the
// suspended ninth leans down to C before climbing through Eb to G. The first
// four bars return in full light, now in horns and upper strings.
const call = [
    [.58,62,.85,.76], [1.45,60,.48,.70], [1.95,63,1.03,.94], [3,67,2.27,1],
    [5.23,65,.58,.86], [5.83,63,.97,.72], [6.83,60,.96,.65],
    [8.12,58,1.32,.75], [9.45,63,.55,.8], [10,62,.96,.8], [10.96,67,.93,.91],
    [12,65,1.94,.85], [14.01,60,.55,.67], [14.55,62,.97,.71]
];
const answer = [
    [0,56,.91,.73], [.92,60,1,.8], [1.94,67,1.5,1], [3.45,65,.49,.86],
    [4,63,2.53,.87], [6.6,62,.41,.69], [7.02,60,.9,.72],
    [8.02,58,.97,.81], [9,62,1,.85], [10,65,1,.9], [11,68,.92,.92],
    [12.03,67,2.19,.83], [14.31,63,1.2,.66]
];
const ridge = [
    [0,65,1.36,.92], [1.38,62,.52,.70], [1.91,65,1,.85], [2.92,69,1.08,1.12],
    [4,70,2.08,1.14], [6.09,68,.49,.88], [6.65,67,.49,.74], [7.15,65,.8,.76],
    [8.02,63,1.49,.9], [9.54,65,.47,.77], [10.02,68,1.47,1.06], [11.5,67,.43,.88],
    [12,62,1.93,.88], [14,59,1.23,.8]
];
const light = [
    [0,67,1,.94], [1,70,.94,1.09], [2,75,2.99,1.23],
    [5,73,.98,1], [6,70,1.53,.92], [7.55,68,.44,.76],
    [8,67,1.5,.96], [9.52,65,.48,.84], [10,63,.9,.8], [11,60,.93,.77],
    [12.04,65,1.84,.82], [14,62,1.9,.67], [16,60,3.43,.57]
];
const memory = [
    [1.03,74,.9,.73], [1.98,72,.51,.62], [2.51,75,.93,.8], [3.46,79,2.31,.9],
    [5.82,77,.75,.79], [6.62,74,.99,.73], [7.92,72,1.52,.71], [9.5,68,.41,.54],
    [10,67,1,.66], [11,65,.8,.59], [12.18,67,2.47,.65]
];
function phrase(b,part,key,volume,pan,octave=0,shift=0,exp=1) {
    for(const [p,n,len,dyn=1] of part) {
        const from=times(b,p)+shift;
        const to=times(b,p+len)+shift;
        note(key,n+12*octave,from,to,dyn*volume,pan,exp*(.5+.5*dyn));
    }
}

// Bass, cello, viola, 2nd and 1st violin. The harmony changes from C minor
// via a brief Dorian IV to the remote flat VI of Eb in the last statement.
const voicings = [
    [36,48,55,63,70], [32,48,55,60,63], [31,46,55,63,70], [34,46,53,62,65],
    [29,48,56,63,67], [31,46,55,63,70], [34,46,53,62,65], [36,48,55,63,67],
    [29,48,57,60,65], [32,48,56,63,70], [29,48,56,63,68], [31,43,50,60,67],
    [36,48,55,63,70], [32,48,55,60,63], [31,46,55,63,70], [34,46,53,62,65],
    [39,46,55,63,70], [35,47,54,63,70], [32,48,55,60,63], [34,46,53,62,65],
    [36,48,55,63,67], [34,46,55,62,65], [32,48,53,60,63], [31,43,55,60,67]
];
const intensity = [.44,.57,.50,.51,.68,.57,.72,.54,
                   .86,.86,.96,.88,1.1,1.04,1.02,1.05,
                   1.24,1.11,1,.84,.61,.46,.40,.34];
const seats = [.22,.37,-.09,.18,-.44];
function foundation(b) {
    const chord=voicings[b], t=down[b], end=down[b+1], weight=intensity[b];
    for(let voice=0;voice<5;voice++) {
        let root=chord[voice],g=[.115,.107,.098,.079,.055][voice]*weight;
        if (voice>2 && (b===0 || b>=21)) g*=.56;
        if (voice===4 && b>=12 && b<20) root+=12;
        if (voice===0 && b===0) g*=.54;
        if (voice===3 && b===11) {
            note('divisi',60,t, times(b,2),g,seats[voice]);
            note('divisi',59,times(b,2),end,g,seats[voice]);
        } else {
            note(!voice?'pedal':'divisi',root,t,end,g,seats[voice],.6+.43*weight);
        }
    }
    // The oars give way to a quiet, separated bow pulse on the inside desks.
    if(b>=4 && b<20) {
        const [bass,celli,violas,violins]=chord;
        let pattern=b<8 ? [[0,celli,.94],[2,violas,.56],[3.46,celli,.38]]:
              [[0,celli,1],[.74,violas,.68],[1.48,celli,.58],[2,violas,.9],
               [2.74,celli,.55],[3.48,violas,.57]];
        if(b===11)pattern=[[0,celli,1],[.75,violas,.73],[1.5,celli,.53],[2,violas,.75]];
        if(b===19)pattern=[[0,celli,1],[1.54,violas,.73],[2,celli,.79]];
        for(const [p,n,v] of pattern) {
            let from=times(b,p)+rand()*.013;
            note('pulse',n,from,from+.32,.073*weight*v,.31,weight);
        }
        note('shade',bass+12,t,end,.069*weight,.16,weight);
        if (b>=8)note('shade',violas,t,end,.071*weight,-.28,weight);
        if (b>=12 && b<20)note('shade',violins,t,end,.052*weight,-.13,weight);
    }
}
function voices(b) {
    const [,tenor,alto,upper]=voicings[b],weight=intensity[b];
    const open=b>=12 && b<19;
    const character=open?'song':'choir';
    const from=down[b],to=down[b+1];
    const v=weight*(open?1:.84);
    for(const [n,pan,g] of [[tenor,.26,.073],[alto,-.09,.08],[upper,-.27,.068]]) {
        if (b===11 && n===60) continue;
        note(character,n,from,to,g*v,pan);
    }
}

console.time('render');
console.log('Downbeats',down.map(x=>x.toFixed(2)).join(' '));
phrase(0,call,'solo',.144,-.105);
phrase(4,answer,'solo',.142,-.105);
phrase(4,answer,'line',.095,.28,-1,.07);
phrase(6,[[0,77,1.44],[1.54,75,.43],[2,74,1.95],[4,72,2.75]],'echo',.068,.17);
phrase(8,ridge,'line',.191,-.39);
phrase(8,ridge,'call',.151,-.14,-1,.04,.85);
phrase(12,call,'call',.214,-.16);
phrase(12,call,'line',.149,-.37,1,.017);
phrase(12,call,'choir',.063,.12,0,.063);
phrase(16,light,'call',.234,-.16,-1,0,1.07);
phrase(16,light,'line',.172,-.39,0,.02);
phrase(16,light,'song',.091,.04,0,.043);
phrase(20,memory,'echo',.143,.17);
phrase(20,memory.slice(0,4),'solo',.055,-.105,-1,.13);
for(let b=0;b<bars.length;b++) {
    foundation(b);
    if(b===1 || b===2 || b===3 || b>=7 && b<=21)voices(b);
}
for(const [b,p,n,g] of [[4,0,36,.26],[6,2,34,.18],[8,0,41,.39],[9,0,32,.37],
    [10,0,41,.39],[10,3.5,41,.19],[11,0,31,.59],[12,0,36,.81],[13,0,32,.46],
    [14,0,31,.52],[14,3,31,.18],[15,0,34,.44],[15,2,34,.32],[16,0,39,.93],
    [17,0,35,.56],[18,0,32,.47],[19,0,34,.38],[20,0,36,.32]]) {
    drum(times(b,p)-.012+rand()*.018,n,g);
}
for(let i=0;i<14;i++)drum(times(15,2.55+i*.096)+rand()*.007,34,.037+.0065*i);
suspended(down[8],.022); suspended(down[12],.044); suspended(down[16],.06);
harp(0,.03,[48,55,63,74],.112);
harp(1,-.14,[44,51,60,67,75],.103);
harp(2,-.06,[43,58,67],.075);
harp(3,2.05,[53,62,70],.056);
harp(4,-.16,[41,48,56,63,67],.133);
harp(7,.38,[48,55,63,70,74],.114);
harp(20,-.16,[48,55,63,70,74],.143);
harp(21,1.56,[50,55,62,70],.091);
harp(22,-.12,[44,53,60,68],.112);
harp(23,.58,[43,55,60,67],.069);

// Shared hall. Pre-roll the end of the cue through the diffusion network,
// tone filters and gain follower; the hall is already ringing at sample 0.
const main=stereo(),send=stereo();
function mix(stem,gain,depth) {
    for (let ch=0;ch<2;ch++) {
        const dry=stem[ch], other=stem[1-ch];
        for(let i=0;i<frames;i++) {
            const tap=other[wrap(i-983-412*ch)]*.13+dry[wrap(i-1743+524*ch)]*.105;
            main[ch][i]+=gain*(dry[i]+tap);
            send[ch][i]+=gain*depth*(dry[i]+tap);
        }
    }
}
mix(winds,1,.65); mix(strings,1,.54); mix(choir,.88,.94); mix(brass,1.08,.66); mix(skins,1,.62);
const preroll=6*sampleRate;
function hall() {
    const lines=[1237,1493,1637,1789,1879,2063,2207,2437,2539,2797,3049,3169,
                 3323,3617,3727,3967].map(array);
    const indices=new Uint16Array(16),damped=array(16);
    const decay=lines.map(x=>10**(-3*x.length/(sampleRate*3.6)));
    for (let t=-preroll;t<frames;t++) {
        const i=t<0?frames+t:t;
        let sum=0;
        for(let k=0;k<16;k++) {
            const f=lines[k][indices[k]];
            damped[k]+=.43*(f-damped[k]);
            sum+=damped[k];
        }
        for(let k=0;k<16;k++) {
            const input=send[k&1][i]*(k&2?-.26:.26);
            lines[k][indices[k]]=input+decay[k]*(damped[k]-.125*sum);
            if(++indices[k]===lines[k].length)indices[k]=0;
        }
        if(t>=0) {
            main[0][i]+=.52*(damped[0]-damped[3]+damped[4]-damped[7]-damped[8]+damped[11]-damped[12]+damped[15]);
            main[1][i]+=.52*(damped[1]+damped[2]-damped[5]-damped[6]+damped[9]+damped[10]-damped[13]-damped[14]);
        }
    }
}
hall();
const raw=Buffer.alloc(8*frames);
const db=x=>(20*Math.log10(x)).toFixed(1);
let envelope=0,volume=1,peak=0,power=0;
const sub=[0,0],body=[0,0],dark=[0,0];
const expression = [[0,.82],[3.7,.84],[12,.71],[14.7,.64],[15.5,.92],
    [23,.92],[26.81,.88],[29.45,.69],[30.31,1.03],[37,.99],[40,.96],
    [42.91,.59],[43.91,1.09],[52,1.02],[57.97,1.18],[63.5,1.1],
    [68.8,.96],[72.52,.84],[76.5,.78],[81.1,.68],[87,.68],[88.82,.82]];
let segment=0;
for(let t=-preroll;t<frames;t++) {
    const i=t<0?frames+t:t;
    const seconds=i/sampleRate;
    if (!i)segment=0;
    while(segment+2<expression.length && seconds>expression[segment+1][0])segment++;
    const [a,va]=expression[segment], [b,vb]=expression[segment+1];
    const fader=va+(vb-va)*smooth((seconds-a)/(b-a));
    const p=(main[0][i]**2+main[1][i]**2)*.5;
    envelope+=(p-envelope)*(p>envelope?.00086:.000053);
    const target=(1+envelope/.029)**(-.28);
    volume+=(target-volume)*(target<volume?.001:.00005);
    for(let ch=0;ch<2;ch++) {
        const dry=main[ch][i];
        sub[ch]+=.003*(dry-sub[ch]);
        body[ch]+=.058*(dry-body[ch]);
        dark[ch]+=.411*(dry-dark[ch]);
        const sweet=dry-sub[ch]-.087*(body[ch]-sub[ch])+.26*(dry-dark[ch]);
        if(t>=0) {
            const x=.90*Math.tanh(volume*sweet*1.12*fader);
            peak=max(peak,Math.abs(x)); power+=x*x;
            raw.writeFloatLE(x,8*i+4*ch);
        }
    }
}
if(!Number.isFinite(power) || !(peak>0)) throw Error('Invalid render');
console.log('Mix RMS',db(sqrt(power/(2*frames))),'peak',db(peak),'dBFS');
const target=process.argv[3] || path.resolve(__dirname,
    '../../Assets/ShaderLabCourse/Showcase/TidalEye/TradeWind/Resources/TradeWindScore/HighRiver.ogg');
const encode=spawnSync(process.argv[2]||'ffmpeg',[
    '-loglevel','error','-y','-f','f32le','-ar',String(sampleRate),'-ac','2','-i','pipe:0',
    '-codec:a','libvorbis','-q:a','7','-metadata','title=The Drowned Road',target],
    {input:raw,windowsHide:true});
if (encode.error) throw encode.error;
if (encode.status!==0) throw Error(String(encode.stderr));
console.log(target,fs.statSync(target).size,'bytes');
console.timeEnd('render');
