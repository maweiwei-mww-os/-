// 96 s effects stem for the Chronicles cut. Run with Node.js, no samples required.
// Times are absolute seconds in the picture edit. Music is a separate stem.
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const out = path.join(__dirname, '../../output/TradeWind/Chronicles/Foley.wav');
const rate = 48000, frames = 96 * rate, tau = Math.PI * 2;
const { sin, cos, sqrt, exp, abs, max, min, round } = Math;
const mono = n => new Float32Array(n);
const left = mono(frames), right = mono(frames), room = mono(frames);
const gain = db => 10 ** (db / 20);
let seed = 812341;
function random() {
    seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
    return seed / 4294967296;
}
const between = (lo, hi) => lo + random() * (hi - lo);
function ease(t) {
    t = min(1, max(0, t));
    return t*t*(3-2*t);
}

// Place one mono source with equal-power panning. Normalize before placing so
// the sparse point contacts don't depend on the bandwidth of the resonator.
function place(at, seconds, level, pan, draw, send = .29, travel = 0) {
    const start = round(at * rate), n = round(seconds * rate);
    const clip = mono(n);
    let peak = 0;
    for (let i=0; i<n; i++) {
        const v = draw(i/rate, i/n) * ease(i/9) * ease((n-1-i)/min(n*.3, 860));
        peak = max(peak, abs(v));
        clip[i] = v;
    }
    const scale = gain(level) / peak;
    for (let i=0; i<n; i++) {
        const pos = (1 + pan + travel * ease(i/n)) * Math.PI / 4;
        const v = clip[i] * scale, j = start+i;
        left[j] += v*cos(pos);
        right[j] += v*sin(pos);
        room[j] += v*send;
    }
}

// Two high-pass and two low-pass poles on the same turbulent source.
function filtered(low, high) {
    const a = 1-exp(-tau*low/rate), b = 1-exp(-tau*high/rate);
    let l=0, m=0, h=0, k=0;
    return () => {
        const x = random() + random() - 1;
        h += b*(x-h);
        k += b*(h-k);
        l += a*(k-l);
        m += a*(k-l-m);
        return k-l-m;
    };
}
function rush(at, duration, db, pan, low, high, crest, travel=0, send=.26) {
    const air = filtered(low,high), flutter = filtered(3,17);
    place(at,duration,db,pan,(_,u) => {
        const env = ease(u/crest) * ease((1-u)/(1-crest));
        return air() * env * (.78+.22*Math.tanh(33*flutter()));
    },send,travel);
}

// Material modes are [frequency, amplitude, decay time in seconds]. The
// contact excites a broad short transient and a few inharmonic surface modes.
const oak = [[86,1,.029],[138,.76,.022],[202,.54,.016],[358,.42,.013],[410,.37,.025],[683,.33,.012],[1398,.25,.009]];
const scale = [[812,.29,.025],[1721,.32,.032],[2234,.48,.048],[2722,.53,.031],[3159,.64,.039],[4298,.3,.02],[5391,.33,.011]];
const blade = [[458,.3,.129],[731,.26,.17],[737,.23,.15],[1326,.4,.16],[1451,.37,.107],[1973,.49,.14],[2374,.39,.08],[2561,.27,.2],[3166,.19,.126],[3676,.3,.114]];
const crystal = [[1312,.58,.42],[1321,.28,.64],[2077,.35,.27],[3186,.18,.17],[4921,.13,.12]];
const rock = [[64,1,.126],[97,.7,.089],[156,.46,.058],[314,.37,.05],[473,.34,.028]];
function strike(at, db, pan, modes, pitch=1, length=1, send=.39, rise=.0004) {
    const noise = filtered(480,5800);
    const partials = modes.map(([hz,level,decay])=>[tau*hz*pitch,level,decay*length]);
    const duration = 5.5 * max(...partials.map(p=>p[2]));
    place(at,duration,db,pan,t=>{
        let mix = noise()*(modes===rock ? 1 : 3.45)*exp(-t/(.009*length));
        for (const [w,level,decay] of partials)
            mix += level * sin(t*w) * exp(-t/decay);
        return mix * ease(t/rise);
    },send);
}

// The loose parts of a latch or chain rebound at slightly different speeds.
// Each tap is a short metal-on-metal contact rather than a pitched chime.
function rattle(at, db, pan) {
    for(let k=0;k<5;k++) {
        const offset = k ? between(.003,.036) : 0;
        strike(at+offset,db-between(0,5)-.6*k,pan,scale,between(.63,1.41),between(.32,.84),.24);
    }
    rush(at-.008,.064,db-2,pan,1700,6200,.17);
}

// Edge of a card displacing air, then two dry contacts as the facing settles.
function flip(at, side, db) {
    rush(at-.29,.54,db,side*.47,127,690,.5,-side*.86);
    rush(at-.13,.32,db-4,-side*.1,820,4090,.37,-side*.36);
    rush(at+.12,.049,db-6,-side*.34,421,3328,.12);
    rush(at+.147,.076,db-9,-side*.37,220,2603,.07);
}
function fire(at, duration, db, count) {
    rush(at-.19,duration+.19,db,-.11,41,224,.2,.27,.44);
    rush(at-.065,duration*.82,db-3,.28,240,1290,.18,-.64);
    rush(at,duration*.68,db-7,-.42,1370,4910,.32,.85);
    for (let i=0;i<count;i++) {
        const u = random();
        rush(at+duration*u,between(.017,.066),db-between(3,14)-5*u,between(-.65,.65),
             1050,between(2300,7100),.07);
    }
}
function rustle(at, span, db, side, count) {
    for (let i=0; i<count; i++) {
        const u = random();
        rush(at+span*u,between(.042,.174),db-between(0,6)-abs(2*u-1)*6,
             side*(1-2*u),between(1207,1820),between(2900,5700),between(.16,.52));
    }
}

// Ash and the first burn of the inscription.
rush(.18,3.65,-21,.31,58,293,.62,-.46);
fire(5.1,1.94,-12,15);
strike(5.17,-25,.07,blade,1.49,.74,.51,.081);

// Garden. A brass latch, then stick-slip impulses as the oak door swings.
rustle(9.15,2.39,-33,-.74,19);
strike(12.063,-19,.15,scale,.83,.57);
strike(12.111,-12,.12,oak);
for (let t=0; t<1.33; ) {
    const u=t/1.33, speed=sin(Math.PI*u);
    strike(12.18+t,-28+speed*5+between(-5,3),.14-u*.59,oak,1+.22*speed+between(-.13,.13),.64,.14);
    t += between(.013,.041)/(.29+.91*speed);
}
rush(12.1,1.55,-22,.1,290,1090,.61,-.61);
strike(13.66,-16,-.43,oak,.77,1.38);
strike(13.732,-23,-.38,scale,.72,.5);
rustle(13.83,2.68,-29,.78,17);

// Buds unfurl, a page turns, then a single powerful downstroke over the ridge.
rustle(19.55,1.83,-25,.62,31);
strike(20.77,-21,-.16,oak,2.81,.4);
strike(20.832,-26,.09,oak,3.9,.46);
flip(26.8,-1,-18);
strike(27.64,-27,.3,crystal,1.27,.9,.47,.061);
rush(30.64,2.39,-14,-.67,54,363,.68,1.31);
rush(31.64,1.68,-19,-.63,433,2004,.35,1.28);
rustle(31.75,.84,-28,-.85,13);

// Nine rings, the sword knits together, the crown catches the light.
flip(39.1,1,-19);
rush(41.28,1.38,-16,-.42,158,1134,.77,.81);
rush(41.56,1.01,-18,-.28,2189,6374,.7,.52);
for (const [offset,pitch] of [[0,.94],[.33,1.11],[.56,1.25],[.71,1.33]])
    strike(41.56+offset,-19,-.22+.63*offset,scale,pitch,.65);
strike(42.55,-10,.05,rock,1.44,.88,.33);
strike(42.572,-15,0,blade,1,.94,.46);
strike(42.577,-18,-.08,blade,.82,.78,.48);
rush(42.565,.24,-18,.14,1581,6205,.064);
flip(48,-1,-17);
rush(50.4,.87,-23,-.3,915,3900,.44,.61);
strike(50.74,-24,-.13,crystal,1.51,.81,.51,.084);
strike(50.81,-29,.18,crystal,1.526,.72,.53,.107);
strike(50.88,-33,.26,crystal,1.96,.61,.39,.119);

// Rain against steel. Gaps in the rain precede the shackle breaking.
rush(54.14,4.05,-26,.57,772,4160,.38,-.26);
rush(54.51,4.2,-26,-.57,612,3101,.62,.21);
for(let i=0;i<62;i++) {
    const drop = 54.5+random()*3.9;
    rush(drop,between(.024,.085),between(-39,-27),between(-.86,.86),870,4900,.091);
}
rush(61.95,1.72,-16,.31,45,273,.53,-.58);
strike(62.81,-12,-.1,rock,.76,1.32,.5);
for(const t of [0,.048,.065,.16,.36,.44,.468,.607,.823,1.138])
    rattle(62.855+t,-17-8*t,between(-.6,.6));

// Snow sweeps past. Tension on the threads, then a pause before the dragon.
rush(66.12,3.61,-20,-.73,122,692,.73,1.41);
rustle(68.1,1.24,-27,.66,17);
for (const t of [0,.183,.552,.676]) {
    rush(68.48+t,.25,-18,.58-t*1.54,210,931,.15);
    rush(68.495+t,.18,-23,.64-t*1.54,1215,5004,.32);
}
strike(74.46,-23,-.51,scale,.44,1.25);
strike(74.67,-26,.39,scale,.61,.95);
rustle(74.59,.49,-28,-.59,10);
rush(80.04,2.56,-15,.03,64,384,.78,-.18,.52);
fire(82.7,3.41,-8,44);
strike(82.734,-12,.01,rock,.74,1.6,.46);
flip(88.9,1,-17);
fire(90.86,2.4,-14,19);
strike(91.15,-25,.11,blade,1.49,.95,.51,.15);
rush(91.37,4.3,-29,-.31,58,293,.26,.46,.42);

// A damped eight-line feedback network. Staggered diffusion leaves the direct
// contacts intact. Longer lines lose more energy on each pass.
function reflections() {
    const taps = [1327,1613,1973,2297,2663,2903,3169,3449].map(n=>({
        line:mono(n), pos:0, low:0, feedback:10**(-3*n/(rate*1.27))
    }));
    for(let i=0; i<frames; i++) {
        let sum=0, l=0, r=0;
        for(let k=0;k<8;k++) {
            const tap = taps[k];
            tap.low += .4*(tap.line[tap.pos]-tap.low);
            sum += tap.low;
            l += k&1 ? tap.low : -tap.low;
            r += k&2 ? tap.low : -tap.low;
        }
        left[i] += l*.377;
        right[i] += r*.377;
        for(const tap of taps) {
            tap.line[tap.pos] = room[i] + tap.feedback * (tap.low - sum*.25);
            if(++tap.pos===tap.line.length) tap.pos=0;
        }
    }
}

function save() {
    let peak=0, total=0;
    for(const ear of [left,right]) {
        let low=0;
        for(let i=0; i<frames; i++) {
            low += .0034*(ear[i]-low);
            ear[i] = (ear[i]-low)*ease((frames-i)/(2*rate));
            peak = max(peak,abs(ear[i]));
            total += ear[i]*ear[i];
        }
    }
    if(!Number.isFinite(peak) || !peak) throw Error('Invalid signal');
    const factor=gain(-11)/peak;
    const bytes=frames*4, wav=Buffer.alloc(bytes+44);
    wav.write('RIFF'); wav.writeUInt32LE(bytes+36,4); wav.write('WAVEfmt ',8);
    wav.writeUInt32LE(16,16); wav.writeUInt16LE(1,20); wav.writeUInt16LE(2,22);
    wav.writeUInt32LE(rate,24); wav.writeUInt32LE(rate*4,28);
    wav.writeUInt16LE(4,32); wav.writeUInt16LE(16,34);
    wav.write('data',36); wav.writeUInt32LE(bytes,40);
    for(let i=0; i<frames; i++) {
        wav.writeInt16LE(round(32767*factor*left[i]),44+4*i);
        wav.writeInt16LE(round(32767*factor*right[i]),46+4*i);
    }
    fs.mkdirSync(path.dirname(out),{recursive:true});
    fs.writeFileSync(out,wav);
    const db = v => (20*Math.log10(v)).toFixed(2);
    console.log(out, frames/rate, 's, stereo, 48 kHz');
    console.log('Peak',db(peak*factor),'dBFS, RMS',db(sqrt(total/(2*frames))*factor),'dBFS');
}
reflections();
save();
