// node Tools/DiHoaLotus.mjs (requires @napi-rs/canvas to rebake). See Tools/Art.
// The player supplies the nine colours at cast time, from their character save.
import {bakeRider,throne,procession,rise,peak as height,sealTime,duration} from './DiHoaLotusRider.mjs';
import {bakeLotus} from './DiHoaLotusBurst.mjs';
import {crc32,deflateSync} from 'node:zlib';
import {readFileSync,writeFileSync} from 'node:fs';
import {createRequire} from 'node:module';
const {createCanvas,Path2D,loadImage}=createRequire(import.meta.url)('@napi-rs/canvas');
const out='Assets/SkillTrial/Resources/SkillTrial/PixelFX/DiHoaLotus';
const {sin,cos,PI,abs,max,min,pow,round,floor,exp,hypot,sqrt,atan2}=Math,tau=2*PI;
const sat=v=>max(0,min(1,v)),ease=x=>sat(x)**2*(3-2*sat(x)),g=v=>exp(-v*v),fract=t=>t-floor(t);
const rand=n=>fract(sin(n*77.32+.8)*3239.745);
const N=256,W=4*N,H=8*N,raw=Buffer.alloc((W*4+1)*H);
function cell(i,x,y){
 let r=hypot(x,y),a=atan2(y,x),u=x*.5+.5,v=abs(y);
 const lit=(q,alpha)=>[q,q,q,alpha],gold=(p,t)=>[1,.43+.57*sat(p),.09+.88*sat(p*p),t];
 if(i<2){
  // A folded flame petal with a tapering foot, forked veins and hot gold rim.
  const t=sat((u-.025)/.94),arch=max(0,sin(PI*t));
  const h=(.56+.14*t)*pow(arch,.87)*(1+.14*sin(2*PI*t-.35));
  const w=h+.22*arch+.015*sin(t*10)*arch;
  const z=v/(w+.002),s=1-ease((v-w+.02)/.04);
  if(!i){
   const stria=.65+.11*cos(z*14+t*3)+.08*sin(z*34-t*6);
   return lit(.47+.48*stria+.35*g((z-.86)/.13)+.21*g(v/.084),
       (s*(.93-.26*t)+.3*g(max(0,v-w)/.27))*ease(t*7)*ease((1-t)*11));
  }
  const edge=g((v-w)/.018),inner=g((v-.81*w)/.009)*arch,mid=g(v/(.013+.019*arch))*(1-.44*t);
  const fluke=g((v-w*sat((t-.17)*2.2)*(.68-.14*sin(t*7)))/.012)*arch;
  const drops=2.4*g((t-.77)/.044)*g(v/.068)+1.7*g((t-.96)/.027)*g(v/.05);
  const d=(edge+mid+.65*inner+fluke+drops)*ease(t*20)*ease((1-t)*75);
  return gold(.53+.33*sin(9*t)+drops+.42*edge,d+.27*g((v-w)/.084)*arch+.38*g(v/.095)*arch);
 }
 if(i===2){
  const R=r*(1+.13*cos(a*9)),ring=g((r-.68)/.037),dots=g((r-.51)/.053)*pow(.5+.5*cos(9*a),6);
  return gold(.14+.95*g(r/.39)+.7*ring+.9*dots,.66*g(R/.57)+g((R-.8)/.034)+ring+dots+(r<.66?1:0));
 }
 if(i===3)return lit(1,(g(v/(.015+.07*(1-u)))+.4*g(v/.21))*pow(1-u,1.1)*ease(u*10));
 if(i===4){
  const rot=(fract(a*9/tau+.5)-.5)*tau/9;
  const k=abs(r*cos(rot)-.836)+abs(r*sin(rot))*.54;
  const ray=pow(max(0,cos(a*54)),12);
  return gold(.59+.28*cos(a*9),g((r-.75)/.009)+.74*g((r-.8)/.006)+g((r-.94)/.014)+
    ray*ease((r-.77)*53)*ease((.93-r)*48)+g((k-.074)/.012)+.28*g((r-.85)/.097));
 }
 if(i===5)return lit(1,g(r*2.4)*.84+g(r*7)*.53);
 if(i===6)return gold(.99,g(r*4)+.8*max(g(x*42)*g(y*2.3),g(y*45)*g(x*2.3)));
 if(i===7)return lit(1,g((r-.84)/.018)+.36*g((r-.81)/.067)+.14*g((r-.7)/.26));
 // Eight boiling frames. Each spout thins to curls that tear off the edge.
 const f=(i-8)/8;
 const root=ease(u*5)*ease((1-u)*3),wave=sin(2*PI*f-11*u);
 const d=y+.29*wave*u+.14*sin(17*u-4*PI*f)*u;
 const noise=sin(u*16-2*PI*f+8*d)*sin(14*d-7*u)+.57*sin(29*d+9*u-4*PI*f)+.3*cos(47*d+16*u+2*PI*f);
 const size=(.81-.61*u)*root,z=abs(d)/(.022+size);
 if(abs(y)>.97)return lit(0,0);
 const q=1.38-.94*z+.40*noise-.72*u;
 return lit(.49+.65*sat(q),root*ease((.97-abs(y))*5)*(ease(q*1.92)+.36*g(z*1.08)));
}
for(let y=0;y<W;y++)for(let x=0;x<W;x++){
 const pix=cell((y>>8)*4+(x>>8),(x%N+.5)/128-1,1-(y%N+.5)/128);
 let j=y*(4*W+1)+1+4*x;
 for(let c=0;c<4;c++)raw[j+c]=round(255*sat(pix[c]));
}
// Coordinates follow the 784 x 448 CC0 drawing by GDJ (Tools/Art).
// Bake nine separately tinted interiors with the untouched spectral brushwork
// over them. Each small mask is fitted to its own bounds so that it can unfold
// from the centre without the cost of nine full-size layers.
const flower=await loadImage(readFileSync('Tools/Art/SpectralizedLotus.png'));
if(flower.width!==784||flower.height!==448)throw Error('Unexpected lotus dimensions');
bakeLotus(out,flower);
await bakeRider(out);
const cx=392,cy=338;
const shapes=[
 [[190,330,393,450],[200,386],'M196 384 Q280 390 366 341 L386 336 Q384 401 346 424 Q259 483 196 384Z','M216 394 Q297 453 382 348'],
 [[44,193,391,375],[52,201],'M52 199 C127 273 271 196 354 330 L383 336 C207 403 58 364 52 199Z','M70 232 C165 318 298 289 373 337'],
 [[104,59,385,342],[115,67],'M114 65 C246 94 246 189 378 333 C264 224 104 219 114 65Z','M125 79 C203 195 229 167 356 312'],
 [[209,-3,396,346],[278,3],'M278 1 C378 57 371 172 389 338 C263 220 135 165 278 1Z','M279 22 C228 142 295 198 375 311'],
 [[274,17,514,351],[396,26],'M396 25 C536 120 549 200 392 344 C239 203 256 123 396 25Z','M396 47 Q379 201 392 338'],
 [[390,-3,579,346],[509,4],'M509 1 C658 161 492 249 397 338 C413 170 408 82 509 1Z','M508 22 C562 142 490 197 408 311'],
 [[400,59,691,342],[679,67],'M681 65 C702 226 524 226 407 333 C525 206 538 95 681 65Z','M671 79 C585 201 545 182 424 312'],
 [[397,185,751,375],[743,194],'M743 192 C734 348 555 410 402 336 L432 327 C522 203 657 282 743 192Z','M721 226 C630 318 502 287 412 337'],
 [[392,330,594,450],[584,385],'M586 382 Q477 513 397 357 L394 336 L417 340 Q493 388 586 382Z','M568 394 Q480 445 398 348']
];
function printTile(i,size,draw){
 const c=createCanvas(size,size),brush=c.getContext('2d');
 brush.scale(size/256,size/256);
 draw(brush);
 const pixels=brush.getImageData(0,0,size,size).data;
 for(let y=0;y<size;y++){
   const p=((i>>2)*N+y)*(4*W+1)+1+4*N*(i%4);
   raw.set(pixels.subarray(y*size*4,(y+1)*size*4),p);
 }
}
for(const [i,[[x,y,right,bottom],[tx,ty],path,vein]] of shapes.entries()){
 printTile(16+i,N,b=>{
   b.scale(N/(right-x),N/(bottom-y)); b.translate(-x,-y);
   const contour=new Path2D(path),veins=new Path2D(vein);
   const grad=b.createLinearGradient(cx,cy,tx,ty);
   for(const [p,col] of [[0,'#ffffff'],[.22,'#bababa'],[.5,'#fafafa'],[.81,'#ababab'],[1,'#ffffff']])grad.addColorStop(p,col);
   b.fillStyle=grad;b.fill(contour);
   b.strokeStyle='#ffffff';b.lineWidth=3;b.stroke(contour);
   b.clip(contour);
   for(const [w,alpha] of [[53,.25],[20,.35],[5,.96]]){
     b.strokeStyle='rgba(255,255,255,'+alpha+')';b.lineWidth=w;b.stroke(veins);
   }
 });
}
// 25 occupies two columns in each of the bottom two rows. It is drawn at
// 7:4 in both clients. Use the spare column for fine, untinted gold veins.
printTile(25,512,b=>{ b.imageSmoothingQuality='high'; b.drawImage(flower,0,0,N,N) });
printTile(27,N,b=>{
 b.scale(N/784,N/448);
 for(const [,tip,path,vein] of shapes){
   b.lineJoin='round';b.lineCap='round';
   b.strokeStyle='#ffdd75';b.lineWidth=3;b.stroke(new Path2D(path));
   b.strokeStyle='#fff3c0';b.lineWidth=2.3;b.stroke(new Path2D(vein));
   const [x,y]=tip;
   b.fillStyle='#ffffee';b.beginPath();b.arc(x,y,4,0,tau);b.fill();
 }
});
// Two spare cells for the irregular ash and glowing cinders under each fire.
printTile(28,N,b=>{
 const g=b.createRadialGradient(128,128,0,128,128,117);
 g.addColorStop(0,'#110b14fa');g.addColorStop(.62,'#100a11b0');g.addColorStop(1,'#10080d00');
 b.fillStyle=g;
 for(let i=0;i<43;i++){
   const a=tau*rand(i+44),r=rand(i+117)*84;
   b.beginPath();b.arc(128+cos(a)*r,128+sin(a)*r,49-23*rand(i+62),0,tau);b.fill();
 }
});
printTile(31,N,b=>{
 b.strokeStyle=b.fillStyle='white';b.lineCap='round';
 for(let i=0;i<14;i++){
   const a=tau*rand(i+343);let x=128,y=128;
   for(let j=0;j<4;j++){
     const dir=a+rand(i*4+j+20)-.5,k=13+rand(i*4+j+88)*14;
     b.beginPath();b.moveTo(x,y);x+=cos(dir)*k;y+=sin(dir)*k;
     b.lineTo(x,y);b.lineWidth=5-j;b.globalAlpha=1-.18*j;b.stroke();
   }
 }
 for(let j=0;j<45;j++){
   const a=tau*rand(j+129),r=rand(460+j)*110;
   b.globalAlpha=.45+.55*rand(j+175);
   b.fillRect(128+r*cos(a),128+r*sin(a),2+6*rand(j+39),3+5*rand(j+201));
 }
});
function u32(n){let b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
function chunk(tag,data){const v=Buffer.concat([Buffer.from(tag),data]);return Buffer.concat([u32(data.length),v,u32(crc32(v))])}
writeFileSync(out+'.png',Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',Buffer.concat([u32(W),u32(H),Buffer.from([8,6,0,0,0])])),chunk('IDAT',deflateSync(raw)),chunk('IEND',Buffer.alloc(0))]));

// Each stamp is relative to the actual flying seed (or to the struck ground).
// Slot 0..8 follows the nine selected spirits, 9 is untinted, 10 is gold.
function at(time){
 const t=time-sealTime;
 const stamps=[],dt=t-1.78,echo=t-2.12;
 const open=ease((t-.19)/.29),loft=ease((t-.253)/.236);
 const throwing=ease((t-.53)/.11),fly=ease((t-.64)/.48);
 const land=ease((t-1.095)/.26),fold=ease((t-1.602)/.178);
 const h=t<.64?rise(time)+.37+1.91*loft:
   height+2.28-(height+1.24)*fly+.29*sin(PI*fly)+.23*land;
 const radius=(.22*open+.37*ease((t-.34)/.16)+.08*ease((t-.64)/.22)+1.58*land)*(1-.87*fold);
 const turn=PI*.5+.12*sin(t*4)+1.2*throwing+fly*1.53+land*1.44+fold*1.27;
 // Keep the same anchor when the bud folds for travel. Open again just
 // above the target, tuck the nine tips in, then release the shock wave.
 const tilt=.04*sin(7*t)+.16*(throwing-land)*sin(tau*fly);
 const width=radius*2.96,scale=width/784;
 const root=h-.407*radius,stretch=1-.38*(throwing-land);
 const flowerPart=(tile,slot,x,y,w,l,alpha)=>{
   x*=scale*stretch;y*=scale;
   add(tile,slot,x*cos(tilt)-y*sin(tilt),root+x*sin(tilt)+y*cos(tilt),w*scale*stretch,l*scale,tilt,alpha);
 };
 const bud=i=>ease((t-.19-.022*abs(i-4))/.17);
 const add=(tile,c,x,y,w,b,a=0,opacity=1)=>{
   if(opacity>.008&&w>.012&&b>.012)stamps.push([tile,c,sat(opacity),x,y,w,b,a*180/PI]);
 };
 const ray=(tile,c,a,r,y,w,b,alpha,off=0)=>add(tile,c,r*cos(a),y+r*sin(a),w,b,a+off,alpha);
 const disc=(tile,c,r,y,a,alpha)=>add(tile,c,0,y,r*2,r*2,a,alpha);
 throne(time,add,shapes);
 procession(time,add,shapes);
 // A warm pin of light connects the converging flames to the new bud.
 const flash=g((t-.257)/.073);
 if(flash>.01){
   add(5,10,0,h,.89,.93,0,.91*flash);
   add(6,9,0,h,.47,.82,0,flash);
   add(6,9,0,h,1.94,.24,0,.85*flash);
 }
 if(t<.19)return stamps;
 if(t>1.04&&dt<.54){
   const power=ease((t-1.04)/.29)*(1-ease(dt/.54));
   add(4,9,0,.05,9.7*power,3.2*power,-.025*wave(t),power*.65);
   add(7,10,0,.05,10.9,3.6,0,.37*power);
 }
 // Flight ribbons follow the projected path at runtime, including left-facing casts.
 const nova=()=>add(32+round(63*sat((dt+.2)/1.74)),9,0,1.2,13.4,10.8,0,1);
 if(dt<0){
   if(dt>=-.2)nova();
   disc(5,10,2*radius,h,0,.48*open);
   disc(4,9,1.17*radius,h,-.46*turn,open*.84);
   const rim=ease((t-.37)/.084);
   for(const [i,[,[tx,ty]]] of shapes.entries()){
     const dx=(tx-cx)*stretch,dy=cy-ty,a=atan2(dy,dx)+tilt;
     const p=bud(i),spin=(1-p)*1.79,dist=hypot(dx,dy)*scale;
     ray(5,i,a+spin,dist*(.7+.75*(1-p)),root,.71*radius,.71*radius,.68);
     ray(8+floor(t*25+i*1.37)%8,i,a,dist*.94,root,.65*radius,.27*radius,.83*p);
   }
   for(const i of [3,5,2,6,4,1,7,0,8]){
     const [x,y,right,bottom]=shapes[i][0],p=bud(i);
     const w=right-x,l=bottom-y;
     flowerPart(16+i,i,(x+w*.5-cx)*p,(cy-y-l*.5)*p,w*p,l*p,p);
   }
   flowerPart(25,9,0,cy-224,784,448,.94*rim);
   flowerPart(27,9,0,cy-224,784,448,.86*rim);
   for(const [i,[,[tx,ty]]] of shapes.entries()){
     const a=atan2(cy-ty,(tx-cx)*stretch)+tilt,d=hypot((tx-cx)*stretch,cy-ty)*scale;
     const k=fract(2.1*t+i*.53),glint=.09+.096*cos(12*t+i*4)**2;
     ray(6,9,a,d,root,glint*radius,glint*radius*1.8,.92*rim,-a);
     ray(6,i,a+k*.093,d+.33*k,root,.24,.38,rim*sin(PI*k));
   }
   add(7,10,0,root-.33*radius,1.9*radius,.39*radius,0,.75*open);
   disc(2,9,.226*radius,root,-turn,open);
   disc(6,9,.22*radius+.72*fold,root,t,.97);
   add(6,9,0,root,5.8,.46,0,.58*throwing);
   for(let i=0;i<27;i++){
     const a=turn+i*2.4,j=fract(t*1.83+rand(i)),r=radius*(1.65-.67*j);
     ray(6,i%9,a+j*.72,r,h,.22,.13,throwing*sin(PI*j));
   }
 }else{
   const u=sat(dt/.98),edge=1-(1-u)**4,fade=1-ease((dt-.32)/.60),shock=exp(-9*dt);
   const y=1.25-.39*edge;
   disc(5,10,5.5,y,0,.71*fade);
   for(let i=0;i<3;i++){
     const s=sat((dt-i*.084)/.77),r=6.95*sqrt(s);
     disc(7,i===1?9:10,r,y,0,.97*(1-s));
     add(7,10,0,0,r*2.56,r*.72,0,1-s);
   }
   for(let i=0;i<9;i++){
     const a=PI*.5+tau*i/9+.15*edge;
     const j=sat((dt-.01*(i%3))/.59),r=.14+(1-(1-j)**3)*3.86;
     const frame=8+floor(t*30+i*3)%8;
     ray(frame,i,a,r*.77,y,1.86*r,r*.89,1-j*j);
     const curl=.29*sin(j*5+i*.97);
     ray(8+(frame+4)%8,i,a+curl,r*.93,y,1.53*r,.44*r,.95*sin(PI*j),curl);
     ray(frame,9,a,r*.87,y,1.72*r,r*.21,.86*(1-j));
     ray(6,9,a,r*1.44,y,.84,1.67,sin(PI*j));
     ray(3,9,a,r*.95,y,r*2.3,1.1,.9*(1-j));
     // Chambers flare in the petal's own hue before disintegrating.
     ray(0,i,a,r*.81,y,r*.95,r*.55,.84*(1-ease(j/.36)));
     ray(1,9,a,r*.81,y,r*.95,r*.55,.96*(1-ease(j/.36)));
     for(let k=0;k<5;k++){
       const n=5*i+k,p=sat((dt-rand(n)*.088)/(.49+rand(n+26)*.64));
       const b=a+(rand(n+25)-.5)*.66;
       const d=(.22+.78*rand(n+18))*(1-(1-p)**3)*5.85;
       const X=d*cos(b),Y=y+d*sin(b)-1.85*p*p;
       const w=(.16+.35*rand(n-2))*(1-p*p);
       add(k%2?6:3,k<2?9:i,X,Y,w*(k%2?1:4),w,b,1-p*p);
     }
   }
   for(let k=0;k<5;k++){
     const s=sat((dt-k*.035)/.52),d=sin(PI*s);
     add(8+floor(t*31+k)%8,k===2?9:10,(k-2)*.53,d*1.69,(k===2?6.4:5.5)*d,1.92*d,PI/2-(k-2)*.23,d);
   }
   // A second crown opens on the far side of the shock front. Its gold
   // tracery fractures as the individually coloured petals fall away.
   if(dt<.59){
     for(let i=0;i<9;i++){
       const u=sat((dt-.026*abs(i-4))/.48),p=1-(1-u)**3;
       const a=PI*.5+(i-4)*(.19+.26*p);
       const length=5.73*p*(1-.055*abs(i-4)),w=(.36+.76*p)*length*.39;
       const alpha=ease(u/.25)*(1-ease((u-.35)/.65));
       ray(0,i,a,length*.57,.34,length,w,alpha*.42);
       ray(1,9,a,length*.57,.34,length,w,alpha*.89);
       ray(6,9,a,length,.34,.76,.76,alpha);
     }
   }
   nova();
   // The nine flights to their scattered destinations are driven by Ground.
   disc(5,9,3.1*shock+.57,y,0,fade);
   add(6,9,0,y,15,2,.03,shock);
   add(6,9,0,y,1.83,12,0,shock);
   if(echo>=0){
     // The living flames use their own 120-frame loops on the map and in the book.
     const p=sat(echo/.56);
     add(7,9,0,.04,11.4*sqrt(p),3.52*sqrt(p),0,1-p);
   }
 }
 return stamps;
}
function wave(t){return sin(3*t)}
// Little-endian frame count, then counts and 13-byte stamps. Fixed point to
// make the preview and game agree without a per-frame allocation or curve bake.
const hz=90,num=Math.ceil(duration*hz)+1,buf=Buffer.alloc(2*1024*1024);
buf.writeUInt16LE(hz);buf.writeUInt16LE(num,2);
let off=4,peak=0;
for(let i=0;i<num;i++){
 const stamps=at(i/hz);peak=max(peak,stamps.length);
 off=buf.writeUInt16LE(stamps.length,off);
 for(const [tile,channel,a,x,y,w,h,deg] of stamps){
   for(const n of [tile,channel,round(a*255)])off=buf.writeUInt8(n,off);
   for(const n of [x,y,w,h,(deg%360)/100])off=buf.writeInt16LE(round(n*1024),off);
 }
}
// Bake irregular landings once so both clients can sample the same cast
// without rerolling positions on each frame. Measure clearance in the camera
// projection, but constrain range in the game's ground plane.
const layouts=128;
off=buf.writeUInt16LE(layouts,off);
let seed=511;
for(let index=0;index<layouts;index++){
 let points;
 for(let attempt=0;attempt<1000;attempt++){
   points=[];
   for(let j=0;j<160&&points.length<9;j++){
     const x=(rand(++seed)-.5)*7.16,y=(rand(++seed)-.5)*7.16;
     if(hypot(x,y)>3.58||hypot(x,y*.5)<1.09)continue;
     if(points.some(([a,b])=>hypot(x-a,(y-b)*.5)<1.146))continue;
     points.push([x,y]);
   }
   if(points.length===9 && points.filter(([x,y])=>hypot(x,y)<1.96).length>=2 &&
      points.filter(([x,y])=>hypot(x,y)>3.02).length>=2 &&
      points.some(([x,y])=>hypot(x,y)<1.55) &&
      abs(points.reduce((s,[x])=>s+x,0))<5.2 && abs(points.reduce((s,[,y])=>s+y,0))<5.2)break;
   if(attempt===999)throw Error('Cannot scatter Kim Lien '+index);
 }
 // A 4-byte offset per spirit in the same 1/1024 units as the burst.
 for(const pair of points)for(const v of pair)off=buf.writeInt16LE(round(v*1024),off);
}
writeFileSync(out+'Frames.bytes',buf.subarray(0,off));
console.log({num,peak,bytes:off});
