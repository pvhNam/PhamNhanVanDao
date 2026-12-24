// node Tools/SectTerrain.mjs
// 24 art pixels per metre at the camera plane. Each 512 px square wraps.
// The small meadow details also wrap, including the blossom/stone shadows.
import {writeFileSync} from 'node:fs';
import {deflateSync,crc32} from 'node:zlib';

const N=1024, stride=N*4+1, raster=Buffer.alloc(stride*N);
const {sin,cos,round,floor,hypot,abs,max,min,PI}=Math;
const clamp=(a,b=0,c=255)=>max(b,min(c,a));
const mod=(u,n)=>u-floor(u/n)*n;
const pal=s=>s.split(' ').map(h=>[0,2,4].map(i=>parseInt(h.slice(i,i+2),16)));
function hash(x,y){
  let k=Math.imul(1836311903,x)+Math.imul(1013904223,y);
  k=Math.imul(k^(k>>>16),0x7feb352d);
  k=Math.imul(k^(k>>>15),0x846ca68b);
  return ((k^(k>>>16))>>>0)/4294967296;
}
function field(x,y,n,seed){
  const a=floor(x/n), b=floor(y/n), r=x/n-a, t=y/n-b;
  const u=r*r*(3-2*r),v=t*t*(3-2*t), period=512/n;
  const at=(i,j)=>hash((a+i)%period+seed,(b+j)%period);
  return ((1-u)*at(0,0)+u*at(1,0))*(1-v)+((1-u)*at(0,1)+u*at(1,1))*v;
}
function put(x,y,c,d=0){
  const k=y*stride+1+4*x;
  for(let i=0;i<3;i++) raster[k+i]=clamp(round(c[i]+d));
  raster[k+3]=255;
}
function stone(x,y,lux) {
  const row=y>>4, sx=(x+16*(row%2))&511, col=sx>>5;
  const u=sx%32,v=y%16,f=hash(row+129,col),g=hash(col+100,row);
  let tone=round(10*(f-.5)+6*(g-.5));
  const base=lux?[188,189,182]:[150,163,169];
  const seam=lux?[142,148,146]:[100,117,127];
  if (u===0||v===0) return [seam,(u===v?-7:0)+round(tone*.45)];
  // Shallow chamfer, little chips and one polished side per stone.
  let bevel=u===1||v===1 ? 16 : u===31||v===15 ? -12 : 0;
  if((u===1||u===31)&&(v===1||v===15)&&g<.58) return [seam,7];
  if((f<.38 && u===1 && abs(v-floor(g*15))<1.6)||
     (g>.73 && v===15 && abs(u-floor(f*28+2))<1.7))bevel=-23;
  let mineral=field(x,y,8,91)*.75+field(x,y,2,72)*.25;
  tone+=round(mineral*4)*2-4;
  if(hash(x,y)<.017)tone-=7;
  if(4<u&&u<29&&v>3&&v<14) {
    if(g<.24 && abs(u-round(f*20)-7)<4 && v===floor(9+1.5*sin(u*.4+f*8)))tone-=9;
    if(lux && g>.91 && f<.6) {
      const d=abs(u-16)+abs(v-8);
      if(d===4||d===1)tone-=12;
      if(d===3)tone+=9;
    }
  }
  return [base,tone+bevel];
}
const greens=pal('284e49 315d4d 3a6a50 457853 518657 5c9259 699f59 7eae5d 97bd61 b7ce70 d3dc85');
const stones=pal('39594e 5b7665 879782 bac0a0 d5d7ac');
const petals=pal('fff8ce ffdb80 fffcef f8afac');
const local=(x,y,c)=>put(mod(x,512),512+mod(y,512),c);
const turf=new Uint8Array(512*512);
for(let y=0;y<512;y++)for(let x=0;x<512;x++){
  put(x,y,...stone(x,y,true));
  put(x+512,y+512,...stone(x,y,false));
  const f=.44*field(x,y,64,65)+.31*field(x,y,16,173)+.16*field(x,y,4,463)+.09*field(x,y,2,2);
  const g=clamp(floor(f*8+1.35),3,7);
  turf[x+y*512]=g;
  local(x,y,greens[g]);
}
let sequence=7;
const rand=()=>hash(sequence++,5631);
function grass(x,y,g,n) {
  for(let i=-3;i<=3;i++)local(x+i,y,greens[g-2]);
  for(let i=0;i<n;i++){
    const tilt=round(rand()*4)-2, h=2+floor(4*rand()),u=x+floor(rand()*8)-4;
    for(let j=0;j<h;j++){
      const xx=u+round(tilt*j*j/(h*h)),k=j===h-1?g+3:j>1?g+1:g-1;
      local(xx+1,y-j,greens[g-2]);
      local(xx,y-j,greens[k]);
    }
  }
}
function pebble(x,y,r) {
  for(let i=-r;i<=r;i++)for(let j=-r;j<=r;j++){
    if(hypot(i,j*1.7)>r+.25)continue;
    local(x+i+1,y+j+1,stones[0]);
    local(x+i,y+j,stones[j<=-1?3:i<0?2:1]);
  }
}
for(let i=0;i<3500;i++){
  const x=floor(rand()*512),y=floor(rand()*512),g=turf[x+y*512];
  local(x,y,greens[g+1]);
  local(x+1,y,greens[g+1]);
  if(rand()>.55)local(x+2,y-1,greens[g+2]);
}
for(let i=0;i<510;i++){
  const x=floor(rand()*512), y=floor(rand()*512), g=turf[x+y*512];
  if(i%13===0){pebble(x,y,3);pebble(x-4,y+2,1);continue;}
  grass(x,y,g,3+floor(rand()*4));
  if(i%12!==0)continue;
  const bloom=petals[floor(4*rand())];
  for(let n=0;n<3;n++){
    const a=x+round(rand()*12)-6,b=y-2-round(rand()*6);
    local(a,b+1,greens[1]);local(a-1,b,bloom);local(a+1,b,bloom);
    local(a,b-1,bloom);local(a,b,[238,176,58]);
  }
}

// A stone Taiji medallion in screen projection. The ring is set flush into
// the stone. The outer practice ground uses this same inlay at a smaller size.
function medallion(x,y) {
  const r=hypot(x,y), a=Math.atan2(y,x), q=mod(a+PI/8,PI/4)-PI/8;
  const t=r*cos(q),s=abs(r*sin(q));
  const dark=[41,62,75],cream=[234,229,205],gold=[211,170,90],jade=[67,113,114];
  const light=round(8*cos(a*3)+4*sin(x*.09+y*.12));
  if(r<171) {
    const d=hypot(x,abs(y)-85.5);
    const black=d<17?y<0:d<85.5?y>0:x>0;
    return [black?dark:cream,round(light*.4)];
  }
  if(r<175||abs(r-184)<2||abs(r-233)<2.2||abs(r-246)<2)return [gold,light];
  if(r<189||r>237)return [jade,r<178||r>249?-25:light];
  const sector=mod(round(a*4/PI),8);
  if(t>=193&&t<224&&s<34) {
    const k=floor((t-193)/11), code=[7,3,5,1,0,4,2,6][sector];
    if(mod(t-193,11)<7&&(((code>>k)&1)||s>5))return [dark,light];
  }
  if(abs(t-195)+abs(s-58)<9)return [gold,light];
  return [[180,185,179],floor((a+PI)*20/PI)%2*3+light*.4];
}
for(let j=0;j<256;j++)for(let i=0;i<512;i++){
  put(512+i,j,...medallion(i-255.5,2*j-255));
  const speck=hash(i,j), f=field(i,j,16,419);
  put(512+i,j+256,[190,157,111],floor(f*6)*3-9+(speck<.022?-19:speck>.98?15:0));
}

function number(n) {const word=Buffer.alloc(4);word.writeUInt32BE(n);return word;}
function chunk(name,data) {
  const bytes=Buffer.concat([Buffer.from(name),data]);
  return Buffer.concat([number(data.length),bytes,number(crc32(bytes))]);
}
const png=Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
  chunk('IHDR',Buffer.concat([number(N),number(N),Buffer.from([8,6,0,0,0])])),
  chunk('IDAT',deflateSync(raster,{level:9})),chunk('IEND',Buffer.alloc(0))]);
writeFileSync('Assets/SkillTrial/Resources/SkillTrial/PixelFX/SectTerrain.png',png);
console.log('SectTerrain',N,N,png.length);
