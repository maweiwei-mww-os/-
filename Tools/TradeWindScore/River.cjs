/*
 * High Water Mark | 洪痕
 * Original 24-bar loop. Synthesizer and score in concert pitch, no samples.
 * Render from the repository root with Node and an FFmpeg build with libvorbis:
 *   node Tools/TradeWindScore/River.cjs [path/to/ffmpeg]
 * The second optional argument overrides the .ogg destination.
 * Set TRADEWIND_CUE=orchard for the spring village score.
 */
'use strict';
const path = require('node:path');
const fs = require('node:fs');
const {spawnSync} = require('node:child_process');
const {min, max, ceil, round, exp, sin, cos, sqrt, PI} = Math;
const tau = 2*PI, sampleRate = 48000;
const orchard=process.env.TRADEWIND_CUE==='orchard';
const bars = orchard ? Array.from({length:32},(_,i)=>[2.708,2.666,2.691,2.765,2.672,2.642,2.71,2.836][i%8]) :
             [4.31,4.22,4.05,4.37,3.95,4.15,3.60,3.67,
              3.84,3.73,3.47,3.66,3.84,3.75,3.49,3.64,
              3.77,4.20,3.38,4.61,4.48,4.22,4.11,4.64];
const down = [0];
for (const duration of bars) down.push(down.at(-1)+duration);
const frames = round(sampleRate*down.at(-1));
const array = n => new Float32Array(n);
const stereo = () => [array(frames),array(frames)];
const vowels = stereo(), winds = stereo(), strings = stereo(), choir = stereo(), brass = stereo(), skins = stereo();
const times = (b,p=0) => {
    const k = b+Math.floor(p/4);
    if (k<0) return (4*b+p)*bars[0]/4;
    if (k>=bars.length) return down.at(-1)+(4*(b-bars.length)+p)*bars.at(-1)/4;
    return down[k]+bars[k]*(b+p/4-k);
};
const clamp = x => min(1,max(0,x));
const smooth = x => {const t=clamp(x); return t*t*(3-2*t);};
const wrap = n => (n+frames)%frames;
let seed = 270621;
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
function tables(type,f,seat) {
    const warm=array(size+1), forte=array(size+1);
    const shift=1+.035*rand();
    // Cellos and basses have larger bodies, with lower first air modes.
    const body=seat==='pedal'?1.94:seat==='tenor'||seat==='pulse'?1.58:seat==='inner'?1.28:1;
    const stop=.8+.28*rand();
    let rms=0;
    for (let h=1;h<=min(105,12000/f);h++) {
        const hz=h*f*shift*body, peak=(c,w)=>bell(hz,c,w);
        let v, brightness;
        switch(type) {
            case 'bow':
                v=(.28+.75*peak(288,38)+.85*peak(443,60)+.48*peak(598,63)
                    +.61*peak(1100,245)+1.31*peak(2740,356)+.65*peak(3460,479))
                   *h**(-.87)*(.85+.49*rand())*(.91+.17*cos(h*stop));
                brightness=exp(-hz/1190);
                break;
            case 'horn':
                v=(.68+1.2*peak(405,201)+.74*peak(954,336))*h**(-.44)*exp(-hz/2110);
                brightness=exp(-hz/364);
                break;
            case 'trombone':
                v=(.4+peak(536,312)+.57*peak(1403,480))*h**(-.32)*exp(-hz/2050);
                brightness=exp(-hz/312);
                break;
            case 'silver':
                v=exp(-1.37*(h-1))+(h===3?.083:0);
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
    pedal:  ['bow',strings,3,.65,.74,.21,3,2.8,.037,.19],
    tenor:  ['bow',strings,4,.37,.51,.20,5,6,.046,.34],
    inner:  ['bow',strings,4,.34,.57,.32,6,8,.046,.36],
    hush:   ['bow',strings,5,.67,.71,.44,7,8,.032,.25],
    line:   ['bow',strings,6,.23,.26,.35,6,13,.041,.67],
    pulse:  ['bow',strings,3,.098,.24,.25,7,4,.056,.31],
    echo:   ['silver',winds,1,.125,.194,0,1.9,14,.34,.64],
    call:   ['horn',brass,4,.20,.31,.37,5.2,3,.014,.75],
    shade:  ['horn',brass,3,.46,.38,.41,3,2,.015,.19],
    stone:  ['trombone',brass,2,.23,.35,.31,4,1.8,.029,.57],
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
        const [a,b,compensate]=tables(type,f,key);
        const left=sqrt((1-seat)*.5),right=sqrt((1+seat)*.5);
        const level=compensate*gain*(1+.08*rand())/sqrt(count);
        const vibrato=(4.98+.63*rand())*tau,depth=vib*(1+.36*rand())*.00057762;
        const bow=1.1+rand()*.33, breath=tau*random(), phase=tau*random();
        const scoop=(key==='echo'?.021:key==='call'?.009:.012)*(.84+.3*rand());
        const bowAccent=key==='pulse'?.55:key==='stone'?.41:type==='bow'?.23:.096;
        const sway=.76+.39*random();
        const direction=rand()*.23;
        let coarse=0;
        let cursor=random()*size,low=0,high=0;
        let index=wrap(s);
        for (let i=0;i<length;i++) {
            const t=i/sampleRate,u=i/length;
            const wave=sin(vibrato*t+breath+.33*sin(4.7*t+phase));
            const lean=sin(PI*u);
            const attackPressure=bowAccent*(1-smooth((t-rise)/.22));
            const pressureNow=.63+.35*lean+.075*sin(tau*bow*t+phase)+.033*wave
                              +attackPressure+direction*(u*2-1);
            coarse+=.0034*(rand()-coarse);
            const env=smooth(t/rise)*smooth((length-i)/(sampleRate*tail));
            const tint=clamp(pressure*pressureNow*expression*(.4+.6*env)*sway+coarse*.43);
            const q=cursor|0, frac=cursor-q;
            const x=a[q]+(a[q+1]-a[q])*frac,y=b[q]+(b[q+1]-b[q])*frac;
            high+=.5*(rand()-high); low+=.17*(high-low);
            const hiss=(high-low)*air*(1+1.74*(1-env));
            const signal=(x+(y-x)*tint+hiss/compensate)*level*env*pressureNow;
            track[0][index]+=signal*left;
            track[1][index]+=signal*right;
            const ratio=1+depth*wave*smooth(t/.38)+.00125*sin(5.7*t+phase)+coarse*.009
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

// Wordless solo. One glottal clock keeps running over each slurred phrase.
// A breathy source excites four moving formants. Their settings follow the
// vowel, independently of vibrato. All slurs and dynamics are hand-placed.
function breathSong(bar,steps,volume,pan=0,transpose=0,delay=0,section=false) {
    const start=times(bar,steps[0][0])+delay;
    const end=times(bar,steps.at(-1)[0])+delay;
    const timesInSeconds=steps.map(([beat])=>times(bar,beat)+delay-start);
    const pre=.49, length=round((end-start+pre+.42)*sampleRate);
    const stereoGain=[sqrt(.5-pan*.5),sqrt(.5+pan*.5)];
    const track=section?choir:vowels;
    const body=(transpose<0?.86:1)*(1+.037*rand());
    const drift=.034*rand();
    const size=2048;
    const source=array(size+1);
    for(let h=1;h<=24;h++)for(let i=0;i<size;i++)
        source[i]+=sin(tau*i*h/size+.19*h**.72)*h**(-.73)*exp(-.124*h);
    source[size]=source[0];
    const radius=[104,133,165,214].map(b=>exp(-PI*b/sampleRate));
    const y=array(4),z=array(4),k=array(4);
    const gain=radius.map((r,i)=>(1-r)*[.42,.58,.45,.27][i]);
    const vr=4.98+.45*rand(), tilt=rand()*1.5;
    let m=0,x=random()*size,at=wrap(round((start-pre)*sampleRate));
    let rough=0,air=0,hi=0;
    for(let i=0;i<length;i++){
        const t=i/sampleRate-pre, remaining=end-start-t;
        if(m+2<steps.length && t>timesInSeconds[m+1])m++;
        const a=steps[m], b=steps[m+1];
        const timeToNext=timesInSeconds[m+1]-t;
        const distance=b[1]-a[1];
        const transition=min(.086-.004*Math.abs(distance),.29*(timesInSeconds[m+1]-timesInSeconds[m]));
        const lerp=smooth(1-timeToNext/transition);
        const u=smooth((t-timesInSeconds[m])/(timesInSeconds[m+1]-timesInSeconds[m]));
        const vowel=a[3]+(b[3]-a[3])*u;
        const vibrato=sin(tau*vr*t+tilt+.52*sin(6.6*t)+.23*sin(8.2*t));
        const vibratoEnv=smooth((t-.38)/.83)*(.8+.2*cos(5*t+tilt));
        const onset=smooth((t+.12)/.38);
        rough+=.002*(rand()-rough);
        const midi=a[1]+distance*lerp+transpose+.157*vibrato*vibratoEnv
                   -.047*sin(t*8.2+tilt)+.056*sin(t*4.36)+drift+rough*.83
                   -.245*(1-onset)-.17*(1-smooth((remaining+.38)/.69));
        x+=pitch(midi)*size/sampleRate;
        if(x>=size)x-=size;
        const q=x|0, f=x-q;
        const tone=source[q]+(source[q+1]-source[q])*f;
        const env=onset*smooth((remaining+.31)/.67);
        const stress=(a[2]+(b[2]-a[2])*u)*(1-.26*sin(PI*lerp));
        const voice=tone*env*stress*(.98+vibrato*.039+rough*.43);
        hi+=.72*(rand()-hi);air+=.155*(hi-air);
        const noise=(hi-air)*(.163*stress*env+.21*exp(-((t+.15)**2)/.04)+.14*exp(-((remaining+.06)**2)/.083));
        if((i&63)===0){
            const opening=vowel+.011*vibrato;
            k[0]=2*radius[0]*cos(tau/sampleRate*body*(439+343*opening));
            k[1]=2*radius[1]*cos(tau/sampleRate*body*(991+369*opening));
            k[2]=2*radius[2]*cos(tau/sampleRate*body*(2431+312*opening));
            k[3]=2*radius[3]*cos(tau/sampleRate*body*(3442+171*opening));
        }
        let out=0;
        for(let j=0;j<4;j++) {
            const next=k[j]*y[j]-radius[j]*radius[j]*z[j]+gain[j]*(voice+noise*(1+j*.66));
            out+=next;
            z[j]=y[j];y[j]=next;
        }
        const signal=(out+.21*voice+.33*noise)*volume*smooth((t+pre)/.16)*smooth((remaining+.42)/.14);
        track[0][at]+=signal*stereoGain[0];track[1][at]+=signal*stereoGain[1];
        if(++at===frames)at=0;
    }
}

// A loose four-note invocation. Notes are [beat, pitch, intensity, vowel].
// Use equal pitches at consecutive points to shape one sustained note.
const river = [
    [.67,69,.34,.17],[1.83,69,.7,.35],[2.32,74,.91,.52],[3.46,74,1,.66],
    [4.56,72,.81,.61],[5.48,70,.71,.47],[6.45,69,.59,.32],[7.41,69,.28,.13]
];
const reply = [
    [.26,65,.52,.25],[1.55,67,.75,.52],[2.52,69,.98,.66],[3.7,67,.76,.5],
    [4.4,65,.68,.49],[5.49,62,.72,.57],[6.6,62,.32,.29]
];
const opening = [
    [.23,69,.38,.16],[1.39,72,.71,.44],[2.33,74,.93,.63],[3.88,77,1.01,.81],
    [4.95,76,.95,.74],[6.03,74,.82,.59],[6.97,72,.5,.38]
];
const leaving = [
    [.26,70,.57,.24],[1.82,69,.84,.51],[2.89,67,.9,.46],[3.34,65,.81,.45],
    [4.02,64,.71,.41],[5.83,64,.38,.16]
];
function chorus(bar,notes,vol,octave) {
    for(let k=0;k<5;k++)breathSong(bar,notes,vol/Math.sqrt(5),-.52+k*.25,
        octave*12+.092*rand(),.027+.115*rand(),true);
}

// A long drone below the voice, then three gradually widening statements
// at the walls. The melodic fourth appears against the D pedal before its
// harmonisation moves briefly from D minor through Dorian to D major.
function phrase(bar,key,volume,pan,part,transpose=0,delay=0,pressure=1){
    for(const [beat,n,duration,weight=1] of part){
        note(key,n+transpose,times(bar,beat)+delay,times(bar,beat+duration)+delay,weight*volume,pan,pressure);
    }
}

console.time('render');
console.log('Downbeats',down.map(x=>x.toFixed(2)).join(' '));
if (orchard) {
    // A little river dance in G. The flute hands its refrain to the violins
    // across the middle eight. Sustain the last D into the opening pluck.
    const chords=[
        [43,50,59,62,67],[38,50,57,62,66],[40,47,55,59,64],[36,48,55,60,64],
        [43,50,55,59,62],[45,52,57,60,64],[38,50,55,57,62],[38,50,54,57,62],
        [36,48,55,60,64],[43,50,55,59,62],[45,52,57,60,64],[40,47,55,59,64],
        [36,48,55,60,64],[43,50,55,59,62],[38,50,54,57,62],[43,50,55,59,62]];
    const tunes=[
        [[.5,67,.42],[1,71,.9],[2,74,1.31],[3.5,76,.39]],
        [[0,74,1.4],[1.5,69,.4],[2,66,1.19],[3.25,67,.32],[3.6,69,.29]],
        [[0,71,1.4],[1.5,74,.36],[2,76,.87],[3,79,.78]],
        [[0,76,2.6],[3,74,.39],[3.5,72,.37]],
        [[0,71,.87],[1,69,.43],[1.5,67,.42],[2,62,1.46]],
        [[0,64,.86],[1,67,.87],[2,69,.42],[2.5,71,.44],[3,72,.73]],
        [[0,74,1.9],[2,79,.72],[3,76,.84]],
        [[0,74,2.75]],
        [[0,76,1.43],[1.5,74,.42],[2,72,1.4],[3.5,67,.35]],
        [[0,71,1.89],[2,62,.9],[3,67,.46],[3.5,71,.38]],
        [[0,72,1.36],[1.5,71,.41],[2,69,.82],[3,67,.89]],
        [[0,64,2.36],[2.5,67,.38],[3,71,.33],[3.5,74,.34]],
        [[0,76,1.27],[1.5,79,.31],[2,81,1.38],[3.5,79,.34]],
        [[0,74,1.16],[1.25,71,.52],[2,67,1.61]],
        [[0,69,.72],[1,71,.52],[1.62,72,.31],[2,69,1.31],[3.5,66,.35]],
        [[0,67,2.83]]];
    for (let b=0;b<32;b++) {
        const j=b%16,c=chords[j],bridge=b>=16&&b<24;
        const size=b<7?.74:b<16?.92:b<24?1.02:b<29?1.13:.78;
        harp(b,0,[c[0],c[1],c[3]],.141*size);
        [2,4,3,1,2,3,4].forEach((degree,k)=>{
            if((b%4===3 && k>4) || (b<4&&k===2)) return;
            harp(b,.5*(k+1)+.014*rand(),[c[degree]+(k===6&&b%2?12:0)],size*(k%2?.058:.089));
        });
        phrase(b,'tenor',.047*size,.36,[[0,c[0]+12,3.72]]);
        if(b>=3)phrase(b,'hush',.043*size,-.22,[[0,c[2],3.91]]);
        if(b>6&&b<30)phrase(b,'pulse',.052*size,.24,[[0,c[0],.68],[1.54,c[1],.32,.56],[2,c[0],.61,.84],[3,c[2],.31,.66]]);
        if(!bridge)phrase(b,'echo',.111*size,.04,tunes[j]);
        if(bridge||b>=24&&b<30)phrase(b,'line',.064*size,-.22,tunes[j],0,.022,.72);
        if(bridge)phrase(b,'echo',.063,.29,[[1.51,c[3]+12,.42],[2.01,c[4]+12,1.33]]);
        if([3,7,11,15,23,31].includes(b))harp(b,3.11,[c[2],c[3],c[4],c[2]+12],.069);
    }
} else {
breathSong(0,river,.186,-.05);
chorus(0,river,.108,-1);
breathSong(2,reply,.181,-.05);
chorus(2,reply,.105,-1);
breathSong(4,opening,.205,-.05);
breathSong(6,leaving,.174,-.05);
breathSong(20,river,.196,-.05);
chorus(4,opening,.125,-1);
chorus(6,leaving,.107,-1);
chorus(8,river,.161,-1);
chorus(10,reply,.115,-1);
chorus(12,river,.234,0);
chorus(12,river,.179,-1);
chorus(14,[[0,65,.59,.46],[2,67,.93,.79],[3.45,70,.76,.61],
    [4,69,.94,.71],[5,67,.95,.61],[6.06,64,.69,.31],[7.44,64,.34,.26]],.207,0);
const vault=[[0,69,.74,.35],[1.8,74,1,.84],[3.9,74,.97,.76],
    [5,77,1,.91],[6.67,76,.81,.65],[7.31,74,.66,.58],[8.5,71,.69,.56],
    [10,69,.71,.53],[11,67,.62,.49],[12,69,.57,.31],[13.58,69,.38,.18]];
chorus(16,vault,.197,-1);
chorus(16,vault,.27,0);

// Downstream: the drone outlasts the singer; the woodwind echoes across
// the river, never doubling the whole line.
phrase(0,'pedal',.047,.24,[[0,38,8.6],[9.4,38,6.35]],0,0,.46);
phrase(0,'tenor',.043,.36,[[0,50,6],[5.9,48,5.6],[11.5,50,4.4]],0,0,.4);
phrase(0,'inner',.032,-.16,[[1.64,57,5.48],[7.42,53,3],[10.4,55,2.67],[13,57,6]],0,0,.45);
phrase(0,'hush',.041,-.45,[[3.7,62,5.5],[9.22,64,3],[12.23,65,5.75]],0,0,.35);
phrase(0,'echo',.049,.22,[[7.22,76,.67,.64],[7.95,74,2.72],[10.72,72,1.37,.78],[12.04,69,2.22,.54]]);
harp(1,3.52,[50,57,64],.062);
harp(3,1.63,[45,53,62],.059);

phrase(4,'pedal',.064,.22,[[0,36,3.9],[4,31,4.4],[8.36,34,3.62],[12,33,3.95]]);
phrase(4,'tenor',.085,.35,[[0,45,2],[2,50,2],[4,55,2.22],[6.29,53,1.74],
    [8,50,2],[10,46,2.09],[12,45,3.94]]);
phrase(4,'inner',.055,-.11,[[.08,53,4],[4.1,59,3.79],[8,58,2],[10,55,1.93],[12,52,4.02]]);
phrase(4,'hush',.052,-.37,[[0,60,4.02],[4,62,4.19],[8.12,65,3.87],[12,62,2.32],[14.3,61,1.51]]);
phrase(5,'shade',.059,-.19,[[0,43,3.64],[4,46,3.5],[8,45,2.27]]);
phrase(4,'echo',.061,.25,[[7.38,74,2.62],[10,77,1.03,.76],[11,76,2.9,.73],[14.2,73,.98,.47]]);
harp(4,-.2,[36,48,53,60,69],.089);
harp(6,.06,[34,46,53,62],.083);

// Each row is contrabass, cello, inner strings, upper two desks, pressure.
// The rhythm breathes around the downbeats rather than reiterating one pad.
const ranks=[
    [38,45,53,62,69,.77],[36,48,55,60,64,.77],[31,43,58,62,67,.85],[33,45,52,57,64,.65],
    [38,50,57,65,69,1],[36,48,55,62,67,.92],[34,41,53,62,70,.91],[31,43,55,58,62,.96],
    [38,45,54,62,69,1.19],[34,46,53,62,65,1.05],[31,43,55,59,67,.88],[33,45,52,57,64,.68]
];
ranks.forEach(([bass,cello,viola,second,first,w],r)=>{
    const b=r+8;
    const pause=b===11||b===19;
    const end=pause?3.49:4;
    const line=(key,p,g,n,len=end,at=0)=>note(key,n,times(b,at),times(b,at+len),g*w,p,w);
    line('pedal',.25,.107,bass);
    line('tenor',.37,.082,cello);
    line('inner',-.06,.078,viola);
    line('hush',.19,.058,second);
    line('hush',-.37,.051,first);
    if(b>=11 && b<19) {
        line('shade',-.28,.069,viola);
        line('shade',.11,.059,cello);
    }
    if(b>=12 && b<=18) {
        line('stone',.19,.082,bass+12,b===16?3.5:2.2);
        line('stone',-.3,.052,viola,b===16?3.5:1.9);
    }
    if(!pause && b<19) {
        const accents=b<12?[[0,cello,1],[1.6,viola,.51],[2.33,cello,.62]]:
            [[0,cello,1],[1.5,viola,.77],[2,cello,.65],[3,viola,.73],[3.5,cello,.55]];
        for(const [p,n,amp] of accents)line('pulse',.29,amp*.059,n,.39,p+.016*rand());
    }
});
const rise=[[0,50,1.42],[1.5,57,.55],[2,62,2.48],[4.48,60,.58],[5.01,55,1.87],
    [7,57,1],[8,58,1.48],[9.48,62,.52],[10,65,1.47],[11.46,62,.57],[12,64,2.71]];
phrase(8,'call',.128,-.21,rise,0,0,.62);
phrase(8,'line',.104,-.37,[[1.83,65,2.24],[4,64,1.54],[5.55,62,1.54],[7,60,1],[8,62,2],
    [10,70,1.81],[12,69,2.41,.62]]);
phrase(11,'inner',.077,.04,[[0,62,1.87],[1.93,61,.98]]);
const arch=[[.06,57,1.29],[1.43,62,2.04],[3.5,65,.56],[4,64,1.52],[5.49,62,1.4],
    [6.88,60,1.1],[8,58,1.74],[9.73,62,1.4],[11.15,65,.79],[12,67,1.42],[13.47,65,.48],
    [14,64,1.41],[15.43,62,.49,.74]];
phrase(12,'call',.206,-.14,arch);
phrase(12,'line',.142,-.41,arch,12,.03);
phrase(12,'stone',.087,.05,arch.slice(0,4),-12,.018,.7);
phrase(13,'tenor',.087,.41,[[0,52,2.08],[2.1,55,1.91],[4,53,2.62],[6.64,50,1.37],
    [8,55,1.77],[9.77,48,2.21]]);
const summit=[[0,66,1.58,1.05],[1.55,69,2.38,1.08],[4,65,1.3],[5.31,62,1.54],
    [6.88,60,1.13],[8,59,1.5],[9.46,57,1.49],[10.97,55,1.01],[12,57,2.86,.79]];
phrase(16,'call',.217,-.14,summit);
phrase(16,'line',.15,-.36,[[0,74,3.89,1.21],[4,77,2.13],[6.14,76,1.21],
    [7.38,74,2.45],[9.89,71,1],[10.87,69,1.05],[12,67,.89],[12.92,64,1.3,.76],[14.2,61,.6,.61]]);
phrase(16,'stone',.068,.08,summit.slice(0,6),-12,.022,.95);
phrase(19,'hush',.082,-.05,[[0,62,1.71],[1.73,61,2.14]]);
for(const [b,p,n,g] of [[7,3,33,.104],[8,0,38,.34],[9,0,36,.23],[10,0,31,.32],
    [11,0,33,.43],[12,0,38,.81],[12,3.5,33,.17],[13,0,36,.37],[14,0,34,.46],
    [15,0,31,.51],[15,2,36,.26],[16,0,38,.86],[17,0,34,.48],[18,0,31,.34],
    [19,0,33,.28],[20,0,38,.17]])drum(times(b,p)+.011*rand(),n,g);
for(let i=0;i<19;i++)drum(times(15,2.3+i*.087)+rand()*.007,36,.031+.0041*i);
suspended(down[8],.008);suspended(down[12],.024);suspended(down[16],.033);

// At the bend the brass recedes. Only the high woodwind finishes the answer.
phrase(20,'pedal',.069,.27,[[0,38,4.11],[4,36,4],[8,31,4],[12,38,4]]);
phrase(20,'tenor',.055,.36,[[0,45,2],[2,50,2],[4,48,3.95],[8,46,3.97],[12,45,3.9]]);
phrase(20,'inner',.051,-.11,[[0,53,4],[4,53,2.9],[6.96,55,1.02],[8,58,2.93],[10.97,57,4.72,.75]]);
phrase(20,'hush',.053,-.43,[[0,65,4],[4,60,3.9],[8,62,6.94,.7]]);
phrase(21,'echo',.091,.22,[[3.07,72,.75,.62],[3.88,70,.45,.8],[4.33,69,1.21],
    [5.54,67,1.46,.88],[7,65,.47,.71],[7.51,62,2.51,.68]]);
harp(20,.03,[38,45,50,57,65],.124);
harp(22,-.22,[43,50,58,65],.086);
harp(23,.19,[38,50,57],.047);
}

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
mix(vowels,1,1.57); mix(winds,.92,.93); mix(strings,1,.71);
mix(choir,.62,1.22); mix(brass,1.06,.72); mix(skins,.93,.76);
const preroll=6*sampleRate;
function hall() {
    const lines=[1237,1493,1637,1789,1879,2063,2207,2437,2539,2797,3049,3169,
                 3323,3617,3727,3967].map(array);
    const indices=new Uint16Array(16),damped=array(16);
    const decay=lines.map(x=>10**(-3*x.length/(sampleRate*3.89)));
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
const expression = orchard ? [[0,1.12],[down.at(-1),1.12]] : [[0,.96],[3.7,1],[12,.85],[14.7,.79],[17,.95],
    [23,.94],[26.81,.88],[30.7,.69],[32.35,.97],[39,1.03],[42,1.08],
    [46.34,.65],[47.22,1.09],[52,1.02],[61.9,1.21],[66,1.09],
    [69.7,.97],[75.92,.79],[77.87,.95],[82,.85],[88,.79],[95.15,.96]];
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
    '../../Assets/ShaderLabCourse/Showcase/TidalEye/TradeWind/Resources/TradeWindScore/'+(orchard?'Orchard':'HighRiver')+'.ogg');
const encode=spawnSync(process.argv[2]||'ffmpeg',[
    '-loglevel','error','-y','-f','f32le','-ar',String(sampleRate),'-ac','2','-i','pipe:0',
    '-codec:a','libvorbis','-q:a','7','-metadata',orchard?'title=Orchard Ferry':'title=High Water Mark',target],
    {input:raw,windowsHide:true});
if (encode.error) throw encode.error;
if (encode.status!==0) throw Error(String(encode.stderr));
console.log(target,fs.statSync(target).size,'bytes');
console.timeEnd('render');
