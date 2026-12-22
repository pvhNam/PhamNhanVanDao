// PixelFX cut-ins. Coordinates in pixels, time in exposure frames, y down.
// Leave the left third in shadow for the live Vietnamese type.
const {sin,cos,PI,round,abs,pow}=Math;
const unit=t=>Math.min(1,Math.max(0,t));
function ease(t){t=unit(t);return t*t*(3-2*t)}
function shape(p,c,...xy){
 const pts=[];
 for(let i=0;i<xy.length;i+=2)pts.push([xy[i],xy[i+1]]);
 p.poly(pts,c);
}
function stroke(p,c,...xy){
 for(let i=2;i<xy.length;i+=2)p.line(xy[i-2],xy[i-1],xy[i],xy[i+1],c);
}
export function openings(stamp,hex,white){
 const palette=s=>s.split(' ').map(x=>hex('#'+x));
 const [ink,black,steel,light,wine,rust,bronze,amber,gold,ivory,navy,jade,sea,teal,mint,ice]=palette(
  '0a0b19 060a11 302843 504464 4c1426 892521 c4521e f89622 ffd95a fff0b0 102837 10505b 008775 21d5ae 88ffdc e5ffff');
 const dawn=[ink,hex('#351325'),wine,rust,bronze,amber,gold,ivory];
 const frost=[ink,hex('#0c1829'),navy,jade,sea,teal,mint,ice];
 function flare(p,x,y,r,c){
  p.glow(x,y,r,c,.85);
  p.line(x-r,y,x+r,y,white);p.line(x,y-r*.5,x,y+r*.5,white);
  p.circle(x,y,r*.13,white);
 }
 function crystal(p,x,y,w,h){
  for(const [r,c] of [[1.36,ink],[1.2,gold],[1,jade],[.67,teal]]){
   shape(p,c,x-w*r,y,x,y-h*r,x+w*r,y,x,y+h*r);
  }
  shape(p,mint,x,y-h*.75,x+w*.64,y,x,y+h*.4,x-w*.24,y-h*.19);
  p.line(x-w*.46,y,x,y-h*.86,white);
 }
 // Draw the swords across the plane of the seal, then release them in pairs.
 function jian(p){
  shape(p,ink,-2,15,-2,3,-7,-2,-10,0,-7,-6,-4,-5,-3,-53,0,-69,4,-53,4,-5,8,-6,11,0,7,-2,3,3,3,15);
  shape(p,sea,-3,-4,-2,-53,0,-66,3,-53,3,-4,0,-1);
  shape(p,mint,0,-65,3,-53,2,-4,0,-7);
  stroke(p,white,0,-65,-2,-53,-3,-4);
  p.line(0,-43,0,-11,ice);
  shape(p,gold,-9,-1,-7,-5,-3,-3,0,-9,4,-3,7,-5,10,-1,5,-2,0,4,-5,-2);
  p.line(0,4,0,13,steel);
  for(let j=0;j<3;j++)p.line(-1,4+j*4,1,5+j*4,gold);
  crystal(p,0,-2,2,3);crystal(p,0,14,1,2);
  p.glowLine(0,-57,0,-5,5,mint,.43);
 }
 function backdrop(p,t,x,y,holy,c){
  p.place(0,0);
  p.rect(0,0,400,112,c[0]);
  for(let i=1;i<=4;i++){
   const u=132+34*i;
   shape(p,c[i],u+48,0,400,0,400,112,u,112,u+62,77,u-23,90,u+34,39,u-47,52,u+65,16);
  }
  // Horizontal wind engravings and distant layered peaks.
  for(let i=0;i<80;i++){
   const b=(i*47)%112,a=((i*951+t*(1+i%6))%450)-25;
   p.line(a,b,a-i%62,b+round((i%62)*.13),c[2+i%5],a<160?.12:.51);
  }
  for(let j=0;j<3;j++)for(let i=0;i<=16;i++){
   const u=round(34*i-5-j*15-t*(j+1)*.28),v=round(66+j*15-15*sin(i*2.1+j));
   shape(p,c[3-j],u-54,114,u-17,v+7,u-9,v+9,u,v,u+11,v+12,u+20,v+9,u+70,114);
   shape(p,c[2-j],u-39,114,u-9,v+21,u-17,v+29,u,v,u+11,v+12,u+20,v+9,u+70,114);
   p.line(u,v,u-7,v+8,c[4-j]);
  }
  p.place(x,y);
  const r=round(53+29*ease(t/8)+13*ease((t-11)/8));
  for(const k of [r-14,r,r+3,r+9]){
   p.ring(0,0,k,1,c[6]);p.glowRing(0,0,k,3,c[5],.43);
  }
  for(let j=0;j<32;j++){
   const a=t*.037+j*PI/16,pt=(rad,b=0)=>[rad*cos(a+b),rad*sin(a+b)];
   p.polyline([pt(r-14),pt(r-7,.065),pt(r),pt(r-7,-.065),pt(r-14)],c[7]);
   p.line(...pt(r+6),...pt(r+(j%4?10:23)),c[6]);
   if(j%4===0)p.line(...pt(r-14),...pt(r-14,3*PI/4),c[6]);
  }
  if(!holy){
   for(let side of [-1,1])for(let j=-2;j<=2;j++){
    const f=ease((t-1-abs(j))/7),a=side*(PI/2+f*j*.4+(1-f)*.22-t*.008);
    const d=38+f*17+125*ease((t-17-abs(j))/6);
    p.place(x+sin(a)*d,y-cos(a)*d,false,a);jian(p);
   }
  }
 }
 // The eyelid, iris, pupil light and catchlight have separate exposures.
 function eye(p,t){
  const opening=ease((t-6)/5),spark=ease((t-9)/3)*(1-ease((t-13)/6)),height=round(opening*9);
  shape(p,rust,5,6,16,2,31,-3,26,5,20,9,11,9);
  shape(p,ink,6,3,14,-3,30,-10,36,-15,31,-7,19,-2,8,4);
  p.line(11,1,23,-5,bronze);
  shape(p,black,6,7,15,5-height*.64,28,-height*.47,34,-height*.47-3,28,3,24,7,15,9);
  if(height>0){
   const col=ivory;
   shape(p,col,8,7,16,7-height*.64,28,3-height*.53,25,5,20,8,13,8);
   p.glowLine(9,6,27,1,7,gold,opening*.78+.8*spark);
   p.glowLine(13,5,24+50*spark,2-6*spark,2,amber,spark);
   if(spark>.35)flare(p,20+round(11*spark),3,round(7*spark),ivory);
  }
 }
 function guardian(p,t,flip,x,y){
  p.place(x,y,flip);
  shape(p,ink,-1,-67,44,-59,47,-24,69,-43,62,-9,74,-13,56,17,81,5,66,39,48,54,41,76,-1,76);
  shape(p,jade,30,22,67,-34,53,0,71,-11,53,17,72,12,64,33,50,47);
  stroke(p,mint,44,-4,67,-34,57,-7,70,-12,57,8);
  shape(p,wine,-1,-58,36,-48,38,5,48,-4,50,17,40,28,33,28,28,38,8,54,-1,54);
  shape(p,bronze,-1,-31,34,-12,36,9,46,2,47,16,39,24,32,23,28,33,6,51,-1,51);
  shape(p,amber,-1,-23,32,-17,35,2,31,21,24,34,5,48,-1,48);
  shape(p,gold,-1,-15,22,-8,28,3,10,10,21,18,7,28,-1,27);
  shape(p,ivory,-1,-15,10,-5,1,7,-1,6);
  shape(p,bronze,2,6,6,18,2,21,0,21);
  shape(p,bronze,23,18,32,7,27,27,8,42,18,26,7,20);
  stroke(p,rust,0,29,5,28,13,30);
  stroke(p,wine,0,31,9,30,13,31);
  p.line(0,34,6,34,gold);
  shape(p,gold,0,38,10,37,4,45,-1,46);
  eye(p,t);
  p.ring(41,27,8,3,ink);p.ring(41,27,7,2,gold);
  p.line(41,33,41,48,ivory);crystal(p,41,45,3,5);
  shape(p,ink,-1,-65,24,-66,29,-41,54,-62,50,-33,62,-36,54,-18,36,-1,19,-12,3,-5,-1,-3);
  shape(p,bronze,-1,-64,20,-65,27,-37,51,-54,43,-30,58,-33,52,-20,36,-6,19,-16,-1,-8);
  shape(p,gold,-1,-64,12,-65,16,-39,21,-47,23,-32,48,-50,34,-23,54,-30,36,-10,21,-19,-1,-13);
  shape(p,navy,6,-55,16,-32,23,-28,37,-38,28,-22,39,-24,35,-18,19,-24,11,-19);
  shape(p,sea,14,-27,22,-25,30,-30,24,-24,18,-23);
  stroke(p,ivory,1,-11,19,-18,35,-9,55,-30);
  crystal(p,0,-24,10,17);
  p.glow(0,-23,19,mint,.4+ease((t-6)/5)*.48);
  for(let j=0;j<4;j++){
   const u=round(8*sin(t*.35+j)),v=round(9*cos(t*.46+j));
   shape(p,j%2?amber:bronze,33+j*9,60,51+j*9,23+v,51+j*9,34+v,74+j*9,11+u,65+j*9,47+v,90+j*9,65);
  }
  shape(p,ink,0,69,25,47,45,50,72,29,63,48,92,39,70,69);
  stroke(p,gold,7,67,26,49,46,52,69,34,59,52,85,43,68,68);
  shape(p,jade,15,70,30,54,44,58,62,44,56,57,79,51,65,71);
 }
 function hand(p,t,flip,x,y){
  const rise=ease((t-1)/10),press=ease((t-13)/9);
  p.place(x+(flip?-1:1)*round(114-30*rise-24*press),y+round(76-60*rise+15*press),flip,.34*(flip?-1:1)*(1-press));
  shape(p,wine,-12,48,-20,8,-17,-11,13,-8,16,8,12,36,16,57);
  for(let j=0;j<4;j++){
   const a=-13+8*j,h=[38,46,40,31][j];
   p.beam(a,-4,a+(j-1)*2,-h,10,ink);
   p.beam(a,-4,a+(j-1)*2,-h,8,bronze);
   p.beam(a-1,-4,a-1+(j-1)*2,-h,5,amber);
   p.line(a-3,-9,a-3+(j-1)*2,-h,gold);
   p.line(a-2,-h+8,a+3,-h+6,rust);
   p.line(a-2,-h,a-1,-h+4,ivory);
  }
  shape(p,ink,-13,34,-29,9,-31,-13,-26,-15,-12,1);
  shape(p,bronze,-13,31,-27,8,-29,-11,-26,-12,-15,3,-8,-8,14,-9,14,9,9,30);
  shape(p,amber,-12,26,-25,8,-28,-10,-15,7,-10,-5,12,-6,8,9,-3,22);
  stroke(p,gold,-12,21,-24,6,-28,-9);
  p.ring(-1,7,9,2,gold);
  p.ring(-1,7,6,1,ivory);
  p.glow(-1,7,18,gold,.65);flare(p,-1,7,round(6+press*9),ivory);
  p.beam(-18,33,13,31,13,ink);
  p.beam(-18,33,13,31,9,amber);p.line(-18,30,13,28,ivory);
  crystal(p,-2,32,5,6);
 }
 function decorate(p,t,c,holy){
  p.place(0,0);
  // Ink bars, angled ends and moving inlaid edges, clear of the face.
  for(let side of [false,true]){
   p.place(side?400:0,side?112:0,false,side?PI:0);
   shape(p,ink,0,-1,400,-1,400,5,256,4,297,6,163,4,29,9,108,10,0,15);
   stroke(p,c[4],0,11,135,5,400,3);
   const a=(t*16+(holy?158:5))%435;
   p.line(a-48,7,a+45,4,c[6]);
   for(let j=0;j<6;j++){
    const u=(t*(4+j%3)+j*97)%400;
    p.line(u,9+j%3,u+12+j*5,8+j%3,c[4]);
   }
  }
  p.place(0,0);
  for(let k=0;k<86;k++){
   const u=(k*157+t*(k%4+1))%400,v=10+(k*59+100-t*(holy?3:1))%92;
   if(abs(u-281)<44 && abs(v-59)<31 || u<163 && v>23 && v<86)continue;
   if(k%6===0)flare(p,u,v,3,c[5]);
   else if(holy)p.line(u,v,u+1,v-3,c[6]);
   else p.line(u,v,u+2+k%8,v-1,c[6]);
  }
  // Sword-shaped rule with a small, breathing gem under the title.
  const length=round(69*ease((t-1)/6));
  for(const d of [-1,1]){
   p.place(92,78,d<0);
   shape(p,c[4],6,0,13,-2,length,0,11,1);
   p.line(9,0,length,0,c[6]);p.line(1,0,4,-3,c[6]);p.line(1,0,4,3,c[6]);
   p.line(4,-3,7,0,c[6]);p.line(4,3,7,0,c[6]);
   p.glow(length,0,4,c[5],.7);
  }
  p.place(0,0);
  p.poly([[89,78],[92,74],[96,78],[92,82]],c[7]);
  p.glow(92,78,9,c[5],.6+.3*sin(.48*t));
  if(t>18){
   const f=(t-18)/6;
   for(let j=0;j<38;j++){
    const v=5+j*2.7,u=540-600*f+39*sin(35*j);
    p.tri(u,v,455,v-2,455,v+4,c[j%6+1],.65);
    p.line(u,v,u+22,v,c[6]);
   }
  }
 }
 // Cut a broken ink edge through both the pigment and its additive layer.
 function inkEdge(p,t){
  const {color,light}=p.frame;
  for(let j=0;j<112;j++){
   const trim=round(4+4*sin(j*64)+3*sin(j*2.5+t*.21)+abs(j-56)*.18);
   for(let i=0;i<trim;i++){
    for(const q of [400*j+i,400*(112-j)-1-i])color[q]=light[q]=0;
   }
  }
  for(let i=0;i<400;i++){
   const trim=2+round(sin(i*.23)+sin(i*.013));
   for(let j=0;j<trim;j++){
    for(const q of [400*j+i,400*(112-j)-1-i])color[q]=light[q]=0;
   }
  }
 }
 stamp('UltimateGold',2000,560,(p,t)=>{
  const x=round(281+55*pow(1-ease(t/6),2)-t*.43);
  const y=round(60+10*(1-ease(t/8))-5*ease((t-11)/8));
  backdrop(p,t,x,y,true,dawn);
  for(const flip of [false,true])guardian(p,t,flip,x,y);
  for(const flip of [true,false])hand(p,t,flip,x,y);
  decorate(p,t,dawn,true);
  inkEdge(p,t);
 },5);
 // The actual HeroFront sprite is rendered live in Unity between these two sheets.
 stamp('UltimateJade',2000,560,(p,t)=>{
  backdrop(p,t,281,58,false,frost);
  inkEdge(p,t);
 },5);
 stamp('UltimateEdge',2000,560,(p,t)=>{
  p.place(281,65);
  const spark=ease((t-8)/3)*(1-ease((t-12)/6));
  for(const d of [-1,1]){
   const a=d*17;
   if(spark>0){
    p.glow(a,0,10,mint,.96*spark);
    p.glowLine(a,0,a+d*56*spark,-6*spark,2,teal,.92*spark);
    if(spark>.35)flare(p,a,0,round(spark*5),ice);
   }
  }
  // Sweep the gleam past the eyes only once. Leave the face clear at the peak.
  const sweep=ease((t-4)/6),theta=-.25+.49*sweep;
  const x=round(220+130*sweep),v=round(146-55*ease(t/7)-137*ease((t-16)/5));
  p.place(x,v,false,theta);
  shape(p,ink,-5,0,-5,-96,0,-124,5,-96,5,0);
  shape(p,sea,-4,0,-4,-96,0,-119,4,-96,4,0);
  shape(p,mint,0,-117,4,-96,4,0,0,-19);
  stroke(p,white,-4,0,-4,-96,0,-117,4,-96);
  p.line(0,-78,0,-21,ice);
  p.glowLine(0,-102,0,-3,8,teal,.64);
  for(const flip of [true,false]){
   p.place(x,v,flip,theta);
   shape(p,ink,0,-17,5,-7,12,-5,18,-10,24,-9,29,2,16,-2,5,5,3,30,0,30);
   shape(p,bronze,0,-12,8,-3,16,-5,20,-9,26,-1,15,-2,0,7);
   shape(p,gold,0,-13,7,-5,12,-3,20,-8,25,-2,17,-4,5,2,0,5);
   stroke(p,ivory,0,-13,6,-5,12,-3,19,-8);
   p.line(3,5,3,28,amber);
  }
  p.place(x,v,false,theta);crystal(p,0,-2,5,7);
  if(t>7 && t<18)flare(p,0,2-(t-7)*10,round(10+9*sin(t*.21)),mint);
  decorate(p,t,frost,false);
  inkEdge(p,t);
 },5);
 // Anchored to the caster's feet, independently of the upper portrait.
 function awakening(p,t,holy){
  const c=holy?dawn:frost,rise=ease(t/10),burst=ease((t-13)/9);
  p.place(128,204);
  p.fade=1-ease((t-18)/8);
  const circle=(a,r,y=0)=>[cos(a)*r,y+sin(a)*.24*r];
  function arc(y,r,from,span,col,k){
   let last=circle(from,r,y);
   for(let j=1;j<=68;j++){
    const next=circle(from+j*span/68,r,y);
    p.line(...last,...next,col,k);
    if(j%2===0)p.glow(...next,4,c[5],.44*k);
    last=next;
   }
  }
  const radius=27+46*rise+38*burst;
  for(let j=0;j<3;j++)arc(0,radius-3*j,0,PI*2,c[7-j],j===0?1:.6);
  p.glow(0,-5,47,c[5],.32+.44*rise);
  for(let j=0;j<12;j++){
   const a=j*PI/6+t*(holy?.018:.09);
   if(holy){
    // Lotus cup opening from the ground, each tier rising before it fans out.
    const h=(j%2?45:64)*ease((t-j%3)/10)*(1-.72*burst);
    const petal=(u,v,y)=>circle(a+u,v*radius,y*h);
    const b=petal(0,.29,0),tip=petal(0,1.05,-1);
    const l=petal(-.21,.69,-.21),r=petal(.21,.69,-.21);
    p.poly([b,l,tip,r],amber,.28);
    p.polyline([b,l,tip,r,b],gold);
    p.glowLine(...b,...tip,3,amber,.5);
    p.glow(...tip,7,amber,.82);
    p.line(...tip,...petal(-.08,.89,-.7),ivory);
   }else{
    const v=53+37*(1-ease(t/14))+30*burst;
    const [x,y]=circle(a,v);
    p.line(x,y,x,y-6-(j%3)*5,c[7]);arc(-5,v,a,.29,mint,1);
    p.glow(x,y-6,5,c[6],.8);
    if(j%4===0){
     const b=(t*.083+j/4*.3)%1;
     arc(-24-b*89,radius*.97,b*7+j*.52,PI*.83,ice,.85);
    }
   }
  }
  for(let j=0;j<86;j++){
   const a=j*2.3999,z=(t*(1+j%3*.33)+j*3.712)%22/22;
   const [x,y]=circle(a,16+(j%13)*5+21*burst);
   const h=(.06+.94*z)*rise*(100+(j%11)*6);
   const len=2+((j%6===0)?round((holy?45:22)*(1-z)):j%5);
   const dx=holy?0:round(-x*.09*(1-burst));
   if(j%6===0){
    p.glowLine(x,y-h,x+dx,y-h-len,5,c[5],.63);
    p.tri(x-1,y-h,x+dx,y-h-len,x+1,y-h,c[6]);
   }
   p.line(x,y-h,x+dx,y-h-len,c[j%3+5],1-z*.4);
  }
  // Floating chunks of stone are pulled into the ring and thrown clear.
  for(let j=0;j<29;j++){
   const a=j*2.4,x=(j%2?1:-1)*(39+35*abs(sin(a))+35*burst);
   const h=(28+j%6*14)*rise+5*cos(t*.51+j)+41*burst;
   p.place(128+x,204-h,false,a+t*(j%2?.16:-.11));
   const s=2+j%4;
   shape(p,ink,-s,0,-s*.6,-s,s,-s*.75,s*.8,s*.6,0,s);
   shape(p,light,0,0,-s,0,-s*.6,-s,s,-s*.75);
   p.line(-s,0,-s*.6,-s,c[6]);
   p.glow(-s,0,4,c[5],.39);
  }
 }
 for(const holy of [false,true])
  stamp(holy?'GoldLotus':'JadeGale',1280,1280,(p,i)=>awakening(p,i,holy),5);
 stamp('UltimateShade',320,180,p=>{
  for(let y=0;y<180;y++)for(let x=0;x<320;x++){
   const d=Math.hypot((x-160)/160,(y-91)/90);
   p.blendPx(x,y,ink,.07+.88*ease((d-.23)/.96));
  }
 });
 // Foreshortened pressure lines. The centre stays clear even on impact.
 stamp('UltimatePressure',1280,720,(p,i)=>{
  const advance=i/15;
  for(let j=0;j<115;j++){
   const a=j*2.39996,d=1/Math.max(abs(sin(a)),abs(cos(a)));
   const r=d*(.74+.20*sin(j*753+1.2)+.31*advance);
   const v=d*1.05,pt=(s,b=0)=>[161*s*cos(a+b),91*s*sin(a+b)];
   if(r>=v) continue;
   const w=.001+(j%7)*.0012;
   p.tri(...pt(r),...pt(v,-w),...pt(v,w),j%3?white:ice);
   p.line(...pt(r),...pt(v),white);
  }
 },4);
}
