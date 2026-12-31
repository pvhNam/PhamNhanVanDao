// Pixel animation for the Thanh Huyen Tong player. Match the 112 PPU sheet
// and its foot pivot so the robe shader, shadow and LAN poses still work.
import {createRequire} from 'node:module';
import {writeFileSync} from 'node:fs';
const {createCanvas,loadImage}=createRequire(import.meta.url)('@napi-rs/canvas');
const {sin,cos,round,PI,min,max}=Math;
const ease=x=>{x=min(1,max(0,x));return x*x*(3-2*x)};
const mix=(a,b,t)=>a+(b-a)*t;

export const sealTime=2.4, peak=3.32, duration=sealTime+3.32, grid=14;
export const rise=t=>ease((t-.18)/.9)*(1-ease((t-sealTime-2.46)/.68))*
 (peak+.075*sin((t-sealTime-.64)*5.2));

// The high bit marks stamps attached to the seat, below the rider in draw
// order. Petal slots still refer to the nine spirits chosen at cast time.
export function throne(t,add,shapes){
 const bloom=ease(t/.24),fade=1-ease((t-sealTime-3.04)/.26);
 if(bloom*fade===0)return;
 const pulse=Math.exp(-Math.abs(t-sealTime-.64)*10)+.72*Math.exp(-Math.abs(t-sealTime-1.78)*9);
 const size=(.26+.74*bloom)*(.45+.55*fade)*(1+.065*pulse);
 const w=(3.03+.08*sin(5*t))*size,h=(1.06+.05*sin(5*t+.5))*size;
 const stamp=(tile,slot,x,y,width,height,a,opacity)=>add(tile,128+slot,x,y,width,height,a,opacity*bloom*fade);
 stamp(5,10,0,-.14,4.1*size,1.28*size,0,.84);
 stamp(7,10,0,-.27,2.95*size,.57*size,0,.89);
 stamp(7,9,0,-.22,2.39*size,.48*size,0,.85);
 // Golden leaf tips and small pearls catch the light below the seat.
 for(let i=0;i<9;i++){
   const a=2*PI*i/9+t*1.8,x=cos(a)*1.24*size,y=(-.25+.24*sin(a))*size;
   stamp(6,i,x,y,.17,.2,0,1);
   const p=(i*.61+t*.79)%1;
   stamp(6,10,cos(i*2.4)*size*(1.29-.54*p),-.14-1.05*p,.08,.26,0,.93*sin(PI*p));
 }
 // Preserve the same nine colour masks as the airborne flower. Its base
 // passes just below the character pivot rather than through the torso.
 for(const i of [3,5,2,6,4,1,7,0,8]){
   const [x,y,r,b]=shapes[i][0];
   const k=ease((t-.017*Math.abs(4-i))/.145);
   stamp(16+i,i,((x+r)/2-392)*w*k/784,(338-(y+b)/2)*h*k/448-.09,(r-x)*w*k/784,(b-y)*h*k/448,0,.94*k);
 }
 stamp(25,9,0,h*114/448-.09,w,h,0,.86);
 stamp(27,9,0,h*114/448-.09,w,h,0,1);
 stamp(7,10,0,-.028,w*.54,.17,0,.98);
 for(let i=0;i<9;i++){
   const [x,y]=shapes[i][1],f=.082+.071*cos(t*4+i)**2;
   stamp(6,9,(x-392)*w/784,(338-y)*h/448-.09,f,2*f,.2,1);
 }
}
// Nine individual flame loops, not copies of a tinted brush. The two
// halves of the orbit straddle the player sprite, even as the seat rises.
// Bits 7/6 select rear/front seat space, bit 5 selects the spirit atlas.
export function procession(t,add,shapes){
 if(t<.41||t>sealTime+.38)return;
 for(let i=0;i<9;i++){
   const start=.41+.032*Math.abs(i-4);
   const end=sealTime+.27+.022*Math.abs(i-4);
   if(t<=start||t>=end)continue;
   const [px,py]=shapes[i][1];
   const sourceX=(px-392)*3.03/784,sourceY=(338-py)*1.06/448;
   const path=time=>{
     const emerge=ease((time-start)/.51),pull=ease((time-end+.59)/.59);
     const theta=(i-4)*2*PI/9+PI/2+(time-.86)*4.16+.43*pull;
     const depth=sin(theta),orbit=1-pull;
     // When seen head-on the front arc passes just below the folded knees.
     const x=cos(theta)*2.35*orbit;
     const y=.39+orbit*(.49+1.51*depth+.09*sin(theta*2+.7*time));
     return [mix(sourceX,x,emerge),mix(sourceY,y,emerge),depth,emerge,pull];
   };
   const [x,y,z,born,pull]=path(t);
   const slot=(z>0?128:64)+i;
   const opacity=ease((t-start)/.21)*ease((end-t)/.106);
   const size=(1.44-.135*z)*(.22+.78*born)*(1-.87*pull);
   // Connect successive positions on the curve with ever finer wisps.
   let a=x,b=y,lean=0;
   for(let j=0;j<4;j++){
     const [u,v]=path(max(start,t-(j+1)*.021));
     const len=Math.hypot(a-u,b-v),dir=Math.atan2(v-b,u-a);
     if(j===0)lean=(x-u)*1.09;
     add(3,slot,(a+u)*.5,(b+v)*.5-.16*size,len*2.04,.134*size*(1-j*.19),dir,opacity*(.83-.2*j));
     if(j===2)add(6,slot,u,v-.16*size,.138,.194,0,opacity*.87);
     a=u;b=v;
   }
   add(5,slot,x,y-.1*size,size*.94,size*.92,0,opacity*.64);
   add(Math.floor(t*60+i*13)%120,slot+32,x,y,size,size,lean,opacity);
   add(6,9+(slot-i),x,y-.16*size,.14*size,.2*size,0,opacity*.93);
 }
}

export async function bakeRider(path){
 const hero=await loadImage('Assets/Art/Sect3D/Hero_Locomotion.png');
 const canvas=createCanvas(grid*128,grid*128),c=canvas.getContext('2d');
 const ink='#131019',navy='#172139',deep='#153966',cloth='#226cac',sea='#51b6ca',pale='#a7ebe6';
 const gold='#e8a845',shine='#fff1a7',bronze='#93521d';
 const line=(color,thickness,...p)=>{
   c.beginPath();c.moveTo(p[0],p[1]);
   for(let i=2;i<p.length;i+=2)c.lineTo(p[i],p[i+1]);
   c.lineWidth=thickness;c.strokeStyle=color;c.stroke();
 };
 const poly=(color,border,...p)=>{
   c.beginPath();c.moveTo(p[0],p[1]);
   for(let i=2;i<p.length;i+=2)c.lineTo(p[i],p[i+1]);
   c.closePath();c.fillStyle=color;c.fill();
   if(border){c.lineWidth=1.7;c.strokeStyle=border;c.stroke()}
 };
 const dot=(x,y,w,h,tone)=>{c.fillStyle=tone;c.fillRect(round(x),round(y),w,h)};
 const both=fn=>{for(const side of [-1,1]){c.save();c.scale(side,1);fn(side);c.restore()}};
 for(let i=0;i<grid*grid;i++){
   const t=i*duration/(grid*grid-1),attack=t-sealTime;
   const fold=ease((t-.015)/.19)*(1-ease((attack-3.065)/.245));
   const seal=ease((t-.06)/.27)*(1-ease((attack-2.72)/.51));
   const wave=ease((attack-.26)/.24)*(1-ease((attack-.73)/.49));
   const push=ease((attack-1.59)/.19)*(1-ease((attack-1.82)/.45));
   const orbit=ease((t-.52)/.51)*(1-ease((attack+.29)/.42));
   const open=wave+.62*push,gather=seal*(1-open)-orbit*(.4+.12*sin(t*8.32));
   const breathe=sin((t-.19)*5.2),wind=sin(8*t);
   c.save();c.translate((i%grid)*128+64,Math.floor(i/grid)*128);
   c.imageSmoothingEnabled=false;c.lineJoin='round';c.lineCap='round';
   if(fold<.001){c.drawImage(hero,30,15,69,87,-34,15,69,87);c.drawImage(hero,41,102,46,22,-23,102,46,22);c.restore();continue}
   const dy=round(fold*(14-1.75*breathe)-open*2);
   const waist=91+dy,knee=round(mix(14,26,fold)),ankle=round(mix(11,-12,fold));
   // The knees go out while each heel travels inward and crosses the other shin.
   both(()=>{
     poly(navy,ink,10,waist-5,knee+4,waist+2,knee+7,waist+7,knee,waist+12,3,waist+13,-1,waist+4);
     const hem=111+fold*7;
     poly(cloth,ink,4,waist-7,14,waist-5,knee+8,hem-5,knee-1,hem,9,hem-5,1,waist+6);
     line(deep,3,10,waist,13,waist+4,knee+3,hem-4);
     line(gold,2,6,waist,11,hem-7,knee-1,hem-1,knee+7,hem-6);
     line(shine,1,knee-5,hem-3,knee,hem-1,knee+3,hem-3);
     line(ink,12,knee-3,waist+10,ankle,118);
     line('#28263f',9,knee-3,waist+10,ankle,118);
     line('#474c75',3,knee-3,waist+8,ankle,116);
     const dx=ankle<0?-1:1;
     line(ink,11,ankle,117,ankle+dx*5,118);
     line('#313044',8,ankle,117,ankle+dx*5,118);
     line('#cac2a9',1.5,ankle,121,ankle+dx*6,121);
     line(gold,2,ankle,114,ankle,119);
   });
   c.save();c.translate(0,dy);
   // Use the exact crown, face and collar of the player's down_idle frame.
   c.drawImage(hero,29,15,70,62,-35,15,70,62);
   c.drawImage(hero,50,77,28,16,-14,77,28,16);
   const closed=seal>.58&&open<.25;
   both(()=>{
     if(closed){
       line('#f3ac80',3,4,67,9,68);
       line('#28111a',1.7,4,66,7,67,11,66);
     }
     // Short hair wisps and silk streamers lift in the updraft.
     const a=fold*(3+wind*1.8+open*4);
     line(ink,3,26,66,31+a,72,36+a,71-a);
     line('#473d46',1,27,66,31+a,71,36+a,70-a);
     line('#16668a',2,18,42,27+a,49-a,35+a,46-a*.7);
     line('#6dd5ca',1,21,43,27+a,48-a);
   });
   c.restore();
   poly(cloth,ink,-6,waist,6,waist,8,waist+11,0,min(122,waist+21),-8,waist+11);
   line(gold,1.8,-6,waist,-7,waist+11,0,min(122,waist+20),7,waist+11,6,waist);
   line(sea,2,0,waist,0,waist+12);
   line(bronze,5,-13,waist-1,13,waist-1);
   line(gold,1,-13,waist-2,13,waist-2);
   poly('#1e9f88',gold,0,waist-6,5,waist,0,waist+5,-5,waist);
   dot(-1,waist-3,2,2,shine);
   // The palms meet at the heart, then open on release and again at detonation.
   both(()=>{
     const wristX=round(21-13*gather+18*open+fold*(1-seal)*4);
     const wristY=round(96+dy*.68-9*gather-20*open-orbit*(4+4*cos(t*8.32))-19*wave*(1-ease((attack-.62)/.19)));
     const ex=round(20+7*open),ey=round(85+dy-6*open-8*wave*(1-ease((attack-.62)/.19)));
     line(ink,15,15,77+dy,ex,ey,wristX,wristY);
     line(deep,12,15,77+dy,ex,ey,wristX,wristY);
     line(cloth,9,16,76+dy,ex+1,ey-1,wristX,wristY-1);
     line(gold,2,12,79+dy,18,74+dy,21,78+dy);
     const a=Math.atan2(wristY-ey,wristX-ex);
     c.save();c.translate(wristX,wristY);c.rotate(a);
     poly(sea,ink,-12,-5,0,-8,1,7,-12,5);
     poly('#3283ab',null,-12,0,-2,3,-1,6,-12,5);
     line(pale,2,-10,-3,-4,-5);
     line(gold,2,-3,-7,-2,7);
     line('#e3e0da',2,0,-6,1,6);
     c.restore();
     const x=max(4,wristX+round(4*cos(a))),y=wristY+round(4*sin(a));
     line(ink,8,x,y,x,y-1-3*seal);
     line('#d58563',5.8,x,y,x,y-2-3*seal);
     line('#ffca95',3.7,x-1,y-1,x-1,y-2-3*seal);
     dot(x-2,y-3-2*seal,2,2,'#fff3ca');
   });
   if(gather>.77&&open<.6){
     dot(-1,waist-10,2,8,shine);dot(-3,waist-7,6,2,'#ffd457');
   }
   c.restore();
 }
 writeFileSync(path+'Rider.png',canvas.toBuffer('image/png'));
}
