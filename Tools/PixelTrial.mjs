// Run from project root with Node 26. Pass the reviewed PixelFX checkout as argument.
// MIT Patch 5294518ce7c72e48b6100a744596e0acf57f2826. No npm dependencies.
import {resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import {crc32,deflateSync} from 'node:zlib';
import {readFileSync,writeFileSync,mkdirSync,existsSync} from 'node:fs';
import {createHash} from 'node:crypto';
const source = pathToFileURL(resolve(process.argv[2],'src')).href;
const {createFrame,clearFrame,createFx,composite,painterFor,hex,WHITE,sparkle}=await import(source+'/core/index.js');
const dest='Assets/SkillTrial/Resources/SkillTrial/PixelFX';
mkdirSync(dest,{recursive:true});
const meta=readFileSync(dest+'/../SacredBeasts.png.meta','utf8').replace('filterMode: 1','filterMode: 0');
function uint(n){const b=Buffer.alloc(4); b.writeUInt32BE(n);return b}
function chunk(name,data){
 const payload=Buffer.concat([Buffer.from(name),data]);
 return Buffer.concat([uint(data.length),payload,uint(crc32(payload))]);
}
function save(file,data,limit=2048){
 writeFileSync(file,data);
 const guid=createHash('md5').update('PNVD/'+file).digest('hex');
  writeFileSync(file+'.meta',meta.replace(/guid: .*/, 'guid: '+guid)
    .replaceAll('maxTextureSize: 2048','maxTextureSize: '+limit)
    .replace('textureCompression: 0',limit===8192?'textureCompression: 2\n    compressionQuality: 95':'textureCompression: 0'));
}
const blue=hex('#47cfff'),ink=hex('#112751'),aqua=hex('#9bffff');
function rain(p,t){
 for(let i=0;i<21;i++){
  const j=(i*13)%21, a=t-j*.067, x=Math.round(Math.cos(i*2.399)*Math.sqrt(i)*19), y=Math.round(Math.sin(i*2.399)*Math.sqrt(i)*3.7);
  if(a<0)continue;
  const tip=y-Math.round(209*Math.max(0,1-a/.38)**1.4), h=tip-53, fade=Math.min(1,(2.6-t)*4);
  p.glowLine(x,tip,x,h,8,blue,.46*fade);
  if(a<.38)p.glowLine(x,h,x,h-60,3,blue,.53);
  for(let k=-2;k<=2;k++) p.line(x+k,h,x+k,tip-Math.abs(k)*3,[ink,blue,WHITE,aqua,ink][k+2],fade);
  p.line(x,h-14,x,h,ink,fade);p.line(x+1,h-14,x+1,h,blue,fade);
  for(const d of [-1,1]){
   p.line(x,h,x+d*6,h-3,ink,fade);
   p.line(x,h+1,x+d*6,h-2,aqua,fade);
  }
  sparkle(p,x,h,2,WHITE,blue,fade);
  const f=(a-.38)/.53;
  if(f<0||f>1)continue;
  p.glow(x,y,29,blue,1-f);
  for(let k=0;k<92;k++){
   const angle=k*2.4,dx=Math.cos(angle)*f*32;
   p.dot(x+dx,y+Math.sin(angle)*f*6,WHITE,1-f);
   if(k%3===0)p.dot(x+dx,y+34*f*(f-1)*(k%7),aqua,1-f);
  }
 }
}
// Each row maps a manual to two distinct primary animation modules.
const manuals = [
 'arcane/spell-charge holy/halo',
 'arcane/blink-in arcane/blink-out',
 'nature/leaf-storm melee/uppercut',
 'water/fountain water/ripples',
 'holy/heal water/bubbles',
 'melee/sword-slash melee/thrust',
 'arcane/rune-circle fire/candle',
 'impacts/shield-block impacts/heavy-landing',
 'pickups/xp-orb holy/blessing',
 'spawn/respawn-beam arcane/mana-burst',
 'melee/double-slash impacts/parry',
 'arcane/arcane-missiles ice/ice-spikes',
 'melee/dagger-flurry melee/spin-slash',
 'melee/heavy-cleave water/wave-crash',
 'status/haste sword-rain',
 'nature/spore-burst critters/butterfly',
 'fire/spirit-flame fire/flame-pillar',
 'water/splash holy/heal-aoe',
 'holy/resurrection arcane/time-stop',
 'nature/healing-bloom water/water-orb',
 'nature/root-snare nature/tornado',
 'arcane/portal scifi/warp-in',
 'water/whirlpool lightning/lightning-strike',
 'nature/earth-spike nature/thorns',
 'arcane/magic-circle-cast ice/frost-nova',
 'ice/ice-shatter arcane/arcane-beam',
 'lightning/electrified lightning/charge-up',
 'melee/spear-sweep lightning/spark-arc',
 'lightning/ball-lightning lightning/storm-cloud',
 'fire/fire-ring lightning/thunderclap',
 'critters/wisp status/charmed',
 'critters/bird holy/feather-burst',
 'melee/claw-swipe impacts/crit-hit',
 'scifi/force-field water/geyser',
 'spawn/summon-rise arcane/star-fall',
 'shadow/shadow-flames explosions/smoke-bomb',
 'critters/ghost scifi/warp-out',
 'spawn/poof shadow/shadow-tendrils',
 'shadow/dark-explosion shadow/eclipse',
 'shadow/void-orb shadow/black-hole',
 'pickups/crystal-shard shadow/curse',
 'holy/sunburst holy/holy-pillar',
 'shadow/hex-sigil fire/fire-tornado',
 'holy/smite shadow/grasping-hands',
 'arcane/arcane-orb spawn/spawn-portal',
 'holy/divine-shield impacts/blunt-hit',
 'status/petrified impacts/ground-slam',
 'spawn/soul-rise status/rage',
 'ice/ice-crystal nature/quake',
 'ice/blizzard-vortex scifi/energy-core'
];
const book=new Map([['VK01-1','lightning/zap-hit']]);
manuals.forEach((row,i)=>row.split(' ').forEach((id,j)=>book.set('CP'+String(i+1).padStart(2,'0')+'-'+(j+1),id)));
const catalog=JSON.parse(readFileSync(dest+'/../catalog.json','utf8').replace(/^\uFEFF/,'')).skills;
const skills=catalog.filter(s=>s.id!=='PT01-1' && s.mode!=='Crimson');
if(skills.length!==book.size || skills.some(s=>!book.has(s.id)) || new Set(book.values()).size!==book.size)throw Error('Missing or shared effect');
const effects=[...book.values(),'impacts/hit-spark'];
const clips=[];
// Capture the actual light colour of each atlas at export time. Ignore ink,
// transparent margins and white spark cores so the spill keeps its hue.
function lightTint(raw,width){
 const stride=width*4+1;
 let r=0,g=0,b=0;
 for(let row=0;row<raw.length;row+=stride){
  for(let i=row+1;i<row+stride;i+=4){
   const x=raw[i],y=raw[i+1],z=raw[i+2],a=raw[i+3];
   if(a<48)continue;
   const high=Math.max(x,y,z),low=Math.min(x,y,z);
   if(high<85||low>180)continue;
   const weight=a*high*high*(high-low);
   r+=x*weight;g+=y*weight;b+=z*weight;
  }
 }
 const peak=Math.max(r,g,b);
 return peak?'#'+[r,g,b].map(c=>Math.round(255*c/peak).toString(16).padStart(2,'0')).join(''):undefined;
}
const stampTints=new Map();
// Four coverage samples per output pixel. Thin ink and glints retain their
// colour at the boundary. Straight averaging would pull in transparent black.
function resolveInk(src,w,h){
  const dst=new Uint8ClampedArray(w*h*4), stride=w*8;
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){
    const i=(y*w+x)*4, p=2*y*stride+8*x, q=p+stride;
    const a=src[p+3], b=src[p+7], c=src[q+3], d=src[q+7], sum=a+b+c+d;
    if(!sum)continue;
    const avg=sum*.25;
    dst[i+3]=avg<38?avg:avg+(Math.min(255,avg*1.18)-avg)*.72;
    for(let j=0;j<3;j++){
      const v=(a*src[p+j]+b*src[p+4+j]+c*src[q+j]+d*src[q+4+j])/sum;
      dst[i+j]=(v-128)*1.064+128;
    }
  }
  return dst;
}
if(process.argv.includes('--thanh-quang')){
  // One texture for both the scene mesh and Canvas. Reserve one white texel for untextured strokes.
  const {paint}=await import('./PixelThanhQuang.mjs');
  const {paintPeaks}=await import('./PixelPhong.mjs');
  const w=8192,stride=w*4+1,raw=Buffer.alloc(w*stride);
  function cell(x,y,width,height,draw,finish,samples=1){
    if(x<0||y<0||x+width>w||y+height>w)throw Error('Frame outside sheet');
    const n=width*samples,h=height*samples;
    let px=new Uint8ClampedArray(n*h*4);
    if(draw){
      const frame=createFrame(n,h);
      draw(painterFor(frame));
      composite(frame,px);
    }
    finish?.(px,n);
    if(samples===2)px=resolveInk(px,width,height);
    for(let j=2;j<height-2;j++)
      raw.set(px.subarray((j*width+2)*4,((j+1)*width-2)*4),(y+j)*stride+1+(x+2)*4);
  }
  paint(hex,cell);
  paintPeaks(hex,cell);
  // A solid 4x4 block survives block compression on desktop and mobile.
  for(let j=0;j<4;j++)raw.fill(255,1+j*stride,17+j*stride);
  save(dest+'/ThanhQuangFrames.png',Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
    chunk('IHDR',Buffer.concat([uint(w),uint(w),Buffer.from([8,6,0,0,0])])),
    chunk('IDAT',deflateSync(raw)),chunk('IEND',Buffer.alloc(0))]),w);
  process.exit(0);
}
if(process.argv.includes('--koi')){
 const {twinKoi}=await import('./PixelKoi.mjs');
 twinKoi(stamp,hex);
 process.exit(0);
}
const dharmaOnly=process.argv.includes('--dharma');
const introOnly=process.argv.includes('--intro');
const crimsonOnly=process.argv.includes('--crimson');
const scriptureOnly=process.argv.includes('--scripture');
for(const id of process.argv.includes("--stage") || dharmaOnly || introOnly || crimsonOnly || scriptureOnly ? [] : effects){
 if(id===book.get('CP25-2'))continue; // Authored by PixelScripture, including full builds.
 const custom=id==='sword-rain', mod=custom?null:await import(source+'/fx/'+id+'.js');
 const {size:[w,h],origin:[x,y],duration}=custom?{size:[224,240],origin:[112,212],duration:2.6}:mod.meta;
 const grid=Math.min(custom?8:duration>=3?7:duration<1?4:6,Math.floor(2048/Math.max(w,h)));
 const name=id.split('/').pop(),W=w*grid,H=h*grid, stride=W*4+1;
 const raw=Buffer.alloc(stride*H), frame=createFrame(w,h), px=new Uint8ClampedArray(w*h*4);
 const fx=custom?null:createFx(mod,{x,y});
 const dt=duration/(grid*grid), sub=Math.ceil(dt*60);
 let max=0;
 for(let i=0;i<grid*grid;i++){
  clearFrame(frame);
  if(custom)rain(painterFor(frame).place(x,y,false),dt*i);
  else{
   if(i)for(let k=0;k<sub;k++)fx.update(dt/sub);
   fx.draw(frame);
  }
  composite(frame,px,null);
  for(let row=0;row<h;row++){
   for(let col=0;col<w;col++){
    const j=(row*w+col)*4+3;
    px[j]*=Math.min(1,Math.min(row,col,h-row-1,w-col-1)/6);
    max=Math.max(max,px[j]);
   }
   raw.set(px.subarray(row*w*4,(row+1)*w*4),stride*(Math.floor(i/grid)*h+row)+1+(i%grid)*w*4);
  }
 }
 if(max<100)throw Error(id);
 save(dest+'/'+name+'.png',Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([uint(W),uint(H),Buffer.from([8,6,0,0,0])])),chunk('IDAT',deflateSync(raw)),chunk('IEND',Buffer.alloc(0))]));
 clips.push({skill:[...book].find(pair=>pair[1]===id)?.[0]??"basic-thrust",family:custom?"sword":id.split("/")[0],name,grid,w,h,x,y,duration,glow:lightTint(raw,W)});
 console.log(name,grid,w,h,x,y,duration);
}
// In-world cues. Draw with PixelFX's indexed painter, just like the one-shot clips.
function stamp(name,w,h,draw,grid=1){
 // A cell owns its glow buffer. No light can leak across the atlas seam.
 const cw=w/grid,ch=h/grid,px=new Uint8ClampedArray(cw*ch*4);
 const raw=Buffer.alloc((w*4+1)*h);
 for(let i=0;i<grid*grid;i++){
  const frame=createFrame(cw,ch);
  draw(painterFor(frame).place(cw>>1,ch>>1,false),i);
  composite(frame,px,null);
  const start=Math.floor(i/grid)*ch*(w*4+1)+(i%grid)*cw*4+1;
  for(let row=0;row<ch;row++) raw.set(px.subarray(row*cw*4,(row+1)*cw*4),start+row*(w*4+1));
 }
 save(dest+'/'+name+'.png',Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([uint(w),uint(h),Buffer.from([8,6,0,0,0])])),chunk('IDAT',deflateSync(raw)),chunk('IEND',Buffer.alloc(0))]));
 stampTints.set(name,lightTint(raw,w));
}
if(clips.length || introOnly){
 const {openings}=await import('./PixelOpenings.mjs');
 openings(stamp,hex,WHITE);
 if(introOnly)process.exit(0);
}
if(clips.length || dharmaOnly || crimsonOnly || scriptureOnly){
 const {dharma,resonance}=await import('./PixelDharma.mjs');
 const rows=clips.length?clips:JSON.parse(readFileSync(dest+'/clips.json','utf8')).clips;
 const sounds={};
 function register(clip){
  const index=rows.findIndex(c=>c.skill===clip.skill);
  if(index<0)rows.push(clip);else rows[index]=clip;
 }
 if(!crimsonOnly && !scriptureOnly){
  register(dharma(stamp,hex,WHITE));
  Object.assign(sounds,resonance());
 }
 if(!dharmaOnly && !scriptureOnly){
  const {crimson}=await import('./PixelCrimson.mjs');
  const {castCel}=await import('./PixelCasts.mjs');
  const set=catalog.filter(s=>s.mode==='Crimson');
  crimson(stamp,hex,WHITE,set,register,sounds);
  const path=dest+'/../SectMotions.json';
  const moves=JSON.parse(readFileSync(path,'utf8')).moves.filter(m=>!set.some(s=>s.id===m.id));
  set.forEach((s,i)=>moves.push({id:s.id,stops:[0,4,8,11,15].flatMap(f=>castCel(102+i,f).v)}));
  writeFileSync(path,'{"moves":[\n'+moves.map(m=>JSON.stringify(m)).join(',\n')+'\n]}\n');
 }
 if(clips.length || scriptureOnly){
  const {scripture}=await import('./PixelScripture.mjs');
  scripture(stamp,hex,WHITE,catalog.find(s=>s.id==='CP25-2'),register,sounds);
 }
 for(const row of rows)if(stampTints.has(row.name))row.glow=stampTints.get(row.name);
 writeFileSync(dest+'/clips.json',JSON.stringify({clips:rows},null,2)+'\n');
 const audio=dest+'/../Resonance/';
 for(const [key,wave] of Object.entries(sounds)){
  writeFileSync(audio+key+'.wav',wave);
  if(existsSync(audio+key+'.wav.meta'))continue; // Keep existing Unity references and importer settings.
  const guid=createHash('md5').update('PNVD/'+key+'.wav').digest('hex');
  writeFileSync(audio+key+'.wav.meta',readFileSync(audio+'CP50-1.wav.meta','utf8').replace(/guid: .*/, 'guid: '+guid));
 }
 if(scriptureOnly){
  const {courtyard}=await import('./PixelCourt.mjs');
  courtyard((k,...args)=>{if(k==='ScriptureHands')stamp(k,...args)},hex,WHITE,sparkle);
  process.exit(0);
 }
 if(dharmaOnly || crimsonOnly){
  const {courtyard}=await import('./PixelCourt.mjs');
  courtyard((k,...args)=>{if(k==='Casting4')stamp(k,...args)},hex,WHITE,sparkle);
  process.exit(0);
 }
}
const polar=(a,r)=>[Math.cos(a)*r,Math.sin(a)*r];
function circle(p,r,c,a=1,n=600){
 for(let k=0;k<n;k++)p.dot(...polar(k*6.283185/n,r),c,a);
}
stamp('Gate',192,192,p=>{
 const gold=hex('#ffca63'),ember=hex('#ff5934');
 for(const r of [22,49,58,77,84,86])circle(p,r,gold);
 for(let j=0;j<96;j++){
  const a=j*Math.PI/48;
  p.line(...polar(a,79),...polar(a,j%4?80:83),WHITE);
  p.glow(...polar(a,85),10,ember,.16);
  if(j%8) continue;
  const b=a+Math.PI/12;
  p.line(...polar(a,57),...polar(a+Math.PI*5/6,57),ember);
  p.line(...polar(a,60),...polar(a,76),gold);
  p.line(...polar(b,61),...polar(b,73),WHITE);
  for(const s of [-1,1]){
   p.line(...polar(b,61),...polar(b+s*.055,68),gold);
   p.line(...polar(b+s*.055,68),...polar(b,73),gold);
  }
  sparkle(p,...polar(a,85),4,WHITE,gold,.9);
 }
 p.glow(0,0,52,ember,.6);
});
stamp('SpiritBlade',96,16,p=>{
 const gold=hex('#ffd277');
 p.glowLine(-30,0,42,0,6,blue,.63);
 p.line(-47,0,44,0,WHITE);
 p.line(-28,-1,39,-1,aqua);p.line(-28,1,39,1,blue);
 p.line(-40,0,-30,0,ink);
 for(let i=-1;i<=1;i+=2){
  p.line(-29,0,-31,6*i,gold);p.line(-31,6*i,-27,4*i,WHITE);
  p.line(-42,0,-37,2*i,gold);
  p.line(-29,0,-19,2*i,gold);
 }
 sparkle(p,-29,0,3,WHITE,blue,1);
});
// Myriad: separate silhouettes for silver, vermilion and imperial swords.
// The edge is outlined on both sides so a blade stays visible against the moon.
stamp('MyriadJian',128,96,p=>{
 const C=x=>hex('#'+x);
 for(let j=0;j<3;j++){
  p.place(0,16+j*32);
  const [dark,steel,facet,edge,gem]=[
   ['03221f','107969','57ebad','ecfff3','5ffffa'],
   ['280926','98233e','fb4c30','fff5c1','ff345b'],
   ['27142b','9e5021','ffc340','fff9db','5ffffa']
  ][j].map(C);
  const gold=C('ffcb61'),rim=C('84412a'),fill=(c,...a)=>p.poly(a,c);
  const w=j===2?7:5;
  fill(dark,[22,-w-2],[40,-w-2],[105,-w],[126,0],[105,w],[40,w+2],[22,w+2]);
  fill(edge,[27,-w],[41,-w-1],[106,1-w],[123,0],[106,w-1],[41,w+1],[27,w]);
  fill(steel,[28,0],[119,0],[103,w-2],[42,w],[28,w-1]);
  fill(facet,[28,-1],[42,1-w],[103,2-w],[118,-1]);
  p.line(31,-1,113,-1,WHITE);p.line(38,1,95,1,dark);
  fill(gold,[27,-5],[62,0],[27,5]);fill(dark,[26,-4],[55,0],[26,4]);
  fill(gem,[31,-2],[49,0],[31,2]);
  p.rect(4,-4,24,9,dark);p.rect(5,-2,22,5,steel);
  for(let n=6;n<24;n+=4)p.line(n,-2,n+2,2,gold);
  for(const side of [-1,1]){
   const wing=(c,k)=>fill(c,[20+k,0],[24+k,side*9],[19+k,side*(15-k)],[30,side*(13-k)],[42-k,side*4],[30,0]);
   wing(dark,0);wing(gold,2);
   p.line(26,side*10,34,side*5,rim);p.line(23,side*12,29,side*10,WHITE);
   if(j===2)p.line(36,side*6,52,side*10,gold);
  }
  for(const [x,r] of [[5,5],[27,8]]){
   for(const [n,c] of [[r,dark],[r-1,gold],[r-3,dark],[r-4,gem]])
    fill(c,[x-n,0],[x,-n],[x+n,0],[x,n]);
   p.dot(x,-1,WHITE);
  }
  for(let x=60;x<95;x+=12)p.line(x,-3,x+3,-1,WHITE);
 }
});
stamp('MyriadSeal',320,320,p=>{
 const gold=hex('#8bffaf'),pearl=hex('#fff7b9'),blue=hex('#53ffdc'),azure=hex('#042c2a');
 p.disc(0,0,145,azure,.58);
 for(const r of [39,56,89,94,113,133,143,146])circle(p,r,r%2?gold:blue,.95,1700);
 for(let n=0;n<144;n++){
  const a=n*Math.PI/72;
  p.line(...polar(a,136),...polar(a,n%3?139:144),pearl);
  if(n%12)continue;
  const b=a+Math.PI/12;
  p.glow(...polar(a,143),15,gold,.55);
  sparkle(p,...polar(a,143),6,WHITE,gold,.95);
  p.line(...polar(a,89),...polar(a+Math.PI*5/6,89),blue,.78);
  for(const sign of [-1,1]){
   p.line(...polar(a,91),...polar(a+sign*.08,112),gold);
   p.line(...polar(a+sign*.08,112),...polar(a,132),pearl);
   p.line(...polar(b,99),...polar(b+sign*.12,105),blue);
   p.line(...polar(b+sign*.12,105),...polar(b,128),blue);
  }
  for(let k=0;k<3;k++)p.line(...polar(b-.052,113+4*k),...polar(b+.052,113+4*k),gold);
 }
 p.glow(0,0,52,blue,.82);sparkle(p,0,0,17,WHITE,blue,1);
});
// Impact at the foot of the descending sword, 16 cels with independent debris.
stamp('MyriadRupture',1024,1024,p=>{
 const jade=hex('#52ffc1'),amber=hex('#ffc054'),rock=hex('#263352'),light=hex('#fff4ae');
 for(let f=0;f<16;f++){
  p.place(128+(f%4)*256,128+Math.floor(f/4)*256);
  const t=f/15,r=12+109*(1-(1-t)**3),a=1-t;
  const at=(theta,d)=>[Math.cos(theta)*d,Math.sin(theta)*d*.34];
  for(let k=0;k<17;k++){
   const angle=k*2.4;
   let prev=[0,0];
   for(let j=1;j<8;j++){
    const q=at(angle+.13*Math.sin(k+j*34),j*r/8);
    p.line(...prev,...q,rock,a);p.line(prev[0],prev[1]-1,q[0],q[1]-1,amber,a); prev=q;
   }
  }
  for(let k=0;k<420;k++){
   const b=k*Math.PI/210;
   for(const scale of [1,.77]){
    const q=at(b,r*scale),z=at(b+.016,r*scale);
    p.line(...q,...z,scale===1?WHITE:jade,a);
    p.line(q[0],q[1]+2,z[0],z[1]+2,amber,a);
    if(k%5===0)p.glow(...q,8,jade,.42*a);
   }
  }
  if(f<8){
   for(let k=-6;k<=6;k++){
    const h=(110-Math.abs(k)*12)*(1-f/8),x=k*(6+f);
    p.poly([[x-6,0],[x*1.4,-h],[x+7,0]],k%2?jade:amber,.84*a);
    p.line(x,0,x*1.4,-h,WHITE,a);
   }
   p.glow(0,-14,84,amber,a);p.disc(0,-14,32*(1-f/8),WHITE,a);
  }
  for(let k=0;k<83;k++){
   const x=((k*73)%197-98)*(t+.12),y=-4*t*(1-t)*(18+k*47%87)+Math.sin(k)*t*13;
   if(k%5===0){
    p.poly([[x-4,y],[x,y-5],[x+4,y-2],[x+2,y+4]],rock,a);
    p.line(x-4,y,x,y-5,light,a);
   }else p.glowLine(x,y,x*.93,y+6,3,k%2?amber:jade,a);
  }
 }
});
if(process.argv.includes('--myriad')) process.exit(0);
stamp('Reticle',64,64,p=>{
 circle(p,26,WHITE);circle(p,24,WHITE,.5);
 for(let k=0;k<8;k++)p.line(...polar(k*Math.PI/4,20),...polar(k*Math.PI/4,30),WHITE);
});
stamp('HaloDisc',48,48,p=>{
 for(let i=0;i<6;i++){
  const a=i*Math.PI/3;
  p.line(...polar(a,21),...polar(a+.9,9),aqua);
  p.line(...polar(a,21),...polar(a+.4,9),WHITE);
  p.glow(...polar(a,15),8,blue,.52);
 }
 circle(p,9,WHITE);circle(p,12,blue);sparkle(p,0,0,5,WHITE,aqua,1);
});
const {courtyard}=await import('./PixelCourt.mjs');
courtyard(stamp,hex,WHITE,sparkle);

const {beasts}=await import('./PixelCourt.mjs');
beasts(stamp,hex,WHITE);
// Transient contact flares, separate from the cast. The origin is the first point of contact.
for (const type of ['Strike','Deflect','Crack','Cinders']) stamp(type,384,384,p=>{
 const guard=type==='Deflect', dust=type==='Cinders', broken=type==='Crack';
 for(let i=0;i<16;i++){
  p.place(48+i%4*96,48+Math.floor(i/4)*96);
  let t=i/16,k=1-t,r=1-k*k*k,hot=hex('#ff8a36'),warm=hex('#ffe797');
  if(guard||broken){
   for(let j=-30;j<31;j++){
    let a=j*.045,x=-Math.cos(a)*(6+16*r)+7,y=Math.sin(a)*(11+23*r);
    if(!broken||j%8!==0)p.dot(x,y,WHITE,k);
    if(i<6)p.glow(x,y,4,blue,.15*k);
   }
  }
  if(!dust && i<5){
   p.glow(0,0,22,guard?blue:hot,.78*k);
   for(let j=0;j<8;j++){
    let a=j*Math.PI/4+.26,l=(j%2?12:27)*(1-i/5);
    p.tri(...polar(a+1.57,3),...polar(a-1.57,3),...polar(a,l),WHITE);
   }
  }
  for(let j=0;j<(broken?27:16);j++){
   let a=dust?j*2.4:(guard?-1:1)*(j*2.4+.36),l=(17+j*13%23)*r;
   let x=Math.cos(a)*l*(guard?-1:1),y=Math.sin(a)*l;
   if(dust){y=y*.13-16*t*(.38+j%3*.25);p.ellipse(x,y,1+3*k,1+2*k,warm,k*.65);continue}
   let m=broken?5:2;
   y+=t*t*9;
   p.line(x*k*.34+x*.66,y*k*.34+y*.66,x,y,j%2?WHITE:warm,k);
   if(broken)p.tri(x,y,x+m*k,y-2,x-m*k,y-6*k,aqua,k);
   p.dot(x,y,i<5?WHITE:guard||broken?aqua:hot,k*1.55);
  }
 }
});
