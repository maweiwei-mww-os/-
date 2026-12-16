// Offline listening edition. Run node Tools/TradeWindScore/preview.cjs after render.cjs.
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../..');
const folder = path.join(root, 'Assets/ShaderLabCourse/Showcase/TidalEye/TradeWind/Resources/TradeWindScore');
const out = path.join(root, 'output/TradeWind/TideClock.wav');
const rate = 32000, frames = 64 * rate;
const [base, flow, glory] = ['Base','Flow','Glory'].map(name => {
    const b = fs.readFileSync(path.join(folder, name + '.wav'));
    if (b.length !== 44 + frames * 4 || b.readUInt32LE(24) !== rate ||
        b.readUInt16LE(20) !== 1 || b.readUInt16LE(22) !== 2 || b.readUInt16LE(34) !== 16)
        throw Error('Expected a 64 s stereo PCM-16 stem at 32 kHz: ' + name);
    return b;
});

// A representative voyage using the live TideScore gain law. No sound effects.
// Each cue gives [seconds, sailing speed fraction or wet fraction, swell, turning].
const cues = [
    [0,0,0], [4,.41,0], [8,.87,0], [11.5,1,.58], [14,.75,0],
    [15.4,.36,.82], [19,.12,0,true], [22,.36,0,true], [25,.63,0,true],
    [29,.88,0,true], [31.6,1,1], [36,1,.53],
    [39,.29,.28,true], [42,.62,.28,true], [45,.85,.28,true],
    [47.4,1,1], [54,1,.53], [58,.34,0], [61,0,0]
];
const ease = 1-Math.exp(-2.32/rate);
const mix = new Float32Array(frames*2);
let cue=0, a=.72, b=.07, c=0, peak=0;
for(let f=0;f<frames;f++) {
    const t=f/rate;
    if(cue+1<cues.length && t>=cues[cue+1][0]) cue++;
    const [,wet,swell,turn]=cues[cue];
    a+=((turn ? .56 : .72)-a)*ease;
    b+=(.07+.61*wet-b)*ease;
    c+=(.72*swell-c)*ease;
    const fade=Math.sin(Math.PI*.5*Math.min(1,t/.075,(64-t)/3.66))**2;
    for(let i=2*f;i<2*f+2;i++) {
        const k=44+2*i;
        mix[i]=fade*(a*base.readInt16LE(k)+b*flow.readInt16LE(k)+c*glory.readInt16LE(k));
        peak=Math.max(peak, Math.abs(mix[i]));
    }
}
if(!(peak>0)) throw Error('Silent mix');
const wav=Buffer.from(base), level=32767*10**(-1.8/20)/peak;
let power=0;
for(let i=0;i<mix.length;i++) {
    const value=Math.round(mix[i]*level);
    wav.writeInt16LE(value,44+2*i);
    power+=(value/32768)**2;
}
fs.mkdirSync(path.dirname(out),{recursive:true});
fs.writeFileSync(out,wav);
console.log(out, 'RMS dBFS', (10*Math.log10(power/mix.length)).toFixed(2));
