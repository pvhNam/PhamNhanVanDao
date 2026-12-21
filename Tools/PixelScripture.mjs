// Bế Môn Hoán Thế. This is a set of independent pixel-art layers. The spell
// moves them in the game, where the target, the cast direction and the floor are known.
import {readFileSync} from 'node:fs';
import {inflateRawSync} from 'node:zlib';
import {celestialKun,invocation} from './PixelKun.mjs';
const {sin,cos,PI,min,max,abs,sqrt,exp,round,floor}=Math, tau=PI*2;
const clamp=x=>min(1,max(0,x)), ease=x=>clamp(x)**2*(3-2*clamp(x));
const rnd=n=>{const x=sin(n*157.613+3.3)*43168.271;return x-floor(x)};
const glyphs=[
 [62,8,8,127,20,34,65], [8,10,47,42,42,74,63],
 [62,8,127,73,28,28,34], [8,42,76,28,42,73,24],
 [8,8,73,73,73,73,127], [62,34,54,42,54,35,69],
 [8,9,74,44,20,34,65], [94,20,72,22,63,8,8],
 [8,127,8,62,8,20,99], [8,62,8,127,20,34,93],
 [62,8,127,8,58,8,127],[28,20,28,20,28,34,65],
 [62,42,62,8,127,8,8], [8,28,42,73,28,8,28],
 [4,126,10,62,10,126,8],[8,42,28,127,28,42,8]
];
function glyph(p,x,y,k,col,size=1){
 const cell=glyphs[k%glyphs.length];
 for(let j=0;j<7;j++)for(let b=0;b<7;b++)
  if(cell[j]&(64>>b))p.rect(x+(b-3)*size,y+(j-3)*size,size,size,col);
}
function poly(p,c,...v){
 const points=[];
 for(let k=0;k<v.length;k+=2)points.push([v[k],v[k+1]]);
 p.poly(points,c);
}
export function scripture(stamp,hex,white,s,register,sounds){
 const [voidBlue,ink,navy,denim,bronze,ochre,gold,pale,jade,cyan,foam,blue,ice,amethyst,carbon,steel]=
 '070e21 071a30 0b3752 106075 7d4f31 c88330 f3c462 fff4ba 00ab94 16e2df b7fff1 2388f4 72deff 777af0 030611 507694'.split(' ').map(code=>hex('#'+code));
 const star=(p,x,y,r,hue=cyan,a=1)=>{
  p.glow(x,y,r*2.7,hue,.84*a);p.line(x-r*1.4,y,x+r*1.4,y,foam,a);
  p.line(x,y-r,x,y+r,white,a);p.circle(x,y,.29*r,white,a);
 };
 function arc(p,x,y,rx,ry,a,b,c,intensity=0){
  let last;const n=max(6,Math.ceil((b-a)*rx*.71));
  for(let i=0;i<=n;i++){
   const t=a+(b-a)*i/n,pt=[x+rx*cos(t),y+ry*sin(t)];
   if(i>0)p.line(...last,...pt,c);
   if(intensity>0 && i%2===0)p.glow(...pt,6,c,intensity);
   last=pt;
  }
 }
 function line(p,x,y,u,v,c=foam,r=4){
  p.glowLine(x,y,u,v,r,cyan,.88);p.line(x,y,u,v,c);
 }
 function trigram(p,x,y,angle,k,width,height){
  const a=cos(angle),b=sin(angle),bit=[7,0,1,2,4,6,5,3][k];
  for(let j=0;j<3;j++){
   const dy=(j-1)*height;
   for(const [u,v] of (bit&(4>>j))?[[-1,1]]:[[-1,-.24],[.24,1]]){
    const dot=v=>[x+a*width*v-b*dy,y+b*width*v+a*dy];
    p.beam(...dot(u),...dot(v),max(1.4,height*.5),j===1?white:pale);
   }
  }
 }
 const tiles=(key,w,h,n,fn)=>stamp('Scripture'+key,w*n,h*n,(p,i)=>fn(p,i,i/(n*n-1)),n);
 celestialKun(tiles,hex,star);
 invocation(tiles,hex,star,trigram);
 // Each plate has a brush-written central sign, a matching trigram and a gilt key border.
 tiles('Signs',88,88,3,(p,i)=>{
  const k=i%8;
  for(let j=0;j<86;j++){
   const side=j%4,t=2*rnd(j*3+i*613)-1,dist=31+rnd(j*31+i)*9;
   const [x,y]=[[dist,30*t],[-dist,30*t],[30*t,dist],[30*t,-dist]][side];
   p.circle(x,y,1+3*rnd(j+73),j%5?carbon:denim,.76);
   if(j%3===0)p.line(x,y,x*.7,y*.7,foam,.51);
  }
  p.rect(-32,-32,65,65,voidBlue);
  for(let r=31;r>=8;r-=3)p.disc(0,-4,r,denim,.05);
  for(let sign of [-1,1]){
   for(let r of [32,29]){
    p.line(-r,r*sign,r,r*sign,r===32?white:gold);
    p.line(r*sign,-r,r*sign,r,r===32?white:gold);
   }
   for(let b of [-1,1]){
    const xy=(x,y)=>[sign*x,b*y];
    p.polyline([xy(17,29),xy(17,25),xy(25,25),xy(25,19),xy(21,19),xy(21,22)],foam);
    p.glow(...xy(31,31),10,ice,1);
    p.circle(...xy(31,31),1.5,white);
   }
  }
  // Miniature silver paintings on ink, one object per gate.
  const path=(...v)=>{
   for(let n=2;n<v.length;n+=2) {
    const a=v[n-2],b=v[n-1]-5,c=v[n],d=v[n+1]-5;
    p.glowLine(a,b,c,d,3.7,ice,.43);
    p.line(a,b,c,d,white);
   }
  };
  p.glow(0,-6,25,jade,.34);
  for(let d=-1;d<=1;d+=2) {
   const stroke=(...v)=>path(...v.map((a,b)=>b%2?a:a*d));
   switch(k){
    case 0: // lotus on water
     stroke(0,14,4,9,6,-1,0,-17);
     stroke(0,14,10,7,14,-8,6,-3);
     stroke(3,13,13,12,21,2,13,3);
     stroke(0,14,9,16,16,15);
     break;
    case 1: // paired blades
     stroke(-10,10,10,-13,16,-15,14,-9,-8,11,-15,16,-16,14,-10,10);
     stroke(-14,4,-4,14);
     break;
    case 2: // folding fan
     stroke(0,14,19,-5,14,-10,6,-14,0,-13);
     for(let n=0;n<4;n++)stroke(0,14,6*n,-13+n*n*.83);
     stroke(0,14,3,17);
     break;
    case 3: // calabash
     stroke(0,-15,4,-15,3,-11,7,-7,7,-3,4,1,10,5,11,11,7,16,0,17);
     stroke(0,1,5,0,11,-2,16,3,20,1);
     stroke(1,0,3,6,1,11);
     break;
    case 4: // hanging bell
     stroke(0,-16,4,-14,4,-10,10,-5,11,7,16,12,0,12);
     stroke(0,-10,5,-10);
     stroke(0,12,3,14,2,16,0,17);
     stroke(0,2,4,6,10,1);
     break;
    case 5: // crane
     stroke(0,1,8,-8,20,-14,17,-4,11,3,4,5,0,12);
     stroke(4,5,11,-2,18,-10);
     stroke(1,10,5,17);
     if(d===1)stroke(0,6,-2,-2,-6,-10,-2,-15,5,-13,-1,-11,-3,-8,2,1);
     break;
    case 6: // zither
     stroke(7,-13,9,-9,6,0,9,12,7,15,0,15);
     stroke(0,-14,7,-13,5,-16,0,-16);
     stroke(0,-10,8,-9);
     stroke(0,11,9,12);
     for(let a of [1,4])stroke(a,-9,a,11);
     break;
    case 7: // jade flute and its knotted cord
     if(d===1){
      path(-17,10,12,-16,16,-12,-13,14,-17,10);
      for(let n=-6;n<=9;n+=3)p.circle(n,-n-6,1,pale);
     }
     stroke(-5,3,5,4,10,1,13,5,10,9,-2,6,0,13,5,16,11,14);
     break;
   }
  }
  trigram(p,0,19,0,k,8,2.5);
  p.rect(17,9,6,10,ochre);p.rect(18,10,4,8,bronze);p.line(19,11,19,15,pale);p.dot(20,16,white);
  star(p,30,14-k*5,2.4);star(p,-32,-17+k*5,3.4,ice);
  if(i===8)star(p,0,-8,12);
 });
 tiles('Seal',320,184,4,(p,i)=>{
  const t=i/16,theta=t*tau/8;
  const pt=(a,r)=>[r*cos(a),r*.51*sin(a)];
  p.ellipse(0,0,138,70,navy,.37);
  for(let j=0;j<56;j++){
   const a=j*tau/56-theta;
   p.line(...pt(a,111),...pt(a,j%7?114:121),j%7?cyan:pale);
   if(j%7===0)star(p,...pt(a,117),3.8,gold);
  }
  for(const [r,c,k] of [[26,cyan,.24],[61,ice,.18],[65,jade,0],[83,gold,0],[89,foam,.35],[108,cyan,.42],[122,gold,0],[129,ice,.38],[138,foam,.64]])
   arc(p,0,0,r,r*.51,0,tau,c,k);
  for(let j=0;j<8;j++){
   const a=theta+j*tau/8,v=pt(a,97);
   const b=j*tau/8-theta;
   const corners=[pt(b,86),pt(b+PI/4,40),pt(b+PI/2,86)];
   p.polyline(corners,ice);p.glow(...corners[0],10,cyan,.86);
   p.line(...pt(b,60),...pt(b+3*PI/4,60),denim);
   trigram(p,...v,Math.atan2(.51*cos(a),-sin(a)),j,9,3.6);
   arc(p,0,0,133,68,a,a+.53,cyan,.43);
   arc(p,0,0,76,38,b,b+.29,ice,.45);
  }
  for(let j=0;j<2;j++){
   const a=t*PI+j*PI;
   for(let n=1;n<44;n++){
    const r=44-n*.96,u=a+n*.115;
    p.circle(...pt(u,r),1.5+sin(n/43*PI)*1.65,j?pale:foam);
   }
  }
  for(let j=0;j<72;j++){
   const a=tau*rnd(j+56),r=139+11*rnd(j+901);
   const [x,y]=pt(a,r);p.dot(x,y-12*((rnd(j)+t)%1),ice);
  }
 });
 register({skill:s.id,family:'formation',name:s.fx,grid:4,w:320,h:184,x:160,y:92,duration:s.span});

 // Keep the supplied hand scroll pixel-for-pixel when rebuilding the effects.
 tiles('Roll',288,144,4,(p,i)=>{
  const t=i/16,phase=t*tau,n=17,step=11,h=33;
  const curve=j=>7*sin(j*.35+phase)+4*cos(j*.53-phase)+6*sin(j/n*PI);
  const left=-n*step/2,edge=x=>left+step*x;
  for(let j=0;j<n;j++){
   const x=edge(j),y=curve(j),z=curve(j+1);
   const c=(.5+.5*sin(phase+j*.44));
   poly(p,carbon,x-1,y-h-3,x+step,z-h-3,x+step,z+h+4,x-1,y+h+4);
   poly(p,j%2?navy:ink,x,y-h,x+step-1,z-h,x+step-1,z+h,x,y+h);
   p.line(x,y-h+2,x,y+h-2,j%3?denim:jade);
   p.line(x+step-2,z-h,x+step-2,z+h,denim);
   p.glowLine(x+step/2,y-h,x+step/2,y+h,step*1.35,cyan,.13+.23*c);
   for(let k of [-1,1]){
    const r=k*h;
    p.line(x,y+r,x+step,z+r,gold);
    p.line(x,y+r+2*k,x+step,z+r+2*k,bronze);
    p.circle(x+step/2,(y+z)/2+r-k*2,1,pale);
   }
   const rows=6;
   for(let r=0;r<rows;r++){
    const v=sin(phase+j*.63-r*.53);
    const sy=(y+z)/2+10*(r-(rows-1)*.5),sx=x+step/2;
    glyph(p,sx,sy,(3*r+j*5+r*j*7)%16,v>.63?white:v>.08?foam:v>-.67?cyan:jade);
    if(v>.64)p.glow(sx,sy,10,cyan,.54);
   }
  }
  for(const sign of [-1,1]){
   const j=sign===1?n:0,y=curve(j),x=edge(j)+sign*4;
   p.rect(x-4,y-h-6,9,h*2+13,ink);p.rect(x-2,y-h-6,4,h*2+12,denim);
   p.line(x-1,y-h-6,x-1,y+h+4,cyan);
   for(const b of [-1,1]){
    const at=y+h*b;
    for(let r of [0,7])p.rect(x-6,at+b*r-2,13,5,bronze);
    for(let r of [0,7])p.rect(x-5,at+b*r-1,11,2,gold);
    poly(p,gold,x-5,at+b*10,x,at+b*17,x+5,at+b*10);
    p.circle(x,at+b*6,2,cyan);p.glow(x,at+b*6,7,cyan,1.2);
   }
   {
    const pts=[[x,y+h+6],[x+sign*9,y+22],[x+sign*17,y+21+7*sin(phase)],[x+sign*23,y+33+7*cos(phase)]];
    p.polyline(pts,gold);p.circle(...pts[3],2,cyan);
    for(let l=-2;l<=2;l++)p.line(...pts[3],x+sign*27+l,pts[3][1]+8,l?ochre:pale);
   }
  }
  for(let j=0;j<5;j++){
   const u=(t+.2*j)%1;star(p,edge(u*n),curve(n*u)-h-1,2.6,ice,sin(PI*u));
  }
 });
 // Unroll right to left. A cell is one complete, fixed line, not a frame
 // index. Keep the ink still as the highlights move down the bamboo.
 const mask=inflateRawSync(readFileSync(new URL('./ScriptureLines.deflate',import.meta.url)));
 if(mask.length!==16*6*48*48)throw Error('Missing calligraphy');
 tiles('Wall',64,368,4,(p,i)=>{
  p.rect(-28,-171,56,342,voidBlue);p.rect(-25,-164,50,328,ink);
  p.glowLine(-18,-147,-18,147,16,jade,.16);
  for(const d of [-1,1]){
   p.line(27*d,-168,27*d,169,denim);
   p.line(25*d,-151,25*d,150,jade);
   p.rect(-28,d*161-6,56,13,navy);
   for(const y of [153,169]){
    p.line(-28,d*y,27,d*y,cyan);p.line(-28,d*(y-2),27,d*(y-2),denim);
   }
   p.circle(0,d*161,5,bronze);p.circle(0,d*161,3.2,gold);p.circle(-1,d*161-1,1.7,pale);
   p.glowLine(-19,d*170,19,d*170,11,cyan,.57);
  }
  for(let j=0;j<6;j++){
   const y0=(j-2.5)*50,col=i===8?pale:(i+j)%3?foam:cyan;
   p.glow(0,y0,25,i===8?gold:cyan,.15);
   for(let y=0;y<48;y++)for(let x=0;x<48;x++){
    const a=mask[((i*6+j)*48+y)*48+x]/255;
    if(a>.03)p.blend(x-24,y+y0-24,col,a);
   }
  }
 });
 // A loaded ink brush turning to dry bristles and flying drops at the tail.
 tiles('Sumi',240,240,5,(p,i,t)=>{
  const head=.18+ease(t*1.48)*tau*.99,tail=ease((t-.48)*1.65)*tau;
  for(let j=0;j<48;j++){
   const a=rnd(j+88),r=74+32*a;
   const pt=k=>{
    const d=r+5*sin(k*2.2)+3*cos(5*k+a)+2*sin(k*7+a*6);
    return [d*cos(k+.78),d*sin(k+.78)];
   };
   for(let k=tail+.13*rnd(j+4);k<head;k+=.057){
    if(j>33 && sin(k*13+j)>.7)continue;
    const w=clamp((head-k)*4)*clamp((k-tail)*.61+.24);
    p.beam(...pt(k),...pt(k+.061),(.85+3.5*(1-a))*w,j%14===0?steel:carbon,.95);
   }
   const u=head+rnd(j+32)*.33-.12;
   const xy=pt(u);
   p.circle(xy[0],xy[1],rnd(j+71)*3.5,carbon);
   if(j%3===0)p.glow(...pt(head),7,ice,.65);
  }
  for(let j=0;j<156;j++){
   const a=tau*rnd(j+13),r=55+60*rnd(j+87);
   if(a<tail || a>head)continue;
   p.circle(r*cos(a+.78),r*sin(a+.78),.4+2*rnd(j),j%7?carbon:foam);
  }
  arc(p,0,0,73,73,tail+.78,head+.78,foam,.24);
 });
 // Foaming crests split around the contact, skim the mirror and collapse in spray.
 tiles('Tide',400,160,5,(p,i,t)=>{
  const span=19+148*(1-(1-t)**2.55), lift=sin(PI*(.038+.96*sqrt(t)));
  for(let side of [-1,1]){
   for(let j=0;j<32;j++){
    const z=rnd(8*j+4),h=(12+57*z)*lift,crest=span*(.55+.40*rnd(j+928));
    const pt=u=>[side*(crest-(1-u)*(.25+.73*z)*span+18*sin(4*u)*lift),
      19+17*sin(j+side)-h*u**3+20*u**12];
    for(let n=0;n<25;n++){
     const u=n/25;
     if(n>19 && j%3===1)continue;
     const a=pt(u),b=pt(u+.04);
     p.beam(...a,...b,max(.5,(1.1-u)*3.5),j%3?blue:cyan,.54);
     if(j%2===0)p.line(...a,...b,j%4?foam:white,.8);
     if(j%6===0)p.glowLine(...a,...b,9,cyan,.26);
    }
    const [x,y]=pt(1);
    for(let n=0;n<5;n++){
     const w=rnd(7*j+n),k=side*(w-.22);
     const r=(13+24*t)*k;
     p.circle(x+r,y-lift*(13+11*w)*rnd(j*6+n)+t*13,1.6*z+.3,white,.88);
    }
    if(j%5===0)star(p,x,y,1+2*z,cyan);
   }
   p.glowLine(0,18,span*side,19,22,cyan,.27);
   for(let j=0;j<24;j++){
    const u=rnd(54+j),y=36*sin(j*2.33)*lift+11;
    p.line(side*span*u,y,side*(span*u+17*rnd(44+j)),y,j%3?foam:blue,.88);
   }
  }
  arc(p,0,0,span,span*.243,0,tau,ice,.47);
 });
 stamp('ScriptureQuill',112,26,p=>{
  p.glowLine(-40,0,45,0,10,cyan,1.2);
  poly(p,denim,-45,-3,16,-4,54,0,16,4,-45,3);
  poly(p,ice,-32,-2,25,-3,54,0,25,2,-32,1);
  p.line(-35,0,54,0,white);p.line(-30,-2,12,-2,foam);
  poly(p,gold,-22,0,-13,-6,-4,0,-13,6);
  p.circle(-14,0,2.6,jade);p.dot(-13,0,white);
  p.circle(-46,0,3.6,pale);star(p,-46,0,3.2);
 });
 stamp('ScriptureLink',160,16,p=>{
  for(let j=-79;j<80;j++){
   let k=sin((j+80)*PI/160);
   p.dot(j,0,white,.9*k);p.glow(j,0,5,cyan,.39*k);
   p.dot(j,2*sin(j*.13),ice,.81*k);
  }
 });
 stamp('ScriptureSpark',48,48,p=>star(p,0,0,12));
 // A mirrored mountain lake. Build the reflection from the very same ridgelines,
 // varying the length of the ripples with distance from the horizon.
 stamp('ScriptureSky',768,432,p=>{
  const blend=(a,b,t)=>{
   const k=clamp(t),ch=n=>round(((a>>>n)&255)*(1-k)+((b>>>n)&255)*k);
   return (255<<24)|(ch(16)<<16)|(ch(8)<<8)|ch(0);
  };
  const [night,violet,plum,lavender,fog,deep,teal,pearl]=
   '0a1243 34378a 9772bd c8a4e7 fcd7e7 09133e 008ad6 90dff8'.split(' ').map(hex);
  function noise(x,y){
   const u=floor(x),v=floor(y),a=ease(x-u),b=ease(y-v),n=u+v*773;
   return (rnd(n)*(1-a)+rnd(n+1)*a)*(1-b)+(rnd(n+773)*(1-a)+rnd(n+774)*a)*b;
  }
  const cloud=(x,y)=>noise(x,y)*.47+noise(2*x,2*y)*.28+noise(5*x,5*y)*.14+
                    noise(11*x,11*y)*.07+noise(24*x,24*y)*.04;
  const sea=-24,sky=new Int32Array(768*192);
  // Broken silhouettes and icy facets on three separate planes.
  const ranges=[0,1,2].map(k=>Array.from({length:768},(_,x)=>{
   const n=x+271*k,w=(x-384)/384;
   const cliff=7+12*abs(w)+max(0,1-abs(abs(w)-.64)*3)*13;
   return floor(sea-(cliff+18+59*cloud(n*.016,k+1)-31*abs(sin(n*.027))+
    10*(noise(n*.17,k)-.4)+6*rnd(n))*(1-.27*k));
  }));
  for(let x=0;x<768;x++){
   for(let y=-216;y<sea;y++){
    const a=x-384,t=(y+216)/192;
    const v=cloud(x*.013,(y+.33*a)*.021),b=cloud(.031*x,y*.039);
    const cloudLine=y+118+a*.29+38*sin(a*.012)+58*(v-.5);
    const glow=exp(-(cloudLine**2)/2500);
    const hue=blend(plum,pearl,ease(sin(x*.024)+v*2-1));
    let c=blend(night,violet,t+.21*(v-.5));
    c=blend(c,lavender,ease((t-.17)*1.36)*.82);
    c=blend(c,hue,glow*max(.05,v*1.38+b*.74-.51));
    c=blend(c,fog,.79*glow*ease((v*.67+b*.33-.42)*4.9));
    c=blend(c,fog,ease((t-.61)*4)*.83);
    const haze=exp(-((y+35)**2)/400);
    for(let k=0;k<3;k++){
     const d=y-ranges[k][x];
     if(d<0) continue;
     const u=min(767,max(0,x-round(d*.65)+round((b-.52)*20)));
     const edge=ranges[k][u]-ranges[k][min(767,u+5)];
     const shade=clamp((edge*.062+b*.67+.13+noise(u/4,y*.08)*.3)*(1-.44*clamp(d/45)));
     c=blend(deep,violet,floor(shade*4)*.22);
     c=blend(c,blue,ease((shade-.48)*2.6)*.79);
     c=blend(c,pearl,ease((shade+.24*exp(-.13*d)-.79)*4.9));
     c=blend(c,lavender,.245*(2-k)+.10*haze);
     if(d<2)c=blend(c,ice,.48);
    }
    c=blend(c,teal,.49*exp(-((y-sea)**2)/70));
    sky[x+768*(y+216)]=c;
    p.dot(a,y,c);
   }
  }
  for(let y=sea;y<216;y++){
   const r=y-sea,t=r/240;
   for(let x=0;x<768;x++){
    const v=noise(x/(8+32*t),r*1.34),b=noise(x*.024,r*.23);
    const u=floor(max(0,min(767,x+(v-.5)*(6+53*t))));
    const row=max(0,min(191,floor(191-r*.77+(v-.5)*(5+27*t))));
    let c=blend(sky[u+768*row],night,.56+.39*t);
    c=blend(c,teal,exp(-r*.045)*(.46+.42*v)+.14*sin(x*.012+t*1.7)+.11*b);
    if(v+b>.99)c=blend(c,amethyst,(v+b-1)*.27);
    if(v+b>1.55)c=blend(c,ice,.46*(1-.7*t));
    p.dot(x-384,y,c);
   }
  }
  for(let j=0;j<465;j++){
   const r=rnd(j+31)**2,x=768*rnd(773+j)-384,y=sea+r*218;
   p.line(x,y,x+(2+19*rnd(11*j))*(.43+r),y,j%4?ice:pale,(1-r)*rnd(13*j)*.91);
  }
  for(let j=0;j<3700;j++){
   const x=768*rnd(417+j)-384,y=432*rnd(335*j+21)-216;
   if(y>sea-42 && y<sea-4 && j%7)continue;
   if(j%53===0)star(p,x,y,.8+rnd(j)**3*3.5,j%3?blue:amethyst,.82);
   else if(j%9===0)p.glow(x,y,2+6*rnd(j),j%4?blue:amethyst,.79*rnd(j+6));
   else p.dot(x,y,j%6?ice:pale,.22+.71*rnd(j));
  }
 });
 // Ink thrown off a wet brush; the dark edges taper and separate into flecks.
 tiles('Ink',288,256,5,(p,i,t)=>{
  const sweep=ease(t*1.4),base=38,fade=1-ease((t-.43)/.57);
  for(let j=0;j<81;j++){
   const a=-PI+.19+rnd(j+4)*(PI-.38),r=(58+82*rnd(j*9+55)),k=rnd(j+634);
   const x=cos(a)*r,y=sin(a)*r;
   const lead=.08+.92*ease(t*1.62-k*.28);
   const w=(3+9*rnd(j+88))*fade;
   const pt=v=>[x*v+v*(1-v)*52*sin(a*4),base+y*v-13*v*v];
   for(let n=0;n<14;n++){
    const v=lead*n/14;
    const [b,c]=pt(v),[d,e]=pt(v+lead/14);
    if(n>=11 && k>.68)continue;
    p.beam(b,c,d,e,max(.55,w*(1-v)**1.55),k<.15?navy:carbon,fade);
    if(j%3===0)p.line(b+w*.35,c,d+w*.31,e,k<.45?foam:steel,fade*.69);
   }
   p.circle(...pt(min(1.11,lead*1.1)),2.6*k*fade,carbon,fade);
   p.circle(...pt(lead*1.18),1.3*k,ice,fade);
  }
  for(let j=0;j<75;j++){
   const a=j*tau/75,r=(.2+.8*rnd(j+66))*sweep,dx=r*cos(a)*123,dy=r*sin(a)*52-45*r;
   p.circle(dx,base+dy,1+9*rnd(j)*fade,carbon,fade);
   if(j%6===0)star(p,dx,base+dy,2.9,ice,fade);
  }
  p.glow(0,base,64,cyan,.26+.83*exp(-t*5));
  arc(p,0,base+20,127*sweep,46*sweep,PI*(1-t),PI*(2.54-t),cyan,.31*fade);
 });

 // Parallel golden brush hairs gather to a point, bending along a single wake.
 tiles('Brush',256,96,4,(p,i)=>{
  const phi=i/16*tau;
  for(let j=0;j<23;j++){
   const r=rnd(j*17);
   let x=-124,y=0;
   for(let m=1;m<=62;m++){
    const u=m/62,X=236*u-124,Y=(23*sin(u*4.4+phi*.29)+33*(r-.5)+9*cos(phi+u*7+r*4))*sin(PI*u);
    const k=clamp(u*2);
    if(j%4===0)p.glowLine(x,y,X,Y,8,gold,.31*k);
    p.line(x,y,X,Y,j%3===0?white:j%2?gold:pale,k*(.47+r*.53));
    x=X;y=Y;
   }
  }
  star(p,110,0,9,gold);
 });
 tiles('Flash',112,112,4,(p,i,t)=>{
  const g=1-t*.94;
  p.glow(0,0,51,ice,g);p.glow(0,0,28,white,g);
  for(let j=0;j<18;j++){
   const a=j*2.4,L=12+39*rnd(j+118);
   const tip=L*(1-(1-t)**3),start=tip*t;
   p.line(start*cos(a),start*sin(a),tip*cos(a),tip*sin(a),j%3?white:gold,g);
   p.circle(tip*cos(a),tip*sin(a),2.6*g,foam,g);
  }
  star(p,0,0,g*22,cyan,g);
 });
 // Shock front, rising column of broken slips, then an expanding turquoise wake.
 tiles('Rift',320,288,6,(p,i,t)=>{
  const fade=1-ease((t-.29)/.71),rise=1-(1-t)**4,y0=54;
  const hot=exp(-6*t);
  p.glow(0,y0,135,blue,1.97*fade);
  p.glow(0,y0,94,cyan,2.3*fade);
  p.glowLine(0,y0,0,y0-119*sin(PI*sqrt(t)),67,cyan,1.22*fade);
  for(let j=0;j<96;j++){
   const a=tau*rnd(j+3),v=rnd(131+j),l=.22+.76*rnd(j+7);
   const pt=u=>[cos(a)*l*148*u,y0+(sin(a)*65-127*v)*l*u+43*t*t];
   const [x,y]=pt(rise);
   if(j%3===0){
    p.glowLine(...pt(rise*t),x,y,5,ice,fade);
    p.line(...pt(rise*t),x,y,j%2?foam:cyan,fade);
   }
   p.circle(x,y,.9+1.54*v,j%5?foam:pale,.12+.88*fade);
  }
  for(let j=0;j<22;j++){
   const l=23+154*rnd(j+462),x=(rnd(j+531)-.5)*192;
   const k=(i+j)%6,r=4+8*hot,tip=y0-l*rise;
   if(i<17+k){
    const b=y0-(y0-tip)*(t*1.37);
    p.tri(x*rise*.52-r,b,x*rise,tip,x*rise*.52+r,b,j%3?ice:foam,fade);
    p.glowLine(x*rise,tip,x*rise*.52,b,10,cyan,.94*fade);
   }
  }
  for(let ring=0;ring<3;ring++){
   const life=clamp((t-ring*.061)*1.21),r=151*(1-(1-life)**3);
   if(r<2||life>=1)continue;
   for(let j=0;j<8;j++){
    const a=j*tau/8+life+ring;
    arc(p,0,y0,r,r*.38,a,a+.74*(1-life),ring===1?gold:ice,.56*fade);
   }
  }
  for(let j=0;j<90;j++){
   const x=280*(rnd(j)-.5)*rise,y=y0-(20+154*rnd(j+45))*sin(t*2.47+rnd(j)*.42);
   if(j%6===0 && t<.82)glyph(p,x,y,j,j%4?gold:foam);
   if(j%4===0)star(p,x,y,1+3*rnd(j+932),ice,fade);
   p.dot(x,y,white);
  }
  if(i<17)star(p,0,y0,66*hot,white,fade);
 });
 sounds[s.id]=score(s);
}
// Synthesise the paper sweep and a pentatonic shimmer above three descending
// bass strokes. Every onset is tied to the gameplay contact, not to frame rate.
function score(s){
 const rate=22050,frames=round(s.span*rate),b=Buffer.alloc(44+frames*2);
 b.write('RIFF');b.writeUInt32LE(b.length-8,4);b.write('WAVEfmt ',8);
 b.writeUInt32LE(16,16);b.writeUInt16LE(1,20);b.writeUInt16LE(1,22);
 b.writeUInt32LE(rate,24);b.writeUInt32LE(rate*2,28);
 b.writeUInt16LE(2,32);b.writeUInt16LE(16,34);b.write('data',36);b.writeUInt32LE(frames*2,40);
 let seed=273,low=0,rumble=0;
 for(let n=0;n<frames;n++){
  const t=n/rate;
  seed=(Math.imul(seed,1664525)+1013904223)>>>0;
  const noise=seed/2147483648-1;
  low+=.19*(noise-low);rumble+=.036*(low-rumble);
  let x=.042*sin(tau*73.42*t)*sin(PI*t/s.span)+.47*low*exp(-24*(t-.36)**2);
  for(let j=0;j<8;j++){
   const u=t-.14-.093*j;
   if(u<0) continue;
   const f=[440,587.33,659.25,880,987.77,1174.66,1318.51,1760][j];
   x+=(.061*sin(tau*u*f)+.023*sin(tau*u*f*2.02)+.11*noise*exp(-155*u))*exp(-4.93*u);
  }
  for(let j=0;j<3;j++){
   const d=t-s.contacts[j];
   if(d<0){
    const r=clamp(1+d/.59);
    x+=(rumble*1.15+.4*low+.06*sin(tau*(60*d+87*r*r)))*r*r;
   }else{
    x+=(.46+.19*j)*exp(-d*(8-j*1.55))*sin(tau*((70-j*14)*d+3.34*(1-exp(-20*d))));
    x+=(.4*noise*exp(-40*d)+low*.65*exp(-13*d)+rumble*1.65*exp(-6*d));
    x+=.08*sin(tau*(j===2?587.33:880)*d)*exp(-3.8*d);
   }
  }
  // Volley, dry brush and the roll of wooden slips. Cut the swell for an
  // instant before the thunderclap, leaving headroom for the descending kick.
  const [volley,ink,rift]=s.contacts;
  const dt=t-rift;
  // The call of the Kun bends up at the breach, then drops an octave on the dive.
  const leap=clamp((dt+2.99)/2.95);
  if(leap>0 && leap<1){
   const phase=tau*2.95*(108*leap+121*leap**2-88*leap**3)+.86*sin(tau*leap*4);
   x+=sin(PI*leap)*(.245*sin(phase)+.088*sin(2.008*phase)+.05*sin(3*phase)+.42*rumble);
   x+=.51*(noise+low)*exp(-192*(leap-.13)**2)+.35*rumble*exp(-122*(leap-.29)**2);
   x+=.31*(low+rumble)*smoothDive(leap);
  }
  const rush=t-volley+.39;
  if(rush>0 && rush<.39)
   x+=.37*(noise-low)*sin(PI*rush/.39)*(.5+.5*cos(tau*20*rush));
  x+=.49*(low-rumble)*exp(-20*(t-ink+.17)**2)*(.7+.3*sin(97*t));
  const clack=t-ink-.18;
  if(clack>0 && clack<.49){
   const phase=clack%.032;
   x+=exp(-182*phase)*(.26*noise+.22*sin(tau*871*phase));
  }
  if(dt<0)x*=1-.93*ease((dt+.115)/.059);
  else{
   x+=.65*exp(-5.4*dt)*sin(tau*(56*dt+2.7*(1-exp(-49*dt))));
   x+=.52*noise*exp(-75*dt)+.48*low*exp(-3.7*dt)+.81*rumble*sin(PI*min(dt/.88,1));
   x+=.092*sin(tau*146.83*dt)*exp(-3*dt);
  }
  b.writeInt16LE(round(28200*Math.tanh(x)*min(1,t*90,(s.span-t)*10)),44+n*2);
 }
 return b;
}
function smoothDive(t){return ease((t-.78)/.2)}
