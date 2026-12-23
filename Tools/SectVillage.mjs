// Run from the project root with node Tools/SectVillage.mjs.
// Original RGBA atlas. Each metre of the terraces occupies 24 x 12 ground pixels.
// The first six cells are sampled by TongMonVillage.hlsl. The upright pieces
// underneath use the same alpha convention as the house windows for night light.
import {pal,save} from './SectPixelArt.mjs';
import {mkdirSync} from 'node:fs';
const W=1024,H=1984, sheet=new Uint32Array(W*H);
const {abs,min,max,floor,round,ceil,sqrt,hypot,sin,cos,PI}=Math;
let seed=7007,ox=0,oy=0,sw=W,sh=H;
const rnd=n=>floor((seed=(Math.imul(seed,1664525)+1013904223)>>>0)*n/4294967296);
function cell(x,y,w,h){ox=x;oy=y;sw=w;sh=h;seed=177+x+1009*y}
function dot(x,y,c){
 x=round(x); y=round(y);
 if(x<0||y<0||x>=sw||y>=sh||c===undefined)throw Error([ox,oy,x,y,c]);
 sheet[(oy+y)*W+ox+x]=c;
}
function rect(x,y,w,h,c){
 for(let j=0;j<h;j++)for(let i=0;i<w;i++)dot(x+i,y+j,c);
}
function line(x,y,u,v,c){
 const n=max(1,ceil(abs(u-x)),ceil(abs(v-y)));
 for(let i=0;i<=n;i++)dot(x+(u-x)*i/n,y+(v-y)*i/n,c);
}
function fill(x,y,w,h,c,angle=0){
 for(let j=-h;j<=h;j++){
  const r=round(w*sqrt(1-(j/(h+.35))**2));
  rect(x-r+j*angle,y+j,2*r+1,1,c);
 }
}
function path(c,...a){for(let k=2;k<a.length;k+=2)line(a[k-2],a[k-1],a[k],a[k+1],c)}
function poly(c,...a){
 const heights=a.filter((_,i)=>i%2), end=a.length;
 for(let y=min(...heights);y<=max(...heights);y++){
  const edges=[];
  for(let i=0,j=end-2;i<end;j=i,i+=2){
   const t=a[i+1],b=a[j+1];
   if((y<t)!=(y<b))edges.push(round(a[i]+(y-t)*(a[j]-a[i])/(b-t)));
  }
  edges.sort((a,b)=>a-b);
  for(let k=0;k<edges.length;k+=2)line(edges[k],y,edges[k+1],y,c);
 }
 path(c,...a,a[0],a[1]);
}
const gold=pal('472638 864026 bc6529 e69737 f8be56 ffdf80 fff5bb fffff0'),
 wood=pal('291b29 472533 643330 884031 a95433 cb7341 e59357 f7b775'),
 stone=pal('1a2034 33354d 4b536c 707d96 98a5b7 c5ced1 e6e6d8 fff6d8'),
 jade=pal('102437 15384a 155569 127a84 16a5a0 3bd8b4 93f5cf edffe1'),
 leaf=pal('213631 234a37 326135 428039 62a53a 8fc844 bde65c f1f597'),
 herb=pal('183439 1b4c49 19705a 248b66 37ac72 68d68a a8ea95 d3ffbe'),
 soil=pal('482c2b 643b30 7c4734 915738 ac6b40 c78448 dfa063 f4c580'),
 flower=pal('503668 874594 cc68bc ffa4d6 fff1ed ffea77'),
 grain=pal('594122 906329 bf7b25 e5a526 ffd14b ffea80 fff6b5');
const shine=(c,a=105)=>(c&0xffffff)|(a<<24);
function leafFan(x,y,len,pal,count=7){
 for(let i=0;i<count;i++){
  const a=(i/(count-1)-.5)*2.24, h=len*(.56+rnd(46)/100);
  const dx=round(sin(a)*h),dy=-round(cos(a)*h),side=i<count/2?-1:1;
  const u=x+dx,v=y+dy;
  const l=1+rnd(2);
  line(x,y,u,v,pal[0]);
  line(x,y-1,u,v-1,pal[l+2]);
  if(len>6){
   line(x,y-1,u-side,v-2,pal[l+1]);
   line(x+dx*.4,y+dy*.4-1,u,v-1,pal[l+3]);
  }
  dot(u,v-1,pal[5+rnd(2)]);
 }
}
function blossom(x,y,p=flower){
 fill(x,y,3,2,p[1]);
 for(const [i,j] of [[-2,-1],[2,-1],[-1,1],[1,1],[0,-2]]){
  rect(x+i-1,y+j,3,2,p[2]);
  rect(x+i-1,y+j-1,2,1,p[3+rnd(2)]);
 }
 rect(x-1,y-1,2,2,p[5]); dot(x,y-1,gold[6]);
}
function flowers(x,y){
 leafFan(x,y,8,herb);
 for(let i=-1;i<=1;i++){
  const u=x+i*4,v=y-9-rnd(5);
  line(x,y,u,v,herb[1]);line(x+1,y,u+1,v,herb[4]);blossom(u,v);
 }
}
function cabbage(x,y,p){
 fill(x,y-3,7,4,p[0]);
 for(const [u,v] of [[-4,-5],[3,-5],[0,-7],[-4,-3],[4,-3],[0,-2]]){
  const a=x+u,b=y+v;
  fill(a,b,3,2,p[2]);fill(a,b-1,3,2,p[3]);
  line(a-2,b-2,a+1,b-3,p[5]);dot(a-2,b-1,p[4]);dot(a,b,p[4]);
  if(u==0)fill(a,b-2,2,1,p[v<-3?6:4]);
 }
 rect(x-1,y-8,3,2,p[6]);dot(x-1,y-9,p[7]);
}
function rice(x,y){
 leafFan(x,y,12,leaf);
 for(let i=-1;i<=1;i++){
  const a=x+i*3,b=y-11-rnd(6),dir=i>0?1:-1;
  path(grain[0],x,y,a,b,a+3*dir,b-2,a+6*dir,b+1);
  line(x,y-2,a,b,leaf[6]);
  for(let k=0;k<6;k++){
   let v=b-2+round((k-2)**2*.36);
   rect(a+dir*k,v,2,3+rnd(2),grain[2]);
   rect(a+dir*k,v,2,2,grain[4+rnd(2)]);
   if(k%2==0)dot(a+dir*k,v-1,grain[6]);
  }
 }
}


// Pond garden. Leave the centre clear for the animated water and lotus bank.
// The old rectangular bed is returned to the same continuous grass tile.
cell(0,0,320,160);
for(let i=0;i<120;i++){
 const a=rnd(628)*.01, x=160+cos(a)*(97+rnd(32)), y=68+sin(a)*(39+rnd(8));
 if(y<25)continue;
 fill(x,y,2+rnd(6),1,leaf[2]);leafFan(x,y,3+rnd(4),leaf,4);
}
for(const [x,y] of [[48,66],[69,52],[92,38],[247,53],[260,71],[276,81],[104,106],[210,105]]){
 for(let i=-1;i<=1;i++){
  const u=x+5*i,v=y-13-rnd(8);
  line(u,y,u-1,v,leaf[1]);line(u+1,y,u,v,leaf[5]);
  rect(u-2,v-4,3,6,wood[1]);rect(u-2,v-4,2,5,soil[4]);dot(u-2,v-4,gold[4]);
 }
 leafFan(x,y,16,leaf,13);
}
for(const [x,y] of [[38,88],[65,76],[91,49],[222,41],[269,57],[245,87],[229,109],[125,113]])flowers(x,y);
for(const [x,y] of [[35,54],[55,44],[75,38],[279,91],[256,101],[203,121]]){
 fill(x,y,8,4,leaf[1]);fill(x,y-2,7,4,stone[2]);fill(x-1,y-3,6,3,stone[4]);
 rect(x-4,y-6,5,1,stone[6]);line(x-5,y-5,x-2,y-5,stone[5]);
 path(stone[3],x+3,y-4,x+2,y-2,x+4,y-2,x+5,y-1);leafFan(x-6,y+2,3,leaf,4);
}
// Trim the water opening as well as drawing the shore atlas above it.
for(let y=42;y<=94;y++)for(let x=88;x<232;x++)
 if(hypot((x-160)/72,(y-68)/25)<1)dot(x,y,0);

function bed(index,w,h,crop,vertical,stage){
 const start=floor(index/3)*160;
 cell(index%3*320,start,320,160);
 // Keep the stones, grass, earth and rows still when plants change stage.
 if(stage<3)oy+=640+stage*320;
 const l=160-w/2,t=80-h/2,r=l+w-1,b=t+h-1,wet=crop==='rice';
 const rowCount=round((vertical?w:h)/(vertical?26:19));
 const colCount=round((vertical?h:w)/(vertical?16:21));
 const stride=(vertical?w:h)/rowCount,step=(vertical?h:w)/colCount;
 const mud=pal('283b38 345046 426252 53765d 699168 98b874 abc78b');
 // Stepped earthen berm, mossy cap, grooves and water channels.
 for(let y=t-3;y<=b+3;y++)for(let x=l-4;x<=r+4;x++){
  const u=min(x-l,r-x),v=min(y-t,b-y),e=min(u,v*1.5,(u+v-1)*.7);
  const n=rnd(14)==0?1:0;
  if(e< -4)continue;
  if(e<4){
   const edge=e< -2?0:e< -1?1:e<1?3:e<2?5:e<3?4:2;
   dot(x,y,(e< -1?leaf:soil)[edge+n]);
  }else{
   const a=vertical?x-l:y-t;
   const roll=(a%stride)/stride;
   const ridge=roll<.09?0:roll<.17?2:roll<.27?4:roll<.46?3:roll<.78?2:1;
   dot(x,y,wet?mud[roll<.16?1:2+n]:soil[ridge+n]);
  }
 }
 for(let i=0;i<w*h/55;i++){
  const x=l+6+rnd(w-15),y=t+6+rnd(h-12);
  rect(x,y,1+rnd(4),1,wet?mud[3+rnd(3)]:soil[1+rnd(4)]);
 }
 for(let i=0;i<w/2;i++){
  const x=l+2+rnd(w-6),y=rnd(2)?t-1:b+2;
  rect(x,y,3,1,leaf[2+rnd(3)]);if(rnd(3)==0)leafFan(x,y,3,leaf,4);
 }
 for(let i=0;i<h/2;i++){
  const x=rnd(2)?l-2:r+2,y=t+4+rnd(h-5);
  leafFan(x,y,2+rnd(3),leaf,4);
 }
 for(const x of [l+2,r-3])for(const y of [t+2,b-2]){
  rect(x-3,y-6,6,9,wood[0]);rect(x-2,y-5,4,7,wood[4]);
  rect(x-2,y-5,1,7,soil[6]);rect(x-2,y-6,4,2,gold[4]);rect(x-2,y-2,4,1,gold[5]);
 }
 if(stage===0)return;
 for(let j=0;j<(vertical?colCount:rowCount);j++)for(let i=0;i<(vertical?rowCount:colCount);i++){
  const x=round(l+(i+.5)*(vertical?stride:step))+rnd(3)-1;
  const y=round(t+(j+.72)*(vertical?step:stride))+rnd(3)-1;
  fill(x+1,y,8,2,wet?mud[0]:soil[0]);
  if(stage===1){
   line(x,y,x,y-4,leaf[2]);line(x,y-3,x-3,y-5,herb[5]);line(x,y-3,x+3,y-6,leaf[6]);
   line(x-1,y-3,x-4,y-5,herb[3]);line(x+1,y-3,x+4,y-6,leaf[4]);
  }else if(stage===2)leafFan(x,y,7,crop==='jade'||crop==='herb'?herb:leaf,6);
  else if(wet)rice(x,y);
  else if(crop==='herb'){
   const variation=rnd(7);
   if(variation<2)leafFan(x,y,11,herb,10);
   else if(variation<4){leafFan(x,y,10,herb,9);blossom(x-1,y-10);}
   else flowers(x,y);
  }
  else if(crop==='roots'){
   fill(x,y-2,4,3,soil[1]);fill(x,y-3,3,3,flower[3]);fill(x,y-2,3,2,flower[4]);
   leafFan(x,y-5,8,leaf);
  }else{
   const leaves=crop==='jade'?herb:leaf;
   if(!rnd(11))leafFan(x,y,8,leaves,8);
   else cabbage(x,y,leaves);
  }
 }
}
for(let stage=0;stage<=3;stage++){
 bed(1,264,120,'veg',false,stage);
 bed(2,240,120,'herb',true,stage);
 bed(3,144,132,'roots',true,stage);
 bed(4,288,120,'rice',false,stage);
 bed(5,264,102,'jade',false,stage);
}

function bevel(x,y,w,h,p){
 rect(x,y,w,h,p[0]);rect(x+1,y+1,w-2,h-2,p[2]);
 rect(x+1,y+1,w-3,h-3,p[4]);rect(x+1,y+1,w-3,1,p[5]);
 rect(x+1,y+1,1,h-3,p[6]);rect(x+2,y+h-3,w-4,1,p[3]);
}
const violet=pal('25203a 382c61 5c4d91 845eaf ae7dd2 d7acf0 f4dffe fffeff'),
 ceramic=pal('162436 213851 235c79 458aa3 75b8bf a4dbcd ddf4d9 fffded');
function vase(x,y,r,h,p,cork){
 const t=y-h,neck=round(r*.52);
 for(let j=0;j<h;j++){
  const a=j/h,rad=round(r*(a<.25?.56:.65+.36*sin((a-.25)*4.25)));
  for(let i=-rad;i<=rad;i++){
   const u=i/rad;
   let l=u<=-.84?2:u<-.52?5:u<-.27?6:u<.2?5:u<.5?4:u<.76?3:2;
   if(a>.8||a<.25)l--; if(a>.92)l--;
   dot(x+i,t+j,p[abs(i)==rad||j==h-1?0:max(1,l)]);
  }
 }
 if(cork)bevel(x-neck+1,t-3,neck*2-1,5,wood);
 rect(x-neck-1,t,2*neck+3,3,p[0]);rect(x-neck,t+1,neck*2+1,1,cork?gold[4]:p[5]);
 dot(x-round(r*.5),t+round(.4*h),p[7]);
}

function jewel(x,y,r,p){
 for(let i=0;i<=r;i++){
  const h=r-i;
  line(x-i,y-h,x+i,y-h,i?p[4]:p[7]);
  line(x-i,y+h,x+i,y+h,p[2]);
  dot(x-i,y-h,p[6]);dot(x+i,y-h,p[5]);
 }
 dot(x-1,y-1,p[7]);
}
// Red lacquer apothecary, label drawers, herb bundles and glazed bottles.
cell(0,320,128,128);
rect(33,56,62,62,wood[0]);rect(36,58,56,54,wood[1]);
for(let i=0;i<4;i++)rect(38+i*13,59,11,48,wood[2]);
for(const x of [32,90]){
 bevel(x,54,6,68,wood);
 for(const y of [60,112])bevel(x-1,y,8,5,gold);
}
for(let j=0;j<3;j++){
 const y=73+j*15;
 for(let i=0;i<5;i++){
  const x=43+10*i, p=[ceramic,gold,jade,violet][rnd(4)],h=7+rnd(4);
  if(i==2&&j==1){bevel(x-4,y-10,9,10,wood);bevel(x-4,y-7,9,5,gold);continue}
  vase(x,y,4,h,p,true);
  if((i+j)%3==0)rect(x-1,y-5,3,3,gold[6]);
 }
 bevel(36,y,56,4,wood);
}
for(let i=0;i<4;i++){
 const x=38+i*13;
 bevel(x,107,13,9,wood);rect(x+4,110,5,3,gold[1]);rect(x+4,110,5,1,gold[5]);dot(x+6,111,gold[4]);
}
bevel(30,52,68,8,wood);
bevel(28,49,72,6,wood);
bevel(49,49,30,9,gold);rect(51,50,26,6,jade[1]);
for(const x of [55,72])path(gold[5],x-2,53,x+2,53,x+1,52);
jewel(64,52,3,gold);
vase(49,49,6,10,ceramic,false);
leafFan(49,39,12,herb,10);blossom(45,30);
for(let j=0;j<3;j++){
 bevel(64+j*2,44-j*4,21-j,5,j%2?wood:gold);
 rect(68+j*2,45-j*4,13-j,2,gold[6]);
}
for(const x of [33,94]){
 line(x,54,x,72,gold[3]);rect(x-1,65,3,3,wood[1]);jewel(x,65,2,gold);
 path(gold[4],x-1,71,x,68,x+1,71);
}
// Celadon garden pots
cell(128,320,128,128);
for(const [x,y,r,h,p] of [[56,114,15,31,ceramic],[77,119,10,22,jade],[42,118,6,12,gold]]){
 vase(x,y,r,h,p,false);
 line(x-3,y-h,x+3,y-h,stone[1]);jewel(x,y-h*.4,round(r*.3),gold);
 for(let i=0;i<3;i++){
  const u=x+rnd(2*r)-r,v=y-h-rnd(r)-3;
  line(x,y-h,u,v,herb[1]);leafFan(u,v,r*.68,herb,7);
  if(i==1)blossom(u,v);
 }
}
leafFan(87,118,6,leaf);leafFan(50,120,5,herb);
// Low octagonal tea table and four stools
function stand(x,y,r,h,p){
 const k=round(r*.46);
 bevel(x-round(r*.65),y-6,round(r*1.3),7,p);
 bevel(x-round(r*.39),y-h,round(r*.78),h-2,p);
 const rim=(z,r,k,c)=>poly(c,x-r,z+3,x-r,z-3,x-5,z-k,x+5,z-k,x+r,z-3,x+r,z+3,x+5,z+k,x-5,z+k);
 rim(y-h+4,r,k,p[0]);rim(y-h+2,r,k,p[2]);rim(y-h,r,k,p[6]);
 rim(y-h,r-1,k-1,p[4]);if(r>12){rim(y-h,r-4,k-2,p[2]);rim(y-h,r-6,k-3,p[5]);}
}
cell(256,320,128,128);
for(const s of [-1,1])stand(64+s*22,76,10,12,stone);
stand(64,103,27,24,stone);
bevel(48,74,32,11,wood);vase(64,80,6,9,jade,true);
path(jade[1],60,75,55,72,57,76,60,77);path(jade[3],70,72,73,72,73,76,69,77);
for(const x of [53,75]){vase(x,83,3,5,ceramic,false);rect(x-2,78,5,1,soil[2]);}
for(const s of [-1,1])stand(64+s*23,115,10,12,stone);
// Layered straw bound with rice rope on a short post
cell(384,320,128,128);
bevel(61,68,6,54,wood);
for(let i=0;i<4;i++){
 const w=23-i*5,y=111-i*10;
 for(let dx=-w;dx<=w;dx++){
  const a=dx/w,x=64+dx,b=y+round(3-6*a*a)+rnd(3),u=64+round(dx*.48);
  const l=dx<-w*.85?1:dx>w*.66?1:dx>0?2:3;
  line(u,b-18,x,b+1,wood[1]);line(u,b-18,x,b-1,grain[l]);
 }
 for(let k=0;k<2*w;k++){
  const dx=rnd(2*w-3)-w+2,a=dx/w,b=y+round(2-6*a*a)-rnd(3);
  line(64+dx,b,64+round(dx*.75),b-6-rnd(5),grain[a>.56?2+rnd(2):3+rnd(3)]);
 }
}
rect(57,72,14,5,wood[1]);rect(57,73,14,2,gold[3]);
for(let i=0;i<4;i++)line(57+i*3,73,59+i*3,75,gold[5]);
leafFan(46,116,6,leaf);leafFan(81,115,7,leaf);
// Split logs with end grain and rope lashings
cell(512,320,128,128);
for(let j=0;j<3;j++)for(let i=0;i<4-j;i++){
 const x=55+i*11+j*5,y=115-j*9;
 for(let k=-5;k<=5;k++)line(x-20,y+k-9,x,y+k,wood[abs(k)==5?0:k>1?1:k==-3?5:3]);
 for(let k=0;k<3;k++)line(x-16,y-9+k*2,x-7,y-5+k*2,wood[k%2?1:4]);
 for(let k=5;k>=0;k--)fill(x,y,k,k,wood[[3,6,7,5,6,0][k]]);
 path(wood[2],x+4,y-2,x+2,y-1,x+1,y-1);
}
for(let x of [41,48]){
 path(wood[1],x-6,110,x-5,98,x+4,87,x+17,87,x+29,92);
 path(gold[4],x-5,110,x-4,98,x+5,88,x+17,88,x+28,92);
}
leafFan(41,116,6,leaf);leafFan(77,121,4,herb);
// Small mossy rock by the artificer's pavilion
cell(640,320,128,128);
for(const [x,y,r] of [[60,118,12],[73,120,6],[50,120,4]]){
 const k=round(r*.56);fill(x,y-k,r,k,stone[1]);fill(x-1,y-k-1,r-1,k-1,stone[2]);
 fill(x-2,y-k-2,r-3,max(1,k-2),stone[3]);line(x-k,y-2*k+1,x,y-2*k,stone[5]);
 leafFan(x+1,y-2*k+2,4,leaf);
}
leafFan(46,119,6,leaf);

// Lantern at the approach. Only the wax paper and the embers store emission.
cell(768,320,128,128);
bevel(61,84,6,35,wood);bevel(59,113,10,5,stone);bevel(56,117,16,5,stone);
for(let y=68;y<=89;y++){
 const r=round(7+2*cos((y-78)*.26));
 for(let i=-r;i<=r;i++)dot(64+i,y,abs(i)==r?wood[0]:shine(gold[abs(i)<2?6:abs(i)>r-3?3:4]));
}
for(const y of [68,88])bevel(56,y,17,4,wood);
for(const x of [59,69])rect(x,69,1,19,wood[3]);
poly(jade[0],50,67,59,61,64,56,69,61,78,67,75,70,53,70);
for(let i=-3;i<=3;i++)line(64+i,60,64+i*4,67,jade[i>0?2:4]);
rect(51,67,27,1,gold[4]);jewel(64,57,3,gold);
cell(896,320,128,128);
bevel(61,20,6,99,wood);bevel(58,111,12,6,stone);bevel(55,116,18,6,stone);
for(let y=28;y<91;y++)for(let x=-12;x<=12;x++){
 if(y>81+round(abs(x)*.8))continue;
 const edge=min(12-abs(x),81+round(abs(x)*.8)-y);
 dot(64+x,y,edge==0?stone[0]:edge==2?gold[4]:jade[x%7<0?2:1]);
}
bevel(47,24,34,5,gold);
for(const x of [47,81])jewel(x,26,3,gold);
jewel(64,18,6,gold);jewel(64,50,10,gold);jewel(64,50,8,jade);jewel(64,50,4,gold);
line(64,36,64,69,gold[4]);line(61,65,67,65,gold[5]);

// The alchemy stove at the summit. Layered bronze bands, lapis enamel,
// scroll handles, open firebox, carved feet and bronze lotus finial.
cell(0,448,160,192);
const bronze=pal('241927 42212a 693433 884130 b46435 d88a43 f9bf67 ffe8a1');
function octagon(x,y,w,h,c){
 const a=round(w*.58),b=round(h*.41);
 poly(c,x-w,y-b,x-a,y-h,x+a,y-h,x+w,y-b,x+w,y+b,x+a,y+h,x-a,y+h,x-w,y+b);
}
// Seven cells per row. The same 130 x 166 silhouette and foot pivot stay
// registered to the step beneath the stove throughout the animation.
const flame=pal('371729 82222a c33420 f64b15 ff841c ffc333 fff284 fffff1');
function furnace(frame){
 const lit=frame>=0, t=frame*PI/7;
 if(lit)cell(frame%7*144-8,1600+floor(frame/7)*192,160,192);
 else cell(0,448,160,192);
 // Jade and sandstone plinth, agate insets, three claw feet.
 for(const [y,w,h,c] of [[157,64,25,0],[155,63,25,2],[153,63,25,4],[151,63,25,6],[150,61,24,3],[150,56,21,5],[150,52,19,4]])
  octagon(80,y,w,h,stone[c]);
 for(let x=42;x<121;x+=13)rect(x,175,1,5,stone[1]);
 for(const x of [30,130]){jewel(x,171,4,gold);jewel(x,171,2,jade)}
 fill(80,149,48,14,stone[2]);fill(80,148,45,12,jade[0]);
 // Stroke with a dark keyline and a narrow highlight along the upper edge.
 function relief(p,width,...points){
  for(let w=width;w>=0;w--){
   const c=p[w===width?0:w===width-1?2:w===0?7:w===1?5:3];
   for(let i=2;i<points.length;i+=2){
    const x=points[i-2],y=points[i-1],u=points[i],v=points[i+1];
    const n=max(1,abs(u-x),abs(v-y));
    for(let j=0;j<=n;j++)fill(x+(u-x)*j/n,y+(v-y)*j/n-(w<=1?1:0),w,w,c);
   }
  }
 }
 for(const i of [-1,1,0]){
  const x=80+i*34,y=i?149:163;
  relief(bronze,7,x,125,x+i*3,y-9,x+i*6,y-3);
  bevel(x+i*5-10,y-5,21,7,bronze);bevel(x+i*5-8,y-8,17,6,gold);
  for(let j=-1;j<=1;j++)fill(x+i*5+j*5,y-2,2,2,gold[4]);
  jewel(x+i*3,y-12,6,gold);jewel(x+i*3,y-12,4,jade);
 }
 // Paired dragon heads with swept horns, whiskers and eye stones.
 for(const s of [-1,1]){
  const X=i=>80+s*i;
  relief(bronze,6,X(38),109,X(54),94,X(58),82,X(55),71,X(47),68,X(44),72);
  relief(gold,3,X(44),103,X(57),94,X(62),84,X(58),85,X(53),90);
  poly(bronze[0],X(37),78,X(40),62,X(47),57,X(55),56,X(60),47,X(59),60,X(55),65,X(63),62,X(60),72,X(53),78);
  poly(gold[3],X(39),76,X(42),63,X(49),58,X(55),58,X(59),52,X(56),62,X(50),66,X(61),65,X(58),71,X(52),76);
  path(gold[6],X(42),66,X(49),59,X(55),59,X(58),55);
  path(gold[5],X(48),70,X(53),67,X(60),66);
  poly(jade[0],X(41),64,X(51),62,X(54),68,X(49),74,X(37),76,X(35),71);
  poly(jade[3],X(43),65,X(50),64,X(52),68,X(46),72,X(38),73,X(37),71);
  jewel(X(46),67,3,gold);
  dot(X(46),67,lit?shine(flame[7],55):jade[0]);
  path(gold[6],X(40),72,X(44),76,X(48),76,X(50),74);
 }
 // Elliptical enamel body. Shaded shoulders and domed, pierced cover.
 function body(top,bottom,shape,p,curve){
  for(let j=0;j<=bottom-top;j++){
   const v=j/(bottom-top),w=round(shape(v));
   for(let i=-w;i<=w;i++){
    const u=i/w,gleam=abs(u+.5+.12*v);
    let k=u<-.9?1:gleam<.06?5:gleam<.21?4:u<-.24?3:u<.24?3:u<.62?2:1;
    if(v>.72||v<.12)k--;
    dot(80+i,top+j-round(curve*u*u),p[abs(i)===w||!j||j===bottom-top?0:max(1,k)]);
   }
  }
 }
 function rim(y,r,h,p){
  for(let i=-r;i<=r;i++){
   const a=i/r, top=y-round(a*a*5);
   for(let j=0;j<h;j++){
    const gleam=abs(a+.52)<.1||abs(a-.45)<.045;
    const k=!j||j===h-1||abs(i)===r?0:j===1?5:j===h-2?1:j<h*.6?4:2;
    dot(80+i,top+j,p[k&&gleam?k+2:k]);
   }
  }
 }
 body(77,148,v=>32+15*sin(PI*v)-6*v,jade,8);
 rim(144,30,6,bronze);
 for(let i=-4;i<=4;i++){
  const x=80+i*8,y=140-round(i*i*.54);
  jewel(x,y,6,bronze);jewel(x,y,4,gold);jewel(x,y,2,jade);
 }
 body(43,76,v=>15+22*sqrt(v),jade,4);
 for(let i=-4;i<=4;i++){
  const x=80+i*8,y=66-round(i*i*.18);
  path(bronze[1],80+i*3,44,80+i*6,53,x,y);
  path(gold[5],81+i*3,44,81+i*6,53,x+1,y);
  if(i===4)continue;
  const d=x+4;
  poly(jade[0],d,y-11,d-2,y-4,d-2,y-1,d+2,y-1,d+2,y-4);
  if(lit)line(d,y-2,d,y-5-round(2*sin(t+i)),shine(flame[4],70));
 }
 rim(66,41,8,bronze);rim(72,43,6,gold);rim(79,40,6,bronze);
 // Gold lotus around a suspended pearl.
 for(let i=-2;i<=2;i++){
  const x=80+i*8,y=39-abs(i)*3;
  poly(bronze[0],x-5,y-4,x-5+i*2,y-10,x,y-7,x+6,y-4,80,46);
  poly(gold[4],x-4,y-4,x-4+i*2,y-8,x,y-6,x+4,y-4,80,44);
 }
 fill(80,30,10,11,bronze[0]);fill(80,30,9,10,gold[5]);fill(80,30,7,8,jade[1]);
 fill(80,30,6,7,lit?shine(flame[4]):jade[4]);
 fill(80,31,5,5,lit?shine(flame[6],65):jade[5]);
 fill(78,27,2,2,gold[7]);dot(83,33,gold[7]);
 rim(41,17,6,gold);
 for(const s of [-1,1]){
  const X=i=>80+s*i;
  for(let k=0;k<3;k++){
   const c=gold[[1,3,6][k]];
   path(c,X(11),89-k,X(17),94-k,X(27),94-k,X(33),88-k,X(34),85-k,X(28),85-k,X(26),88-k);
   path(c,X(28),117-k,X(39),108-k,X(39),100-k,X(35),97-k,X(31),101-k,X(34),104-k);
   path(c,X(32),127-k,X(42),118-k,X(44),107-k);
  }
  jewel(X(34),114,6,gold);jewel(X(34),114,4,jade);
 }
 // Wide firebox and its brass frame, exposed from the front even at player scale.
 for(let j=0;j<=48;j++){
  const w=round(27*sqrt(1-((j-28)/29)**2));
  for(let i=-w;i<=w;i++){
   const e=min(w-abs(i),j,48-j);
   let c=e===0?bronze[0]:e<=2?gold[5]:e===3?bronze[2]:e===4?gold[3]:jade[0];
   if(e>=5){
    const heat=j+round((16-abs(i))*.31)+round(1.5*sin(i/4+t));
    const seam=j%8===1||(i+7*floor(j/8))%14===0;
    c=lit?shine(flame[max(0,min(3,floor(heat/11)-(seam?1:0)))],146):
     (seam||e<7?bronze[0]:j<25?wood[1]:bronze[2]);
   }
   if(e>=5 && j>38)c=shine(flame[lit?4:1+((i*i+j)%4===0?1:0)],lit?70:167);
   dot(80+i,90+j,c);
  }
 }
 jewel(80,89,9,bronze);jewel(80,88,7,gold);jewel(80,88,5,lit?flame.map(c=>shine(c)):jade);
 for(const s of [-1,1]){
  const x=80+s*12;
  for(let k=0;k<10;k++)line(80-s*16,119+k,80+s*15,125+k,wood[[0,4,3,2,3,2,2,1,1,0][k]]);
  fill(x,127,5,5,wood[0]);fill(x,127,4,4,wood[5]);fill(x,127,3,3,wood[2]);
  fill(x,127,2,2,wood[4]);line(x,127,x+s*3,124,wood[1]);
 }
 for(let i=-7;i<=7;i++){
  const x=80+i*2, y=131+(i*i)%3;
  fill(x,y,2,1,wood[0]);
  dot(x,y-1,shine(flame[lit?6:i%3?2:4],105));
 }
 if(lit){
  // Individually swaying tongues with a rising pale heart. One closed 14-frame cycle.
  for(const [dx,size,phase] of [[-12,19,1.1],[11,21,4],[0,31,0]]){
   const height=round(size+3*sin(t+phase)+2*sin(2*t+phase));
   for(let j=0;j<height;j++){
    const f=j/height;
    const u=round(dx*(1-f*.38)+sin(7*f-2*t+phase)*(1+f*4)+sin(11*f-t)*1.8);
    const w=round((dx?7:10)*Math.pow(1-f,.71)*(1+.23*sin(9*f-t+phase)));
    for(let i=-w;i<=w;i++){
     if(abs(i+u)>=22)continue;
     const d=abs(i)/(w+1)+f*.94+.1*sin(j*.4+t);
     const c=d<.3?7:d<.54?6:d<.85?5:d<1.12?4:d<1.4?3:2;
     dot(80+u+i,132-j,shine(flame[c],50));
    }
   }
  }
  for(let i=0;i<17;i++){
   const age=(frame*2+11*i)%28,s=i%2?1:-1;
   const x=80+s*round(i<6?9+5*sin(t+i):35+age*.69+sin(t+i*3)*4);
   const y=i<6?127-age:58-age;
   const c=shine(flame[age<14?6:4],60);
   line(x,y,x,y-(i%3),c);if(age<8)dot(x+s,y-1,shine(flame[7]));
  }
  for(const s of [-1,1]){
   const x=80+s*24;
   line(x,113,x,131,shine(flame[4],78));
   line(x+s,115,x+s,130,shine(flame[3],110));
  }
 }
 for(let i=-2;i<=2;i++)jewel(80+i*8,135,3,gold);
 rim(137,25,5,bronze);
}
furnace(-1);
for(let i=0;i<14;i++)furnace(i);

// Transparent inventory emblems occupy the unused upper left of the first empty bed row.
cell(0,640,48,48);
for(let j=0;j<3;j++){
 const x=[10,25,35][j],y=[16,8,13][j];
 for(const dx of [-1,0,1])line(19+dx,42,x+dx,y,herb[dx+3]);
 for(let i=0;i<5;i++){
  const a=i*2*PI/5, u=x+round(cos(a)*4),v=y+round(sin(a)*4);
  fill(u,v,3,3,flower[0]);fill(u,v,2,2,flower[2]);dot(u-1,v,flower[4]);
 }
 fill(x,y,2,2,gold[5]);
}
for(let i=0;i<5;i++){
 const s=i%2?1:-1,x=20+s*(i*2+9),y=18+i*3;
 poly(herb[0],20,41,x,y,x-s*7,y+1,17,34);
 poly(herb[4],20,39,x-s*2,y+2,x-s*6,y+3,18,35);
 line(20,39,x-s*3,y+3,herb[6]);
}
bevel(15,36,11,5,gold);
cell(48,640,48,48);
vase(24,42,14,32,jade,true);
bevel(14,12,21,5,gold);
jewel(24,30,10,gold);jewel(24,30,8,bronze);jewel(24,30,5,herb);jewel(24,30,3,gold);
path(wood[5],33,16,40,24,40,35);jewel(40,35,3,gold);
for(const x of [6,9,38]){line(x,7,x,13,gold[6]);line(x-2,10,x+2,10,gold[6])}


// Flat jade portal. The alpha channel marks luminous runes at night.
cell(160,448,112,64);
for(const [y,w,h,i] of [[38,43,22,0],[36,42,22,2],[33,42,22,4],[32,42,22,6],[32,40,21,3]])
 octagon(56,y,w,h,stone[i]);
for(let u=-38;u<=38;u++)for(let v=-19;v<=19;v++){
 const r=hypot(u,v*2);
 if(r>38)continue;
 const c=r>=36?stone[1]:r>=34?gold[4]:r>=32?jade[0]:r>=30?shine(jade[5]):
  r>=22?jade[1]:r>=20?shine(jade[5]):r>=17?jade[0]:jade[2];
 dot(56+u,32+v,c);
}
for(let k=0;k<12;k++){
 const angle=PI*k/6;
 const x=round(56+26*cos(angle)),y=round(32+13*sin(angle));
 jewel(x,y,2,gold.map(c=>shine(c)));
 if(k%3==0){
  const x=round(56+37*cos(angle+.4)),y=round(32+18*sin(angle+.4));
  bevel(x-4,y-4,9,8,stone);jewel(x,y-5,4,jade.map(c=>shine(c)));
 }
}
for(let i=0;i<8;i++){
 const x=56+round(16*cos(i*PI/4)),y=32+round(8*sin(i*PI/4));
 line(x,y,56,32,shine(jade[5]));
}
fill(56,32,8,4,gold[5]);fill(56,32,6,3,jade[0]);fill(56,32,5,2,shine(jade[6]));
// Fence runs (two metres front and side), one post per metre.
for(const side of [false,true]){
 cell(side?352:288,448,64,64);
 if(side)bevel(30,13,5,45,wood);
 else for(const y of [43,52])bevel(5,y,54,5,wood);
 for(let k=0;k<3;k++){
  const x=side?32:8+24*k,y=side?37+12*k:61;
  bevel(x-3,y-23,7,24,wood);bevel(x-4,y-24,9,5,wood);
  for(const h of [16,9]){line(x-3,y-h,x+3,y-h+1,gold[5]);line(x-3,y-h+1,x+3,y-h+2,gold[2]);}
 }
}
// Front steps stay on the walking surface. The existing height and occlusion
// pass clips the stepped outline so a player's feet follow the stairs.
function porch(top,halfWidth,depth,stairs,treads,rise,deck=false){
 const h=depth+rise+3;
 cell(720-halfWidth,top,2*halfWidth,h);
 const p=deck?wood:stone;
 rect(0,0,sw,h,p[1]);
 const courses=deck?3:depth>24?3:1;
 for(let j=0;j<courses;j++){
  const first=floor(j*(depth-1)/courses),last=floor((j+1)*(depth-1)/courses);
  for(let y=first;y<last;y++)for(let x=0;x<sw;x++){
   const u=(x+j*17)%32;
   const n=y===last-1||u===0?2:y===first||u===1?5:
        (y>last-4?3:4);
   dot(x,y,p[n]);
  }
 }
 bevel(0,depth-3,sw,6,stone);
 for(let x=12;x<sw-9;x+=24){
  rect(x,depth-2,1,4,stone[2]);dot(x+1,depth-2,stone[6]);
 }
 const start=depth>=24?4:depth-4;
 const l=halfWidth-stairs,r=halfWidth+stairs;
 for(let j=0;j<treads;j++){
  const a=start+round((h-start-1)*j/treads);
  const b=start+round((h-start-1)*(j+1)/treads);
  rect(l,a,2*stairs,b-a,stone[4]);
  line(l,a,r,a,stone[6]);line(l,b-1,r,b-1,stone[2]);
  if(b-a>=5)line(l,b-2,r,b-2,stone[3]);
  dot(l+4,a,stone[7]);
 }
 for(const x of [l-2,r-3]){
  bevel(x,start-1,6,h-start+1,stone);
  rect(x+1,start+1,4,1,gold[4]);
  if(depth>=24){
   bevel(x-1,start-2,8,7,stone);jewel(x+3,start+1,2,gold);
  }
 }
}
porch(448,270,35,54,7,12);        // sanctuary
porch(500,82,8,21,3,10);           // residences
porch(522,72,15,20,3,11,true);     // studies
porch(555,138,6,37,2,9);           // martial halls
porch(578,136,9,34,3,10);          // workshops
porch(603,142,11,31,3,12);         // libraries

// Writing desk, inkstone and celadon scroll vase on the study veranda.
cell(178,524,128,44);
for(const x of [13,39])bevel(x,29,5,12,wood);
bevel(9,25,39,7,wood);bevel(12,31,34,4,gold);
rect(22,24,19,4,gold[6]);rect(22,28,19,1,gold[3]);
for(let i=0;i<4;i++)line(26+3*i,25,26+3*i,26,wood[1]);
fill(16,25,4,2,stone[1]);rect(14,24,3,1,stone[4]);
for(let i=-1;i<=1;i++){
 line(43+i,21,43+i*4,10+i,wood[2]);
 line(43+i*4,10+i,43+i*5,8+i,stone[0]);
}
vase(43,26,4,8,jade,false);
for(let i=-1;i<=1;i++){
 const x=96+i*8,y=6+abs(i)*4;
 for(let u=-2;u<=2;u++)line(x+u,y,96+i*3+u,25,abs(u)===2?wood[2]:gold[6]);
 rect(x-2,y-1,5,2,wood[3]);dot(x,y-1,gold[5]);
}
vase(96,41,9,19,ceramic,false);jewel(96,33,4,gold);
for(const x of [3,117]){bevel(x,26,7,17,wood);bevel(x-1,24,9,5,gold);}
// Optional standalone PNGs for inspection outside the game. The Unity shader
// repurposes nonzero alpha for light intensity, so preview these as cutouts.
if(process.argv[2]==='--frames'){
 const folder=process.argv[3], w=130,h=166,cols=7;
 mkdirSync(folder,{recursive:true});
 const strip=new Uint32Array(cols*w*2*h);
 for(let i=0;i<14;i++){
  const pixels=new Uint32Array(w*h),u=i%cols,v=floor(i/cols);
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){
   const c=sheet[(1617+v*192+y)*W+7+u*144+x];
   const color=c?c|0xff000000:0;
   pixels[y*w+x]=color;
   strip[(v*h+y)*cols*w+u*w+x]=color;
  }
  save('Dan-hoa-'+String(i+1).padStart(2,'0'),w,h,pixels,folder);
 }
 save('Lo-luyen-dan-14-khung',cols*w,h*2,strip,folder);
}else save('LinhDienPixel',W,H,sheet);
