// Procedurally animated fire cels for Kim Lien. Angles and trajectories
// are deterministic: re-rendering a frame never creates a new random plume.
import {createRequire} from 'node:module';
import {writeFileSync} from 'node:fs';
const {createCanvas}=createRequire(import.meta.url)('@napi-rs/canvas');
const {PI,sin,cos,sqrt,max,min,pow,abs,exp}=Math,tau=2*PI;
const sat=x=>min(1,max(0,x)),ease=x=>sat(x)**2*(3-2*sat(x));
const fract=x=>x-Math.floor(x),rnd=n=>fract(sin(n*2.478+40)*499.257);
const flare=(t,width)=>exp(-((t/width)**2));

function halo(c,x,y,r,core,mid,alpha=1,squash=1){
 if(r<.01||alpha<=.001)return;
 c.save();c.globalAlpha*=sat(alpha);c.translate(x,y);c.scale(1,squash);
 const g=c.createRadialGradient(0,0,0,0,0,r);
 g.addColorStop(0,core);g.addColorStop(.36,mid);g.addColorStop(1,'#ff660000');
 c.fillStyle=g;c.fillRect(-r,-r,2*r,2*r);c.restore();
}
function polygon(c,p,col,a=1){
 if(a<.002)return;
 c.save();c.globalAlpha*=sat(a);
 c.fillStyle=col;c.beginPath();
 for(let i=0;i<p.length;i+=2)c.lineTo(p[i],p[i+1]);
 c.closePath();c.fill();c.restore();
}
function stroke(c,pts,col,w,a=1){
 if(a<.002||w<=0)return;
 c.save();c.globalAlpha*=sat(a);c.strokeStyle=col;c.lineWidth=w;
 c.beginPath();for(let i=0;i<pts.length;i+=2)c.lineTo(pts[i],pts[i+1]);c.stroke();c.restore();
}
function star(c,x,y,size,col,a){
 polygon(c,[x,y-size,x+size*.13,y-size*.14,x+size*.75,y,x+size*.13,y+size*.14,
    x,y+size,x-size*.13,y+size*.14,x-size*.75,y,x-size*.13,y-size*.14],col,a);
}

function bake(out,n,w,h,render){
 const atlas=createCanvas(w*n,h*n),brush=atlas.getContext('2d');
 const frame=createCanvas(w*2,h*2),c=frame.getContext('2d');
 brush.imageSmoothingQuality='high';
 for(let i=0;i<n*n;i++){
   c.clearRect(0,0,w*2,h*2);c.save();c.scale(2,2);
   render(c,i/(n*n-1));c.restore();
   brush.drawImage(frame,(i%n)*w,Math.floor(i/n)*h,w,h);
 }
 writeFileSync(out+'.png',atlas.toBuffer('image/png'));
}

// A flame has a broad root, an advected billow and a tapering tip. Paint
// three nested fronts at different heights so the hot core trails the edge.
function jet(c,x,y,rotation,height,w,q,t,alpha){
 if(height<=.25||alpha<.01)return;
 c.save();c.translate(x,y);c.rotate(rotation);
 const wave=u=>sin(7*u-14*t+q)+.53*sin(15*u-22*t-3*q)+.15*sin(28*u-29*t);
 const cols=['#ef3608','#ff8b0d','#ffe564','#fffde5'];
 for(let layer=0;layer<4;layer++){
   const p=[],h=height*[1,.94,.78,.55][layer];
   for(let j=0;j<=44;j++){
     const side=j<22?1:-1,v=1-abs(j-22)/22,u=v*h/height;
     const d=wave(u)*(.34+.75*u)*w;
     const width=w*(1-layer*.217)*pow(1-v,.71)*(1.1+.28*wave(u*1.24+.35*side)+.14*cos(v*38+q-17*t)+.1*sin(56*v+q+side*1.3));
     p.push(d+side*width,-h*v);
   }
   polygon(c,p,cols[layer],alpha*(layer===0?.76:.97));
 }
 c.restore();
}

function floor(c,d){
 // A network of cracks propagates outwards before the second pressure front.
 const open=sat((d+.018)/.29),heat=flare(d-.09,.19)+.75*flare(d-.37,.14)+.6*flare(d-.74,.11)+.53*flare(d-1.14,.11);
 const life=(1-ease((d-1.14)/.395))*sat(d*50);
 halo(c,128,156,104,'#ffef6e','#ff770689',life*(.38+.45*heat),.36);
 for(let i=0;i<19;i++){
   const a=i*2.4+.11*sin(i),r=(58+52*rnd(i+4))*sqrt(open);
   const cs=cos(a),sn=sin(a);
   let x=128,y=156;
   for(let j=0;j<7;j++){
     const u=(j+1)/7,d=r*u,spread=12*(rnd(i*28+j)-.5);
     const X=128+d*cs-spread*sn,Y=156+.41*(d*sn+spread*cs);
     const branch=[x,y,X,Y],k=1.22-u;
     stroke(c,branch,'#290d1c',4*k,life*.75);
     stroke(c,branch,'#ff520e',2.5*k,life);
     stroke(c,branch,'#fff4a8',1.36*k,life*(.48+heat));
     if(j===3||j===5)stroke(c,[X,Y,X+sn*11,Y+cs*5,X+sn*14+cs*5,Y+cs*7+sn*2],'#ffba27',k,life);
     x=X;y=Y;
   }
 }
 // Broken rings of incandescent dust displace outwards on the horizontal plane.
 for(const onset of [0,.33,.74,1.14]){
   const p=sat((d-onset)/(onset<.5?.53:.32));
   if(p<=0||p>=1)continue;
   const r=(onset<.5?118:79)*(1-(1-p)**3);
   for(let i=0;i<16;i++){
     const a=tau*i/16+.8*p,pts=[];
     for(let j=0;j<=17;j++){
       const t=a+.43*j/17,rr=r*(.966+.038*rnd(i*7)+.008*sin(t*31+p*8));
       pts.push(128+cos(t)*rr,156+sin(t)*rr*.356);
     }
     stroke(c,pts,'#ff4b08',4+(1-p)*4,.55*(1-p));
     stroke(c,pts,'#fff5bd',.7+(1-p)*2,(1-p));
   }
 }
}

// Unlike a circular flare, the blast has a short pressure front and a column
// that keeps rising. The last two breaths follow the actual burn contacts.
function impact(c,p){
 const d=p*1.74-.2;
 const life=1-ease((d-1.22)/.31);
 const pull=ease((d+.2)/.2)*(1-ease(d/.09));
 const flash=d<0?0:exp(-d*7.6);
 const echo=flare(d-.39,.12);
 const tick=flare(d-.76,.064)+.87*flare(d-1.16,.069);
 if(d>0)floor(c,d);
 const facing=d<0?-1:1;
 // Suspended rubble contracts, then fans out on ballistic trajectories.
 for(let j=0;j<66;j++){
   const a=tau*rnd(j),u=sat(d/(.47+.66*rnd(j+12))),arc=sin(PI*u);
   const r=(d<0?1-pull:1-(1-u)**2)*(74+39*rnd(j+28));
   const x=128+r*cos(a),y=154+.32*r*sin(a)-arc*(32+64*rnd(j+174))-(d<0?44*rnd(j+90):0);
   const k=(.66+2.78*rnd(j+22))*(d<0?pull:sin(PI*sqrt(u)));
   if(k<.05)continue;
   c.save();c.translate(x,y);c.rotate(a+facing*d*(5+rnd(j+333)*7));
   polygon(c,[-1.6*k,-.3*k,k,-1.1*k,k*1.4,.5*k,-k,k],'#311623');
   polygon(c,[-1.6*k,-.3*k,k,-1.1*k,k*.65,-.26*k,-k,k],'#994028');
   stroke(c,[-k,k,-1.6*k,-.3*k,k,-1.1*k],'#ffda70',.55);
   c.restore();
 }
 if(d<0){
   halo(c,128,130,56*pull,'#ffffff','#ffb21770',pull);
   for(let i=0;i<28;i++){
     const a=2.4*i,r=(.13+1-pull)*(46+52*rnd(i));
     stroke(c,[128+cos(a)*r,130+sin(a)*r,128+cos(a)*(r+18),130+sin(a)*(r+18)],'#ffffcc',.64,pull);
   }
   return;
 }
 const rise=1-exp(-19*d),lift=1-ease((d-.25)/.38);
 const power=rise*lift;
 halo(c,128,126,113,'#fff8ac','#ff46066e',power+.43*echo,.92);
 // The sunburst has sharp pressure spikes rather than a uniform disc.
 if(d<.41){
   for(let i=0;i<66;i++){
     const a=tau*rnd(i+14),w=(1.5+.8*cos(i))*exp(-3*d);
     const n=rnd(i*4+92),r=(51+57*n)*(.28+.72*sqrt(rise));
     const q=r*ease((d-.02)/.385);
     c.save();c.translate(128,130);c.rotate(a);
     polygon(c,[q,0,(r+q)*.5,-w,r,0,(r+q)*.4,w*.72],i%4?'#fff5a4':'#fff',sat(2-5*d));c.restore();
   }
 }
 // Nine flame fronts sweep apart in a fan, then break into drifting embers.
 for(let i=-4;i<=4;i++){
   const spread=abs(i)/4,u=sat((d-.009*abs(i))/.59);
   const a=i*.345+.09*sin(d*7+i);
   const h=(.36+.64*sin(PI*sqrt(u)))*(1-exp(-u*19))*(124-24*spread);
   const hot=1-ease((u-.44)/.51);
   jet(c,128+i*1.46,148,a,h,(12-4*spread)*(1-u)+2,i*3.6,d,.97*hot);
   for(let j=0;j<3;j++){
     const l=fract(u*1.58+j*.337+.09*i),twig=a+.27*sin(i+4*j+.85);
     const dx=sin(a)*h*l,dy=cos(a)*h*l;
     jet(c,128+i*1.46+dx,148-dy,twig,h*(.28+.13*cos(i+j)),(5.4-1.1*j)*(1-u),2*i+j,d,hot*sin(PI*l));
   }
 }
 // Tall tongues return with the shockwave, then subside to a hot bed of coals.
 for(let j=0;j<23;j++){
   const i=j%2?-(j+1)/2:j/2,b=abs(i)/11;
   const q=.25+.76*rnd(i+13),l=ease((d-.12-b*.08)/.25)*(1-ease((d-.43)/.21));
   const x=128+6.47*i,y=156+sin(i*5.17)*9;
   const h=(13+11*(1-b)+echo*(56+26*(1-b))+tick*(22+10*(1-b)))*q*l*life;
   jet(c,x,y,i*.041+.08*sin(d*13+i*5.4),h,3.2+4*q,i+3,d,l*life*(.65+.32*max(echo,tick)));
 }
 const core=max(power,echo*.83);
 const pillar=pow(max(flash,echo*.64),.65);
 if(pillar>.01){
   halo(c,128,95,46,'#ffffd3','#ff9c0190',pillar,2);
   // A hot, twisting updraft with torn sides. Threads peel off into
   // separate tongues instead of stopping at a flat cap.
   const column=1-ease((d-.42)/.18),height=132*column;
   for(const s of [-1,1]){
     for(let k=0;k<3;k++){
       const q=k*1.13+s*3.8,u=d*6.4+q;
       const tip=fract(d*2.33+k*.33);
       const x=128+s*(7+9*k)*pillar;
       jet(c,x,149,s*(.11*k+.13*sin(u)),height*(.86-.12*k+.09*sin(u*1.3)),
           (6.3-k)*pillar,q,d,pillar*.79);
       // A few hot fragments caught in the updraft.
       for(let i=0;i<5;i++){
         const h=fract(tip+.2*i),a=sin(PI*h);
         const bx=128+s*(14+12*sin(q+h*4.1)+13*sqrt(h)),by=146-h*132;
         polygon(c,[bx,by,bx+1.25,by+3,bx+s*4*a,by-9,bx-2,by+2],'#ffdf5a',pillar*a);
       }
     }
   }
   jet(c,128,151,.045*sin(21*d),height*(.91+.055*sin(25*d)),10*pillar,13,d,pillar);
   for(const s of [-1,1]){
     const trace=[];
     for(let i=0;i<48;i++){
       const h=i/47,a=h*9.4-14*d,x=128+s*(4+12*pow(1-h,.56))*cos(a);
       trace.push(x,151-h*height);
     }
     stroke(c,trace,'#ff941c',4,.38*pillar);
     stroke(c,trace,'#fffbe4',1.3,pillar);
   }
 }
 halo(c,128,135,44,'#ffffff','#ffea2caa',.97*core);
 star(c,128,133,110,'#ffffeb',flash);
 // Hot decaying chips cross the darker rubble, leaving short trails.
 for(let j=0;j<136;j++){
   const seed=rnd(j*2+6),age=sat((d-seed*.46)/(.5+.68*rnd(j+55)));
   const vel=(rnd(j+2)-.5)*204;
   const x=128+vel*(1-(1-age)**2),y=154-(29+102*rnd(j+207))*sin(PI*age)+seed*24*age;
   const size=(.5+1.32*rnd(j+33))*sin(PI*age)*life;
   if(size<.035)continue;
   stroke(c,[x,y,x-vel*.06*(1-age),y+cos(PI*age)*6],'#ffc65d',size*.64,.88);
   star(c,x,y,size*1.6,'#fffcc9',.93);
 }
}
// Gold calligraphy panel. Lettering stays live for the two UI renderers.
function opening(c,p,flower){
 const bloom=ease(p*2.5),flash=flare(p-.73,.085);
 const gradient=c.createLinearGradient(0,0,400,0);
 for(const [v,col] of [[0,'#150e2400'],[.08,'#211330ed'],[.38,'#190e20'],[.7,'#6c2437'],[1,'#35132500']])gradient.addColorStop(v,col);
 polygon(c,[0,20,118,11,238,18,377,10,400,85,234,94,39,98],gradient);
 for(let i=0;i<46;i++){
   const v=fract(.57*i+p*(.6+.91*rnd(i)));
   const x=398*v,y=(i%2?93:15)+(rnd(13*i)-.5)*12;
   stroke(c,[x,y,x-74*rnd(i+311),y],i%3?'#ffd383':'#ed734e',i%4?.62:1.7,sin(PI*v)*.82);
 }
 const x=282+71*(1-bloom),y=54;
 halo(c,x,y,101,'#fff09d','#ff862561',.76+flash,.58);
 for(const [r,w] of [[52,.59],[45,.72],[41,1.2]]){
   c.beginPath();c.arc(x,y,r,0,tau);c.lineWidth=w;c.strokeStyle='#ffe480';c.stroke();
 }
 for(let i=0;i<9;i++){
   const a=tau*i/9+p*.72;
   star(c,x+48*cos(a),y+48*sin(a),4+1.3*sin(p*12+i),'#fff8b3',1);
 }
 for(let j=0;j<13;j++){
   const k=j-6;
   jet(c,x+13*k,85,k*.089,12+(.6+.4*cos(j*3.4+p*16))*37,4,j,p,.72);
 }
 const w=(.35+.65*bloom+flash*.16)*132;
 c.drawImage(flower,x-w/2,y-w*2/7,w,w*4/7);
 star(c,x,y+w*.145,12+flash*12,'#ffffcd',.97);
 halo(c,x,y+w*.145,20,'#fff','#ffdf5599');
 for(const s of [1,-1]){
   star(c,16,54+29*s,5,'#ffd981',1);
   stroke(c,[16,54+29*s,23,54+33*s,178,54+33*s,190,54+29*s,212,54+29*s],'#ffe9ab',.73,.86);
 }
}
// Upright gilded lotus protecting the cultivator. Contours grow from the
// calyx, unfurling around a transparent opening for the caster's silhouette.
function ward(c,p){
 const t=p*3.32,inward=ease(t/.64),open=ease(t/.54),release=flare(t-.64,.13);
 const blast=flare(t-1.78,.15),fire=1-ease((t-2.18)/1.14);
 const fade=ease(t/.18)*fire;
 c.save();c.globalAlpha=fade;c.translate(128,160);
 const breath=.95+.042*sin(t*7)+.1*release+.06*blast;
 c.scale(breath,breath);
 const L=98*(.28+.72*open);
 halo(c,0,-26,114,'#fa492233','#ffa80d26',.76+release);
 // Emblem behind the shoulder, with hot dashes moving down its edge.
 for(let ring=0;ring<3;ring++){
   c.beginPath();
   c.arc(0,-22,(.6+ring*.16)*L,p*(ring%2?-2:2),p*(ring%2?-2:2)+tau*open);
   c.strokeStyle=['#f5b93788','#ffa234cc','#ffdd7788'][ring];
   c.lineWidth=[1.3,.79,.53][ring];c.stroke();
 }
 for(let i=0;i<72;i++){
   const a=i*tau/72+t*.36,r=.87*L;
   c.save();c.translate(cos(a)*r,sin(a)*r-22);c.rotate(a);
   if(!(i%8)){
     polygon(c,[-4,0,0,2,8,0,0,-2],'#fff9bc',.84);
     star(c,0,0,4.6+1.5*sin(i+8*t),'#fffff3',1);
   }else stroke(c,[0,0,1+i%3,0],'#ffe07e',.9,.77);
   c.restore();
 }
 // Nine hollow, flame-edged petals, nested enamel lines and glowing tips.
 for(const i of [4,-4,3,-3,2,-2,1,-1,0]){
   const bloom=ease((t-.027*abs(i))/.37);
   const a=i*(.065+.354*open)+.028*sin(t*6+i);
   const height=(128-6*abs(i))*(.35+.65*bloom)*(1+.046*cos(t*6-i));
   const w=(20+3*open)*(1-.068*abs(i));
   c.save();c.translate(0,7);c.rotate(a);
   const col=c.createLinearGradient(0,-height,0,0);
   col.addColorStop(0,'#ffffc7');col.addColorStop(.08,'#ffbb3ecb');
   col.addColorStop(.47,'#ef43284a');col.addColorStop(1,'#700d2700');
   for(let side of [-1,1]){
     c.save();c.scale(side,1);
     c.beginPath();c.moveTo(0,0);
     c.bezierCurveTo(w*.6,-height*.4,w*1.42,-height*.48,0,-height);
     c.bezierCurveTo(w*.26,-height*.66,w*.53,-height*.56,0,0);c.fillStyle=col;c.fill();
     for(let k=0;k<2;k++){
       const u=(k?.66:1)*w;
       c.beginPath();c.moveTo(0,0);
       c.bezierCurveTo(u*.6,-height*.4,u*1.42,-height*.48,0,-height*(1-k*.13));
       c.strokeStyle=k?'#ffb635c2':'#ff76227a';c.lineWidth=k?.8:3.7;c.stroke();
       c.strokeStyle=k?'#ffe58b99':'#fff4bf';c.lineWidth=k?.45:1.03;c.stroke();
     }
     c.restore();
   }
   const d=height*.78;
   polygon(c,[0,-d-11,4,-d,0,-d+7,-4,-d],'#ff953a');
   polygon(c,[0,-d-9,2,-d,0,-d+4,-2,-d],'#fff8d0');
   halo(c,0,-height,11+4*blast,'#fffc9a','#ff8c116e',.88);
   star(c,0,-height,4+5*release+2*cos(i*1.9+t*9),'#ffffe7',.94);
   c.restore();
 }
 // Asymmetric sheet of pale gold fire sweeps into the base.
 for(const side of [-1,1]){
   for(let j=0;j<6;j++){
     const arc=[],seed=j*.81;
     for(let i=0;i<=36;i++){
       const u=i/36,k=sin(u*PI);
       const y=(36-j*2)*cos(u*1.24)-u*u*(30+12*sin(seed+t*7))+
        (4*sin(u*12-t*8+seed)+8*sin(u*6-t*6+seed))*k;
       arc.push(side*(6+u*(84+j*4)*inward),y);
     }
     stroke(c,arc,j%2?'#ff5a0b':'#ffd553',2.2,.28);
     stroke(c,arc,j%2?'#ffbb39':'#ffffb3',.78,.85);
   }
 }
 for(let i=0;i<39;i++){
   const h=fract(p*3.9+rnd(7*i)),q=sin(h*PI);
   const x=(rnd(i+3)-.5)*204*(1-.37*h);
   star(c,x,41-h*160,1.1+2*q*rnd(i),'#ffef94',q);
 }
 c.restore();
}
export function bakeLotus(out,flower){
 bake(out+'Ward',8,256,256,ward);
 bake(out+'Blast',8,256,256,impact);
 bake(out+'Intro',5,400,112,(c,p)=>opening(c,p,flower));
}
