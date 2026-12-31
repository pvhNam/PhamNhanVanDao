// Bake the bend from port to starboard on a depth-tested head. Sections
// through the crest, eye sockets, cheek plates and muzzle are shared by the
// two painted views. X is lateral, Y points down, Z runs out along the jaw.
// Each row gives Y on the two texture sheets and a longitudinal profile
// from the bridge of the nose to the widest point of the mane.
const widths=[0,48,80,112,153,197,237,270,208,0];
// Tips of the cheek tufts project beyond the underlying skull. Stagger
// their silhouette as the rear of the mane comes into view during a bank.
const tufts=[0,3,-5,36,-9,28,4,0,32,8,-8,21,-6,34,-3,17,2,0];
const rings=[
  [  0,  0,345,315,287,262,234,193,156,120, 57, 0],
  [ 58, 68,355,343,314,280,229,192,155,118, 59, 0],
  [113,118,367,341,319,294,256,209,170,130, 65, 0],
  [174,199,420,391,365,341,302,251,197,144, 73, 0],
  [218,252,467,429,398,358,317,264,206,146, 74, 0],
  [263,303,505,450,407,361,327,262,204,154, 72, 0],
  [285,330,510,433,399,363,318,269,215,155, 76, 0],
  [302,349,518,428,400,371,322,265,205,151, 73, 0],
  [316,374,570,485,429,393,337,277,213,155, 72, 0],
  [326,391,608,544,491,412,352,272,213,153, 69, 0],
  [342,415,617,574,520,447,358,276,211,151, 72, 0],
  [359,437,619,562,508,436,353,277,209,148, 69, 0],
  [381,458,607,564,505,442,357,272,210,141, 67, 0],
  [405,482,600,561,493,428,350,270,205,142, 63, 0],
  [431,506,590,536,472,416,345,257,194,140, 66, 0],
  [473,549,545,489,448,387,329,256,181,133, 64, 0],
  [520,592,532,476,412,361,312,246,178,129, 60, 0],
  [569,626,511,458,398,350,280,233,161,122, 58, 0]
];

const clamp=x=>Math.min(1,Math.max(0,x));
const deck=[];
const triangles=[];
for(const side of [-1,1]){
  const base=deck.length;
  for(const [row,[sy,fy,...z]] of rings.entries()){
    for(let j=0;j<z.length;j++){
      const x=side*widths[j],a=deck.length,b=a-widths.length;
      const tuft=j===7?tufts[row]:j===8?tufts[row]*.6:0;
      deck.push([x+tuft*side,sy-430,z[j]-514,z[j],sy,x+313,fy]);
      if(j && b>=base)triangles.push([b-1,b,a],[b-1,a,a-1]);
    }
  }
}

// Rotate around the muzzle socket. Keep depth in the eye-space transform
// so the snout can pass in front of the far eye and horns when banking.
export function viewAt(x,y,k,heading,pitch,bank){
  const s=Math.sin(heading),c=Math.cos(heading);
  const a=Math.sin(pitch),b=Math.cos(pitch);
  const h=Math.sin(bank),g=Math.cos(bank);
  return (lateral,down,forward)=>{
    const v=down*b+forward*a,along=forward*b-down*a;
    const u=lateral*c+along*s;
    return [x+k*(g*u-h*v),y+k*(h*u+g*v),along*c-lateral*s];
  };
}

export function turnHead(px,n,profile,front,pose){
  const scale=n/192;
  const vertices=deck.map(([x,y,z,...uv])=>{
    const [u,v,depth]=pose.view(x,y,z);
    return [u*scale,v*scale,depth,...uv];
  });
  const depth=new Float32Array(n*n).fill(-Infinity);
  const t=clamp((Math.abs(pose.heading)-.42)/.76);
  const weight=t*t*(3-2*t);
  const mane=clamp((Math.abs(pose.heading)-.20)/.87);
  const original=px.slice();
  for(const [i,j,m] of triangles){
    const p=vertices[i],q=vertices[j],r=vertices[m];
    const [x,y]=p,dx=q[0]-x,dy=q[1]-y,ex=r[0]-x,ey=r[1]-y;
    const area=dx*ey-dy*ex;
    if((i<deck.length/2?-area:area)<1e-5)continue;
    const x0=Math.max(0,Math.floor(Math.min(x,q[0],r[0])));
    const y0=Math.max(0,Math.floor(Math.min(y,q[1],r[1])));
    const x1=Math.min(n,Math.ceil(Math.max(x,q[0],r[0])));
    const y1=Math.min(n,Math.ceil(Math.max(y,q[1],r[1])));
    for(let v=y0;v<y1;v++)for(let u=x0;u<x1;u++){
      const a=u+.5-x,b=v+.5-y;
      const s=(a*ey-b*ex)/area,t=(b*dx-a*dy)/area,w=1-s-t;
      if(s<-.00001||t<-.00001||w<-.00001)continue;
      const interp=k=>p[k]*w+q[k]*s+r[k]*t;
      const d=interp(2),index=v*n+u;
      if(d<=depth[index])continue;
      const si=4*(Math.floor(interp(3))+627*Math.floor(interp(4)));
      const fi=4*(Math.floor(interp(5))+627*Math.floor(interp(6)));
      // The rear of the mane has no face markings. Keep alpha-tested
      // details, such as a gap between horns, separate from the lighting.
      const rear=i%widths.length>=7;
      const outer=clamp((Math.abs(interp(5)-313)-120)/75);
      const side=rear?mane:weight+outer*(mane-weight);
      const ps=side*profile[si+3]/255,pf=(rear?0:1-side)*front[fi+3]/255;
      const sum=ps+pf;
      if(sum<.025)continue;
      const cover=clamp(sum*1.28);
      const dst=index*4,under=original[dst+3]*(1-cover)/255;
      for(let ch=0;ch<3;ch++)px[dst+ch]=((profile[si+ch]*ps+front[fi+ch]*pf)*cover/sum+original[dst+ch]*under)/(cover+under);
      px[dst+3]=255*(cover+under);
      depth[index]=d;
    }
  }
}
