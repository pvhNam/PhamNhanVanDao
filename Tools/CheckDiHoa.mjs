// node Tools/CheckDiHoa.mjs. Test the actual alpha-composited frames, including the wrap.
import {readFileSync} from 'node:fs';
import {inflateSync} from 'node:zlib';
import assert from 'node:assert/strict';
const load=name=>readFileSync(new URL('../Assets/SkillTrial/Resources/SkillTrial/'+name,import.meta.url));
const {skills}=JSON.parse(load('DiHoa.json'));
assert.equal(skills.length,55);
assert.equal(new Set(skills.map(x=>x.id)).size,55);
assert.equal(new Set(skills.map(x=>JSON.stringify(x.waves))).size,55);
for(const s of skills){
 assert.equal(s.waves.length,s.contacts.length);
 const tier=Math.floor(s.fire/5);
 assert.equal(s.realm,['Địa giai','Thiên giai','Thánh giai'][tier]);
 assert.equal(s.scale,[1,1.6,2.6][tier]);
 assert.equal(s.contacts[0],1.12);
 assert(Number.isInteger(s.gesture)&&s.gesture>=30&&s.gesture<50);
 assert(s.span>s.contacts.at(-1)+.5 && s.contacts[0]>.48);
 for(const [i,w] of s.waves.entries()){
  assert(w.areas.length && (!i||s.contacts[i]>s.contacts[i-1]));
  for(const a of w.areas){
   assert(a.type>=0&&a.type<=3&&a.r>0&&a.brush>=0&&a.brush<18,s.id);
   if(a.type===2)assert(a.hole>0&&a.hole<a.r,s.id);
  }
 }
}
// The lotus is a composite, never an extra fire in the catalogue.
const lotus=load('PixelFX/DiHoaLotus.png'),sequence=load('PixelFX/DiHoaLotusFrames.bytes');
assert.equal(lotus.readUInt32BE(16),1024);
assert.equal(lotus.readUInt32BE(20),2048);
const pixels=inflateSync(lotus.subarray(41,41+lotus.readUInt32BE(33)));
for(let tile=16;tile<=27;tile++){
 if(tile===26)continue; // occupied by the 2x2 overlay
 const size=tile===25?512:256;
 let visible=0;
 for(let row=0;row<size;row++){
  const p=((tile>>2)*256+row)*4097+1+(tile%4)*1024;
  for(let i=p;i<p+4*size;i+=4)if(pixels[i+3]>64)visible++;
 }
 assert(visible>1000,'Missing lotus texture '+tile);
}
const hz=sequence.readUInt16LE(0),frames=sequence.readUInt16LE(2);
assert.equal(hz,90);
const sealTime=2.4;
assert.equal(frames,Math.ceil((sealTime+3.32)*hz)+1);
const blast=load('PixelFX/DiHoaLotusBlast.png'),intro=load('PixelFX/DiHoaLotusIntro.png');
const ward=load('PixelFX/DiHoaLotusWard.png');
assert.equal(ward.readUInt32BE(16),2048);
assert.equal(ward.readUInt32BE(20),2048);
assert.equal(blast.readUInt32BE(16),2048);
assert.equal(blast.readUInt32BE(20),2048);
assert.equal(intro.readUInt32BE(16),2000);
assert.equal(intro.readUInt32BE(20),560);
const rider=load('PixelFX/DiHoaLotusRider.png');
assert.equal(rider.readUInt32BE(16),1792);
assert.equal(rider.readUInt32BE(20),1792);
const cels=new Set(),orbits=Array.from({length:9},()=>new Set());
let offset=4;
for(let n=0;n<frames;n++){
 const count=sequence.readUInt16LE(offset),layers=new Set(),seat=new Set(),spirits=new Set();
 offset+=2;
 for(let j=0;j<count;j++,offset+=13){
  const tile=sequence[offset],flags=sequence[offset+1],seated=(flags&192)!==0,channel=flags&15;
  if(flags&32){
   assert(seated&&channel<9&&tile<120&&!spirits.has(channel));
   assert(n>.4*hz&&n<(sealTime+.38)*hz);
   spirits.add(channel);
   const dx=sequence.readInt16LE(offset+3)/1024,dy=sequence.readInt16LE(offset+5)/1024;
   if(n>1.1*hz&&n<2.15*hz)assert(Math.hypot(dx,dy-.88)>1.21);
   if(n>(sealTime+.21)*hz)assert(Math.hypot(dx,dy-.39)<.42);
   orbits[channel].add((flags&192)+(dx>0?1:0));
   continue;
  }
  assert(((tile<=27&&tile!==26)||(tile>=32&&tile<96))&&channel<=10);
  if(tile>=32){assert.equal(channel,9);cels.add(tile);continue;}
  if(tile>=16&&tile<=24)assert.equal(channel,tile-16);
  if(tile===25||tile===27)assert.equal(channel,9);
  if(tile>=16)(seated?seat:layers).add(tile);
 }
 if(n>=.9*hz&&n<=sealTime*hz)assert.equal(spirits.size,9,'Missing live fire at frame '+n);
 if(n>=Math.ceil(.24*hz)&&n<=Math.floor((sealTime+3.08)*hz))assert.equal(seat.size,11,'Missing throne at frame '+n);
 if(n<(sealTime+.14)*hz)assert.equal(layers.size,0,'Launched before rise');
 if(n>=Math.ceil((sealTime+.64)*hz)&&n<=Math.floor((sealTime+1.60)*hz))assert.equal(layers.size,11,'Petals and filigree at frame '+n);
 if(n>=Math.ceil((sealTime+1.78)*hz))assert.equal(layers.size,0,'Petals left over after impact');
}
for(const arc of orbits)assert.equal(arc.size,4,'Spirit did not pass in front of and behind the caster on both sides');
const layouts=sequence.readUInt16LE(offset);
offset+=2;
assert(layouts>1);
const seenLayouts=new Set();
for(let i=0;i<layouts;i++){
 const points=[],dist=[];
 for(let j=0;j<9;j++,offset+=4){
   const x=sequence.readInt16LE(offset)/1024,y=sequence.readInt16LE(offset+2)/1024;
   dist.push(Math.hypot(x,y));
   assert(Math.hypot(x,y*.5)>1.08,'Fire obscures the target');
   assert(points.every(([a,b])=>Math.hypot(a-x,(b-y)*.5)>1.14),'Overlapping fires');
   points.push([x,y]);
 }
 assert(Math.min(...dist)<1.56 && Math.max(...dist)>3 && Math.max(...dist)<=3.65);
 seenLayouts.add(JSON.stringify(points));
}
assert.equal(seenLayouts.size,layouts);
console.log('Kim Lien: '+layouts+' distinct scatter patterns with nine clear landing points each');
assert.equal(offset,sequence.length);
assert.equal(cels.size,64,'Missing blast frames');
console.log('Kim Lien: nine distinct masks, spectral lotus and gold veins, '+frames+' frames at '+hz+' Hz');
const signatures=new Set();
for(let fire=5;fire<15;fire++){
 const tier=(fire<10?'Heaven':'Sacred')+(fire%5||'');
 for(const [part,cols,w,h] of [['',8,128,128],['Intro',5,400,112]]){
  const data=load('PixelFX/DiHoa'+tier+part+'.png'),stride=4*w*cols+1;
  assert.equal(data.readUInt32BE(16),cols*w);
  assert.equal(data.readUInt32BE(20),cols*h);
  const rgba=inflateSync(data.subarray(41,41+data.readUInt32BE(33)));
  // Seal starts and ends transparent. The separate level banner fills every frame.
  for(let i=part?0:1;i<(part?cols*cols:cols*cols-1);i++){
   let luminous=0;
   for(let y=0;y<h;y++){
    const pos=(Math.floor(i/cols)*h+y)*stride+1+(i%cols)*w*4;
    for(let p=pos;p<pos+w*4;p+=4)luminous+=rgba[p+3]*Math.max(rgba[p],rgba[p+1],rgba[p+2]);
   }
   assert(luminous>0,tier+part+' empty frame '+i);
   signatures.add(luminous);
  }
 }
}
assert(signatures.size>800,'Missing invocation animation');
console.log('Heaven / Sacred: 10 x 25 opening frames, 10 x 64 invocation frames');
const masks=new Set(),bursts=new Set(),streams=new Set();
for(let n=0;n<15;n++){
 const book=skills.filter(x=>x.fire===n);
 assert.equal(book.length,n<5?3:4);
 const surge=load('PixelFX/DiHoaSurge'+n+'.png');
 assert.equal(surge.readUInt32BE(16),1024);
 assert.equal(surge.readUInt32BE(20),2048);
 const overlay=inflateSync(surge.subarray(41,41+surge.readUInt32BE(33)));
 for(let i=0;i<128;i++){
  let lit=0;
  for(let y=0;y<128;y++){
   const start=(y+128*(i>>3))*4097+(i&7)*512+1;
   for(let p=start;p<start+512;p+=4){
    const alpha=overlay[p+3],peak=Math.max(overlay[p],overlay[p+1],overlay[p+2]);
    if(alpha>205)assert(peak>=72,'Dark pixel in surge '+n+' frame '+i);
    if(alpha>32)lit++;
   }
  }
  if(i<118)assert(lit>25,'Empty surge '+n+' frame '+i);
 }
 const art=load('PixelFX/DiHoaCast'+n+'.png');
 assert.equal(art.readUInt32BE(16),1024);
 assert.equal(art.readUInt32BE(20),1024);
 const sheet=inflateSync(art.subarray(41,41+art.readUInt32BE(33)));
 const sig=new Set();
 for(let frame=0;frame<64;frame++){
  let visible=0,shape='';
  for(let j=0;j<128;j++){
   const row=((frame>>3)*128+j)*4097;
   assert.equal(sheet[row],0);
   for(let i=0;i<128;i++){
    const p=row+1+((frame&7)*128+i)*4;
    const alpha=sheet[p+3],peak=Math.max(sheet[p],sheet[p+1],sheet[p+2]);
    if(alpha>205)assert(peak>=72,'Opaque dark cast pixel '+n+' frame '+frame);
    if(alpha>32)visible++;
    if(i%3===0 && j%3===0)shape+=String.fromCharCode(alpha);
   }
  }
  assert(visible>40,'Empty cast '+n+' frame '+frame);
  sig.add(shape);
  if(frame===0)streams.add(shape);
  if(frame===40)bursts.add(shape);
 }
 assert.equal(sig.size,64,'Repeated cast frame '+n);
 const data=load('PixelFX/DiHoaLoop'+n+'.png');
 assert.equal(data.readUInt32BE(16),1920);
 assert.equal(data.readUInt32BE(20),1024);
 // Our PNG writer uses a single IDAT chunk and unfiltered RGBA rows.
 const pixels=inflateSync(data.subarray(41,41+data.readUInt32BE(33)));
 const brightness=new Float32Array(128**2*120);
 let dark=0;
 for(let y=0;y<1024;y++){
  assert.equal(pixels[y*7681],0);
  for(let x=0;x<1920;x++){
   const p=y*7681+x*4+1,frame=(y>>7)*15+(x>>7);
   const peak=Math.max(pixels[p],pixels[p+1],pixels[p+2]),alpha=pixels[p+3];
   brightness[frame*16384+(y%128)*128+x%128]=peak*alpha/65025;
   if(alpha>205&&peak<72)dark++;
  }
 }
 assert.equal(dark,0,'Opaque black spot in fire '+n);
 const diffs=[],mean=new Float32Array(16384);
 for(let i=0;i<120;i++){
  let diff=0,sum=0;
  for(let j=0;j<16384;j++){
   const v=brightness[i*16384+j];
   sum+=v;mean[j]+=v/120;
   diff+=Math.abs(v-brightness[((i+1)%120)*16384+j]);
  }
  assert(sum>150 && diff>0,'Empty or frozen flame '+n);
  diffs.push(diff/sum);
 }
 const wrap=diffs[119],median=diffs.sort((a,b)=>a-b)[60];
 assert(wrap<median*1.8 && diffs.at(-1)<median*2.3,'Visible motion discontinuity '+n);
 masks.add(Array.from(mean,v=>v>.28?'#':'.').join(''));
 console.log(book[0].manual,'seam / median =',(wrap/median).toFixed(2),'peak / median =',(diffs.at(-1)/median).toFixed(2));
}
assert.equal(masks.size,15);
assert.equal(streams.size,15);
assert.equal(bursts.size,15);
console.log('3 tiers, 1920 spiral / flight / detonation frames, 15 streams, 15 impacts, 960 animated cast frames');
console.log('15 seamless loops, 1800 frames, 55 distinct attack layouts, '+skills.reduce((n,s)=>n+s.waves.length,0)+' waves');
