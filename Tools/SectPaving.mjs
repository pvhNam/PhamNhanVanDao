// node Tools/SectPaving.mjs (Node 26). Original pixel art, laid out in plan metres.
// Sect paths, circular approach and the Inner trial.
import {engraveRoads} from './SectRoads.mjs';
import {drawOverview} from './SectOverview.mjs';
import {crc32,deflateSync} from 'node:zlib';
import {createHash} from 'node:crypto';
import {readFileSync,writeFileSync} from 'node:fs';
const dest='Assets/SkillTrial/Resources/SkillTrial/PixelFX/';
const {floor,ceil,round,min,max,abs,hypot,cos,sin,atan2,PI}=Math, tau=2*PI;
const clamp=(x,lo=0,hi=1)=>max(lo,min(hi,x));
const mod=(x,n)=>x-n*floor(x/n);
const mix=(a,b,t)=>a.map((v,i)=>v+(b[i]-v)*t);
const tint=(a,s)=>[a[0]+s,a[1]+s,a[2]+s];
function noise(x,y){
 let z=Math.imul(x,147163)+Math.imul(y,3266489917);
 z=Math.imul(z^(z>>>15),2246822507);return ((z^(z>>>13))>>>0)/4294967296;
}
function uint(i){const b=Buffer.alloc(4);b.writeUInt32BE(i);return b}
function chunk(name,data){
 const part=Buffer.concat([Buffer.from(name),data]);
 return Buffer.concat([uint(data.length),part,uint(crc32(part))]);
}
function surface(w,h){
 const raw=Buffer.alloc(h*(4*w+1));
 function dot(x,y,c,a=255){
  if(x<0||x>=w||y<0||y>=h)return;
  const j=y*(4*w+1)+4*x+1;
  for(let k=0;k<3;k++)raw[j+k]=clamp(round(c[k]),0,255);
  raw[j+3]=clamp(round(a),0,255);
 }
 function save(name,linear=false,packed=false){
  const path=dest+name+'.png';
  writeFileSync(path,Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
   chunk('IHDR',Buffer.concat([uint(w),uint(h),Buffer.from([8,6,0,0,0])])),
   chunk('IDAT',deflateSync(raw,{level:9})),chunk('IEND',Buffer.alloc(0))]));
  const guid=createHash('md5').update('PNVD/'+path).digest('hex');
  let meta=readFileSync(dest+'Court.png.meta','utf8').replace(/guid: .*/, 'guid: '+guid);
  if(linear)meta=meta.replace('sRGBTexture: 1','sRGBTexture: 0');
  if(packed)meta=meta.replace('alphaIsTransparency: 1','alphaIsTransparency: 0');
  writeFileSync(path+'.meta',meta);
 }
 return {w,h,dot,save};
}
// Slight bevel and lichen flecks. Variation repeats on a 16 by 32 brick grid.
function stone(u,v,rings=0){
 const row=floor(v),du=u+.5*mod(row,2),col=floor(du);
 const f=noise(mod(col,16),mod(row,32)),g=noise(mod(row,32)+69,mod(col,16));
 const x=floor(mod(du,1)*36), y=floor(mod(v,1)*18), grit=noise(x+100*f|0,y+80*g|0);
 const p=mix([103,109,121],[146,151,160],f*.78+g*.22);
 let d=(grit-.5)*7+(noise((x>>2)+round(81*f),y>>1)-.5)*7+4*cos(4*f+.2*x+y*.47);
 if(y===0||x===0)d-=31;
 else if(y===1||x===1)d+=21;
 else if(x===35||y===17)d-=17;
 else if(x===34||y===16)d-=6;
 if(grit>.987)d+=13;
 if(g>.81 && x>3 && x<30 && y===floor(10+2.5*sin(f*41+x*.27)))d-=10;
 if(rings)d+=mod(row,5)===0?-12:2;
 return tint(p,d);
}
// Plan in metres. Curve the garden tracks around the trees, but leave the
// short thresholds straight so their stone courses meet the Blender paving.
const layout=JSON.parse(readFileSync('Assets/Art/TongMon/TongMon.json'));
const wall=readFileSync('Assets/Art/TongMon/TongMon_Walls.bytes');
const heights=readFileSync('Assets/Art/TongMon/TongMon_Height.bytes');
function cell(x,y){
 const g=layout.grid;
 return floor((y-g.y0)/g.cell)*g.nx+floor((x-g.x0)/g.cell);
}
const routes=[];
let level=0;
function path(radius,points,rounding=0){
 const trail=[points[0]];
 for(let i=1;i<points.length-1;i++){
  const p=points[i];
  if(!rounding){trail.push(p);continue}
  const towards=q=>mix(p,q,min(.49,rounding/hypot(q[0]-p[0],q[1]-p[1])));
  const a=towards(points[i-1]),b=towards(points[i+1]);
  for(let k=0;k<=8;k++){
   const t=k/8;
   trail.push(mix(mix(a,p,t),mix(p,b,t),t));
  }
 }
 trail.push(points.at(-1));
 for(let i=1;i<trail.length;i++){
  const [x,y]=trail[i-1],dx=trail[i][0]-x,dy=trail[i][1]-y,h=hypot(dx,dy);
  if(h<.0001)continue;
  // Check the walking line, including the player footprint.
  const steps=ceil(h/.1);
  for(let j=0;j<=steps;j++){
   const u=x+dx*j/steps,v=y+dy*j/steps;
   for(const a of [-.24,0,.24])for(const b of [-.19,0,.19])
    if(wall[cell(u+a,v+b)])throw Error('Blocked route near '+u.toFixed(2)+', '+v.toFixed(2));
  }
  routes.push({x,y,dx,dy,h,radius,level});
 }
}
// Pave up to the inner plinths on both sides of the south gate. The
// original central track and the raised stone thresholds stay exposed.
for(const sign of [-1,1]){
 path(1.50,[[3.5*sign,-64.50],[5.28*sign,-64.50]]);
 path(1.50,[[3.5*sign,-60.00],[5.28*sign,-60.00]]);
 path(.97,[[5.75*sign,-64.25],[5.75*sign,-60.25]]);
}
// Village track between straw stacks and field ridges. Door centres use
// x - width/6 + .05, matching the offset doors of the huts in tong_mon_parts.
path(1.01,[[-58.94,-49.43],[-52,-49.79],[-46.32,-49.15],[-38.5,-49.97],[-32.88,-49.35],
 [-26.2,-49.34],[-24.25,-49.08],[-22.34,-47.625],[-3.5,-47.625]],1.85);
path(1.01,[[3.5,-47.625],[20,-47.625],[25.7,-49.78],[32.15,-49.91],
 [38.8,-50.91],[44,-50.41],[49.3,-51.72],[51.65,-51.72],[52.58,-51.04]],1.55);
path(.78,[[-57.41,-49.5],[-57.2,-52],[-57.2,-56.68],[-57.76,-56.68]],1.2);
// [door x, lane y, last walkable y, front of the actual Blender footing]
const doors=[[-58.95,-49.43,-48.2,-47.90],[-46.32,-49.16,-45.46,-45.20],
 [-32.88,-49.35,-47.46,-47.20],[-20.72,-47.625,-44.96,-44.60],
 [-12,-47.625,-46.04,-45.64],[13,-47.625,-45.06,-44.27],
 [19.72,-47.625,-45.46,-45.10],[32.15,-49.93,-47.46,-47.20]];
const doorHalfWidth=.82;
for(const [x,y,end] of doors){
 path(doorHalfWidth,[[x,y],[x,end]]);
}
// Link the teleport platform to the village and the eastern bank to the mill.
path(1.10,[[3.5,-55],[11,-55],[11,-47.625]]);
path(1.57,[[10.75,-55],[11.25,-55]]);
path(.96,[[56.43,-47.56],[57.49,-46.61],[57.49,-44.45],[54.35,-42.73],[53.07,-42.64]],1.6);
path(.75,[[53.32,-42.64],[52.35,-42.99],[51.56,-44.22]],.75);
// Side gates lead out of the village to the open world.
path(1.12,[[-73.28,-45],[-65.2,-45],[-61.25,-49.43],[-58.94,-49.43]],1.45);
path(1.12,[[57.49,-46.61],[60.35,-45],[73.28,-45]],1.45);
// Branches outside the walls, one road for each destination. Their ends match
// the gates in CongChuyenCanh.SectGates. South: beneath the tree at x=16.7.
path(1.12,[[3.5,-66.05],[11.2,-66.2],[15.9,-67.9],[19.2,-68.2],[21.5,-69.4],[21.5,-70.75]],1.45);
path(1.12,[[71.5,-45],[71.5,-34],[73.28,-34]],1.2);
path(1.12,[[71.5,-45],[71.5,-56],[73.28,-56]],1.2);
// These stop at the edges of the original paved areas, stairs and bridges.
level=3.2;
for(const s of [-1,1])path(1.125,[[s*4.1,-22.125],[s*9.5,-22.125]]);
path(1.125,[[4.10,-28.125],[9.50,-28.125]]);
path(1.48,[[-22,-18.5],[-22,-16.36]]);
path(1.12,[[-35,-22.5],[-40.5,-22.5]]);
path(1.08,[[33,-12.46],[35.75,-12.46],[35.75,-22.5],[40.5,-22.5]],1.38);
level=7.2;
path(1.50,[[-8,2.25],[-4.5,2.25]]);
path(1.50,[[4.5,2.25],[8.5,2.25]]);
path(1.14,[[22,2.5],[25.15,2.5]]);
path(1.14,[[30.35,2.5],[41,2.5],[41,6]],1.35);
// Connect the two arches on both banks, following the foot of the cliff.
path(.82,[[23.1,2.5],[23.1,9.9],[24.45,14.2],[24.6,16.1],[25.34,18.08],[26.24,19]],.78);
path(.73,[[23.1,5.08],[25.35,5.08],[25.97,5.44]],.5);
path(.78,[[31.2,19],[32.17,19],[32.13,15],[31.65,11],[31.75,6.5],[32.1,2.5]],.83);
// Keep the bend clear of the new gate posts before turning north.
path(.84,[[33.5,2.5],[33.5,-4.98],[37.50,-4.98],[37.5,-4.42]],1.32);
// Swing south of the two stone jambs rather than cutting into their feet.
path(1.125,[[-25,2.25],[-26.25,2.25],[-28.15,.375],[-35,.375],[-35,3.30]],1.64);
path(1.34,[[-16.5,9.55],[-16.5,10.05]]);
// Only the grass behind the assembly court leads to the northern pass.
level=11.6;
path(1.23,[[20,43.23],[20,70.07]]);
level=13.6;
for(const s of [-1,1])path(1.37,[[s*31.5,36],[s*36,36]]);

// Each plan metre projects to 24 by 12 pixels. Store two pixels in each
// sample, preserving the old texture size and its unfiltered import settings.
const n=1920,s=n/160,w=n*2,plan=surface(n,n);
const verge=new Float32Array(w*n).fill(-1),tiers=new Uint8Array(w*n);
const sun=readFileSync('Assets/Art/TongMon/TongMon_Shade.bytes');
const {nx,x0,y0,cell:step}=layout.grid;
function sunlight(x,y){
 const u=(x-x0)/step-.5,v=(y-y0)/step-.5;
 const i=floor(u),j=floor(v);
 let light=0;
 for(let b=-1;b<=2;b++)for(let a=-1;a<=2;a++){
  light+=(2-abs(u-i-a))*(2-abs(v-j-b))*sun[(j+b)*nx+i+a];
 }
 return light/16;
}
const bridgeAngle=42*PI/180, bx=cos(bridgeAngle), by=sin(bridgeAngle);
function onMillBridge(x,y){
 const u=x-54.5,v=y+49.3;
 return abs(u*bx+v*by)<2.6&&abs(v*bx-u*by)<1.3;
}
for(const {x,y,dx,dy,h,radius:r,level:z} of routes){
 if(z===11.6 && min(y,y+dy)-r < 42-1e-6)throw Error('The assembly terrace must stay unpaved');
 for(let j=floor((80-max(y,y+dy)-r)*s)-1;j<=(80-min(y,y+dy)+r)*s+1;j++){
  for(let i=floor((80+min(x,x+dx)-r)*2*s)-1;i<=(80+max(x,x+dx)+r)*2*s+1;i++){
   const u=(i+.5)/(2*s)-80,v=80-(j+.5)/s;
   const t=clamp(((u-x)*dx+(v-y)*dy)/(h*h));
   let d=r-hypot(u-x-dx*t,v-y-dy*t);
   // Follow the diagonal cliff at the north bridge, clear of the old
   // quarter-metre walking grid's staircase-shaped safety margin.
   if(z===7.2 && v>15 && u>22 && u<26)d=min(d,(u-v-7)*.7071);
   if(d<-.08)continue;
   // All Blender paving (even sand and dirt) is 4 cm above the grass.
   // Check exact extents too where fractions of a grid cell meet a bridge.
   const idx=cell(u,v);
   // The last cell of the broad avenue extends up to x=4.25 on the grid.
   const join=z===3.2 && abs(u)>=4.2 && abs(u)<4.25;
   // The world update raised the two exit tracks by 4 cm. Extend the
   // village stones over just these tracks, leaving the courtyards intact.
   const exitTrack=z===0 && abs(u)>=63 && abs(v+45)<=1.6 && heights.readInt16LE(idx*2)===4;
   if(wall[idx] || (!join && !exitTrack && heights.readInt16LE(idx*2)!==round(z*100)))continue;
   if(z===0&&(abs(u)<3.6||onMillBridge(u,v)))continue;
   if(z===3.2&&abs(u)<4.2)continue;
   if(z===7.2&&(abs(u)<4.6||(v<4&&u>=25.12&&u<=30.38)||
      (v>=17.6&&u>=26&&u<=31.2)||(u<-29&&v>=3.3)))continue;
   if(z===7.2&&abs(u+16.5)<1.34&&v>8.15&&v<9.64)continue;
   if(z===13.6&&abs(u)<31.54)continue;
   const k=i+w*j;
   if(d>verge[k]){verge[k]=d;tiers[k]=round(z*10)}
  }
 }
}
function route(x,y){return verge[floor((80+x)*2*s)+w*floor((80-y)*s)]}
engraveRoads(plan,verge,tiers,sunlight,noise,routes);
// The collision grid is deliberately wider than the mesh at doorsteps.
// Guide the shader to the last valid row of stone for the exposed grass
// between that row and the actual footing. Keep the walk mask unchanged.
function threshold(x,y,halfWidth){
 for(let i=ceil((x+80-halfWidth)*s-.5);i<=(x+80+halfWidth)*s-.5;i++){
  const first=floor((80-y)*s);
  for(let j=first;j<first+step*s;j++){
   const k=i*2+w*j;
   if(verge[k]>=0||verge[k+1]>=0)break;
   if(verge[k+w*step*s]>=0)plan.dot(i,j,[255,0,0],0);
  }
 }
}
for(const [x,,,footing] of doors)threshold(x,footing,doorHalfWidth);
for(const sign of [-1,1])threshold(4.18*sign,-62.96,.58);
threshold(-35,3.36,1.01);
plan.save('SectRoutes',true,true);

// The same geometry is projected obliquely into the world, from above onto
// the map, and with more headroom for the standalone battle camera.
// Leave the original continuous wall visible. Its ridge projects to v=5.07,
// the bottom of the front steps to v=5.22. Side landings stay on the east-west path.
const C={x:-16.5,y:3.50},rise=.64,halfX=5.83,halfY=4.40,cut=1.52;
const sideY=2.25-C.y, stepCount=6, southRun=1.20, northRun=1.74;
function oct(x,y){
 x=abs(x)-halfX;y=abs(y)-halfY;
 return max(x,y,(x+y+cut)*.70710678);
}
const pale=[209,205,188],jade=[57,91,90],coal=[38,54,62],ochre=[126,88,43],light=[237,212,146];
const gold=[193,149,75],ivory=[224,222,207];
function inlay(x,y){
 let a=atan2(y,x),r=hypot(x,y),t=mod(a+PI/8,PI/4)-PI/8;
 const u=r*sin(t),v=r*cos(t), sector=mod(round(a*4/PI),8);
 const g=sin(1.7*x+1.05*y);
 const shine=g*14+noise(floor(x*26),floor(y*26))*9;
 const gild=tint(gold,shine);
 // Jade-black and white fish with a narrow double-gold fillet.
 if(r<1.78){
  const d=hypot(x,y>=0?y-.89:y+.89);
  const dark=d<.24 ? y>0 : d<.89 ? y<0 : x<0;
  return dark?tint(coal,4*g):tint(ivory,3*g);
 }
 if(r<1.84||abs(r-1.95)<.033||abs(r-2.91)<.04||abs(r-3.04)<.026)return gild;
 if(v>2.055&&v<2.74&&abs(u)<.548){
  const i=floor((v-2.055)/.23);
  const trigram=[7,3,5,1,0,4,2,6][sector];
  if(mod(v-2.055,.23)<.162 && (((trigram>>i)&1)||abs(u)>.093))return gild;
 }
 // Opposing ruyi scrolls and teardrops frame the trigrams.
 if(r>3.11 && r<3.87){
  const h=abs(u);
  if(abs(v-3.28-.12*cos(6.6*h))<.041&&h<.91)return gild;
  if(abs(h-.11)+abs(v-3.61)*.65<.094||abs(h-1.23)+abs(v-3.18)*.79<.128)return gild;
  for(const [cx,cy,rad] of [[.42,3.43,.256],[.93,3.20,.20]]){
   const d=hypot(h-cx,v-cy),ang=mod(atan2(v-cy,h-cx)+PI*.68,tau);
   if(abs(d-rad*(1-ang/tau*.85))<.043 || d<.067)return gild;
  }
 }
}
function marble(x,y){
 let d=oct(x,y);
 if(d>-.13)return d>-.064?jade:light;
 if(d>-.25||abs(d+.36)<.029)return tint(jade,12*sin(x*3+y*4));
 if(d>-.48)return d>-.40?gold:pale;
 if(abs(abs(x)-4.75)+abs(abs(y)-(halfY-1.92))<.32)return gold;
 const pattern=inlay(x,y);
 if(pattern)return pattern;
 const u=mod(x+.64,1.28),v=mod(y+.64,1.28),k=noise(floor(x/1.28+.5),floor(y/1.28+.5));
 const vein=sin(9*x+3*y+2*sin(y*4+x*2))+sin(2*y-6*x);
 const inset=min(u,v)<.026?-16:min(u,v)<.065?6:0;
 return tint([205,202,188],(k-.5)*12+inset+vein*1.6+5*cos(x*.7)*cos(y*.6));
}
function ring(x,y){
 const r=hypot(x,y),n=floor(r/.39),l=round(tau*(n+.5)*.39/.87);
 const c=stone(atan2(y,x)/tau*l,r/.39,1);
 if(abs(r-8.14)<.062||abs(r-7.95)<.034)return [81,84,95];
 return c;
}

// Each world pixel stores the height of the visible face in alpha, to restore
// the same depth test as the Blender tiles. Other views only need opaque colour.
// Crop beds and koi garden on the pixel plan.
const plots=[
 [-41,-60.5,-30,-50.5,[144,196,77]],[-27,-60.5,-17,-50.5,[222,154,212]],
 [-14,-60,-8,-49,[223,225,162]],[18,-60.5,30,-50.5,[243,204,90]],
 [33,-60.5,44,-52,[95,200,128]]
];
const pond=layout.ponds.find(p=>p.name==='Ao Tạp Dịch');
function farmMap(x,y){
 if(y< -60.8||y> -48.6)return;
 const n=noise(floor(x*6),floor(y*6));
 if(x> -56.34&&x< -43.66&&y< -50.15){
  const d=hypot((x-pond.x)/pond.rx,(y-pond.y)/pond.ry);
   if(d>1.13)return;
  if(d>.94)return tint([136,150,124],n*49-22);
  return n>.97?[185,224,184]:tint([35,129,139],(n-.5)*19);
 }
 for(const [l,t,r,b,c] of plots){
  const dist=min(x-l,r-x,y-t,b-y);
  if(dist<-.25)continue;
  if(dist<.23)return tint([162,120,73],n*18-9);
  const row=mod(floor((x-l)*6),5),col=mod(floor((y-t)*6),5);
  return tint(row<2||col===0?[108,75,45]:col===1?c:[70,120,51],n*19-10);
 }
}
function render(mode){
 const world=mode==='world',trial=mode==='trial',mini=mode==='mini';
 const P=world?48:trial?34:6, sy=world?.5:trial?.635:1, sz=world?.8660254:trial?.81:0;
 const img=surface(world?816:trial?672:888,world?576:trial?378:876);
 if(mini)drawOverview(img,route,noise,farmMap);
 const cx=mini?345:img.w/2,cy=mini?(74-C.y)*P:trial?img.h*.54:img.h/2;
 function put(i,j,c,z){
  if(!world){img.dot(i,j,c);return}
  img.dot(i,j,c,32+60*z);
 }
 const elevation=z=>round(P*sz*z);
 const proj=(x,y,z)=>[round(cx+P*x),round(cy-P*sy*y)-elevation(z)];
 // Raked stone, sockets, recess and step faces.
 for(let j=0;j<img.h;j++)for(let i=0;i<img.w;i++){
  const x=(i+.5-cx)/P,y=(cy-j-.5)/(P*sy),r=hypot(x,y);
  if(trial){
   const lawn=abs(x)+abs(y)*.67>11.45 && abs(y)>1.12 && abs(x)>6.1;
   const u=round(abs(x)*4)/4,v=round(abs(y)*4)/4;
   let c=stone(x/.86,-y/.43);
   if(lawn){
    const n=noise(i,j);
    c=tint([138,163,82],(n-.5)*14+8*sin(x+y*3));
    if(u+.67*v<11.72||v<1.44)c=[229,219,190];
    for(let k=0;k<17;k++){
     const a=7+noise(k,2)*2.9,b=1.9+noise(18,k)*6;
     if(a+b*.67<12.1)continue;
     const dx=abs(x)-a,dy=abs(y)-b;
     const q=hypot(dx,dy*1.18),size=.36+.12*sin(9*k);
     if(hypot(dx-.12,dy*1.11+.2)<size)c=tint([74,92,53],n*16);
     if(q+.03*cos(atan2(dy,dx)*8)<size){
      const leaf=noise(i>>1,j>>1);
      c=q>size-.05?[46,71,44]:tint([65,103,50],22*cos(q*6)+leaf*33+24*sin(k+2)-21*dx);
      if(leaf>.83&&q<size-.1)c=tint(c,26);
     }
    }
   }
   img.dot(i,j,c);
  }
  if(abs(x)>8.48||abs(y)>8.46)continue;
  if(trial && r<8.24){
   const shadow=oct(x-.18,y+.23)<.04;
   put(i,j,tint(ring(x,y),shadow?-29:0),0);
  }
  const landing=trial?0:sideY;
  if(abs(x)>halfX){
   if(!trial&&abs(x)<halfX+1.77){
    const k=floor((abs(x)-halfX)/.253),z=rise*(7-k)/7;
    const localY=y-landing-z*sz/sy;
    if(abs(localY)<1.02){
     const u=mod(abs(x)-halfX,.253);
     const tread=u<.043?ivory:u>.203?[139,138,128]:[188,187,176];
     put(i,j,abs(localY)>.93?jade:tread,z);
    }else if(world&&localY<=-1.02&&y>=landing-1.02){
     const h=(y-landing+1.02)*sy/sz;
     put(i,j,h<.07?[79,82,80]:h>z-.06?jade:[148,147,138],h);
    }
   }
   continue;
  }
  const topY=y-elevation(rise)/(P*sy);
  if(oct(x,topY)<0){
   const byRail=abs(x)>1.31&&topY>halfY-.58||abs(topY-landing)>1.12&&abs(x)>halfX-.4;
   const shadow=byRail?clamp((oct(x,topY)+.65)*2.2):0;
   put(i,j,tint(marble(x,topY),-24*shadow),rise);
  }else if(sz>0){
   const front=-halfY+max(0,abs(x)-halfX+cut);
   const height=(y-front)*sy/sz;
   if(height>=-.02&&height<rise&&abs(x)<halfX){
    let side=height<.08?[75,79,76]:height<.13?jade:height<.18?[131,132,122]:
     height<.45?[165,163,153]:height<.53?jade:height<.57?gold:pale;
    if(mod(abs(x),.64)<.022&&height>.16&&height<.5)side=tint(side,-43);
    put(i,j,tint(side,abs(x)>halfX-cut?-14:0),max(0,height));
   }
  }
  // Matching stair flights on the four playable approaches. In the trial
  // camera the far rail runs uninterrupted, as in a tournament grandstand.
  if(trial&&y>0)continue;
  const south=abs(x)<1.33&&y<0, north=abs(x)<1.33&&y>0;
  if(south||north&&topY>=halfY){
   const run=(north?northRun:southRun)/stepCount;
   for(let k=0;k<stepCount;k++){
    const z=(k+1)*rise/stepCount;
    const start=(north?1:-1)*(halfY+(stepCount-k)*run);
    const outside=cy-round(P*sy*start)-elevation(z);
    const inside=cy-round(P*sy*(start+(north?-run:run)))-elevation(z);
    const l=min(inside,outside),h=max(inside,outside);
    if(j<l||j>=h+(north?0:elevation(z)-elevation(z-rise/stepCount)))continue;
    const e=abs(x);
    const c=e>1.26?jade:e>1.2?pale:e>1.13?gold:
      j>=h?[131,130,121]:j===l?ivory:j===h-1?[165,163,153]:[195,193,183];
    put(i,j,north&&e<1.13?(j===l?[146,144,132]:pale):c,z);
   }
  }
 }
 function column(x,y,base,h,w){
  const [a,b]=proj(x,y,base),wide=round(w*P/2),H=max(2,elevation(h));
  for(let j=-H;j<=0;j++){
   const t=-j/H,head=t>.88,bottom=t<.14;
   const half=round(wide*(head||bottom?1:.77));
   for(let k=-half;k<=half;k++){
    const u=k/max(1,half),shade=9-24*u*u-16*u;
    let c=t<.065||t>.96?gold:t<.16||t>.80?jade:[208,205,191];
    if(abs(k)===half||j===0||j===-H)c=[79,82,80];
    put(a+k,b+j,tint(c,shade),base+h*t);
   }
  }
 }
 function rail(p,q,posts){
  const [x0,y0]=p,[x1,y1]=q;
  const steps=ceil(hypot(x1-x0,y1-y0)*P*1.4);
  const along=t=>[x0+(x1-x0)*t,y0+(y1-y0)*t];
  for(let i=0;i<=steps;i++){
   const pos=along(i/steps),[a,b]=proj(...pos,rise);
   for(let j=0;j<=max(1,elevation(.54));j++){
    const f=j/max(1,elevation(.54));
    const c=f<.08?jade:f<.16?gold:f<.35?pale:f<.67?[146,146,138]:
     f<.8?[103,115,107]:f<.94?jade:[105,136,127];
    put(a,b-j,c,rise+.54*f);
   }
  }
  for(let k=0;k<=posts;k++)column(...along(k/posts),rise,.78,.23);
 }
 for(const side of [-1,1]){
  const X=x=>side*x;
  const end=halfY-.09, turn=halfY-1.56;
  rail([X(trial?0:1.3),end],[X(4.24),end],trial?5:3);
  rail([X(4.24),end],[X(5.72),turn],2);
  rail([X(5.72),turn],[X(5.72),trial?-turn:sideY+1.12],trial?6:3);
  if(!trial)rail([X(5.72),sideY-1.12],[X(5.72),-turn],1);
  rail([X(5.72),-turn],[X(4.24),-end],2);
  rail([X(4.24),-end],[X(1.3),-end],3);
 }
 img.save(world?'InnerDais':mini?'SectPlan':'InnerCourt',false,world);
}
for(const mode of process.argv.includes('--paths')?['mini']:['world','trial','mini'])render(mode);
