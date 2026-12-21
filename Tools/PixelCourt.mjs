import {castCel,castCount,scrollCel} from './PixelCasts.mjs';
// Pixel courtyard and animation cels. The same PixelFX painter bakes the complete 2D stage.
export function courtyard(stamp,hex,WHITE,sparkle){
const C=s=>hex('#'+s), night=C('0d162d'),roof=C('152441'),bronze=C('bc7951'),lit=C('ffc672'),sun=C('ffeaab');
let seed=172;
function R(n){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return Math.floor(seed/4294967296*n)}
stamp('Court',504,284,p=>{
 p.place(0,0);
 const sky=['142349','1b315a','244366','305971','447987','659b9b','93b9ad'].map(C);
 for(let y=0;y<116;y++)for(let x=0;x<504;x++) p.dot(x,y,sky[Math.min(6,Math.floor((y+((x+y)%2)*3)/14))]);
 for(let i=0;i<201;i++)p.dot(R(504),R(77),i%5?C('7398a5'):WHITE);
 p.disc(252,47,29,C('fff1bf'),1);p.glow(252,47,68,C('ffe3ac'),.36);
 for(let i=0;i<34;i++){
  let x=R(504),y=R(64)+16;
  for(let j=0;j<4;j++)p.line(x-R(24),y+j,x+R(38),y+j,C('76a3ae'),.4);
 }
 for(let i=0;i<3;i++){
  let h=70;
  for(let x=0;x<504;x++){
   h=.82*h+.18*(63+i*14+Math.sin(x*.073+i)*12+Math.sin(x*.13)*6+Math.cos(x*.032)*11+R(21)-10);
   p.rect(x,h,1,68,[C('4b748a'),C('35536d'),C('223851')][i]);
  }
 }
 function temple(x,y,w,n){
  for(let i=0;i<n;i++){
   let r=w-2*i,b=y-i*15;
   p.rect(x-r*.55,b-11,r*1.1,15,night);
   for(let a=-r*.45;a<r*.48;a+=5)p.rect(x+a,b-8,2,5,R(3)?lit:bronze);
   for(let a=-r;a<=r;a++){
    const t=Math.abs(a/r),k=b-9-8*(1-t)**3-4*t**8;
    p.rect(x+a,k,1,b-7-4*t**8-k,roof);
    p.dot(x+a,k,C('70a4ae'));p.dot(x+a,b-8-4*t**8,bronze);
   }
  }
  p.line(x,y-n*15-9,x,y-n*15,bronze);p.dot(x,y-n*15-9,lit);
 }
 temple(146,100,24,4);temple(357,93,19,3);temple(103,98,31,2);temple(395,99,34,2);
 for(let i=0;i<120;i++)p.ellipse(R(504),98+R(10),4+R(20),2+R(9),C('152d40'));
 p.rect(0,104,504,180,C('172539'));
 for(let row=0;row<12;row++){
  let y=105+row*15;
  for(let i=-1;i<13;i++){
   let x=i*44+(row%2)*22;
   p.rect(x,y,43,14,['263c50','273e54','2a4055','263b51'].map(C)[R(4)]);
   p.line(x,y,x+42,y,C('39556a'));p.line(x+1,y+1,x+1,y+12,C('30495d'));
   for(let k=0;k<5;k++)p.line(x+R(37),y+2+R(10),x+R(36),y+3+R(9),C('294157'),.3);
  }
 }
 for(let r of [69,72,90,92,118])for(let a=0;a<6.284;a+=.006)
  p.dot(252+Math.cos(a)*r,187+Math.sin(a)*r*.48,C('536470'));
 for(let i=0;i<8;i++)for(let r=76;r<88;r+=4)for(let j=-10;j<11;j++){
  let a=i*Math.PI/4;
  if(Math.abs(j)<2 && ((i>>((r-76)/4))&1))continue;
  p.dot(252+Math.cos(a)*r-j*Math.sin(a),187+(Math.sin(a)*r+j*Math.cos(a))*.48,C('64707a'));
 }
 p.ellipse(252,187,39,19,C('1e354b'));
 for(let i=-38;i<39;i++)p.line(252+i,187-18*Math.sqrt(1-(i/39)**2),252+i,187+Math.sin(i*.081)*9,C('485f70'));
 p.ellipse(232,187,4,2,C('213b53'));p.ellipse(272,187,4,2,C('627687'));
 for(const y of [100,281]){
  p.rect(0,y-3,504,7,night);p.rect(0,y-3,504,1,bronze);
  p.rect(0,y-11,504,3,night);p.rect(0,y-11,504,1,C('6d8092'));
  for(let x=0;x<512;x+=14)p.rect(x,y-9,3,7,roof);
  for(let x=0;x<512;x+=56){
   p.rect(x-3,y-17,7,20,night);p.rect(x-4,y-17,9,4,C('364b5c'));p.rect(x-3,y-17,7,1,C('8e9594'));
   if(x%112===0 || x===392 || x===56){
    p.rect(x-2,y-25,5,8,lit);p.rect(x,y-24,1,6,WHITE);p.rect(x-4,y-26,9,2,night);p.rect(x-2,y-28,5,2,roof);
    p.glow(x,y-21,22,C('ff8a37'),.6);
   }
  }
 }
 for(let dir of [-1,1]){
  function branch(x,y,dx,dy,w){
   for(let i=-w;i<=w;i++)p.line(x,y+i,x+dx,y+dy+i,night);
   if(!w)return;
   branch(x+dx,y+dy,dir*(8+R(14)),-R(15),w-1);
   branch(x+dx,y+dy,dir*R(12),-R(22),w-1);
   if(w>2)return;
   for(let k=0;k<65;k++)p.disc(x+dx+R(30)-15,y+dy+R(11)-5,1+R(3),['482342','773556','ba5471','fc90a0'].map(C)[Math.floor(k/17)],1);
  }
  branch(dir===1?-8:512,65,dir*24,-12,5);
 }
 for(let i=0;i<164;i++){
  let x=R(504);if(x>105&&x<399&&R(6))continue;
  let y=R(280);p.line(x,y,x+1,y-R(2),R(2)?C('bd637c'):C('fd98ab'));
 }
});
stamp('Shade',56,16,p=>{p.ellipse(0,0,26,7,night);});
const black=C('100e21'),hair=C('211c34'),shine=C('433451'),skin=C('ffce9e'),tan=C('c77e6a');
// Each pose has a planted foot, separate torso, hand and delayed head.
// Lean, knee bend, stance spread, toe rise, hand x/y, angle, neck x/y.
const gestures=[
 [-7, 2, 2, 3, 9,-15, .35,-3, 0], // 7 recoil
 [ 6, 5, 2, 0, 4,-15, .42, 4, 3], // 8 winded
 [-3, 7, 4, 0, 9,-24,-1.2,1, 2], // 9 low brace
 [ 4, 9, 3, 4, 8,-15, .20, 3, 4], // 10 kneel
 [-5,-2, 0, 5,11,-20,-.33,-3,-1], // 11 airborne
 [ 5, 2, 4, 0,13,-22,-.99,2, 1], // 12 block
 [-4, 4, 3, 1, 3,-24,-1.4,4, 1], // 13 twist
 [ 0,-2,-1, 0, 5,-23,-1.3,0,-1], // 14 inhale
 [ 1, 2, 1, 0, 2,-21,-.9, 1, 2], // 15 centre
 [ 7, 4, 4, 3,12,-20,-.65,2, 0], // 16 spring
 [-5, 3, 2, 2,13,-21,-.8, 3, 0], // 17 retreat
 [ 2, 5, 5, 0, 7,-16, .30,1, 1], // 18 root
 [-2, 1, 0, 0,10,-26,-1.4,-1,-1], // 19 invoke
 [ 3, 2, 2, 0,15,-21,-.48,2, 0], // 20 extend
 [ 6, 7, 3, 1, 5,-15,-.14,3, 2], // 21 hide
 [-2, 3, 1, 0, 5,-22,-1.3,-2,2], // 22 spasm
 [ 2, 1, 1, 3, 9,-18,-.3, 3,-1], // 23 step
 [ 0, 0, 2, 0,11,-24,-1.1,2,-2], // 24 look up
];
for(const [who,pal] of Object.entries({Jade:'0b4055 117584 54dbc2 e8ffff',Ember:'59183a 9e2949 f46856 fcc99e',Mist:'29265b 5254a3 9799ee f0ebff'})){
 const [dark,mid,light,white]=pal.split(' ').map(C);
 function paint(p,row,f,cast=null,bare=false){
  let u=f/7,t=Math.sin(Math.PI*u),walk=row===1,step=walk?Math.round(Math.sin(2*Math.PI*f/8)*6):0;
  let swing=row===2,magic=row===3,hit=row===4,dead=row===5,fly=row===6;
  let x=48+96*f,y=58+64*row;
  if(bare){x=62+128*(f+row*8); y=71;}
  const q=cast?.v;
  if(q){x=62+128*f; y=71+80*row;}
  p.place(x,y);
  let lean=Math.round(swing?6*t:hit?-6*t:walk?3:0),b=dead?13:Math.round(walk?Math.abs(step)/3:hit?3*t:Math.sin(f*.785)*1.25);
  const pose=!cast&&gestures[row-7],v=i=>Math.round(pose[i]*t);
  if(pose){lean=v(0); b=v(1); step=v(2)}
  if(q){[lean,b,step]=q;walk=swing=magic=hit=dead=fly=false;}
  for(let j of [-1,1]){
   let l=j*(5+step),h=pose&&j===(pose[0]>0?-1:1)?-v(3):walk&&j*step<0?-3:0;
   if(q){
    h=-Math.max(0,q[3]*j);
    const k=Math.round(lean*.54)+j*4;
    p.poly([[k-4,b-14],[k+4,b-14],[l+3,h-4],[l-3,h-4]],black);
    p.line(k,b-13,l,h-5,mid);
   }
   p.rect(l-3,h-9,6,10,black);p.rect(l-2,h-7,4,6,shine);p.rect(l-2,h-5,4,1,bronze);p.rect(l,h-2,5,3,black);
  }
  p.place(x+lean,y+b);
  const poly=(c,...v)=>p.poly(v,c);
  let wave=q?Math.round(-lean*.5):Math.round(Math.sin(f*.785)*2);
  poly(black,[-5,-38],[-13,-34],[-18,-22+wave],[-24,-19+wave],[-15,-19],[-19,-14],[-7,-17],[1,-34]);
  poly(shine,[-9,-35],[-16,-23+wave],[-11,-26],[-6,-33]);
  poly(mid,[-4,-38],[-19,-33+wave],[-26,-35+wave],[-17,-30+wave]);
  let tail=q?3+Math.max(0,lean):pose?2+Math.abs(lean):walk||fly?10:2;
  poly(black,[-8,-26],[7,-26],[13,-6],[3,-9],[-2,-4],[-18-tail,-8],[-10,-14]);
  poly(dark,[-7,-24],[6,-24],[11,-8],[2,-11],[-3,-6],[-14-tail,-9],[-8,-13]);
  poly(mid,[-4,-21],[4,-21],[6,-10],[0,-9],[-7,-10]);
  p.line(-12-tail,-9,-3,-7,light);p.line(6,-20,10,-9,lit);
  p.rect(-7,-28,15,12,dark);p.rect(-5,-27,11,9,mid);
  poly(white,[-6,-27],[1,-20],[7,-27],[2,-24]);
  p.line(6,-27,-2,-18,light);p.rect(-8,-19,16,4,black);p.rect(-7,-18,15,1,bronze);p.rect(1,-19,4,4,lit);
  const hx=q?q[4]:pose?7+Math.round((pose[4]-7)*t):magic?10+Math.round(5*t):swing?7+Math.round(t*7):fly?15:7;
  const hy=q?q[5]:pose?-18+Math.round((pose[5]+18)*t):magic?-23-Math.round(t*6):swing?-22+Math.round((u-.5)*9):fly?-25:-18;
  p.line(4,-25,hx,hy,white);p.rect(hx-2,hy-2,5,5,black);p.rect(hx-1,hy-1,3,3,skin);
  if(q){
   const sleeve=(sx,sy,tx,ty)=>{
    p.poly([[sx-4,sy-4],[sx+4,sy+4],[tx+1,ty+4],[tx-2,ty-3]],dark);
    for(let n=-3;n<=3;n++)p.line(sx,sy+n,tx,ty+n,Math.abs(n)===3?black:n===-2?light:mid);
    p.rect(tx-3,ty-3,6,6,black);p.rect(tx-2,ty-2,4,4,skin);
    p.line(tx-3,ty-2,tx-3,ty+2,lit);
   };
   sleeve(5,-23,hx,hy);sleeve(-6,-22,q[7],q[8]);
   // Rotate the face about the neck.
   const angle=q[9]*Math.PI/180;
   p.place(x+lean-27*Math.sin(angle),y+b-27+27*Math.cos(angle),false,angle);
  } else {
  poly(black,[-9,-27],[-3,-26],[1,-15],[-9,-12],[-13,-15]);
  poly(mid,[-9,-26],[-4,-25],[-1,-16],[-10,-14],[-11,-17]);
  p.line(-10,-24,-5,-25,white);p.line(-10,-16,-2,-18,light);p.rect(-7,-15,4,3,tan);
  }
  if(pose){
   const lag=Math.sin(Math.PI*Math.max(0,u-.09)/.91);
   p.place(x+lean+Math.round(pose[7]*lag),y+b+Math.round(pose[8]*lag));
  }
  p.ellipse(-3,-47,6,6,black);p.ellipse(-3,-48,4,4,hair);p.line(-5,-50,-2,-51,shine);
  p.rect(-10,-45,14,3,bronze);p.rect(-7,-45,8,1,lit);p.rect(0,-46,3,3,light);
  p.ellipse(0,-36,13,11,black);p.ellipse(0,-36,12,10,hair);
  p.ellipse(3,-33,9,7,tan);p.ellipse(4,-33,8,6,skin);
  p.rect(1,-32,2,3,black);p.rect(8,-32,2,3,black);p.line(0,-34,4,-33,black);p.line(7,-33,10,-34,black);
  p.rect(1,-32,1,1,WHITE);p.dot(8,-32,WHITE);p.line(-1,-29,1,-29,tan);
  if(pose&&[8,10,14,15,22].includes(row)&&t>.6){p.rect(0,-32,11,3,skin);p.rect(0,-31,4,1,black);p.rect(7,-31,4,1,black)}
  if(hit||dead)p.line(4,-29,6,-29,black);
  poly(hair,[-12,-36],[-6,-43],[6,-44],[12,-40],[14,-34],[5,-39],[-3,-32],[-5,-25],[-7,-33],[-12,-28]);
  p.line(-9,-38,-4,-42,shine);p.line(-6,-39,1,-43,shine);p.line(5,-42,10,-39,shine);
  p.rect(-7,-32,2,3,lit);p.dot(-6,-28,light);
  if(who==='Ember'){p.rect(-2,-30,13,3,dark);p.line(0,-30,10,-30,mid);p.rect(3,-27,6,2,black)}
  if(magic||fly)sparkle(p,hx+4,hy-1,3+wave,light,WHITE,.53);
  if(q&&!cast.blade){
   p.place(x+lean,y+b);
   p.rect(hx-2,hy-2,4,4,skin);p.rect(hx,hy-4,2,4,sun);
   if(f>=5&&f<=10)sparkle(p,hx+3,hy-4,3,light,WHITE,.8);
  } else if(!bare&&!magic&&!dead&&!fly){
   const a=q?q[6]*Math.PI/180:pose?-.54+(pose[6]+.54)*t:swing?-1.58+u*2.35:walk?-.27:-.54;
   p.place(x+lean+hx,y+b+hy,false,a);
   p.line(0,0,28,0,black);p.line(5,1,26,1,light);p.line(4,0,28,0,white);
   p.line(4,-4,4,4,bronze);p.line(5,-3,5,3,lit);p.dot(4,0,WHITE);
  }
 }
 // One atlas for the book wielder: unarmed idle/walk, three wrist actions,
 // and the complete ritual including empty hands at the first and last cels.
 if(who==='Jade') stamp('ScriptureHands',2048,400,p=>{
  for(let f=0;f<16;f++){
   paint(p,f>>3,f%8,null,true);
   for(let j=0;j<3;j++)paint(p,j+1,f,scrollCel(j,f));
   paint(p,4,f,{...castCel(49,f),blade:false});
  }
 });
 stamp(who,8*96,(7+gestures.length)*64,p=>{
  for(let row=0;row<7+gestures.length;row++)for(let f=0;f<8;f++)paint(p,row,f);
 });
 if(who==='Jade')for(let bank=0;bank*25<castCount;bank++){
  const count=Math.min(25,castCount-bank*25);
  stamp('Casting'+bank,2048,count*80,p=>{
   for(let row=0;row<count;row++)for(let f=0;f<16;f++)
    paint(p,row,f,castCel(bank*25+row,f));
  });
 }
}
}
export function beasts(stamp,hex,WHITE){
const c=s=>hex('#'+s),ink=c('15152d'),white=c('fff1d2'),gold=c('ffbc45'),red=c('bc4033'),blue=c('6c9eb6'),teal=c('259b92'),green=c('0f4853');
for(const name of ['Crane','Tiger','Turtle'])stamp(name,512,64,p=>{
 for(let i=0;i<8;i++){
  let a=i*Math.PI/4,b=Math.round(Math.sin(a)*2);
  p.place(32+64*i,51+b);
  if(name==='Crane'){
   for(let k=0;k<2;k++)p.line(-6,-13,-30,-9+k*3,red);
   p.ellipse(-4,-13,14,6,ink);p.ellipse(-1,-14,12,5,white);
   for(let j=0;j<4;j++)p.polyline([[7,-14+j],[13,-19+j],[12,-27+j],[20,-29+j]],white);
   p.ellipse(20,-27,5,4,white);p.line(18,-30,23,-30,red);p.dot(22,-28,ink);p.tri(24,-28,31,-26,23,-26,gold);
   for(let j=0;j<8;j++){
    let x=-26+j*4,y=-17+Math.sin(a)*(21+j*.6);
    p.tri(3,-14,x,y,x+6,y+Math.sin(a)*6,ink);
    p.tri(4,-14,x+3,y*.8-3,x+7,y*.8-4,j%2?blue:white);
   }
  }else{
   for(let j of [-1,1])for(let k of [-1,1]){
    let x=j*11+k*(4+b);
    p.rect(x-2,-10,5,11-b,ink);p.rect(x-1,-9,3,8-b,name==='Tiger'?gold:teal);
    p.rect(x-1,-3-b,6,3,white);
   }
   if(name==='Tiger'){
    p.polyline([[-15,-12],[-23,-12],[-28,-19],[-26,-27+b],[-22,-29+b]],gold);
    p.ellipse(-2,-13,18,10,ink);p.ellipse(-1,-13,17,9,gold);
    p.ellipse(0,-9,13,4,white);
    for(let k=-14;k<10;k+=5)p.tri(k,-21,k+4,-21,k+3,-12,ink);
    for(let x of [8,21]){p.disc(x,-26,5,ink,1);p.disc(x,-26,3,red,1)}
    p.ellipse(15,-18,12,11,ink);p.ellipse(15,-18,11,10,gold);
    p.ellipse(18,-13,10,5,white);p.ellipse(21,-15,3,2,ink);
    p.line(12,-21,17,-18,ink);p.line(13,-20,16,-18,ink);p.line(23,-18,25,-20,ink);
    for(let y=-26;y<-22;y+=2)p.line(14,y,21,y,ink);
    p.line(18,-26,18,-21,ink);p.line(7,-18,12,-16,ink);p.line(7,-14,11,-13,ink);
   }else{
    p.ellipse(18,-12,10,7,green);p.ellipse(21,-13,7,5,teal);p.dot(23,-14,WHITE);
    p.ellipse(-4,-16,20,15,ink);p.ellipse(-4,-16,18,14,green);
    for(let j=-1;j<=1;j++){
     let x=-4+j*11,y=-20+Math.abs(j)*4;
     p.ellipse(x,y,6,8,gold);p.ellipse(x,y,5,7,teal);p.ellipse(x,y,3,4,green);
    }
    p.rect(-24,-11,39,4,ink);p.rect(-23,-11,38,2,gold);
   }
  }
 }
});
}

