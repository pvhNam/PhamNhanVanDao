// node Tools/PixelDiHoa.mjs (Node 22+). One 120-frame sequence per spirit at 60 fps.
// Shared atlas: tiles 0..719 = thumbnails, 720..735 = signs, 736..1023 = animated brushes.
import {writeCasts} from './DiHoaCasts.mjs';
import {writeSurges} from './DiHoaSurge.mjs';
import {crc32,deflateSync} from 'node:zlib';
import {writeFileSync,readFileSync,mkdirSync} from 'node:fs';
const folder='Assets/SkillTrial/Resources/SkillTrial/PixelFX/', review='Logs/DiHoa/';
mkdirSync(review,{recursive:true});
const {sin,cos,PI,pow,abs,max,min,floor,round,exp,hypot}=Math,tau=2*PI,S=128,D=4096;
const sat=x=>max(0,min(1,x)),fract=x=>x-floor(x);
function hash(i){i=Math.imul(i^223171,2654435761); i=Math.imul(i^(i>>>14),2246822519);return ((i^(i>>>13))>>>0)/4294967296;}
function u32(x){const b=Buffer.alloc(4);b.writeUInt32BE(x);return b}
function chunk(t,v){const b=Buffer.concat([Buffer.from(t),v]);return Buffer.concat([u32(v.length),b,u32(crc32(b))])}
function png(w,h,p){
 const rows=Buffer.alloc(h*(w*4+1));
 for(let j=0;j<h;j++)p.copy(rows,j*(w*4+1)+1,j*w*4,(j+1)*w*4);
 return Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',Buffer.concat([u32(w),u32(h),Buffer.from([8,6,0,0,0])])),
 chunk('IDAT',deflateSync(rows,{level:6})),chunk('IEND',Buffer.alloc(0))]);
}
function art(name,w,h,buf,guid,soft=false){
 const out=folder+name+'.png';writeFileSync(out,png(w,h,buf));
 let meta=readFileSync(folder+'MyriadJian.png.meta','utf8').replace(/guid: \w+/, 'guid: '+guid).replaceAll('maxTextureSize: 2048','maxTextureSize: '+max(w,h));
 if(soft)meta=meta.replace('filterMode: 0','filterMode: 1');
 meta=meta.replace(/maxTextureSize: (1920|2000)\b/g,'maxTextureSize: 2048');
 writeFileSync(out+'.meta',meta);
}
const palette=[
 '161e5a 467edf b4eaff f0fcff','003b24 00bf46 59ff4b e2ff8d','11087d 004ffb 00dcff a8ffff',
 '480726 df2805 ff8805 fff34c','48211e b76a0e ffd33b fffda0','27054a 7633d5 cf88ff fbf1ff',
 '1b0350 6613d5 d351ff ffceff','042b68 018ed3 59eeff deffff','430023 c30029 ff1332 ff9770',
 '4e131e de4b03 ffb204 fff28a','041344 2a5bc5 86cfff eafaff','12360e 53b70e c2ff17 ffff9c',
 '022141 0479ac 04e4ff a2ffff','27003d 7501bc d022fd f68cff','482236 ae6328 eeb968 fff3b0'
].map(row=>row.split(' ').concat('ffffff').map(h=>h.match(/../g).map(v=>parseInt(v,16))));
const field=new Float32Array(S*S), atlas=Buffer.alloc(D*D*4);
function spot(x,y,rx,ry,power,soft=2){
 rx=max(.68,rx);ry=max(.68,ry);
 const x0=max(0,Math.ceil(x-rx)),x1=min(S-1,floor(x+rx)),y0=max(0,Math.ceil(y-ry)),y1=min(S-1,floor(y+ry));
 for(let v=y0;v<=y1;v++){
   let dy=(v-y)/ry;
   for(let u=x0;u<=x1;u++){
    let dx=(u-x)/rx, k=1-dx*dx-dy*dy;
    if(k>0)field[v*S+u]+=power*(soft===1?k:soft===2?k*k:k*k*k*k);
   }
 }
}
const dot=(x,y,r,a)=>spot(x,y,r,r,a);
let fluid=true;
function line(x,y,X,Y,r,a){
 if(fluid){
  const len=hypot(X-x,Y-y),steps=max(1,Math.ceil(len*2-1e-8));
  for(let i=0;i<steps;i++){
   const u=(i+.5)/steps;
   dot(x+(X-x)*u,y+(Y-y)*u,r,a*len/steps/max(.88,r));
  }
  return;
 }
 let n=max(1,Math.ceil(hypot(X-x,Y-y)));
 for(let i=0;i<n;i++)dot(x+(X-x)*i/n,y+(Y-y)*i/n,r,a/max(1,r));
}
function path(n,fn,r,a){
 let p=fn(0);
 for(let i=1;i<=n;i++){
  const q=fn(i/n);line(...p,...q,typeof r==='function'?r(i/n):r,typeof a==='function'?a(i/n):a);
  p=q;
 }
}
function ring(x,y,w,h,r,v,angle=0,span=tau){
 path(96,k=>[x+w*cos(angle+k*span),y+h*sin(angle+k*span)],r,v);
}
function star(x,y,r,a){
 spot(x,y,r*.18,r,a);spot(x,y,r*.78,r*.19,a);dot(x,y,r,.23*a);dot(x,y,1.45,a);
}
function leaf(x,y,angle,w,len,a){
 for(let j=-1;j<=1;j+=2)
  path(12,u=>[x+len*(u-.5)*cos(angle)-j*w*sin(PI*u)*sin(angle),y+len*(u-.5)*sin(angle)+j*w*sin(PI*u)*cos(angle)],.92,a);
}
function emit(tile,id,buf=atlas,width=D,cols=32){
 let row=floor(tile/cols)*S,col=(tile%cols)*S;
 for(let y=1;y<S-1;y++)for(let x=1;x<S-1;x++){
  let g=field[y*S+x];
  if(g<.005)continue;
  let j=((y+row)*width+col+x)*4;
  let edge=sat(min(x,y,S-1-x,S-1-y)*.19);
  if(id===-1){
   buf[j]=buf[j+1]=buf[j+2]=255;buf[j+3]=round(255*sat(g)*edge);continue;
  }
  const ramp=palette[id], s=min(3.999,3.94*(1-exp(-.96*g))),l=floor(s);
  let a=sat(2.9*g),v=s-l;
  for(let k=0;k<3;k++){
   let tone=ramp[l][k]*(1-v)+ramp[l+1][k]*v;
   buf[j+k]=round(tone);
  }
  buf[j+3]=round(a*255*edge);
 }
 field.fill(0);
}
// A periodically advected field. Every octave travels an integer number
// of periods up the plume. The lower frequencies bend the sampling path of
// the smaller eddies. There is no frame-dependent random seed.
const noiseData=Float32Array.from({length:256*256},(_,j)=>hash(j*41+934)*2-1);
function noise(x,y,period=16){
 const i=floor(x),j=floor(y);
 let a=x-i,b=y-j;
 a=a*a*(3-2*a);b=b*b*(3-2*b);
 let k=i&255,l=(i+1)&255,o=(j&(period-1))*256,p=((j+1)&(period-1))*256;
 return (noiseData[o+k]*(1-a)+noiseData[o+l]*a)*(1-b)+(noiseData[p+k]*(1-a)+noiseData[p+l]*a)*b;
}
// Height is a flight time, so each turn in the rising gas reaches the base
// first, then the shoulder, then the tip. All three noise bands wrap at t=1.
function core(id,t){
 const a=t*tau,x=63.5,y=92;
 const both=fn=>{for(let s of [-1,1])fn(s)};
 const bell=u=>sin(PI*sat(u));
 const beat=b=>(1+cos(b))*.5;
 const flare=(curve,r,p)=>{
  path(56,curve,u=>max(1,r*bell(u)**.68),u=>p*bell(u)**.55);
  path(46,curve,u=>2+r*2.4*bell(u),u=>.25*p*bell(u));
 };
 const jet=(X,Y,H,R,heat,bend,key=0)=>{
  // Advect narrow sheets at different speeds. A pinch in the outer sheet
  // releases a hot parcel above it while the next tongue grows from below.
  const seed=13+id*31+key*11,lag=H/[79,60,56,66,48,56,69,89,95,86,64,77,54,49,68][id];
  const swing=[.43,.75,1,.65,.78,.63,.52,.47,1.18,.71,.72,.87,.76,.66,.53][id];
  for(let j=max(2,Math.ceil(Y-H*1.15));j<=min(S-2,Y+R*.31);j++){
   const u=(Y-j)/H,z=sat(u),air=z*(1.23-.23*z)*lag;
   const phase=a-PI*air, q=4*air-8*t;
   const f=noise(seed,q,8),b=noise(seed+27,q*2,16);
   const center=X+bend(z,phase)+swing*(.13+z)*min(10,R)*(.79*f+.36*b);
   // Short rolls overtake slower ones; hot tongues stretch and detach.
   const front=u+z*(.13*f-.11*b+.08*sin(4*phase+seed));
   const base=sat(1+u*H/(R*.31))*sat((1.12-u)*6)*sat((1.04-front)*5);
   const width=(.68+.39*sin(PI*sat(z*1.75)))*(1-.84*front);
   const feed=.88+.24*sin(phase*3+seed)+.13*cos(phase*5+key);
   for(let i=max(2,floor(center-R*1.6));i<=min(S-3,center+R*1.6);i++){
    const n=(i-center)/R;
    const warp=noise(seed+n*1.35,q,8),fin=noise(seed+19+n*3.3+warp*.87,q*2,16);
    const strand=noise(seed+41+n*7.8+warp*2+fin*.74,q*4,32);
    const d=abs(n)+(.16+.17*z)*warp+.16*fin+.068*strand;
    const edge=width*feed-d;
    const rim=exp(-edge*edge*116);
    const flicker=.83+.23*fin+.19*strand-.12*warp;
    const hot=sat((width*.54-abs(n+.12*fin)) * 3.6)*sat((.65-u+.15*warp)*2);
    const body=(sat((edge+.045)*9)*.46+rim*.49+hot*.86)*flicker;
    field[j*S+i]+=heat*base*(body*(1-.72*z)+.09*exp(-n*n*1.4)*(1-z));
   }
  }
 };
 // A light brush and its exhaust travel on the same curve.
 function motes(n,turns,orbit,r=1.5,light=.9){
  for(let k=0;k<n;k++){
   const v=fract(hash(743*k+id*29)+t*turns),seed=hash(113*k+id*271);
   const [X,Y]=orbit(v,seed,k),p=bell(v)*light;
   const rad=r*(.96+.42*hash(8+k));
   const [px,py]=orbit(max(0,v-.038),seed,k);
   line(X,Y,px,py,rad,p*.48);dot(X,Y,rad,p);dot(X,Y,rad*2.6,p*.16);
  }
 }
 function curl(X,Y,r,b,dir,level){
  flare(u=>{let v=b+dir*7.5*u,d=r*(1-.89*u);return [X+d*cos(v),Y+d*sin(v)]},2,level);
 }
 function ripple(v,w,p,aspect=.29){
  ring(x,y,w*(.31+.69*v),w*(.31+.69*v)*aspect,1.45,p*bell(v));
 }
 // Each spirit has its own fuel geometry and timing. Keep the floor and
 // solid details separate from the turbulent air above them.
 const ground=[];
 // Smaller tongues detach and cool on the way up.
 const drift=[6,17,12,15,9,14,8,7,10,11,17,16,20,12,6][id];
 for(let k=0;k<12;k++){
  const v=fract(t*(1+k%2)+hash(19*k+213*id)),s=k%2?1:-1;
  const r=hash(k*83+id),peak=46+26*r;
  const rise=u=>{
   const z=v+(u-.44)*.22,b=a-z*5+k*3;
   return [x+s*(4+12*r+drift*z*sin(b)*.8)+(id===9?18*z:0),y-peak*z-4];
  };
  flare(rise,1.8+1.5*r,.55*bell(v)**1.5);
  if(k%3===0)star(...rise(.8),2.6,.71*bell(v));
 }
 switch(id){
 case 0:{ // Ngân Mang — a comb of silver lances, released in succession
  jet(x,y,74,14,1.12,(u,b)=>u*(6*sin(2*b)+3*sin(4*b)));
  both(s=>jet(x+6*s,y,48+6*sin(a+s),6,.66,(u,b)=>s*11*u+3*sin(b*3+s)*u,s));
  for(let i=0;i<13;i++){
   let v=fract(t*2+i*.383),dx=(hash(i+15)-.5)*50;
   let h=79-abs(dx)*1.1,px=x+dx*(.5+v*.6),py=y-h*v;
   flare(u=>[px-dx*.19*(1-u),py+min(20,h*v+2)*(1-u)],1.05,1.1*bell(v));
   star(px,py,4,1.7*bell(v));
  }
  ground.push(()=>{
   ring(x,y,32,8,1,.52);
   for(let i=0;i<24;i++){let b=i*tau/24+a*.5;dot(x+32*cos(b),y+8*sin(b),1.4,.74)}
  });
  break;
 }
 case 1:{ // Thanh Đằng — climbing vines, young leaves carried into the curls
  jet(x,y,59,12,.76,(u,b)=>8*u*sin(2*b));
  both(s=>{
   const vine=u=>[x+s*(6+15*sin(PI*u)+6*sin(7*u-a+s))+5*u*cos(a-u*5),y-51*u+4*u*sin(a+s)];
   flare(vine,3.3,.87);
   let [X,Y]=vine(1);
   curl(X+s*9,Y-4,11,1.57+s*1.1+.45*sin(a+s),s,.87);
   jet(x+s*6,y,70,7,.66,(u,b)=>s*(12*sin(b*2)*u+6*sin(PI*u)),3*s);
   for(let i=0;i<4;i++){
    let v=fract(t+i/4+s*.12),[X,Y]=vine(v),b=s*(-.68+.32*sin(3*a+i));
    leaf(X+s*5,Y-3,b,2.4,10,1.2*bell(v));dot(X+s*5,Y-3,6,.24*bell(v));
   }
  });
  motes(25,2,(v,z)=>[x+(z-.5)*(21+78*v),y-43*v*v-8*sin(v*PI)],1.45,1.1);
  break;
 }
 case 2:{ // Trầm Lân — four ghost lights bob out of phase with the main flame
  jet(x,y,72,20,.93,(u,b)=>u*(13*sin(b+.3)+6*cos(2*b)));
  both(s=>{
   for(let k=0;k<2;k++){
    let b=a+s*1.7+2.3*k,px=x+s*(31+7*cos(b)),py=y-12-k*26+6*sin(b*2)+4*sin(b);
    let r=4.5-k*1.25;
    jet(px,py,5.7*r,r,1.1,(u,c)=>u*(4*cos(c*2+b)+2*s),s*(k+1));
    dot(px,py-1,r,1.66);dot(px,py-2,r*2.4,.26);
   }
  });
  ground.push(()=>{for(let k=0;k<3;k++)ripple(fract(t+k/3),49,.82,.24)});
  motes(17,1,(v,z)=>[x+64*(z-.5)+9*sin(a+8*z-v*7),y-71*v],1.3);
  break;
 }
 case 3:{ // Xích Sa — two counterposed sand streams feed a twisting funnel
  jet(x,y,71,12,.92,(u,b)=>(1+u*11)*sin(2*b-u*2)+u*7*sin(b));
  both(s=>{
   const spiral=u=>[x+s*(5+u*20)*sin(u*11-2*a)+8*u*sin(a-u*3),y-64*u+4*s*sin(u*11-2*a+1.57)];
   flare(spiral,1.65,.51);
   motes(31,1,(v,z,k)=>{
    let [px,py]=spiral(v);
    return [px+(z-.5)*(8+24*v),py+4*sin(k*23)];
   },1.2,.89);
  });
  ground.push(()=>{
   both(s=>{
    const stream=u=>{
     const b=a+u*3.82,r=53-36*u+2*sin(6*u+a);
     return [x+s*r*cos(b),y+s*r*.33*sin(b)-u*6];
    };
    flare(stream,4.1,.89);flare(stream,1.78,1.06);
    motes(56,2,(v,z,k)=>{
     let [X,Y]=stream(v);return [X+(z-.5)*15,Y+6*cos(k*79)];
    },1.49,1.32);
   });
  });
  break;
 }
 case 4:{ // Thạch Tủy — staggered vents lift heavy fragments which fall back
  for(let k=-2;k<=2;k++){
   const wave=beat(2*a-k*1.9)**2;
   jet(x+k*9,y-2,45-abs(k)*7+17*wave,9,.89,(u,b)=>u*(k*2.4+4*sin(3*b+k)),k);
  }
  for(let k=0;k<21;k++){
   const v=fract(t*2+hash(k+15)),dx=hash(k*19)-.5,sz=1.5+hash(5*k)*1.85;
   const X=x+dx*(42+33*v),Y=y-4*v*(1-v)*(19+hash(k*41)*46);
   leaf(X,Y,k+4*v,sz,sz*2.45,bell(v));dot(X,Y,sz*1.7,.51*bell(v));
  }
  ground.push(()=>{
   for(let k=0;k<16;k++){
    let b=k*tau/16,X=x+36*cos(b),Y=y+11*sin(b),h=7+9*hash(k+43),d=cos(b)*h*.44;
    line(X-2,Y,X+d,Y-h,1.35,.69);line(X+3,Y,X+d+2,Y-h*.78,1.4,.52);
    line(X,Y,X+d,Y-h,4.1,.52+.3*sin(a*2+k*3));line(X-3,Y,X+4,Y,1.35,.56);
   }
  });
  break;
 }
 case 5:{ // Vân Hải Lôi — curling thunderheads roll up over a luminous column
  jet(x,y,49,21,1.11,(u,b)=>u*7*cos(3*b));
  for(let k=-3;k<=3;k++){
   let b=a+k*1.73,xx=x+k*11+2*sin(b),yy=y-62+abs(k)*9+4*cos(b);
   let rad=12+3.4*cos(b*2);
   dot(xx,yy,rad*1.72,.17);curl(xx,yy,rad,k*.63+.8*sin(b),k%2?1:-1,.58);
   curl(xx*.85+x*.15,yy+14,rad*.75,k*1.34-.92*sin(b),k%2?-1:1,.56);
   jet(xx,yy+13,23,9,.39,(u,c)=>u*5*sin(2*c+k),k+5);
  }
  for(let k=-1;k<=1;k++){
   const flash=.1+1.47*beat(3*a+k*3.46)**10;
   const bolt=u=>[x+k*(19+21*u)+6*noise(k+54+14*u,4*t,4)+2*sin(47*u+k),y-44+48*u];
   path(37,bolt,1.48,flash);path(37,bolt,5.8,flash*.21);
   const [X,Y]=bolt(.62);
   path(24,u=>[X+13*u*cos(k)+3*sin(13*u),Y+15*u],1,flash*.8);
   star(...bolt(1),7,flash);
  }
  break;
 }
 case 6:{ // Tử Trúc — hollow bamboo stalks and leaves fluttering on an updraft
  jet(x,y,66,17,1.01,(u,b)=>6*sin(b*2)*u+5*sin(b+u),1);
  for(let i=0;i<7;i++){
   const b=i*tau/7,px=x+29*cos(b),py=y+9*sin(b),h=10+17*hash(i+19)+3*cos(a+b);
   const stalk=u=>[px+u*3*sin(a+b-u),py-h*u];
   path(18,stalk,2.37,.51);
   for(let n=0;n<4;n++){
    let [X,Y]=stalk(n/4);line(X-1.8,Y,X+1.8,Y,1.18,.85);
   }
  }
  for(let i=0;i<18;i++){
   const v=fract(t+i/18),b=i*4.83+4.1*v,alpha=bell(v)**.7;
   const X=x+(22+23*v)*cos(b),Y=y-78*v+7*sin(b)+4*cos(2*a+i);
   const rot=b+.88*sin(3*a+i);
   leaf(X,Y,rot,1.92,9,alpha);
   line(X-3*cos(rot),Y-3*sin(rot),X+3*cos(rot),Y+3*sin(rot),1.75,alpha);
   dot(X,Y,6,.29*alpha);
  }
  break;
 }
 case 7:{ // Sương Phách — a narrow updraft through facets opening like a fan
  jet(x,y,76,11,1.05,(u,b)=>u*6*sin(3*b)+4*sin(PI*u)*cos(b));
  both(s=>jet(x+s*4,y,53,7,.79,(u,b)=>s*14*sin(PI*u)+u*5*sin(2*b+s),s));
  for(let i=-6;i<=6;i++){
   let b=i*.239-PI/2,h=25+15*(i%2===0)+6*cos(2*a-abs(i)*.9);
   const X=x+h*cos(b),Y=y+h*sin(b)*.63;
   flare(u=>[x+(X-x)*u,y+(Y-y)*u],2.1,.72);
   leaf(x+(X-x)*.68,y+(Y-y)*.68,b,2.54,h*.62,.7);
   if(i%2===0)star(X,Y,4,.52+.83*beat(3*a+i));
  }
  both(s=>curl(x+17*s,y-40+4*sin(2*a+s),9,1.42+.6*sin(a+s),s,.64));
  for(let k=0;k<11;k++){
   const v=fract(t+k*.173),X=x+70*(hash(k*3)-.5)+6*sin(a+k),Y=y-15-v*68;
   star(X,Y,4.7,1.1*bell(v));
   for(let n=0;n<3;n++){let b=n*PI/3+a;line(X-3*cos(b),Y-3*sin(b),X+3*cos(b),Y+3*sin(b),1,.59*bell(v))}
  }
  break;
 }
 case 8:{ // Liệt Uyên — surges driven up through cracks, ballistic ejecta
  const vent=beat(2*a+.38*sin(a))**3;
  jet(x,y,51+23*vent,15,1.03,(u,b)=>u*(8*sin(3*b)+3*sin(5*b)));
  both(s=>jet(x+s*9,y,24+25*beat(a*2+s)**2,6,.74,(u,b)=>s*u*(13+4*cos(2*b+s)),s));
  motes(39,2,(v,z,k)=>[x+(z-.5)*(11+88*v),y-4*v*(1-v)*(21+48*hash(37*k))],1.41,1.18);
  ground.push(()=>{
   for(let k=0;k<13;k++){
    const b=k*tau/13,d=46+9*hash(30*k);
    const crack=u=>[x+cos(b)*u*d+4*sin(14*u+k),y+sin(b)*u*18+1.7*sin(21*u+k)];
    path(17,crack,1.6,u=>.36+.88*beat(2*a-u*4+k*.47)**3);
    path(17,crack,5.4,.18);
    let [X,Y]=crack(.67);
    line(X,Y,x+d*cos(b+.29),y+17*sin(b+.29),1.28,.72);
   }
   star(x,y,13,1+vent);
  });
  break;
 }
 case 9:{ // Tinh Vẫn — falling embers cut across the flame in a crosswind
  jet(x,y,65,15,.98,(u,b)=>u*u*17+u*6*cos(b*2));
  both(s=>jet(x+8*s,y,39,6,.65,(u,b)=>u*(12+11*s)+sin(b*3)*u*4,s));
  for(let k=0;k<6;k++){
   let v=fract(2*t+k/6),X=x+(hash(k*19+32)-.53)*69,Y=y+8*sin(k*21);
   const meteor=u=>[X+(1-v)*27+12*u,Y-(1-v)*63-24*u];
   flare(meteor,2.55,1.31*bell(v));star(...meteor(0),5.3,1.82*bell(v));
   star(X,Y,10,beat(tau*v)**12);
  }
  ground.push(()=>{
   for(let k=0;k<5;k++){
    const b=k*tau/5+a*.2,c=b+tau*.4;
    line(x+45*cos(b),y+14*sin(b),x+45*cos(c),y+14*sin(c),1.13,.59);
    star(x+45*cos(b),y+14*sin(b),5,1.34);
   }
   ring(x,y,45,14,1.46,.8);
  });
  break;
 }
 case 10:{ // Tinh Hà — three streams lift stars into a tilted spiral
  jet(x,y,62,11,.91,(u,b)=>u*14*sin(b*2-u*2));
  for(let k=0;k<3;k++){
   const arm=u=>{
    const b=k*tau/3+a-5.1*u,r=5+41*u,dx=r*cos(b);
    return [x+dx,y-16-20*u+.33*r*sin(b)-.28*dx+3*cos(b*2)];
   };
   flare(arm,2.35,.81);
   for(let j=0;j<8;j++){
    const v=fract(t+j/8);
    star(...arm(v),2+4*hash(j+16*k),1.38*bell(v));
   }
  }
  motes(32,1,(v,z)=>[x+(12+22*v)*cos(6*v+z*tau),y-v*77+6*sin(6*v+z*tau)],1.44,1.08);
  ground.push(()=>{spot(x,y,39,14,.33);ring(x,y,29,7,1.33,.47)});
  break;
 }
 case 11:{ // Vạn Yêu — paired horns flare apart, then recoil
  const roar=beat(a)**3;
  jet(x,y,46+15*roar,17,1.01,(u,b)=>u*5*sin(b*3));
  both(s=>{
   jet(x+s*5,y,69,9,.96,(u,b)=>s*(21*u+8*sin(PI*u)+7*u*cos(2*b)-10*u**3+12*u*beat(b)**3),s);
   for(let k=0;k<3;k++){
    flare(u=>[x+s*(8+u*(35+7*roar)),y-5-5*k-21*u*u+4*sin(a*2-u*6+k)],2.12,.56+k*.061);
   }
   leaf(x+s*12,y-26-3*roar,-s*.4,1.7,12,1.26);
  });
  motes(34,2,(v,z,k)=>[x+(k%2?1:-1)*(10+v*36),y-6-72*v*z+12*v*v],1.45,1.14);
  break;
 }
 case 12:{ // Quy Khư — alternate breakers, curling spray and a low whirlpool
  jet(x,y,66,15,.75,(u,b)=>19*sin(u*4-b)*u);
  both(s=>{
   const turn=a+(s<0?PI:0),lift=beat(turn);
   const top=31+23*lift,reach=16+11*cos(turn+.72);
   const wave=u=>[x+s*(reach*u+19*sin(PI*u)),y-top*(1-cos(u*PI/2))];
   flare(wave,4.14,.96);
   curl(x+reach*s-s*8,y-top,9.4,s>0?0:PI,-s,.85);
   motes(14,2,(v,z)=>[x+s*(reach+(z-.5)*37*v),y-top+21*v*v-61*v*(1-v)*z],1.68,.94);
  });
  ground.push(()=>{
   for(let i=0;i<3;i++)flare(u=>{
    let b=i*tau/3-a+3.76*u,r=53-36*u;
    return [x+r*cos(b),y+.28*r*sin(b)-4*u];
   },2.95,1.18);
  });
  break;
 }
 case 13:{ // Hư Không — a suspended violet heart draws two streams inward
  const Y=y-10+3.8*sin(a);
  jet(x,Y,59,12,.74,(u,b)=>u*10*cos(b*2)+3*sin(PI*u)*sin(b));
  both(s=>{
   jet(x+4*s,Y,50,6,.91,(u,b)=>s*(14*sin(PI*u)-u*6+u*5*sin(b*2+s)),s);
  });
  flare(u=>[x+5*u*sin(7*u+a),y-30*u],1.87,.82);
  star(x,Y-12,6,1.35);
  for(let k=0;k<8;k++){
   let b=a+k*tau/8,X=x+37*cos(b),Y=y-40+24*sin(b)+6*cos(2*a+k);
   const size=4+2*cos(a+k*3);
   leaf(X,Y,b+.34,2.1,2*size,.9);dot(X,Y,6,.22);
  }
  ground.push(()=>{
   for(let i=0;i<2;i++)flare(u=>{
    let b=i*PI+a-4.5*u,r=49-22*u;
    return [x+r*cos(b),y+.28*r*sin(b)];
   },2.8,.72);
   spot(x,y,45,14,.24);
  });
  break;
 }
 case 14:{ // Thần Hải — light runs from candle to candle with a passing breeze
  jet(x,y,76,14,1.05,(u,b)=>u*u*(9*sin(b)+6*sin(2*b+1)));
  for(let k=0;k<12;k++){
   let b=k*tau/12,X=x+36*cos(b),Y=y+12*sin(b),p=beat(a-b)**3;
   const h=6+9*p+3*cos(2*b);
   line(X,Y,X,Y-h,1.9,.63);
   jet(X,Y-h,12+16*p,3.2+.9*p,.96,(u,c)=>u*u*5*sin(c+X*.05),k+1);
   dot(X,Y-h,3,1.06);dot(X,Y-h,7,.37);
  }
  motes(19,1,(v,z)=>[x+(z-.5)*58+5*v*sin(a+5*z),y-73*v],1.31);
  ground.push(()=>ring(x,y,36,12,1.48,.74));
  break;
 }
 }
 // Roll up the sides of the hot stream. Paired, rising eddies carry
 // filaments out of the body. Sample backwards so there are no holes.
 const heat=field.slice(),offsetX=new Float32Array(S*S),offsetY=new Float32Array(S*S);
 const spin=[.32,.66,.68,.84,.52,.36,.36,.31,.78,.56,.64,.59,.54,.75,.43][id];
 for(let k=0;k<8;k++){
  const dir=k%2===0?1:-1,v=fract(t+hash(31*k+id*15)),z=hash(k*21+id*49);
  const X=x+dir*(5+z*16+v*3)+6*sin(4*v+k),Y=y-81*v;
  const radius=10+z*7,omega=spin*dir*bell(v)*2.46;
  for(let j=max(1,floor(Y-radius));j<=min(S-2,Y+radius);j++)
   for(let i=max(1,floor(X-radius));i<=min(S-2,X+radius);i++){
    const dx=i-X,dy=j-Y,w=1-(dx*dx+dy*dy)/(radius*radius);
    if(w<=0)continue;
    const b=omega*w*w;
    offsetX[j*S+i]+=dx*(cos(b)-1)-dy*sin(b);
    offsetY[j*S+i]+=dy*(cos(b)-1)+dx*sin(b);
   }
 }
 for(let j=1;j<S-1;j++)for(let i=1;i<S-1;i++){
  const n=j*S+i;
  if(!offsetX[n]&&!offsetY[n])continue;
  const px=i+offsetX[n],py=j+offsetY[n];
  if(px<0||py<0||px>=127||py>=127)continue;
  const ix=floor(px)+floor(py)*S,fx=fract(px),fy=fract(py);
  field[n]=(heat[ix]*(1-fx)+heat[ix+1]*fx)*(1-fy)+(heat[ix+S]*(1-fx)+heat[ix+S+1]*fx)*fy;
 }
 for(const draw of ground)draw();
 if(id!==13){
  spot(x,y,39,10,.172);spot(x,y,16,5,.68);spot(x,y-2,6,5,1.15);
 }
 const inner=blur(field,2),outer=blur(inner,7);
 for(let i=0;i<field.length;i++)field[i]=.83*field[i]+.22*inner[i]+.24*outer[i];
}
function blur(source,radius){
 const tmp=new Float32Array(S*S),result=new Float32Array(S*S);
 for(let j=0;j<S;j++){
  let total=0;
  for(let i=-radius;i<S;i++){
   if(i+radius<S)total+=source[j*S+i+radius];
   if(i>radius)total-=source[j*S+i-radius-1];
   if(i>=0)tmp[j*S+i]=total/(radius*2+1);
  }
 }
 for(let i=0;i<S;i++){
  let total=0;
  for(let j=-radius;j<S;j++){
   if(j+radius<S)total+=tmp[(j+radius)*S+i];
   if(j>radius)total-=tmp[(j-radius-1)*S+i];
   if(j>=0)result[j*S+i]=total/(radius*2+1);
  }
 }
 return result;
}
if(process.argv.includes('--proof')){
 const motion=process.argv.includes('--motion');
 const columns=motion?6:5;
 for(let i=0;i<15;i++){
  core(i,0);
  const first=field.slice();field.fill(0);
  core(i,1);
  const gap=field.reduce((p,v,k)=>max(p,abs(v-first[k])),0);
  if(gap>.001)throw Error('Non-periodic flow '+i+' peak light change '+gap);
  field.fill(0);
  for(let k=0;k<(motion?columns:1);k++){
   core(i,motion?k/columns:11/48);
   emit(motion?i*columns+k:i*48+11,i);
  }
 }
 proof(motion);process.exit(0);
}
const effects = {art,emit,field,blur,hash,noise,spot,dot,line,star,leaf,ring,path,palette};
if(!process.argv.includes('--casts'))writeSurges(effects);
if(process.argv.includes('--surges'))process.exit(0);
writeCasts(effects);
if(process.argv.includes('--casts'))process.exit(0);
// The 48-frame gallery uses one texture. Only the selected spirit needs
// its full 120-frame strip, stored separately so normal play loads it lazily.
for(let i=0;i<15;i++){
 const frames=Buffer.alloc(1920*1024*4);
 for(let j=0;j<120;j++){core(i,j/120);emit(j,i,frames,1920,15)}
 art('DiHoaLoop'+i,1920,1024,frames,'72bf1e781004405c8c7267077a2ed8'+String(i).padStart(2,'0'),true);
 for(let j=0;j<48;j++){core(i,j/48);emit(i*48+j,i)}
}
function proof(motion=false){
 const cols=motion?6:5,w=cols*144,h=(motion?15:3)*144,p=Buffer.alloc(w*h*4);
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){
  let i=floor(y/144)*cols+floor(x/144),q=motion?i:i*48+11;
  let sx=x%144-8,sy=y%144-8,key=((floor(q/32)*128+sy)*D+q%32*128+sx)*4;
  let a=(sx<0||sx>=S||sy<0||sy>=S)?0:atlas[key+3]/255;
  const b=(x%144===0||y%144===0)?36:9;
  for(let k=0;k<3;k++)p[(y*w+x)*4+k]=round((b+k*5)*(1-a)+(atlas[key+k]??0)*a);
  p[(y*w+x)*4+3]=255;
 }
 writeFileSync(review+(motion?'CurrentStudy':'Flames')+'.png',png(w,h,p));
}
fluid=false;
proof();

// Neutral masks. A warning uses the exact same footprint as its hit test.
// Disk & ring radius = 54, streak width = 44. Sector opens 90 degrees towards +X.
dot(64,64,63,1);emit(720,-1);
star(64,64,54,1);emit(721,-1);
for(let j=0;j<4;j++){
 for(let y=0;y<S;y++)for(let x=0;x<S;x++){
   let u=x-64,v=y-64,d=hypot(u,v);
   let margin=[min(58-abs(u),22-abs(v)),54-d,-abs(d-54),min(54-d,(u-abs(v))*.707)][j];
   field[y*S+x]=(margin>0?.17:0)+.39*exp(-abs(margin)*.38)+.7*sat(1.7-abs(margin));
 }
 if(j===0)for(let x of [24,52,80,108])for(let k of [-1,1])line(x-5,64+k*10,x+1,64,1.9,.82);
 else if(j===1||j===3)ring(64,64,49,49,1.3,.26,j===3?-PI/4:0,j===3?PI/2:tau);
 emit(722+j,-1);
}
for(let j=0;j<3;j++){
 const n=6+j*2;
 ring(64,64,54,54,1.1,.95);ring(64,64,51,51,.89,.58);
 for(let k=0;k<n;k++){
   let a=k*tau/n,b=a+2*tau/n;
   line(64+46*cos(a),64+46*sin(a),64+46*cos(b),64+46*sin(b),1.27,.85);
   leaf(64+47*cos(a),64+47*sin(a),a,3,21,.94);
 }
 emit(726+j,-1);
}
// Four streaks: silver lance, forked thunder, fissure and intertwining vine.
for(let f=0;f<16;f++){
 const t=f/16,a=t*tau,r=64;
 for(let j=0;j<4;j++){
  for(let sign of [-1,1]){
   const thread=u=>{
    const wave=[3*sin(14*u-a),sin(17*u-2*a)*7+sin(38*u+sign*a)*5+sin(70*u+sign*a)*3,
     sin(17*u+1)*6+sin(37*u)*3+sin(61*u)*4,15*sin(11*u-a)][j];
    return [6+116*u,64+wave*sign*sin(PI*u)**.45];
   };
   path(96,thread,16,.24);path(96,thread,3,.82);
   if(j===3)for(let k=0;k<6;k++)leaf(...thread(.08+k*.16),sign*.8,2.5,14,.94);
   if(j===1||j===2)for(let k=0;k<7;k++){
    const [x,y]=thread(.05+k*.13),d=sign*(15+14*hash(k+71));
    path(24,u=>[x+9*u+sin(13*u+a)*2,y+u*d],u=>2*(1-u)+.7,.67);
   }
   for(let k=0;k<4;k++)star(...thread(fract(k*.25+t)),6,.77);
  }
  emit(736+16*j+f,-1);
 }
 // Upright crystals, stalks, pillars and the light column.
 for(let j=0;j<3;j++){
  spot(r,101,47,14,.68);ring(r,102,41,10,2,.92);
  for(let k=-2;k<=2;k++){
   const h=(81-abs(k)*21)*(1+.06*sin(k+a)),x=64+k*12,w=10-abs(k)*2;
   const stem=u=>[x+u*k*6,99-u*h];
   path(70,stem,w*1.8,.4);
   path(70,stem,u=>j===0?.9+w*(1-u):w*.42,.89);
   if(j===1)for(let p=0;p<4;p++){
    let [b,c]=stem(.1+p*.27);
    line(b-5,c,b+5,c,2,1);leaf(b+6*(p%2?1:-1),c-5,p%2?-1:1,3,17,.79);
   }
   if(j===0)leaf(x+k*3,99-h*.5,-PI/2+k*.105,w,h,1);
   if(j===2)path(40,u=>[x+k*(1-u)*8+7*sin(12*u-a),99-h*u],u=>6*(1-u),.8);
  }
  emit(800+j*16+f,-1);
 }
 // Vortex, wave, burst, breath, ember wheel, dark rift, ring of teeth.
 for(let j=0;j<7;j++){
  const n=[5,12,16,9,6,8,14][j];
  for(let k=0;k<n;k++){
   const q=k*tau/n,sign=k%2?1:-1;
   const trace=u=>{
    let rad=[52-44*u,51+2*sin(7*u+a),7+u*(36+14*hash(k)),51*u,50-17*u,45+7*sin(11*u-a)+3*sin(31*u),54-22*u][j];
    let b=q+a*n**-1;
    b+=[u*3.8,(u-.5)*tau/n,sign*u*.07,0,1.35*u,u*tau/n,.07*sin(PI*u)][j];
    if(j===3)b=(k-4)*.172+.07*sin(10*u-a+q*3);
    return [r+rad*cos(b),r+rad*sin(b)];
   };
   path(48,trace,9,j===3?.22:.14);path(42,trace,u=>1+(j===3?3:1.45)*sin(PI*u),.69);
   if(j===6||j===4)leaf(...trace(.46),q+a/n+(j===4?-.83:0),3,16,.77);
   if(j===2||j===1||j===5)star(...trace(.88),4+2*cos(a+q*2),.84);
  }
  if(j===1||j===5||j===6)ring(r,r,53,53,2,.85);
  if(j===2)star(64,64,35,.83);
  emit(848+j*16+f,-1);
 }
 // Flying shard, meteor, and charge with fangs. Nose at x=104.
 for(let j=0;j<4;j++){
  for(let k=-2;k<=2;k++){
   const pathFn=u=>[100-93*u,64+k*6*(1-u)+sin(12*u-a+k)*5*u];
   path(68,pathFn,u=>.8+12*(1-u),.26);path(68,pathFn,u=>1+3*(1-u),.68);
  }
  if(j===0){leaf(64,64,0,8,93,1);line(12,64,114,64,2.4,.95)}
  if(j===1){dot(85,64,26,1);ring(85,64,22,22,3,1);star(89,63,30,1)}
  if(j===2)for(let s of [-1,1]){
    path(30,u=>[109-53*u,64+s*(3+23*sin(u*2.8))],u=>1+6*u,.78);
    leaf(89,64+s*9,s*.64,3,17,1.8);
    line(86,64+s*23,48,64+s*36,4,.83);
  }
  if(j===3){leaf(78,64,-.18,17,61,1);line(49,70,107,58,3,1)}
  emit(960+j*16+f,-1);
 }
}
art('DiHoa',D,D,atlas,'601ef321760048c9b17a67af7ec65515');
