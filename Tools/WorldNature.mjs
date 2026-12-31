// node Tools/WorldNature.mjs <thư mục ra>
// Cây, bụi, đá, cỏ hoa pixel của thế giới mở, cho Tools/Blender/pixel_canh.py dán vào ô nền.
// Nét vẽ theo Tools/SectNature.mjs (cây tông môn), nhưng vẽ thẳng ở cỡ cần dùng, 24 điểm mỗi mét: cây to thì nhiều chùm lá
// hơn, điểm vẽ không bị kéo giãn. Mỗi loại, mỗi cỡ một dải ngang các dáng; chỗ gốc cây và số dáng ghi ở cay.json.
import {writeFileSync,mkdirSync} from 'node:fs';
import {join} from 'node:path';
import {deflateSync,crc32} from 'node:zlib';
const {floor,round,ceil,sin,cos,PI,abs,min,max,hypot,sqrt}=Math;
const clamp=(x,a,b)=>min(b,max(a,x));
const pal=s=>s.split(' ').map(t=>0xff000000|parseInt(t,16));
let state=1;
const rng=()=>{state=(Math.imul(state,1664525)+1013904223)>>>0;return state/4294967296;};
const rand=(lo,hi)=>lo+floor(rng()*(hi-lo+1));
const ngang=a=>a[floor(rng()*a.length)];

const P={
  bark:pal('171922 30202a 472d30 684136 895637 b77d4a dbab64'),
  darkbark:pal('14151f 231d2b 35292f 4d3a37 6a4f43 8d6c55 b39272'),
  green:pal('10242b 123431 17473b 1b5d42 27804a 4a9d47 73b64e a5cf57 d2e781'),
  forest:pal('0b1e29 0d2a35 103c3d 155146 1d6a4d 318454 57a25d 88c066 bfdb80'),
  forest_b:pal('10272b 153932 1a5038 24693d 3a8643 5da54a 8bc152 b9d866 e2eb90'),
  forest_c:pal('0e232c 113236 154740 1a5e47 25794c 429650 6fb157 a0cb5e d0e383'),
  cherry:pal('381f38 592b48 87365a b54d69 d96780 ee8496 ffa6af ffd0c4 fff0d4'),
  maple:pal('341e30 592031 852b31 ad392e d3492b f26628 ff923a ffc04c ffe67e'),
  pine:pal('0d212a 0d343a 104342 12584c 1c7054 348d59 60aa58 91c45a c2dd76'),
  yeu:pal('1f1230 35183f 512353 72306a 954484 b55d9c d17fb0 e8a8c8 f9d3e0'),
  dry:pal('2c2230 47322f 684532 895d38 a97a43 c79a56 dfbb74 efd79a f9edc6'),
  snow:pal('5d7196 7d94ba 93abca a9bfd7 bcd0e2 d6e6f0 eef6f9 ffffff ffffff'),
  slate:pal('172931 283d46 3e5158 54676b 6b7d7a 83918a a9b3a0 ced1b4 ece2bb'),
  red:pal('33181f 542524 7a3428 9c472e b95f38 d17c4a e39c65 f1bd8a fbdcb4'),
  basalt:pal('0f0f18 1a1a25 272632 363440 474450 5b5662 756e77 958c90 b8aeac'),
  cap_red:pal('3a1426 6e1d2c a62d30 d6473a f3744d ffb27a fff0d0'),
  cap_blue:pal('0f2b45 15507a 1f86b4 35bfe0 7be9f4 c8fdff ffffff'),
  cap_tan:pal('3b2230 6b3c36 9b5f42 c78a54 e6b878 f7dda6 fff6d8'),
  stem:pal('5b4a55 9a8a80 d3c6a6 f4ecd0'),
};
let N=128,cv=new Uint32Array(N*N),S=1;
function dot(x,y,c){x=round(x);y=round(y);if(x>0&&x<N-1&&y>0&&y<N-1)cv[N*y+x]=c;}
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
// toạ độ khung 128, nhân S ra điểm vẽ
function wood(points,p=P.bark){
  for(const [offset,shrink,tone] of [[0,0,0],[0,1,2],[-.21,1.6,3],[-.36,2.35,4],[-.57,3.15,5]])
    for(let j=1;j<points.length;j++){
      const [x,y,w]=points[j-1].map(v=>v*S),[a,b,s]=points[j].map(v=>v*S);
      const n=ceil(hypot(a-x,b-y)*1.4)+1;
      for(let i=0;i<=n;i++){
        const t=i/n,r=w+(s-w)*t;
        if(r<shrink)continue;
        const h=r-shrink;
        oval(x+(a-x)*t+offset*r,y+(b-y)*t,h*(1+offset),max(.6,h*.94),p[tone]);
      }
    }
}
function furrow(x,y,n,p){for(let j=0;j<n;j++){const u=(x+rand(-3,3))*S,v=(y+rng()*9)*S;line(u,v,u+rand(-2,1),v+rand(3,6),p[rand(1,4)]);}}
function stone(x,y,r,p=P.slate,moss=P.green){
  for(let i=-r;i<=r;i++)for(let j=-r;j<=r;j++){
    const u=i/r,v=j/r;
    const t=max(abs(u+.1*v),abs(v)*1.36,abs(u)*.76+abs(v)*.82,u*.31-v*1.2);
    if(t>1)continue;
    let c=t>.92?0:v>.44?1:u>.48-v*.46?2:u<-.45?4:v<-.32-u*.16?6:v<-.23?5:3;
    if(t>.92&&v<-.45)c=2;
    if(r>5&&((abs(u+.24-v*.16)<.035&&v>-.09)||(abs(v+.19+u*.34)<.028&&u<-.25)))c-=1;
    dot(x+i,y+j,p[max(c,0)]);
  }
  if(moss&&r>4)for(let j=0;j<rand(1,2+floor(r/6));j++){
    const xx=x+rand(-floor(.68*r),0),yy=y-floor(r*.55)+rand(0,2);
    oval(xx,yy,rand(1,2+floor(r/6)),1.4,moss[rand(3,6)]);dot(xx-1,yy-1,moss[7]);
  }
}
function blades(x,y,w,n,p,h0=2,h1=7){
  for(let j=0;j<n;j++){const u=x+rand(-w,w),v=y+rand(-2,2),h=rand(h0,h1);line(u,v,u+rand(-2,2),v-h,p[rand(2,5)]);dot(u,v-h,p[6]);}
}
function roots(p,g=P.green){
  const x=64*S,y=118*S;
  oval(x,y,21*S,5*S,g[0]);oval(x,y-1,20*S,4*S,g[2]);
  for(let j=0;j<22*S;j++)oval(x+rand(-21*S|0,21*S|0),y+rand(-2,1),rand(2,4),rand(1,3),g[rand(2,5)]);
  for(const d of [-20,-15,14,20])if(rng()<.75)stone(x+d*S,y+rand(0,2),rand(2,4));
  for(const d of [-1,1]){
    wood([[64,109,5],[64+d*6,116,3],[64+d*12,119,1.5],[64+d*18,118,.6]],p);
    wood([[64,115,4],[64+d*3,120,2],[64+d*8,123,.7]],p);
  }
  blades(x,y+1,16*S|0,14*S|0,g,1,5);
}
// một chùm lá, đơn vị điểm vẽ
function spray(x,y,rx,ry,p,light,needles=false){
  const cloud=[[0,0,rx*.79,ry*.87]];
  for(let i=0;i<12;i++){
    const a=(i+rng()*.5)*PI/6;
    cloud.push([cos(a)*rx*(.54+.26*rng()),sin(a)*ry*(.5+.28*rng()),rx*(.17+.2*rng()),ry*(.27+.19*rng())]);
  }
  for(let k=0;k<4;k++)for(const [a,b,w,h] of cloud){
    const left=k===3?-.105:k===2?-.06:0;
    const shade=clamp((k===0?0:k===1?1:k===2?3:5)+light+(k>1&&b>ry*.25?-1:0),k?1:0,k?7:1);
    oval(x+a+rx*left,y+b-ry*k*.095,w*[1.13,1,.94,.73][k],max(.9,h*[1.21,1,.94,.70][k]),p[shade]);
  }
  for(let i=0;i<rx*ry*.53;i++){
    const u=rng()*2-1,v=rng()*2-1;
    if(u*u+v*v>1.02)continue;
    const xx=round(x+u*rx),yy=round(y+v*ry);
    const tint=clamp(round(4.6+light-v*1.95-u*.72)+rand(-1,1),1,7),n=rand(1,needles?4:3);
    for(let j=0;j<n;j++){dot(xx+j,yy+1,p[max(1,tint-2)]);dot(xx+j,yy,p[tint]);}
    dot(xx+1,yy-1,p[min(8,tint+1)]);
    if(needles)line(xx+1,yy,xx+rand(-3,2),yy-rand(1,3),p[tint]);
    else if((p===P.cherry||p===P.yeu)&&rng()<(p===P.yeu?.05:.17)&&light>=0){
      for(const d of [-1,1]){dot(xx+d,yy,p[8]);dot(xx,yy+d,p[7]);}
      if(p===P.cherry)dot(xx,yy,0xffffd479);
    }
  }
}
// chùm lớn: chia thành nhiều chùm con để cây to vẫn ra khối lá rõ
function foliage(x,y,rx,ry,p,light,needles=false){
  x*=S;y*=S;rx*=S;ry*=S;
  if(rx<27||needles){spray(x,y,rx,ry,p,light,needles);return;}
  spray(x,y,rx*.92,ry*.92,p,light-1);
  const n=round(5+rx/7),r=clamp(rx*.42,13,21),sub=[];
  for(let i=0;i<n;i++){
    const a=i*2.39996+rng()*.6,d=sqrt((i+.5)/n)*.78;
    sub.push([x+cos(a)*rx*d,y+sin(a)*ry*d]);
  }
  sub.sort((a,b)=>b[1]-a[1]);
  for(const [u,v] of sub)spray(u,v,r*(.85+.3*rng()),r*.78*(.85+.3*rng()),p,clamp(light+((v-y)/ry>.35?-1:(v-y)/ry<-.3&&(u-x)/rx<.4?1:0),-2,2));
}
function canopy(p,variant,bark=P.bark){
  const bend=rand(-5,6),wind=rand(-6,6);
  const clumps=[[51,57,27,20,-2],[80,60,24,20,-2],[34,71,19,15,-1],[92,74,19,14,-1],[62,29,25,18,0],[29,46,20,16,0],[96,47,22,15,0],
    [49,52,20,15,1],[72,44,19,16,0],[21,61,14,10,0],[105,63,14,10,0],[74,65,18,13,0],[42,34,18,12,1],[73,23,18,14,1],[54,21,15,11,1]];
  for(const [i,q] of clumps.entries()){
    q[0]+=round(wind*(60-q[1])/44)+rand(-4,4);q[1]+=rand(-4,4)+(variant%3-1)*Math.sign(q[0]-62)*4;
    if(i<4)foliage(...q.slice(0,4),p,q[4]);
  }
  wood([[64,115,7],[61+bend,101,6],[66+bend,87,5],[65-bend,73,4],[62+wind,54,3],[64+wind,32,.6]],bark);
  for(let i=0;i<8;i++){
    const d=i%2?1:-1,base=91-floor(i/2)*7+rand(-2,2),xx=64+d*rand(10,19);
    wood([[64+bend,base,3.4],[xx,base-9,2.55],[xx+d*14,base-12,1.85],[xx+d*rand(16,24),base-24,.9]],bark);
    wood([[xx,base-9,2.1],[xx+d*3,base-19,1.3],[xx-d*6,base-27,.6]],bark);
  }
  furrow(61+bend,98,round(6*S*S),bark);
  roots(bark);
  for(const [x,y,w,h,l] of clumps.slice(4))foliage(x,y,w,h,p,l);
  if(p===P.cherry||p===P.maple||p===P.yeu)for(let i=0;i<30*S;i++){
    const xx=rand(33*S|0,93*S|0),yy=rand(117*S|0,123*S|0);dot(xx,yy,p[2]);dot(xx+1,yy-1,p[rand(5,7)]);
  }
}
function oldPine(variant){
  const left=rand(42,60),right=rand(64,74),tip=rand(44,82);
  const spine=[[64,114,7],[right,99,6.6],[right-3,91,6],[left,80,5.5],[left+3,68,5],[right+1,55,4],[right-1,46,3.8],[tip-7,37,2.5],[tip,19,1]];
  if(variant%3===1)for(let j=2;j<=6;j++)spine[j][0]=round(62+sin(j*.8+2)*8);
  if(variant%3===2)for(let j=3;j<=6;j++)spine[j][0]=round(54+cos(j*1.5)*6);
  const eased=[spine[0]];
  for(let i=1;i<spine.length;i++)for(const t of [.25,.75])eased.push(spine[i].map((v,k)=>v*t+spine[i-1][k]*(1-t)));
  eased.push(spine.at(-1));
  wood(eased);
  const pads=[[27,77,20,8,3],[96,68,24,9,2],[25,52,19,8,4],[93,39,21,8,6],[49,31,17,7,7],[tip,16,18,8,8]];
  for(let [x,y,w,h,s] of pads){
    x+=rand(-4,4);y+=rand(-4,4);
    const [bx,by]=spine[s],dx=Math.sign(x-bx);
    wood([[bx,by,3.4],[bx+(x-bx)*.46,by-3,2.5],[x-dx*6,y+9,2],[x,y,1]]);
    wood([[x-dx*6,y+9,1.65],[x+dx*7,y+9,1.2],[x+dx*13,y+3,.7]]);
    for(let t=-1;t<=1;t++)foliage(x+t*w*.57,y-3+abs(t)*3+rand(-2,2),w*.58,h,P.pine,t===0?1:0,true);
  }
  furrow(spine[3][0],70,round(12*S),P.bark);
  roots(P.bark);
}
// ---- hai cây khổng lồ của cảnh đỉnh (Tools/Blender/canh_dinh.py: co_thu, van_hoa). Khung 128 như cây thường, gốc (64, 118)
function vine(x,y,h,p){                                 // dây leo buông từ tán
  let u=x*S;const v0=y*S,n=round(h*S);
  for(let j=0;j<n;j++){
    if(j%5===0)u+=rand(-1,1);
    dot(u,v0+j,p[j<n*.6?2:3]);
    if(j%4===1){const d=j%8<4?-1:1;dot(u+d,v0+j,p[5]);dot(u+2*d,v0+j,p[4]);dot(u+d,v0+j-1,p[6]);}
  }
  dot(u,v0+n,p[7]);
}
function blossom(x,y,h,p){                              // chuỗi hoa rủ, thon dần xuống
  const u=round(x*S),v0=round(y*S),n=round(h*S);
  for(let j=0;j<n;j++){
    const w=max(0,round(2.6*(1-j/n)+(j%5<2?.6:-.4))),k=round(sin(j*.14+x)*1.4);
    for(let i=-w;i<=w;i++)dot(u+k+i,v0+j,p[clamp(5-round(i*.7)+(j%3===0?1:0)-(j<4?2:0)+rand(-1,1),2,7)]);
  }
  dot(u,v0+n+1,p[6]);
}
function lantern(x,y,h){                                // đèn lồng đỏ treo dây dài h
  x=round(x*S);y=round(y*S);
  line(x,y-h*S,x,y-5,0xff30202a);
  oval(x,y,5,5.4,0xff451a29);oval(x,y,4,4.6,0xffae3b35);oval(x-.6,y,2.6,4,0xffe67b55);oval(x-.6,y,1.2,3,0xffffdf80);
  for(const d of [-6,5])line(x-2,y+d,x+2,y+d,0xffe69737);
  line(x,y+6,x,y+9,0xffd9a24a);dot(x-1,y+9,0xffae3b35);dot(x+1,y+9,0xffae3b35);
}
// chân gốc cong theo các đầu rễ: giữa thấp hơn hai mép (cách tâm d, gốc rộng rong mỗi bên)
const chanRe=(d,rong)=>2.6*(1-(d/rong)**2);
function giantRoots(p,g,rong){
  const x=64*S,y=118*S;
  for(let j=0;j<26*S;j++){const u=rand(-rong*S|0,rong*S|0);oval(x+u,y+rand(-1,2*S|0)+chanRe(u/S,rong)*S,rand(3,7),rand(1,3),g[rand(1,4)]);}
  for(const [a,b,w] of [[-1,0,5.4],[1,0,5.2],[-.62,2.2,4.8],[.66,2.4,4.6],[-.2,3.4,4.2],[.24,3.7,3.8]]){
    const e=64+a*rong;
    wood([[64+a*3,103,w*.5],[64+a*5,108.5,w+.4],[64+a*rong*.34,113.5+b*.4,w*.86],[64+a*rong*.68+rand(-1,1),116.4+b*.7,w*.52],[e,118+b,.8]],p);
    for(let j=0;j<4*S;j++){                               // rêu trên lưng rễ
      const s=rng(),u=(64+a*rong*(.2+.66*s))*S,v=(111+6*s**.6+b*s*.7-w*.5)*S;
      oval(u,v,rand(1,3),1,g[rand(4,6)]);
    }
  }
}
function tiers(clumps,p){for(const [x,y,w,h,l] of clumps)foliage(x+rand(-1,1),y+rand(-1,1),w,h,p,l);}
function ancientTree(){
  const p=P.forest_b,b=P.darkbark;
  tiers([[20,72,15,9,-2],[108,71,15,9,-2],[40,68,17,11,-2],[88,67,17,11,-2],[64,62,19,13,-2],[30,60,15,10,-2],[98,59,15,10,-2]],P.forest);
  // thân xoắn nhiều sợi, chạc lớn
  wood([[64,110.5,11.6],[63,105,10.4],[65,96,9],[63,87,8.6],[64,78,6.4],[66,62,3]],b);
  for(const q of [[[62,92,6],[50,80,5],[36,73,3.6],[20,69,1.6]],[[66,91,6],[80,79,4.8],[94,72,3.4],[110,68,1.4]],[[61,86,4.6],[50,71,3.6],[42,58,1.8]],
    [[67,85,4.6],[78,68,3.4],[88,56,1.6]],[[44,77,2.4],[38,66,1.8],[30,58,.8]],[[86,75,2.4],[96,63,1.6],[104,57,.8]]])wood(q,b);
  wood([[56,114,4.6],[57,106,4],[60,95,3.2],[57,86,2],[52,79,.6]],b);wood([[73,114,4.4],[71,107,3.8],[69,96,3],[72,86,1.8],[79,77,.6]],b);
  giantRoots(b,p,27);
  furrow(63,90,round(20*S),b);furrow(60,102,round(14*S),b);furrow(69,102,round(10*S),b);
  for(let j=0;j<9*S;j++)oval((58+rng()*5)*S,(88+rng()*26)*S,rand(1,3),rand(1,2),p[rand(3,6)]);       // rêu mặt tây
  // hốc cây có ánh đèn
  const hx=65*S,hy=108.5*S;
  oval(hx,hy,4.9*S,6.6*S,b[0]);oval(hx,hy,4.3*S,6*S,b[5]);oval(hx+1,hy+1,3.7*S,5.4*S,b[1]);
  oval(hx+1,hy+2*S,2.9*S,3.6*S,0xff7a3a22);oval(hx+1,hy+2.6*S,2.1*S,2.7*S,0xffd9772f);oval(hx+1,hy+3.1*S,1.3*S,1.9*S,0xffffc45c);oval(hx+1,hy+3.4*S,.6*S,1.1*S,0xfffff0b0);
  // dây thừng dán bùa quanh thân
  for(let i=-10.6*S;i<=10.6*S;i++){
    const u=64*S+i,v=(97.5+3.2*(1-(i/(10.6*S))**2))*S;
    for(let k=-3;k<=3;k++)dot(u,v+k,P.bark[clamp((abs(k)>2?1:5-(k>0?1:0))-(((i+k+900)|0)%5===0?2:0),0,6)]);
  }
  for(const d of [-8,-4.6,-1.2,2.4,5.8,8.8]){
    const u=round((64+d)*S),v=round((98.7+3.2*(1-(d/10.6)**2))*S);
    for(let j=0;j<13;j++)for(let i=-2;i<=2;i++)dot(u+i+(j>6?1:0),v+j,abs(i)===2||j===12?0xffc9954a:0xfff8e2a0);
    for(let j=3;j<10;j++)dot(u+(j>6?1:0),v+j,0xffb23a34);
  }
  // tán trước, từ dưới lên
  const front=[[14,74,11,6.5,-1],[114,73,11,6.5,-1],[30,75,13,7,-1],[99,74,13,7,-1],[45,73,12,7,-1],[84,72,12,7,-1],[22,64,14,8,0],[107,63,14,8,0],[64,69,13,7,-1],
    [38,63,15,9,0],[91,62,15,9,0],[54,59,15,9,0],[76,58,15,9,0],[30,53,14,8.5,1],[100,52,14,8.5,1],[46,49,15,9,1],[84,48,15,9,1],[65,47,16,10,1],[56,41,13,7,2],[74,41,12,7,1]];
  for(const x of [11,17,24,33,39,47,82,89,95,103,111,116])vine(x+rand(-1,1),76+rand(-2,3),rand(7,17),p);
  tiers(front,p);
  for(const [x,y,h] of [[27.3,89.7,11],[97.7,87.5,10],[45.6,94.1,15],[111.9,81.8,7]])lantern(x,y,h);
  // nấm phát sáng, cỏ quanh rễ
  for(const [x,y] of [[41,120],[47,122.5],[84,121.5],[90,119.5],[57,123]]){
    const u=x*S,v=y*S,h=rand(5,9);for(let k=-1;k<=1;k++)line(u+k,v,u+k,v-h,P.stem[2+(k<1?1:0)]);
    oval(u,v-h,5,3.4,P.cap_blue[1]);oval(u,v-h-1,4,2.6,P.cap_blue[3]);oval(u-1,v-h-2,2,1.2,P.cap_blue[5]);
  }
  for(let j=0;j<24*S;j++){const d=rand(-26*S|0,26*S|0)/S;if((d*1.7+40|0)%5<3)blades((64+d)*S,(118.6+chanRe(d,27))*S,3,1,p,2,8);}
}
function blossomTree(){
  const p=P.cherry,b=P.bark;
  tiers([[22,70,15,9,-2],[106,69,15,9,-2],[44,64,17,11,-2],[84,63,17,11,-2],[64,58,18,12,-2]],p);
  wood([[64,111,8.2],[61,106,7],[58,98,6.4],[62,89,6],[67,81,5],[65,68,2.6]],b);
  for(const q of [[[59,96,4.4],[46,86,3.6],[34,77,2.6],[20,71,1.2]],[[64,88,4.4],[78,80,3.6],[92,73,2.6],[108,68,1.1]],[[63,84,3.4],[52,70,2.6],[44,57,1.2]],[[68,80,3.2],[80,66,2.4],[88,54,1]]])wood(q,b);
  wood([[70,115,3],[67,107,2.6],[62,98,1.8],[57,90,.6]],b);
  giantRoots(b,P.green,19);
  furrow(60,95,round(20*S),b);
  const front=[[15,72,11,6.5,-1],[113,71,11,6.5,-1],[31,71,13,7.5,-1],[97,70,13,7.5,-1],[47,67,12,7,-1],[81,66,12,7,-1],[23,62,14,8.5,0],[105,61,14,8.5,0],[64,64,12,7,-1],
    [40,58,15,9,0],[89,57,15,9,0],[56,54,14,9,0],[74,53,14,9,0],[31,50,13,8,1],[98,49,13,8,1],[47,46,14,9,1],[82,45,14,9,1],[64,43,15,9,1],[55,37,12,7,2],[73,37,11,7,1]];
  for(const [x,h] of [[8,13],[13,19],[19,14],[25,22],[31,15],[37,20],[43,12],[85,13],[91,21],[96,15],[102,23],[108,16],[114,19],[119,12]])blossom(x+rand(-1,1),72+rand(-2,2),h+rand(-2,2),p);
  tiers(front,p);
  for(let i=0;i<70*S;i++){const xx=(64+(rng()+rng()-1)*46)*S,yy=(119+rng()*6)*S;dot(xx,yy,p[rand(4,6)]);dot(xx+1,yy,p[rand(6,8)]);}
}
// các món nhỏ: vẽ thẳng bằng điểm, gốc ở giữa cạnh dưới (N/2, N-6)
function bush(p,r){
  const x=N/2,y=N-6;
  oval(x,y-1,r*1.25,3,P.green[0]);
  for(const [a,b,k] of [[0,-.95,.8],[-.55,-.55,.72],[.6,-.6,.7],[-.2,-.4,.62],[.28,-.8,.5]])spray(x+a*r+rand(-1,1),y+b*r+rand(-1,1),r*k,r*k*.76,p,rand(-1,1));
  blades(x,y,r|0,r*1.1,P.green,1,5);
}
function rocks(p,r,moss){
  const x=N/2,y=N-6;
  if(moss)oval(x,y,r*1.12,r*.24,moss===P.snow?P.snow[1]:P.green[1]);
  stone(x+rand(-3,3),y-r*.62,round(r),p,moss);
  stone(x-r*.95+rand(-2,2),y-r*.2,round(r*rand(40,58)/100),p,moss);
  if(rng()<.8)stone(x+r*.9+rand(-2,2),y-r*.16,round(r*rand(28,45)/100),p,moss);
  if(moss===P.snow)for(let i=0;i<9;i++)oval(x+rand(-r,r),y+rand(-1,1),rand(3,6),1.5,P.snow[rand(3,6)]);
  else if(moss)blades(x,y+1,r|0,r*.6,P.green,1,4);
}
function fern(r){
  const x=N/2,y=N-5,p=ngang([P.forest,P.green,P.forest_c]);
  for(let i=0;i<9;i++){
    const a=(i/8-.5)*2.7,l=r*(.75+.4*rng());
    let u=x,v=y;
    for(let j=0;j<l;j++){
      const t=j/l;u=x+sin(a)*l*t*1.15;v=y-cos(a)*l*t*.85+t*t*l*.45;
      const w=round((1-abs(t-.42)*1.6)*3.2);
      for(let k=0;k<=w;k++){dot(u-k,v+k*.4,p[k?3:5]);dot(u+k,v+k*.4,p[k?2:5]);}
      if(j%2&&w>0)dot(u-w,v,p[6]);
    }
  }
}
function tuft(r,p=P.green){for(let i=0;i<r*2;i++){const u=N/2+rand(-r,r),v=N-5+rand(-1,1),h=rand(3,3+r*.7|0),t=rand(-3,3);line(u+1,v,u+t+1,v-h,p[2]);line(u,v,u+t,v-h,p[rand(3,6)]);dot(u+t,v-h,p[7]);}}
function flowers(r,mau){
  tuft(r*.7|0);
  for(let i=0;i<r*.55;i++){
    const x=N/2+rand(-r,r),y=N-6-rand(1,r*.7|0),c=ngang(mau);
    line(x,y,x,y+4,P.green[3]);
    for(const [a,b] of [[-1,0],[1,0],[0,-1],[0,1]])dot(x+a,y+b,c);
    dot(x,y,0xffffc94d);dot(x,y+2,P.green[2]);
  }
}
function shrooms(cap,r){
  for(let i=0;i<rand(3,5);i++){
    const x=N/2+rand(-r,r),y=N-5+rand(-2,1),h=rand(3,7),w=rand(2,4);
    for(let k=-1;k<=1;k++)line(x+k,y,x+k,y-h,P.stem[k<0?3:k?1:2]);
    oval(x,y-h,w+1,w*.75+1,cap[0]);oval(x,y-h-.5,w,w*.7,cap[2]);oval(x-1,y-h-1,w*.7,w*.45,cap[4]);dot(x-1,y-h-2,cap[6]);dot(x+1,y-h,cap[5]);
  }
}
function pebbles(r){
  const x=N/2,y=N-6;
  oval(x,y,r*1.25,r*.4,P.green[1]);
  stone(x,y-r*.55|0,round(r),P.slate,P.green);
  for(let i=0;i<rand(1,3);i++)stone(x+rand(-r-4,r+4),y-rand(0,2),rand(2,max(3,r*.5|0)),P.slate,null);
  if(rng()<.6)blades(x,y+1,r|0,r*.8,P.green,2,7);
}
function reeds(){
  const x=N/2,y=N-6;
  blades(x,y,7,16,P.green,5,13);
  for(let i=0;i<rand(1,4);i++){const u=x+rand(-6,6),h=rand(12,20),t=rand(-2,2);line(u,y,u+t,y-h,P.green[4]);
    for(let j=0;j<5;j++){dot(u+t,y-h-j,P.bark[3]);dot(u+t+1,y-h-j,P.bark[2]);}dot(u+t,y-h-5,P.bark[5]);}
  if(rng()<.35)for(let i=0;i<2;i++){const u=x+rand(-7,7),v=y-rand(7,12);line(u,y,u,v,P.green[3]);
    oval(u,v,3,1.6,0xff8f3056);oval(u,v-1,2.4,1.2,0xffed6984);dot(u,v-2,0xffffd7c6);}
}
function moss(r){for(let i=0;i<r*r*.3;i++){const a=rng()*6.283,d=sqrt(rng()),x=N/2+cos(a)*d*r,y=N/2+sin(a)*d*r*.5;oval(x,y,rand(1,3),1,P.green[clamp(5-round(d*3)+rand(-1,1),1,6)]);}}

const out=process.argv[2]||'Logs/WorldNature';mkdirSync(out,{recursive:true});
const u32=x=>{const b=Buffer.alloc(4);b.writeUInt32BE(x);return b;};
const chunk=(n,b)=>{const q=Buffer.concat([Buffer.from(n),b]);return Buffer.concat([u32(b.length),q,u32(crc32(q))]);};
function save(name,w,h,img){
  const d=Buffer.alloc((w*4+1)*h);
  for(let i=0;i<img.length;i++){const c=img[i],p=i*4+floor(i/w)+1;d[p]=c>>16;d[p+1]=c>>8;d[p+2]=c;d[p+3]=c>>>24;}
  writeFileSync(join(out,name+'.png'),Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
    chunk('IHDR',Buffer.concat([u32(w),u32(h),Buffer.from([8,6,0,0,0])])),chunk('IDAT',deflateSync(d,{level:9})),chunk('IEND',Buffer.alloc(0))]));
}
const so={};
function dai(ten,cell,dang,ve,goc,met){
  // met: bề ngang khung tính bằng mét khi vẽ 24 điểm/mét
  N=cell;const w=cell*dang,img=new Uint32Array(w*cell);
  for(let k=0;k<dang;k++){
    state=(739+701*k+39103*[...ten].reduce((a,c)=>(a*31+c.charCodeAt(0))>>>0,7))>>>0;
    cv=new Uint32Array(N*N);ve(k);
    for(let j=0;j<N;j++)img.set(cv.subarray(j*N,j*N+N),j*w+k*N);
  }
  save(ten,w,cell,img);so[ten]={cell,dang,goc:goc||[cell/2,cell-6]};
}
const trees={green:[1.1,[.9,1.05,1.2]],maple:[1,[.9,1.05,1.2]],cherry:[1,[.9,1.05,1.2]],forest:[1,[1.35,1.6,1.9,2.3]],forest_b:[1,[1.35,1.6,1.9,2.3]],
  forest_c:[1,[1.35,1.6,1.9,2.3]],pine:[1,[1.1,1.3,1.55]],yeu:[1,[2.7]]};
for(const [k,[,cs]] of Object.entries(trees))for(const s of cs){
  S=s;const c=round(128*s);
  dai(`${k}_${c}`,c,k==='yeu'?1:5,v=>k==='pine'?oldPine(v):canopy(P[k],v,k.startsWith('forest')||k==='yeu'?P.darkbark:P.bark),[64*s,118*s]);
}
S=4.7;dai('dai_co_thu',602,1,ancientTree,[64*S,118*S]);
S=3.6;dai('dai_hoa',461,1,blossomTree,[64*S,118*S]);
for(const [k,p] of [['bui_green',P.green],['bui_forest',P.forest],['bui_maple',P.maple],['bui_dry',P.dry]])for(const r of [12,16,20])dai(`${k}_${r}`,r*4+12,6,()=>bush(p,r));
for(const [k,p,m] of [['da',P.slate,P.green],['da_red',P.red,null],['da_basalt',P.basalt,null],['da_tuyet',P.slate,P.snow],['da_reu',P.slate,P.forest_b]])for(const r of [9,13,18,24])dai(`${k}_${r}`,r*4+12,6,()=>rocks(p,r,m));
for(const r of [10,14])dai(`duong_xi_${r}`,r*4+10,6,()=>fern(r));
for(const r of [5,8])dai(`co_${r}`,r*4+12,6,()=>tuft(r));
dai('hoa_10',56,8,k=>flowers(10,[pal('fff8ce fffcef'),pal('ffdb80 ffe9a0'),pal('f8afac ff8fb0'),pal('c9a2ff e4c8ff')][k%4]));
for(const [k,p] of [['nam_do',P.cap_red],['nam_nau',P.cap_tan],['nam_sang',P.cap_blue]])dai(k,40,6,()=>shrooms(p,7));
for(const r of [5,7,10])dai(`cuoi_${r}`,r*4+12,6,()=>pebbles(r));
dai('lau_1',52,8,()=>reeds());
dai('reu_16',40,6,()=>moss(16),[20,20]);
writeFileSync(join(out,'cay.json'),JSON.stringify(so));
console.log(Object.keys(so).length,'dải hình');
