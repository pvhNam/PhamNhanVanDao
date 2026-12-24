// node Tools/SectNature.mjs from the Unity project root after tong_mon_nature.py.
// Original 24 px/m pixel tiles for the Blender/Unity orthographic projection.
import {readFileSync,writeFileSync} from 'node:fs';
import {art,pal,save} from './SectPixelArt.mjs';
const {floor,round,ceil,sin,cos,PI,abs,min,max,hypot,sqrt}=Math;
const clamp=(x,a,b)=>min(b,max(a,x));
let state=1;
function rng(){state=(Math.imul(state,1664525)+1013904223)>>>0;return state/4294967296;}
const rand=(lo,hi)=>lo+floor(rng()*(hi-lo+1));
const bark=pal('171922 30202a 472d30 684136 895637 b77d4a dbab64');
const green=pal('10242b 123431 17473b 1b5d42 27804a 4a9d47 73b64e a5cf57 d2e781');
const cherry=pal('381f38 592b48 87365a b54d69 d96780 ee8496 ffa6af ffd0c4 fff0d4');
const maple=pal('341e30 592031 852b31 ad392e d3492b f26628 ff923a ffc04c ffe67e');
const pine=pal('0d212a 0d343a 104342 12584c 1c7054 348d59 60aa58 91c45a c2dd76');
const willow=pal('132b30 193f3b 1b5745 217150 378c49 58a945 8fc650 b9db68 e6ee8c');
const slate=pal('172931 283d46 3e5158 54676b 6b7d7a 83918a a9b3a0 ced1b4 ece2bb');
const tile=new Uint32Array(128*128), atlas=new Uint32Array(1024*1024);
function dot(x,y,c){
  x=round(x);y=round(y);
  if(x>0&&x<127&&y>0&&y<127)tile[128*y+x]=c;
}
function oval(x,y,rx,ry,c){
  for(let v=ceil(y-ry);v<=floor(y+ry);v++){
    const u=rx*sqrt(max(0,1-((v-y)/ry)**2));
    for(let i=ceil(x-u);i<=x+u;i++)dot(i,v,c);
  }
}
function line(x,y,u,v,c){
  const n=max(abs(round(x-u)),abs(round(y-v)),1);
  for(let i=0;i<=n;i++)dot(x+(u-x)*i/n,y+(v-y)*i/n,c);
}
// A stroke composed of nested wedges. The highlight stays on the left side
// even where a limb crosses the trunk and changes direction.
function wood(points,size=1){
  for(const [offset,shrink,tone] of [[0,0,0],[0,1,2],[-.21,1.6,3],[-.36,2.35,4],[-.57,3.15,5]]){
    for(let j=1;j<points.length;j++){
      const [x,y,w]=points[j-1],[a,b,s]=points[j];
      const n=ceil(hypot(a-x,b-y)*1.4);
      for(let i=0;i<=n;i++){
        const t=i/n,r=(w+(s-w)*t)*size;
        if(r<shrink)continue;
        const h=r-shrink;
        oval(x+(a-x)*t+offset*r,y+(b-y)*t,h*(1+offset),max(.6,h*.94),bark[tone]);
      }
    }
  }
}
function roots(size=1){
  // Low grass and a few mossy stones hold the roots on banks and paving.
  oval(64,118,21,5,green[0]);
  oval(64,117,20,4,green[2]);
  for(let j=0;j<22;j++){
    const x=rand(43,85),y=rand(116,119);
    oval(x,y,rand(2,4),rand(1,3),green[rand(2,5)]);
  }
  for(const x of [44,49,78,84]){
    const y=rand(118,120),r=rand(2,5);
    oval(x,y,r,3,slate[0]);oval(x,y-1,r-1,2,slate[3]);
    line(x-r+1,y-2,x,y-3,slate[6]);dot(x+1,y-3,green[6]);
  }
  for(const dir of [-1,1]){
    wood([[64,109,5],[64+dir*6,116,3],[64+dir*12,119,1.5],[64+dir*18,118,.6]],size);
    wood([[64,115,4],[64+dir*3,120,2],[64+dir*8,123,.7]],size);
  }
  for(let j=0;j<14;j++){
    const x=rand(48,79),y=rand(117,121),h=rand(1,5);
    line(x,y,x+rand(-2,2),y-h,green[rand(2,5)]);
    dot(x,y-h,green[6]);
  }
}
// Branch sprays have their own jagged silhouette, separate facets of shade,
// and small clusters of leaves in the light.
function foliage(x,y,rx,ry,p,light,needles=false){
  const cloud=[[0,0,rx*.79,ry*.87]];
  for(let i=0;i<12;i++){
    const a=(i+rng()*.5)*PI/6;
    cloud.push([cos(a)*rx*(.54+.26*rng()),sin(a)*ry*(.5+.28*rng()),
      rx*(.17+.2*rng()),ry*(.27+.19*rng())]);
  }
  for(let k=0;k<4;k++){
    for(const [a,b,w,h] of cloud){
      const left=k===3?-.105:k===2?-.06:0;
      const shade=clamp((k===0?0:k===1?1:k===2?3:5)+light+(k>1&&b>ry*.25?-1:0),k?1:0,k?7:1);
      oval(x+a+rx*left,y+b-ry*k*.095,w*[1.13,1,.94,.73][k],max(.9,h*[1.21,1,.94,.70][k]),p[shade]);
    }
  }
  for(let i=0;i<rx*ry*.53;i++){
    const u=rng()*2-1,v=rng()*2-1;
    if(u*u+v*v>1.02)continue;
    const xx=round(x+u*rx), yy=round(y+v*ry);
    const tint=clamp(round(4.6+light-v*1.95-u*.72)+rand(-1,1),1,7);
    const n=rand(1,needles?4:3);
    for(let j=0;j<n;j++){
      dot(xx+j,yy+1,p[max(1,tint-2)]);
      dot(xx+j,yy,p[tint]);
    }
    dot(xx+1,yy-1,p[min(8,tint+1)]);
    if(needles){
      line(xx+1,yy,xx+rand(-3,2),yy-rand(1,3),p[tint]);
    }else if(p===cherry&&rng()<.17&&light>=0){
      for(const d of [-1,1]){dot(xx+d,yy,p[8]);dot(xx,yy+d,p[7]);}
      dot(xx,yy,0xffffd479);
    }
  }
}
function canopy(p,variant){
  const bend=rand(-5,6), wind=rand(-6,6),fall=p===willow;
  const clumps=[
    [51,57,27,20,-2],[80,60,24,20,-2],[34,71,19,15,-1],[92,74,19,14,-1],
    [62,29,25,18,0],[29,46,20,16,0],[96,47,22,15,0],[49,52,20,15,1],
    [72,44,19,16,0],[21,61,14,10,0],[105,63,14,10,0],[74,65,18,13,0],
    [42,34,18,12,1],[73,23,18,14,1],[54,21,15,11,1]];
  for(const [i,q] of clumps.entries()){
    q[0]+=round(wind*(60-q[1])/44)+rand(-4,4);q[1]+=rand(-4,4)+(variant%3-1)*Math.sign(q[0]-62)*4;
    if(i<4)foliage(...q.slice(0,4),p,q[4]);
  }
  wood([[64,115,7],[61+bend,101,6],[66+bend,87,5],[65-bend,73,4],[62+wind,54,3],[64+wind,32,.6]]);
  for(let i=0;i<8;i++){
    const dir=i%2?1:-1;
    const base=91-floor(i/2)*7+rand(-2,2), xx=64+dir*rand(10,19);
    wood([[64+bend,base,3.4],[xx,base-9,2.55],[xx+dir*14,base-12,1.85],[xx+dir*rand(16,24),base-24,.9]]);
    wood([[xx,base-9,2.1],[xx+dir*3,base-19,1.3],[xx-dir*6,base-27,.6]]);
  }
  for(let j=0;j<6;j++){
    const xx=61+bend+rand(-3,3), yy=rand(98,106);
    line(xx,yy,xx+rand(-3,1),yy+rand(3,7),bark[rand(1,4)]);
  }
  roots();
  if(fall)for(let n=0;n<90;n++){
    const x=rand(11,116), y=rand(39,59), height=rand(25,58)-max(0,17-abs(x-64));
    for(let j=0;j<height;j++){
      const u=x+sin(j*.18+n)*1.25+sin(j*.09+n)*1.75,v=y+j;
      const c=clamp(floor(4+1.65*sin(n*.8)-j/height),1,6);
      dot(u,v,p[c-1]);if(j%3){dot(u+1,v,p[c+1]);dot(u-1,v+1,p[c]);}
    }
  }
  for(const [x,y,w,h,l] of clumps.slice(4))foliage(x,y,w,h,p,l);
  if(p===cherry||p===maple)for(let i=0;i<30;i++){
    const xx=rand(33,93),yy=rand(117,123);
    dot(xx,yy,p[2]);dot(xx+1,yy-1,p[rand(5,7)]);
  }
}
function oldPine(variant){
  const left=rand(42,60),right=rand(64,74),tip=rand(44,82);
  const spine=[[64,114,7],[right,99,6.6],[right-3,91,6],[left,80,5.5],[left+3,68,5],[right+1,55,4],[right-1,46,3.8],[tip-7,37,2.5],[tip,19,1]];
  if(variant%3===1)for(let j=2;j<=6;j++)spine[j][0]=round(62+sin(j*.8+2)*8);
  if(variant%3===2)for(let j=3;j<=6;j++)spine[j][0]=round(54+cos(j*1.5)*6);
  const eased=[spine[0]];
  for(let i=1;i<spine.length;i++)
    for(const t of [.25,.75])eased.push(spine[i].map((v,k)=>v*t+spine[i-1][k]*(1-t)));
  eased.push(spine.at(-1));
  wood(eased);
  const pads=[[27,77,20,8,3],[96,68,24,9,2],[25,52,19,8,4],[93,39,21,8,6],[49,31,17,7,7],[tip,16,18,8,8]];
  for(let [x,y,w,h,s] of pads){
    x+=rand(-4,4);y+=rand(-4,4);
    const [bx,by]=spine[s],dx=Math.sign(x-bx);
    wood([[bx,by,3.4],[bx+(x-bx)*.46,by-3,2.5],[x-dx*6,y+9,2],[x,y,1]]);
    wood([[x-dx*6,y+9,1.65],[x+dx*7,y+9,1.2],[x+dx*13,y+3,.7]]);
    for(let t=-1;t<=1;t++)foliage(x+t*w*.57,y-3+abs(t)*3+rand(-2,2),w*.58,h,pine,t===0?1:0,true);
  }
  for(let i=0;i<12;i++){const [x,y]=spine[rand(1,6)];line(x-3,y,x+1,y+3,bark[rand(1,4)]);}
  roots();
}

function bamboo(){
  oval(64,118,45,6,slate[0]);
  oval(64,116,43,6,green[2]);
  for(let i=0;i<11;i++){
    const x=rand(35,91), end=x+rand(-14,14), y=rand(8,39), c=rand(1,3);
    for(let j=0;j<118-y;j++){
      const xx=x+(end-x)*j/(118-y),yy=119-j;
      for(let k=0;k<5;k++)dot(xx+k,yy,willow[k===0||k===4?0:c+4-k]);
      if((j+5*i)%14===1)line(xx-1,yy,xx+5,yy,willow[6]);
      if((j+5*i)%14===0 && j>17){
        const dir=rng()<.5?-1:1;
        line(xx,yy,xx+dir*13,yy-9,green[2]);
        for(let n=0;n<10;n++){
          const a=xx+dir*(n+8),b=yy-n-4,u=a+dir*rand(5,16),v=b+rand(-9,10);
          line(a,b,u,v,pine[c]);line(a,b-1,u-dir,v-1,willow[c+2]);line(a,b-2,(u+a)/2,(v+b)/2-2,willow[c+3]);
          line(a,b+1,(u+a)/2,(v+b)/2+1,pine[c]);
        }
      }
    }
  }
  for(let x=24;x<104;x+=9)boulder(x,118,rand(4,8));
  for(let j=0;j<55;j++){
    const x=rand(25,102), y=rand(116,121);
    line(x,y,x+rand(-3,3),y-rand(2,7),green[rand(3,7)]);
  }
}
function bush(p){
  for(const [x,y,r] of [[64,95,19],[51,106,17],[78,105,16],[58,109,14],[70,98,11]])
    foliage(x+rand(-3,3),y+rand(-2,2),r,r*.75,p,rand(-1,1));
  for(let i=0;i<25;i++){
    const x=rand(29,97),y=rand(115,120);
    line(x,y,x+rand(-3,3),y-rand(2,7),green[rand(2,7)]);
  }
}
function boulder(x,y,r){
  const k=rand(3,6);
  for(let i=-r;i<=r;i++)for(let j=-r;j<=r;j++){
    const u=i/r,v=j/r;
    const t=max(abs(u+.1*v),abs(v)*1.36,abs(u)*.76+abs(v)*.82,u*.31-v*1.2);
    if(t>1)continue;
    let c=t>.92?0:v>.44?1:u>.48-v*.46?2:u<-.45?4:v<-.32-u*.16?6:v<-.23?5:3;
    if(t>.92&&v<-.45)c=2;
    if((abs(u+.24-v*.16)<.035&&v>-.09)||(abs(v+.19+u*.34)<.028&&u<-.25))c-=1;
    dot(x+i,y+j,slate[max(c,0)]);
  }
  for(let j=0;j<k;j++){
    const xx=x+rand(-floor(.68*r),0),yy=y-floor(r*.55)+rand(0,3);
    oval(xx,yy,rand(2,6),2,green[rand(3,6)]);dot(xx-2,yy-1,green[8]);
  }
}
for(let r=0;r<8;r++)for(let k=0;k<8;k++){
  state=739+39103*r+701*k;tile.fill(0);
  if(r===3)oldPine(k);
  else if(r===5)bamboo();
  else if(r===6)bush(k<4?green:cherry);
  else if(r===7){
    boulder(rand(56,69),99,rand(19,24));
    boulder(rand(46,56),112,rand(9,14));boulder(rand(78,85),114,rand(6,10));
  }else {
    if(r===4){
      oval(64,119,39,6,slate[1]);
      oval(64,117,36,6,green[3]);
      for(let x=31;x<103;x+=9)boulder(x,116,rand(5,9));
    }
    canopy([green,cherry,maple,null,willow][r],k);
  }
  for(let j=0;j<128;j++)atlas.set(tile.subarray(j*128,j*128+128),(128*r+j)*1024+128*k);
}
save('CayRungPixel',1024,1024,atlas);

// Cell index, root coordinates and projected square size. Keep the Blender
// ID even in the view border, where only the tips of the crown are visible.
const origins=JSON.parse(readFileSync('Logs/SectNature.json','utf8'));
const kinds=['green','cherry','maple','pine','willow','bamboogrove','shrub','rock','blossom'];
const data=Buffer.alloc(origins.length*20);
let next=115;
for(const [i,[id,kind,x,y,z,s]] of origins.entries()){
  if(id>32&&id!==next++)throw Error('Unexpected occlusion ID '+id);
  const r=kinds.indexOf(kind);
  if(r<0)throw Error('Unknown plant '+kind);
  const size=[2.58,2.64,2.63,2.46,2.69,3.48,2.00,2.28,2.00][r]*s;
  const index=r===8?52+id%4:r===6?48+id%4:r*8+(id*5+floor(id/8))%8;
  const at=i*20;
  data.writeUInt16LE(id,at);data.writeUInt8(index,at+2);
  data.writeUInt8((id*7%11)<5?1:0,at+3);
  [x,y,z,size].forEach((v,k)=>data.writeFloatLE(v,at+4+k*4));
}
writeFileSync(art+'ThamThucVat.bytes',data);
console.log('Scenery',origins.length);

// Weathered limestone ledges. The rock face wraps every 1024 columns, even
// across a joint. The shader measures v from the lip of each escarpment.
const W=1024,H=128,face=new Uint32Array(W*H);
const mod=x=>(x%W+W)%W;
const cliffDot=(x,y,c)=>{if(y>=0&&y<H)face[round(y)*W+mod(round(x))]=c;};
function inkStroke(x,y,u,v,c) {
  const steps=max(abs(u-x),abs(v-y),1);
  for(let k=0;k<=steps;k++)cliffDot(x+(u-x)*k/steps,y+(v-y)*k/steps,c);
}
function wave(period,offset,scale=1) {
  const values=Array.from({length:W/period},()=>rng()*2-1);
  return x=>{
    const u=mod(x+offset)/period,i=floor(u);
    return scale*(values[i]+(u-i)*(values[(i+1)%values.length]-values[i]));
  };
}
state=2585;
const rowBend=wave(64,31,8),rowFine=wave(8,9,1.8),chip=wave(4,2,.74);
const cliffPal=[
  pal('182a38 293c49 364b55 475f66 597278 748889 909d96 aeb5a4 d1ceb4'),
  pal('1d2c3a 2b3b47 404f59 52636a 657578 7c8988 96a09a b7b9ab d0cdb2'),
  pal('1c2b35 2a3b44 3c5157 4c666b 627a78 7a9086 90a092 acbaa1 d0ccac')];
const moss=pal('112b30 1a4037 20543b 346d3e 518740 72a245 97b953 bed067 e2de89');
const outline=wave(32,12,4.5),lip=wave(8,33,3),jag=wave(2,2,2.4);
function edge(x){return round(8+outline(x)+lip(x)+jag(x));}
const seams=[];
for(let i=0;i<6;i++){
  const coarse=wave(64,17,7),fine=wave(16,7,2.7);
  seams.push(x=>round(i*25+rowBend(x)+rowFine(x)+chip(x)+coarse(x)+fine(x)));
}
for(let j=-1;j<6;j++){
  // Overlapping courses interrupted by dipping fractures.
  const lines=Array.from({length:18},(_,k)=>k*W/18+rand(-16,16));
  const rocks=lines.map(()=>({s:rand(-10,12),p:cliffPal[rand(0,2)],k:rand(-1,1),d:rand(-4,4)}));
  for(let x=0;x<W;x++){
    const top=j<0?-26:seams[j](x),base=j===5?139:seams[j+1](x);
    for(let y=max(0,top);y<min(base,H);y++){
      const v=(y-top)/max(1,base-top);
      const q=x+round(4*sin(y*.16+j)+1.5*sin(y*.44)+3*v);
      let index=lines.findLastIndex(t=>t<=q);
      const k=(index+18)%18;
      const a=lines[k]-(index<0?W:0),b=lines[(k+1)%18]+(index===17?W:0);
      const l=q-a,r=b-q,u=(q-a)/(b-a);
      const {p,s,k:t,d}=rocks[k];
      let tint=4+t;
      if(u+v*.36>.81)tint--;
      if(u*.45+v>.98)tint--;
      if(u+v*.41<.29)tint++;
      if(r<6+4*sin(.18*y+d)||l<2)tint--;
      if(l<.86||r<.7||y===top)tint=1;
      else if(y<top+3+max(0,2*sin(.23*x+d))&&l>2&&r>4)tint=6+t;
      else if(y<top+5+max(0,s*(u-.4))&&l>5&&r>9)tint=5+t;
      else if(y===base-1||v>.92&&u>.31)tint=2;
      else if(y-top<9 && l<3 && l>1)tint=5;
      else if(y>top+10&&u>.18&&u<.48&&abs(v-.35*u-.43)<.061)tint--;
      if(y>103&&tint>1)tint--;
      cliffDot(x,y,p[clamp(tint,0,7)]);
    }
  }
}
for(let i=0;i<230;i++){
  let x=rand(0,W-1),y=rand(9,126);
  const n=rand(3,14),color=face[y*W+x];
  if((color&255)<75)continue;
  for(let j=0;j<n;j++){
    if(rng()<.32)y+=rand(-1,1);
    cliffDot(x+j,y,slate[3]);if(j<4)cliffDot(x+j,y+1,slate[5]);
  }
}
function ledge(x,y,w,d){
  for(let j=-w;j<=w;j++){
    const t=1-(j/w)**2,h=round(t*d)+rand(-1,1),u=x+j,v=round(y-t*3);
    if(h<0)continue;
    cliffDot(u,v+h+1,moss[1]);
    for(let k=0;k<=h;k++)cliffDot(u,v+k,moss[clamp(round(5-3*k/(1+h))+rand(-1,1),1,7)]);
    if(rng()<.3)cliffDot(u,v-1,moss[6]);
  }
}
for(let i=0;i<35;i++){
  const x=rand(0,W-1),j=rand(1,4);
  ledge(x,seams[j](x)-1,rand(5,24),rand(2,7));
}
for(let x=0;x<W;x++){
  const bottom=edge(x);
  for(let y=0;y<bottom+3;y++){
    const i=clamp(round(4.8-y*.28+sin(x*.21)+rand(-1,1)),1,6);
    cliffDot(x,y,moss[y>bottom?1:i]);
  }
  if(rng()<.39)inkStroke(x,0,x+rand(-3,3),rand(1,6),moss[rand(4,7)]);
}
for(let i=0;i<24;i++){
  const root=rand(0,W-1),length=rand(10,42);
  for(let n=0;n<rand(2,5);n++){
    const seed=rand(0,12),xx=root+rand(-8,8), height=rand(8,length);
    for(let j=0;j<height;j++){
      const u=round(xx+sin(j*.19+seed)*1.6),y=6+j,dir=j%6>2?1:-1;
      cliffDot(u+1,y,moss[0]);cliffDot(u,y,moss[3]);
      if(j%3===0){
        const c=rand(3,6);
        for(let k=1;k<=3;k++){
          cliffDot(u+dir*k,y+k+1,moss[1]);cliffDot(u+dir*k,y+k,moss[c]);
          cliffDot(u+dir*k,y+k-1,moss[c+1]);
        }
      }
    }
  }
  ledge(root,4,rand(6,15),rand(3,7));
}
for(let i=0;i<39;i++)ledge(rand(0,1023),rand(117,126),rand(7,19),rand(3,7));
save('VachNuiPixel',W,H,face);
