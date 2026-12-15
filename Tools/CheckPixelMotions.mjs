import {readFileSync} from 'node:fs';
import assert from 'node:assert/strict';

const read = file => readFileSync(new URL('../Assets/SkillTrial/' + file, import.meta.url));
const {skills} = JSON.parse(read('Resources/SkillTrial/catalog.json').toString().replace(/^\uFEFF/,''));
const source = read('SkillMotion.cs').toString();
const rows = source.match(/enum Pose\s*\{([^}]+)\}/)[1].split(',').map(s=>s.trim());
const definitions = [...source.matchAll(/"([A-Z0-9-]+)" => new\(Pose\.(\w+), Pose\.(\w+), (\d+), ([^)]+)\)/g)];
assert.deepEqual(definitions.map(x=>x[1]).sort(), skills.map(x=>x.id).sort(), 'Each skill needs exactly one base motion');
const pairs = new Set();
for (const [,id,first,last,ms] of definitions) {
  assert(rows.indexOf(first)>=7 && rows.indexOf(last)>=7 && ms>0, id);
  const key = [first,last].join('/');
  assert(!pairs.has(key), id+' repeats '+key);
  pairs.add(key);
}
for (const actor of ['Jade','Mist','Ember']) {
  const png = read('Resources/SkillTrial/PixelFX/'+actor+'.png');
  assert.equal(png.readUInt32BE(16),96*8, actor+' frame width');
  assert.equal(png.readUInt32BE(20),64*rows.length, actor+' sheet rows');
}
console.log(skills.length+' distinct contact/recovery pairs, 3 matching actor sheets.');

import {castCel} from './PixelCasts.mjs';
const clips = new Set();
for (let index=0; index<101; index++) {
  const frames=Array.from({length:16},(_,f)=>castCel(index,f));
  assert.deepEqual(frames[0],frames[15]);
  assert(new Set(frames.map(x=>JSON.stringify(x.v))).size>=10, 'Too little movement '+index);
  clips.add(JSON.stringify(frames));
}
assert.equal(clips.size,101);
for(let bank=0;bank<5;bank++){
  const atlas=read('Resources/SkillTrial/PixelFX/Casting'+bank+'.png');
  assert.equal(atlas.readUInt32BE(16),128*16);
  assert.equal(atlas.readUInt32BE(20),80*Math.min(25,101-bank*25));
}
console.log('101 distinct casting sequences, 5 matching atlases.');
