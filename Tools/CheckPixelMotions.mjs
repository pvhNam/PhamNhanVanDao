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
const crimson=skills.filter(s=>s.mode==='Crimson');
assert.deepEqual(crimson.map(s=>s.id),['HA01-1','HA01-2','HA01-3','HA01-4','HA01-5']);
assert(crimson.reduce((sum,s)=>sum+s.qi,0)<=100);
const [,,triad,ward,prison]=crimson;
assert.deepEqual([triad.power,ward.power,prison.power],[540,780,1320]);
assert.equal(ward.range,ward.radius,'Rush and damage must share the ward radius');
assert.equal(ward.contacts.length,9);
assert(ward.contacts.slice(1).every((t,i)=>t-ward.contacts[i]>=.16 && t-ward.contacts[i]<=.20),
  'Each rush needs a short windup and a distinct strike within 200 ms');
assert(ward.span<=2.25 && ward.span-ward.contacts.at(-1)>=.34,'Keep a quick recall and time for the last shockwave');
assert.equal(triad.contacts.length,4);
assert.equal(prison.contacts.length,14);
assert.deepEqual(prison.contacts.slice(-4),[5.28,6.16,7.12,8.38]);
assert(prison.span-prison.contacts.at(-1)>2,'Allow time for the rupture and its echo');
for(const [index,skill] of crimson.entries()){
  assert(skill.group==='sword' && skill.power>0 && skill.cd>0);
  const clip=effects.find(c=>c.skill===skill.id);
  assert.equal(clip.name,skill.fx);
  if(skill===prison) assert.equal(clip.duration,4.9,'The rain atlas precedes the blade cage');
  else assert.equal(clip.duration,skill.span);
  assert(skill.contacts.length>=3 && skill.contacts.every((t,i)=>t>(skill.contacts[i-1]??0) && t<skill.span));
  assert.deepEqual(moves.find(m=>m.id===skill.id).stops,[0,4,8,11,15].flatMap(f=>castCel(102+index,f).v));
  const audio=read('Resources/SkillTrial/Resonance/'+(skill===prison?'BloodEclipse':skill.id)+'.wav');
  assert(Math.abs(audio.readUInt32LE(40)/audio.readUInt32LE(28)-skill.span)<.001);
}
assert.deepEqual(moves.map(m=>m.id).sort(),skills.map(s=>s.id).sort());
assert.deepEqual(effects.filter(c=>c.skill!=='basic-thrust').map(c=>c.skill).sort(),skills.map(s=>s.id).sort());
assert.equal(new Set(effects.map(c=>c.name)).size,effects.length,'Repeated clip');
const palm=effects.find(c=>c.skill===avatar.id);
const scripture=skills.find(s=>s.id==='CP25-2');
const gate=skills.find(s=>s.id==='CP25-1');
assert(gate.duration===7 && gate.radius===scripture.radius && gate.range<=scripture.range);
const scriptureClip=effects.find(c=>c.skill===scripture.id);
assert.equal(scriptureClip.name,'ScriptureSeal');
assert.equal(scriptureClip.duration,scripture.span);
assert.equal(scripture.power,1800);
assert.deepEqual(scripture.contacts,[1.55,2.55,5.76]);
assert(scripture.span>scripture.contacts.at(-1)+.7);
const score=read('Resources/SkillTrial/Resonance/'+scripture.id+'.wav');
assert(Math.abs(score.readUInt32LE(40)/score.readUInt32LE(28)-scripture.span)<.001);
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
for(const [key,w,h,n] of [...crimson.map(s=>effects.find(c=>c.skill===s.id)).map(c=>[c.name,c.w,c.h,c.grid]),
                          ['ScriptureSeal',320,184,4],['ScriptureRoll',288,144,4],['ScriptureWall',64,368,4],
                          ['ScriptureKun',400,288,5],['ScriptureBreach',400,288,5],['ScriptureSurf',384,208,5],
                          ['ScriptureMudra',168,104,5],['ScriptureWheel',336,336,1],
                          ['ScriptureSumi',240,240,5],['ScriptureTide',400,160,5],
                          ['ScriptureSky',768,432,1],['ScriptureInk',288,256,5],['ScriptureRift',320,288,6],
                          ['ScriptureSigns',88,88,3],['ScriptureBrush',256,96,4],['ScriptureFlash',112,112,4],
                          ['ScriptureQuill',112,26,1],['ScriptureLink',160,16,1],['ScriptureSpark',48,48,1],
                          ['CrimsonSteel',128,32,4],['CrimsonContact',128,128,4],['CrimsonJian',128,32,1],
                          ['CrimsonTrail',128,16,1],['CrimsonHalo',256,256,1],['CrimsonDusk',64,64,1],
                          ['CrimsonRush',192,64,1],['CrimsonCut',128,128,4],
                          ['CrimsonRupture',256,256,4],['CrimsonNova',256,256,4],
                          ['UltimateJade',400,112,5],['UltimateGold',400,112,5],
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
      if(y===0 && (key==='CrimsonPrison'||key==='CrimsonTriangle'))
        assert(!line.some((value,j)=>j%4===3 && value),'Clipped sword at top of '+key);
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
const emperorId=read('EmperorDamage.cs').toString().match(/const string Id\s*=\s*"([^"]+)"/)[1];
const source = read('SkillMotion.cs').toString()
  .replaceAll('CrimsonArts.Prison',JSON.stringify(prison.id))
  .replaceAll('ThanhQuang.EmperorId',JSON.stringify(emperorId));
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

import {castCel,castCount,scrollCel} from './PixelCasts.mjs';
const hands=read('Resources/SkillTrial/PixelFX/ScriptureHands.png');
assert.deepEqual([hands.readUInt32BE(16),hands.readUInt32BE(20)],[128*16,80*5]);
const gestures=new Set();
for(let move=0; move<3; move++){
  const cells=Array.from({length:16},(_,f)=>scrollCel(move,f));
  assert.deepEqual(cells[0],cells[15]);
  assert(cells.every(c=>!c.blade) && new Set(cells.map(c=>c.v.join(','))).size>=12);
  gestures.add(cells[5].v.join(','));
}
assert.equal(gestures.size,3,'Each scroll release needs distinct hand positions');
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
