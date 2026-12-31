// node Tools/PixelTrial.mjs Logs/guardian-review/fx --thanh-quang
// PixelFX drawings in pixel coordinates. Author a whole pose at a time so
// that at runtime the jaw, scales and whiskers never need a separate object.
const {PI,sin,cos,pow,min,max,floor,sqrt,hypot}=Math, TAU=2*PI;
const sat=x=>max(0,min(1,x)), ease=x=>1-(1-sat(x))**2;
const fan=(n,f)=>Array.from({length:n},(_,i)=>f(i/(n-1),i));
function outline(p,pts,fill,line){
  p.poly(pts,fill);
  p.polyline([...pts,pts[0]],line);
}
function path(p,pts,w,c,a=1){
  for(let i=1;i<pts.length;i++)p.beam(...pts[i-1],...pts[i],w,c,a);
}
// Tapered, articulated ribbon. The two edges can differ in colour.
function silk(p,pts,width,fill,rim,alpha=1){
  const left=[],right=[];
  pts.forEach(([x,y],i)=>{
    const [a,b]=pts[max(0,i-1)], [c,d]=pts[min(i+1,pts.length-1)];
    const w=width*(1-i/(pts.length-1))/max(.01,hypot(d-b,c-a));
    left.push([x-w*(d-b),y+w*(c-a)]);
    right.push([x+w*(d-b),y-w*(c-a)]);
  });
  p.poly([...left,...right.reverse()],fill,alpha);
  p.polyline(left,rim,alpha);
}

function whiteDragon(p,phase,palette){
  const [ink,deep,indigo,blue,periwinkle,ice,snow,white,bronze,amber,gold,cream,throat,rose]=palette;
  const bob=sin(phase), jaw=(1-cos(phase-.6))*.5;
  // Motion propagates from the shoulders down the spine, with increasing lag
  // at the hips and a second oscillation at the fin.
  const spine=u=>[191-156*u,77+u*5+(4+20*sat(u*3))*sin(9.1*u-phase)+4*sin(17*u-phase*2)*u];
  function bone(u){
    const [x,y]=spine(u),[x1,y1]=spine(u+.001);
    const a=Math.atan2(y-y1,x-x1), r=3+12*(1-u**1.55)+1.7*sin(u*13);
    return (h,s=0)=>[x-sin(a)*h*r+cos(a)*s,y+cos(a)*h*r+sin(a)*s];
  }
  const toe=(x,y,dx,dy,near)=>{
    const u=x+dx,v=y+dy;
    path(p,[[x,y],[u,v],[u+1,v+3]],4,ink);
    path(p,[[x,y],[u,v],[u+1,v+3]],2,near?snow:periwinkle);
    outline(p,[[u-1,v+2],[u+3,v+1],[u+2,v+6],[u-3,v+9],[u,v+5]],gold,bronze);
  };
  function paw(front,near){
    const u=front?.21:.69,[x,y]=spine(u);
    const step=sin(phase+(front?0:PI)+(near?0:PI)), reach=(front?1:-1);
    const a=x+reach*(near?-11:5)+step*5,b=y+16+step*4;
    const c=a+reach*(12+step*6)+(near?1:6),d=b+11+5*cos(phase+(near?0:PI));
    const arm=[[x,y+1],[a,b],[c,d]];
    path(p,arm,10,ink);path(p,arm,8,near?blue:indigo);
    path(p,arm.map(([i,j])=>[i+1,j-1]),5,near?ice:blue);
    p.polyline(arm,near?white:periwinkle);
    for(let k=0;k<3;k++) {
      const i=a-3,j=b+k*2;
      silk(p,[[i,j],[i-6,j+k],[i-13+step*4,j-7+k*4]],2.3,near?snow:blue,deep);
    }
    p.circle(c,d,5,deep);p.circle(c+1,d-1,4,near?snow:ice);
    for(let k=-1;k<=1;k++)toe(c+k*2,d,k*6+1,4-k*k*2,near);
  }
  paw(false,false);paw(true,false);
  const [endX,endY]=spine(1);
  for(let k=-2;k<=2;k++){
    const plume=fan(14,t=>[endX+4-(33-Math.abs(k)*4)*t,endY+t*(k*8+sin(phase-8+t*4+k)*9)]);
    silk(p,plume,5,deep,indigo);
    silk(p,plume,3.5,k%2?periwinkle:ice,white);
  }
  for(let i=26;i>0;i--){
    const u=i/28,j=bone(u),t=1.9+.4*sin(i*1.4-phase);
    outline(p,[j(-.6,5),j(-1.25,-2),j(-t,-9),j(-1.05,-6),j(-.52,-8)],periwinkle,deep);
    p.poly([j(-.92,3),j(-1.25,-2),j(-t,-9),j(-.96,-4)],snow);
    if(i%4===0)p.line(...j(-.8),...j(-t,-9),cream);
  }
  const spineSteps=fan(93,bone);
  for(const [lo,hi,color] of [[-1.04,1.06,ink],[-.98,.98,blue],[-.96,.55,ice],
      [-.83,-.38,white],[.08,.58,periwinkle],[.48,.86,cream],[.83,.98,amber]]){
    for(let i=1;i<spineSteps.length;i++){
      const a=spineSteps[i-1],b=spineSteps[i];
      p.poly([a(lo),b(lo),b(hi),a(hi)],color);
    }
  }
  for(let i=0;i<33;i++){
    const u=i/34,f=bone(u);
    p.polyline([f(.43,1),f(.7,-1),f(.98,0)],bronze,.89);
    p.line(...f(.48,2),...f(.81,1),white);
    if(i>29)continue;
    for(let k=-2;k<=1;k++){
      const s=k*.33,d=(k&1)*2;
      p.polyline([f(s-.14,d),f(s,d-2),f(s+.16,d)],k<0?periwinkle:blue);
      p.line(...f(s-.08,d+1),...f(s,d),white);
    }
    if(i%3===0)p.line(...f(-.94,1),...f(-.3,-2),white);
  }
  paw(false,true);paw(true,true);

  // Face in profile. Jaw hinge is behind the upper canines.
  const face=(x,y)=>[x,y-4*bob];
  const pts=a=>a.map(([x,y])=>face(x,y));
  const shape=(a,c,l=ink)=>outline(p,pts(a),c,l);
  const mark=(a,c)=>p.poly(pts(a),c);
  const line=(a,c)=>p.polyline(pts(a),c);
  for(let j=0;j<10;j++){
    const k=j-4, start=78+k*3.3;
    const tuft=fan(12,t=>face(198-(52+cos(k*4)*13)*t,
      start+t*(k*4.5-4)+sin(t*6-phase+k*1.8)*t*9));
    silk(p,tuft,8,ink,deep);
    silk(p,tuft,6,j%3?periwinkle:ice,white);
    silk(p,tuft,3,j%3?snow:blue,white);
  }
  function antler(dx,dy,near){
    const branches=[
      [[199,64],[190,49],[175,43],[160,40],[148,31],[144,23]],
      [[181,46],[175,35],[174,24],[178,17]],
      [[167,42],[158,30],[157,20]],
      [[193,53],[189,40],[191,33]]
    ];
    for(const branch of branches){
      const t=branch.map(([x,y])=>face(x+dx,y+dy));
      silk(p,t,5,ink,bronze);silk(p,t,3.5,amber,near?cream:gold);
      silk(p,t,2,near?gold:amber,cream);
    }
  }
  antler(11,-5,false);
  shape([[201,82],[239,78],[232,86+17*jaw],[214,94],[203,91]],throat);
  mark([[203,88],[227,88+14*jaw],[221,94+8*jaw],[207,92]],rose);
  const lower=(x,y)=>[206+cos(jaw*.51)*(x-206)-sin(jaw*.51)*(y-86),
    86+sin(jaw*.51)*(x-206)+cos(jaw*.51)*(y-86)];
  for(let i=0;i<5;i++){
    const x=213+i*5;
    shape([[x,89],[x+2,83-(i===4?4:0)],[x+4,89]].map(a=>lower(...a)),white,deep);
  }
  shape([[195,89],[213,88],[233,88],[239,86],[238,93],[229,96],[212,96],[199,99]].map(a=>lower(...a)),ice);
  line([[199,92],[218,90],[235,90]].map(a=>lower(...a)),white);
  for(let j=0;j<4;j++){
    const strand=fan(12,t=>{
      const [x,y]=lower(223+j*4,94);
      return face(x-t*(31-j*4),y+t*(12+j*2)+6*sin(t*6+phase+j)*t);
    });
    silk(p,strand,4,blue,deep);silk(p,strand,2.8,white,ice);
  }
  shape([[180,62],[196,51],[207,57],[217,57],[225,68],[239,65],[245,68],[246,76],
    [240,81],[213,80],[207,88],[196,94],[181,91],[173,77]],ice);
  mark([[190,67],[204,56],[215,58],[224,70],[242,68],[238,74],[217,74],[206,81],[189,82]],white);
  antler(0,0,true);
  shape([[195,70],[178,68],[169,57],[158,53],[178,53],[192,59]],snow,deep);
  mark([[185,65],[173,58],[168,56],[180,57],[194,66]],indigo);
  shape([[210,79],[238,77],[244,77],[239,82],[216,82],[201,89]],snow,deep);
  for(let i=0;i<5;i++){
    const x=214+i*5;
    shape([[x,81],[x+4,81],[x+3,85+(i===4?6:i===0?3:0)]],white,deep);
  }
  // Upper bridge, hooked nose, gold iris, brow and cheek fan.
  shape([[220,72],[232,70],[236,65],[244,65],[248,69],[247,75],[242,78],[231,76],[220,78]],snow,deep);
  mark([[234,70],[242,67],[245,70],[242,74],[238,74]],ink);
  line([[236,71],[242,68],[244,69]],indigo);
  line([[224,73],[230,72],[232,73]],blue);
  shape([[190,64],[204,64],[214,68],[222,67],[217,75],[209,77],[199,73]],ink);
  mark([[199,67],[216,70],[211,75],[206,73]],amber);
  mark([[201,67],[215,70],[209,73]],cream);
  p.line(...face(211,69),...face(211,73),ink);
  p.glow(...face(209,71),6,gold,.46);
  shape([[215,68],[205,64],[196,64],[184,59],[178,51],[191,56],[201,54],[211,59]],white,indigo);
  line([[185,58],[200,58],[206,61]],gold);
  for(let k=0;k<4;k++){
    const x=204-k*3,y=75+k*4;
    shape([[x,y],[x-13,y-2],[x-32,y-9+k*4],[x-19,y+3],[x-22,y+6],[x-6,y+4]],k%2?ice:snow,indigo);
    line([[x-4,y+1],[x-15,y],[x-25,y-5+k*3]],white);
  }
  for(const sign of [-1,1]){
    const whisker=fan(48,t=>face(234+15*sin(t*7)-86*t*t,
      76+sign*(5+27*sin(t*2.53)+t*11*sin(t*11-phase))));
    path(p,whisker,2.7,bronze);p.polyline(whisker,cream);
    p.glow(...whisker[6],4,gold,.55);
  }
}

// Sixteen keys per stroke. One-shots include their decay, loops are sampled
// half-open so the seam does not repeat the first key.
function elements(hex){
  const [dark,violet,lavender,frost,white,smoke,red,scarlet,orange,gold,cream,sky,cyan]=
    '160d37 6942e8 ad8aff d8e7ff ffffff 403561 8a1835 f34236 ff822c ffc34a fff6b9 3877ec 7bfaff'.split(' ').map(s=>hex('#'+s));
  function nova(p,x,y,r,c){
    p.glow(x,y,r*1.35,c,.66);
    p.poly([[x-r,y],[x-r*.19,y-1],[x,y-r],[x+r*.15,y-1],[x+r,y],[x+r*.12,y+1],[x,y+r],[x-r*.16,y+1]],white);
    p.circle(x,y,r*.25,white);
  }
  function strike(p,t,i){
    const hit=1-sat((t-.25)*1.5);
    // A persistent main trunk, jittery branches, then the scattering corona.
    p.glow(64,93,45,violet,hit);
    for(let j=-2;j<=2;j++){
      const a=fan(12,(u,k)=>[64+j*17*u+(4*sin(k*24+j*31+i)+6*sin(u*10+j))*sin(u*PI),96-u*(90-16*Math.abs(j))]);
      path(p,a,j?4:14,violet,.31*hit);
      path(p,a,j?2:8,lavender,.75*hit);
      path(p,a,j?1:4,white,hit);
      if(i<10)p.glow(...a[5],15,lavender,.66*hit);
    }
    for(let k=0;k<13;k++){
      const a=k*2.4,h=13+32*(.5+.5*sin(8*k));
      const x=64+cos(a)*ease(t*1.1)*57,y=94-h*sin(t*PI)+17*sin(a)*t;
      silk(p,[[x,y],[x-cos(a)*4,y+4],[x-cos(a)*7,y+7]],2*(1-t),white,lavender,hit+.22);
      if(i+k<14)p.glow(x,y,4,lavender,.6);
    }
    nova(p,64,93,23*hit,lavender);
  }
  function fault(p,t){
    for(let k=0;k<10;k++){
      const a=2.4*k,d=52+sin(k*7)*6;
      const f=fan(9,(u,j)=>{
        const r=d*ease(t*3)*u,b=a+.18*sin(j*32+k);
        return [64+r*cos(b),77+r*sin(b)*.55];
      });
      path(p,f,5,dark,(1-t)*.84);
      path(p,f,1.5,lavender,(1-t)*.97);
      const [x,y]=f[4],[xx,yy]=f[8];
      p.line(x,y,xx+sin(k*12)*8,yy-6,smoke,1-t);
    }
    for(let k=-6;k<=6;k++){
      const a=k*.198,x=64+26*sin(a),y=79+5*cos(k*11);
      const end=ease((t-.5)*2),h=(43+19*sin(k*4.2))*ease(t*5)*(1-end);
      const u=x+sin(a)*(h*.47+end*14),v=y-cos(a)*h;
      const d=(k%2===0?7:4)*(1-end);
      const tip=[u,v],edge=[x+d,y-4],base=[x-d,y];
      outline(p,[base,[x-d,y-h*.24],tip,edge,[x,y+6]],violet,dark);
      p.poly([[x-d,y-2],tip,[x,y-5]],frost);
      p.poly([[x,y+5],tip,edge],lavender);
      p.line(...tip,x-d,y-2,white);
      p.line(...tip,x+2,y,white,.63);
      p.glow(u,v,8,lavender,1-t);
      if(k%2===0)nova(p,u+end*5,v-12*sin(PI*t),3,lavender);
    }
  }
  function fire(p,t,i){
    const s=i/16;
    for(let j=-6;j<=6;j++){
      const f=(s+j*2.61+20)%1,x=64+7*j;
      p.circle(x+sin(j)*f*10,91-81*f,2*(1-f),gold);p.glow(x,91-81*f,6,scarlet,.55);
    }
    for(let j=-4;j<=4;j++){
      const a=TAU*s+j*4.7,x=64+j*9;
      const h=(85-12*Math.abs(j))*(.89+.13*sin(a));
      const plume=fan(22,u=>[x+u*(11*sin(u*10-a)+3*cos(a-18*u)+j*2),102-h*u]);
      p.glow(x,80,h*.48,scarlet,.7);
      silk(p,plume,14,red,scarlet,.9);
      silk(p,plume,11,orange,scarlet);
      silk(p,plume.slice(0,17),9,gold,orange);
      silk(p,plume.slice(0,10),6,cream,white);
      p.glow(x,97,12,gold,.85);
    }
    p.poly(fan(44,u=>[64+(47+4*sin(u*37))*cos(TAU*u),101+8*sin(TAU*u)+2*cos(u*64+s*TAU)]),cream);
  }
  // Travel from the lower tip into a full sweep, then shed the brush into sparks.
  function crescent(p,t){
    const head=1.3-3.05*ease(t*1.69),tail=1.58-2.95*ease((t-.32)*1.4);
    for(let j=0;j<7;j++){
      const points=fan(35,u=>{
        const a=head+(tail-head)*u+.075*j,r=51-2.2*j+(j?sin(u*8+j):0);
        return [53+r*cos(a),64+r*sin(a)];
      });
      const a=sat(1.4-t*1.4);
      if(!j)path(p,points,7,frost,.28*a);
      silk(p,points,j===1?6:1.4,j<3?white:frost,white,a*(j<3?1:.48));
      if(!j)nova(p,...points[1],7*a,frost);
    }
    for(let k=0;k<22;k++){
      const u=(k*.618)%1,a=u*2.9-1.62;
      if(t<.4*(1-u))continue;
      const r=37+18*sin(k*344)+t*9;
      p.line(53+r*cos(a),64+r*sin(a),52+(r-5)*cos(a),67+(r-4)*sin(a),white,1-t);
    }
  }
  function spark(p,t){
    const power=(1-t)**1.8;
    for(let j=0;j<22;j++){
      const a=j*2.401,h=26+32*(.5+.5*sin(54*j)),r=h*ease(t*1.45+.12);
      const v=fan(6,u=>[64+r*(.64*u+.36)*cos(a),64+r*(.64*u+.36)*sin(a)+13*t*t]);
      silk(p,v,1+4*power,white,cream,1-t*t);
      if(j%4===0)nova(p,...v[5],3*(1-t),gold);
    }
    p.ring(64,64,6+45*ease(t),1,cream,.67*power);
    nova(p,64,64,41*power,cream);
  }
  function storm(p,t,i){
    const s=i/16*TAU;
    for(let j=0;j<9;j++){
      const f=fan(32,u=>[64+(9+u*46)*cos(s+j*TAU/9-u*2.6),64+(9+u*46)*sin(s+j*TAU/9-u*2.6)]);
      path(p,f,9,dark);
      silk(p,f,6,violet,lavender);silk(p,f,2,lavender,white);
      for(let k=7;k<30;k+=5){
        const [x,y]=f[k],r=6.8-k*.15+sin(32*j+k+s);
        p.disc(x,y,r,violet,.82);p.disc(x+1,y-1,r-.5,lavender,.61);
        p.glow(x,y,r+4,violet,.42);
      }
      if(j%3===0)nova(p,...f[27],3,frost);
    }
    p.ring(64,64,9+sin(s*3),2,white,.85);
  }
  function tide(p,t){
    const fall=sat((t-.52)/.48);
    for(let k=-6;k<=6;k++){
      const sign=k<0?-1:1,x=64+k*3.4,y=91+sin(k*2)*5;
      const h=47+20*cos(k*7.7), r=25+sin(12*k)*8;
      const spit=fan(18,u=>{
        const d=u*ease(t*2.3);
        return [x+sign*r*d*d+2*sin(t*8+u*12+k),y-h*sin(d*2.14)*(1-fall)+12*d*d*fall];
      });
      silk(p,spit,10*(1-fall),sky,cyan,.87);
      silk(p,spit,7*(1-fall),cyan,white);
      silk(p,spit,4*(1-fall),white,frost);
      for(let b=0;b<3;b++){
        const u=sat(t*1.13-.039*b);
        const xx=x+sign*r*u,yy=y-(h+6*b)*sin(u*PI)+7*u;
        p.circle(xx,yy,3-b,cyan,1-fall);p.circle(xx,yy-1,2-b*.6,white,1-fall);
      }
    }
  }
  function lotus(p,t){
    const open=ease(t*1.3);
    for(let k=0;k<13;k++){
      const a=TAU*k/13,r=43*open,b=[64,94],tip=[64+cos(a)*r,38+open*(17+26*sin(a))];
      const left=fan(18,u=>[64+(tip[0]-64)*u-13*sin(u*PI),94+(tip[1]-94)*u-3*sin(u*TAU)]);
      const right=fan(18,u=>[64+(tip[0]-64)*u+13*sin(u*PI),94+(tip[1]-94)*u+3*sin(u*TAU)]);
      outline(p,[...left,...right.reverse()],k<7?lavender:smoke,white);
      silk(p,fan(14,u=>[64+(tip[0]-64)*u,94+(tip[1]-94)*u]),8,frost,white);
      p.line(...b,...tip,white);p.glow(...tip,9,frost,.43);
      if(k%3===1)nova(p,tip[0],tip[1]-t*16,2.4,cream);
    }
    p.glow(64,89,29,frost,.74);
  }
  function wing(p,t,i){
    const a=i*TAU/16;
    for(let k=0;k<18;k++){
      const f=k/18,wave=sin(a-1.9*f),x=109-57*f+wave*6,y=18+91*f+7*cos(a-3*f);
      const shaft=fan(21,u=>[10+(x-10)*u+6*sin(u*PI),
        83+(y-83)*u-(18-9*f)*sin(u*PI)+wave*sin(6*u)*3]);
      silk(p,shaft,14,smoke,white);
      silk(p,shaft,11,k%3?lavender:frost,white);
      silk(p,shaft,6,white,cream);
      for(let j=9;j<18;j+=2){
        const [u,v]=shaft[j];
        p.line(u,v,u-4,v+3,lavender,.84);
      }
      if(k%5===0)nova(p,x,y,2.7,white);
    }
    for(let k=0;k<6;k++){
      const arc=fan(16,u=>[8+u*(69-6*k),83-u*(52-10*k)-12*sin(PI*u)+4*u*sin(a+k)]);
      silk(p,arc,10,smoke,cream);silk(p,arc,8,cream,white);
      silk(p,arc,5,white,lavender);
    }
  }
  function dust(p,t){
    for(let k=0;k<28;k++){
      const a=k*2.4,r=(32+sin(k*7)*11)*ease(t*1.44);
      const x=64+r*cos(a),y=73+r*.53*sin(a)-14*t*t;
      const w=(4+7*ease(t*2))*sin(t*PI)**.43;
      p.disc(x,y,w,smoke,.61);p.disc(x,y-2,w*.81,frost,.68);p.disc(x+2,y-4,w*.61,white,.59);
      const u=x+r*.16*cos(a),v=y+17*t-29*sin(PI*t);
      p.poly([[u-3,v],[u+1,v-3],[u+2,v+2],[u-1,v+1]],smoke);
      p.line(u-3,v,u+1,v-3,white);
    }
  }
  function sword(p,t,i){
    const a=i*TAU/16;
    p.glow(64,49,22,lavender,.58);
    for(const s of [-1,1]){
      const trail=fan(32,u=>[64+s*(35*u+5*u*sin(u*9-a)),13+35*u+8*u*cos(a-u*10)]);
      silk(p,trail,1.7,gold,cream);nova(p,...trail[31],2,cream);
      const side=points=>points.map(([x,y])=>[64+s*x,y]);
      outline(p,side([[0,10],[4,12],[3,28],[12,32],[20,26],[23,34],[18,42],[17,35],[10,36],[5,47],[5,101],[0,121]]),dark,lavender);
      p.poly(side([[0,34],[3,36],[4,98],[0,118]]),s===1?white:lavender);
      p.polyline(side([[1,51],[3,49],[3,98],[0,116]]),frost);
      p.polyline(side([[1,100],[2,91],[2,64],[1,60]]),white);
      p.poly(side([[0,27],[11,32],[21,28],[22,35],[18,40],[19,32],[8,37],[0,51]]),gold);
      p.polyline(side([[2,30],[11,33],[21,29],[18,36]]),cream);
      p.polyline(side([[3,30],[7,20],[6,27],[15,33]]),gold);
    }
    p.line(63,11,63,28,violet);
    for(let j=0;j<6;j++)p.line(62,12+3*j,66,10+3*j,gold);
    for(const [h,r] of [[8,4],[34,7]]){
      outline(p,[[64,h-r],[64+r*.74,h],[64,h+r+2],[64-r*.74,h]],violet,cream);
      p.line(64,h-r+2,62,h,white);
    }
    nova(p,64,45+i*4,5,frost);
  }
  return [strike,fault,fire,crescent,spark,storm,tide,lotus,wing,dust,sword];
}

export function paint(hex,cell){
  const palette='1a103e 312260 563c9b 8271d8 b7b3fa dce8ff f2fbff ffffff 864128 d58731 ffc34b fff5ab 65154c ff5a82'
    .split(' ').map(c=>hex('#'+c));
  for(let i=0;i<32;i++)
    cell(i%8*256,floor(i/8)*160,256,160,p=>whiteDragon(p,TAU*i/32,palette));
  elements(hex).forEach((draw,row)=>{
    for(let i=0;i<16;i++)cell(i*128,640+row*128,128,128,p=>draw(p,i/15,i));
  });
}
