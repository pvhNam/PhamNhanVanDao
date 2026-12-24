// Run node Tools/SectWater.mjs after tong_mon_shore.py.
// The shore atlas shares the Blender projection, including the island bridges.
// Static stonework & lotus leaves are opaque. On the water, alpha stores the
// distance band used by the shader for shoals and glints, not transparency.
import {readFileSync} from 'node:fs';
import assert from 'node:assert/strict';
import {save,pal} from './SectPixelArt.mjs';
const {round,floor,ceil,abs,sin,cos,PI,max,min,hypot,sqrt}=Math;
const clamp=(x,a,b)=>min(max(x,a),b);
const input=JSON.parse(readFileSync('Logs/SectShore.json','utf8'));
let state=109;
function rng(){state=(Math.imul(state,1664525)+1013904223)>>>0;return state/4294967296;}
const rand=(l,r)=>l+floor(rng()*(r-l+1));
const width=1296,height=1024,shore=new Uint32Array(width*height);
// [u, v, width, height, packed x, packed y] in metres. The channels
// would be mostly empty in a full 160 x 104 m overlay.
const areas=[[18,-19,23,22,0,0],[37,-36,27,20,0,22],[25,3,8,42,27,0],
  [-34,14,9,31,35,0],[-55,-30,10,6,44,0],[40,9,10,6,44,6],[-6,41,12,5,35,32]];
function address(x,y){
  for(const [u,v,w,h,ox,oy] of areas){
    const i=x-24*u,j=-y-24*v;
    if(i>=0 && j>=0 && i<24*w && j<24*h){
      const a=i+24*ox,b=j+24*oy;
      if(a>=width||b>=height)throw Error('Packed cell outside atlas');
      return (height-1-b)*width+a;
    }
  }
  return -1;
}
const pixel=([u,v])=>[floor(24*u),-floor(24*v)];
const dot=(x,y,c)=>{const idx=address(round(x),round(y));if(idx>=0)shore[idx]=c;};
function oval(x,y,w,h,c){
  for(let j=-h;j<=h;j++){
    const dx=floor(w*sqrt(1-(j/h)**2));
    for(let i=-dx;i<=dx;i++)dot(x+i,y+j,c);
  }
}
const wet=new Set();
const key=(x,y)=>y*8192+x+4096;
function region(points){
  const coords=points.map(([x,y])=>[x*24-.5,.5-y*24]);
  const yy=coords.map(p=>p[1]);
  for(let y=ceil(min(...yy));y<=floor(max(...yy));y++){
    const cut=[];
    for(let i=0;i<coords.length;i++){
      const [a,b]=coords[i],[c,d]=coords[(i+1)%coords.length];
      if((b>y)!==(d>y))cut.push(a+(y-b)*(c-a)/(d-b));
    }
    cut.sort((a,b)=>a-b);
    for(let i=0;i<cut.length;i+=2)
      for(let x=ceil(cut[i]);x<cut[i+1];x++)wet.add(key(x,y));
  }
}
input.water.forEach(region);
// Close the gap between the original 72.5 m headwaters and both spray pools.
for(const dir of [-1,1]){
  const x=dir*29.2;
  region([[x-1.2,42.4],[x-1.2,42.76],[x-1.49,43.35],[x-1.46,44.1],
    [x+1.48,44.1],[x+1.48,43.35],[x+1.2,42.76],[x+1.2,42.4]]);
}
for(const cell of wet){
  const y=floor(cell/8192),x=cell-8192*y-4096;
  let band=128;
  for(const d of [1,-1,8192,-8192]){
    if(!wet.has(cell+d))band=64;
    if(!wet.has(cell+3*d))band=min(band,96);
  }
  assert(address(x,y)>=0);
  dot(x,y,band<<24);
}
const slate=pal('172732 253b43 364c55 4f666a 70817e 8b998a b1b9a0 ced0aa');
const leaf=pal('0e3131 114738 166142 2c803f 549d40 83b842 b5d961 e4e890');
const pink=pal('572039 8f3056 c54770 ed6984 ff9caa ffd7c6 fff6c5');
function pebble(x,y,r){
  const w=ceil(r*24)+1,style=rand(0,3),h=ceil(w*[.69,.74,.81,.71][style]);
  const tilt=rng()*.32-.16,cut=rand(0,1)?1:-1;
  const ridge=.26+.29*rng(),slope=.4*rng()-.19;
  oval(x,y+round(.36*h),w+1,round(.76*h),slate[0]);
  for(let j=-h;j<=h;j++)for(let i=-w;i<=w;i++){
    const u=i/w,v=j/h+tilt*u;
    const d=max(abs(u),abs(v),abs(u+.15*cut*v)*(.68+style*.029)+abs(v-.21*cut*u)*.72);
    if(d>1.02)continue;
    const face=v+slope*u+.16*abs(u+.34);
    let k=d>.92?1:v>.55?1:u>.55-.24*v?2:face<-ridge?6:face<.08-ridge*.5?5:u<-.55?4:3;
    if(d<.91 && face<-.51 && u<.06 && u>-.59 && v<-.62)k=7;
    if(style===1 && v>-.5 && abs(i-cut*round(w*(.18+.18*v+.15*abs(v))))<1)k-=2;
    if(style===2 && j===round(.17*h-.36*i)&&i<1&&w>7)k--;
    if(d<.78 && rng()<.07)k+=rand(-1,1);
    dot(x+i,y+j,slate[max(0,k)]);
  }
  if(w>=7 && rng()>.27){
    const at=x+cut*round(.43*w),top=y-round(h*.51),count=rand(2,6);
    for(let i=0;i<count;i++){
      const cx=at+rand(-3,3),cy=top+rand(-2,2);
      oval(cx,cy+1,2,1,leaf[1]);
      oval(cx,cy,rand(1,3),1,leaf[rand(2,4)]);
      dot(cx-1,cy-1,leaf[6]);dot(cx,cy-1,leaf[5]);
    }
  }
}
input.stones.sort((a,b)=>b[1]-a[1]).forEach(pt=>{
  assert(address(...pixel(pt))>=0);pebble(...pixel(pt),pt[2]);
});
function pad(x,y,r){
  const w=ceil(24*r),h=ceil(14*r),sgn=rand(0,1)?1:-1;
  oval(x,y+1,w+1,h+1,leaf[0]);
  for(let j=-h;j<=h;j++)for(let i=-w;i<=w;i++){
    const d=hypot(i/w,j/h);
    if(d>1||i*sgn>0 && abs(j-.28*i)<abs(i)*.24)continue;
    const k=d>.79?(j<=0?6:3):abs(j+.4*i)<.5?5:i>0?3:4;
    dot(x+i,y+j,leaf[k]);
  }
  dot(x-2,y-1,leaf[7]);
}
for(const p of input.pads)pad(...pixel(p),p[2]);
function lotus(x,y){
  oval(x,y+1,5,2,leaf[0]);
  for(const s of [-1,1]){
    for(const [a,b,r,c] of [[4,-1,2,2],[3,-2,2,3],[2,-3,1,4],[0,-4,1,5]]){
      oval(x+a*s,y+b,r,r+1,pink[c]);
      dot(x+(a+1)*s,y+b-r,pink[c+1]);
    }
    dot(x+2*s,y,pink[5]);dot(x+3*s,y-1,pink[6]);
  }
  oval(x,y,1,1,0xfffca235);dot(x,y-1,0xfffff591);
}
for(const p of input.lotus)lotus(...pixel(p));

// Crossbeams leave no gap where the old motion mask showed water between planks.
const wood=pal('231c25 40262a 673932 8b4e34 ab6741 bb804d d99e60 edbc7a');
for(const [u,v,len,depth] of input.bridges){
  const [x,y]=pixel([u,v]),w=round(12*len),h=round(6*depth),n=floor(len/.3);
  for(let i=-w;i<=w;i++){
    const cut=n*(i+w)/(2*w+1),pos=floor((cut%1)*7);
    const light=floor(cut)%3===1;
    for(let j=-h;j<=h;j++){
      let k=pos===0?1:pos===1?6:pos===6?3:light?5:4;
      if(k>=3 && rng()<.13)k-=1;
      if(j===-h || j===h)k=1;
      else if(j===1-h)k=6;
      else if(abs(j)===h-3 && pos===3)k=1;
      dot(x+i,y+j,wood[k]);
    }
    [3,2,1,0].forEach((k,j)=>dot(x+i,y+h+j+1,wood[k]));
  }
}
save('BoSuoiPixel',width,height,shore);

// Three pond varieties, sixteen poses each, head pointing east. Sample the
// markings in body space so they stay attached to the bending spine.
const frames=16,fw=48,fh=32;
const fish=new Uint32Array(fw*frames*fh*3);
const rice=pal('192934 594551 9f8382 d2b9a1 ffedca fffce1');
const vermilion=pal('2c202e 722131 b0312a e7461e ff7931 ffac4d');
const sun=pal('292134 843429 c65a20 ef951f ffc736 fff694');
const ink=pal('131f2e 162437 243040 31465a 4a5863 647579');
for(let row=0;row<3;row++)for(let pose=0;pose<frames;pose++){
  const phase=pose*2*PI/frames;
  const draw=(x,y,c)=>{
    x=round(x);y=round(y);
    assert(x>0 && x<fw-1 && y>0 && y<fh-1);
    fish[((row*fh+y)*frames+pose)*fw+x]=c;
  };
  const bones=[];
  let x=39,y=15.5;
  for(let i=0;i<=32;i++){
    const yaw=(.042+.88*(i/32)**1.73)*sin(phase-5.1*i/32);
    const dx=cos(yaw),dy=sin(yaw);
    bones.push([x,y,dy,dx]);
    x-=dx;y+=dy;
  }
  const at=(i,z,c)=>{
    const [x,y,dy,dx]=bones[i];
    draw(x+dy*z,y+dx*z,c);
  };
  const scale=row===1?sun:rice;
  // Split caudal fan, drawn from the tips inwards; the rays have a
  // different phase to the two forefins and the small pelvic fins.
  for(const side of [-1,1]){
    for(let i=32;i>=18;i--){
      const k=(i-18)/14;
      const reach=2+4.7*k+1.6*sin(k*PI)+.85*sin(phase-4+side*.5);
      const notch=max(0,(k-.69)*14);
      for(let z=notch;z<=reach;z+=.38){
        const ray=z/reach;
        const tone=(z<notch+.8&&notch>0)||z>reach-.8||i===32?0:
          ray>.7?5:ray>.49?3:i>26?4:2;
        at(i,z*side,scale[tone]);
      }
    }
    for(const [start,length,w] of [[6,9,8],[15,6,5]]){
      const f=sin(phase+side*.82-start*.16);
      for(let i=0;i<=length;i++){
        const k=i/length;
        const outer=w*(.57+.51*Math.sin(k*PI)+.12*f);
        for(let z=0;z<=outer;z+=.43){
          const tone=z>outer-.68||i===length?0:i<3?5:i<5?3:2;
          at(start+i,side*z,scale[tone]);
        }
      }
    }
  }
  for(let i=23;i>=0;i--){
    const r=1.72+3.84*max(0,sin(PI*(i/23)**.81))**.72;
    for(let z=-r;z<=r;z+=.38){
      const q=z/r;
      const cap=i<6 && abs(z+.9)<3.55;
      const spot=(i-10)**2+(z-1.52)**2<14 || (i-17)**2+(z+2)**2<11;
      const pattern=row===1?sun:cap||spot?vermilion:rice;
      const black=row===2 && ((i-6)**2+(z-2)**2<6 || (i-14)**2+(z+1)**2<10 || i>20);
      let k=abs(z)>r-.92||i===0?0:q>.64?2:q>.16?3:q>-.46?5:4;
      if(k>2 && i>6 && (i+round(z))%4===0)k--;
      at(i,z,(black?ink:pattern)[k]);
    }
  }
  for(const s of [-1,1]){
    at(4,s*3,ink[0]);at(5,s*3,ink[0]);at(4,s*2,rice[5]);
    at(7,s*4,scale[1]);
  }
  at(2,-1,rice[5]);at(3,-1,rice[5]);
  // Preserve the open fork between the fins but close pinholes caused by
  // rounding adjacent sections of the spine onto different pixel rows.
  const offset=i=>((row*fh+floor(i/fw))*frames+pose)*fw+i%fw;
  const outside=new Uint8Array(fw*fh),stack=[0];
  while(stack.length){
    const i=stack.pop();
    if(outside[i]||fish[offset(i)])continue;
    outside[i]=1;
    if(i%fw)stack.push(i-1);
    if(i%fw<fw-1)stack.push(i+1);
    if(i>=fw)stack.push(i-fw);
    if(i<fw*(fh-1))stack.push(i+fw);
  }
  for(let i=fw+1;i<fw*(fh-1);i++){
    const p=offset(i);
    if(!outside[i]&&!fish[p])fish[p]=fish[p-1];
  }
}
save('CaChepPixel',frames*fw,3*fh,fish);
