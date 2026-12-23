// node Tools/PixelTrial.mjs <reviewed PixelFX checkout> --koi
// 64 exposures of one complete swimming stroke, nose at the top of the cell.
// All lengths are measured along the spine, so a turn cannot stretch the scales.
const {PI,sin,cos,sqrt,abs,min,max,round,floor,asin}=Math;
const clamp=(x,a=0,b=1)=>min(b,max(a,x));
const mix=(a,b,t)=>a+(b-a)*t;
const smooth=t=>clamp(t)**2*(3-2*clamp(t));
const step=(a,b,t)=>[mix(a[0],b[0],t),mix(a[1],b[1],t)];
const samples=(n,fn)=>Array.from({length:n+1},(_,i)=>fn(i/n));
const hull=[[0,3],[2,7],[6,11],[11,14],[18,16],[29,17],[37,17.5],[45,16.6],[58,13.5],[70,10],[81,6.8],[89,5.1],[94,4.5]];
function radius(s){
 for(let i=1;i<hull.length;i++){
  const [u,r]=hull[i-1],[v,h]=hull[i];
  if(s<=v)return mix(r,h,(s-u)/(v-u));
 }
 return 4.5;
}

function swim(p,phase,c,ice){
 const [ink,shade,deep,body,mid,sun,trim,edge,light,white,pupil,iris]=c;
 // Progressively delayed yaw along a constant-length articulated backbone.
 // The broad head barely rolls. The tail fin flexes after the tail stock reverses.
 const bones=[];
 let x=4,y=-68;
 for(let i=0;i<=147;i++){
  const u=i/143;
  const angle=-.53+1.26*u+(.094+.65*smooth((u-.13)/.76))*sin(phase-(ice?5.6:5.2)*u)
              +.17*smooth((u-.61)/.38)*sin(2*phase-8.4*u);
  const dx=sin(angle),dy=cos(angle);
  bones.push({x,y,dx,dy});x+=dx;y+=dy;
 }
 function at(s,v=0){
  const i=clamp(floor(s),0,146),a=bones[i],b=bones[i+1];
  const u=s-i;
  return [mix(a.x,b.x,u)+mix(a.dy,b.dy,u)*v,mix(a.y,b.y,u)-mix(a.dx,b.dx,u)*v];
 }
 function stroke(path,color,width=1){
  if(width<=1)p.polyline(path,color);
  else for(let i=1;i<path.length;i++)p.beam(...path[i-1],...path[i],width,color);
 }
 function curve(coords,color,width=1){
  const [a,b,c,d]=coords;
  stroke(samples(22,u=>{
   const v=1-u;
   return at(...a.map((z,i)=>v*v*v*z+3*v*v*u*b[i]+3*v*u*u*c[i]+u*u*u*d[i]));
  }),color,width);
 }
 // A folded membrane between two curved rays. Each ray has its own trailing tip.
 function fin(from,to,outer,inner,colors){
  const rib=v=>samples(34,u=>at(mix(from,to,u),mix(outer(u),inner(u),v)));
  let last=rib(0);
  for(const [v,color] of colors){
   const next=rib(v);
   p.poly([...last,...next.slice().reverse()],color);
   last=next;
  }
  stroke(rib(0),ink,1.8);stroke(rib(1),ink,1.5);
  stroke(rib(.074),edge);
 }
 const silk=[[.09,trim],[.27,light],[.43,edge],[.54,trim],[.72,sun],[.91,mid],[1,deep]];
 const fan=[[.12,sun],[.23,trim],[.45,mid],[.53,sun],[.74,body],[.91,mid],[1,shade]];
 const kick=sin(phase-4.75);
 for(const side of [-1,1]){
  const wave=sin(phase-4.1+side*.6);
  const width=19+side*3.5*wave+3*cos(2*phase-7);
  const end=139+3*side*kick;
  const tail=u=>side*((3+width*u)*u+6*sin(u*PI*1.6)+2.4*u*sin(phase-u*2))
                        +4*u*sin(phase-4-u);
  fin(84,end,u=>tail(u)+side*(2*(1-u)+12*sin(PI*u)**1.28),
      u=>tail(u)-side*8.5*sin(PI*u)**.76,silk);
  const point=u=>side*(3+6*u+4*u*sin(phase-3-u));
  fin(88,129+side*3*wave,u=>point(u)+side*6*sin(u*PI),
      u=>point(u)-side*5.5*sin(u*PI),fan);
  // Pelvic fins trail the large pectorals. The two fins scull in opposition.
  const sway=sin(phase-1.56+side*.64);
  const tip=side*(20+7*sway);
  fin(23,60+4*sway,u=>mix(12*side,tip,u)+side*(20+3*sway)*sin(u*PI)**.75,
      u=>mix(7*side,tip,u)+side*3*sin(PI*u),fan);
  fin(55,86,u=>side*(10+11*u+(11+3*wave)*sin(u*PI)),
      u=>side*(9+12*u-4*sin(u*PI)),silk);
 }
 // Orthogonally project each pixel to the nearest section of the body. The
 // scales follow the elliptical surface instead of a sliding texture.
 for(let py=-71;py<43;py++)for(let px=-57;px<=53;px++){
  let s=py+65;
  for(let iter=0;iter<4;iter++){
   const j=clamp(round(s),0,94),b=bones[j];
   s=j+(px-b.x)*b.dx+(py-b.y)*b.dy;
  }
  if(s<0||s>94)continue;
  const b=bones[round(s)],v=(px-b.x)*b.dy-(py-b.y)*b.dx;
  const r=radius(s),q=v/r,side=abs(q);
  if(side>1)continue;
  const roll=.09*sin(phase-s*.043);
  const crown=sqrt(1-q*q);
  const luminance=crown-.26*q+roll*q;
  let col=luminance<.42?shade:luminance<.72?deep:luminance<.97?body:mid;
  if(s>25&&s<89){
   const latitude=asin(q);
   const grid=latitude*2.32;
   const row=floor((s-25)/6.8);
   const local=grid+row*.5;
   const f=local-round(local);
   const lip=(s-25)/6.8-row+.41*(f*2)**2;
   if(lip>=.83&&lip<1.03)col=luminance>.94?edge:trim;
   else if(lip>=1.03&&lip<1.22)col=deep;
   else if(lip<.58&&abs(f)<.33)col=luminance>.93?mid:body;
   if(lip>.64&&lip<.85&&f<-.04&&f>-.31&&s<66)col=sun;
   if(q<-.68&&q>-.79)col=edge;
  }
  if(s<4+3*q*q)col=light;
  else if(s<21&&side>.7)col=edge;
  else if(s<23&&abs(q+.24)<.21)col=sun;
  if(r-abs(v)<1.5)col=ink;
  p.dot(px,py,col);
 }
 // Layer the dorsal sail over the scale rows. The long filaments catch light
 // separately from the tail and lag behind its sideways stroke.
 const lean=sin(phase-2.94);
 fin(32,77,u=>(-7+4*lean)*sin(PI*u)+4*lean*u,
     u=>(3+2*lean)*sin(PI*u)+4*lean*u,fan);
 for(const side of [-1,1]){
  const stream=side*(20+4.2*cos(phase-5+side));
  const points=[[84,side*2],[106,stream*1.13],[120,side*(26+5*kick)],[141+side*3*kick,stream-6*side]];
  curve(points,deep,2.5);curve(points,light);
  // Gilded gills and scalloped cheek plates.
  const plate=[[15,side*14],[23,side*10],[27,side*14],[29,side*3]];
  curve(plate,deep,4);curve(plate,edge,2);
  curve([[9,side*5],[13,side*9],[17,side*8],[20,side*14]],light,1.65);
  const [ex,ey]=at(10,side*9);
  p.circle(ex,ey,3.6,ink);p.circle(ex,ey,2.77,iris);
  p.circle(ex+.25,ey-.6,2.03,pupil);p.dot(ex-.73,ey-1.51,white);
  const reach=side*(22+2.8*sin(phase+side));
  const barb=[[2,side*4],[-5,side*19],[9,reach+side*6],[15,reach]];
  curve(barb,shade,2.3);curve(barb,edge);
  stroke([at(15,reach),at(17,reach-side*3)],light);
 }
 const crest=samples(27,u=>{
  const r=6.6*(1-.86*u),a=6.9*u-1.5;
  return at(19+r*sin(a),r*cos(a));
 });
 stroke(crest,shade,3.5);stroke(crest,edge,2);
 p.poly([at(18),at(23,-3),at(29),at(23,3)],light);
 p.poly([at(20),at(23,-1.7),at(26),at(23,1.7)],trim);
 stroke([at(2,-3),at(1),at(2,3)],shade);
 p.line(...at(6,-3),...at(6,1),white);
 // The renderer clips at the cell boundary. Detect bad poses at export time.
 const w=p.frame.w;
 if(p.frame.color.some((col,i)=>col&&(i%w<3||i%w>=w-3||i<3*w||i>=w*(w-3))))
  throw Error('Koi outside the cell at phase '+phase);
}

export function twinKoi(stamp,hex){
 const ramp=colors=>colors.split(' ').map(s=>hex('#'+s));
 const fire=ramp('46152a 781534 b51b2c e92c21 ff5133 ff8b28 ffb736 ffdf73 fff7c6 ffffff 170c24 ffc049');
 const ice=ramp('141d50 24428b 2857b5 3b8eea 7cb8ff 6ce9ff 9ef5ff d8f9ff fffdec ffffff 0c0b32 ffcb51');
 const count=8,size=184*count;
 stamp('KoiFire',size,size,(p,i)=>swim(p,2*PI*i/(count*count),fire,false),count);
 stamp('KoiIce',size,size,(p,i)=>swim(p,2*PI*i/(count*count),ice,true),count);
}
