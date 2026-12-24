// Pixel plan for M and the minimap. Use the same layout as the game, without
// bpy or a Blender render. X/Y here are plan metres, not the oblique camera.
import {execFileSync} from 'node:child_process';
const {abs,min,max,round,floor,hypot,cos,sin,PI}=Math;
const color=hex=>[hex>>16,hex>>8&255,hex&255];
const dye=(c,n)=>c.map(x=>x+n);
const ink=color(0x182736),gold=color(0xe5ad51),cream=color(0xf2e3b9);
const rock=color(0x48605b),stone=color(0xbabbb0),water=color(0x237b88);
const bark=color(0x643735),tile=color(0x146071),leaf=color(0x457849);
const offset=([x,y])=>[round((x+74)*6),round((74-y)*6)];
const eachSide=[-1,1];

export function drawOverview(img,route,noise,farm) {
  const L=JSON.parse(execFileSync('python',['-B','-c',
    'import sys,json;sys.path.insert(0,"Tools/Blender");import tong_mon_layout as m;print(json.dumps({k:v for k,v in vars(m).items() if k.isupper() and isinstance(v,(tuple,list))}))'
  ],{encoding:'utf8'}));
  const put=img.dot;
  function rect(x,y,w,h,c) {
    for(let j=y;j<y+h;j++)for(let i=x;i<x+w;i++)put(i,j,c);
  }
  function disk(x,y,w,h,c) {
    for(let j=-h;j<=h;j++){
      const r=round(w*Math.sqrt(1-(j/(h+.22))**2));
      rect(x-r,y+j,r*2+1,1,c);
    }
  }
  function line(points,r,c,dy=0){
    for(let i=1;i<points.length;i++){
      const [a,b]=offset(points[i-1]),[x,y]=offset(points[i]);
      const n=max(1,abs(x-a),abs(y-b));
      for(let k=0;k<=n;k++){
        const u=round(a+(x-a)*k/n),v=round(b+(y-b)*k/n)+dy;
        if(r)disk(u,v,r,r,c);else put(u,v,c);
      }
    }
  }
  // Scanline fill also handles the diagonal ramparts and chamfered patios.
  function area(outline,paint){
    const pts=outline.map(offset);
    for(let y=0;y<img.h;y++){
      const cuts=[];
      for(let i=0,j=pts.length-1;i<pts.length;j=i++){
        const [a,b]=pts[i],[u,v]=pts[j];
        if((b>y)!=(v>y))cuts.push(round(a+(y-b)*(u-a)/(v-b)));
      }
      cuts.sort((a,b)=>a-b);
      for(let k=0;k<cuts.length;k+=2)
        for(let x=max(0,cuts[k]);x<min(img.w,cuts[k+1]);x++)put(x,y,paint(x,y));
    }
  }
  function tree(x,y,r,c){
    disk(x+2,y+4,r,r-1,color(0x294942));
    for(let j=-r;j<=r;j++)for(let i=-r;i<=r;i++){
      const n=noise((x+i)>>1,(y+j)>>1),d=hypot(i,j)+n*1.85;
      if(d>r+1)continue;
      const t=n*17-10-(i+j)*1.55-14*d/r;
      put(x+i,y+j,d>r?dye(ink,12):dye(c,round(t/11)*11+(n>.9?34:0)));
    }
  }
  function paving(x,y){
    const row=floor(y/5),col=x+(row%2)*5;
    return dye(stone,y%5===0||col%10===0?-21:floor(noise(floor(col/10),row)*11));
  }
  function grass(x,y){
    return dye(color(0x63894d),round((noise(x>>4,y>>4)*16+noise(x>>2,y>>2)*13+noise(x,y)*7-18)/4)*4);
  }
  for(let j=0;j<img.h;j++)for(let i=0;i<img.w;i++)put(i,j,grass(i,j));
  for(const [,z,,pts] of L.TIERS){
    const loop=[...pts,pts[0]];
    line(loop,6,ink,6);line(loop,5,rock,5);
    line(loop,3,dye(rock,28),3);
    area(pts,z>14?paving:grass);
  }
  for(const [,,pts,kind] of L.SURFACES){
    area(pts,kind==='sand'?(x,y)=>dye(color(0xb59466),noise(x,y)*15):paving);
  }
  for(let j=0;j<img.h;j++)for(let i=0;i<img.w;i++){
    const x=(i+.5)/6-74,y=74-(j+.5)/6,d=route(x,y),b=farm(x,y);
    if(b)put(i,j,b);
    if(d>0)put(i,j,d<.22?color(0x83928b):paving(i,j));
  }
  // Twin bands of forest surround the four terraces.
  for(let j=-4;j<img.h+8;j+=10)for(let i=-6;i<img.w+10;i+=11){
    const x=abs(i/6-74),y=74-j/6;
    if ((abs(i/6-94)<3.5 && y>55) || (x>66 && abs(y+45)<3)) continue;
    // Keep the branch roads outside the east and south gates in view.
    const east=i/6-74;
    if((east>68 && y>-60 && y< -30) || (east>0 && east<25.5 && y< -62)) continue;
    if(y>56+noise(i,j)*4 || x>(y>23?62:y> -24?65:71)+noise(i,j)*3 || (y< -64&&x>10&&noise(i,j)>.51))
      tree(i+round(noise(i,j)*7),j,7+floor(6*noise(j,i)),dye(leaf,noise(i*3,j)*22-16));
  }
  for(const [,pts,w] of L.STREAMS){
    const r=round(w*3);
    line(pts,r+2,rock);line(pts,r+1,color(0x77bcad));line(pts,r,water);
    line(pts,1,dye(water,28),-1);
  }
  for(const [,a,b,w] of L.FALLS)line([[a,b+.6],[a,b-1.1]],round(w*2.6),color(0x8dd8cd));
  for(const [,a,b,w,h,n] of L.PONDS){
    const [x,y]=offset([a,b]),rx=round(w*6),ry=round(h*6);
    disk(x,y,rx+2,ry+2,rock);disk(x,y,rx,ry,color(0x79b690));disk(x,y,rx-2,ry-2,water);
    for(let j=-ry+3;j<ry-2;j+=2)for(let i=-rx+3;i<rx-2;i++)
      if(hypot(i/rx,j/ry)<.89&&noise(x+i,y+j)>.946)rect(x+i,y+j,3,1,dye(water,42));
    for(let k=0;k<n;k++){
      const u=x+round(.77*rx*cos(k*2.4)),v=y+round(.79*ry*sin(k*2.4));
      disk(u,v,3,2,color(0x82b751));rect(u-1,v-1,2,2,color(0xffb8bd));
    }
  }
  for(const [,a,b,,radius] of L.TAIJI){
    const [x,y]=offset([a,b]),r=round(radius*6);
    disk(x,y,r+2,r+2,ink);disk(x,y,r+1,r+1,gold);disk(x,y,r,r,stone);disk(x,y,r-2,r-2,ink);
    const u=r-5;
    for(let j=-u;j<=u;j++)for(let i=-u;i<=u;i++){
      if(hypot(i,j)>u)continue;
      const d=hypot(i,abs(j)-u/2);
      if(d<u*.13?j<0:d<u*.5?j>0:i<0)put(x+i,y+j,cream);
    }
  }
  for(const [,,,thick,,pts] of L.WALLS)wall(pts,round(thick*4));
  for(const [,,pts] of L.LOW_WALLS)wall(pts,2);
  for(const [,,pts] of L.BALUSTRADES){line(pts,2,rock,1);line(pts,1,stone);line(pts,0,cream)}
  function wall(pts,r){
    line(pts,r+1,ink,2);line(pts,r,stone,1);line(pts,r-1,tile);line(pts,0,color(0x61a5a1));
    for(const pos of pts){
      const [x,y]=offset(pos);
      rect(x-r-1,y-r-1,2*r+3,2*r+3,ink);rect(x-r,y-r,2*r+1,2*r+1,tile);rect(x-1,y-1,3,3,gold);
    }
  }
  for(const [,a,b,lo,hi,w] of L.STAIRS){
    const [x,y]=offset([a,b]),r=round(3*w),h=round((hi-lo)*10.2);
    rect(x-r-2,y-1,2*r+4,h+2,rock);rect(x-r-1,y,2*r+2,h,cream);
    for(let i=0;i<h;i++)rect(x-r+1,y+i,2*r-2,1,i%3===0?dye(stone,-47):stone);
  }
  for(const [,a,b,y,,,w] of L.SIDE_BRIDGES){
    const [x,j]=offset([min(a,b),y]);
    rect(x,j-11,27,22,ink);rect(x,j-10,27,20,cream);
    for(let k=0;k<27;k++)rect(x+k,j-8,1,16,k%3?stone:dye(stone,-55));
  }
  for(const [,a,b,angle,len,w] of [...L.ARCH_BRIDGES,...L.PLANK_BRIDGES]){
    const [x,y]=offset([a,b]),t=angle*PI/180;
    for(let j=-20;j<=20;j++)for(let i=-20;i<=20;i++){
      const u=round(i*cos(t)-j*sin(t)),v=abs(round(i*sin(t)+j*cos(t))),r=round(3*w);
      if(abs(u)<=3*len&&v<=r)put(x+i,y+j,v===r?ink:v===r-1?cream:u%4===0?rock:w<2.5?color(0xba7749):stone);
    }
  }
  function roof(x,y,w,h,straw=false){
    const r=round(w/2),b=round(h/2);
    const paint=straw?color(0xc78a3f):tile;
    rect(x-r+2,y-b+2,r*2,2*b+3,rock);
    rect(x-r+1,y-b,r*2-1,2*b+3,ink);
    rect(x-r+3,y+b-3,r*2-5,5,straw?bark:color(0x803729));
    for(let i=-r;i<=r;i++){
      const tip=straw?0:round(4*max(0,(abs(i)/r-.71)/.29)**2);
      for(let j=-b;j<=b;j++){
        const d=abs(j);
        const rib=(i+r)%4;
        const c=d===b||abs(i)===r?ink:d===b-1?gold:j===0?cream:d===1?bark:
          dye(paint,[14,-13,4,2][rib]+(j<0?4:-8)+(d%5===0?-9:0));
        put(x+i,y+j-tip,c);
      }
    }
    if(!straw)for(const s of eachSide)rect(x+r*s-1,y-b-4,3,3,gold);
    rect(x-4,y+b+1,8,2,ink);rect(x-3,y+b+1,6,1,gold);
  }
  const halls={MainHall:[129,49],Study:[34,21],DiscipleHouse:[39,24],Library:[61,29],
    MartialHall:[65,29],ArtifactPavilion:[57,29],TeaStall:[29,17]};
  for(const [type,a,b,,s] of L.PLACEMENTS){
    const [x,y]=offset([a,b]);
    if(halls[type]){
      const [w,h]=halls[type].map(v=>round(v*(type==='MainHall'?1:s/1.3)));
      roof(x,y,w,h);
      if(type==='MainHall'||type==='Library'||type==='ArtifactPavilion')
        roof(x,y-5,round(.69*w),round(.58*h));
    }else if(type==='BambooGrove')tree(x,y,11,leaf);
    else if(type==='AlchemyCauldron'){
      for(const s of eachSide){
        disk(x+11*s,y-3,5,6,ink);disk(x+11*s,y-3,4,5,gold);
        disk(x+11*s,y-3,2,3,bark);rect(x+6*s-2,y+9,5,4,ink);
      }
      disk(x,y,12,12,ink);disk(x,y,10,10,gold);disk(x,y,9,9,tile);
      rect(x-12,y-8,25,4,ink);rect(x-11,y-7,23,2,gold);disk(x,y-12,3,3,gold);
      disk(x,y+2,7,7,ink);disk(x,y+3,5,5,color(0xf04a27));disk(x,y+4,3,4,gold);
      rect(x-1,y,3,6,cream);
    }else {
      const r=type.endsWith('Lantern')?2:type==='TrainingPost'?3:4;
      disk(x,y,r+1,r+1,ink);disk(x,y,r,r,type==='TrainingPost'?bark:stone);disk(x,y,r-1,r-1,gold);
    }
  }
  for(const [a,b,rot,w,h] of L.HUTS){
    const [x,y]=offset([a,b]);roof(x,y,6*(rot?h:w),6*(rot?w:h),true);
  }
  for(const [a,b] of [L.WATERMILL,L.WATERWHEEL_KHI_CU]){
    const [x,y]=offset([a,b]),s=a>40?1:-1;
    roof(x+s*15,y-5,23,16,true);disk(x,y,8,8,ink);disk(x,y,6,6,bark);disk(x,y,3,3,gold);
  }
  for(const pts of L.PENS){
    const loop=[...pts,pts[0]];line(loop,1,bark);line(loop,0,gold);
  }
  for(const p of [...L.HAYSTACKS,...L.WOODPILES]){
    const [x,y]=offset(p);disk(x,y,6,5,bark);disk(x,y-1,5,4,gold);
  }
  for(const [,a,b,levels,s] of L.PAGODAS){
    const [x,y]=offset([a,b]),n=min(5,levels),r=max(13,round(22*s));
    disk(x,y+3*n,r,5,rock);disk(x,y+3*n-1,r-2,4,stone);
    for(let k=0;k<n;k++){
      const v=y+3*n-8*k-5,w=round(r*(1-.11*k));
      rect(x-w+5,v-4,2*w-9,10,ink);rect(x-w+6,v-3,2*w-11,8,bark);
      for(let i=-1;i<=1;i++)rect(x-1+4*i,v+2,2,3,gold);
      for(let u=-w;u<=w;u++){
        const top=v-round(3*(1-abs(u/w))),bottom=v+1-round(4*(abs(u/w)**5));
        rect(x+u,top-2,1,bottom-top+4,ink);rect(x+u,top-1,1,bottom-top+1,dye(tile,u%3?16:-5));
        put(x+u,bottom,gold);
      }
    }
    const peak=y+3*n-8*(n-1)-11;
    rect(x-1,peak-4,3,6,ink);rect(x,peak-6,1,7,gold);disk(x,peak-3,2,2,gold);
  }
  for(const [,a,b,rot] of [...L.GATES,L.BACK_GATE]){
    const [x,y]=offset([a,b]);
    if(b===-62){
      for(const s of eachSide)roof(x+s*34,y+1,36,11);
      roof(x,y-1,44,17);
    }else roof(x,y,rot?10:52,rot?19:14);
  }
  for(const [type,a,b,s] of L.TREES){
    const [x,y]=offset([a,b]);
    const c=type==='cherry'?color(0xe699ac):type==='maple'?color(0xd1713b):leaf;
    tree(x,y,round(s*6),c);tree(x-4,y-5,round(s*3.7),dye(c,15));
  }
  for(const [,a,b] of L.ARRAYS){
    const [x,y]=offset([a,b]);
    for(const [r,c] of [[10,ink],[9,gold],[8,tile],[6,color(0x60e8c8)],[5,tile],[2,cream]])disk(x,y,r,r,c);
  }
  for(const p of [[-35.5,-55.5],[-22,-55.5],[-11,-54.5],[24,-55.5],[38.5,-56.25]]){
    const [x,y]=offset(p);disk(x,y,10,10,ink);disk(x,y,9,9,gold);disk(x,y,8,8,tile);
    for(const s of eachSide)for(let i=1;i<6;i++){
      const h=min(i,6-i);rect(x+i*s,y-i+1,1,2*h,color(0xb3eb80));
    }
    rect(x,y-1,1,7,cream);disk(x,y-5,2,2,color(0xffafd8));
  }
}
