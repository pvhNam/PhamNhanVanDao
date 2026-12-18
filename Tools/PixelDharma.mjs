// Two simultaneous PixelFX layers, in separate coordinate spaces. The caster owns the
// six-armed guardian, the first marked point owns the descending palm. Contact = cell 32.
const tau=2*Math.PI, {sin,cos,exp,round}=Math;
const sat=t=>Math.max(0,Math.min(1,t));
function ease(t){t=sat(t);return t*t*(3-2*t)}
function stroke(p,xy,color,width=1,alpha=1){
 for(let n=2;n<xy.length;n+=2)p.beam(xy[n-2],xy[n-1],xy[n],xy[n+1],width,color,alpha);
}
function shape(p,c,...pts){
 const a=[];
 for(let i=0;i<pts.length;i+=2)a.push([pts[i],pts[i+1]]);
 p.poly(a,c);
}
function orbit(p,y,rx,ry,c,k=1,a=0,b=tau){
 let last;
 for(let i=0;i<=80;i++){
  const u=a+(b-a)*i/80,x=rx*cos(u),v=y+ry*sin(u);
  if(last)p.line(...last,x,v,c,k);
  last=[x,v];
 }
}
export function dharma(stamp,hex,white){
 const [ink,deep,jade,sea,mint,wine,bronze,ochre,amber,gold,ivory,flame]=
  '161329 212442 125265 16948a 8affdf 542039 9e4223 cd691c fba931 ffda68 fff7bc ff8620'.split(' ').map(x=>hex('#'+x));
 function jewel(p,x,y,r){
  for(const [w,c] of [[r+2,wine],[r+1,gold],[r,jade],[r*.67,mint]])
   shape(p,c,x,y-w*1.5,x+w,y,x,y+w*1.5,x-w,y);
  p.line(x-1,y,x,y-r*.9,white);p.glow(x,y,r*2,mint,.65);
 }
 function wheel(p,t){
  const a=t*.017;
  p.glow(0,99,104,flame,.39);
  p.circle(0,99,81,bronze,.31);
  for(const r of [55,60,71,80,84]){
   p.ring(0,99,r,r===71?2:1,r===80?amber:gold);
   p.glowRing(0,99,r,4,flame,.38);
  }
  for(let i=0;i<24;i++){
   const b=a+i*tau/24;
   const pt=(r,u=0)=>[r*sin(b+u),99-r*cos(b+u)];
   const high=i%2===0;
   const tip=high?93:85;
   p.poly([pt(52),pt(71,-.12),pt(tip),pt(71,.12)],high?amber:bronze,.57);
   p.polyline([pt(56),pt(71,-.12),pt(tip),pt(71,.12),pt(56)],gold);
   p.polyline([pt(66),pt(74,-.052),pt(tip-3),pt(74,.052),pt(66)],ivory);
   p.line(...pt(70),...pt(tip-4),white);
   p.glow(...pt(tip-1),6,amber,.82);
   const u=i*tau/24-a*1.75;
   p.arc(0,99,63,2,u,u+.16,ivory);
   p.circle(64*sin(u),99-64*cos(u),1,mint);
  }
 }
 // Far hands, offset in time so that each pair unfurls from a different shoulder.
 function attendant(p,x,y,flip,angle){
  p.place(x,y,flip,angle);
  p.glow(0,-8,24,amber,.6);
  shape(p,ink,-8,12,-13,-4,-18,-12,-14,-14,-8,-9,-10,-26,-5,-27,-4,-33,1,-33,3,-28,7,-28,7,-21,12,-21,11,-1,6,12);
  for(let i=0;i<4;i++){
   const xx=-7+i*5,h=[24,31,26,19][i];
   p.beam(xx,-3,xx+(i-1),-h,4,ochre);
   p.beam(xx-1,-10,xx-1+(i-1),-h,2,gold);
   p.dot(xx-1+(i-1),-h,white);
   p.line(xx-1,-h+6,xx+1,-h+5,bronze);
  }
  shape(p,ochre,-7,9,-11,0,-16,-11,-13,-12,-6,-5,9,-9,10,-1,5,11);
  shape(p,gold,-6,6,-15,-11,-10,-7,-6,-4,7,-8,3,3);
  p.ring(0,-2,4,1,ivory);p.glow(0,-2,7,gold,.93);
  p.beam(-8,9,7,9,6,wine);p.beam(-8,8,7,8,3,gold);
  p.beam(-9,12,8,12,2,amber); jewel(p,0,10,2);
 }
 function helm(p,t){
  // One side of the face and shoulder, reflected across the centre seam.
  shape(p,ink,-1,158,-1,72,24,51,29,76,43,62,38,87,53,82,44,109,57,128,46,160);
  shape(p,jade,8,121,32,78,39,71,29,96,46,88,34,112,43,133,20,149);
  stroke(p,[26,113,37,95,33,114],mint);
  shape(p,bronze,-1,126,-1,91,18,94,19,112,30,120,9,148);
  shape(p,ochre,0,123,0,108,13,107,9,122,0,133);
  shape(p,wine,-1,115,-1,58,23,65,22,81,29,77,28,94,19,100,13,109,4,115);
  shape(p,amber,-1,112,-1,63,20,67,19,84,25,81,26,91,17,98,11,106,4,112);
  shape(p,ochre,2,111,12,103,13,95,7,91,19,82,22,92,17,98,11,106);
  shape(p,ivory,-1,70,15,70,10,77,3,84,-1,81);
  shape(p,gold,2,87,15,87,10,93,4,95);
  shape(p,bronze,0,87,4,95,0,96);
  stroke(p,[0,101,4,100,8,101],wine,1.6);
  p.line(0,104,4,104,gold);
  shape(p,ink,2,83,8,78,19,74,16,79,5,84);
  shape(p,wine,3,86,18,80,14,87,7,88);
  const eye=ease((t-14)/5);
  if(eye>0){
   shape(p,white,4,86,16,82,12,83+4*eye,7,86+eye);
   p.glowLine(6,86,16,83,5,mint,eye*1.4);
   p.glowLine(14,84,18+14*eye,82,2,gold,eye*.75);
  }
  p.ring(24,99,5,2,gold);p.line(24,103,24,112,amber);p.circle(24,110,2,ivory);
  // Tiered, flame-shaped crown.
  shape(p,ink,-1,73,-1,17,10,37,15,29,19,50,38,36,34,55,27,64,38,60,21,78,14,71);
  shape(p,ochre,-1,68,-1,21,9,42,14,34,17,53,35,41,31,54,21,66,32,63,19,74,11,68);
  shape(p,gold,-1,69,-1,22,7,43,4,56,14,37,13,58,33,44,20,64,8,68);
  shape(p,jade,0,61,0,30,5,46,3,56,11,48,9,63,26,51,17,65);
  stroke(p,[0,22,7,43,13,37,17,53,34,42,30,54],ivory);
  stroke(p,[0,67,13,65,21,70,30,63],ivory,2);
  jewel(p,0,61,7);p.line(0,74,0,79,ivory);
  shape(p,ink,0,207,0,137,28,111,49,122,56,150,44,184,23,205);
  shape(p,jade,1,182,8,138,32,119,51,144,40,183,17,198);
  for(let i=0;i<4;i++){
   const y=137+i*12;
   shape(p,deep,3,y,42,y-9,36,y+3,4,y+15);
   stroke(p,[2,y+12,17,y+4,37,y,44,y-9],amber,2);
   stroke(p,[8,y+5,16,y,29,y-3],sea,2);
  }
  shape(p,wine,8,148,19,119,41,105,55,111,72,103,64,129,51,144);
  shape(p,amber,10,145,22,120,41,108,56,114,69,107,61,127,49,139);
  shape(p,ochre,15,143,27,122,40,114,53,119,65,113,54,131,38,142);
  shape(p,deep,23,137,39,117,54,122,59,119,51,130,37,136);
  stroke(p,[11,143,25,119,41,109,55,115,68,109],ivory,2);
  stroke(p,[26,135,39,121,48,124,42,129,39,126],gold,2);
  jewel(p,38,127,3);
 }

 function avatar(p,t){
  const form=ease(t/11),slam=ease((t-26)/6),fade=ease((t-35)/13);
  const lift=round((1-form)*67+slam*8-3*sin(.22*t)-fade*12);
  p.place(128,224);
  p.fade=1-ease((t-39)/9);
  const size=20+50*ease(t/9);
  p.glowLine(-31,0,31,0,30,gold,.45);
  for(let r of [size*.74,size,size+3])orbit(p,0,r,r*.218,ivory);
  for(let i=0;i<12;i++){
   const a=t*.06+i*tau/12,x=cos(a)*size,y=sin(a)*size*.218;
   p.glow(x,y,7,amber,.92);p.circle(x,y,1.6,ivory);
  }
  if(t<2)return;
  p.fade=form*(1-fade);
  p.place(128,lift);
  wheel(p,t);
  for(const sign of [1,-1]){
   const flip=sign<0;
   for(let j=0;j<2;j++){
    const open=ease((t-3-j*3)/12);
    const x=round(39+open*(j?63:39)-7*slam+2*sin(t*.18));
    const y=round(155-open*(j?19:87)+slam*15+3*cos(.25*t+j));
    p.place(128,lift,flip);
    const arm=[34,131, x-12,y+34,x,y+7];
    for(const [w,c] of [[27,ink],[23,bronze],[18,ochre],[12,amber]])stroke(p,arm,c,w);
    stroke(p,[x-20,y+28,x-7,y+33,x+1,y+13],gold,2.2);
    p.circle(x-12,y+34,9,deep);p.ring(x-12,y+34,10,2,amber);
    jewel(p,x-12,y+34,3);
    attendant(p,128+sign*x,y+lift,flip,sign*(j?.41:-.14));
   }
  }
  p.place(128,lift);
  p.glow(0,140,67,flame,.38);
  for(const flip of [true,false]){
   p.place(128,lift,flip);
   helm(p,t);
   // Embroidered streams of cloud around the waist.
   for(let k=0;k<3;k++){
    let path=[];
    for(let x=0;x<=91;x+=3)path.push(x,201-k*8-x*.29+sin(x*.091+t*.2+k)*7);
    stroke(p,path,[deep,jade,ochre][k],7-k);
    stroke(p,path,[mint,amber,ivory][k],1.7);
   }
  }
  const join=ease((t-6)/11);
  const dx=round(39-join*33+slam*14),dy=round(168-join*21+slam*29);
  for(const sign of [-1,1]){
   const flip=sign<0;p.place(128,lift,flip);
   const arm=[51,140,47,169,dx+4,dy+5];
   for(const [w,c] of [[27,ink],[23,ochre],[18,amber],[12,wine],[9,jade]])stroke(p,arm,c,w);
   const d=dx+12;
   shape(p,wine,d-4,dy-6,d+14,dy+1,d+19,dy+9,d+7,dy+21,d-12,dy+15);
   shape(p,amber,d-4,dy-4,d+13,dy+2,d+16,dy+9,d+6,dy+18,d-10,dy+13);
   shape(p,deep,d,dy+1,d+10,dy+4,d+11,dy+11,d+5,dy+16,d-4,dy+11);
   jewel(p,d+4,dy+8,3);
   p.place(128+sign*dx,dy+lift,flip,sign*(slam*1.78-(1-join)*.8));
   shape(p,wine,-6,4,-6,-27,-4,-36,1,-34,8,-11,13,-16,14,-9,8,6);
   shape(p,amber,-5,3,-5,-26,-3,-33,0,-31,7,-6,11,-13,12,-9,7,3);
   shape(p,ivory,-5,1,-5,-25,-3,-32,-1,-12,3,-5);
   p.line(-1,-27,3,-12,ochre);p.line(-3,-20,0,-9,gold);
  }
  p.place(128,lift);
  const charge=ease((t-12)/10)*(1-slam);
  p.glow(0,135,38,gold,.92*charge);
  p.glowLine(-45*charge,137,45*charge,137,3,ivory,charge);
  p.glowLine(0,96,0,190,4,gold,charge);
  p.glowRing(0,137,12+5*sin(t*.48),4,mint,charge);
  for(let i=0;i<78;i++){
   const u=(i*61+t*(2+i%4))%195;
   const x=sin(i*1.76)*99+9*sin(u*.06+i),y=219-u;
   p.line(x,y,x+1,y+1+i%4,i%3?ivory:mint);
   p.glow(x,y,4,amber,.56);
  }
 }
 function seal(p,t){
  const r=104*(.25+.75*ease(t/11));
  p.glowLine(-50,0,50,0,56,flame,.24);
  p.ellipse(0,0,r,r*.48,wine,.13);
  for(const w of [.56,.77,.82,1,1.024]){
   orbit(p,0,r*w,r*w*.48,amber);
   orbit(p,-1,r*w,r*w*.48,ivory);
  }
  for(let i=0;i<12;i++){
   const a=i*tau/12+.043*t;
   const pt=(f,offset=0)=>[cos(a+offset)*f*r,sin(a+offset)*f*r*.48];
   p.polyline([pt(.16),pt(.52,-.245),pt(.75),pt(.52,.245),pt(.16)],gold);
   p.polyline([pt(.46),pt(.57,.09),pt(.69),pt(.57,-.09),pt(.46)],ivory);
   p.line(...pt(.82),...pt(1),ivory);
   for(let j=0;j<3;j++){
    const u=.85+j*.056;
    p.line(...pt(u,.08),...pt(u,j%2?.26:.43),gold);
   }
   p.glow(...pt(.99),7,flame,.96);
   p.circle(...pt(.99),1.8,white);
  }
 }
 function rock(p,x,y,w){
  shape(p,ink,x-w,y,x-w*.6,y-w,x+w*.7,y-w*.8,x+w,y,x+w*.3,y+w,x-w*.7,y+w*.65);
  shape(p,bronze,x-w,y,x-w*.6,y-w,x+w*.7,y-w*.8,x-w*.3,y+w*.15);
  p.line(x-w*.6,y-w,x+w*.45,y-w*.8,gold);
 }
 // A larger, open hand. The fingers descend in succession as the wrist turns.
 function heavenly(p,t){
  const hit=t-32,drop=sat((t-20)/12)**2.8;
  const y=round(149-12*sin(ease((t-4)/14)*Math.PI)+drop*59+Math.max(0,hit)*2);
  p.fade=ease((t-2)/9)*(1-ease(hit/6));
  p.place(128,y);
  p.glow(0,-78,114,flame,.62);
  for(let i=-6;i<=6;i++){
   const x=13*i,j=13*sin(t*.72+i);
   p.glowLine(x,-48,x*1.18,-y+22+j,9,flame,.75);
   p.line(x,-40,x*1.18,-y+22+j,ivory,.64);
  }
  for(const sign of [-1,1]){
   const x=sign*95;
   const path=[x,-y+18,x+12*sin(t),-y+42,x-sign*6,-y+73,x+14*cos(t*.8),-y+96,x-sign*11,-y+111];
   stroke(p,path,flame,5);stroke(p,path,ivory,2);
  }
  // Antique gold knuckles, jade nails, and an engraved palm wheel.
  for(let n=0;n<4;n++){
   const x=-46+28*n,x1=x*(1.17-.14*drop),end=[-25,-1,-7,-20][n]+round(sin(.25*t+n)*3*(1-drop));
   for(const [w,c] of [[30,gold],[27,wine],[24,ochre],[19,amber],[11,gold]])
    p.beam(x,-77,x1,end-11,w,c);
   for(let j=0;j<2;j++){
    const h=end-24-j*13;
    stroke(p,[x1-8,h-2,x1+1,h+1,x1+9,h-2],bronze,2);
    p.line(x1-5,h,x1+3,h+2,ivory);
   }
   stroke(p,[x-8,-58,x1-8,end-10,x1-4,end-5],ivory,2);
   shape(p,ivory,x1-6,end-15,x1+6,end-15,x1+4,end-6,x1,end-3,x1-5,end-7);
  }
  for(const [w,c] of [[32,gold],[28,wine],[24,ochre],[19,amber],[10,gold]])
   stroke(p,[27,-96,61,-76,74,-47],c,w);
  stroke(p,[53,-57,64,-60,74,-64],bronze,2);
  stroke(p,[57,-89,71,-74,84,-47],ivory,2);
  shape(p,wine,-59,-60,-61,-89,-41,-123,31,-126,57,-94,44,-59,14,-51,-12,-57,-39,-49);
  shape(p,ochre,-56,-62,-59,-86,-39,-126,28,-123,51,-96,41,-63,14,-54,-12,-60,-40,-52);
  shape(p,amber,-53,-81,-31,-120,22,-116,43,-91,32,-69,15,-63,-7,-69,-34,-57);
  stroke(p,[-59,-69,-60,-90,-39,-124,31,-126,55,-97],ivory,3);
  stroke(p,[-53,-80,-34,-68,-12,-70,16,-61,34,-67],gold,3);
  for(const [w,c] of [[23,wine],[20,gold],[15,bronze],[12,jade]])
   stroke(p,[-45,-122,-12,-117,28,-122,40,-125],c,w);
  for(let i=-3;i<=3;i++)jewel(p,i*12-3,-117-Math.abs(i),i===0?7:3);
  p.place(124,y-84);
  for(const r of [19,24,28])p.ring(0,0,r,2,ivory);
  for(let i=0;i<12;i++){
   const a=i*tau/12+.047*t;
   const pt=(r,u=0)=>[r*sin(a+u),r*cos(a+u)];
   p.polyline([pt(5),pt(14,-.22),pt(19),pt(14,.22),pt(5)],white);
   p.line(...pt(23),...pt(28),white);
   p.glow(...pt(25),4,mint,.7);
  }
  jewel(p,0,0,7);
  p.glow(0,0,24,ivory,.73);p.glowRing(0,0,29,6,gold,.67);
 }
 function palm(p,t,big=false){
  p.place(128,196);
  const hit=t-32;
  p.fade=ease((t+1)/6)*(1-ease(hit/12));
  seal(p,t);
  if(hit<0){
   const power=ease((t-3)/20);
   for(let i=0;i<32;i++){
    const a=i*2.4,r=64+37*cos(i*5.7);
    const x=cos(a)*r,y=sin(a)*r*.46;
    const h=(t*2+i*37)%57*power;
    if(i%3)p.glowLine(x,y,x,y-h,2,amber,.81);
    else rock(p,x,y-h,1+i%4);
    p.line(x,y-h,x,y-h-3,ivory);
   }
  }
  // Fingers point toward the seal. Foreshortened wrist enters above the play field.
  if(big && hit<6)heavenly(p,t);
  else if(!big && t>=13 && hit<5){
   const drop=sat((t-24)/8)**2.7;
   const y=round(96+drop*106+Math.max(0,hit)*2-11*sin(sat((t-13)/12)*Math.PI));
   p.place(128,y);
   p.fade=ease((t-13)/8)*(1-ease(hit/5));
   for(let i=-4;i<=4;i++){
    const x=i*10;
    const tip=-y+17+13*sin(i*13+t*.27);
    p.glowLine(x,-37,x*1.15,tip,8,flame,.46);
    p.line(x,-45,x*1.15,tip+9,gold,.57);
   }
   p.glow(0,-50,78,flame,.91);
   for(let n=0;n<4;n++){
    const x=-23+n*15,end=[-11,0,-3,-15][n];
    for(const [w,c] of [[17,ivory],[14,bronze],[11,amber],[6,gold]])p.beam(x*.77,-46,x,end-5,w,c);
    p.line(x-3,end-22,x+4,end-20,ochre);
    p.line(x-4,end-7,x-3,end-4,white);
   }
   stroke(p,[22,-62,41,-46,46,-29],ivory,17);
   stroke(p,[22,-62,41,-46,46,-29],ochre,13);
   stroke(p,[22,-62,41,-46,46,-29],amber,8);
   shape(p,bronze,-30,-40,-34,-60,-22,-83,22,-83,30,-59,29,-39,17,-30,0,-36,-9,-32);
   shape(p,amber,-28,-40,-30,-60,-19,-80,19,-80,27,-64,21,-47,8,-37,-5,-41,-13,-37);
   stroke(p,[-31,-42,-33,-61,-22,-82,24,-82,34,-61],ivory,2);
   stroke(p,[-29,-77,0,-71,29,-77],wine,9);
   stroke(p,[-29,-78,0,-72,29,-78],gold,6);
   jewel(p,0,-74,5);
   p.ring(0,-52,14,1,ivory);p.ring(0,-52,17,1,ivory);
   for(let i=0;i<6;i++){
    const a=i*tau/6;
    p.line(12*sin(a),-52+12*cos(a),12*sin(a+tau/3),-52+12*cos(a+tau/3),white);
   }
   p.glow(0,-52,21,gold,.76);p.circle(0,-52,4,white);
  }
  if(hit<0)return;
  p.place(128,196);
  p.fade=1-ease((hit-8)/8);
  for(let i=0;i<10;i++){
   const a=i*2.4;
   const pt=(r,delta)=>[cos(a+delta)*r,sin(a+delta)*r*.41];
   const path=[0,0,...pt(36,.1),...pt(49,-.08),...pt(65,.09),...pt(86+i*2,-.07)];
   stroke(p,path,ink,4);stroke(p,path,flame,2);stroke(p,path,ivory,1,1-hit/16);
  }
  p.glowLine(-38,0,38,0,57,amber,Math.max(0,1.7-hit*.27));
  p.glow(0,-24,80,amber,Math.max(0,1.4-hit*.25));
  if(big){
   for(let i=0;i<21;i++){
    const x=114*sin(i*2.4), h=(75+85*cos(i)**2)*sat(1-hit/12);
    p.glowLine(x*.55,0,x,-h,7,flame,.95);
    p.tri(x*.58-5,0,x*.58+5,0,x,-h,ivory,.8);
    p.line(x*.58,0,x,-h,white);
   }
   p.glowRing(0,-15,Math.min(118,hit*15),9,amber,.66*sat(1-hit/9));
  }
  for(let k=0;k<3;k++){
   const u=sat((hit+2-2*k)/10);
   const r=119*(1-(1-u)**3);
   if(!r)continue;
   for(let j=0;j<6;j++)orbit(p,-j,r,r*.45,j<3?ivory:amber,1-u);
  }
  for(let i=0;i<46;i++){
   const a=i*2.4,u=(hit+1)/18,r=(55+i%6*11)*(1-(1-u)**4);
   const x=cos(a)*r,y=sin(a)*r*.39;
   const h=Math.max(0,u*(1-u*1.2))*(130+i%5*64);
   if(i%3===1)rock(p,x,y-h,2+i%5);
   else {
    p.glowLine(x,y-h,x*.95,y-h*.73,4,flame,.66);
    p.line(x,y-h,x*.95,y-h*.73,ivory);
   }
   if(hit<6){
    const z=(1-hit/6)*(44+99*(i%7)/7);
    const reach=Math.max(-124,Math.min(124,x*1.77));
    p.tri(x-6,y,x+7,y,reach,y-z,gold,.68);
    p.tri(x-4,y,x+3,y,reach*.89,y-z*.8,white,.9);
   }
  }
 }
 stamp('MountainAvatar',1792,1792,avatar,7);
 stamp('MountainPalm',1792,1792,palm,7);
 stamp('MountainHeaven',1792,1792,(p,t)=>palm(p,t,true),7);
 return {skill:'PT01-1',family:'guard',name:'MountainPalm',grid:7,w:256,h:256,x:128,y:196,duration:2.45};
}

// Independent cues. The impact should only play on a resolved cast.
export function resonance(){
 const rate=22050;
 function wav(length,fn){
  const n=round(rate*length),b=Buffer.alloc(44+n*2);
  b.write('RIFF');b.writeUInt32LE(b.length-8,4);b.write('WAVEfmt ',8);
  b.writeUInt32LE(16,16);b.writeUInt16LE(1,20);b.writeUInt16LE(1,22);
  b.writeUInt32LE(rate,24);b.writeUInt32LE(rate*2,28);b.writeUInt16LE(2,32);b.writeUInt16LE(16,34);
  b.write('data',36);b.writeUInt32LE(n*2,40);
  let seed=82,rumble=0;
  for(let i=0;i<n;i++){
   seed=Math.imul(1664525,seed)+1013904223|0;
   const t=i/rate,noise=seed/2147483648;
   rumble=rumble*.965+.035*noise;
   b.writeInt16LE(round(Math.tanh(fn(t,noise,rumble))*30000*sat(i/56)*sat((length-t)/.065)),44+2*i);
  }
  return b;
 }
 const tone=(f,t)=>sin(tau*f*t);
 return {
  'PT01-1':wav(1.6,(t,n,r)=>exp(-2*t)*(.46*tone(198,t)+.27*tone(397,t)+.24*tone(536,t))+
    ease(t)*(.22*tone(98,t)+.21*tone(147,t)+.18*tone(196.6,t)+.13*tone(294.5,t))+
    ease((t-1.15)/.45)*(r*2+.12*n+.21*tone(220-55*t,t))),
  'PT01-Thunder':wav(2.28,(t,n,r)=>exp(-3*t)*(4*r+1.5*sin(tau*(36*t+6*(1-exp(-32*t)))))+
    .75*exp(-14*t)*n+exp(-2*t)*(.62*tone(66,t)+.39*tone(132,t)+.16*tone(328,t))+
    exp(-4*Math.abs(t-.21))*(.2*n+1.6*r)*sin(19*t)**2),
  'PT01-Hit':wav(1.65,(t,n,r)=>exp(-25*t)*.7*n+exp(-4.7*t)*(3*r+1.28*sin(tau*(44*t+3.9*(1-exp(-43*t)))))+
    exp(-2.8*t)*(.43*tone(98,t)+.23*tone(296,t))+.27*exp(-7*t)*sin(55*t)**2*n)
 };
}
