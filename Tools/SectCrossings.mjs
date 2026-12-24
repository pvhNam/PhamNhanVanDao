// node Tools/SectCrossings.mjs from the Unity project root.
// Pixel art for ARCH_BRIDGES, WATERMILL and WATERWHEEL_KHI_CU in tong_mon_layout.py.
// The deck, railings, spokes and mill walls have a height per pixel like the
// duel platform. The shader converts that height to view depth at the final UV.
import assert from 'node:assert/strict';
import {pal,save} from './SectPixelArt.mjs';
const {sin,cos,PI,abs,floor,round,ceil,max,min,hypot}=Math;
const W=1024,H=608,ppu=24,cos30=Math.sqrt(.75);
const pixels=new Uint32Array(W*H),heights=new Float32Array(W*H).fill(-100);
const stone=pal('1c2a41 374763 52657e 73859a 94a4b5 b4bdc8 cdd4d5 e2e4dc fff3d9');
const path=pal('4b535e 727e88 868f94 999fa1 aab0ae b8bbb5 cbcac0 d6d5c9 e8e7d4');
const brass=pal('37202a 723524 9c5827 c27b30 edab46 ffd976 fff1b4');
const jade=pal('10223b 123849 125162 146976 298687 4db6aa 8be9c8');
const wood=pal('241821 40202a 5a3024 773a23 934c26 b46831 d78b40 eead53 ffd884');
const iron=pal('1f1d2d 344056 49586b 718597 9fb3b6 d6d6bb');
const water=pal('10455b 136073 1b828e 38a9ad 66d6ce a2f8ec eefffd');
const straw=pal('361e25 5b3020 854623 a75e2c c48138 e2a445 f5bf5e ffdb84 fff2b2');
const plaster=pal('4b2d29 71402b 90563a ad7146 c79059 dca56d ecc686 f6d797');
const paper=pal('e79437 f3bb56 ffd77a ffe68d fff3c4');
const hash=(x,y)=>((Math.imul(x|0,307)+Math.imul(y|0,1459)+Math.imul(x*y|0,619))>>>0)%101;
const shift=([x,y,z],dx,dy,dz=0)=>[x+dx,y+dy,z+dz];
const mix=(p,q,t)=>p.map((v,i)=>v+(q[i]-v)*t);

// Small, orthographic pixel canvas. Positive Y is down on the sheet. A
// separate depth test keeps the far spokes behind the scoops at every pose.
function cell(left,top,w,h,cx,cy,angle,scale=1){
  const a=angle*PI/180,c=cos(a),s=sin(a);
  function project(x,y,z){
    return [cx+scale*ppu*(c*x-s*y),cy-scale*ppu*(.5*(s*x+c*y)+cos30*z),z*scale];
  }
  function ink(x,y,z,col,lit=false){
    x=round(x);y=round(y);
    assert(x>0 && y>0 && x<w-1 && y<h-1 && col!==undefined,'outside cell '+[left,top,x,y,col]);
    const i=(y+top)*W+x+left;
    if(heights[i]>z+.016)return;
    heights[i]=z;
    const depth=lit?255:max(1,min(250,round(24+50*z)));
    pixels[i]=depth<<24|col&0xffffff;
  }
  function dot(p,col,lit=false){ink(...p,col,lit);}
  function line(a,b,col){
    const n=ceil(max(1,abs(a[0]-b[0]),abs(a[1]-b[1]))*1.4);
    for(let i=0;i<=n;i++)dot(mix(a,b,i/n),col);
  }
  function tri([x,y,z],[a,b,c],[d,e,f],col,lit){
    const det=(a-x)*(e-y)-(d-x)*(b-y);
    if(abs(det)<.00001)return;
    for(let j=ceil(min(y,b,e));j<=max(y,b,e);j++)
      for(let i=ceil(min(x,a,d));i<=max(x,a,d);i++){
        const u=((i-x)*(e-y)-(j-y)*(d-x))/det;
        const v=((j-y)*(a-x)-(i-x)*(b-y))/det;
        if(u>=-.0001 && v>=-.0001 && u+v<=1.0001)
          ink(i,j,z+(c-z)*u+(f-z)*v,col,lit);
      }
  }
  function quad(a,b,c,d,col,lit=false){tri(a,b,c,col,lit);tri(a,c,d,col,lit);}
  function bar(a,b,colors,wide=1){
    const dx=b[0]-a[0],dy=b[1]-a[1],l=max(1,hypot(dx,dy));
    const side=(p,k)=>shift(p,-dy*k/l,dx*k/l);
    const start=-colors.length*wide*.5;
    for(let i=0;i<colors.length;i++){
      const k=start+i*wide;
      quad(side(a,k),side(b,k),side(b,k+wide),side(a,k+wide),colors[i]);
    }
  }
  return {project,ink,dot,line,quad,bar};
}

// The diagonal span is projected from the same curved flagstones as the
// two straight spans. Its parapets remain vertical, even on the slope.
function arch(diagonal){
  const {project:p,ink,line,quad}=cell(diagonal?160:0,0,160,112,80,72,diagonal?42:0);
  const rise=diagonal?.6:.7;
  const h=x=>rise*(1-(x/2.6)**2);
  const deck=(x,y,lift=0)=>p(x,y,h(x)+lift);
  const underside=x=>-.23+(rise-.24)*max(0,1-(x/2.05)**2)**.6;
  for(let i=0;i<128;i++){
    const a=-2.6+5.2*i/128,b=-2.6+5.2*(i+1)/128;
    const edge=(x,t)=>p(x,-1.31,h(x)*t+underside(x)*(1-t));
    const seam=i%10===3;
    for(const [lo,hi,k] of [[0,.15,0],[.15,.25,2],[.25,.72,seam?1:3+floor(i/10)%2],[.72,1,1]])
      quad(edge(a,lo),edge(b,lo),edge(b,hi),edge(a,hi),stone[k]);
    line(edge(a,0),edge(b,0),stone[0]);
    for(const y of [-1,1]){
      const rim=(x,z)=>deck(x,y*1.31,z);
      for(const [z,k] of [[-.12,0],[-.08,2],[-.04,5],[.01,7]])
        line(rim(a,z),rim(b,z),stone[k]);
    }
    quad(deck(a,-1.29),deck(a,1.29),deck(b,1.29),deck(b,-1.29),path[1]);
    for(let row=0;row<6;row++){
      const y=-1.29+row*.43;
      const block=floor((i+12*(row%2))/24);
      const k=abs(y+.215)>1 ? 3:4+hash(row,block)%2;
      const tone=(i+12*(row%2))%24===0?1:k;
      quad(deck(a,y),deck(a,y+.43),deck(b,y+.43),deck(b,y),path[tone]);
      line(deck(a,y+.43),deck(b,y+.43),path[2]);
      line(deck(a,y+.35),deck(b,y+.35),path[tone+1]);
    }
  }
  // End courses anchor the abutments to the bank.
  for(const end of [-1,1]){
    const x=end*2.6;
    const point=(u,v)=>p(x+end*u,v,.01);
    for(const [i,shade] of [[0,6],[1,4],[2,3]]){
      const u=i*.045;
      line(point(u,-1.24),point(u,1.24),stone[shade]);
    }
  }
  for(const side of [1,-1]){
    const y=side*1.2;
    // Two bevelled string courses and an open balustrade.
    for(const [z,tones] of [[.04,[1,5,3,0]],[.46,[1,7,5,3,1]]]){
      for(let i=0;i<52;i++){
        const x=-2.6+.1*i;
        for(let t=0;t<tones.length;t++){
          const hh=z+(tones.length-2-t)/21;
          line(deck(x,y,hh),deck(x+.1,y,hh),stone[tones[t]]);
        }
      }
    }
    for(let i=0;i<=8;i++){
      const x=(i-4)*.65;
      const [u,v,base]=deck(x,y);
      const big=i%4===0;
      function strip(j,w,cols){
        for(let k=-w;k<=w;k++)
          ink(u+k,v-j,base+j/(cos30*ppu)+.055,cols[min(k+w,cols.length-1)]);
      }
      for(let j=0;j<=11;j++)strip(j,big?3:2,(big?[0,7,6,5,4,2,0]:[1,6,5,3,1]).map(k=>stone[k]));
      for(const [j,tone] of [[0,0],[1,3],[2,6],[11,1],[12,6],[13,2]])
        strip(j,big?4:2,[stone[1],stone[tone],stone[tone],stone[tone],stone[tone],stone[tone],stone[tone],stone[tone],stone[1]]);
      if(!big)continue;
      for(let j=3;j<11;j++)strip(j,1,[stone[2],jade[2],jade[1]]);
      for(let j=5;j<=8;j++)strip(j,0,[brass[j===8?6:3]]);
      strip(13,4,[brass[0],brass[4],brass[5],brass[4],brass[4],brass[3],brass[3],brass[2],brass[0]]);
      for(const [j,w,tone] of [[14,3,1],[15,2,4],[16,2,5],[17,1,3],[18,0,1]])
        strip(j,w,[jade[0],jade[min(6,tone+1)],jade[tone],jade[tone],jade[2],jade[1],jade[0]]);
      strip(18,0,[brass[4]]);
      if(i!==4){
        for(let j=5;j<=8;j++)for(let k=-1;k<=1;k++)
          ink(u+k,v-j,base+j/(cos30*ppu)+.062,paper[j===8?1:j===5?2:4],true);
      }
    }
  }
}
arch(false);arch(true);

// The old blades and cottage share a single object ID. Paint the hidden
// planks and windows too, so that they appear again between moving spokes.
function mill(small){
  const {project,line,bar,quad}=small?cell(544,0,160,160,112,108,87,.85)
    :cell(320,0,224,160,80,128,-29.4);
  const w=small?1.8:2.3,d=small?1.4:1.7;
  const p=(x,y,z)=>project(x,y+d+.9,z);
  const side=small?-1:1;
  function facade(width,pos,door){
    const rect=(u,v,x,y,c,lit)=>quad(pos(u,v),pos(u,y),pos(x,y),pos(x,v),c,lit);
    rect(-width-.14,0,width+.14,.25,stone[0]);
    for(let i=-width-.12;i<width;i+=.66)
      rect(i,.05,min(i+.61,width+.1),.21,stone[3]);
    rect(-width,.24,width,1.65,wood[0]);
    for(let j=0;j<22;j++){
      const v=.34+j*.06;
      rect(-width+.06,v,width-.06,v+.06,plaster[j>17?2:j>13?3:j>11?4:5]);
    }
    for(let i of [-width,0,width]){
      rect(i-.094,.2,i+.094,1.7,wood[1]);
      rect(i-.05,.25,i+.015,1.7,wood[4]);
    }
    rect(-width,.28,width,.32,wood[5]);
    for(const s of [-1,1]){
      const x=s*width*.5;
      if(door && s===-1){
        rect(x-.53,.24,x+.53,1.52,wood[1]);
        for(let j=-3;j<3;j++){
          const a=x+j*.14;
          rect(a,.24,a+.125,1.41,wood[3+(j&1)]);
          rect(a,.24,a+.025,1.41,wood[5]);
        }
        for(const v of [.39,1.18]){
          rect(x-.45,v,x+.45,v+.1,wood[0]);
          rect(x-.45,v+.07,x+.45,v+.12,brass[2]);
        }
        bar(pos(x-.37,1.19),pos(x+.36,.49),[wood[5],wood[2]]);
        rect(x+.24,.76,x+.32,.87,brass[5]);
      }else{
        const r=min(.54,width*.36);
        rect(x-r-.08,.48,x+r+.08,1.4,wood[1]);
        for(let k=-2;k<2;k++)for(let j=0;j<2;j++){
          const a=x+k*r/2,v=.61+j*.325;
          rect(a,v,a+r/2-.05,v+.276,paper[3-j],true);
        }
        rect(x-r-.14,.45,x+r+.14,.55,wood[0]);
        rect(x-r-.14,.52,x+r+.14,.58,wood[5]);
        rect(x-r-.09,1.28,x+r+.09,1.35,wood[4]);
      }
    }
    rect(-width-.1,1.44,width+.1,1.74,wood[2]);
    rect(-width-.12,1.51,width+.12,1.61,wood[5]);
  }
  // Face the entrance towards the bank path, clear of the turning wheel.
  facade(w,(x,z)=>p(x,-d,z),false);
  facade(d,(y,z)=>p(side*w,y,z),true);
  // Two shallow dressed slabs bridge the clearance at the house footprint.
  const step=(x,y,z)=>p(side*(w+x),y-d*.5,z);
  for(const [back,front,width,z] of [[.38,.92,.73,.12],[0,.46,.65,.24]]){
    const l=step(front,-width,z),r=step(front,width,z);
    quad(l,r,step(front,width,z-.12),step(front,-width,z-.12),stone[2]);
    quad(l,r,step(back,width,z),step(back,-width,z),path[4]);
    line(l,r,path[7]);
    line(l,step(back,-width,z),stone[2]);
    line(step(front,0,z),step(back,0,z),path[1]);
  }
  const ridge=w-d;
  const peak=2.04+d*1.1;
  // Four overlapping, tied courses of straw run outwards from the ridge.
  for(let face=0;face<4;face++){
    const edge=(s,t,z=0)=>{
      const x=ridge+(d+.6)*t,y=.045+(d+.555)*t;
      const h=1.73+(peak-1.73)*(1-t)**1.35+.09*t*s*s+z;
      return face%2?p(face===1?x:-x,s*y,h):p(s*x,face===0?-y:y,h);
    };
    const tone=face===(small?3:0)?5:face%2===0?4:3;
    for(let i=0;i<48;i++){
      const s=i/24-1,u=s+1/24;
      quad(edge(s,1,-.23),edge(u,1,-.23),edge(u,1),edge(s,1),wood[2]);
      line(edge(s,1,-.2),edge(u,1,-.2),wood[0]);
    }
    for(let row=0;row<5;row++){
      const n=round((face%2?2:2+ridge*3)+(row+1)*6);
      const a=row*.2,b=a+.2;
      for(let i=0;i<n;i++){
        const s=i*2/n-1,u=s+2/n;
        const grain=hash(i+8,row+face*91);
        const l=tone+(grain>70?1:grain<12?-1:0);
        for(const [t,q,k] of [[a,a+.031,l-2],[a+.031,b-.024,l],[b-.024,b,l+1]]){
          quad(edge(s,t),edge(u,t),edge(u,q),edge(s,q),straw[k]);
        }
        line(edge(s,a),edge(s,b),straw[l-1]);
        line(edge((s+u)/2,b-.014,.025),edge((s+u)/2,b-.055-grain*.0009,.025),straw[l+1]);
        line(edge(s,b,.023),edge(u,b,.023),straw[grain%3===1?2:1]);
      }
    }
    for(let i=0;i<12;i++)
      bar(edge(side,i/12,.05),edge(side,(i+1)/12,.05),[straw[2],straw[5],straw[3]]);
  }
  bar(p(-ridge-.09,0,peak+.03),p(ridge+.09,0,peak+.03),[wood[1],wood[6],wood[5],wood[4],wood[2],wood[0]]);
}
mill(false);mill(true);

// One eighth turn loops exactly. Each of the eight spokes has two
// paddles. A blade at the bottom moves downstream (+local X). The small
// wheel turns its face out from the workshop instead of being edge-on.
function wheel(small,frame){
  const {project:p,line,quad,bar,dot}=cell(frame%8*128,160+112*(floor(frame/8)+(small?2:0)),
    128,112,64,80,small?-128:-29.4,small?.85:1);
  const near=small?1:-1;
  const point=(t,r,w=0,offset=0)=>p(r*cos(t)-offset*sin(t),near*w,1.25+r*sin(t)+offset*cos(t));
  const phase=frame*PI/64;
  const centre=(axis)=>p(0,near*axis,1.25);
  bar(centre(-1.28),centre(.39),[wood[0],wood[2],wood[4],wood[2],wood[0]]);
  for(let k=0;k<16;k++){
    const t=k*PI/8+phase;
    const blade=(r,u,d)=>point(t,r,u,d);
    for(const side of [-1,1]){
      const light=cos(t)*side;
      for(let j=0;j<3;j++){
        const u=(j-1.5)*.26,v=u+.26,o=.072*side;
        const tone=(light>.26?5:light>-.52?4:2)+(j%2);
        quad(blade(1.17,u,o),blade(1.17,v,o),blade(1.71,v,o),blade(1.71,u,o),wood[tone]);
        line(blade(1.17,u,o),blade(1.71,u,o),wood[tone-2]);
      }
    }
    const n=sin(t)>.15?6:4;
    quad(blade(1.71,-.39,-.072),blade(1.71,-.39,.072),blade(1.71,.39,.072),blade(1.71,.39,-.072),wood[n]);
    for(const d of [-.072,.072]){
      line(blade(1.71,-.39,d),blade(1.71,.39,d),d<0?wood[0]:wood[n+1]);
      line(blade(1.17,.39,d),blade(1.71,.39,d),wood[1]);
    }
    line(blade(1.71,.39,0),blade(1.71,-.39,0),wood[n]);
    line(blade(1.71,.39,0),blade(1.17,.39,0),wood[5]);
  }
  for(const side of [-1,1]){
    const f=side*.36;
    for(let k=0;k<8;k++){
      const t=k*PI/4+phase;
      const a=point(t,.12,f),b=point(t,1.54,f);
      const tone=side<0?2:sin(t)>.2?7:6;
      bar(a,b,[wood[0],wood[tone-2],wood[tone],wood[0]]);
      const brace=point(t,.69,f);
      for(const dir of [-1,1])
        bar(brace,point(t+dir*.24,1.12,f),[wood[1],wood[tone-1]],.83);
    }
    // Built-up bands of wood with iron dogs, bronze heads and end grain.
    for(const [r,size] of [[1.13,3],[1.53,5]]){
      for(let k=0;k<144;k++){
        const t=k*PI/72+phase,u=t+PI/72;
        const lit=sin(t)-.56*cos(t);
        const tone=side<0?3:lit>.15?7:lit>-.58?6:5;
        for(let j=0;j<size;j++){
          const rr=r+.047*(j-(size-1)*.5);
          const color=j===0||j===size-1?wood[0]:k%9===0?iron[1]:wood[j===size-2?tone+1:tone-1];
          line(point(t,rr,f+.075),point(u,rr,f+.075),color);
        }
      }
      for(let i=0;i<16;i++){
        const a=point(i*PI/8+phase,r,f+.105);
        dot(a,brass[5]);dot(shift(a,0,1),iron[1]);
      }
    }
  }
  // Fixed hub, raised metal collars, and a jade axle pin.
  bar(centre(.36),centre(.75),[iron[0],iron[4],wood[6],wood[5],wood[4],wood[3],wood[1],iron[0]]);
  const hub=centre(.75);
  for(let y=-7;y<=7;y++)for(let x=-7;x<=7;x++){
    const r=hypot(x,y);
    if(r>6)continue;
    const bright=y+x*.35<-.1;
    const c=r>5?iron[0]:r>4?brass[bright?5:2]:r>3?wood[2]:r>2?brass[4]:jade[bright?5:2];
    dot(shift(hub,x,y,.018-y/21),c);
  }
  // Discard submerged geometry, keeping open spaces between paddles.
  const row=160+112*(floor(frame/8)+(small?2:0));
  for(let j=0;j<112;j++)for(let i=0;i<128;i++){
    const index=(row+j)*W+128*(frame%8)+i;
    if(heights[index]<.04)pixels[index]=0;
  }
  // The pale line hugs the wetted portion of the rim on the camera side.
  const contact=(x,y,z)=>p(x,near*y,z);
  for(let i=0;i<=54;i++){
    const x=(i-27)*.042;
    const a=sin(PI*.25*frame-i*.48);
    const y=.37+.035*sin(i*.28+phase*8);
    const base=contact(x,y,.074);
    dot(shift(base,0,2),water[1]);
    dot(shift(base,0,1),water[3]);
    dot(base,water[a>.08?5:4]);
    if(a>.4)dot(shift(base,0,-1),water[6]);
    if((i+frame*3)%8<3)dot(shift(base,0,3),water[4]);
  }
  // The blade dipping into the stream leaves a little foam; the blade
  // coming up the far side carries droplets up and then lets them fall.
  for(const side of [-1,1]){
    for(let i=0;i<42;i++){
      const age=((frame+3*i)%8)/8;
      const offset=((i*13)%29)/28;
      const x=side*(1.02+.13*offset)+(age-.5)*.61;
      const q=p(x,near*(offset*1.2-.37),.086+.052*sin(age*PI));
      line(q,shift(q,i%5-2,0),water[2+i%5]);
      if(i%2===0)dot(shift(q,1,-1),water[5]);
    }
    for(let i=0;i<19;i++){
      const t=((frame+i*5)%8)/8;
      const dx=.17+i%5*.081;
      const z=.09+sin(PI*t)*(.22+.12*(i%4))*(side<0?.5:1);
      const q=p(side*(1.07+t*dx),near*(.68-i%6*.124),z);
      dot(q,water[6]);dot(shift(q,0,1),water[4]);
      if(i%4===2)dot(shift(q,1,1),water[3]);
      if(i%4===1 && t<.62){
        const foot=p(side*(1.07+t*dx*.65),near*.48,.09);
        line(foot,mix(foot,q,.59),water[4]);
        dot(mix(foot,q,.68),water[6]);
      }
    }
  }
}
for(let i=0;i<16;i++){wheel(false,i);wheel(true,i);}

save('CauDaGuongNuocPixel',W,H,pixels);
