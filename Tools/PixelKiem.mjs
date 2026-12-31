// Sub-pixel coverage is evaluated at bake time. The game samples the finished
// pixels once, on the same two layers as PixelFX. No postprocess or extra draw pass.
const {abs, min, max, cos, sin, sqrt, PI, floor, ceil, exp, hypot}=Math;
const tau=2*PI, sat=x=>min(1,max(0,x)), ease=x=>1-(1-sat(x))**2;
const white=0xf8ffff, frost=0x91edff, lilac=0xd9c6ff, honey=0xffd592;
const circle=(r,a,b=1,x=0,y=0)=>[x+r*cos(a),y+r*b*sin(a)];
const seq=(n,fn)=>Array.from({length:n+1},(_,i)=>fn(i/n,i));

// Cheap separable blur, applied only to light emitted by bright pixels. The
// source itself is never convolved. Work in premultiplied colour for the spill.
function spread(src,tmp,n,r){
  const scale=1/(2*r+1);
  for(let pass=0;pass<2;pass++){
    for(let y=0;y<n;y++){
      const base=y*n;
      let s=0;
      for(let x=0;x<r;x++)s+=src[base+x];
      for(let x=0;x<n;x++){
        if(x+r<n)s+=src[base+x+r];
        if(x>r)s-=src[base+x-r-1];
        tmp[x*n+y]=s*scale;
      }
    }
    [src,tmp]=[tmp,src];
  }
}
export function lighting(px,n,tint=0,power=.82){
  const num=n*n, core=new Float32Array(num), tmp=new Float32Array(num);
  let red=0,green=0,blue=0;
  for(let j=0;j<num;j++){
    const i=j*4,a=px[i+3]/255;
    if(!a)continue;
    const r=px[i],g=px[i+1],b=px[i+2],v=max(r,g,b),lo=min(r,g,b);
    core[j]=a*sat((v-135)/120)*(.36+.64*lo/255);
    const w=core[j]*(v-lo);
    red+=w*r;green+=w*g;blue+=w*b;
  }
  const m=max(red,green,blue,1);
  red=tint?tint>>16:255*(red/m)**1.55;
  green=tint?tint>>8&255:255*(green/m)**1.55;
  blue=tint?tint&255:255*(blue/m)**1.55;
  const far=core.slice(), radius=max(1,Math.round(n*.008));
  spread(core,tmp,n,radius);
  spread(far,tmp,n,3*radius);
  spread(far,tmp,n,2*radius);
  for(let y=2;y<n-2;y++)for(let x=2;x<n-2;x++){
    const j=y*n+x,i=j*4;
    if(!far[j]&&!core[j])continue;
    const a=px[i+3]/255;
    const halo=min(.86,power*(.85*core[j]+1.28*far[j]))*sat((min(x,y,n-1-x,n-1-y)-2)/(radius*3));
    const s=(1-a)*halo, sum=s+a;
    if(sum<.005)continue;
    // Preserve the dark ink on the sides of figures and the white centres of sparks.
    const lift=1+.11*core[j];
    px[i]=(px[i]*a*lift+red*s)/sum;
    px[i+1]=(px[i+1]*a*lift+green*s)/sum;
    px[i+2]=(px[i+2]*a*lift+blue*s)/sum;
    px[i+3]=sum*255;
  }
}

// A 256-unit local drawing surface, positive Y down. Thin outlines get coverage
// at their edges. Transparent crystal faces can overlap without opaque wedges.
export function brush(px,n){
  const scale=n/256, pos=x=>(x+128)*scale;
  function over(x,y,c,v){
    if(v<=0||x<0||y<0||x>=n||y>=n)return;
    const i=(y*n+x)*4, w=min(1,v), rest=px[i+3]/255*(1-w), a=w+rest;
    px[i]=((c>>16)*w+px[i]*rest)/a;
    px[i+1]=((c>>8&255)*w+px[i+1]*rest)/a;
    px[i+2]=((c&255)*w+px[i+2]*rest)/a;
    px[i+3]=a*255;
  }
  function line(q,c,w=1,a=1){
    if(a<=0||w<=0)return;
    const r=w*scale/2+.5;
    for(let k=1;k<q.length;k++){
      const ax=pos(q[k-1][0]),ay=pos(q[k-1][1]);
      const bx=pos(q[k][0]),by=pos(q[k][1]);
      const dx=bx-ax,dy=by-ay, inv=1/max(.0001,dx*dx+dy*dy);
      const xmax=ceil(max(ax,bx)+r), ymax=ceil(max(ay,by)+r);
      for(let y=floor(min(ay,by)-r);y<ymax;y++)for(let x=floor(min(ax,bx)-r);x<xmax;x++){
        const u=x+.5-ax,v=y+.5-ay,t=sat((u*dx+v*dy)*inv);
        const d=r-sqrt((u-t*dx)**2+(v-t*dy)**2);
        if(d>0)over(x,y,c,a*min(1,d)*min(1,w*scale));
      }
    }
  }
  function face(q,c,a=1){
    if(a<=0)return;
    const p=q.map(([x,y])=>[pos(x),pos(y)]);
    const ys=p.map(b=>b[1]);
    for(let y=max(0,floor(min(...ys)));y<min(n,ceil(max(...ys)));y++){
      const cuts=[];
      for(let j=0;j<p.length;j++){
        const [x1,y1]=p[j],[x2,y2]=p[(j+1)%p.length];
        if((y1>y+.5)===(y2>y+.5))continue;
        cuts.push(x1+(y+.5-y1)*(x2-x1)/(y2-y1));
      }
      cuts.sort((a,b)=>a-b);
      for(let j=0;j+1<cuts.length;j+=2)
        for(let x=floor(cuts[j]);x<cuts[j+1];x++)
          over(x,y,c,a*sat(min(x+1,cuts[j+1])-max(x,cuts[j])));
    }
  }
  function air(x,y,r,h,c,a){
    if(a<=0||min(r,h)<=0)return;
    const X=pos(x),Y=pos(y),R=r*scale,H=h*scale;
    for(let j=max(0,floor(Y-H));j<min(n,Y+H);j++)for(let i=max(0,floor(X-R));i<min(n,X+R);i++){
      const d=1-((i+.5-X)/R)**2-((j+.5-Y)/H)**2;
      if(d>0)over(i,j,c,a*d**3);
    }
  }
  function star(x,y,r,c=frost,a=1){
    air(x,y,r*2,r*2,c,.74*a);
    for(let j=0;j<4;j++){
      const b=j*PI/2;
      face([circle(r*(j%2?1.46:1),b,1,x,y),circle(r*.24,b+2,1,x,y),circle(r*.24,b-2,1,x,y)],white,a);
    }
    air(x,y,2,2,white,a);
  }
  function ring(x,y,r,b,c,w,a,angle=0,len=tau){
    line(seq(max(12,ceil(len*r/3)),u=>circle(r,angle+len*u,b,x,y)),c,w,a);
  }
  function ice(x,y,w,h,c,a,tilt=0){
    const tip=[x+tilt,y-h],left=[x-w,y-.1*h],right=[x+w,y-.1*h],base=[x-tilt*.44,y+h*.53];
    face([tip,right,base,left],c,.45*a);
    face([tip,right,[x,y],left],white,.46*a);
    line([left,tip,right,base,left],white,1.1,a);
    line([tip,[x,y],base],lilac,.84,a);
  }
  return {over,line,face,air,star,ring,ice};
}

// Veins are pressure strokes running from the root to a tapered point.
// Changing the two control distances gives the two ranks of the sword flower.
function lotus({line,face,air,star},count,radius,ratio,angle,width,opacity,y=0,plum=false){
  const blue=plum?0x9b77ee:0x207fff;
  air(0,y,radius*1.15,radius*ratio,blue,.21*opacity);
  for(let i=0;i<count;i++){
    const a=i*tau/count+angle, r=radius*(i%2?.9:1),w=width*(i%2?.78:1);
    const petal=(t,d)=>[r*t*cos(a)-d*w*sin(PI*t)**.79*sin(a),
      y+ratio*(r*t*sin(a)+d*w*sin(PI*t)**.79*cos(a))];
    const left=seq(21,t=>petal(t,1)),right=seq(21,t=>petal(1-t,-1));
    face([...left,...right],i%2?blue:plum?0xeeacff:0x448dff,.24*opacity);
    face(left,plum?lilac:frost,.1*opacity);
    for(const side of [left,right]){
      line(side,blue,2.6,.53*opacity);line(side,i%2?plum?lilac:frost:white,1.3,.97*opacity);
    }
    line(seq(14,t=>petal(t,.26)),white,.76,.61*opacity);
    line(seq(11,t=>petal(t*.69,-.39)),plum?lilac:frost,.78,.58*opacity);
    if(i%2===0)star(...petal(.89,0),2.8,white,.8*opacity);
  }
}
function shards(b,k,count,fall,color,sy=1){
  for(let j=0;j<count;j++){
    const p=(.3+.7*((j*37)%53)/53),a=j*2.399,rr=(42+73*ease(fall))*p;
    const [x,y]=circle(rr,a,sy);
    b.star(x,y+fall*fall*6,(j%7?1.5:4)*(.72+.28*sin(k*1.64+j)),color,.7+.28*cos(j*3.1+k));
  }
}

// Airborne blades and the nine pressure rings are separate geometry in
// ThanhQuang.Phong. These cells hold only the material that stays on the plane.
export function focalPose(px,n,index,k){
  const b=brush(px,n),{line,face,air,ring,star,ice}=b;
  const wind=ease((k+1)/7), t=sat((k-6)/9), swell=ease(t), a=k*tau/16;
  let light=0x3e8aff;
  switch(index){
    case 24:{ // eight primary and eight secondary petals, fire from the caster
      const r=24+56*wind+30*ease(t*2), alpha=.18+.82*sat((k-1)/5);
      for(let j=0;j<8;j++){
        const start=j*PI/4-PI/8+.06*t;
        ring(0,0,r*1.06,1,0x5877ff,5,alpha*.48,start,.744);
        ring(0,0,r*1.06,1,frost,1.23,alpha,start,.76);
        star(...circle(r*1.06,start),2+sin(k*.6+j),white,.92);
      }
      lotus(b,16,r,1,PI/8,r*.176,alpha);
      if(k>=5){
        const f=sin(PI*sat((k-5)/6));
        air(0,0,56,54,frost,.91*f);star(0,0,12+30*f,white,.85);
        for(let j=0;j<16;j++){
          const angle=j*PI/8;
          line([circle(3,angle),circle(28+f*(j%2?48:19),angle)],white,1.1,f);
        }
      }
      shards(b,k,58,.4+.6*t,frost);
      break;
    }
    case 26:{ // fractures open under the tip, then a crystalline lotus rises
      light=0xa883ff;
      const phase=ease(t*3.4),rise=ease((k-7)/5);
      const s=11+23*wind+61*phase;
      for(let j=0;j<3;j++)ring(0,0,s+j*6,.35,j===0?white:lilac,1.3,.87-.2*j,a+j*2,5);
      if(k>=6){
        for(let j=0;j<16;j++){
          const angle=j*PI/8+.13, r=(41+73*phase)*(.84+.16*cos(j*37));
          const q=seq(9,(u,z)=>circle(r*u,angle+.09*sin(17*z+j*5),.44));
          line(q,0x8465fd,4,.58*(1-t));line(q,white,1.36,.97*(1-t));
          line([q[5],circle(r*.74,angle+.29,.44),circle(r*.92,angle+.21,.44)],lilac,1,.7*(1-t));
        }
        air(0,-3,99,42,0x9663ff,.87);star(0,-4,28*(1-t),white,.95);
        if(k>=8)lotus(b,8,89*rise,.4,.02,18*rise,.87*rise,0,true);
        for(let j=0;j<13;j++){
          const u=sat((k-6-j%4*.65)/8),rr=18+68*ease(u),x=rr*cos(j*2.4);
          const y=-sin(u*PI*.85)*(.52+.48*sin(j*4.1)**2)*97;
          if(u>0)ice(x,y,3+j%4,8+j%7,0xa48eff,sin(u*PI*.95),x*.09);
        }
      }
      break;
    }
    case 27:{ // staggered frost blooms on the twelve impact points
      for(let j=0;j<12;j++){
        const theta=j*2.39996;
        const [x,y]=[[0,0],[-46,-55],[80,37],[-76,43],[43,-21],[18,64],[-94,-30],[6,-78],[90,-38],[-44,9],[-30,69],[53,22]][j];
        const u=sat((k-5.5-j*.48)/3);
        if(!u){
          const mark=sat((k+2-j*.62)/4);
          ring(x,y,7+6*mark,.49,frost,.8,mark*.5);
          star(x,y,1.4+k*.27,frost,.87*mark);
          continue;
        }
        air(x,y,31,18,0x3d7eff,.71);
        for(let z=0;z<8;z++){
          const d=theta+z*PI/4,l=(z%2?16:25)*ease(u), p=(s,t)=>circle(l*s,d+t,.46,x,y);
          const q=[p(0,0),p(.55,-.32),p(1,0),p(.52,.32)];
          face(q,0x416ae8,.69);line(q,frost,.94,.79);
          line([p(0,0),p(1,0)],white,.75,.88);
        }
        for(let z=0;z<2;z++)ring(x,y,14+sin(k+j+z*2)*4,.57,frost,.9,.93,k*.71+z*PI,1.93);
        star(x,y,3+6*(1-u),frost,.87);
      }
      break;
    }
    case 59:{ // a plum-coloured afterimage under the converging sword tips
      light=0xef96ac;
      const radius=32+41*wind+36*swell;
      lotus(b,10,radius,.58,-PI/2,22,.07+.13*wind,0,true);
      if(k>=6){
        const blaze=1-swell;
        ring(0,0,29+86*swell,.65,honey,1.45,blaze);
        air(0,0,113,63,0xff9149,blaze);star(0,0,44*blaze,honey,blaze);
        for(let j=0;j<10;j++){
          const angle=-PI/2+j*tau/10;
          const wave=seq(17,u=>circle(7+u*radius,angle+.045*sin(15*u+j)*u,.67));
          line(wave,honey,2,.72*blaze);line(wave,white,.96,blaze);
        }
      }
      shards(b,k,27,t,honey,.6);
      break;
    }
    case 89:{ // engraved circular seal below the column
      light=0x9858ff;
      const r=38+32*wind+39*swell;
      air(0,0,r+6,.54*r,0x6326e4,.55);
      for(let j=0;j<3;j++)ring(0,0,r*(1-j*.14),.44,j===1?white:lilac,j+1,.65);
      for(let j=0;j<18;j++){
        const start=a*.17+j*tau/18;
        const p=(rr,d)=>circle(rr*r,start+d,.44);
        line([p(.73,0),p(.85,-.11),p(1,0),p(.85,.11),p(.73,0)],white,1,.89);
        if(!(j%2))star(...p(.85,0),2+sin(j+a),lilac);
      }
      star(0,0,6+29*sat(1-abs(k-7)/3),lilac,.96);
      shards(b,k,27,t,lilac,.43);break;
    }
    case 90:{ // ice halo below the moving guard
      const rr=37+59*wind;
      for(let j=0;j<2;j++){
        ring(0,0,rr-8*j,.38,0x428eff,8,.56);
        ring(0,0,rr-8*j,.38,frost,1.38,.96,a*.72+j*PI,4.9);
      }
      for(let j=0;j<6;j++){
        const d=PI*j/3+a*.31;
        const q=seq(17,u=>circle(rr*(1+.12*sin(u*PI)),d+.8*u,.38));
        line(q,white,1.33,.92);star(...q[9],3+cos(a+j),frost);
        ice(q[2][0],q[2][1],3,5,frost,.94);
      }
      shards(b,k,38,.6,frost,.43);
      break;
    }
    case 94:{ // hand-keyed wing beats, long primaries lag behind the shoulder
      light=0xff552b;
      const beats=[-.68,-.23,.14,.49,.78,.96,1,.94,.84,.69,.52,.32,.1,-.17,-.39,-.46];
      for(const side of [-1,1]){
        for(let tier=0;tier<3;tier++)for(let j=0;j<10-tier;j++){
          const u=j/(9-tier),d=beats[max(0,k-Math.round(2*u))];
          const theta=.23+.55*d-1.24*u+.13*tier;
          const span=(.38+.62*wind)*(1-.21*tier)*(1-.46*u);
          const tx=side*span*112*cos(theta),ty=-span*107*sin(theta)-12;
          const p=(s,t)=>[side*(9+s*17)+s*(tx-side*25)-side*sin(s*PI)*6*theta+t*sin(theta)*side,
            -8+s*(ty+8)-14*sin(PI*s)*(.94-.44*tier)+t*cos(theta)];
          const q=seq(14,s=>p(s,-(7-tier)*sin(PI*s)**.68));
          const h=seq(14,s=>p(1-s,(5-tier)*sin(PI*s)**.68));
          face([...q,...h],[0xef303e,0xff863e,0xffeb92][tier],.92);
          line(q,[0xff496b,honey,white][tier],1.8,.99);
          line(seq(18,s=>p(.15+s*.85,0)),white,tier===0?1.55:2,.97);
          if(j%3===0)star(tx,ty,2.2+sin(j+k*.7),honey);
        }
        air(21*side,-15,39,32,honey,.91);star(20*side,-18,12,white);
      }
      shards(b,k,37,t,honey,.54);
      break;
    }
  }
  lighting(px,n,light,1.25);
}

// Four independent blades, all point down and have the same registration.
// Tip y=118, guard y=-54, pommel y=-115. A single instance per sword
// lets the runtime position, rotate and depth-sort it without scaling the halo.
export function bladeStamps(cell){
  for(let j=0;j<4;j++){
    const n=j===0?512:256;
    cell(2048+(j===0?0:512+(j-1)*256),3584,n,n,null,px=>{
      const b=brush(px,n),{air,line,face,ice,star}=b;
      const c=[0x9a68ff,0x397cff,0xfbb593,0x46abff][j], glow=[lilac,frost,honey,frost][j];
      const w=[8.6,7.35,6.4,10][j],edge=j===0?0xc8aaff:white;
      air(0,12,w*4.4,135,c,.55);air(0,-49,58,54,c,.68);
      const tip=[0,118],root=[0,-52];
      for(const s of [-1,1]){
        const shoulder=[s*w,-52],cut=[s*w,91],inner=[s*(w-2),79];
        face([root,shoulder,cut,tip],s<0?c:glow,j===0?.72:.95);
        face([shoulder,cut,tip,inner,[s*w*.63,-51]],white,.89);
        line([shoulder,cut,tip],edge,1.8);line([inner,[s*w*.59,-43]],white,.87,.65);
        face([[s*w,-47],[0,-23],[s*w,22]],glow,.66);
        face([[0,26],[s*w,57],[0,91]],white,.38);
        if(j===0)line([[s*w,-24],[s*w*.27,14],[-s*w*.65,56]],white,1.1,.77);
      }
      line([root,tip],white,j===0?1.2:2.6,.97);
      // Dark leather grip, gold wire winding, double swept quillons
      face([[-4,-109],[4,-109],[5,-48],[-5,-48]],0x261e45);
      line([[-3,-110],[-3,-52]],glow,1.5,.96);
      for(let z=0;z<7;z++)line([[-4,-98+z*5],[4,-101+z*5]],honey,1,.86);
      for(const s of [-1,1]){
        const path=q=>q.map(([x,y])=>[s*x,y]);
        const guard=path([[0,-55],[15,-66],[25,-68],[34,-84],[30,-63],[19,-53],[31,-54],[22,-48],[11,-48],[0,-28]]);
        face(guard,0x603052);line([...guard,guard[0]],0xffdb91,2.5);
        face(path([[0,-56],[20,-62],[32,-80],[25,-60],[12,-52],[0,-37]]),0xffab51,.95);
        line(path([[0,-51],[23,-61],[32,-78]]),0xfffadd,1.9);
        line(path([[8,-59],[12,-71],[8,-80]]),honey,2.4);
        line(path([[5,-102],[9,-107],[0,-116]]),honey,2.3);
      }
      for(const y of [-99,-68,-64])line([[-6,y],[6,y]],honey,2);
      face([[0,-73],[11,-53],[0,-30],[-11,-53]],0x442053);
      line([[0,-73],[11,-53],[0,-30],[-11,-53],[0,-73]],honey,2);
      ice(0,-51,7,15,c,1);ice(0,-108,5,10,c,1);star(0,-56,4,glow);
      if(j!==0){air(0,53,20,60,glow,.43);star(0,107,9,glow,.96);}
      lighting(px,n,c,1.56);
    });
  }
}
