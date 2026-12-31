// Bake in linear light density, then use the same ramp as the parent flame.
// 8x16 cells. 0..39 ignition, 40..71 flying head (loops), 72..127 collision.
export function writeSurges({art,emit,field,blur,hash,noise,spot,dot,line,star,leaf,ring,path,palette}){
 const {PI,sin,cos,max,min,floor,abs,exp}=Math,tau=2*PI;
 const sat=x=>max(0,min(1,x)),frac=x=>x-floor(x),bell=u=>sin(PI*sat(u));
 function ribbon(fn,r,p){
  path(56,fn,u=>1.1+r*bell(u)**.62,u=>p*bell(u)**.61);
  path(42,fn,u=>1+2.8*r*bell(u)**.55,u=>.23*p*bell(u));
 }
 function draw(id,frame){
  const tier=floor(id/5),e=id%5,seed=id*113+25;
  const dir=[1,-1,1,1,-1,-1,1,-1,1,-1,1,-1,-1,1,-1][id];
  const t=frame<40?frame/39:frame<72?(frame-40)/32:(frame-72)/55;
  const a=dir*t*tau;
  function ember(x,y,angle,r,v){
   if(e===0)star(x,y,3*r,v);
   if(e===1)leaf(x,y,angle,r*1.22,r*5,v);
   if(e===2)dot(x,y,1.82*r,.89*v);
   if(e===3)line(x,y,x+5*r*cos(angle),y+5*r*sin(angle),r,v);
   if(e===4)leaf(x,y,angle,1.34*r,r*3.2,v);
   dot(x,y,3.9*r,v*.22);
  }
  if(frame<40){
   // A pair of broken, inward brush strokes feeds a flame bud. The
   // travelling crests get thinner at the trailing end and shed sparks.
   const q=sat(t*1.27),up=q*q*(3-2*q),pin=sat((t-.69)/.31);
   const Y=93-55*up,turn=dir*(t*5.8+t*t*3.1),R=6+7*up+2.5*pin;
   for(let k=0;k<2+tier;k++){
    const b=turn+k*tau/(2+tier),w=44-6*(k%2);
    const swirl=u=>{
     const theta=b-dir*u*(3.85+.22*e);
     let rad=(7+w*u**.87)*(1-.82*pin*pin);
     return [64+rad*cos(theta),Y+(94-Y)*u**1.47+rad*.32*sin(theta)+u*4*sin(theta*2)];
    };
    path(64,swirl,u=>.85+bell(u)**.68*(k%2?3:6),u=>(1-u**3)*(.59+.32*sin(u*7-t*12)**2));
    path(64,swirl,u=>1+bell(u)*10,u=>bell(u)*.23);
    for(let j=0;j<12;j++){
     const f=frac(hash(seed+j*12+k)+1-t*1.64);
     const [x,y]=swirl(f),d=hash(97*j+k);
     ember(x+cos(j)*7,y-18*d*f,b,.57+.53*d,bell(f)*1.44);
    }
   }
   ring(64,96,48-36*pin,12-9*pin,1.19,.7*(1-pin),turn,5.41);
   for(let k=0;k<8+2*tier;k++){
    const side=k%2?1:-1,o=hash(k+seed),v=frac(o+t*1.51);
    const len=10+v*22*up;
    const flame=u=>[64+side*(R*(1-u)*(.5+o)+u*14*sin(a*1.2-u*3+o*12)),
       Y+3-u*len+o*4];
    path(32,flame,u=>.86+(1-u)**.75*(3+4*o),u=>bell(v)*(.82-.44*u));
   }
   dot(64,Y,R*2.4,.45);
   dot(64,Y,R*1.05,1.85);
   ring(64,Y,R,R,2.12,1.04,turn,4.46);
   star(64,Y,9+19*pin,1.32*pin);
  }else if(frame<72){
   // Advect hot gas backwards from a single bright nose. The tail
   // wraps over the top and breaks up rather than duplicating the head.
   const X=94,Y=64,warp=(e+1)*.28,bow=dir*(7+3*tier);
   for(let i=0;i<8+tier;i++){
    const j=hash(i+seed),side=i%2?1:-1,len=54+34*j;
    const jet=u=>{
     const roll=7*u-a+tau*j;
     const cross=(7+7*j)*side*(1-u)+sin(roll)*(5+4*j)*u;
     return [X-len*u+4*u*cos(roll),Y+cross+u*bow*sin(5*u-a+warp)+sin(12*u-2*a+warp)*5*u];
    };
    path(48,jet,u=>1.1+(5+6*j)*(1-u)**.82,u=>(1-u*.82)*(.48+.29*j));
   }
   for(let s of [-1,1]){
    const hook=u=>{
     const theta=u*2.35,r=15+2*sin(6*u-a+s)+4*u;
     return [X+cos(theta)*r-53*u*u,Y+s*sin(theta)*r*(1+.36*bell(u)) + u*7*sin(a+u*5)];
    };
    path(48,hook,u=>.96+3*(1-u),u=>1.32*(1-u*u));
    path(48,hook,u=>10-7*u,u=>.34*(1-u*u));
   }
   for(let k=0;k<32;k++){
    let v=frac(t+k*.618),b=k*99+a,R=17+17*v;
    let x=106-97*v,y=Y+R*sin(b);
    line(x,y,x+9*hash(k),y-1,1.09,bell(v)*.92);
    ember(x,y,0,.82,bell(v)*1.52);
   }
   dot(X,Y,32,.5);dot(X,Y,14,1.72);
   star(X,Y,22,.7);spot(X-9,Y,31,5,.8);
  }else{
   // Flame tongues roll out into a scalloped shock front. A clear opening
   // behind that front reveals the opponent and their hit reaction.
   const punch=exp(-t*17),r=5+49*(1-(1-t)**4);
   const wave=1-t,N=11+tier*4,turn=(.45+.11*e)*dir;
   for(let k=0;k<N;k++){
    const b=k*tau/N,variation=hash(seed+k*43);
    const arm=u=>{
     let v=b+turn*(u*.68+.34*t)+.09*sin(u*8+b+t*12);
     let length=r*(.63+variation*.38)*(.25+.75*u+.54*t*(1-u));
     if(e===0)v=b+.06*sin(9*u+t*7+k);
     if(e===1)v+=.12*sin(6*u-9*t);
     if(e===2)v+=.23*sin(5*u+3*t);
     if(e===3)v+=.13*noise(seed+k+8*u,t*5);
     return [64+length*cos(v),64+length*sin(v)*.77-(10+14*variation)*t];
    };
    path(40,arm,u=>1+(4+variation*7)*bell(u)**.67,u=>wave*(.66+.5*variation)*bell(u)**.6);
    const [X,Y]=arm(.72);
    dot(X,Y,10*wave,.71*wave);
    if(k%3===0)ribbon(u=>{
     const v=b+u*5.1*dir;
     return [X+9*(1-u)*cos(v),Y+9*(1-u)*sin(v)];
    },2.32,.83*wave);
   }
   const ringR=58*(1-(1-t)**7);
   ring(64,64,ringR,ringR*.74,2.12,1.7*wave**4);
   ring(64,64,ringR*.84,ringR*.64,1.16,1.24*wave**5);
   for(let k=0;k<58+24*tier;k++){
    const b=k*2.4+.47*hash(seed+k),v=hash(seed+73*k);
    const out=(1-(1-t)**(3+v*2))*59*(.51+.49*v);
    let X=64+out*cos(b),Y=64+out*.82*sin(b)+36*t*(t-1.6);
    ember(X,Y,b,.72+.74*v,1.68*wave*(.72+.27*sin(k+t*14)));
    if(k%3===0)line(X,Y,X-22*cos(b)*wave,Y-18*sin(b)*wave,1.49,1.85*wave**3);
   }
   dot(64,64,r*.86,1.14*wave**7);dot(64,64,44,2.63*punch);
   star(64,64,61,2.5*punch);spot(64,64,62,6,2.38*punch);
  }
  // Erode the flame membrane with travelling noise, preserving the hot core.
  const raw=field.slice();
  for(let y=2;y<126;y++)for(let x=2;x<126;x++){
   const h=(frame<40?1:0),i=y*128+x;
   const u=x/11+seed+h*t*3,v=y/12-t*8;
   const n=noise(u,v,8),m=noise(2.16*u+3+n,2*v,16);
   let X=x+2.02*n+.91*m,Y=y+1.76*noise(u+6.2,v,8)+.84*m;
   if(X<0||Y<0||X>126||Y>126)continue;
   const j=floor(Y)*128+floor(X),p=frac(X),q=frac(Y);
   const val=(raw[j]*(1-p)+raw[j+1]*p)*(1-q)+(raw[j+128]*(1-p)+raw[j+129]*p)*q;
   field[i]=(.27*raw[i]+.73*val)*(.87+.25*m+.28*n);
  }
  const near=blur(field,2),wide=blur(near,6);
  for(let i=0;i<field.length;i++)field[i]=.93*field[i]+.10*near[i]+.14*wide[i];
 }
 // A separate set of twenty-five exposures for the upper cut-in. Keep
 // the left side dark for live Vietnamese captions. The selected flame
 // itself is composited over the well on the right at runtime.
 // Use the actual heat ramp of each flame, including its white-hot peak.
 // First member of each tier retains the existing Unity GUID.
 const name=id=>(id<10?'DiHoaHeaven':'DiHoaSacred')+(id%5||'');
 const key=id=>((id%5)*2+(id>=10?1:0));
 for(let id=5;id<15;id++){
  const sacred=id>=10;
  const image=Buffer.alloc(2000*560*4);
  for(let i=0;i<25;i++){
   const left=i%5*400,top=floor(i/5)*112,t=i/24,turn=t*(sacred?2.44:1.25);
   const erupt=sacred?sat((i-16)/5):0,snap=sacred?exp(-abs(18-i)*.75):0;
   const cx=285+(1-sat(t*3))**2*46,R=(37+sin(turn*2)*2-6*exp(-abs(i-15)*.53)+erupt*50);
   const ramp=palette[id],col=ramp[2],P=tau*(sacred?1.8:1.17)*t;
   for(let y=0;y<112;y++)for(let x=0;x<400;x++){
    const u=x-cx,v=y-55,r=Math.hypot(u,v),a=Math.atan2(v,u);
    const grain=noise(x*.16,y*.27+i*.073),mix=sat((x-149)*.018);
    const trim=7+cos(x*.039)*1.3+grain*2+2*sin(t*5+x*.05);
    const edge=min(y,111-y),mask=min(x,399-x)-abs(56-y)*.35-5-6*grain;
    if(mask<0||edge<trim-3)continue;
    const wake=sat(1-abs(v)/55)*mix,n=noise(x*.017+turn,v*.162+2.8*grain);
    const curve=sin(3*a+turn*4+.057*r),halo=exp(-((r-R)**2)/247);
    let g=(.64+.34*curve)*halo*.6+.15*wake*(.8+n)+.05*grain;
    g+=snap*(.42+.6*sin(31*a+.92*grain)**12)*mix;
    const phi=a+P+.55*r/R;
    const scallop=R+7*cos(phi*3)+3*grain;
    g+=exp(-abs(r-scallop)*.17)*(.82+.43*sin(a*8+P));
    if(abs(r-R)<.78||abs(r-R+3)<.49)g+=1.78;
    if(abs(r-R-8)<.7 && sin(14*(a-turn))>-.09)g+=1.14;
    if(abs(r-R-11)<6 && abs(sin(8*(a+turn)))<.36*(1-abs(r-R-11)/6))g+=1.14;
    if(r<R-3)g*=.39;
    if(edge<trim+5)g*=.4;
    if(abs(edge-trim-1)<.68 || abs(edge-trim-3)<.51)g+=.56+.44*sin(x*.055+P);
    if(x<174&&edge>18)g*=.32;
    const rule=abs(x-92);
    if(abs(y-80)<.7 && rule<69 || rule+abs(y-80)<4)g+=1.35;
    const sweep=noise(x*.041-t*3,y*.73);
    if(sweep>.47 && (edge<19||x>178))g+=.8*sat((sweep-.47)*5);
    const j=((top+y)*2000+left+x)*4;
    const heat=3.999*(1-exp(-1.69*max(0,g))),index=floor(heat),blend=heat-index;
    for(let c=0;c<3;c++){
     const channel=(1-blend)*ramp[index][c]+blend*ramp[index+1][c];
     image[j+c]=min(255,9+channel*sat(.23+1.36*g));
    }
    image[j+3]=min(255,197+88*sat(g*2+.27));
   }
   for(let k=0;k<108;k++){
    const x=floor((422+hash(k*9)*400-(36+132*hash(33*k))*t)%400);
    const y=floor(12+hash(k*71)*86+sin(3*t+k)*5);
    if(x<174&&y>20&&y<89||x<26||x>380)continue;
    const tail=1+floor(hash(k+967)*(sacred?14:7));
    for(let j=0;j<tail;j++){
     let index=((top+y)*2000+x+left+j)*4;
     for(let c=0;c<3;c++)image[index+c]=min(255,image[index+c]+(col[c]+62)*(1-j/tail));
    }
   }
  }
  art(name(id)+'Intro',2000,560,image,'a29a808174624a8d998f05f2de33c0d'+key(id));
 }
 // These backplates have their own clock. The heavenly seal draws in
 // two brush strokes. The sacred sun opens like a lotus, contracts, then
 // fractures into a radial fan as the bright seed leaves the hand.
 for(let tone=5;tone<15;tone++){
  const sacred=tone>=10;
  const px=Buffer.alloc(1024*1024*4);
  for(let frame=0;frame<64;frame++){
   const t=frame/63,opening=sat(t/.36),draw=1-(1-opening)**3;
   const boom=sat((t-.664)/.336),punch=(1-boom)**3;
   const collapse=sat((t-.44)/.23)**2;
   const r=(sacred?32:37)*(.4+.6*draw)*(1-.29*collapse)+33*(1-punch);
   const fade=(1-boom)**1.4;
   const spin=.62*t+.47*collapse+boom*.15;
   const n=sacred?12:6;
   for(let i=0;i<2;i++){
    let b=spin+i*PI;
    ring(64,64,r,r,1.6,draw*fade*.95,b,PI*draw);
    ring(64,64,r-3,r-3,1.05,draw*fade*.69,-b,PI*draw);
   }
   for(let i=0;i<n;i++){
    const b=i*tau/n+spin,lift=sat(t*3.6-.36-(i%2)*.29),A=lift*fade;
    const polar=(d,q)=>[64+cos(q)*d,64+sin(q)*d];
    if(sacred){
     const l=(i%2?14:21)*lift*(1-.59*collapse);
     for(let s of [-1,1]){
      const petal=u=>polar(r+u*l,b+s*bell(u)*(.22-.09*u)+.14*u*u);
      path(28,petal,1.3,1.48*A);
      path(20,petal,u=>3*bell(u)+1,.42*A);
     }
     const vein=u=>polar(r+u*l*.87,b+.13*u*u);
     path(24,vein,u=>.85+5*bell(u),u=>bell(u)*A);
     star(...polar(r+1,b),4.2,1.47*A);
     path(12,u=>polar(r-4-8*u,b+u*.19),1.14,A);
     ring(64,64,r+5,r+5,1.07,A,b+.17,.19);
    }else{
     let end=u=>polar(r+4+11*bell(u)**1.2,b+u*.85);
     path(28,end,u=>.88+2.45*bell(u),u=>A*bell(u));
     star(...polar(r,b),5,A*2);
    }
   }
   for(let i=0;i<(sacred?56:17);i++){
    const b=i*2.4+.8*hash(i*37)+spin,v=frac(hash(i*68+9)+t*1.16);
    const lo=hash(i*6+136),R=boom>0?12+45*(1-punch)*(.41+.59*lo):58-32*v;
    const [x,y]=[64+cos(b)*R,64+sin(b)*R];
    if(boom>0&&sacred){
     const L=(.2+.8*lo)*punch*R;
     line(x,y,x-L*cos(b),y-L*sin(b),1+lo,1.2*fade);
     dot(x,y,1.8,2*fade);
    }else dot(x,y,1.6,1.82*bell(v)*fade*draw);
   }
   if(boom>0&&sacred){
    ring(64,64,59*(1-punch),59*(1-punch),3.1,punch);
    star(64,64,62,2.6*punch);
    dot(64,64,52,1.64*punch);
   }
   const halo=blur(field,4);
   for(let j=0;j<field.length;j++)field[j]+=.68*halo[j];
   emit(frame,tone,px,1024,8);
  }
  art(name(tone),1024,1024,px,'a29a808174624a8d998f05f2de33c0c'+key(tone),true);
 }
 for(let i=0;i<15;i++){
  const px=Buffer.alloc(1024*2048*4);
  for(let f=0;f<128;f++){draw(i,f);emit(f,i,px,1024,8)}
  art('DiHoaSurge'+i,1024,2048,px,'b61da0270f2e4fa8b77e63a87124e2'+String(i).padStart(2,'0'),true);
 }
}
