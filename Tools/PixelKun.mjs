// Original 2D animation for the great fish of the Northern Sea.
// A travelling stroke from the shoulders through the peduncle drives the flukes.
// All the plates, pleats, star marks and streamers follow their own local bones.
const {sin,cos,PI,sqrt,max,min,pow,floor}=Math,tau=2*PI;
const sat=t=>min(1,max(0,t)),smooth=t=>sat(t)**2*(3-2*sat(t));
function palette(hex,s){return s.split(' ').map(c=>hex('#'+c))}

// Front-view invocation. Forearms rise, the fingers fold around a pearl of
// ink, then the index and middle fingers meet as the book opens.
export function invocation(tiles,hex,star,trigram){
 const [ink,shadow,skin,honey,light,white,steel,blue,jade,cyan,amber,gold,cream]=
 palette(hex,'100e25 91423a f1a574 ffd0a4 ffe6c0 fffffe 233868 154fa2 0c98aa 51f6f8 b06a22 f5b73c fff1ac');
 tiles('Wheel',336,336,1,p=>{
  for(const r of [164,159,148,113,110,91,64,61]){
   p.ring(0,0,r,r===159?2:1,r===159||r===113?gold:cyan);
  }
  for(let j=0;j<8;j++){
   const a=j*PI/4;
   trigram(p,sin(a)*131,-cos(a)*131,a,j,18,7);
   const pos=(r,b)=>[sin(a+b)*r,-cos(a+b)*r];
   p.polyline([pos(110,0),pos(110,3*PI/4)],cyan);
   p.polyline([pos(115,PI/8),pos(158,PI/8)],gold);
   p.poly([pos(106,-.065),pos(121,0),pos(106,.065),pos(89,0)],cream);
   p.poly([pos(106,-.036),pos(113,0),pos(106,.036),pos(95,0)],blue);
   star(p,...pos(156,PI/8),4,gold);
   for(let k=0;k<18;k++)p.line(...pos(k%3?151:149,PI*k/72),...pos(156,PI*k/72),k%3?white:gold);
  }
 });
 tiles('Mudra',168,104,5,(p,i,t)=>{
  const join=smooth((t-.07)/.41),release=smooth((t-.73)/.28);
  const dx=3+33*(1-join)+22*release;
  const dy=7+27*(1-join)-6*sin(t*PI)+22*release;
  const lean=.84*(1-join)+.6*release;
  for(const d of [-1,1]){
   const pt=(x,y)=>[d*(dx+x*cos(lean)+y*sin(lean)),dy+y*cos(lean)-x*sin(lean)];
   const area=(col,...a)=>p.poly(a.map(v=>pt(...v)),col);
   const finger=(x,y,u,v,width)=>{
    p.beam(...pt(x,y),...pt(u,v),width+3,ink);
    p.beam(...pt(x,y),...pt(u,v),width,skin);
    p.beam(...pt(x-1,y),...pt(u-1,v),width-2,honey);
    p.line(...pt(x-2,y),...pt(u-2,v),light);
   };
   const shift=(1-join)*6;
   finger(6,4,5+shift,-28+shift,5);
   finger(0,3,0,-35,5);
   area(ink,[-4,-9],[8,-11],[19,-3],[17,10],[30,24],[14,37],[-5,10]);
   area(skin,[-2,-8],[8,-8],[16,-3],[14,9],[28,23],[14,33],[-3,10]);
   area(honey,[-2,-8],[8,-8],[14,-3],[10,10],[17,19],[10,19],[-3,8]);
   for(let j=0;j<2;j++){
    const a=9+6*j;
    finger(a+2,4+j*3,a+shift,-10+4*j-shift,5);
    p.line(...pt(a-2,-5+4*j-shift),...pt(a+2,-6+4*j-shift),shadow);
   }
   finger(-1,9,8,-1,6);
   p.line(...pt(-2,-19),...pt(1,-19),skin);
   const sleeve=(c,x,y,w)=>p.poly([[d*x,y],[d*(x+w),y-15],[d*83,37],[d*83,51],[d*min(x+4,75),51]],c);
   const cuff=dx+5,h=dy+21;
   sleeve(ink,cuff-5,h-2,22);sleeve(blue,cuff-1,h+2,19);
   sleeve(steel,cuff+7,h+7,18);sleeve(jade,cuff+12,h+13,17);
   for(const [n,c] of [[0,ink],[2,white],[6,steel],[9,gold],[11,cream],[13,amber]]){
    p.beam(d*(cuff-3+n),h+n*.7,d*(cuff+16+n),h-13+n*.7,4,c);
   }
   p.glow(...pt(0,-30),9,cyan,.47);
  }
  const flare=Math.exp(-280*(t-.49)**2);
  star(p,0,dy-35,2+11*flare,cyan,.34+flare);
  p.glow(0,dy-24,21+18*flare,cyan,.1+.72*flare);
 });
}
function bezier(points){
 const [a,b,c,d]=points,out=[];
 for(let i=0;i<=20;i++){
  const t=i/20,u=1-t;
  out.push(a.map((v,n)=>u*u*u*v+3*u*u*t*b[n]+3*u*t*t*c[n]+t*t*t*d[n]));
 }
 return out;
}
export function celestialKun(tiles,hex,star){
 const [ink,black,dark,deep,sea,azure,sky,glacier,pearl,white,umber,copper,amber,gold,wheat,cream,light]=
 palette(hex,'191533 081235 152656 234174 226a9f 38a4c7 82ddf2 b2e2ef efeee9 fffef3 733333 b46126 e8942b ffc34b ffe586 fff5c0 56fff4');
 function swim(p,cycle){
  const phase=tau*cycle;
  const tail=sin(phase-3.6),flap=sin(phase+.8);
  const spine=x=>{
   const r=sat((108-x)/241);
   // Delay the kick progressively along the backbone. The arch travels
   // through the belly before it reaches the tail, with little head motion.
   return (9*r+36*r*r)*sin(phase-r*5.65)+4*cos(phase+.9)*(1-r);
  };
  function at(x,y){
   const r=sat((-115-x)/61);
   return [x+r*(10+9*cos(phase-5.8)),y*(1-.16*r*(1+tail))+spine(x)-r*15*cos(phase-5.65)];
  }
  function line(points,col,w=1,bloom=0){
   for(let j=1;j<points.length;j++){
    const a=points[j-1],b=points[j];
    if(bloom)p.glowLine(...a,...b,bloom,col,.24);
    if(w>1)p.beam(...a,...b,w,col);else p.line(...a,...b,col);
   }
  }
  const shape=(col,...pts)=>p.poly(pts.map(v=>at(...v)),col);
  const band=(col,a,b)=>p.poly([...bezier(a),...bezier(b).reverse()].map(v=>at(...v)),col);
  const curve=(col,w,bloom,...pts)=>line(bezier(pts).map(v=>at(...v)),col,w,bloom);
  // A paired, forked tail with gold edging, two independent fans.
  for(const d of [-1,1]){
   const R=(x,y)=>[x,y*d];
   const a=[R(-111,7),R(-140,11),R(-149,64),R(-186,69)];
   const b=[R(-119,-3),R(-160,-6),R(-169,18),R(-186,69)];
   band(ink,a,b);
   band(sea,[R(-114,5),R(-143,10),R(-151,61),R(-183,66)],
    [R(-119,1),R(-163,1),R(-162,17),R(-183,66)]);
   for(let j=0;j<5;j++)curve([copper,gold,cream,azure,glacier][j],2,0,
    R(-116-j*3,4-j),R(-147-j*3,14-j*3),R(-146-j*6,51-j*4),R(-182,65));
   curve(wheat,2.4,6,...a);curve(white,1,0,...b);
   curve(cream,1,4,R(-124,5),R(-152,29),R(-162,4),R(-187,25+9*tail));
  }
  // Pelvic and dorsal sails, swept back from the ribs.
  shape(deep,[105,12],[43,68],[8,71+flap*13],[24,56],[39,25]);
  curve(glacier,2,4,[93,26],[66,38],[39,67],[9,71+flap*13]);
  shape(ink,[17,-29],[-5,-59],[-34,-73],[-61,-70],[-35,-59],[-29,-46],[-62,-17]);
  shape(amber,[12,-30],[-9,-57],[-34,-71],[-55,-70],[-26,-58],[-23,-39],[-52,-18]);
  shape(deep,[5,-31],[-14,-56],[-41,-68],[-20,-52],[-21,-35],[-47,-22]);
  curve(cream,2,6,[-59,-70],[-28,-75],[-10,-60],[14,-33]);
  // Elliptic sections: depth rises slowly behind the shoulders and meets a
  // broad, blunt forehead. The dark profile is readable even over the lake.
  const hull=[[-132,1,3],[-121,1,8],[-103,3,10],[-84,4,14],[-56,1,22],
   [-25,-2,31],[9,-3,39],[46,-4,46],[79,-3,49],[109,-3,48],[136,-4,43],[157,-3,34],[169,-2,24],[176,-3,12],[177,-2,4]];
  for(let j=1;j<hull.length;j++){
   const [x0,Y0,r0]=hull[j-1],[x1,Y1,r1]=hull[j];
   for(let x=x0;x<x1;x++){
    const t=(x-x0)/(x1-x0),y=Y0+(Y1-Y0)*t+spine(x),r=r0+(r1-r0)*t;
    const m=.16+.12*sin((x-55)*.026);
    const paint=(l,h,c)=>p.line(x,y+r*l,x,y+r*h,c);
    paint(-1,1,black);paint(-.965,.964,deep);
    paint(-.93,-.15,sea);paint(-.93,-.4,azure);
    paint(-.85,-.48,sky);paint(-.935,-.65,glacier);
    paint(-.98,-.87,wheat);
    paint(-.44+.08*sin(x/19),m,deep);
    paint(-.28+.1*sin(x/23),m-.09,dark);
    paint(m,.88,sky);paint(m+.07,.8,pearl);paint(m+.25,.76,white);
    paint(.87,.94,azure);paint(.96,1,wheat);
   }
  }
  // Luminous dorsal mantle, individual flowing veins in gold leaf.
  const mantle=[[-122,-3],[-13,-16],[83,-87],[171,-17]];
  band(amber,mantle,[[-122,-3],[-10,33],[82,-76],[171,-17]]);
  curve(cream,2,6,...mantle);
  for(let j=0;j<8;j++){
   const h=2.6*j,drift=3*sin(phase+j*.6);
   curve([white,wheat,gold,copper,cream,gold,wheat,white][j],j%3?1.5:2.7,j%2?0:4,
    [-118,h*.35-4],[12,-7+h*1.8+drift],[62,-89+h*.61],[171,-18+h*.45]);
  }
  curve(wheat,2,6,[-111,8],[-17,22],[93,-48],[170,-10]);
  curve(cream,1,3,[-88,10],[-23,31],[39,-8],[81,-1]);
  // Ribbed lower jaw, mouth line and the folded lip below it.
  for(let j=0;j<7;j++){
   const f=j/7;
   curve(j%2?azure:sea,1,0,[26+50*f,22+17*f],[75+15*f,46+3*f],[155,36+19*f],[174-9*f,0+20*f]);
  }
  curve(ink,3.3,0,[98,15],[130,11],[158,16],[175,-1]);
  curve(cream,1.7,3,[99,17],[141,14],[153,17],[174,2]);
  curve(dark,1.6,0,[100,16],[118,16],[128,23],[155,16]);
  // Golden brow, a clear dark socket, a luminous pupil and curling cheek lines.
  shape(black,[76,-15],[113,-3],[134,-8],[121,6],[103,10],[93,3]);
  curve(gold,3,5,[70,-17],[112,8],[130,-13],[151,-11]);
  curve(white,1,0,[75,-16],[102,-1],[131,-10],[146,-12]);
  curve(wheat,2,0,[123,5],[109,15],[89,12],[76,2]);
  p.ellipse(...at(112,2),9,6,black);
  p.ellipse(...at(112,2),6.3,4.6,light);p.circle(...at(113,1),3,deep);p.circle(...at(115,0),2.3,white);
  p.glow(...at(112,1),14,light,.6);
  curve(cream,2,3,[88,5],[77,-9],[76,17],[62,5]);
  curve(gold,2,0,[72,9],[63,11],[67,-2],[79,0]);
  curve(ink,2,0,[151,-24],[151,-24],[157,-23],[160,-20]);
  for(let j=0;j<95;j++){
   const x=(j*83)%200-77,y=-2-((j*23)%31)*sat((x+87)/135);
   if(x>75 && y>-12)continue;
   p.circle(...at(x,y),j%7?.54:1.4,j%5?white:wheat,.84);
  }
  // The near flipper banks forward as the tail kicks upward.
  const finA=[[70,11],[44,48+18*flap],[-1,68+28*flap],[-50+7*flap,61+29*flap]];
  const finB=[[34,4],[19,15+flap*8],[-2,43+22*flap],finA[3]];
  band(black,finA,finB);
  for(let j=0;j<7;j++){
   const mix=f=>finA.map((a,k)=>a.map((v,d)=>v+(finB[k][d]-v)*f));
   const a=mix(j/7+.03),b=mix((j+1)/7);
   band([gold,cream,azure,sea,deep,dark,sea][j],a,b);
   curve(j<2?wheat:sky,1,j<2?4:0,...a);
  }
  curve(white,2,5,...finA);
  curve(gold,2,0,...finB);
  // Streamers, tide motes, and moving glints are secondary to the silhouette.
  for(let d=0;d<3;d++){
   const off=sin(phase+d*.54);
   curve(d===1?gold:white,1,5,[67,-48],[-30,-46-7*d],[-61,-71+14*d+off*20],[-155,-35-8*d+off*21]);
   curve(d?glacier:cream,1,4,[39,29],[-24,22+d*8],[-44,55+off*23],[-109,29+off*13]);
  }
  for(let j=0;j<18;j++){
   const u=(j*.618+cycle)%1;
   const pt=at(145-306*u,-12-(1-u)*40-19*sin(u*PI*2+j));
   star(p,...pt,j%4?1.5:3,gold,.45+.5*sin(PI*u));
  }
 }
 tiles('Kun',400,288,5,(p,i)=>swim(p,i/25));
 // Elliptic shock fronts spread before the head appears. Splashes obey
 // gravity; separate jets on the far and near banks peak at different times.
 tiles('Surf',384,208,5,(p,i,t)=>{
  const random=n=>{const x=sin(19.31*n+.4)*74863;return x-floor(x)};
  const strength=sin(PI*(.015+t*.97))**.54;
  const y0=58;
  p.glowLine(-85,y0,85,y0,32,light,strength*.55);
  for(let j=0;j<5;j++){
   const u=(t*1.26+j*.2)%1,r=24+159*sqrt(u);
   for(let k=0;k<136;k++){
    const a=k/136*tau;
    if(sin(5*a+j*17+7*t)<-.43)continue;
    const pt=b=>[r*cos(b),y0+.16*r*sin(b)+1.6*sin(b*11+t*13)];
    p.line(...pt(a),...pt(a+.049),j%2?light:white,(1-u)*strength);
   }
  }
  for(const d of [-1,1])for(let k=0;k<30;k++){
   const seed=k*13+d*41;
   const v=(t-.088-.29*random(seed))/(.44+.19*random(seed+1));
   if(v<=0||v>=1) continue;
   const h=(50+85*random(seed+2))*(1-k/64);
   const x=23+49*random(seed+3),speed=39+66*random(seed+5);
   const pt=u=>[d*(x+u*speed),y0-4*h*u*(1-u)+6*sin(u*4+k)];
   const tip=pt(v),foot=pt(0),r=1-v;
   const base=u=>[d*(x+speed*u-28*r),y0-2.3*h*u*(1-u)];
   if(v<.72){
    p.poly([foot,pt(v*.34),pt(v*.74),tip,base(v*.6),base(.01)],k%2?azure:sea,r*.92);
    p.poly([foot,pt(v*.51),tip,base(v*.27)],sky,r);
    p.glowLine(...tip,...pt(v*.71),6,light,.63*r);
   }
   for(let l=0;l<6;l++){
    const u=max(0,v-l*.025);
    p.circle(...pt(u),max(.8,4*r-l*.3),l<2?white:glacier,r);
   }
  }
  for(let j=0;j<162;j++){
   const v=(t-.06-.45*random(j))/(.36+.13*random(j+4));
   if(v<0||v>1)continue;
   const x=(2*random(j+16)-1)*(83+v*91);
   const y=y0-4*(14+121*random(j+5))*v*(1-v);
   p.circle(x,y,1.9-.8*v,j%4?white:light);
   if(j%7===0)p.glow(x,y,9,light,.67);
  }
 });
 // Atlas cells are in the Kun's local axes. Project the water plane into
 // this frame so the surface stays horizontal as the animal pitches up.
 tiles('Breach',400,288,5,(p,i,t)=>{
  swim(p,.1+.865*t);
  const a=(54-42*smooth(t))*PI/180;
  const level=-178+320*t*(1.2-.2*t);
  for(let y=0;y<p.h;y++)for(let x=0;x<p.w;x++){
   const n=x+y*p.w;
   if(!p.C[n]&&!p.L[n])continue;
   const along=(x-200)*cos(a)+(y-144)*sin(a);
   const depth=(y-144)*cos(a)-(x-200)*sin(a)-level+
    1.45*sin(along*.31+24*t)+1.15*sin(along*.105-41*t);
   if(depth< -2)continue;
   const solid=p.C[n];
   p.C[n]=p.L[n]=0;
   if(!solid||depth>67)continue;
   if(depth<=1.5){p.put(x,y,white);p.add(x,y,light,.6);continue}
   const caustic=sin(along*.056+depth*.72-15*t);
   p.blendPx(x,y,caustic>.74?sky:depth<18?azure:deep,.84*(1-depth/67));
   if(depth<9)p.add(x,y,light,.87*(1-depth/9));
  }
 });
}
