// Two additive colour passes per spirit, using the same light field as its idle loop.
// 0..31: continuous stream along +X. 32..63: one-shot burst, foot at (64,96).
// Bake each fire separately. The renderer only needs the sheet of the selected fire.
export function writeCasts({art,emit,field,blur,hash,noise,spot,dot,line,star,leaf,ring,path}){
 const {sin,cos,PI,max,min,exp,floor,abs}=Math,tau=2*PI;
 const clamp=x=>max(0,min(1,x)),fract=x=>x-floor(x);
 const bell=v=>sin(PI*clamp(v));
 const both=fn=>{fn(-1);fn(1)};
 const flare=(curve,r,p)=>{
  path(56,curve,u=>1+r*bell(u)**.58,u=>p*bell(u)**.4);
  path(42,curve,u=>2+r*bell(u)*2.7,u=>p*.24*bell(u));
 };
 function flow(id,t){
  const a=tau*t,seed=id*29+15;
  const width=[8,13,15,18,13,8,11,12,18,13,14,15,18,12,13][id];
  const bend=(v,s)=>{
   const b=v*tau-a;
   switch(id){
    case 0:return s*5*sin(b*2);
    case 1:return s*16*sin(9*v-a);
    case 2:return s*10*cos(b)+6*sin(12*v-a);
    case 3:return s*13*sin(13*v-a)+4*cos(8*v-a);
    case 4:return 7*sin(18*v)+4*sin(43*v)+s*4;
    case 5:return s*(8*sin(18*v-a)+5*sin(49*v+2*a)+3*sin(80*v-a));
    case 6:return s*11*cos(b*1.5+.5*a);
    case 7:return s*(10+3*sin(b*2));
    case 8:return s*5+5*sin(22*v)+4*sin(57*v);
    case 9:return s*7*sin(8*v-a);
    case 10:return s*15*sin(b)+4*cos(b*2);
    case 11:return s*14*(1-.58*v);
    case 12:return s*13*sin(10*v-a)+4*cos(15*v-2*a);
    case 13:return s*(7+9*sin(PI*v))+3*sin(21*v-a);
    case 14:return s*7*cos(PI*v)*sin(8*v-a);
   }
  };
  const arc=(v,s)=>[6+116*v,64+bend(v,s)*bell(v)**.74];
  // Wisps ride down both edges. Keep the head hotter than the wake.
  both(s=>{
   const curve=v=>arc(v,s);
   flare(curve,width*.32,.81);flare(curve,1.03,.99);
   for(let k=0;k<5;k++){
    const v=fract(t+k/5+.07*s),m=bell(v);
    const [X,Y]=curve(v);
    const r=s*(8+7*hash(seed+k*15));
    switch(id){
     case 0: line(X-12*m,Y,X+4,Y,1.03,m*1.3);star(X,Y,5*m,1.16*m);break;
     case 1:case 6:
      leaf(X,Y+r*.48,s*.69,m*3,m*19,m*1.26);
      line(X-6*m,Y,X+4*m,Y+r*.73*m,1.4,.83*m);break;
     case 4:case 8:
      for(let j=0;j<5;j++){
       let d=k*.2+.09;
       const [P,Q]=curve(d),e=.55+.38*sin(a-9*d+j*.24);
       line(P+j*1.2,Q+r*j*.25,P+j*1.2+2,Q+r*(j+1)*.21,1.68,e);
      }
      break;
     case 5:case 13:
      path(12,u=>[X-u*10+2*sin(17*u),Y+r*1.54*u],u=>2.3-u,m*.99);break;
     case 7:case 11:
      leaf(X,Y,.23*s,2.55,18*m,m);
      line(X-11*m,Y-r*.2,X+10*m,Y,1.4,m);break;
     case 2:case 3:case 10:case 12:
      flare(u=>[X+cos(7*u)*m*8*(1-u),Y+s*(10+8*sin(7*u)*(1-u))],1.1,m*.85);break;
     default:star(X,Y+r*.75,6,1.9*m);break;
    }
   }
   for(let k=0;k<9;k++){
    const v=fract(t+k*.618),[X,Y]=curve(v),c=hash(seed+k);
    dot(X,Y+s*(5+16*c),1.4+c,bell(v)*1.04);
   }
  });
  // A thin moving flame membrane, perforated around the individual streams.
  for(let i=6;i<122;i++){
   const v=(i-6)/116,q=v*9-8*t,feed=bell(v)**.48;
   for(let j=34;j<94;j++){
    const h=(j-64)/width;
    const n=noise(seed+h*1.54,q,8),f=noise(seed+18+h*3.7+n,q*2,16);
    const r=abs(h+.5*n)+.27*f;
    field[j*128+i]+=feed*(.24*clamp(1-r)+.26*exp(-((r-.91)**2)*21))*(.87+.48*f);
   }
  }
 }
 function impact(id,t){
  const x=63.5,y=96,seed=id*23+27;
  const rise=1-(1-clamp(t*5))**3,open=1-(1-t)**3;
  const heat=1-t*t,flash=exp(-((t-.15)**2)*125);
  const reach=[82,68,56,78,58,74,76,81,73,58,65,60,57,64,83][id];
  const count=[9,4,5,4,8,5,7,9,8,7,5,5,5,5,7][id];
  // Each column branches from the point of impact. The hot centre burns
  // away before the tips and fragments cool.
  for(let k=0;k<count;k++){
   const s=k%2===0?1:-1,d=k/(count-1)*2-1,z=hash(k*31+seed);
   const h=reach*(1-.43*abs(d))*(.86+.14*z)*rise;
   const off=d*(13+22*open);
   const curve=u=>{
    const b=u*7-8*t+z*tau;
    let X=x+off*u,Y=y-h*u;
    switch(id){
     case 0:X+=d*(8+10*u);break;
     case 1:X+=s*(5+16*u)*sin(b*.8);break;
     case 2:X+=sin(b)*u*10;Y+=u*6*cos(b);break;
     case 3:X=x+s*(9+30*u)*sin(b)+off*.31;Y+=8*u*cos(b);break;
     case 4:X+=8*d+sin(23*u)*2;break;
     case 5:X+=7*noise(k*9+15*u,t*7)+3*sin(41*u+16*t);break;
     case 6:X+=d*11+4*u*u*sin(6*t+k);break;
     case 7:X+=d*13*u;Y+=9*u*abs(d);break;
     case 8:X+=7*sin(b*1.71)*u;Y+=4*sin(16*u-12*t);break;
     case 9:X=x+off*1.45*u;Y=y-h*(1.32*u-.51*u*u);break;
     case 10:X=x+(12+32*u)*cos(b);Y+=10*sin(b)*u;break;
     case 11:X=x+d*13+18*sin(PI*u)+d*26*u;break;
     case 12:X=x+d*32*sin(4.2*u)+9*sin(b)*u;Y=y-h*u+8*sin(8*u-7*t)*u;break;
     case 13:X=x+off*(1-u)+s*8*sin(b);Y=y-h*sin(u*1.85);break;
     case 14:X=x+d*30+u*u*8*sin(b);break;
    }
    return [X,Y];
   };
   const head=clamp(rise*1.22-.21*z);
   const start=clamp(t*1.41-.38);
   const jet=u=>curve(start+(head-start)*u);
   const width=[1,2.7,4.3,2.3,4.8,1.3,2.4,4.2,4.8,2,2.1,2.1,3.8,1.8,2.9][id];
   flare(jet,width,.9*heat);flare(jet,.89,.62*heat);
   const [X,Y]=jet(.94);
   if(id===1||id===6){
    for(let j=1;j<4;j++){
     const [P,Q]=jet(j*.25);
     const dx=j%2?1:-1;
     line(P-3,Q,P+3,Q,1.18,heat);
     leaf(P+6*dx,Q-4,-dx*.7,2.53,15,heat*1.12);
    }
   }else if(id===4||id===7){
    const [P,Q]=jet(.08);
    const b=Math.atan2(Y-Q,X-P);
    leaf((P+X)/2,(Q+Y)/2,b,4.7,Math.hypot(X-P,Y-Q),heat);
   }else if(id===3||id===12){
    flare(u=>[X+11*cos(u*7)*(1-u),Y+s*9*sin(u*7)*(1-u)],2.23,heat);
   }else if(id===5){
    const [P,Q]=jet(.56);
    path(24,u=>[P+22*s*u+2*sin(21*u),Q-19*u+sin(u*14)*3.8],1.4,heat*1.32);
   }else if(id===13){
    leaf(X,Y,PI/2,3.15,13,heat);
   }else if(id===2||id===14){
    dot(X,Y,5,1.46*heat);dot(X,Y,9,.43*heat);
    leaf(X+1,Y-4,-1.3,2.68,13,.81*heat);
   }else star(X,Y,4+3*z,1.3*heat);
  }
  for(let i=0;i<36;i++){
   const z=hash(i*731+seed),w=hash(i*13+seed+9);
   const v=clamp((t-.16*w)/(1-.16*w));
   const dx=(z*2-1)*54*(1-(1-v)**2);
   const Y=y-(23+65*w)*(1-(1-v)**3)+31*v*v;
   const size=1+1.48*w,level=bell(v)**.67;
   line(x+dx,Y,x+dx*.94,Y+4*(1-2*v),size,level);
   dot(x+dx,Y,size*2.1,.34*level);
  }
  spot(x,y,46,14,.47*heat);spot(x,y,32,5,flash);
  star(x,y-3,33,flash*1.49);
  ring(x,y,8+46*open,4+14*open,2.15,heat*.79);
 }
 // Work at native detail and keep the emission fringe clear of adjacent tiles.
 for(let id=0;id<15;id++){
  const sheet=Buffer.alloc(1024*1024*4);
  for(let k=0;k<64;k++){
   if(k<32)flow(id,k/32);else impact(id,(k-32)/32);
   const near=blur(field,2),wide=blur(near,6);
   for(let i=0;i<field.length;i++)field[i]=.86*field[i]+.28*near[i]+.23*wide[i];
   emit(k,id,sheet,1024,8);
  }
  art('DiHoaCast'+id,1024,1024,sheet,'a96b701b30ce46ffac865d722711ed'+String(id).padStart(2,'0'),true);
 }
}
