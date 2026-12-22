// Original PixelFX components for Huyết Ảnh Kiếm Quyết. Coordinates in atlas pixels.
// The horizontal floor plane is foreshortened, the swords above it stay upright.
const {cos,sin,PI,abs,pow,exp,round,max,min}=Math, tau=2*PI;
const clip=t=>min(1,max(0,t));
function ease(t){t=clip(t);return t*t*(3-2*t)}
function shape(p,c,...v){
 const pts=[];
 for(let j=0;j<v.length;j+=2)pts.push([v[j],v[j+1]]);
 p.poly(pts,c);
}
function line(p,a,b,c){p.line(...a,...b,c)}
export function crimson(stamp,hex,white,skills,register,sounds){
 const [ink,deep,wine,blood,ruby,flare,rose,pearl,shell,ice,slate,gold,brass]=
  '240e25 48091f 8b092c b4062f e00527 ff1335 ff5464 ffd5cb fff3eb bbfaff 585275 ffe19c a6542f'.split(' ').map(s=>hex('#'+s));
 function hot(p,a,b,r=3,k=.72){
  line(p,a,b,ruby);
  p.glowLine(...a,...b,r,flare,k);
  if(r>2)p.line(...a,...b,rose);
 }
 function star(p,x,y,r,light=flare){
  p.glow(x,y,r*1.35,light,.88);
  shape(p,white,x-r,y,x-1,y-1,x,y-r*.82,x+1,y-1,x+r,y,x+1,y+1,x,y+r*.82,x-1,y+1);
 }
 function sword(p,x,y,a,L,breeze){
  p.place(x,y,false,a);
  const s=L/90,h=-L*.24,w=3.9*s;
  // Blade axis toward the local right. Origin is the hilt-to-tip midpoint.
  const end=L*.5;
  shape(p,ink,h,-w-1,end-w*2,-w,end+1,0,end-w*2,w,h,w+1);
  shape(p,slate,h,-w,end-w*2,-w+1,end,0,end-w*2,w-1,h,w);
  shape(p,ice,h,-w+.5,end-w*2,-w+1,end,0,h,0);
  p.line(h,0,end-3,0,slate);
  p.line(h,w,end-w*2,w-1,white);
  p.beam(-end,0,h,0,4*s,ink);
  for(let n=1;n<=4;n++)p.line(h-n*4*s,-s,h-n*4*s+1,s,brass);
  for(let d of [-1,1]){
   shape(p,brass,h-4*s,0,h-1,d*9*s,h+5*s,d*10*s,h+2*s,d*6*s,h+5*s,0);
   p.line(h,d*s,h+1,d*8*s,gold);
  }
  p.circle(h,0,s*4,gold);
  p.circle(h,0,s*2,ruby);p.dot(h,-1,white);
  p.circle(-end,0,s*2.6,gold);
  p.line(-end,0,-end-5*s,s,gold);
  p.circle(-end-5*s,s,3,ink);p.circle(-end-5*s,s,2,gold);
  const tip=-end-21*s;
  shape(p,wine,-end-4*s,0,tip+2,breeze-4,tip+3,breeze+1,tip,breeze+4,-end-6*s,3*s);
  p.line(-end-6*s,1,tip+1,breeze,flare);
  p.line(-end-7*s,2,tip+2,breeze+2,rose);
  p.line(h,-2*s,end-7*s,-2*s,white);
  p.line(h+3*s,0,end-5*s,0,ice);
  p.line(h-2*s,-8*s,h+4*s,-10*s,gold);
  p.line(h-2*s,8*s,h+4*s,10*s,gold);
 }
 function ring(p,r,sy,c,k=1,offset=0,len=tau){
  const n=round(max(20,r*len*.63));
  for(let i=0;i<n;i++){
   const a=offset+len*i/n,b=a+len/n;
   const x=r*cos(a),y=r*sy*sin(a);
   p.line(x,y,r*cos(b),r*sy*sin(b),c,k);
   if(i%2===0)p.glow(x,y,7,ruby,.38*k);
  }
 }
 function seal(p,t,r,sy,style){
  const coord=(a,d)=>[cos(a)*d,sin(a)*d*sy];
  const a=t*.94;
  // Etched inner dial and the spokes of the moving outer annulus.
  for(const [v,c] of [[.10,rose],[.42,ruby],[.57,rose],[.61,flare],[.76,ruby],[.96,flare],[1,rose]])ring(p,r*v,sy,c);
  for(let i=0;i<36;i++){
   const b=i*tau/36-a;
   line(p,coord(b,.49*r),coord(b,(i%3?.54:.57)*r),rose);
   if(i%3===0){
    const pt=coord(b,.565*r);
    p.circle(...pt,1.6,white);p.glow(...pt,6,flare,.82);
   }
  }
  for(let i=0;i<3;i++){
   const b=a*.55+i*tau/3;
   hot(p,coord(b,.41*r),coord(b+tau/3,.41*r),3,.58);
   ring(p,r*.68,sy,rose,1,b,1.1);
  }
  const n=style===2?52:24;
  for(let i=0;i<n;i++){
   const b=a+i*tau/n;
   if(style===2){
    const pts=[coord(b-.045,r*.957),coord(b-.028,r*1.04),coord(b+.025,r*1.04),coord(b+.041,r*.957)];
    p.poly(pts,wine,.52);
    p.polyline(pts,rose);
    line(p,pts[1],pts[2],pearl);p.glow(...pts[1],5,ruby,.54);
    if(i%2)continue;
   }
   const pt=(v,o=0)=>coord(b+o,v*r);
   const base=pt(.77),tip=pt(.99);
   hot(p,base,tip,5,.45);
   p.polyline([pt(.74),pt(.91,.021),tip,pt(.91,-.021),pt(.74)],rose);
   line(p,pt(.792,-.04),pt(.792,.04),rose);
   p.dot(...pt(.723),white);
  }
 }
 function ground(p,t,r,sy){
  for(let j=-round(r*sy);j<=r*sy;j++){
   const w=r*Math.sqrt(max(0,1-j*j/(sy*sy*r*r)));
   for(let i=-w;i<=w;i++)p.blend(i,j,deep,.28+.067*sin(t*3+i*.3+j*.2));
  }
 }
 function fracture(p,r,t,n=13){
  for(let j=0;j<n;j++){
   const a=j*2.39996,dx=cos(a),dy=sin(a)*.48;
   let last=[0,0];
   for(let k=1;k<=9;k++){
    const v=r*k*.1;
    const jitter=sin(j*810+k*41)*r*.043;
    const b=[v*dx-jitter*dy,v*dy+jitter*dx];
    hot(p,last,b,3,.85-.056*k);
    if(k<5)line(p,last,b,pearl);
    if(k===5||k===7)p.line(...b,b[0]+r*.14*cos(a+j),b[1]+r*.12*sin(a+j),ruby,.74);
    last=b;
   }
   if(j%3===0)star(p,last[0],last[1],2+sin(t*17+j));
  }
 }
 function wave(p,x,y,sy,r,angle,len,k){
  p.place(x,y);
  const pt=(b,w)=>[w*cos(b),w*sin(b)*sy];
  for(let i=0;i<38;i++){
   const a=angle-len*(1-i/38),b=a+len/38,w=r*(.05+.11*k)*pow(i/38,1.5);
   const v=pt(a,r),u=pt(b,r);
   p.poly([v,u,pt(b,r-w),pt(a,r-w)],blood);
   p.poly([v,u,pt(b,r-w*.56),pt(a,r-w*.56)],flare);
   p.glow(...v,15,flare,.64);
   p.glow(...pt(a,r-.35*w),10,rose,.57);
   line(p,v,u,pearl);line(p,pt(a,r-w*.48),pt(b,r-w*.48),rose);
   if(i%7!==0)line(p,pt(a,r-w*.17),pt(b,r-w*.17),white);
   if(i>12 && i%2===0){
    line(p,pt(a,r-w-.9),pt(b+.04,r-w-2),rose);
    const dust=pt(b,r-1.8*w-.7*sin(i*7));
    p.dot(...dust,pearl);p.glow(...dust,5,ruby,.67);
   }
  }
  star(p,...pt(angle,r*.98),5+k*4);
 }
 // Keep only the light and floor impact here. The live blades move independently
 // at gameplay frame rate, including the three swords arriving from the caster.
 function pin(p,x,y,length,phase){
  if(phase<=0||phase>=1)return;
  const h=length*(1-ease((phase-.61)/.39));
  if(h<8)return;
  const dy=length*.72*(1-ease(phase/.27));
  p.place(x,y-dy);
  const g=-h*.76,w=h*.036;
  p.glowLine(0,0,0,-h,20,flare,.51);
  p.glowLine(0,-4,0,g,8,rose,.71);
  for(let d of [-1,1]){
   // Streaks taper as the falling sword sinks into the seal.
   const z=Math.sin(phase*19+x+d);
   p.glowLine(d*w*2,g,d*w*2,-h*1.22,6,ruby,.65);
   p.line(d*(w+3),g*.66,d*(w+3),-h*(.85+z*.18),flare);
   p.line(d*(w+6),g*.83,d*(w+6),-h*(.70+z*.15),rose);
   for(let j=0;j<10;j++){
    const f=((j*13.7+phase*3)%1);
    const i=d*(w+3+5*cos(j*x+f*4));
    p.dot(i,-f*h,rose);p.glow(i,-f*h,6,flare,.63);
   }
  }
  if(phase>=.27){
   star(p,0,0,5+18*exp(-13*(phase-.27)));
   ring(p,5+21*(phase-.27),.34,rose,.83);
   for(let i=0;i<8;i++){
    const a=i*2.4,v=23*(phase-.27);
    p.line(cos(a)*v,-abs(sin(a))*v*2,cos(a)*v*1.5,-abs(sin(a))*v*3,rose);
   }
  }
 }

 function burst(p,t,r,n){
  for(let j=0;j<n;j++){
   const a=2.39996*j,v=r*ease(t)*(.55+.45*sin(7*j)**2);
   const pt=(d,o=0)=>[cos(a+o)*v*d,sin(a+o)*v*d];
   const c=j%3===1?gold:j%3===0?white:rose;
   p.poly([pt(1),pt(.71,.048),pt(.45),pt(.73,-.048)],c);
   p.glow(...pt(.8),5,ruby,.5);
   p.line(...pt(.61),...pt(1),c);
  }
 }
 // Feather light and pigment as falling blades enter the top of the cell.
 // Otherwise a clipped glow shows the rectangular edge of the animation.
 function dissolveTop(p){
  const {color,light,w}=p.frame;
  for(let y=0;y<17;y++){
   const k=ease(y/17);
   for(let x=0;x<w;x++){
    const i=y*w+x,c=color[i],l=light[i];
    color[i]=(c&0xffffff)|(round((c>>>24)*k)<<24);
    light[i]=round((l&255)*k)|(round(((l>>>8)&255)*k)<<8)|(round(((l>>>16)&255)*k)<<16);
   }
  }
 }
 stamp('CrimsonSteel',512,128,(p,i)=>{
  const a=i*tau/16;
  sword(p,64,16,0,81,6*sin(a)+1.7*cos(2*a));
  p.glow(-48-7*cos(a),1+5*sin(a),5,flare,.84);
  if(i<9)star(p,-12+i*6,-2,1+3*sin(i*PI/9),gold);
 },4);
 stamp('CrimsonDusk',64,64,p=>{
  for(let y=-32;y<32;y++)for(let x=-32;x<32;x++)
   p.blend(x,y,hex('#140b24'),.68+.32*ease(Math.hypot(x,y)/22));
 });
 stamp('CrimsonTrail',128,16,p=>{
  for(let x=-63;x<63;x++){
   const d=(x+64)/128;
   p.glow(x,0,5,flare,d*.33);
   p.blend(x,0,pearl,d*.96);
   p.blend(x,1,rose,d*.42);
   if(x%11===0)p.dot(x,round(4*sin(x)),rose);
  }
 });
 // The same aura fits every instance of CrimsonSteel, from the orbit to the finisher.
 stamp('CrimsonJian',128,32,p=>{
  p.glowLine(-22,0,41,0,16,flare,.95);
  p.glowLine(-20,0,41,0,8,rose,.8);
  for(let side of [-1,1]){
   p.glowLine(-19,side*9,-20,0,7,ruby,.8);
   p.line(-19,side*4,35,side*4,rose,.78);
  }
  star(p,41,0,5);
 });
 stamp('CrimsonHalo',256,256,p=>seal(p,0,112,1,2));
 stamp('CrimsonContact',512,512,(p,i)=>{
  const t=(i+1)/16;
  p.fade=1-.92*t*t;
  p.glow(0,0,56*(1-t)+6,flare,1.32);
  burst(p,.18+.8*t,61,24);
  star(p,0,0,33*(1-t)+1,gold);
  for(let j=0;j<7;j++){
   const x=51*cos(j*2.4)*t,y=45*sin(j*2.4)*t;
   p.glow(x,y,11,rose,.94);
   star(p,x,y,2+4*sin(t*PI+j)**2,gold);
   if(j%2===0)shape(p,pearl,x,y-6,x+2,y,x-1,y+4,x-3,y+1);
  }
 },4);

 // A streak stretches between the two actual footsteps. The sweep is separate
 // so a short dash still gets a full size blade arc at the victim's chest.
 stamp('CrimsonRush',192,64,p=>{
  for(let j=0;j<11;j++){
   const side=j%2?1:-1;
   let prev;
   for(let x=-94+((j*37)%65);x<91;x+=2){
    const u=(x+94)/185;
    const v=side*(j*2.1*(1-u)+sin(u*6+j)*4*u);
    const col=j===0?white:j%3?rose:gold;
    const k=ease(u*2)*(1-ease((u-.87)/.13));
    if(prev)p.line(...prev,x,v,col,k*(j===0?1:.66));
    if(j<3)p.glow(x,v,8,flare,.35*k);
    prev=[x,v];
   }
  }
 });
 stamp('CrimsonCut',512,512,(p,i)=>{
  const u=(i+.5)/16,head=-2.48+4.92*ease(u/.83);
  p.fade=1-.87*ease((u-.55)/.45);
  wave(p,64,64,.73,46+5*sin(u*PI),head,1.53+1.72*sin(u*PI),1);
  ring(p,54,.73,gold,.72,head-1.73,1.38);
  ring(p,38,.73,rose,.77,head-1.15,.89);
  for(let k=0;k<12;k++){
   const a=head-(k*.31),r=38+16*sin(2*k+u)**2;
   p.line(r*cos(a),r*.73*sin(a),r*cos(a+.10),r*.73*sin(a+.10),k%3===0?gold:pearl);
  }
 },4);

 // A three-spoke eruption for Tam Tài and a second, wider blast front
 // with an eclipsed core for Huyết Ngục. Both start on the damage tick.
 function shatter(p,i,nova){
  const u=(i+.42)/16,open=1-pow(1-u,4),fade=1-ease((u-.54)/.46);
  const r=112*open,spin=(nova?-1:1)*u*1.25;
  p.place(128,160);
  p.fade=.25+.75*fade;
  ground(p,u,r,.48);
  fracture(p,r,u,nova?24:15);
  for(let n=0;n<(nova?2:1);n++){
   const rad=n?r*(.62+.24*u):r;
   ring(p,rad,.51,pearl);
   ring(p,rad-2,.51,rose);
   for(let j=0;j<6;j++){
    const a=j*tau/6+spin*(n?-1:1);
    ring(p,rad+4,.51,j%2?gold:rose,.9,a,.62);
    ring(p,rad-6,.51,white,.86,a+.16,.71);
   }
  }
  // Paired rock chips land on the receding edge of the shockwave.
  for(let j=0;j<(nova?49:29);j++){
   const a=j*2.39996,v=r*(.48+.51*sin(77*j)**2);
   const x=cos(a)*v,y=sin(a)*v*.47;
   const rise=4*u*(1-u)*(14+(nova?72:47)*cos(17*j)**2);
   const scale=(.7+2.3*sin(j*57)**2)*(.32+fade*.68);
   p.line(x,y,x-3,y,wine,.73);
   shape(p,ink,x-scale,y-rise,x+scale*.5,y-rise-2*scale,x+scale,y-rise,x,y-rise+scale*2);
   p.line(x-scale,y-rise,x,y-rise-2*scale,j%2?gold:rose);
   p.glow(x,y-rise,5,ruby,.61);
   if(j%4===0)star(p,x-v*.07,y-rise-5,2+fade*2,gold);
  }
  const beam=(1-u)**1.4;
  if(nova){
   for(let j=0;j<8;j++){
    const a=spin+j*tau/8;
    const pt=(w,h)=>[cos(a)*w,sin(a)*w*.43-h];
    const end=pt(r*.91,65*beam);
    hot(p,pt(12,12),end,9,beam);
    p.line(...pt(3,8),...end,gold,beam);
    star(p,...end,3+5*beam);
   }
   ring(p,63*open,.9,ruby,.8,PI,PI);
  }else{
   for(let j=0;j<3;j++){
    const a=-PI/2+j*tau/3;
    const tip=[cos(a)*r,sin(a)*r*.49];
    hot(p,[0,0],tip,11,.98);line(p,[0,0],tip,white);
    star(p,...tip,11*beam+2);
   }
  }
  p.glow(0,-8,68*beam+9,flare,1.16*beam);
  for(let j=-3;j<=3;j++){
   const h=(nova?137:106)*(.30+.7*beam)*(1-.18*abs(j));
   const x=j*(nova?17:10)*open;
   p.glowLine(x*.3,0,x,-h,14,flare,.96*beam);
   shape(p,j%2?rose:gold,x*.3-5*beam,0,x,-h,x*.3+5*beam,0);
   p.line(x*.3,0,x,-h*.86,white,.93*beam);
  }
  p.place(128,144);
  burst(p,.2+.77*u,nova?103:77,nova?45:22);
  star(p,0,0,3+44*beam,gold);
  dissolveTop(p);
 }
 stamp('CrimsonRupture',1024,1024,(p,i)=>shatter(p,i,false),4);
 stamp('CrimsonNova',1024,1024,(p,i)=>shatter(p,i,true),4);

 for(const [index,skill] of skills.entries()){
  // The atlas starts at 2 s. The moving cage and the last sword use the
  // combat clock directly, outside these 64 frames of falling blades.
  const s=skill.id==='HA01-5'
   ? {...skill,span:4.9,contacts:skill.contacts.slice(0,11).map(t=>t-(skill.contacts[0]-.88))}
   : skill;
  const grid=[5,6,7,8,8][index],y=index<2?128:162;
  stamp(s.fx,grid*256,grid*256,(p,i)=>{
   const u=(i+.5)/(grid*grid),t=u*s.span;
   p.fade=min(1,.32+t*6,.12+(s.span-t)*3.8);
   const hit=s.contacts.reduce((m,h)=>max(m,exp(-12*abs(t-h))),0);
   const r=110*(.21+.79*ease(t/(index===3?.23:.55))),sy=.495;
   const center=()=>p.place(128,y);
   center();
   // Loose sparks peel away from the bright rim, independently of the rotating sigil.
   for(let j=1;j<=46;j++){
    const a=j*2.4+t*.22,f=(j*.619+t*(.38+.24*sin(j)))%1;
    const x=cos(a)*r*(.55+.46*abs(sin(j*7)))+4*sin(11*f+j);
    const v=sin(a)*r*(index<2?.73:.46)-(index<2?33:77)*f;
    const shine=sin(f*PI);
    p.glow(x,v,9,ruby,shine*.85);
    p.line(x,v,x+1,v-2*shine,j%5?rose:pearl,shine);
   }
   if(index===0){
    const a=1.1-t*5;
    for(let j=0;j<3;j++){
     const b=a+j*tau/3,d=25+52*abs(.58-t);
     ring(p,d,1,ruby,.82,b,.93);
     ring(p,d+3,1,pearl,.92,b+.26,.42);
     star(p,d*cos(b),d*sin(b),4+hit*10);
    }
    if(t>.32)for(const [j,h] of s.contacts.entries()){
     if(t<h-.04||t>h+.35)continue;
     const a=j*1.93+.7;
     for(let d of [-1,1]){
      const b=a+(d===1?0:PI);
      const q=99*ease((t-h+.1)/.21);
      hot(p,[0,0],[cos(b)*q,sin(b)*q],6,.75);
      p.line(0,0,cos(b)*q,sin(b)*q,pearl);
     }
    }
    if(t>.59)burst(p,(t-.57)/.48,113,31);
   }else if(index===1){
    seal(p,t*1.6,r*.78,1,1);
   }else{
    ground(p,t,r,sy);
    seal(p,t,r,sy,index===4?2:1);
    if(index===2){
     const points=[-PI/2,PI/6,5*PI/6].map(a=>[r*.89*cos(a),r*.89*sin(a)*sy]);
     const linked=ease(t/.69);
     for(let j=0;j<3;j++){
      center();
      const [x,v]=points[j], [x2,v2]=points[(j+1)%3];
      const end=[x+(x2-x)*linked,v+(v2-v)*linked];
      hot(p,[x,v],end,14,1.2);line(p,[x,v],end,white);
      for(let d of [-3,3])hot(p,[x,v+d],[end[0],end[1]+d],4,.87);
      const along=clip((t-s.contacts[j]+.43)/.43);
      if(along>0 && along<1)star(p,x+(x2-x)*along,v+(v2-v)*along,10);
      pin(p,128+x,y+v,67,(t-s.contacts[j]+.19)/.7);
      p.place(128+x,y+v);
      ring(p,15,.44,pearl);
      star(p,0,0,5+hit*7);
      for(let k=0;k<2;k++){
       let last=[0,0];
       for(let n=0;n<=38;n++){
        const b=k*PI+n*.37+t*8;
        const pt=[(13+3*sin(n*.15))*cos(b),-n*(1.59+.43*hit)*linked+4*sin(b)];
        if(n>0)hot(p,last,pt,3,.52);
        last=pt;
       }
      }
     }
     const end=t-s.contacts.at(-1);
     if(end>-.42){
      center();
      const draw=ease(1+end/.42);
      for(const v of points){
       const b=v.map(k=>k*(1-draw));
       hot(p,v,b,10,1.1);line(p,v,b,gold);
       star(p,...b,7+draw*7);
      }
      pin(p,128,y,125,(end+.19)/.7);
     }
    }else if(index===3){
     // Leave the interior open for the moving fighter and the live cuts.
     const sweep=(t-s.contacts[0])*3.5;
     for(let j=0;j<3;j++){
      wave(p,128,y-5,sy,r*.98,sweep+j*tau/3,1.39,hit*.55);
     }
    }else{
     if(t>.76)fracture(p,r*(.72+.28*hit),t,19);
     for(let j=0;j<11;j++){
      const a=j*2.39996;
      for(let k=0;k<7;k++){
       const b=a+tau*k/7,d=k===0?18:48+41*sin(j*9+k)**2;
       pin(p,128+cos(b)*d,y+sin(b)*d*sy,81+22*cos(j+k),(t-s.contacts[j]+.16-k*.012)/.58);
      }
     }
     if(t>3.37){
      pin(p,128,y,146,(t-3.90)/.9);
      if(t>3.88){
       wave(p,128,y-34,.8,116,-3.2+6.8*ease((t-3.88)/.51),3.81,2);
       if(t>=4.1){
        p.place(128,y-34);burst(p,(t-4.02)/.72,116,55);
        p.glow(0,0,84,rose,1.65*exp(-6*(t-4.1)));
        star(p,0,0,55*exp(-5*(t-4.1)),gold);
       }
      }
     }
    }
   }
   if(index===2||index===4)dissolveTop(p);
  },grid);
  register({skill:s.id,name:s.fx,family:'crimson',w:256,h:256,x:128,y,grid,duration:s.span});
  sounds[s.id]=tone(skill,index);
 }
}

// Contact times drive both the sword chimes and the low impact layer.
function tone(s,index){
 const hz=22050,frames=round(s.span*hz),buf=Buffer.alloc(44+frames*2);
 buf.write('RIFF');buf.writeUInt32LE(buf.length-8,4);buf.write('WAVEfmt ',8);
 buf.writeUInt32LE(16,16);buf.writeUInt16LE(1,20);buf.writeUInt16LE(1,22);
 buf.writeUInt32LE(hz,24);buf.writeUInt32LE(2*hz,28);
 buf.writeUInt16LE(2,32);buf.writeUInt16LE(16,34);buf.write('data',36);buf.writeUInt32LE(frames*2,40);
 let seed=41593,low=0;
 for(let i=0;i<frames;i++){
  const t=i/hz;
  seed=(Math.imul(seed,1664525)+1013904223)>>>0;
  const noise=seed/2147483648-1;
  low+=.22*(noise-low);
  let out=(low*.19+sin(tau*t*(57+index*6))*.044)*sin(PI*t/s.span);
  for(const [j,time] of s.contacts.entries()){
   const d=t-time,f=([740,622,494,415,330][index])*(1+.125*(j%4));
   const final=j===s.contacts.length-1;
   if(index===3 && d<.035 && d>-.055){
    const u=(d+.055)/.09;
    out+=(.78*low+.061*sin(tau*u*(22+63*u)))*sin(u*PI)**2;
   }
   if(final && (index===2||index===4)){
    const bass=index===4?42:63;
    if(d<0){
     const rise=clip(1+d/.46);
     out+=rise*rise*(.31*low+.18*sin(tau*rise*(74+163*rise)))*clip(-d*14);
    }else{
     out+=.79*exp(-4.6*d)*sin(tau*(bass*d+2.7*(1-exp(-d*18))));
     out+=low*(.94*exp(-5*d)+.58*exp(-24*abs(d-.117)));
     out+=.18*sin(tau*(bass*2.06*d+.32*sin(9*d)))*exp(-4*d);
    }
   }
   if(d<0){out+=low*.7*exp(d*17);continue}
   out+=.24*exp(-d*(final?4:9))*(sin(tau*f*d)+.32*sin(tau*2.73*f*d));
   out+=exp(-d*28)*(.26*noise+.36*low);
   out+=(final?.59:.35)*exp(-d*(final?6:13))*sin(tau*(d*55+1.6*(1-exp(-d*28))));
  }
  buf.writeInt16LE(round(23800*Math.tanh(out)*min(1,t*33,(s.span-t)*14)),44+i*2);
 }
 return buf;
}
