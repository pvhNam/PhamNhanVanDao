// PixelFX key drawings for the martial schools. Regenerate with PixelTrial.mjs --thanh-quang.
// The first six poses gather, key six contacts, the remaining nine follow through.
// All coordinates are authored around the centre of a 100-unit square.
import {focalPose,bladeStamps,lighting} from './PixelKiem.mjs';
import {paintImperial} from './PixelDeKiem.mjs';
const {sin,cos,PI,pow,min,max,abs,hypot,sqrt,floor,atan2}=Math,T=PI*2;
const sat=x=>max(0,min(1,x)), ease=x=>1-(1-sat(x))**2;
const seq=(n,f)=>Array.from({length:n},(_,j)=>f(j/(n-1),j));
const point=(x,y,r,a,b=1)=>[x+r*cos(a),y+r*sin(a)*b];
const mix=(x,y,t)=>x+(y-x)*t;

// Two rows of eight square frames for each wide shot, to the right of the dragon.
const focal=[24,26,27,59,89,90,94];
export function tile(i,k){
  if(i<0||i>=100||i===29||i===44||i===49||k<0||k>=16)return null;
  const row=focal.indexOf(i);
  if(row>=0)return [2048+(k%8)*256,(row*2+floor(k/8))*256,256];
  if((i>=60&&i<70)||i>=90){
    const n=(i-(i>=90?80:60))*16+k;
    return [4096+n%18*224,floor(n/18)*224,224];
  }
  const n=(i-(i>29)-(i>44)-(i>49)-(i>69?10:0))*16+k;
  return [n%50*160,4096+floor(n/50)*160,160];
}

export function paintPeaks(hex,cell){
  const palette='130f2a 30204d 59468b 8874da c8b3ff 6130a2 b750ff 90173c ef3651 ff7643 ab4d27 f8ae32 ffde77 fff2bc ffffff deffff 64faff 299cf6 234ccb 0a4550 09ad94 52ffb4 bbff74 5dba43 fc94c9 fbd7e9 d75091 544563 a39198 d9c9bd 77442c'.split(' ').map(v=>hex('#'+v));
  for(let i=0;i<100;i++)for(let k=0;k<16;k++){
    const rect=tile(i,k);
    if(!rect)continue;
    const [x,y,w]=rect;
    if(w===256)cell(x,y,w,w,null,px=>focalPose(px,w,i,k));
    else {
      const samples=[22,45,47,52,57].includes(i)?1:2;
      cell(x,y,w,w,p=>pose(p.place(w*samples/2,w*samples/2),w*samples*.01,palette,i,k),
        (px,n)=>lighting(px,n),samples);
    }
  }
  bladeStamps(cell);
  paintImperial(cell);
}

function pose(p,scale,colors,index,k){
  const [ink,night,slate,iris,lilac,purple,magenta,wine,red,flame,rust,amber,gold,cream,white,frost,
    cyan,blue,azure,deep,jade,mint,lime,leaf,pink,blush,rose,stone,clay,sand,wood]=colors;
  const t=k/15,a=k*T/16,charge=ease((k+1)/7),fall=sat((k-6)/9),release=ease(fall),beat=sin(PI*fall);
  const key=(1+floor(index/2))*10+index%2+1;
  const dot=(x,y,r,c,b=1)=>p.disc(x*scale,y*scale,r*scale,c,b);
  const glow=(x,y,r,c,b=.6)=>p.glow(x*scale,y*scale,r*scale,c,b);
  const line=(q,c,w=1,b=1)=>{
    for(let i=1;i<q.length;i++){
      const [x,y]=q[i-1],[xx,yy]=q[i];
      if(w*scale<1.15)p.line(x*scale,y*scale,xx*scale,yy*scale,c,b);
      else p.beam(x*scale,y*scale,xx*scale,yy*scale,w*scale,c,b);
    }
  };
  const poly=(q,c,edge)=>{p.poly(q.map(([x,y])=>[x*scale,y*scale]),c);if(edge)line([...q,q[0]],edge,1)};
  const disc=(x,y,rx,ry,c,edge)=>poly(seq(25,u=>point(x,y,rx,u*T,ry/rx)),c,edge);
  const arc=(x,y,r,sy,start,sweep,c,w=1)=>line(seq(31,u=>point(x,y,r,start+u*sweep,sy)),c,w);
  const star=(x,y,r,c)=>{
    if(r<=0)return;
    glow(x,y,r*1.42,c,.85);
    poly([[x-r,y],[x-1,y-1],[x,y-r*1.3],[x+1,y-1],[x+r,y],[x+1,y+1],[x,y+r*1.3],[x-1,y+1]],white);
    dot(x,y,r*.31,white);
  };
  function gem(x,y,w,h,c){
    poly([[x,y-h],[x+w,y],[x,y+h],[x-w,y]],c,ink);
    poly([[x,y-h+1],[x-w+1,y],[x,y+1]],white);
    line([[x-w*.8,y],[x,y+h-.5],[x+w*.75,y]],cream);
    glow(x,y,w*2,c,.48);
  }
  function silk(points,width,c,rim,full=false){
    const l=[],r=[];
    for(let i=0;i<points.length;i++){
      const [x,y]=points[i], [x1,y1]=points[max(0,i-1)], [x2,y2]=points[min(points.length-1,i+1)];
      const u=i/(points.length-1);
      const w=width*(full?sin(PI*u):1-u)/max(.001,hypot(x2-x1,y2-y1));
      l.push([x-w*(y2-y1),y+w*(x2-x1)]);r.push([x+w*(y2-y1),y-w*(x2-x1)]);
    }
    poly([...l,...r.reverse()],c);
    line(l,rim);
  }
  function swirl(x,y,r,ang,sweep,sy,c,w=3){
    silk(seq(23,u=>point(x,y,r*(1-.22*u),ang+sweep*u,sy)),w,c,white,true);
  }
  function petal(x,y,r,angle,w,c,rim=white){
    const path=seq(11,u=>point(x,y,r*u,angle+.12*(1-u)));
    silk(path,w,c,rim,true);
    line([path[1],path[7]],rim);
  }
  function sparks(x,y,n,r,c,b=fall){
    for(let j=0;j<n;j++){
      const angle=j*2.4+.11*index, rr=r*(.67+.3*sin(j*12.3))*ease(b+.12);
      const [u,v]=point(x,y+8*b*b,rr,angle,.82);
      if(j%4===0)star(u,v,(4-b*2),c);
      else silk([[u,v],point(u,v,4+6*(1-b),angle+PI)],1.7,c,cream);
    }
  }
  function zap(start,end,c,jitter,seed=0){
    const pts=seq(13,(u,j)=>{
      const d=sin(u*PI)*jitter;
      return [mix(start[0],end[0],u)+d*sin(7*j+k*2+seed),mix(start[1],end[1],u)+d*cos(j*37+k+seed)];
    });
    line(pts,c,3);line(pts,white);
    glow(...pts[5],12,c);
  }
  function seal(x,y,r,ratio,c,count,angle){
    arc(x,y,r,ratio,0,T,c,2);
    arc(x,y,r*.84,ratio,0,T,cream);
    for(let j=0;j<count;j++){
      const b=angle+j*T/count;
      const [u,v]=point(x,y,r*.94,b,ratio);
      line([point(x,y,r*.72,b,ratio),point(x,y,r*.72,b+2*T/count,ratio)],c);
      if(j%2)dot(u,v,1.9,white);else gem(u,v,2.4,3.8,c);
    }
  }
  function lotus(x,y,r,n,c,side){
    for(let z=1;z>=0;z--)for(let j=0;j<n;j++){
      const b=PI*(j/(n-1)-.5)*1.03*(.28+.72*charge)-PI/2;
      const h=(.8+.2*sin(7*j+a))*r*(z?1:.76);
      petal(x,y,h,b+z*.12,h*.17,z?c:side,z?white:cream);
    }
    glow(x,y-5,r*.65,c,.82);star(x,y-5,5,side);
  }
  function branch(x,y,h,lean,shade){
    const b=j=>[x+lean*j+2*sin(a+j*3)*j,y-h*j];
    for(let j=0;j<4;j++){
      const v=b(j/4),u=b((j+.97)/4);
      line([v,u],deep,4);line([v,u],shade,2);
      line([[u[0]-2,u[1]],[u[0]+2,u[1]]],cream);
      if(!j)continue;
      for(const d of [-1,1])petal(...u,5+h*.15,-1.57+d*(.89+.19*sin(j+a)),2.2,d===1?mint:jade,lime);
    }
  }
  function cloud(x,y,r,c,b){
    for(let j=0;j<6;j++){
      const [u,v]=point(x,y,r*.48,j*T/6,.45);
      dot(u,v,r*(.41+.12*sin(6*j+a)),c,b);
      dot(u,v-1.5,r*.27,lilac,b*.45);
    }
    glow(x,y,r*1.4,c,.59);
  }
  function leafstorm(n,c,spread,tilt){
    for(let j=0;j<n;j++){
      const u=(t*1.22+j*.618)%1,theta=u*spread+tilt;
      const [x,y]=point(1,0,24+11*sin(17*j+a),theta,.94);
      petal(x,y,10+4*sin(j*3),theta+PI/2,2.3+cos(5*j+a),j%3?c:gold);
      if(j%4===0)star(x,y,3,c);
    }
  }
  function koi(x,y,size,angle,c){
    const curve=seq(12,u=>point(x,y,u*size,angle+u*.49+u*.2*sin(8*u-a*2)));
    silk(curve,size*.19,c,white,true);
    dot(x,y,size*.13,white);dot(x+1,y,1,ink);
    for(const s of [-1,1])petal(...curve[10],size*.39,angle+.49+s*.51,size*.068,c);
    line(curve.slice(2,7),cream);
  }
  function flask(x,y,q,c){
    glow(x,y,28,c);
    for(const [h,r] of [[4,13],[-9,8]]){
      dot(x,y+h*q,r*q+1.5,ink);dot(x,y+h*q,r*q,c);dot(x-2*q,y+(h-2)*q,r*.75*q,amber);
      arc(x,y+h*q,r*.76*q,1,3.2,1.7,cream,2);
    }
    line([[x,y-14*q],[x,y-20*q]],wood,6*q);
    line([[x-6*q,y-20*q],[x+6*q,y-20*q]],gold,3*q);
    line([[x-8*q,y-4*q],[x+7*q,y-6*q]],wine,4*q);
    silk([[x+4,y-5],[x+15,y-8],[x+22,y+sin(a)*8]],3,red,gold);
    gem(x,y+5,4,6,c);
  }
  function shield(x,y,r,c,core){
    const z=(u,v)=>[x+u*r,y+v*r];
    for(const s of [-1,1]){
      poly([z(0,-1),z(s*.84,-.64),z(s*.71,.33),z(0,1.07)],s===1?night:slate,ink);
      line([z(0,-1),z(s*.84,-.64),z(s*.71,.33),z(0,1.07)],gold,3);
      line([z(0,-.8),z(s*.68,-.54),z(s*.53,.22),z(0,.91)],c,2);
      poly([z(0,.53),z(.14*s,-.21),z(s*.57,-.5),z(s*.33,.18)],c,cream);
    }
    gem(x,y,r*.26,r*.45,core);glow(x,y,r*.66,c);
  }
  function lantern(x,y,q,c){
    glow(x,y,23*q,c);
    disc(x,y,11*q,14*q,red,gold);
    disc(x,y,7*q,13*q,c,cream);
    for(const s of [-1,1])line([[x-7*q,y+s*12*q],[x+7*q,y+s*12*q]],wood,4*q);
    silk([[x,y+12*q],[x+3*q,y+17*q],[x+7*q*sin(a),y+24*q]],2,gold,red);
    star(x,y,6*q,gold);
  }
  function feather(x,y,angle,r,c){
    const pts=seq(15,u=>point(x,y,r*u,angle+.28*sin(PI*u)));
    silk(pts,r*.18,c,white,true);
    for(let j=4;j<13;j+=2)line([pts[j-2],point(...pts[j],r*.13,angle-1.02)],cream);
    line(pts,white);
  }
  function shards(x,y,n,r,c,sy=1){
    for(let j=0;j<n;j++){
      const b=j*2.4,dist=r*(.23+.72*release+cos(17*j)*.11);
      const [u,v]=point(x,y-9*beat,dist,b,sy);
      const h=(4+sin(j)*2)*(1-.72*fall);
      gem(u,v,.52*h,h,j%2?c:frost);
    }
  }

  // Căn bản. Each exercise has its own breathing or footwork accent.
  function basics(){
    switch(key){
      case 11:
        for(let j=0;j<3;j++){
          const q=seq(25,u=>point(0,0,(39-21*charge)*(1-u*.81),a*1.5+j*T/3+u*4));
          silk(q,6,mint,white);star(...q[3],4,cyan);
        }
        dot(0,0,9*charge,jade);star(0,0,11*charge,lime);break;
      case 12:
        for(let j=0;j<5;j++){
          const u=(t+j*.2)%1;
          arc(0,20-34*u,8+24*sin(u*PI),.28,u*5,5.5,cyan,2);
          star(...point(0,20-34*u,8+24*sin(u*PI),u*5,.28),3,white);
        }
        gem(0,-8-12*release,9*charge,15*charge,blue);break;
      case 21:
        for(let j=0;j<5;j++){
          let y=-22+11*j;
          silk(seq(13,u=>[38-78*u,y+sin(u*5+a)*6]),6-j*.53,j%2?jade:mint,white);
        }
        feather(20+7*sin(a),1,PI+.26,51,frost);break;
      case 22:
        for(let j=-1;j<=1;j++)feather(18-42*t,16+j*12,5.66+j*.37+.3*sin(a),42,cyan);
        swirl(0,0,35,a,3,.79,blue,3);break;
      case 31:
        leafstorm(16,lime,4.9,-2.2);
        swirl(-2,1,36,a-2.8,2.36,.94,jade,7);break;
      case 32:
        for(let j=-2;j<=2;j++)branch(j*12,27,57*ease(3*t-.21*abs(j)),j*5,j%2?leaf:lime);
        sparks(0,25,19,43,lime);break;
      case 41:
        for(let j=0;j<3;j++)swirl(0,9+j*5,34-5*j,a+j*T/3,4.5,.41,blue,5);
        koi(...point(0,8,18,a,.5),21,a+1.2,cyan);break;
      case 42:
        for(const j of [0,PI]){
          koi(...point(0,0,22,a+j),24,a+j+1.18,j?mint:azure);
          swirl(0,0,31,a+j+.8,1.9,1,j?cyan:mint);
        }
        star(0,0,5+4*sin(a),cyan);break;
      case 51:
        for(const j of [-1,1])branch(j*8,32,39*charge,j*9,jade);
        lotus(0,19,49*charge,7,mint,lime);sparks(0,-10,12,32,cream);break;
      case 52:
        for(let i=0;i<4;i++){let u=(t+i*.25)%1;cloud(8*sin(a+u*5),-6-u*32,5+8*u,mint,.8-u*.5)}
        flask(-5,14,1.18,jade);break;
      case 61:
        for(let j=0;j<4;j++){
          const vine=seq(18,u=>[-37+u*73,-18+5*j+14*sin(u*5-a+j*.27)]);
          silk(vine,2,mint,white);
          for(let i=3;i<17;i+=4)petal(...vine[i],11,1.4+.57*sin(a+i),2,jade,lime);
        }
        break;
      case 62:
        for(let j=0;j<3;j++){
          swirl(-2,1,39-6*j,-2.9+t*3+j*.74,2.57,1,j%2?cyan:blue,5);
          feather(...point(0,0,34,a+j*T/3),a+j*T/3+1.9,16,frost);
        }break;
      case 71:{
        const open=.22+.78*sin(t*PI);
        for(let i=0;i<12;i++)petal(...point(0,0,26,i*T/12,.55),10,i*T/12,3,amber);
        disc(0,0,30,16*open,night,gold);dot(0,0,11*open,amber);gem(0,0,3,12*open,cream);
        star(5,-3,4+3*sin(a),cream);break;}
      case 72:
        for(const side of [-1,1])lantern(side*23,4+16*sin(a+side),.57,amber);
        lantern(0,15-25*charge,1.25,gold);break;
      case 81:
        for(let j=0;j<5;j++)petal(0,24,51,-PI/2+(j-2)*.36*charge,5,mint);
        shield(0,2,24*charge,blue,cyan);star(-13,3-20*release,4,frost);break;
      case 82:
        for(let j=-1;j<=1;j++){
          let h=(58-14*abs(j))*charge+4*sin(a+j);
          poly([[j*21-8,27],[j*21-6,27-h],[j*21+6,27-h],[j*21+8,27]],azure,cyan);
          gem(j*21,27-h,7,9,frost);
        }
        arc(0,20-25*release,37,.36,a,5.46,white,2);break;
      case 91:
        for(let j=0;j<5;j++){
          const b=a+j*T/5,u=point(0,0,37-30*t,b);
          silk(seq(20,f=>point(0,0,37*(1-f*t),b+f*2.1)),3,magenta,lilac);
          star(...u,5,lilac);
        }
        dot(0,0,14*t,purple);star(0,0,19*t,white);break;
      case 92:
        for(let j=0;j<6;j++){
          const b=j*T/6+a*.37,[x,y]=point(0,0,26-10*charge,b);
          poly(seq(7,u=>point(x,y,9,u*T+a*.37)),night,cyan);
          dot(x,y,3,blue);glow(x,y,8,cyan);
        }
        gem(0,0,7,10,white);break;
      case 101:
        for(const s of [-1,1]){
          const q=seq(29,u=>[s*19*sin(u*9-a),34-68*u]);line(q,blue,4);line(q,frost);
          for(let j=0;j<4;j++)star(...q[(7*j+k)%28],4,mint);
        }
        break;
      case 102:
        for(let j=0;j<8;j++){
          const b=j*T/8;zap(point(0,0,5,b),point(0,0,24+15*release,b),blue,5,j);
          petal(...point(0,0,12+14*release,b),14,b,4,lilac);
        }
        star(0,0,14+6*beat,cyan);break;
    }
  }

  // The local origin is the guard. Draw the cutting edge and bevel separately at small sizes.
  function blade(x,y,b,h,c,trim=gold){
    const v=(u,w=0)=>[x+h*(u*cos(b)-w*sin(b)),y+h*(u*sin(b)+w*cos(b))];
    line([v(-.31),v(.12)],ink,h*.15);line([v(-.31),v(0)],wood,h*.076);
    for(const d of [-1,1]){
      poly([v(0),v(.12,.105*d),v(.8,.06*d),v(1)],d===1?c:frost,white);
      poly([v(-.04),v(-.09,.19*d),v(.1,.27*d),v(.035,.15*d),v(.16)],trim,rust);
    }
    line([v(.08),v(.91)],c,h*.04);gem(x,y,h*.063,h*.084,c);
    dot(...v(-.31),h*.052,trim);glow(...v(.75),h*.31,c,.72);
  }
  function swords(){
    switch(key){
      case 111:
        for(let j=-1;j<=1;j++)branch(12*j,33,(57+11*cos(j*2))*charge,11*release+4*j,mint);
        swirl(1,-1,41,-4+t*5,2.61,.94,jade,6);
        silk([[-39,30-18*t],[2,-3],[40,-33+16*t]],4,mint,white,true);
        sparks(0,0,13,41,lime);break;
      case 112:
        for(const d of [-1,1]){
          swirl(0,0,39,t*4+d*1.57,2.7,1,azure,4);
          blade(d*14,14,-PI/2-d*(.17+.76*charge-.27*beat),55,blue);
        }
        star(0,2,7+11*beat,cyan);break;
  case 121:{
    // The opening seal is edge-on, normal to the outgoing crescents.
    const r=36*charge;
    for(let j=0;j<2;j++){
      arc(0,0,r*(.39-.09*j),2.55,a+j*PI,T-.21,lilac,2);
      arc(0,0,r*(.37-.09*j),2.55,a+j*PI,T-.21,white,.81);
    }
    for(let j=0;j<8;j++){
      const b=j*T/8+a*.44;
      line([point(0,0,r*.28,b,2.55),point(0,0,r*.38,b+.38,2.55),point(0,0,r*.28,b+.78,2.55)],frost,.74);
      if(j%2===0)star(...point(0,0,r*.36,b+.38,2.55),3,white);
    }
    glow(0,0,15,lilac,.86);star(0,0,4+11*beat,white);
    break;}
      case 122:
        for(let j=0;j<6;j++){
          const b=j*PI/3+.85*t,r=32*charge+8*release;
          line([[0,0],point(0,0,r,b)],blue,4);
          line([[0,0],point(0,0,r,b)],frost);
          for(const d of [-1,1])for(const q of [.42,.68])petal(...point(0,0,r*q,b),r*.32,b+d*.81,2.7,cyan);
          gem(...point(0,0,r,b),3,6,frost);
        }
        shards(0,0,15,37,cyan);star(0,0,10,cyan);break;
      case 132:
        for(let j=0;j<3;j++)swirl(0,0,24+j*8,a*.75+2.1*j,3.7,1,j===1?red:amber,4);
        leafstorm(24,flame,T,.47);blade(-15,10,-.46-.25*charge,51,amber);break;
      case 151:
        for(let j=0;j<4;j++){
          cloud(-26+15*j,9+5*cos(a+j),11,azure,.52);
          silk(seq(13,u=>[29-74*u,5*j+5*sin(u*7+a+j)]),3,blue,white,true);
        }
        blade(-18,3,-.23,61,cyan);feather(-5,-4,-2.6+sin(a)*.4,41,frost);break;
    }
  }

  function wing(x,y,s,length,lift,c,tip){
    const h=(u,v)=>[x+s*length*u,y+length*v];
    const elbow=h(.36,-.22-lift*.26),wrist=h(.68,-.12-lift*.44);
    for(let j=0;j<9;j++){
      const f=j/8,root=h(.63-.51*f,-.15-.41*lift+f*.19);
      const end=h(1-.76*f,.03+.56*f-lift*(.86-.6*f)+.07*sin(f*PI*4+a));
      silk([root,[mix(root[0],end[0],.54)+s*3,mix(root[1],end[1],.51)+3],end],length*.116,j%2?c:tip,cream);
      line([root,end],j%3?tip:white);
    }
    silk([[x,y],elbow,wrist,h(1,.03-.86*lift)],length*.2,c,white);
    line([[x,y-1],elbow,wrist],gold,2);
    for(let j=0;j<5;j++)petal(...h(.12+j*.11,-.14-lift*(.06+j*.07)),length*.28,1.57-s*.61-lift*s*.39,length*.069,tip);
  }
  function phoenix(){
    const y=9-18*charge+19*release;
    for(let j=-2;j<=2;j++){
      const plume=seq(20,u=>[j*u*11+7*sin(a*2+u*5)*u,y+(42-y)*u-2*abs(j)*u]);
      silk(plume,5,j%2?flame:red,gold);gem(...plume[14],2,5,gold);
    }
    for(const d of [-1,1])wing(0,y,d,44,.36+.54*cos(a*1.53-.79),red,amber);
  // Neck and beak rise after the shoulders so the head leads the dive.
  const neck=2.6*sin(a-.6);
  disc(0,y,6,11,flame,gold);
  silk([[0,y+7],[-5,y-5],[1,y-14+neck],[8,y-16+neck]],5,amber,cream);
  const crown=y-16+neck;
  for(let j=0;j<3;j++)petal(4,crown,13+4*j,-2.9+j*.34,2,red,gold);
  disc(5,crown,5.5,4.5,flame,rust);
  poly([[2,crown-1],[11,crown-2],[9,crown+1],[5,crown+2]],cream);
  line([[2,crown-2],[7,crown],[10,crown-1]],wine,.81);
  dot(7,crown,.91,ink);dot(7.33,crown-.31,.36,white);
  poly([[10,crown-1],[16,crown+1],[18,crown+5],[13,crown+3],[9,crown+3]],gold,rust);
  line([[10,crown+1],[15,crown+2]],cream,.77);
  for(let j=0;j<4;j++)line([[-4,y-8+j*3],[0,y-5+j*3],[4,y-8+j*3]],j%2?cream:rust,.85);
  star(0,y+6,5,gold);sparks(0,y,19,42,red);
  }
  function censer(x,y,r,c,l){
    for(const d of [-1,1]){
      arc(x+d*r,y-4,r*.31,1,0,T,amber,3);
      line([[x+d*.54*r,y+5],[x+d*.74*r,y+.92*r]],amber,4);
    }
    disc(x,y,r,r*.71,night,gold);
    arc(x,y,r*.82,.57,.44,2.2,c,3);
    disc(x,y-.45*r,r,.24*r,ink,amber);
    gem(x,y+.13*r,.22*r,.34*r,c);
    disc(x,y-.45*r-l,r,.24*r,rust,cream);
    gem(x,y-.73*r-l,r*.16,r*.23,gold);
  }
  function alchemy(){
    switch(key){
      case 161:
        for(let j=-1;j<=1;j++){
          cloud(20*j,5+7*sin(a+j),19,jade,.5);
          for(let d=0;d<4;d++)petal(j*18,20,35*charge,-2.36+d*.51,.34+4*charge,leaf,mint);
        }
        leafstorm(11,mint,T,1.9);break;
      case 162:
        for(let j=0;j<8;j++){
          const b=j*PI/4+a*.37;
          petal(...point(0,0,23*release,b),30-12*release,b,5,j%2?leaf:jade,lime);
          if(j%2)star(...point(0,0,36-22*t,b),6,white);
        }
        line([[-14,0],[14,0]],mint,7);line([[0,-14],[0,14]],mint,7);star(0,0,8,mint);break;
      case 171:
        censer(0,12,21,flame,12*charge+3*beat);
        for(let j=-1;j<2;j++){
          const x=j*15,y=6-31*charge+8*sin(a+j);
          silk([[x,y],[x*.6,y+7],[0,5]],4,red,gold);
          dot(x,y,5,flame);star(x-1,y-1,4,amber);
        }
        sparks(0,9,12,35,flame);break;
      case 172:phoenix();break;
      case 181:{
        const y=-29+48*charge;
        silk([[0,y+3],[0,y-6],[0,y-32]],10,blue,frost);dot(0,y,9,cyan);
        for(let j=0;j<3;j++)arc(0,18,4+31*ease(fall+.2-j*.15),.34,0,T,j%2?white:mint,2);
        star(0,y,10,white);shards(0,13,11,35,cyan,.69);break;}
      case 182:
        for(const d of [-1,1]){
          const b=a*.83+1.57*d;
          swirl(0,2,37,b,2.68,1,blue,6);
          koi(...point(0,2,32,b),21,b+PI*.5,mint);
        }
        shield(0,1,22*charge,jade,mint);break;
      case 191:
        for(let j=-1;j<=1;j++){
          const h=(j===0?42:21)*ease((k+1-abs(j)*2)/7)+4*sin(j+a),x=j*22;
          silk([[x*.51,21],[x-3,21-h*.57],[x,21-h]],6,rust,cream);
          for(let z=0;z<3;z++)disc(x,21-h-z*1.6,(j===0?21:12)*(1-z*.21),7-z,z===1?red:rust,z===0?cream:amber);
          star(x-4,18-h,5,amber);
        }
        leafstorm(9,leaf,PI,0);break;
      case 192:
        for(const d of [-1,1]){
          poly([[-17,d*25],[17,d*25],[0,0]],night,cream);
          const f=d===1?t:1-t;
          poly([[-14*f,d*22*f],[14*f,d*22*f],[0,0]],gold);
          line([[-20,25*d],[20,25*d]],amber,4);
          swirl(0,0,36,d*1.57-a,2.9,1,mint);
        }
        star(0,4+13*release,6,amber);break;
      case 201:
        for(let j=0;j<12;j++)petal(0,-11,(20+5*sin(a+j))*charge,a*.26+j*PI/6,3.7,amber);
        dot(0,-11,12*charge,flame);star(0,-12,11*charge,amber);
        lotus(0,23,39*charge,9,rose,gold);break;
      case 202:
        for(const d of [-1,1]){
          const b=a+1.57*d;
          swirl(0,1,39,b,2.95,1,d<0?amber:jade,7);
          const [x,y]=point(0,0,28-22*t,b);
          dot(x,y,8,d<0?flame:jade);star(x,y,7,d<0?gold:mint);
        }
        sparks(0,0,12,43,mint);star(0,0,17*release,gold);break;
    }
  }

  function flag(x,y,h,c,side=1){
    const f=(u,v)=>[x+side*h*.57*u,y+h*(v+.045*sin(a*2-u*6)*u)];
    line([f(0,0),f(0,1)],wood,4);line([f(0,0),f(0,1)],cream);
    gem(...f(0,0),3,6,gold);
    const top=seq(12,u=>f(u,.09));
    poly([...top,f(.83,.31),f(1,.48),...seq(12,u=>f(.82*(1-u),.48+.05*u))],c,gold);
    line(seq(10,u=>f(.9*u,.16)),cream);
    gem(...f(.43,.32),h*.084,h*.13,gold);
    for(let i=0;i<2;i++)silk([f(0,.15+i*.1),f(-.16,.38),f(-.23+.12*sin(a+i),.63+i*.07)],2,red,amber);
  }
  function gate(open,c){
    const h=-27*charge;
    for(const d of [-1,1]){
      const x=d*(18+5*open),ix=x*open;
      poly([[ix,h],[x,h],[x,23],[ix,23]],deep,gold);
      for(let j=1;j<5;j++)line([[ix,j*9-23],[x,j*9-23]],c);
      gem((ix+x)/2,1,3,6,amber);
      line([[x,h],[x,25]],night,7);line([[x,h],[x,25]],c,4);
      poly([[0,h-9],[d*23,h-5],[d*35,h-9],[d*28,h+1],[0,h+3]],slate,gold);
      gem(d*26,h+6,3,5,c);
      glow(ix,3,17,c,.42);
    }
    gem(0,h-4,5,8,c);
  }
  function formation(){
    switch(key){
      case 211:
        seal(0,16,36*charge,.38,mint,8,a*.51);
        for(let j=0;j<3;j++)flag(-29+20*j,21-charge*(j===1?58:36)+3*sin(a+j),j===1?58:36,j===1?jade:deep);
        for(let j=0;j<3;j++)swirl(0,16-10*j,39-3*j,a+j,3.12,.27,mint);
        break;
      case 212:
        seal(0,0,39*charge,1,amber,12,a*.44);
        for(let j=0;j<4;j++){
          const b=j*PI/2-a;
          poly([point(0,0,33*charge,b),point(0,0,8,b+.61),[0,0],point(0,0,8,b-.61)],j%2?amber:jade,white);
        }
        gem(0,0,6,9,red);star(0,0,8*beat,cream);break;
      case 221:
        flag(-12,8-43*charge,63,wine);
        for(let j=0;j<3;j++)arc(-6,24,6+28*ease(fall+.21-j*.19),.33,j+a,5.7,amber,2);
        sparks(-10,23,16,32,gold);break;
      case 222:
        for(const d of [-1,1]){
          const x=d*23*cos(t*PI),y=d*6*sin(a),c=d<0?blue:magenta;
          arc(x,y,15,2,0,T,c,4);arc(x,y,12,2,0,T,white);
          for(let j=0;j<4;j++)dot(...point(x,y,15,a*2+j*PI*.5,2),2.3,white);
          silk(seq(16,u=>[mix(x,-x,u),y+sin(u*PI)*19*d]),3,c,cream);
        }
        star(0,0,13*beat,lilac);break;
      case 232:
    // A rippling fault beneath the live lightning rods.
    for(let j=0;j<7;j++){
      const b=j*T/7-.52;
      const u=point(0,0,12+28*charge,b,.53);
      const v=point(0,0,12+28*charge,b+T/7,.53);
      if(k>=j*.58){
        arc(...u,5+3*beat,.51,0,T,cream,.9);
        zap(u,v,amber,1.4,j);
        star(...u,2+2*beat,gold);
      }
    }
    arc(0,0,16+25*charge,.53,a,5.42,cream,.85);
    star(0,0,2+13*beat,lilac);break;
      case 241:
        for(let j=-2;j<=2;j++){
          const h=(63-12*abs(j))*ease((k-abs(j)*1.24+1)/6),x=j*15;
          for(let z=0;z<4;z++){
            const y=27-z*h/4;
            poly([[x-7,y],[x-7,y-h/4],[x+7,y-h/4],[x+7,y]],z%2?stone:wood,amber);
            line([[x-5,y-1],[x-5,y-h/4+1]],sand);
          }
          gem(x,27-h,5,7,gold);
        }
        sparks(0,18,14,40,amber);break;
      case 242:
        gate(1-charge,magenta);line([[0,-22],[0,22]],lilac,5*release+.5);
        for(const d of [-1,1])swirl(0,0,43,-a+1.57*d,2.8,.83,iris);
        gem(0,0,10*charge,14*charge,magenta);star(0,0,7*beat,frost);break;
      case 251:
        seal(0,19,38,.44,cyan,8,-a*.39);gate(charge,mint);
        for(let j=-1;j<=1;j++)silk([[9*j,17],[11*j,-4],[j*13,-31*charge]],3,cyan,white);
        sparks(0,0,14,39,cyan);break;
    }
  }

  function forge(){
    switch(key){
      case 261:{
        const b=-1.45+1.67*charge-.61*release,q=(u,v)=>point(...point(-27,3,u,b),v,b+1.57);
        poly([[-26,16],[34,16],[16,25],[16,30],[24,36],[-19,36],[-12,24]],slate,sand);
        line([q(0,0),q(42,0)],wood,5);line([q(0,-1),q(42,-1)],gold);
        poly([q(22,-11),q(43,-11),q(48,-6),q(48,9),q(23,9)],night,amber);
        line([q(26,-10),q(26,8)],gold,3);gem(...q(35,-1),4,6,amber);
        star(8,16,14*charge-9*release,amber);sparks(6,13,20,38,flame);break;}
      case 262:
        for(const d of [-1,1]){
          poly([[-34,5*d],[8,7*d],[26,21*d],[-6,15*d]],slate,gold);
          gem(-8,12*d,4,5,blue);
          silk([[-42,d*18],[-5,d*14],[25,d*26*release]],4,blue,cyan);
        }
        line([[-34,0],[40*charge,0]],blue,8);
        line([[-35,0],[43*charge,0]],white,3);
        star(36*charge,0,10+4*sin(a),cyan);break;
  case 271:{
    // A single orb. Three instances on different phases orbit the actor in C#.
    const r=28+3*sin(a*2);
    disc(0,0,r,r,night,magenta);
    glow(0,0,42,magenta,.78);
    disc(0,0,r*.84,r*.84,purple,lilac);
    arc(0,0,r*.88,1,a,2.67,white,2);
    for(let j=0;j<3;j++)swirl(0,0,r*.94,a+T*j/3,2.61,1,iris,4);
    zap([1,-19],[-6,3],lilac,1.3);
    zap([4,-2],[-1,21],lilac,1.4);
    star(-10,-11,6,lilac);
    break;}
      case 272:
        for(let j=0;j<5;j++){
          const b=j*T/5-a*.5,r=40-35*t;
          silk(seq(20,u=>point(0,0,r+(43-r)*u,b+u*1.84)),4,blue,mint);
          gem(...point(0,0,r,b),3,6,cyan);
        }
        star(0,0,6+13*t,cyan);break;
      case 281:case 282:{
        const invert=key===282,c=invert?magenta:flame,n=invert?5:8;
        for(let j=0;j<n;j++){
          const b=(invert?-1:1)*a*1.19+j*T/n;
          const v=(r,t)=>point(0,0,r,b+t);
          poly([v(19,0),v(30,.56),v(42,.69),v(33,.17),v(28,-.12)],c,cream);
          line([v(21,.09),v(34,.29),v(42,.69)],white);
          if(invert)petal(...v(15,.1),19,b+1.92,4,iris);
        }
        arc(0,0,22,1,0,T,amber,3);arc(0,0,18,1,0,T,frost);
        for(let j=0;j<3;j++)star(...point(0,0,28,j*T/3+a),4,c);
        break;}
      case 291:
        censer(0,12,22,magenta,4+4*sin(a));
        for(let j=0;j<3;j++){
          const x=21*cos(a+j*T/3),y=-18+12*sin(a+j*T/3);
          zap([x,y],[0,5],magenta,4,j);dot(x,y,6,iris);star(x,y,5,lilac);
        }
        break;
      case 292:
        censer(0,19,19,amber,41*charge);
        for(let j=0;j<7;j++){
          const b=j*PI/6-PI;
          zap([0,11],point(0,7,38*charge,b),j%2?amber:magenta,6,j);
        }
        star(0,3,15+9*beat,amber);shards(0,0,14,36,lilac);break;
      case 301:
        for(const d of [-1,1]){
          const x=d*(30-28*charge),c=d>0?flame:cyan;
          seal(x,0,19,.98,c,6,d*a);swirl(0,0,40,1.57*d+a,2.64,1,c);
        }
        shield(0,0,19*release+1,amber,cyan);break;
    }
  }

  // Beast spirits. Offset the wrist, tail, hock and neck cycles against the core.
  function crane(returning){
    const flap=.34+.71*cos(a*1.45-.8),y=3+4*sin(a+.81);
    if(returning){
      for(const d of [-1,1]){
        silk([[d*3,y+4],[d*8,21],[d*16,32+5*sin(a+d)]],6,night,lilac);
        wing(d*3,y,d,42,flap,iris,frost);
        feather(d*24,12,d*1.1+1.6,18,cyan);
      }
      disc(0,y,7,13,frost,lilac);
      silk([[0,y+6],[-5,y-9],[3,y-16],[1,y-23]],5,frost,white);
      dot(1,y-23,5,white);dot(1,y-26,3,red);
      for(const d of [-1,1])dot(1+d*2,y-23,1,night);
      poly([[-2,y-21],[4,y-21],[1,y-12]],amber,rust);
      star(0,y+4,5,cyan);
    }else{
      for(const d of [-1,1]){
        const foot=[-41+2*sin(a+d),y+6+2*d];
        line([[-9,y],[-22,y+5+d],foot],gold,1.5);
        for(const w of [-1,1])line([foot,[foot[0]-4,foot[1]+w*2]],wine);
        petal(-9,y,22,3+d*.19,5,d>0?night:slate,lilac);
      }
      wing(-3,y,-1,37,flap,slate,lilac);
      disc(-2,y,16,7,frost,lilac);
      silk([[7,y+1],[17,y+1],[18,y-12-4*flap],[15,y-18-5*flap],[29,y-21-5*flap]],5,frost,white);
      const h=y-21-5*flap;
      disc(28,h,6,4,white);dot(27,h-3,3,red);dot(30,h,1.25,ink);
      poly([[33,h-1],[45,h+4],[33,h+2]],gold,rust);
      wing(3,y,1,37,-.23-.65*flap,slate,white);
      gem(9,y-2,2,4,cyan);
    }
  }
  function tigerFace(x,y,r,roar){
    const z=(u,v)=>[x+u*r,y+v*r];
    for(const d of [-1,1]){
      dot(...z(.64*d,-.62),r*.31,night);dot(...z(.64*d,-.62),r*.21,flame);
      for(let j=0;j<5;j++){
        const b=j*.22-.07;
        const end=z(d*(1.04-.094*j+.077*cos(a*2+j)),sin(b)*1.21-.28);
        silk([z(.48*d,b*.5),z(.82*d,b*.7),end],r*.19,j%2?amber:cream,rust);
      }
    }
    disc(x,y,.82*r,.74*r,amber,wood);
    const gape=.18+.36*roar;
    disc(x,y+r*.44,r*.44,r*gape,wine,ink);
    disc(...z(0,.46+gape*.47),.26*r,r*gape*.36,red);
    for(const d of [-1,1]){
      const p=(u,v)=>z(d*u,v);
      poly([p(.74,-.26),p(.32,-.19),p(.13,-.02),p(.22,.04),p(.53,-.03)],ink);
      poly([p(.12,.05),p(.35,.1),p(.53,-.04),p(.34,-.03)],white);
    dot(...p(.29,.036),.062*r,cyan);
    dot(...p(.29,.036),.035*r,ink);
    dot(...p(.27,.017),.017*r,white);
    line([p(.41,-.28),p(.65,-.42),p(.54,-.22)],cream,.67);
      for(let j=0;j<3;j++){
        const b=.15*j;
        poly([p(.76,.03+b),p(.45,.21+b),p(.8,.16+b)],night);
      }
    poly([p(.29,.31),p(.44,.32),p(.27,.59+.18*roar)],white,cream);
    disc(...p(.2,.22),r*.23,r*.14,cream);
    for(let j=0;j<3;j++){
      dot(...p(.18+.052*j,.2+.05*j),r*.022,wood);
      line([p(.26,.21+j*.046),p(.67,.23+j*.067),p(1.02,.14+j*.151)],cream,.58);
    }
    }
    poly([z(-.17,.11),z(.17,.11),z(0,.26)],ink);
    for(let j=0;j<3;j++){
      const b=-.64+j*.168,w=.47-j*.105;
      poly([z(-w,b),z(w,b),z(0,b+.14)],ink);
    }
    line([z(0,-.63),z(0,-.17)],night,r*.073);
  }
  function pounce(){
    const run=sin(t*PI),h=9-11*run,press=ease((k-2)/4)*(1-release*.81);
    const tail=seq(24,u=>[-15-23*u+4*sin(u*7),h-21*u+9*u*sin(u*5+a)]);
    silk(tail,4,amber,ink);
    for(let j=4;j<=20;j+=4)line([tail[j],tail[j+1]],night,3);
    dot(...tail[23],2,ink);
    for(const d of [1,-1]){
      const leg=(fore,near)=>{
        const x=fore?12:-13,y=h+(near?1:-2);
        const to=fore?[18+20*press+(near?1:-6),y+21-13*press+(near?2:-4)]:
          [-10-24*press-(near?1:5),y+16-4*press+2*d];
        const joint=fore?[x+5*press,y+11-6*press]:[x-12*press,y+10];
        const paw=[to[0]+1,to[1]];
        line([[x,y],joint,to],ink,10);line([[x,y],joint,to],near?amber:rust,8);
        line([[joint[0]-2,joint[1]-2],[joint[0]+3,joint[1]]],night,2);
        disc(...paw,5,3,cream,rust);
        for(let j=0;j<3;j++)line([[paw[0]+j*2,paw[1]+1],[paw[0]+1+j*2,paw[1]+4]],white);
      };
      if(d===1){
        leg(true,false);leg(false,false);
        disc(-2,h,19+4*press,9,amber,ink);disc(-1,h+4,15,5,cream);
        for(let j=-2;j<3;j++)poly([[j*6-3,h-7],[j*6+2,h-8],[j*6+1,h+1]],night);
      }else{leg(false,true);leg(true,true)}
    }
    tigerFace(19+3*press,h-7+3*release,13,press);sparks(28,16,9,20,amber);
  }
  function turtle(wave){
    const y=5+4*sin(a),b=wave?0:.22;
    for(const d of [-1,1]){
      for(let j=0;j<2;j++){
        const f=sin(a+3*j),x=d*(20+j*3);
        silk([[x*.61,y+3],[x*1.35,y+2+9*j],[x*1.51+d*5*f,y+11+j*11-6*f]],7,jade,mint);
        line([[x,y+4],[x*1.41,y+9+j*8]],deep,2);
      }
    }
    disc(0,y-3,29,20,deep,gold);
    for(let j=0;j<7;j++){
      const z=j===6?[0,y-3]:point(0,y-3,17,j*PI/3+b,.73);
      poly(seq(7,u=>point(...z,10,u*T+PI/6,.81)),j%2?jade:deep,mint);
      line(seq(4,u=>point(...z,7,PI+u*PI,.81)),cyan);
    }
    gem(0,y-4,5,8,mint);
    disc(0,y+17,9,8,jade,cream);disc(0,y+21,7,3,mint);
    for(const d of [-1,1]){dot(d*5,y+16,2,night);dot(d*5,y+15,.9,white)}
    if(wave){
      for(const d of [-1,1]){
        const q=seq(19,u=>[d*(4+37*u),y+25-44*u*u+5*sin(a+4*u)]);
        silk(q,5,blue,white);swirl(32*d,-16,11,-1.8+a,5,1,cyan);
      }
    }else{
      arc(0,6,38,.92,PI,PI,mint,3);
      for(let j=0;j<7;j++)star(...point(0,6,38,PI+j*PI/6,.92),2+3*sin(a+j)**2,cyan);
    }
  }
  function beasts(){
    switch(key){
      case 311:
        for(let j=0;j<4;j++){
          const x=j%2?10:-10,y=32-21*j-6*t,r=10*ease((k+1-j*2)*.34);
          if(r<=0)continue;
          disc(x,y,.76*r,.58*r,jade,mint);
          for(let n=0;n<4;n++)dot(...point(x,y,r,3.5+.81*n),r*.24,cyan);
          star(x,y,4*sin(PI*(j*.2+t))**2,mint);
        }
        break;
      case 312:
        line([[-27,23],[25,-21]],wood,7);line([[-27,22],[25,-22]],lime,5);
        for(let j=-3;j<4;j++)dot(j*5,-4.3*j,1.3,ink);
        silk([[-23,16],[-12,20],[1,31],[14+12*sin(a),34]],4,wine,gold);
        for(let j=0;j<3;j++){
          const x=-28+17*j+3*sin(a+j),y=-5-9*j-9*t;
          disc(x,y,4,2.8,mint);line([[x+3,y],[x+3,y-11],[x+9,y-8]],cream,2);
        }
        break;
      case 321:crane(false);break;
      case 322:crane(true);break;
      case 331:pounce();break;
      case 332:
        for(const d of [-1,1])swirl(0,0,40,PI*d*.5+a*.81,2.6,1,flame,5);
        tigerFace(0,-6+9*release,15+17*charge,.16+.84*beat);
        for(let j=-1;j<2;j++)silk([[-27+j*9,6],[j*8,26],[26+j*9,35+4*beat]],4,red,cream,true);
        break;
      case 341:turtle(false);break;
      case 342:turtle(true);break;
      case 351:
        for(let j=0;j<3;j++){
          const b=j*T/3+a*.69,[x,y]=point(0,0,29,b),c=[cyan,flame,jade][j];
          swirl(0,0,30,b,-2,1,c,5);dot(x,y,13,night);arc(x,y,13,1,0,T,c,2);
          if(j===0)feather(x-6,y+7,-.98,19,white);
          else if(j===1)tigerFace(x,y,10,beat);
          else {poly(seq(7,u=>point(x,y,10,u*T)),deep,mint);gem(x,y,4,7,jade)}
        }
        star(0,0,10,lilac);break;
      case 352:
        for(let j=0;j<23;j++){
          const b=j*T/23,r=31+11*charge+4*sin(a*3+j);
          silk([point(0,0,17,b),point(0,0,r*.81,b-.09),point(0,0,r,b+.12)],6,j%2?flame:red,gold);
        }
        tigerFace(0,-1+7*beat,17+14*charge,charge*(1-.7*release)+beat*.63);
        for(const d of [-1,1])arc(0,7,22*release+6,.9,d*1.57+a,1.9,cream,2);
        break;
    }
  }

  function shadow(x,y,q,c){
    const z=(u,v)=>[x+u*q,y+v*q];
    const p=(u,v)=>point(...z(u,v),4*sin(a+v),0);
    poly([z(2,-12),z(-9,-8),z(-13,6),p(-21,21),z(-1,16),p(9,23),z(8,2),z(12,2),z(7,-7)],night,c);
    disc(...z(0,-14),8*q,9*q,ink,c);
    dot(...z(-3,-23),4*q,ink);
    line([z(1,-13),z(7,-14)],lilac,2);
    silk([z(-4,-9),p(-9,-7),p(-22,-14)],4*q,c,pink);
  }
  function shadows(){
    switch(key){
      case 361:
        for(const d of [-1,1])wing(0,-1,d,41,.39+.61*sin(t*PI*1.4),night,purple);
        poly([[-6,-6],[0,-15],[7,-6],[0,15]],ink,magenta);gem(0,1,2,6,red);
        for(let j=0;j<7;j++)feather((j-3)*10,6+15*sin(a+j),1.57+.6*sin(j+a),17,night);
        break;
      case 362:
        for(let j=0;j<3;j++){
          const x=28-j*23*charge;shadow(x,5*cos(a+j),.6+j*.17,j===2?lilac:purple);
          silk([[x+4,-3],[x-13,-5],[x-28,-1+7*sin(a)]],3,iris,lilac);
        }
        break;
      case 371:
        for(let j=0;j<7;j++)cloud((j-3)*9,19-7*sin(j+a),15,night,.86);
        shadow(6*sin(a),14-19*charge,1.23,magenta);
        for(let j=0;j<3;j++)swirl(0,22-j*9,39-j*4,j*1.71+a,3.6,.33,purple);
        break;
      case 372:
        for(const d of [-1,1]){
          const x=23*d*cos(t*PI);
          shadow(x,10*d*sin(t*PI),.88,d<0?magenta:iris);
          swirl(0,0,37,a+d*1.57,2.4,.86,magenta,4);
        }
        sparks(0,2,12,32,lilac);break;
      case 381:
        for(let j=0;j<3;j++){
          const x=-14+14*j,y=9*sin(a+j);
          silk(seq(26,u=>point(x,y,26,(u-.5)*3.6+.32*sin(a))),7,j===2?lilac:purple,frost,true);
          line([[-41,13*j-12],[x+24,13*j-13]],j===1?white:iris);
        }
        break;
      case 382:
        for(let j=0;j<5;j++){
          const u=(j+5*t)%5,r=4*(1-u/5)+.51,x=j%2?7:-7,y=36-18*j;
          disc(x,y,r,r*1.61,iris);dot(x,y+r*2,r*.72,lilac);
          for(let n=0;n<4;n++)dot(x-6*u+5*sin(n),y+n*2,1.3,magenta);
        }
        swirl(0,7,32,t*7,4.5,.6,purple);break;
      case 391:
        for(const d of [-1,1]){
          const h=33-40*charge;
          silk([[d*37,-40],[d*19,-17],[d*h,-h]],6,purple,pink);
          blade(d*h,-h,d>0?2.36:.78,37,d===1?magenta:red,lilac);
        }
        star(0,0,5+13*beat,rose);sparks(0,0,14,39,magenta);break;
      case 392:
        for(let j=0;j<7;j++){
          const m=j*2.4+a;
          cloud(...point(0,0,24,m,.61),19,purple,.55);
          silk(seq(17,u=>[39-80*u,4*j-14+7*sin(5*u+m)]),3,night,iris,true);
        }
        for(const d of [-1,1])petal(3*d,1,16,1.57-d*1.98,3,magenta,pink);
        break;
      case 401:
        seal(0,21,31,.38,magenta,6,a);
        for(const d of [-1,1])feather(0,5,-1.57+.84*d*charge,38,night);
        gem(0,-4-5*sin(a),9,21,magenta);star(0,16,6,lilac);break;
      case 402:
        for(let j=0;j<6;j++){
          const m=j*PI/3-a,r=35-32*t;
          swirl(0,0,42-j*2,m,1.65,.86,purple,4);
          feather(...point(0,0,r,m),m+1.56,12+6*t,night);
        }
        shadow(0,0,.58+.49*charge,lilac);star(0,1,9*beat,purple);break;
    }
  }

  // Seal strokes are traced in order, including the last hook of the brush.
  const script=[
    [[-5,-6],[5,-6]],[[0,-8],[0,7],[-3,5]],[[-7,-2],[7,-2]],
    [[-2,0],[-4,3],[-7,5]],[[2,0],[4,3],[7,5]]
  ];
  function rune(x,y,q,c,n=5){
    for(const path of script.slice(0,n))line(path.map(([u,v])=>[x+u*q,y+v*q]),c,max(1,q));
  }
  function paper(x,y,q,c){
    const f=(u,v)=>[x+q*(u+v*.09+sin(a+v*.14)*1.7),y+v*q];
    const l=seq(13,u=>f(-8,38*u-19)),r=seq(13,u=>f(8,19-38*u));
    poly([...l,...r],cream,gold);line([f(-6,-16),f(6,-16)],c,2);
    rune(x,y-5,q*.87,c);
    line([f(-4,4),f(3,8),f(-4,12),f(3,16)],c,1.7);
    glow(x,y,q*18,amber,.3);
  }
  function runes(){
    switch(key){
      case 411:{
        const n=min(5,1+floor(k*.5)),v=script[n-1].at(-1);
        seal(0,0,34,.98,gold,8,t*.81);
        rune(0,0,2.62,gold,n);star(v[0]*2.62,v[1]*2.62,6,gold);break;}
      case 412:{
        const y=-25+28*charge;
        poly([[-22,y-21],[22,y-21],[22,y+20],[-22,y+20]],wine,amber);
        line([[-19,y-18],[19,y-18],[19,y+17],[-19,y+17],[-19,y-18]],cream,2);
        rune(0,y,1.85,cream);sparks(0,0,19,41,red);break;}
      case 421:
        paper(0,4,1.44,red);
        for(let j=0;j<5;j++){
          const x=-28+j*12;
          silk([[x+6,31],[x,19-26*release],[x+7*sin(a+j),6-43*release]],5,j%2?flame:red,gold);
        }
        shards(0,0,12,37,flame);break;
      case 422:
        for(let j=0;j<5;j++){
          const b=a*.64+j*T/5;
          paper(...point(0,0,31*charge,b,.83),.73,red);
          zap([0,0],point(0,0,24*charge,b,.83),amber,3,j);
        }
        star(0,0,11,amber);break;
      case 431:
        for(let j=0;j<3;j++){
          const b=j*T/3-.95+a*.18,[x,y]=point(0,0,23*charge,b);
          poly(seq(7,u=>point(x,y,14,u*T+PI/6)),red,cream);
          rune(x,y,1.17,gold,2+j);star(x+9,y-8,4,amber);
        }
        break;
      case 432:
        for(let j=0;j<3;j++){
          const b=j*2.1-1.32,[x,y]=point(0,0,22,b);
          swirl(x,y,16,a+2*j,4.1,1,red,6);
          zap([x,y],point(0,0,22,b+2.1),flame,6,j);
          for(let n=-1;n<=1;n++)silk([[x+n*5,y+8],[x+n*7,y-7],[x+n*9+6*sin(j+a),y-20]],5,flame,cream);
        }
        star(0,0,16*beat,amber);break;
      case 441:
        for(const d of [-1,1]){
          swirl(0,0,41,-a+d*1.57,-2.62,1,jade,4);
          paper(d*(7+21*release),d*(10-22*release),.98,deep);
        }
        silk([[-35,33],[1,-2],[35,-32]],3,mint,white,true);
        sparks(0,0,13,34,mint);break;
      case 442:
        for(let j=0;j<4;j++)for(let n=0;n<5;n++){
          const b=j*PI/2+.73+.25*(1-charge),r=8+n*7+15*(1-charge);
          const [x,y]=point(0,0,r,b);
          arc(x,y,4,n%2?1:.55,0,T,j%2?lilac:gold,2);
        }
        arc(0,-9-11*(1-charge),11,1.41,PI,T,amber,4);
        poly([[-15,-8],[15,-8],[15,16],[-15,16]],night,gold);
        gem(0,4,5,9,magenta);star(0,2,6*beat,pink);
        for(const d of [-1,1])star(d*(34-21*t),d*(31-22*t),4,lilac);break;
      case 451:{
        const r=6+31*charge;
        poly([[-r,-22],[r,-22],[r,22],[-r,22]],deep,amber);
        for(const d of [-1,1]){
          line([[r*d,-26],[r*d,26]],rust,6);line([[r*d,-26],[r*d,26]],gold,2);
          gem(r*d,-25,4,6,amber);gem(r*d,25,4,6,amber);
        }
        for(let j=0;j<6;j++){
          const x=(j-2.5)*r/3.38;
          for(let n=0;n<3;n++)rune(x,12*n-12,.6,k-j>=n+2?cream:jade,(j+n)%3+3);
          star(x,-16+32*sat((k-j)*.103),3,cyan);
        }
        break;}
    }
  }

  function peaks(c){
    for(const j of [-2,2,-1,1,0]){
      const y=23-(57-12*abs(j))*ease((k+1-abs(j)*1.88)/6),x=j*14;
      poly([[x-17,23],[x-10,y+13],[x-5,y+10],[x,y],[x+10,y+17],[x+16,23]],c,amber);
      poly([[x,22],[x,y],[x+5,y+20],[x+11,23]],stone);
      poly([[x-7,y+11],[x,y],[x+7,y+13],[x,y+8],[x-3,y+13]],gold,cream);
      line([[x-7,y+15],[x-10,23]],sand);
    }
  }
  function palm(d,x,y,f){
    const p=(u,v)=>[x+d*u,y+v];
    for(let j=0;j<4;j++){
      const z=j*4.6-6,reach=20+5*sin(j*.93);
      const q=[p(z,-3),p(z+1,-14),p(z+f*4,-reach),p(z+f*8,-reach-4+5*f)];
      line(q,wood,5.5);line(q,gold,3.8);line([q[1],q[2]],cream);
    }
    poly([p(-9,-9),p(10,-9),p(9,6),p(5,17),p(-7,17),p(-11,4)],amber,cream);
    line([p(6,8),p(14,-1),p(18,-10)],wood,7);
    line([p(6,8),p(14,-1),p(18,-10)],gold,5);
    gem(...p(0,1),4,7,flame);line([p(-8,15),p(6,15)],wine,4);
  }
  function mountain(){
    switch(key){
      case 462:
        for(const d of [-1,1]){
          const dx=d*(21+12*(1-charge));
          shield(dx,3+4*sin(a+d),17,red,gold);
          for(let j=0;j<4;j++)line([[dx,10*j-17],[44*d,10*j-17-3*release]],j%2?flame:cream,2);
        }
        shield(0,0,29*charge+4*beat,amber,cyan);break;
      case 471:
        peaks(wood);
        for(let j=0;j<3;j++)swirl(0,16-j*5,40-j*3,a+j,3.41,.34,amber,4);
        shield(0,3,16,gold,amber);break;
      case 472:{
        const y=33*charge-19;
        for(let j=0;j<12;j++){
          const b=j*PI/6;
          line([[0,20],point(0,20,15*release,b,.54),point(0,20,27*release,b+.24,.54),point(0,20,43*release,b,.54)],gold,2);
        }
        poly([[-18,y-42],[5,y-42],[6,y-10],[23,y-6],[27,y+5],[-16,y+5]],night,amber);
        for(let j=0;j<3;j++)line([[-17,y-34+8*j],[5,y-39+8*j]],gold,3);
        line([[-15,y+1],[23,y+1]],amber,4);
        star(9,y+5,12,flame);shards(0,10,18,38,amber,.72);break;}
      case 482:{
        const x=10*sin(a*1.53-.3)*(.4+.6*charge)*(1-.68*fall);
        for(let j=0;j<3;j++)arc(0,17,7+35*ease(fall+.21-j*.13),.41,0,T,gold,2);
        arc(0,-28,7,.92,0,T,gold,4);
        poly([[0,-25],[17,-19],[20,5],[28,13],[28,17],[-28,17],[-28,13],[-20,5],[-17,-19]],wood,amber);
        for(let j=0;j<4;j++)line([[-15-j*2,-18+10*j],[15+2*j,-18+10*j]],amber,2);
        rune(0,-2,1.3,cream);
        disc(0,17,27,4,night,gold);line([[0,16],[x,22]],amber,3);dot(x,23,5,amber);
        star(x,21,9*beat,cream);star(-15+29*t,-17,3.5,gold);break;}
      case 491:
        for(const d of [-1,1]){
          palm(-d,d*(27-10*charge),27-21*charge+5*beat,release);
          swirl(0,0,40,1.57*d-a,2.8,.91,amber,4);
        }
        gem(0,-8,8*charge,14*charge,flame);star(0,-8,7,gold);break;
      case 492:
        for(let j=0;j<5;j++)arc(0,21,4+37*ease((k-j-3)/7),.43,0,T,j%2?red:amber,2);
        for(const d of [-1,1]){
          for(let j=0;j<5;j++){
            const x=d*(7+j*7);
            petal(x,20,8+release*41*(1-.12*j),-1.57+d*.23,3.3,j%2?flame:amber,cream);
          }
        }
        palm(1,0,-19+28*charge,1);
        shards(0,5,17,40,gold);star(1,22,17*beat,amber);break;
      case 501:
        arc(0,7,41,1,PI,T,amber,3);peaks(deep);
        for(let j=0;j<3;j++){
          silk(seq(21,u=>[78*u-39,19+6*j+3*sin(9*u-a+j)]),5,j%2?blue:jade,white,true);
          cloud(-33+33*j,8*sin(a+j),9,cyan,.46);
        }
        star(0,-34,6,gold);break;
      case 502:
        seal(0,19,39,.39,gold,12,a*.31);
        for(let j=-3;j<=3;j++){
          const h=(43-3*abs(j))*ease((k+1-1.07*abs(j))/6),x=j*11;
          poly([[x-6,21],[x-6,21-h],[x+6,21-h],[x+6,21]],stone,gold);
          poly([[x-7,21-h],[x-7,14-h],[x-2,14-h],[x-2,18-h],[x+3,18-h],[x+3,14-h],[x+7,14-h],[x+7,21-h]],wood,gold);
          line([[x,25-h],[x,17]],amber,2);
        }
        gate(1-charge,amber);shield(0,6,18*charge,red,gold);sparks(0,0,10,41,amber);break;
    }
  }
  if(key<110)basics();
  else if(key<160)swords();
  else if(key<210)alchemy();
  else if(key<260)formation();
  else if(key<310)forge();
  else if(key<360)beasts();
  else if(key<410)shadows();
  else if(key<460)runes();
  else mountain();
}
