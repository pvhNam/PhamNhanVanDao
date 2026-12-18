import {readFileSync} from 'node:fs';
import assert from 'node:assert/strict';
import {inflateSync} from 'node:zlib';
import {createHash} from 'node:crypto';

const read = file => readFileSync(new URL('../Assets/SkillTrial/' + file, import.meta.url));
const {skills} = JSON.parse(read('Resources/SkillTrial/catalog.json').toString().replace(/^\uFEFF/,''));
const avatar=skills.find(s=>s.id==='PT01-1');
assert(avatar && avatar.group==='guard' && avatar.mode==='Area' && avatar.duration===15 &&
  !avatar.health && avatar.power>0 && avatar.bonusPower>avatar.power,
  'Pháp Tướng needs a 15 second form, a regular palm and a stronger final palm');
const {moves}=JSON.parse(read('Resources/SkillTrial/SectMotions.json').toString());
const {clips:effects}=JSON.parse(read('Resources/SkillTrial/PixelFX/clips.json').toString());
assert.deepEqual(moves.map(m=>m.id).sort(),skills.map(s=>s.id).sort());
assert.deepEqual(effects.filter(c=>c.skill!=='basic-thrust').map(c=>c.skill).sort(),skills.map(s=>s.id).sort());
assert.equal(new Set(effects.map(c=>c.name)).size,effects.length,'Repeated clip');
const palm=effects.find(c=>c.skill===avatar.id);
assert(palm && palm.name===avatar.fx && palm.grid===7 && palm.duration===2.45);
assert.deepEqual([palm.w,palm.h,palm.x,palm.y],[256,256,128,196]);
for (const key of ['MountainAvatar',palm.name,'MountainHeaven']) {
  const sheet=read('Resources/SkillTrial/PixelFX/'+key+'.png');
  assert.deepEqual([sheet.readUInt32BE(16),sheet.readUInt32BE(20)],[1792,1792]);
}
assert(!read('Resources/SkillTrial/PixelFX/MountainHeaven.png').equals(read('Resources/SkillTrial/PixelFX/MountainPalm.png')));
// PixelTrial writes a single IDAT, RGBA8, with filter zero. Check every exposure,
// including the last frame of the wipe, for empty or repeated artwork.
const exposures=new Set();
for(const [key,w,h,n] of [['UltimateJade',400,112,5],['UltimateGold',400,112,5],
                          ['UltimateEdge',400,112,5],['GoldLotus',256,256,5],['JadeGale',256,256,5],
                          ['UltimatePressure',320,180,4],['UltimateShade',320,180,1]]){
  const path='Resources/SkillTrial/PixelFX/'+key+'.png';
  const sheet=read(path);
  assert.deepEqual([sheet.readUInt32BE(16),sheet.readUInt32BE(20)],[w*n,h*n]);
  assert.match(read(path+'.meta').toString(),/filterMode: 0/);
  const pixels=inflateSync(sheet.subarray(41,41+sheet.readUInt32BE(33)));
  for(let i=0;i<n*n;i++){
    const hash=createHash('sha256');
    let solid=0;
    for(let y=0;y<h;y++){
      const offset=(Math.floor(i/n)*h+y)*(w*n*4+1)+1+(i%n)*w*4;
      const line=pixels.subarray(offset,offset+w*4);
      hash.update(line);
      for(let x=3;x<line.length;x+=4)if(line[x])solid++;
    }
    const digest=hash.digest('hex');
    assert(solid>100 && !exposures.has(digest),key+' frame '+i);
    exposures.add(digest);
  }
}
for (const key of [avatar.id,'PT01-Hit','PT01-Thunder']) {
  const audio=read('Resources/SkillTrial/Resonance/'+key+'.wav');
  assert.equal(audio.toString('ascii',8,12),'WAVE');
  if(key===avatar.id) assert.equal(audio.readUInt32LE(40)/audio.readUInt32LE(28),1.6,'Charge must end on impact');
}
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

import {castCel,castCount} from './PixelCasts.mjs';
assert.equal(castCount,skills.length);
assert.deepEqual(moves.find(m=>m.id===avatar.id).stops,[0,4,8,11,15].flatMap(f=>castCel(101,f).v));
const clips = new Set();
for (let index=0; index<skills.length; index++) {
  const frames=Array.from({length:16},(_,f)=>castCel(index,f));
  assert.deepEqual(frames[0],frames[15]);
  assert(new Set(frames.map(x=>JSON.stringify(x.v))).size>=10, 'Too little movement '+index);
  clips.add(JSON.stringify(frames));
}
assert.equal(clips.size,skills.length);
const banks=Math.ceil(skills.length/25);
for(let bank=0;bank<banks;bank++){
  const atlas=read('Resources/SkillTrial/PixelFX/Casting'+bank+'.png');
  assert.equal(atlas.readUInt32BE(16),128*16);
  assert.equal(atlas.readUInt32BE(20),80*Math.min(25,skills.length-bank*25));
}
console.log(skills.length+' distinct casting sequences, '+banks+' matching atlases.');
