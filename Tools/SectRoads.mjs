// Bake the three approaches and garden paths in the same 24 px/m projection
// as the arch bridges. The alpha channel carries the second pixel, not opacity.
const {abs,round,floor,min,max,hypot,atan2,cos,PI}=Math;
const mod=(x,n)=>x-n*floor(x/n);

// Worn village stone, court granite, pale inner limestone, shaded edges,
// carved blue stone, roof jade, brass, lichen and highlights.
const colours=[
 [158,161,153],[151,163,169],[165,176,179],[101,114,122],
 [85,107,121],[61,99,108],[178,145,89],[102,124,75],
 [187,186,175],[121,138,147],[129,136,121],[72,88,96],
 [112,150,149],[207,176,111]
];
function ink(group,tone=0){
 return group*16+max(1,min(15,8+round(tone)));
}

// An eight-petal lotus cut into a round stone. Draw it in plan space so
// the circle foreshortens exactly like the seal on the assembly terrace.
function lotus(x,y,tier){
 const r=hypot(x,y),outer=[33,37,42][tier];
 if(r>outer+1)return 0;
 const a=atan2(x,y),v=cos(8*a);
 const bevel=(x+y)/outer,scale=r/outer;
 if(r>outer)return ink(3,-1);
 if(r>outer-2)return ink(8,3*bevel);
 if(r>outer-5)return ink(4,1+bevel);
 if(r>outer-6)return ink(6,2*bevel);
 if(r>outer-7)return ink(3);
 const leaf=.42+.31*(1-Math.sqrt(.5-.5*v));
 const halo=.53+.18*(1-Math.sqrt(.5+.5*v));
 if(scale<.065)return ink(13,3);
 if(scale<.122)return ink(5,-2*bevel);
 if(scale<.165)return ink(6,3*bevel);
 if(scale<.205)return ink(9,-4);
 if(abs(scale-leaf)<.026)return ink(4,2*bevel);
 if(scale<leaf){
  if(scale<.59 && v>.945)return ink(6,2);
  return ink(12,1+bevel*2+v*2);
 }
 if(abs(scale-halo)<.022)return ink(6,1);
 if(scale<halo)return ink(8,-2+v);
 return ink(tier===0?0:2,1+bevel);
}

// Pairs of returning clouds interrupted by a diamond on every second kerbstone.
const fret=[
 '..............',
 '..######......',
 '..#....#..###.',
 '..#.##.#..#.#.',
 '..#..#.#..#...',
 '..####.####...',
 '..............'
];
function border(e,q,tier,noise){
 const joint=mod(q,24),f=noise(tier,floor(q/24))*3-1.5;
 if(e<1)return ink(11,-1);
 if(e===1 || e===6)return ink(9,-3);
 if(e<=5){
  if(joint===0)return ink(4);
  return ink(1,f+(e===2 || joint===23?4:0));
 }
 if(e===7 || e===16)return ink(4,-2);
 if(e===8 || e===15)return ink(tier?6:9,1);
 if(e===17)return ink(8,1);
 const h=abs(mod(q,48)-24),m=abs(e-11.5)+h*.68;
 if(m<1.6)return ink(13,4);
 if(m<2.65)return ink(6,1);
 if(m<3.7)return ink(5,-4);
 if(h>5 && h<=19 && fret[e-9][h-6]==='#')return ink(tier>0?12:9,2);
 return ink(5,1+f);
}

function flags(p,q,tier,side,noise){
 const width=side?19:31,height=side?6:11;
 const row=floor(q/height),v=mod(q,height);
 const shift=side?floor(noise(row,131)*13):mod(row,2)*15;
 const column=floor((p+shift)/width);
 // Move the ends of the village stones a few pixels without opening gaps.
 const chop=c=>side && tier===0 ? floor(noise(c,row+127)*8)-4 : 0;
 let col=column;
 if(p+shift<width*col+chop(col))col--;
 else if(p+shift>=width*(col+1)+chop(col+1))col++;
 const u=p+shift-width*col-chop(col);
 const right=width+chop(col+1)-chop(col)-u-1;
 const value=noise(col+107,row-115),grit=noise(p,q);
 const face=tier===3?8:tier;
 const seam=tier===0 && side?10:3;
 if(u===0 || v===0)return ink(seam,grit*2+(side?1:3));
 if(right===0 && (v===1 || v===height-1) && value>.45)return ink(seam,1);
 let shade=(value-.47)*(side?4.6:3.2);
 if(v===height-1 || u===1)shade+=grit>.09?3.5:1;
 else if(right===0 || v===1)shade-=2;
 else{
  shade+=noise(floor(p*.25),floor(q*.5))*1.4-.7;
  if(grit>.985)shade+=3;
  if(grit<.016)shade-=3;
 }
 return ink(face,shade);
}

// Use the actual lane centreline as the datum of each row near the fields,
// even under a side turn. The courses climb the bends with the verges.
function villageCourses(routes,w){
 const lift=new Int16Array(w);
 for(const {x,y,dx,dy,level,radius} of routes){
  if(level!==0 || radius!==1.01 || !dx)continue;
  for(let i=ceilPixel(x);i<ceilPixel(x+dx);i++){
   const u=((i+.5-w/2)/24-x)/dx;
   lift[i]=round(12*(y+u*dy+47.625));
  }
 }
 function ceilPixel(x){return Math.ceil(w/2+x*24-.5)}
 return lift;
}

function branch(p,q,d,tier,noise,lift){
 if(tier===0 && abs(p)<175 && abs(q+747)<46){
  // One continuous landing beneath all three portals of the south gate.
  if(d<.09)return ink(3,1);
  if(d<.17)return ink(8,1);
  return flags(p,q,0,false,noise);
 }
 const moss=noise(floor(p/4),floor(q/2));
 const grit=noise(p+55,q);
 if(!tier && d<.27){
  // Occasional creeping grass and small chipped corners near the cottages.
  if(d<.08 && moss>.76 && grit>.2)return 0;
  if((d<.13 && moss>.67) || (d<.19 && moss>.84 && grit>.53))
   return ink(7,grit*9-4);
 }
 if(d<.22){
  const joint=mod(p+q,20)===0;
  if(d<.052)return ink(tier?11:10,-2);
  if(joint || d>.168)return ink(tier?3:10,0);
  return ink(tier?1:0,d<.10?4:-1);
 }
 return flags(p,q-(tier===0 && q>-636 && q<-538?lift:0),tier,true,noise);
}

const avenues=[
 // first and last landing, half-width, centre of carved seal, side paths
 {from:-72,to:-41.44,half:3.6,seal:-68.75,arms:[[-47.625,1.01],[-55,1.1,1],[-62.25,3.75]]},
 {from:-36,to:-14.8,half:4.2,seal:-18.25,arms:[[-22.125,1.125],[-28.125,1.125,1]]},
 {from:-8,to:8.52,half:4.6,seal:-5.125,arms:[[2.25,1.5]]}
];

function avenue(p,q,y,tier,road,noise){
 const e=round(road.half*24)-1-(p<0?-p-1:p);
 // Return the two stone kerbs around the southern landing at the map edge.
 const end=q-road.from*12;
 if(tier===0 && end<9 && 2*end<=e){
  if(end===0)return ink(11,-3);
  if(end===1 || end===8)return ink(4,-1);
  if(end===2 || end===7)return ink(8,2);
  if(end===6)return ink(6,1);
  return ink(mod(p+14,28)===0?3:9,end-4);
 }
 if(e<18){
  let gap=Infinity;
  for(const [pos,radius,east] of road.arms){
   if(!east || p>0)gap=min(gap,abs(y-pos)-radius);
  }
  // Leave a break in the kerb where a side path joins the main paving.
  if(gap>.06){
   if(gap<.21)return ink(4,-1);
   if(gap<.29)return ink(6,3);
   return border(e,q,tier,noise);
  }
 }
 const stamp=lotus(p+.5,2*q+1-road.seal*24,tier);
 return stamp || flags(p,q,tier,false,noise);
}

export function engraveRoads(plan,verge,tiers,sunlight,noise,routes){
 const w=plan.w*2,h=plan.h;
 const lift=villageCourses(routes,w);
 // A reserved row outside the map holds the unlit sRGB palette.
 for(let i=1;i<colours.length*16;i++)
  plan.dot(i,h-1,colours[i>>4].map(c=>c+4*((i&15)-8)));
 for(let j=0;j<h;j++){
  const q=h/2-1-j,y=(q+.5)/12;
  const tier=avenues.findIndex(r=>y>=r.from && y<=r.to);
  const road=avenues[tier];
  const half=road?round(road.half*24):0;
  for(let i=0;i<w;i+=2){
   const p=i-w/2,k=j*w+i;
   if((p+1< -half || p>=half) && verge[k]<0 && verge[k+1]<0)continue;
   let level=-1;
   function pixel(offset){
    const u=p+offset;
    const main=u>=-half && u<half;
    const d=verge[k+offset];
    if(!main && d<0)return 0;
    const z=main?[0,32,72][tier]:tiers[k+offset];
    if(level!==-1 && level!==z)throw Error('Road spans two shelves at '+p+', '+q);
    level=z;
    return main?avenue(u,q,y,tier,road,noise):
     branch(u,q,d,z===0?0:z===32?1:z===72?2:3,noise,lift[i+offset]);
   }
   const left=pixel(0),right=pixel(1);
   if(left||right)plan.dot(i/2,j,[level,sunlight((p+1)/24,y),left],right);
  }
 }
}

