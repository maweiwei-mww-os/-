// Offline conversion. Poly Haven Boulder 01, CC0, https://polyhaven.com/a/boulder_01
// License https://polyhaven.com/license . No texture maps are required.
// Put boulder_01_1k.gltf and boulder_01.bin from the directory below in DIR:
// https://dl.polyhaven.org/file/ph-assets/Models/gltf/1k/boulder_01/
// node Tools/TradeWindTests/RiverOutcrops.cjs DIR
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const input = path.resolve(process.argv[2]);
const doc = JSON.parse(fs.readFileSync(path.join(input, 'boulder_01_1k.gltf')));
const src = fs.readFileSync(path.join(input, 'boulder_01.bin'));
const sha = crypto.createHash('sha256').update(src).digest('hex');
if (sha !== '7f5b06503d62bd95bfe9c6b8a354a5cc8ff04a4d271a8cf87a3e3125db4232d7')
    throw Error('The source geometry differs from the verified Boulder 01 mesh.');
const part = doc.meshes[0].primitives[0];
function view(id, type, dimensions) {
    const attr = doc.accessors[id], slice = doc.bufferViews[attr.bufferView];
    const offset = src.byteOffset + (slice.byteOffset || 0) + (attr.byteOffset || 0);
    return new type(src.buffer, offset, attr.count * dimensions);
}
const pos = view(part.attributes.POSITION, Float32Array, 3);
const norm = view(part.attributes.NORMAL, Float32Array, 3);
const triangles = view(part.indices, Uint32Array, 1);
const {min, max} = doc.accessors[part.attributes.POSITION];
const span = Math.max(...max.map((v, k) => v - min[k]));
const center = min.map((v,k) => (v + max[k]) * .5);

// Weld UV seams, then cluster vertices. Fit a point to the tangent planes
// inside each cell so ridges stay sharp even on the smaller shore stones.
function reduce(resolution) {
    const grid = new Map(), nodes = [], ids = [];
    for (let i = 0; i < pos.length; i += 3) {
        const p = [0,1,2].map(k => (pos[i+k] - center[k]) / span);
        const key = p.map(v => Math.floor(v * resolution)).join(',');
        if (!grid.has(key)) {
            grid.set(key, nodes.length);
            nodes.push({p:[0,0,0], n:[0,0,0], count:0, a:new Float64Array(12)});
        }
        const id = grid.get(key), node = nodes[id];
        ids.push(id);
        const n = norm.subarray(i,i+3);
        const d = n[0]*p[0] + n[1]*p[1] + n[2]*p[2];
        node.count++;
        for (let k = 0; k < 3; k++) {
            node.p[k] += p[k];
            node.n[k] += n[k];
            for (let j = 0; j < 3; j++)
                node.a[4*k+j] += n[k]*n[j] + (j===k ? .07 : 0);
            node.a[4*k+3] += n[k]*d + .07*p[k];
        }
    }
    const indices = [], seen = new Set();
    for (let i = 0; i < triangles.length; i += 3) {
        // Reverse winding when mirroring the glTF X axis for Unity.
        const a = ids[triangles[i]], b = ids[triangles[i+2]], c = ids[triangles[i+1]];
        if (a===b || b===c || a===c) continue;
        const key = [a,b,c].sort((x,y)=>x-y).join(',');
        if (seen.has(key)) continue;
        seen.add(key);
        indices.push(a,b,c);
    }
    const bytes = Buffer.alloc(8 + nodes.length * 9 + indices.length * 2);
    let at = bytes.writeUInt32LE(nodes.length);
    at = bytes.writeUInt32LE(indices.length,at);
    for (const {p,n,count,a} of nodes) {
        const v = p.map(x=>x/count);
        for(let iter = 0; iter < 8; iter++)
            for(let k = 0; k < 3; k++) {
                const j = k*4;
                v[k] += (a[j+3]-a[j]*v[0]-a[j+1]*v[1]-a[j+2]*v[2])/a[j+k];
            }
        const unit = Math.hypot(...n) || 1;
        for (let k = 0; k < 3; k++)
            at = bytes.writeInt16LE(Math.round(v[k]*(k===0 ? -60000 : 60000)),at);
        for (let k = 0; k < 3; k++)
            at = bytes.writeInt8(Math.round(n[k]*(k===0 ? -127 : 127)/unit),at);
    }
    for(const id of indices) at = bytes.writeUInt16LE(id,at);
    console.log(resolution, nodes.length, indices.length/3, at);
    return bytes;
}
const file = path.resolve(__dirname, '../../Assets/ShaderLabCourse/Showcase/TidalEye/TradeWind/Resources/TradeWind/RiverOutcrops.bytes');
fs.writeFileSync(file,Buffer.concat([Buffer.from('RBO1'), ...[40,18,9].map(reduce)]));
