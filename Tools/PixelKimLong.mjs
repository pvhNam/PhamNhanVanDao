// 172 individual poses at 60 Hz. Tick zero is 12 poses into the ascent.
// Coordinates are in a 192 px cell, Y down. During exhalation the open jaw
// is registered at (148,87), the same socket that emits fire in Unity.
import {brush,lighting} from './PixelKiem.mjs';
import {viewAt,turnHead} from './KimLongHead.mjs';
const {sin,cos,PI,hypot,max,min,floor,abs}=Math;
const clamp=x=>min(1,max(0,x)), mix=(x,y,u)=>x+(y-x)*u;
function smooth(x){x=clamp(x);return x*x*(3-2*x)}
const ink=0x411020,wine=0x801516,red=0xbd2b09,orange=0xf56808,
      gold=0xffb020,pale=0xffdc70,hot=0xfff8bd,white=0xfffeed;
const seq=(n,fn)=>Array.from({length:n+1},(_,i)=>fn(i/n,i));
function curve(knots,u){
  const k=clamp(u)*(knots.length-1),j=min(knots.length-2,floor(k)),f=k-j;
  return [0,1].map(axis=>{
    const a=knots[max(j-1,0)][axis],b=knots[j][axis],c=knots[j+1][axis],d=knots[min(j+2,knots.length-1)][axis];
    return b+f*.5*((c-a)+f*((2*a-5*b+4*c-d)+f*(3*(b-c)+d-a)));
  });
}
function painter(px,n){
  const b=brush(px,n),v=([x,y])=>[x*4/3-128,y*4/3-128];
  const line=(p,c,w,a=1)=>b.line(p.map(v),c,w*4/3,a);
  const fill=(p,c)=>b.face(p.map(v),c);
  const ribbon=(p,w,c)=>line(seq(20,u=>curve(p,u)),c,w);
  // Tapered flame tufts, fins, eyebrows and talons.
  function tuft(root,mid,tip,width,c=orange,hi=hot){
    const [x,y]=mid,dx=tip[0]-root[0],dy=tip[1]-root[1];
    const s=width/max(1,hypot(dx,dy));
    const a=[x-dy*s,y+dx*s],b=[x+dy*s,y-dx*s];
    const outer=[root,a,tip,b,root];
    line(outer,wine,1.4); fill(outer,c);
    line([root,b,tip],hi,.95);
    line([mid,tip],gold,.64);
  }
  return {line,fill,ribbon,tuft};
}

// The path is drawn once by the neck, in a 240-unit camera window. X points
// towards the opponent, Y goes down to the floor (192), Z towards the viewer.
// A joint samples the wake at its own distance, never another hand-keyed shape.
const run=[
  [-112, -56,520,-375],[-73,83,394,-288],[-45,32,289,-210],
  [-20,46,242,-159],[-6,72,198,-117],[0,74,172,-98],
  [12,56,107,-75],[24,16,65,-60],[34,-29,62,-43],
  [43,-68,78,-18],[51,-90,109,9],[58,-76,132,31],
  [66,-55,113,50],[74,-53,64,69],[81,-33,42,80],
  [88,-5,48,87],[94,9.35,59.75,91],[103,10,61,92]
];
const nodes=168, step=2.5;
const plus=(a,b)=>a.map((v,j)=>v+b[j]);
const sub=(a,b)=>a.map((v,j)=>v-b[j]);
const mul=(a,k)=>a.map(v=>v*k);
const gate=(frame,a,b)=>smooth((frame-a)/(b-a));
function shade(far,near,t){
  const channel=shift=>Math.round(mix((far>>shift)&255,(near>>shift)&255,t))<<shift;
  return channel(16)|channel(8)|channel(0);
}

function guide(t,track=run){
  let j=0;
  while(j<track.length-2 && track[j+1][0]<t)j++;
  const a=track[max(0,j-1)],b=track[j],c=track[j+1],d=track[min(track.length-1,j+2)];
  const h=c[0]-b[0],u=clamp((t-b[0])/h);
  return [1,2,3].map(k=>mix(b[k],c[k],smooth(u))+h*u*(1-u)*(
    (1-u)*(c[k]-a[k])/(c[0]-a[0])-u*(d[k]-b[k])/(d[0]-b[0])));
}

// Camera translation only. Unity restores this origin in DragonWindow.
// A single scale applies to the whole run, including the climb out of the seal.
function windowAt(f){
  const sweep=gate(f,55,78);
  return [-4-22*sweep-12*cos(angleAt(f))*(1-sweep)+5*gate(f,51,61)*(1-gate(f,64,74)),106-19*sweep+6*gate(f,87,94)];
}
function screen(point,centre){
  return [96+.8*(point[0]-centre[0]),96+.8*(point[1]-centre[1])];
}

// Flow in the wake of the moving neck. The outside edge of the bank stays
// aloft longer than the shoulders. During the breath the body keeps swimming
// while a reaction wave travels rearwards from the braced forequarters.
// The old wake continues down and away from the head as it slows for the
// strike. This is the flow field, not a second set of joint positions.
// Proportions and the second ascending bend follow the CC0 reference
// https://commons.wikimedia.org/wiki/File:Dragon_from_Chinese_Dragon_Banner.svg
// Curves are in flight space. The artwork is rendered from the game rig.
const eddy=[
  [0,9.35,59.75,94],[8,-22,23,84],[16,-57,27,76],[22,-72,48,67],
  [28,-52,71,58],[34,-20,74,50],[40,-7,94,41],[46,-30,108,32],
  [52,-57,106,25],[58,-74,121,17],[65,-58,144,10],[71,-64,163,3],
  [77,-89,162,-6],[84,-107,141,-16],[92,-111,103,-27],[101,-109,62,-40],
  [116,-131,17,-65],[133,-162,-33,-111],[163,-144,-83,-196]
];
const ascent=[
  [-112,-160,-35,-384],[-61,-139,5,-274],[-45,-99,76,-212],[-32,-71,132,-188],
  [-16,-32,160,-139],[0,48,160,-97],[9,76,133,-80],[19,36,84,-68],[25,5,60,-60]
];
// One rising circuit. The neck completes it at tick 66, then turns to aim.
// A travelling wave runs from the nape to the tail even during the jet.
const first=-12, turnsAt=-2, period=68;
const angleAt=f=>2*PI*(f-turnsAt)/period;
function circuit(f){
  const a=angleAt(f),w=gate(f,-34,29);
  const s=sin(a),c=cos(a);
  const flying=[-4-(67+6*w)*c,112-10*w-(47+6*w)*s+2*sin(2*a),-111*s+7*sin(2*a)];
  if(f<turnsAt){
    const d=turnsAt-f;
    return [flying[0]+.11*d*d,112+4.2*d+.18*d*d,9.2*d];
  }
  if(f<=66)return flying;
  return guide(f,[[60,-61,135,48],[66,-77,102,0],[72,-62,64,33],
    [78,-43,43,67],[85,-18,39,86],[92,5,55,93],[94,9.35,59.75,98],[103,10,61,98]]);
}
function wake(f,d){
  if(f<=56)return coil(f,d);
  const blend=gate(f,56+.15*d,90+.17*d);
  if(blend>=1)return hover(f,d);
  const arc=coil(f,d),curl=hover(f,d);
  return plus(mul(arc,1-blend),mul(curl,blend));
}
function coil(f,d){
  const a=angleAt(f-d),[x,y,z]=circuit(f-d);
  const gain=gate(d,1,29),beat=.133*f-.234*d;
  return [x+gain*(6.2*sin(beat)-3*cos(2*a)),y+gain*7*cos(beat),z+gain*5*sin(beat-.7)];
}
function hover(f,d){
  const clock=f<84?f:84+20*(clamp((f-84)/20)-.5*clamp((f-84)/20)**2);
  const t=clock-d,[ox,oy,oz]=guide(t),coast=gate(f,58+.13*d,93+.13*d);
  const [px,py,pz]=guide(t,ascent);
  const drag=1-gate(t,1,19);
  const behind=max(0,-t);
  const rise=(1-gate(f-.49*behind,21,55))*(63+2*behind);
  const x=mix(ox,px,drag),y=mix(oy,py+rise,drag),z=mix(oz,pz,drag);
  const [a,b,c]=guide(d,eddy);
  // Ease out the bank as the swimming stroke takes over.
  const sway=gate(d,0,23)*(1-.64*coast);
  const phase=f*.116-d*.156;
  const reaction=f-98-.58*d;
  const kick=reaction>0?sin(reaction*.236)*Math.exp(-reaction*.093):0;
  const exit=gate(f-d*.55,140,169);
  const bank=gate(f,54,74)*(1-gate(f,74,96));
  const bankLag=bank*gate(d,5,18)*(1-gate(d,27,43));
  const downwash=gate(f,63,84)*(1-gate(f,84,104))*gate(d,20,38);
  return [
    mix(x,a,coast)+sway*(9*sin(phase)+4*sin(phase*.57)-kick*10)-exit*24-19*bankLag,
    mix(y,b,coast)+sway*(9*cos(phase*.83)-kick*8)-exit*55+36*downwash*(1-gate(d,42,72))+9*bankLag,
    mix(z,c,coast)+sway*10*sin(phase*.68)-24*bank*gate(d,12,32)-11*coast*gate(d,34,46)-13*coast*gate(d,55,66)
  ];
}

function skull(f){
  if(f>=84)return steadyHead(f);
  const a=angleAt(f);
  const h=gate(f,68,84);
  const turning=clamp(1.31*sin(a+.03));
  const heading=mix(PI*.5*sin(PI*.5*turning),PI*.5,h);
  const yaw=sin(heading);
  const pitch=mix(-.67*cos(a)+.09*sin(2*a)-.1,steadyHead(f).pitch,h);
  const k=mix(.105-.007*sin(a),steadyHead(f).k,h);
  const [nx,ny]=circuit(f);
  const noseX=nx+yaw*30,noseY=ny+24*sin(pitch)+10*cos(pitch)+cos(heading)*(5+13*max(0,cos(a)));
  const [x,y]=screen([noseX,noseY],windowAt(f));
  const view=viewAt(x,y,k,heading,mix(pitch,.05,max(0,cos(a))*cos(heading))-.14*max(0,-cos(a))*cos(heading),-.106*sin(2*heading));
  return {x,y,k,dx:k*cos(pitch),dy:k*sin(pitch),side:yaw<0?-1:1,index:f<82?0:1,
    view,heading,pitch,yaw,noseX,noseY,turn:abs(yaw)<.99999};
}
function steadyHead(f){
  // Accelerate gently, stay legible through the near-frontal view, then settle.
  const u=clamp((f-32)/38),ramp=.22;
  const turn=(u<ramp?u*u/(2*ramp):u>1-ramp?1-ramp-(1-u)**2/(2*ramp):u-ramp*.5)/(1-ramp);
  const sway=gate(f,86,94),release=gate(f,141,163);
  const heading=PI*(turn-.5),yaw=sin(heading);
  const pitch=-.79+.85*gate(f,7,28)+.62*gate(f,28,44)
             -1.48*gate(f,50,69)+1.13*gate(f,70,89)
             +.058*sin((f-93)*.126)*sway-release*.95;
  const k=.093+.031*gate(f,3,87);
  const index=f<82?0:f<87?1:f<93?2:f<142?3:f<146?2:f<151?1:0;
  const base=circuit(f);
  const noseX=mix(base[0]+yaw*30,39,sway)+release*2;
  const noseY=mix(base[1]+24*sin(pitch)+10*cos(pitch)+5*sin(turn*PI),81.75,sway)-release*55;
  const [x,y]=screen([noseX,noseY],windowAt(f));
  // The eyes lead the neck. Ease the chin up as the chest rolls through.
  const turnIn=sin(turn*PI);
  const view=viewAt(x,y,k,heading,pitch-.31*turnIn,.11*sin(2*PI*turn));
  return {x,y,k,dx:k*cos(pitch),dy:k*sin(pitch),side:yaw<0?-1:1,index,
    view,heading,pitch,yaw,noseX,noseY,turn:turn>0 && turn<1};
}

function smoothWake(path){
  // Spread a bend over several vertebrae. Mirroring samples through the
  // skull joint at the start leaves the attachment exactly in place.
  const half=42;
  const weights=seq(2*half,u=>(1-cos(2*PI*u))/(2*half));
  return path.map((p,i)=>{
    if(!i)return p;
    const q=[0,0,0];
    for(let j=-half;j<=half;j++){
      const v=path[min(path.length-1,abs(i+j))];
      for(let k=0;k<3;k++)q[k]+=weights[half+j]*(i+j<0?2*path[0][k]-v[k]:v[k]);
    }
    return q;
  });
}

function solveSpine(f){
  // Join the spine to the base of the skull, also when the jaw opens.
  const neck=[9.35,59.75,98];
  const first=circuit(f);
  const lock=gate(f,86,94);
  const root=first.map((v,j)=>mix(v,neck[j],lock));
  const escape=gate(f,141,163);
  root[0]-=escape*6;
  root[1]-=escape*22;
  const shift=sub(root,wake(f,0));
  const trail=[root];
  for(let k=1;k<=736;k++){
    const d=k*.215;
    const p=plus(wake(f,d),mul(shift,1-gate(d,0,19)));
    trail.push(p);
  }
  const path=smoothWake(trail);
  // Intersect each sphere with the wake in order. Even through a steep
  // dive all links retain their exact length in three dimensions.
  const chain=[root];
  let k=1;
  for(let j=0;j<nodes;j++){
    const prev=chain.at(-1);
    while(k<path.length && hypot(...sub(path[k],prev))<step)k++;
    if(k===path.length)throw Error('Dragon wake too short at '+f);
    const a=path[k-1],b=path[k],r=sub(a,prev),v=sub(b,a);
    const dot=(p,q)=>p[0]*q[0]+p[1]*q[1]+p[2]*q[2];
    const rv=dot(r,v),vv=dot(v,v),rr=dot(r,r)-step*step;
    const u=(-rv+Math.sqrt(max(0,rv*rv-vv*rr)))/vv;
    const next=plus(a,mul(v,u));
    chain.push(next);
  }
  return chain;
}

// A travelling stroke along the spine. Each pair of paws follows the same
// beat as its girdle. The pressure of the first jet speeds up one stroke.
function strokeAt(f,j){
  const beat=f-.23*j;
  const thrust=gate(beat,90,107)-gate(beat,107,138);
  return .113*(beat-93)+.39*thrust;
}

// The muzzle stays on the target. From the nape back, the coils open and
// close in depth even after the head has stopped its forward flight.
function swim(chain,f){
  const points=[chain[0]];
  let target=chain[0];
  for(let j=1;j<=nodes;j++){
    const phase=strokeAt(f,j)-1.28;
    const travel=f-.115*j;
    const strength=.16*gate(travel,12,46)+.84*gate(travel,69,94);
    const gain=gate(j,5,37)*strength*(1-.4*gate(f-.07*j,137,156));
    const tail=gate(j,115,nodes);
    const hips=gate(j,56,96)*(1-gate(j,123,163));
    // The light tip bows out on the return stroke, clear of the hind feet.
    const lag=f-.27*j;
    const sweep=gate(lag,80,98)*(1-gate(lag,98,120))*gate(j,128,nodes);
    const offset=[
      (18+5*tail)*cos(phase)+3*hips-5*tail-24*sweep,
      -(14+15*tail)*sin(phase+.07),
      9*sin(phase+.6)
    ];
    // Follow the local tangent with a gradual correction for accumulated
    // drift. Project every link back onto its rest length, even in a curl.
    const next=plus(chain[j],mul(offset,gain));
    const prev=points[j-1];
    const v=plus(sub(next,target),mul(sub(target,prev),.074));
    points.push(plus(prev,mul(v,step/hypot(...v))));
    target=next;
  }
  return points;
}

// Filter orientations, not positions. Link lengths stay fixed while the
// lighter end of the tail follows each change of bearing a little later.
// The entire sequence is sampled here at bake time. No history is needed
// in the game, including when a preview seeks straight to the jet.
// As the second circuit unwinds, neighbouring vertebrae transmit their bend
// into the S-curve. Average directions in both space and time, then restore
// the exact link length. The skull and jaw never leave their keyed track.
function settle(chain,f){
  const entry=gate(f,47,72)*(1-gate(f,104,132));
  if(entry===0)return chain;
  const result=[chain[0]];
  for(let j=1;j<=nodes;j++){
    const influence=entry*gate(j,2,23);
    const heading=sub(chain[j],chain[j-1]);
    let v=[0,0,0];
    const radius=11;
    for(let i=-radius+1;i<radius;i++){
      const k=min(nodes,max(1,j+i));
      const dir=sub(chain[k],chain[k-1]);
      v=plus(v,mul(dir,(radius-abs(i))/(radius*radius)));
    }
    const dir=plus(mul(heading,1-influence),mul(v,influence));
    result.push(plus(result.at(-1),mul(dir,step/hypot(...dir))));
  }
  return result;
}
function bakeFlight(){
  const keyed=Array.from({length:160-first},(_,i)=>solveSpine(i+first));
  const raw=keyed.map((chain,cell)=>{
    const f=cell+first, power=gate(f,37,69)*(1-gate(f,104,129));
    if(!power)return chain;
    const smoothed=[chain[0]];
    for(let j=1;j<=nodes;j++){
      const amount=power*gate(j,3,66);
      let dir=mul(sub(chain[j],chain[j-1]),1-amount);
      for(let i=-5;i<=5;i++){
        const other=keyed[cell+i];
        dir=plus(dir,mul(sub(other[j],other[j-1]),amount*(6-abs(i))/36));
      }
      smoothed.push(plus(smoothed.at(-1),mul(dir,step/hypot(...dir))));
    }
    return smoothed;
  });
  const angles=raw.map(chain=>chain.map((p,j)=>{
    if(!j)return [0,0];
    const [dx,dy,dz]=sub(p,chain[j-1]);
    return [Math.atan2(dy,dx),Math.atan2(dz,hypot(dx,dy))];
  }));
  return raw.map((_,cell)=>{
    const i=cell+first;
    const path=[raw[cell][0]];
    for(let j=1;j<=nodes;j++){
      const u=gate(j,99,nodes),[yaw,pitch]=angles[cell][j];
      if(!u){path.push(raw[cell][j]);continue}
      const lag=3.7*u*u,spread=1+4.3*u;
      let x=0,y=0,weight=0;
      for(let k=-20;k<=15;k++){
        const [a,b]=angles[max(0,min(raw.length-1,cell+k))][j];
        const w=Math.exp(-.5*((k+lag)/spread)**2);
        x+=w*Math.atan2(sin(a-yaw),cos(a-yaw));
        y+=w*(b-pitch);
        weight+=w;
      }
      // The tail overshoots the bank, then rises as the neck braces.
      const phase=i-90-18*u;
      const arc=gate(i,80,99)*u*(.18*cos(.116*phase)+.16*sin(.074*phase));
      // The hips lift as the tip swings underneath, leaving room above the seal.
      const lift=gate(i,70,87)*(1-gate(i,87,107))*gate(j,92,109)*(1-gate(j,129,157));
      const az=yaw+u*x/weight+arc-.08*lift+.42*gate(i,72,97)*gate(j,149,nodes);
      const el=pitch+u*y/weight;
      const dir=[cos(az)*cos(el),sin(az)*cos(el),sin(el)];
      path.push(plus(path.at(-1),mul(dir,step)));
    }
    const chain=settle(swim(path,i),i);
    for(let j=1;j<=nodes;j++){
      const v=sub(chain[j],chain[j-1]),length=hypot(...v);
      if(!Number.isFinite(length)||abs(length-step)>.00001)throw Error('Dragon link length at '+i);
      if(j>1){
        const a=sub(chain[j-1],chain[j-2]);
        if(v[0]*a[0]+v[1]*a[1]+v[2]*a[2]<step*step*cos(PI/10))
          throw Error('Dragon spine kink on cel '+i+' at link '+j);
      }
    }
    return chain;
  });
}

function backbone(f,flight){
  const centre=windowAt(f),chain=flight[f-first];
  const pts=chain.map(p=>screen(p,centre));
  const visible=chain.findIndex(p=>p[1]>188);
  const last=visible<0?1:visible/nodes;
  function bone(u){
    const j=clamp(u)*nodes;
    const k=min(nodes-1,floor(j));
    const [x,y]=curve(pts,u);
    const a=pts[max(0,k-4)],b=pts[min(nodes,k+5)];
    // A joint pointing into the screen has no stable planar normal.
    // Foreshorten its markings instead of flipping them across the spine.
    const axis=sub(b,a);
    const [dx,dy]=mul(axis,1/max(6,hypot(...axis)));
    const z=mix(chain[k][2],chain[k+1][2],j-k);
    const depth=gate(z,-98,98);
    const r=(6.1+1.4*depth)*(1-.30*u)*(1-.71*gate(u,.60,1))*(1+.037*sin(f*.14-11*u));
    const birth=gate(189-chain[k][1],0,16);
    const roll=mix(clamp(.5-dx)*2-1,1-.2*sin(strokeAt(f,j))**2,gate(f,73,98));
    return {x,y,dx,dy,depth,r:r*birth,roll,
      at:(s,h)=>[x+dx*s-dy*h,y+dy*s+dx*h]};
  }
  return {bone,last,chain,flight,total:nodes*step*.8};
}

// The shoulder and hips ride different links. Set the upper and lower
// limb angles independently in a local frame, then curl each talon.
function leg(b,link,f,fore,near){
  if(link.r<.75)return;
  const {line,ribbon,tuft}=b,{dx,dy,r,x,y,roll}=link;
  const phase=f*.112-(fore?0:2.3)+(near?0:1.66);
  const extend=gate(f,77,102)*(1-gate(f,137,158));
  // The hip banks after the shoulders. Elbows and knees fold in opposite
  // directions; the two paws of each pair reach past each other in depth.
  const look=mix(roll,1,gate(f,70,98));
  const stroke=strokeAt(f,fore?57:109)+(near?0:1.18);
  const pump=sin(phase)*.18*(1-.66*extend)+extend*(fore?.24:.19)*cos(stroke-.54);
  const k=r*(fore?.143:.161)*(near?1:.8);
  const joint=(p,l,a)=>[p[0]+k*l*cos(a),p[1]+k*l*sin(a)];
  const h=fore?1:-1;
  const reach=PI/2-look*((near?.62:1.12)+(fore?.07:.06)*extend)+pump;
  const fold=look*(.72-.32*extend)+.09*cos(phase)+.19*sin(stroke)*extend;
  const root=[x+dy*r*roll*.37,y-dx*r*roll*.37];
  const elbow=joint(root,13,reach+h*fold);
  const wrist=joint(elbow,14,reach-h*fold+.12*cos(phase));
  const hand=joint(wrist,7,reach+.25*look+.18*extend*sin(stroke-.7));
  const tints=[ink,wine,red,orange,gold].map((c,i)=>
    shade([ink,0x4c1429,0x821f1a,0xb53d1c,0xdb7428][i],c,near?.25+.75*link.depth:.19*link.depth));
  for(const [i,w] of [11,9.5,8,6,2.5].entries())ribbon([root,elbow,wrist,hand],w*k,tints[i]);
  const streamer=reach+h*look*1.62;
  tuft(elbow,joint(elbow,9,streamer-.34),joint(elbow,16,streamer),2.7*k,red,orange);
  tuft(elbow,joint(elbow,6,streamer),joint(elbow,11,streamer+.38),1.9*k,orange,pale);
  for(let j=0;j<3;j++){
    const y=(j+.5)/4,p=elbow.map((v,m)=>mix(v,wrist[m],y));
    line([[p[0]-2*k,p[1]-2*k],p,[p[0]+2*k,p[1]-1*k]],tints[4],k);
  }
  for(let j=0;j<4;j++){
    const a=reach-.09*look+(j-1.5)*(.57+.09*extend)+.14*sin(phase);
    const knuckle=joint(hand,5.3,a-.25*look),toe=joint(knuckle,4.3,a+.23*look);
    const claw=joint(toe,4.8,a+.97*look);
    line([hand,knuckle,toe],ink,k*4.5);
    line([hand,knuckle,toe],tints[3],k*3.3);
    line([knuckle,toe],tints[4],k*1.6);
    tuft(toe,joint(toe,2.5,a+.51*look),claw,1.12*k,near?pale:orange,near?white:gold);
  }
}

// A flexible tail brush. Bend the individual flame filaments through the
// history of the last four vertebrae, with a slower response at the tips.
function tailBrush(brush,f,rig){
  const {fill,line}=brush,tail=rig.bone(1);
  const fan=gate(188-rig.chain.at(-1)[1],0,26);
  if(fan<.04)return;
  // Long fin rays laid back along the terminal scales, as on the banner.
  // They open in sequence instead of all pivoting at the very tip.
  for(let i=0;i<6;i++){
    const base=rig.bone(.886+.019*i),next=rig.bone(.932+.012*i);
    for(const s of [-1,1]){
      const flare=(3.6+i*.78+1.4*sin(f*.155-i*.72+s))*fan;
      brush.tuft(base.at(-1,s),base.at(6,s*flare),next.at(6+i*.67,s*(flare+.85)),(1.24+i*.15)*fan,s===1?red:orange,gold);
    }
  }
  const tracks=seq(12,(u,i)=>{
    const chain=rig.flight[max(0,f-first-i)];
    const [x,y]=sub(chain.at(-1),chain.at(-5));
    return Math.atan2(y,x);
  });
  for(const j of [-2,2,-1,1,0]){
    const length=(31-abs(j)*5+1.7*sin(.158*f+j))*fan;
    const half=(3.6-.42*abs(j))*fan;
    const ridge=[tail.at(-6,j*1.37)],left=[],right=[];
    for(let i=0;i<=12;i++){
      const u=i/12;
      const angle=tracks[0]+u*.61*sin(tracks[i]-tracks[0])
                 +fan*(j*(.19+.10*sin(PI*u))+.43*u*sin(f*.145-u*4+j*.29));
      const dx=cos(angle),dy=sin(angle);
      const p=ridge[i],w=half*(.54+.56*sin(u*PI))*(1-gate(u,.38,1));
      left.push([p[0]-dy*w,p[1]+dx*w]);
      right.push([p[0]+dy*w,p[1]-dx*w]);
      if(i<12)ridge.push([p[0]+dx*(length+6)/12,p[1]+dy*(length+6)/12]);
    }
    const edge=left.concat(right.slice().reverse());
    line(edge,wine,1.48);fill(edge,abs(j)===2?red:orange);
    line(left,gold,.95);line(right,red,.68);
    line(ridge,j===0?hot:pale,j===0?1.45:.83);
  }
}

function body(brush,f,rig){
  const {bone,total,last}=rig,{line,fill,tuft}=brush;
  const phase=f*.115;
  if(last===1)tailBrush(brush,f,rig);
  if(last>.39)leg(brush,bone(.39),f,true,false);
  if(last>.696)leg(brush,bone(.696),f,false,false);
  // Draw from tail to neck. At a crossing the near portion covers the far
  // scales and dorsal spines, just like the mane passing over the shoulders.
  const links=nodes/2;
  for(let j=links-1;j>=0;j--){
    const t=j/links;
    if(t>=last)continue;
    const a=bone(t),b=bone((j+1)/links);
    if(a.r<.17)continue;
    const {at,r,roll}=a;
    const light=a.depth;
    const flank=shade(0xad381b,orange,light);
    const rim=shade(0xdc7221,gold,light);
    const crest=shade(0xffae36,pale,light);
    const base=[shade(0x76151f,red,light),shade(red,orange,light),shade(orange,gold,light)];
    const glint=[rim,crest,shade(0xffd15c,hot,light)];
    const l=total/links;
    // Fan of swept, overlapping finlets on the outside of the turn.
    const bend=1.5*sin(j*.54-phase);
    if(j%2===0){
      const length=roll*(1.72*r+bend);
      tuft(at(-5,roll*r*.77),at(2,roll*r*1.19),at(1.15*r,length),r*.4,red,rim);
      tuft(at(-4,roll*r*.67),at(4,roll*r*1.06),at(10,length*.79),r*.16,rim,crest);
    }
    function strip(hi,lo,c){
      fill([a.at(-.6,hi*a.r),b.at(.6,hi*b.r),b.at(.6,lo*b.r),a.at(-.6,lo*a.r)],c);
    }
    strip(1.1,-1.1,ink);
    strip(1,-1,shade(0x601422,wine,light));
    strip(.86,-.87,flank);
    // Ventral plates roll out of sight and reappear on the other side.
    const edge=-roll;
    strip(edge*.94,edge*.49,rim);
    strip(edge*.79,edge*.53,crest);
    line([a.at(0,edge*.91*r),a.at(1,edge*.72*r),a.at(0,edge*.49*r)],wine,.89);
    for(let z=0;z<5;z++){
      const h=((z-2)*.275+.13*roll)*r,s=r*(.194+.025*sin(z+j*5));
      const shift=z%2===0?0:.4*l;
      const p=[at(-.34*l+shift,h-s),at(.24*l+shift,h-.84*s),at(.7*l+shift,h),
               at(.24*l+shift,h+.84*s),at(-.34*l+shift,h+s)];
      const band=2-abs(z-2);
      fill(p,base[band]);line(p,wine,.78);
      line([at(-.28*l+shift,h-.7*s),at(.19*l+shift,h-.58*s),at(.43*l+shift,h)],glint[band],.95);
      if(sin(phase*1.6+j*.41+z)>.7)line([at(-.12*l+shift,h),at(.23*l+shift,h)],shade(pale,white,light),.87);
    }
  }
  if(last>.648)leg(brush,bone(.648),f,false,true);
  if(last>.342)leg(brush,bone(.342),f,true,true);
}

function drawSkull(px,n,heads,pose){
  if(pose.turn)return turnHead(px,n,heads[0],heads[4],pose);
  const {x,y,k,dx,dy,side}=pose,source=heads[pose.index];
  const step=192/n;
  for(let j=0;j<n;j++)for(let i=0;i<n;i++){
    const a=((i+.5)*step-x)*side,b=(j+.5)*step-y;
    const sx=floor(514+(dx*a+dy*b)/(k*k)),sy=floor(430+(dx*b-dy*a)/(k*k));
    if(sx<5||sx>=622||sy<0||sy>=570)continue;
    const at=(sy*627+sx)*4,out=(j*n+i)*4;
    const cover=source[at+3]/255;
    if(cover<=.02)continue;
    const old=px[out+3]*(1-cover)/255,total=cover+old;
    for(let c=0;c<3;c++)px[out+c]=(px[out+c]*old+cover*source[at+c])/total;
    px[out+3]=total*255;
  }
}

// Sample the tangent of each segment in the earlier head orientation.
// A strand keeps its length as it swings across the muzzle.
function whiskers(brush,f,pose){
  const {line}=brush;
  const past=seq(28,u=>skull(max(first,f-4*u)));
  for(const s of [-1,1]){
    const points=[pose.view(s*47,-76,25).slice(0,2)];
    const trail=seq(28,u=>{
      const [lateral,forward]=curve([[0,0],[76,41],[141,18],[206,-79],[258,-194],[290,-249],[309,-240]],u);
      const phase=f*.135-u*6+s*1.18;
      const down=150*u+sin(u*PI*1.6)*32+u*(38*sin(phase)+s*40);
      return [s*(lateral+u*26*cos(phase)),down,forward+19*u*sin(phase)];
    });
    for(let i=1;i<trail.length;i++){
      const h=past[i],v=sub(trail[i],trail[i-1]);
      const [x,y]=h.view(...v);
      points.push(plus(points.at(-1),[x-h.x,y-h.y]));
    }
    line(points,wine,1.76);line(points,orange,1.33);line(points,hot,.69);
  }
}

// Use the 12 vacant cells from school 24 for the initial ascent. The
// remainder retains the layout of the original contact sheet.
export function dragonTile(frame){
  if(frame < -first){
    const slot=384+frame;
    return [slot%50*160,4096+floor(slot/50)*160];
  }
  frame+=first;
  const pair=floor(frame/5),sub=frame%5;
  if(sub===1||sub===4){
    const key=pair*2+Number(sub===4);
    return [key%8*192,2048+floor(key/8)*192];
  }
  const j=3*pair+max(0,sub-1);
  if(j<10)return [1536+j%2*192,2560+floor(j/2)*192];
  if(j<30)return [(j-10)%10*192,3712+floor((j-10)/10)*192];
  if(j<50)return [8000,4096+(j-30)*192];
  if(j<64)return [5120+(j-50)*192,7936];
  // School slots 90 and 94 have dedicated 256px wide-shot banks.
  const slot=(j<80?160:224)+j%16;
  return [4096+slot%18*224,floor(slot/18)*224];
}

export function paintDragon(cell,source,front){
  const flight=bakeFlight();
  const heads=seq(4,(_,i)=>{
    const px=new Uint8ClampedArray(627*627*4);
    (i===4?front(0,0):source(i%2*627,floor(i/2)*627))(px,627);
    return px;
  });
  for(let frame=first;frame<160;frame++){
    const size=frame<0?160:192;
    cell(...dragonTile(frame-first),size,size,null,(px,n)=>{
      const brush=painter(px,n),pose=skull(frame);
      if(frame>=94 && frame<141 && hypot(pose.x-148,pose.y-87)>.001)
        throw Error('Dragon breath detached on cel '+frame);
      body(brush,frame,backbone(frame,flight));
      drawSkull(px,n,heads,pose);
      whiskers(brush,frame,pose);
      lighting(px,n,orange,.32);
    },2);
  }
}
