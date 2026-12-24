// node Tools/PixelArchitecture.mjs (Node 26, from the project root)
// Original pixel sprites. Local x=0 lies on the centre line of a bay.
// The spacing of the six posts follows the gate in Tools/Blender/tam_quan.py.
import { writeFileSync } from 'node:fs';
import { crc32, deflateSync } from 'node:zlib';
import assert from 'node:assert/strict';

const {abs, round, floor, min, max, sin, PI} = Math;
const palette = s => s.split(' ').map(v => parseInt(v+'ff',16));
const [ink,deep] = palette('182037 101829');
const stone = palette('303951 4c5876 717f9e 96a2bc b9c0d1 d9d9db f4ead6 fff5df');
const gold = palette('513338 875036 b57432 d99639 f2bd52 ffdd82 fff0b9');
const jade = palette('112638 123544 174555 1a5662 196871 217d7f 399792 56afa1 8dd4b2 c6eed0');
const red = palette('321e2a 562631 7e3130 b04431 d95b36 ff8640 ffc456 fff4af');
const gem = palette('123641 08615e 11907e 1ebfa0 51e6ba b8ffe2 f6ffde');
const dir = 'Assets/Art/ThanhHuyenTong/';

function word(n) { const b = Buffer.alloc(4); b.writeUInt32BE(n); return b; }
function chunk(type, bytes) {
  const data = Buffer.concat([Buffer.from(type),bytes]);
  return Buffer.concat([word(bytes.length),data,word(crc32(data))]);
}
function sprite(name,w,h,draw) {
  const raw = Buffer.alloc(h*(4*w+1)), cx = (w-1)/2;
  const index = (x,y) => y*(4*w+1)+1+4*(x+cx);
  let band=0;
  function dot(x,y,c) {
    x=round(x); y=round(y)+band;
    if(abs(x)>=cx || y<=0 || y>=h-1 || c===undefined) throw Error(name+' at '+[x,y,c]);
    raw.writeUInt32BE(c,index(x,y));
  }
  function box(x0,y0,x1,y1,c) {
    for(let y=round(y0); y<=round(y1); ++y)
      for(let x=round(x0); x<=round(x1); ++x) dot(x,y,c);
  }
  function line(x,y,u,v,c) {
    const n=max(abs(u-x),abs(v-y),1);
    for(let i=0; i<=n; i++) dot(x+(u-x)*i/n,y+(v-y)*i/n,c);
  }
  function path(x,y,s,pts,c) {
    for(let i=2;i<pts.length;i+=2)
      line(x+s*pts[i-2],y+pts[i-1],x+s*pts[i],y+pts[i+1],c);
  }
  function strip(x,y,r,colors) {
    colors.forEach((c,i)=>box(x-r,y+i,x+r,y+i,c));
  }
  function panel(x,y,r,b,c,edge=ink) {
    box(x-r,y,x+r,b,edge);
    box(x-r+1,y+1,x+r-1,b-1,c);
  }
  // One-pixel rim in the shadow colour; all three openings stay clear.
  draw({dot,box,line,path,strip,panel}, (row,stride=64)=>{band=row*stride;});
  const mask = Buffer.from(raw);
  for(let y=1;y<h-1;y++) for(let x=1-cx;x<cx;x++) {
    const j=index(x,y)+3;
    if(!mask[j] && (mask[j-4] || mask[j+4] || mask[j-4*w-1] || mask[j+4*w+1]))
      raw.writeUInt32BE(ink,j-3);
  }
  if(name==='CongTamQuanPixel') {
    for (const [x,half,top] of [[0,35,155],[-152,16,206],[152,16,206]])
      for (let y=top;y<h;y++) for(let i=-half;i<=half;i++)
        assert.equal(raw[index(x+i,y)+3],0,'walkway occluded');
  }
  const png = Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
    chunk('IHDR',Buffer.concat([word(w),word(h),Buffer.from([8,6,0,0,0])])),
    chunk('IDAT',deflateSync(raw,{level:9})),chunk('IEND',Buffer.alloc(0))]);
  writeFileSync(dir+name+'.png',png);
  console.log(name,w,h,png.length);
}

const both=[-1,1];
function jewel(p,x,y,r,h=r+1) {
  for(let j=-h;j<=h;j++) {
    const a=round(r*(1-abs(j)/h));
    for(let k=-a;k<=a;k++) {
      const d=a-abs(k), l=j<0?(k<=0?4:3):(k<0?2:1);
      let c=d===0?gold[0]:d===1?gold[l+1]:d===2?gold[3]:d===3?gem[0]:gem[l];
      if(j===0 && d>=4)c=gem[k<0?4:2];
      if(k===0 && d>=4)c=gem[j<0?5:3];
      p.dot(x+k,y+j,c);
    }
  }
  if(r>=6) p.dot(x-1,y-1,gem[6]);
}

// Hand-drawn ridge tail and wing tips. The lower stroke casts a dark lip.
function swallow(p,x,y,s,large) {
  const curl = large ? [-16,2,-12,2,-6,0,-3,-3,0,-9,0,-13] : [-10,2,-6,1,-2,-2,0,-7];
  for(const [dy,c] of [[4,ink],[3,jade[1]],[2,jade[4]],[1,gold[2]],[0,gold[5]]])
    p.path(x,y+dy,s,curl,c);
  const top=large?13:7;
  p.box(x-1,y-top+1,x+1,y-top+5,gold[3]);
  p.dot(x,y-top,gold[6]);
  p.dot(x-1,y-top+2,gold[5]);
  p.path(x,y,s,[-9,2,-6,1,-4,-2,-4,-4,-6,-5,-8,-4,-8,-2,-6,-2],gold[2]);
  p.path(x,y,s,[-9,1,-6,0,-5,-2,-5,-4,-7,-5],gold[5]);
}
function crown(p,x,y) {
  p.strip(x,y-4,10,[gold[2],gold[5],gold[3],gold[1],ink]);
  p.strip(x,y-8,6,[gold[5],gold[3],gold[1],gold[2]]);
  for(const s of both) {
    for(let k=0;k<4;k++) p.path(x,y-k,s,[2,-6,6,-6,9,-8,11,-12,10,-10,7,-9,5,-10],
      [gold[0],gold[2],gold[4],gold[6]][k]);
    p.path(x,y,s,[0,-24,2,-19,1,-17],gold[2]);
  }
  p.box(x-1,y-24,x,y-17,gold[4]);
  p.dot(x,y-25,gold[6]);
  jewel(p,x,y-13,7,9);
}
function rafters(p,x,y,a,n) {
  for(const s of both) {
    // Cantilevered brackets between the last column and the turned eave.
    for(let i=0;i<=10;i++) {
      const xx=x+s*(a+i-3), j=y-7-i;
      p.box(xx,y-23,xx,j,red[1]);
      p.strip(xx,j-2,0,[red[3],gold[3],red[0]]);
    }
  }
  p.strip(x,y-10,a,[ink,deep,jade[1],jade[1],ink,jade[0],deep,deep,red[0],red[2],
    red[3],red[2],red[1],gold[2],ink]);
  for(let i=-n;i<=n;i++) {
    const u=x+round((a-6)*i/n);
    p.strip(u,y-11,5,[ink,gold[1],red[2],red[1],deep]);
    p.strip(u,y-7,3,[jade[4],jade[2],jade[1],red[1],ink]);
    p.strip(u,y-6,1,[gold[4],gold[2],gold[1]]);
    if(i%2===0) {
      p.strip(u,y-2,4,[ink,red[3],red[1],ink]);
      p.strip(u,y+2,2,[gold[4],gold[1],ink]);
    }
  }
}

// Project the barrel tiles down a concave roof. Each tile has a shaded
// trough, a glazed rib, a narrow reflected highlight and a separate round cap.
function roof(p,x,top,r,h,lift,crest=false) {
  const end=top+h, a=round(.69*r), wing=r-a, courses=round(h/7);
  const ribs=round(r/7);
  const edge = u => end-round(lift*(.18*u*u+.82*u**5));
  const topEdge = u => top+round(h*(.49*(1-(1-u)**3)-.23*u**4));
  const light = [2,4,5,4,3,2,1,1,2,2,2,1];
  const ends = [ink,jade[1],jade[3],jade[5],jade[6],jade[3],jade[2],ink,
    gold[2],gold[4],gold[1],red[1],red[3],red[1],ink];
  rafters(p,x,end+17,round(.81*r),round(r/14));
  for(let dx=-r;dx<=r;dx++) {
    const t=abs(dx)/r, e=edge(t), b=topEdge(max(0,abs(dx)-a)/wing);
    const length=e-b;
    for(let y=b;y<=e;y++) {
      const v=(y-top)/h;
      const f=(y-b)/max(1,length);
      const widen=a+(r-a)*(1-(1-v)**1.6);
      const u=dx*ribs/widen;
      const phase=u-floor(u);
      const row=(v+.18*v*(1-v))*courses;
      const id=round(u);
      let tint=light[floor(phase*12)];
      if (row-floor(row)<.13) tint--;
      else if(row-floor(row)<.25 && phase<.5) tint++;
      if(f<.23) tint-=f<.14?2:1;
      if(t>.81) tint--;
      if(f>.83) tint--;
      if(f>.5+.1*sin(id*.56) && f<.7+.08*sin(id*.56) && phase<.52) tint++;
      if(id%5===0 && phase>.08 && phase<.24) tint++;
      if(t>.68 && v<.42) tint++;
      p.dot(x+dx,y,jade[min(8,max(0,tint))]);
    }
    ends.forEach((c,k)=> {
      if(k>14-round(9*t**5)) return;
      const j=abs(round(dx-r/ribs*round(dx*ribs/r)));
      if(k>=2 && k<=6) {
        const v=k-2;
        if(j===3 || (j===2 && v>=3)) c=jade[0];
        else if(v===2 && j===0) c=gold[4];
        else if(j===2 || v===4) c=jade[2];
        else if(v===1) c=jade[7];
      }
      p.dot(x+dx,e+k,c);
    });
  }
  for(const s of both) {
    for(let k=0;k<=wing;k++) {
      const u=k/wing, xx=x+(a+k)*s, yy=topEdge(u);
      p.strip(xx,yy-3,0,[ink,jade[6],jade[4],jade[1],jade[2]]);
      const bend=top+round((h-lift)*(2*u-u*u));
      p.strip(xx,bend,0,[gold[5],gold[2],jade[2],jade[1],jade[0]]);
    }
    const ey=edge(1);
    swallow(p,x+s*r,ey+2,s,r>95);
    p.path(x+s*r,ey,s,[0,3,-3,7,-7,9,-11,11],gold[4]);
    p.dot(x+s*(r-4),ey+6,gold[6]);
  }
  p.strip(x,top-3,a,[ink,gold[4],gold[2],jade[2],jade[5],jade[3],jade[1],jade[0]]);
  for(let i=-a+2;i<a;i+=7)p.strip(x+i,top,0,[jade[2],jade[4],jade[2]]);
  for(const s of both) {
    swallow(p,x+(a+3)*s,top-4,s,true);
    jewel(p,x+(a-1)*s,top,4,5);
  }
  if(crest)crown(p,x,top-2);
}
function lantern(p,x,y,drop) {
  p.box(x-1,y,x+1,y+drop,ink);
  p.box(x,y,x,y+drop,gold[3]);
  p.strip(x,y,2,[red[0],gold[5],gold[2],ink]);
  y+=drop;
  p.strip(x,y,4,[ink,gold[4],gold[2],red[1]]);
  const widths=[4,6,7,8,8,9,9,9,9,9,8,8,7,6,4];
  for(let i=0;i<widths.length;i++) {
    const w=widths[i];
    for(let u=-w;u<=w;u++){
      let k=3+(u<0?1:0)+(abs(u)<4?1:0);
      if(u===-2 && i>4 && i<10)k=6;
      if(i<3 || i>11)k--;
      if(abs(u)===4||abs(u)===7)k--;
      if(abs(u)===w)k=1;
      p.dot(x+u,y+4+i,red[max(1,k)]);
    }
  }
  p.strip(x,y+19,4,[ink,gold[4],gold[1]]);
  p.strip(x,y+22,1,[gold[5],gold[2],red[2],red[3],red[3],red[2],red[2],red[1]]);
  p.path(x,y,1,[-2,11,0,8,2,11,0,14,-2,11],gold[5]);
  p.box(x-5,y+7,x-5,y+9,gold[5]);
}
function chime(p,x,y) {
  p.strip(x,y,0,[ink,gold[2],gold[4],gold[2],gold[1],gold[0],gold[2],gold[4]]);
  p.strip(x,y+7,2,[gold[1],gold[5],gold[3],gold[3],gold[2]]);
  p.strip(x,y+12,3,[gold[5],gold[2]]);
  p.strip(x,y+14,0,[gold[1],gold[4],red[3],red[2],red[2],red[1]]);
  p.box(x-1,y+9,x-1,y+11,gold[6]);
}

// Carved stonework. Offset the light and dark contours of the ruyi
// to read as a relief even at the map's lower zoom levels.
function cloud(p,x,y,large) {
  const curl=large ? [0,4,4,3,10,-3,13,-3,16,0,16,2,14,4,11,4,9,2,10,0,12,0,12,1]
                  : [0,2,3,1,5,-1,7,-1,9,1,8,3,6,3,5,2];
  for(const s of both) {
    for(const j of [2,1,0,-1]) {
      const c=stone[j===2?1:j===1?3:j===0?5:6];
      p.path(x,y+j,s,curl,c);
      if (large)p.path(x,y+j,s,[15,-1,17,-2,20,1,23,1,25,-1],c);
    }
  }
}
function course(p,x,y,r,h,lit=5) {
  p.panel(x,y,r,y+h-1,stone[lit-1]);
  p.box(x-r+1,y+1,x+r-1,y+1,stone[lit+1]);
  p.box(x-r+1,y+2,x-r+3,y+h-2,stone[lit]);
  p.box(x+r-4,y+2,x+r-1,y+h-2,stone[lit-2]);
  p.box(x-r+2,y+h-2,x+r-1,y+h-2,stone[lit-3]);
}
function column(p,x,y,r) {
  const b=298;
  p.panel(x,y,r,b-7,stone[4]);
  for(const [i,col] of [[-r+1,6],[-r+2,5],[-r+3,3],[r-3,3],[r-2,2],[r-1,1]])
    p.box(x+i,y+1,x+i,b-6,stone[col]);
  p.box(x-r+1,y+1,x+r-1,y+12,stone[2]);
  p.box(x-r+1,y+13,x+r-3,y+16,stone[3]);
  const t=y+12, z=b-33, u=r-5;
  p.panel(x,t,u+1,z,gold[2],stone[1]);
  p.panel(x,t+2,u-1,z-2,jade[2],gold[5]);
  p.box(x-u+2,t+4,x+u-2,z-5,jade[3]);
  p.box(x-u+2,t+4,x-u+3,z-5,jade[4]);
  p.box(x-1,t+6,x+1,z-6,gold[1]);
  p.box(x,t+6,x,z-6,gold[4]);
  for(const h of [t+10,z-10]) jewel(p,x,h,u-2,u+1);
  jewel(p,x,round((t+z)/2),u,u+4);
  course(p,x,y-4,r+3,7);
  p.strip(x,y+3,r+1,[gold[0],gold[4],gold[2],stone[1],stone[2]]);
  course(p,x,b-31,r+2,6);
  course(p,x,b-26,r+4,6);
  p.panel(x,b-21,r+1,b-5,stone[3],stone[1]);
  p.panel(x,b-19,r-2,b-8,stone[2],stone[4]);
  cloud(p,x,b-15,false);
  course(p,x,b-8,r+3,5);
  course(p,x,b-5,r+6,6,4);
}
function arch(p,x,y,r,n) {
  for(const s of both) for(let k=0;k<n;k++) {
    const dy=round(n*(1-(1-(1-k/n)**2)**.5));
    const u=x+s*(r-k);
    p.box(u,y,u,y+dy,stone[4]);
    p.strip(u,y+dy,0,[stone[6],stone[2],stone[1],ink]);
    if(dy>=5)p.strip(u,y+dy-4,0,[stone[3],stone[2]]);
  }
  for(const s of both)jewel(p,x+s*(r-4),y+2,3,4);
}
function wing(p,s) {
  const x=152*s;
  arch(p,x,200,38,21);
  p.panel(x,161,59,200,stone[4]);
  p.panel(x,176,38,197,stone[2],stone[6]);
  p.panel(x,178,36,195,stone[3],stone[1]);
  cloud(p,x,185,true);
  for(const d of both)jewel(p,x+d*31,186,4,6);
  p.strip(x,197,41,[stone[6],stone[4],stone[2],stone[1]]);
  column(p,s*105,198,10);
  column(p,s*199,198,13);
  for(const d of both)course(p,x+d*48,175,14,10,4);
  roof(p,x,114,74,43,20);
  lantern(p,x+s*63,156,12);
}

// Gold lettering on a lacquer sign. Hand-cut 6 x 9 capitals, including
// the circumflex and grave accent, independent of the host's fonts.
const caps={
  T:[63,45,12,12,12,12,12,12,30],
  H:[51,51,51,51,63,51,51,51,51],
  A:[12,12,30,18,18,63,51,51,51],
  N:[51,51,59,59,63,55,55,51,51],
  U:[51,51,51,51,51,51,51,51,30],
  Y:[51,51,51,18,30,12,12,12,30],
  'Ề':[63,49,48,50,62,50,48,49,63],
  'Ô':[30,51,51,51,51,51,51,51,30],
  'Á':[12,12,30,18,18,63,51,51,51],
  'Đ':[60,54,51,51,59,51,51,54,60],
  I:[30,12,12,12,12,12,12,12,30],
  'Ệ':[63,49,48,50,62,50,48,49,63],
  G:[30,51,49,48,55,51,51,51,30]
};
function lettering(p,x,base,text,litInk=false) {
  const shine=c=>litInk?lit(c,208):c;
  for(const c of text) {
    if(c===' ') {x+=5;continue;}
    for(const [dy,shade] of [[1,0],[0,1]]) {
      for(let row=0;row<9;row++) for(let k=0;k<6;k++)
        if(caps[c][row] & (32>>k)) p.dot(x+k,base+row+dy,shade?shine(gold[row<3?6:row<7?5:4]):gold[1]);
    }
    if('ỀÔỆ'.includes(c))p.path(x,base,1,[1,-2,2,-3,3,-3,4,-2],shine(gold[6]));
    if(c==='Ề')p.line(x,base-5,x+1,base-4,gold[5]);
    if(c==='Á')p.line(x+3,base-2,x+5,base-4,shine(gold[6]));
    if(c==='Ệ')p.box(x+2,base+10,x+3,base+10,shine(gold[5]));
    x+=7;
  }
}
function sign(p,y) {
  p.panel(0,y,66,y+36,gold[1]);
  p.panel(0,y+1,65,y+34,gold[3],gold[5]);
  p.panel(0,y+4,62,y+32,deep,gold[0]);
  p.panel(0,y+6,60,y+30,ink,gold[2]);
  for(const s of both)for(const j of [8,28])jewel(p,58*s,y+j,2,2);
  lettering(p,-53,y+15,'THANH HUYỀN TÔNG');
}

// Three separate silhouettes. The swept lower eave must clear the second
// floor at the centre, but its two tips rise past the upper windows.
const glaze=palette('101c32 112a40 10394b 104c59 106069 147576 208986 37a49a 60c4ac 93dfc0 cff4d4');
function gilt(p,x,y,s,pts,thin=false) {
  const ramp=thin?[ink,gold[1],gold[4]]:[ink,gold[1],gold[2],gold[4],gold[6]];
  ramp.forEach((c,i)=>p.path(x,y+ramp.length-1-i,s,pts,c));
}
function flyingTail(p,x,y,s,ornate) {
  // Split, swept swallow tail anchored to the hip rib.
  gilt(p,x,y,s,[-19,7,-14,7,-8,5,-3,1,0,-4,2,-13,1,-10,-3,-5,-10,-2,-15,-2]);
  p.path(x,y,s,[-12,4,-5,1,-2,-2,0,-6],glaze[7]);
  p.path(x,y,s,[-11,5,-6,3,-2,0,1,-6],glaze[2]);
  gilt(p,x,y,s,[-16,1,-10,-2,-8,-5,-9,-8,-13,-9,-15,-7,-14,-5,-12,-5],true);
  if(ornate) {
    gilt(p,x,y,s,[-17,0,-19,-5,-19,-10,-16,-14,-16,-9,-14,-7],true);
    jewel(p,x-8*s,y+3,5,5);
  }
  p.dot(x+2*s,y-14,gold[6]);
}
function crestLotus(p,y) {
  for(const s of both) {
    for(let i=0;i<3;i++){
      const h=y-5-5*i, reach=31-i*6;
      gilt(p,0,h,s,[4,0,16-i*4,-1,reach-6,-4,reach,-10,reach-2,-5,reach-6,0,12-i*2,4]);
      p.path(0,h,s,[6,2,reach-10,0,reach-5,-2],glaze[6+i]);
    }
    gilt(p,0,y,s,[1,-9,8,-11,11,-18,10,-25,14,-22,16,-16,15,-11,11,-6,6,-5],true);
    gilt(p,0,y,s,[0,-35,3,-29,4,-25,2,-21],true);
  }
  p.strip(0,y-4,14,[gold[1],gold[5],gold[3],gold[1],ink]);
  jewel(p,0,y-13,10,14);
}
function flyingRoof(p,style) {
  const imperial=style===1, skirt=style===2;
  const a=imperial?88:skirt?93:90, r=140, lift=skirt?36:imperial?39:35;
  const ridge=skirt?69:imperial?39:34;
  // The ridge and the long run above the pillars stay level. Only the
  // unsupported ends beyond the last bays sweep up.
  const edge=t=>106-lift*(max(0,t-.71)/.29)**2.45;
  const hip=u=>ridge*(1-u)**2+2*(skirt?82:95)*u*(1-u)+edge(1)*u*u;
  const ribs=imperial?17:19;
  // The bells hang from the curved corner, never from empty air.
  for(const s of both) {
    const u=127*s, yy=round(edge(127/r))+8;
    p.strip(u,yy,0,[ink,gold[3],gold[1],gold[4],gold[2],ink]);
    chime(p,u,yy+5);
  }
  rafters(p,0,123,114,9);
  for(let x=-r;x<=r;x++) {
    const k=abs(x), t=k/r, u=max(0,(k-a)/(r-a));
    const base=ridge, e=edge(t);
    const b=u>0?hip(u):base;
    if(u>0) {
      const back=skirt?69-12*u**3:base*(1-u)**2+2*77*u*(1-u)+50*u*u;
      for(let y=round(back);y<=round(b)+1;y++) {
        const j=(k+y*.38)%6;
        const l=j<1?0:j<2?4:j<3?3:1;
        p.dot(x,y,glaze[l+(y>back+4?1:2)]);
      }
      p.strip(x,back-2,0,[ink,glaze[8],glaze[5],glaze[2]]);
      if(!skirt&&k===r) p.box(x,back,x,round(b),gold[3]);
    }
    // Sunlight travels in bands across overlapping rows of glazed tile.
    for(let y=round(b);y<=round(e);y++) {
      const f=max(0,min(1,(y-base)/(e-base)));
      const v=max(0,min(1,(y-ridge)/(106-ridge)));
      const q=x*ribs/(a+(r-a)*(1-(1-v)**2.25));
      const id=floor(q), z=q-id;
      const row=(f+.11*f*(1-f))*(skirt?5:8);
      const seam=row-floor(row);
      let tone=[1,5,6,5,4,3,2,2,2,3,3,2][floor(z*12)];
      const shine=f+.036*sin(id*.37)+.055*sin(id*.88);
      if(shine>.25 && shine<.66) tone++;
      if(shine>.35 && shine<.5 && z<.46) tone++;
      if(f<.2)tone-=f<.09?3:1;
      if(f>.79)tone-=f>.92?2:1;
      if(u>.05) tone-=u>.6?2:1;
      if(seam<.14)tone-=2;
      else if(seam<.24 && z<.56)tone++;
      if((id+2)%5===0 && z<.26)tone++;
      p.dot(x,y,glaze[min(10,max(0,tone))]);
    }
    const step=abs(x-r/ribs*round(x*ribs/r));
    // Shadow beneath the fired tile ends and the curved gold fascia.
    const lip=[ink,glaze[2],glaze[5],glaze[7],glaze[4],glaze[3],glaze[1],ink,
      gold[5],gold[3],gold[1],red[1],red[3],red[1],ink];
    for(let j=0;j<lip.length;j++) {
      if(j>14-round(t**7*9))break;
      let c=lip[j];
      if(j>1 && j<7) {
        if(step>2.65 || (step>1.85 && j>=5))c=glaze[0];
        else if(step<1 && j===4)c=gold[5];
        else if(step<1 && j===5)c=gold[2];
        else if(j===2 && step<2)c=glaze[8];
      }
      p.dot(x,e+j,c);
    }
    if(k<=a&&!skirt) {
      p.strip(x,b-4,0,[ink,gold[5],gold[3],gold[1],glaze[4],glaze[6],glaze[3],glaze[1],ink]);
      if(k%6===0)p.strip(x,b,0,[glaze[2],glaze[4],glaze[1]]);
    }
  }
  for(const s of both) {
    if(!skirt) {
      for(let i=0;i<=r-a;i++) {
        const h=hip(i/(r-a)), x=s*(i+a);
        p.strip(x,h-2,0,[ink,gold[5],gold[3],gold[1],glaze[6],glaze[3],glaze[1],ink]);
        if(i%7===0)p.dot(x,h+1,gold[6]);
      }
      flyingTail(p,(a+3)*s,ridge-3,s,imperial);
      jewel(p,s*(a-2),ridge+1,4,5);
    }
    const tip=round(edge(1));
    // Gold follows the long outer turn. Short strokes sculpt the reverse hook.
    for(let i=0;i<=39;i++) {
      const x=r-i,y=round(edge(x/r));
      p.strip(x*s,y+6,0,[ink,gold[5],gold[3],gold[1],red[1],ink]);
    }
    gilt(p,r*s,tip,s,[-12,21,-7,16,-3,9,0,1,2,-11,1,-9,-3,-5,-9,-3],true);
    p.path(r*s,tip,s,[-9,18,-5,12,-2,6,0,-3],glaze[8]);
    if(imperial||skirt) {
      gilt(p,r*s,tip,s,[-5,8,-9,8,-11,5,-10,2,-7,1,-6,3,-7,4],true);
      jewel(p,s*(r-3),tip+6,3,5);
    }
  }
  if(imperial)crestLotus(p,38);
  else if(!skirt)crown(p,0,ridge-2);
}

sprite('MaiNhaPixel',297,432,(p,band)=>{
  for(let i=0;i<3;++i) {
    band(i,144);
    flyingRoof(p,i);
  }
});
sprite('CongTamQuanPixel',481,307,p=>{
  for(const s of both)wing(p,s);
  arch(p,0,149,63,28);
  p.panel(0,92,92,149,stone[4]);
  p.strip(0,144,65,[stone[6],stone[4],stone[2],stone[1],stone[0]]);
  for(const s of both) {
    column(p,s*76,148,15);
    course(p,s*76,103,17,8);
    jewel(p,s*78,125,8,11);
    cloud(p,s*78,139,false);
  }
  sign(p,107);
  roof(p,0,32,116,54,26,true);
  for(const s of both)lantern(p,s*100,83,10);
});

// Bundles of sun-bleached rice straw on a timber ridge, with woven ties.
// Each successive course overlaps the cut ends of the one below it.
sprite('MaiRomPixel',193,107,p=>{
  const straw=palette('372633 503134 70412e 915332 ad6c36 c98a43 dfa950 eaba60 f3cf79 fce294 fff1b8');
  let seed=331;
  function noise(n) {
    seed=(Math.imul(seed,1664525)+1013904223)>>>0;
    return floor(seed*n/4294967296);
  }
  // Reeds run in fans on the front, with two folded facets near the hips.
  for(let k=4;k>=0;k--){
    const top=12+k*16;
    const to=50+9*k;
    for(let y=top;y<=top+23;y++){
      const u=(y-top)/22, r=round(to+8*u);
      for(let i=-r;i<=r;i++){
        const t=i/r, rib=floor(t*73+k*41), tuft=floor((rib+56)/11);
        const j=abs(rib)%11, strand=abs((rib*127+tuft*53+k*11)%7);
        const end=top+20+round(1.5*sin(tuft*5+k))+(strand<2?1:0)-round(abs(j-5)*.6);
        if(y>end)continue;
        const hip=t<-.78?1:t>.78?-2:0;
        let shade=6+hip+round(.9*sin(tuft*7+k));
        if(j===0||j===10)shade-=2;
        if(j===1||j===3||strand===4)shade++;
        if(y===end)shade=1;
        else if(y>end-3)shade-=2;
        else if(y<top+6+strand)shade--;
        else if(y===end-4||y===end-5&&strand>4)shade++;
        if(noise(67)===0)shade++;
        p.dot(i,y,straw[min(10,max(1,shade))]);
      }
    }
  }
  for(const s of both) for(let k=0;k<5;k++){
    const x=43+7*k,y=14+16*k;
    for(let i=0;i<5;i++){
      const a=x+i, b=a+8;
      p.line(s*a,y,s*b,y+17,straw[[2,4,7,5,2][i]]);
    }
    p.line(s*x,y+2,s*(x+6),y+1,straw[2]);
    p.line(s*x,y+1,s*(x+6),y,straw[7]);
  }
  for(let i=-51;i<=51;i++){
    const y=7+round(1.4*(1-(i/51)**2));
    p.strip(i,y,0,[straw[2],straw[8],straw[7+noise(3)],straw[6],straw[5],straw[4],straw[2],straw[1]]);
    if(i%15===0){
      p.strip(i,y-1,1,[straw[2],straw[4],straw[5],straw[4],straw[3],straw[3],straw[3],straw[2],straw[2],straw[1]]);
      p.box(i-1,y,i-1,y+4,straw[8]);
    }
  }
});

// Front elevations for the orthographic map. Each 64-pixel band has
// transparent padding and one silhouette, centred on the existing doorway.
// In this sheet only, nonzero alpha below 255 encodes the night light mask.
const timber = palette('211923 371f22 512727 71352a 975033 bd7540 dd9953 ffca78');
const paper = palette('633628 b35c29 e79840 f8bc59 ffd87d ffe8a4 fff5cd');
const lime = palette('534049 685053 896453 a67e60 cca078 e5bf8d f1d9ad');
const lit = (c,v=142) => c-255+v;
const fire = palette('621c23 9c2922 ce3820 f55b1b ff9029 ffbc43 ffed8c');

function post(p,x,t,b,r,rich=true) {
  const c = rich ? red : timber;
  for(let dx=-r;dx<=r;dx++) {
    const i=dx+r;
    const k=abs(dx)===r?0:i===2?5:dx<0?4:dx===0?3:dx===r-1?1:2;
    p.box(x+dx,t,x+dx,b,c[k]);
    p.box(x+dx,t,x+dx,t+6,c[max(0,k-2)]);
  }
  p.strip(x,t+1,r+3,[ink,c[3],c[1],c[0]]);
  p.strip(x,t+4,r+1,[gold[4],gold[2],gold[0]]);
  p.strip(x,b-7,r,[c[1],gold[3],gold[1],ink]);
  p.strip(x,b-4,r+1,[stone[5],stone[2],stone[1],ink]);
  p.strip(x,b-1,r+2,[stone[3],ink]);
  p.dot(x-r,b-4,stone[6]);
}
function sill(p,x,t,r,c=timber) {
  p.strip(x,t,r,[c[1],c[5],c[2],ink]);
}
function lamp(p,x,y,r=5) {
  p.box(x,y,x,y+4,gold[3]);
  p.strip(x,y+3,r-2,[ink,gold[5],red[1]]);
  for(let j=-r;j<=r;j++){
    const w=r-round(j*j/(r*1.5));
    for(let i=-w;i<=w;i++){
      let k=abs(i)===w?0:(i===0?6:abs(i)===3?2:abs(i)<3?5:4);
      if(abs(j)>r-2) k=max(0,k-2);
      p.dot(x+i,y+6+r+j,lit(fire[k],max(82,255-26*k)));
    }
  }
  const u=y+7+2*r;
  p.strip(x,u,r-2,[ink,gold[4],gold[2]]);
  p.strip(x,u+3,0,[gold[5],red[3],red[4],gold[4],red[3]]);
}
// Lattices are cut out of each illuminated paper panel. The perimeter
// is darker than the centre and the window rail casts a stepped shadow.
function lattice(p,x,t,r,b,style='square') {
  const cool=style==='jade', circle=style==='moon', half=(b-t)*.5;
  const mid=round((b+t)/2);
  p.panel(x,t-1,r+2,b+1,timber[3],timber[0]);
  p.panel(x,t,r+1,b,timber[1],timber[5]);
  for(let i=-r;i<=r;i++) for(let y=t+1;y<b;y++){
    const a=abs(i), dy=abs(y-mid);
    const m=min(r-a,y-t-1,b-1-y);
    const grid=style==='diamond' ? (a+dy)%7===0 || (a-dy)%7===0 :
      (a%6===0 && (dy>3 || a>5)) || (dy%6===3 && a>4);
    const frame= m===0 || ((a===r-3||dy===floor(half)-4) && (dy>half-8||a>r-7));
    const d=abs(a+dy-5);
    let c;
    if(circle && a+dy>r+4) c=m<2?timber[2]:timber[3];
    else if(frame||grid||d===0) c=d===0?gold[1]:timber[1];
    else if(d<2)c=gold[4];
    else {
      const k=min(6,2+floor(min(m+1,8)/2)-(y-t<6?1:0));
      c=lit(cool?jade[k+2]:paper[k],200-k*15);
    }
    p.dot(x+i,y,c);
  }
  p.dot(x,mid,lit(cool?jade[8]:paper[6]));
  sill(p,x,b+1,r+3);
}
function doors(p,x,t,b,r,c=red,grand=false) {
  p.panel(x,t-2,r+2,b,deep,timber[1]);
  for(const s of both){
    for(let i=1;i<=r;i++){
      const k=i===1||i===r?1:i===2||i===r-1?4:i%4===0?2:3;
      p.box(x+s*i,t,x+s*i,b-3,c[k]);
      p.box(x+s*i,t,x+s*i,t+4,c[max(0,k-1)]);
    }
    const h=round((t+b)/2);
    for(const [top,bot] of [[t+3,h-4],[h+5,b-6]]) {
      const a=x+s*round((r+1)/2), w=floor((r-5)/2);
      p.panel(a,top,w,bot,c[2],c[1]);
      p.box(a-w,bot,a+w,bot,c[4]);
      if(grand)for(let j=top+2;j<bot;j+=5)for(let k=-w+2;k<w;k+=4){
        p.dot(a+k,j,gold[4]); p.dot(a+k,j+1,gold[1]);
      }
    }
    for(const y of [t+5,b-8]) {
      p.line(x+s*(r-3),y,x+s*r,y,gold[1]);p.dot(x+s*(r-1),y,gold[5]);
    }
    const knob=x+s*4;
    p.panel(knob,h-2,2,h+2,gold[2],gold[0]);
    p.path(knob,h,1,[-2,2,-1,1,1,1,2,2,2,3,1,4,-1,4,-2,3,-2,2],gold[4]);
    p.dot(knob,h-1,gold[6]);p.dot(knob,h+2,ink);
  }
  p.strip(x,b-2,r,[gold[1],timber[2],ink]);
  p.strip(x,t-3,r,[gold[1],gold[3],timber[0]]);
}
function plaster(p,x,r,t,b,base=red){
  p.panel(x,t,r,b,lime[5]);
  p.box(x-r+1,t+1,x+r-1,t+6,lime[2]);
  p.box(x-r+1,t+7,x+r-1,t+9,lime[4]);
  p.box(x-r+1,b-10,x+r-1,b-1,base[2]);
  p.strip(x,b-12,r,[timber[0],timber[5],timber[1]]);
  p.strip(x,b-3,r,[timber[1],stone[4],stone[2],ink]);
}
function beam(p,r,t,trim=jade){
  p.strip(0,t,r,[deep,trim[1],trim[3],trim[2],deep,gold[3],gold[1]]);
  for(let i=-r+7;i<r-4;i+=10){
    p.box(i-1,t+1,i+1,t+3,trim[4]); p.dot(i,t+2,gold[5]);
  }
}
function balustrade(p,r,b,c=red) {
  p.strip(0,b-7,r,[gold[3],c[3],c[1]]);
  p.strip(0,b-2,r,[c[3],c[1],ink]);
  for(let i=-r+2;i<r;i+=7)p.box(i,b-4,i,b-3,c[3]);
  for(let x=-r+2;x<=r-2;x+=14)p.strip(x,b-9,1,[gold[4],ink,c[4],c[3],c[2],c[2],c[1],c[3],c[2]]);
}
function sacredHall(p) {
  plaster(p,0,181,2,58);
  // Nine bays. The three double doors coincide with the landing.
  for(let i=-4;i<=4;i++){
    const x=i*39;
    if(abs(i)<2)doors(p,x,12,58,15,red,true);
    else{
      lattice(p,x,12,13,42,'diamond');
      p.panel(x,48,13,53,red[1],red[3]);
      for(const s of both)p.box(x+s*5-3,50,x+s*5+3,50,gold[2]);
      p.dot(x,50,gold[5]);p.dot(x,51,gold[3]);
    }
  }
  for(const s of both)for(let i=0;i<5;i++){
    const x=s*(19+i*39);
    post(p,x,3,59,5);
    for(const side of both) {
      p.path(x,8,side,[4,7,7,3,9,3,12,0],gold[2]);
      p.path(x,7,side,[5,6,7,3,9,3,12,0],gold[5]);
    }
  }
  beam(p,182,2);
  for(const s of both)for(const d of [58,175])lamp(p,d*s,7,6);
}
function hallName(p) {
  p.panel(0,2,135,33,red[1]);
  for(let i=-3;i<=3;i++) {
    lattice(p,i*37,5,14,27);
    post(p,i*37+18,2,32,3);
  }
  post(p,-129,2,32,3);
  beam(p,134,2);
  p.panel(0,4,48,30,gold[3],deep);
  p.panel(0,6,46,28,ink,gold[6]);
  p.panel(0,7,45,27,deep,gold[1]);
  for(const s of both)jewel(p,40*s,17,4,6);
  lettering(p,-33,13,'THÁNH ĐIỆN',true);
}
// Preserve open bays in the weapons workshop and training halls. Their
// original interiors, player and floor are visible through the gaps.
// A recessed interior shares the outline of its colonnade. The rear wall,
// furniture and pillars therefore disappear together when the player walks behind.
function chamber(p,r,b,blue) {
  const c=blue?jade:timber;
  p.panel(0,5,r,b,c[1]);
  for(let x=1-r;x<r;x+=4) {
    p.box(x,11,min(x+2,r-1),b-8,c[2]);
    p.box(x,14,x,b-9,c[3]);
  }
  p.strip(0,b-9,r-1,[deep,c[3],c[1],c[2],c[3],c[3],c[4],c[3],ink]);
  for(let i=-r+6;i<r;i+=10)p.line(i,b-6,i+round(i*.06),b-2,c[1]);
}
function rack(p,x,y){
  for(const v of [9,18])p.strip(x,y+v,11,[timber[1],timber[5],timber[3]]);
  for(let i=-1;i<=1;i++){
    const u=x+i*6, v=y+abs(i)*3;
    p.strip(u,v+12,1,[gold[1],gold[2],red[2],red[3],ink,gold[4],red[1]]);
    p.box(u-1,v+3,u+1,v+11,stone[1]);
    p.line(u,v+1,u,v+11,stone[6]);
    p.line(u-1,v+3,u-1,v+11,stone[3]);
    p.strip(u,v+11,2,[gold[4],gold[1]]);
  }
  p.strip(x,y+20,11,[gold[2],timber[1],timber[0]]);
}
function guild(p,workshop=false,bell=false) {
  const b=44;
  if(workshop){
    chamber(p,46,b,true);
    for(const s of both){
      if(bell)lattice(p,s*30,11,9,30,'moon');
      else rack(p,s*30,14);
    }
    if(bell){
      p.strip(0,7,2,[gold[3],ink,gold[2],gold[4],gold[2],gold[1]]);
      for(let j=0;j<21;j++){
        const w=j<4?5+j:j>=17?j-8:8;
        for(let i=-w;i<=w;i++) {
          const band=j===3||j===6||j===15||j===19;
          const k=abs(i)===w?0:i< -4?2:i< -1?4:i<=3?3:i<7?2:1;
          p.dot(i,13+j,gold[min(6,k+(band?2:0))]);
        }
      }
      jewel(p,0,24,4,4);
      p.strip(0,34,11,[ink,gold[2],timber[1]]);
      p.strip(0,37,1,[gold[4],red[3],red[2]]);
    }else{
      p.panel(0,16,10,35,stone[2],ink);
      p.panel(0,20,8,34,red[1],stone[1]);
      for(let i=-6;i<=6;i++){
        const h=round(3+7*(1-abs(i)/7)+2*sin(i*4));
        for(let k=0;k<h;k++)p.dot(i,32-k,lit(fire[6-floor(5*k/h)],94));
      }
      p.strip(0,33,8,[gold[2],timber[1],stone[2],stone[3]]);
    }
  }
  for(let i=-3;i<=3;i++) {
    const x=30*i;
    if(!workshop&&i===0)doors(p,x,10,b,12);
    else if(!workshop||abs(i)>1) {
      plaster(p,x,15,2,b,workshop?jade:red);
      lattice(p,x,9,10,workshop?37:30,workshop?'jade':'square');
    }
  }
  for(let i=-105;i<=105;i+=30)post(p,i,2,b,3);
  beam(p,110,2);
  for(const s of both)lamp(p,s*(workshop?45:105),6,4);
}
function gallery(p,teal){
  const c=teal?jade:red;
  p.panel(0,2,88,34,c[1]);
  for(let i=-2;i<=2;i++)lattice(p,34*i,6,12,25,teal?'jade':'square');
  for(let i=-85;i<=85;i+=34)post(p,i,2,33,3);
  beam(p,88,2);
  balustrade(p,88,34,c);
}
function dojo(p){
  chamber(p,112,42,false);
  doors(p,0,11,36,11,jade,true);
  for(const s of both){
    lattice(p,32*s,11,10,31,'diamond');
    rack(p,64*s,12);
    lattice(p,96*s,12,8,29,'square');
    p.strip(32*s,32,11,[gold[2],timber[1]]);
  }
  for(let i=-112;i<=112;i+=32){
    post(p,i,2,42,3);
    for(const s of both){
      p.path(i,6,s,[4,7,8,3,11,3,13,1],timber[2]);
      p.path(i,5,s,[4,7,8,3,11,3,13,1],gold[3]);
    }
  }
  beam(p,118,2);
  for(const s of both){
    lamp(p,48*s,7);lamp(p,112*s,7);
    p.panel(83*s,7,6,25,red[3],gold[3]);
    p.box(83*s-4,8,83*s+4,23,red[1]);
    jewel(p,83*s,15,4,6);
    for(let i=-5;i<=5;i+=2)p.box(83*s+i,26,83*s+i,28-abs(i)%3,gold[3]);
  }
}
function home(p,rank){
  const c=[timber,red,jade,jade][rank], b=45;
  plaster(p,0,70,2,b,c);
  for (const s of both){
    const x=43*s;
    p.panel(x,7,19,34,timber[3],timber[1]);
    lattice(p,x,9,15,30,['square','diamond','moon','jade'][rank]);
    p.panel(x,35,18,41,c[1],c[4]);
    p.box(x-14,38,x+14,38,c[3]);
    if(rank>0)jewel(p,x,38,3,3);
    post(p,67*s,3,b,3,rank>0);
    post(p,21*s,3,b,3,rank>0);
  }
  doors(p,0,11,b,15,c,rank===2);
  beam(p,71,2,rank===0?timber:jade);
  p.panel(0,5,12,11,c[1],gold[3]);
  for(let i=-6;i<=6;i+=6)jewel(p,i,8,2,2);
  for(const s of both)lamp(p,(rank===3?66:21)*s,6,rank===0?3:4);
}
function porch(p){
  for(const s of both){
    post(p,22*s,2,47,3);
    lamp(p,22*s,3,4);
  }
  beam(p,29,2);
}
function cottage(p,alt) {
  const b=36;
  p.panel(0,2,74,b,timber[0]);
  for(let y=4;y<b-6;y++)for(let i=-70;i<=70;i++){
    const k=(i*179+y*53+i*y*13)%181;
    const light=y<7?1:y<10?2:y<13?3:y<18?4:5;
    p.dot(i,y,lime[max(0,light-(abs(k)<7?1:0)-(abs(i)>66?1:0))]);
  }
  // Keep the offset door centred on each stone spur of SectPaving.mjs.
  const door=-22;
  // Vertical planks, diagonal braces, iron straps and a brass handle.
  p.panel(door,5,16,34,timber[4],timber[1]);
  p.panel(door,7,13,34,timber[2],timber[0]);
  for(let i=0;i<5;i++){
    const x=door-12+i*5;
    p.box(x,9,x+3,33,timber[3+i%2]);p.box(x,11,x,32,timber[5]);
    p.box(x+2,12+i,x+2,13+3*i,timber[3]);
  }
  p.line(door-10,30,door+10,14,timber[1]);
  p.line(door-10,29,door+10,13,timber[5]);
  for(const y of [12,28]){
    p.strip(door,y,12,[timber[5],timber[2],timber[1]]);
    for(const s of both)p.dot(door+10*s,y+1,gold[4]);
  }
  p.panel(door+8,19,2,23,timber[1],timber[0]);p.dot(door+8,20,gold[4]);
  const x=35;
  p.panel(x,9,17,28,timber[3],timber[1]);
  for(let i=-13;i<=13;i++)for(let y=12;y<=24;y++){
    const k=abs(i)%7===0 || y===18;
    p.dot(x+i,y,k?timber[1]:lit(paper[y<15?2:y<19?4:5],131));
  }
  sill(p,x,25,19);
  if(alt)for(const side of both){
    const h=x+side*21;
    p.panel(h,10,4,26,timber[4],timber[1]);
    for(let j=12;j<26;j+=4)p.strip(h,j,3,[timber[2],timber[5]]);
  }
  for(let i=-74;i<74;i+=25){
    p.box(i,32,i+23,b,stone[1]);
    p.box(i+1,32,i+22,b-1,stone[2]);p.box(i+1,32,i+22,32,stone[4]);
  }
  p.strip(0,29,73,[timber[2],timber[3],timber[1]]);
  for(const i of [-70,door-16,door+16,70]){
    p.box(i-2,5,i+2,31,timber[1]);p.box(i-1,7,i+1,30,timber[3]);p.box(i-1,9,i-1,28,timber[5]);
  }
  p.strip(door,32,15,[timber[2],timber[0],stone[4],stone[2],stone[1]]);
  p.strip(0,2,74,[ink,timber[1],timber[3],timber[2],timber[1]]);
  for(let i=-68;i<=68;i+=8)p.strip(i,3,1,[timber[4],timber[2],timber[0]]);
  // Three sheaves hung from the beam, on the side away from the window.
  for(let i=0;i<3;i++) {
    const xx=-(48+i*6), y=10+(i*3)%5;
    p.box(xx,6,xx,y,timber[1]);
    for(let k=-2;k<=2;k++){
      p.line(xx,y,xx+k,y+7,timber[4]);
      p.line(xx,y,xx+k,y+6-abs(k),gold[5-abs(k)]);
    }
    p.box(xx-1,y+2,xx+1,y+2,timber[3]);
  }
}
function teaShop(p){
  p.panel(0,2,53,43,timber[1]);
  for(let x=-45;x<=45;x+=30) {
    p.panel(x/1.5,8,13,21,timber[0],timber[2]);
    for(let i=-9;i<12;i+=6)p.strip(x/1.5+i,14,2,[jade[4],jade[6],jade[3],jade[2],timber[1]]);
  }
  p.panel(0,24,51,42,red[2],timber[1]);
  for(let j=-46;j<=46;j+=6)p.box(j,25,j,40,red[1]);
  sill(p,0,22,52);
  for(const s of both){
    post(p,49*s,3,43,3,false);
    lamp(p,39*s,5,4);
    p.strip(s*20,19,4,[stone[5],jade[4],jade[1]]);
    p.strip(s*20,15,3,[stone[6],jade[5],jade[3],jade[1]]);
  }
  p.panel(0,26,13,40,timber[0],gold[3]);jewel(p,0,33,7,7);
  beam(p,54,2);
}
function stoneLight(p){
  course(p,0,44,16,6);
  course(p,0,40,12,6);
  course(p,0,28,7,13);
  jewel(p,0,34,4,5);
  course(p,0,24,12,6);
  p.panel(0,11,10,24,ink);
  for(let i=-7;i<=7;i++) if(i%5) p.box(i,12,i,23,lit(paper[abs(i)<5?6:3],87));
  for(let j=0;j<7;j++)p.strip(0,4+j,3+2*j,[jade[4-j%2],jade[1],gold[3],ink]);
  p.strip(0,2,2,[gold[6],gold[3],gold[1]]);
}

function terraceRail(p){
  p.strip(0,14,83,[stone[1],stone[5],stone[3],stone[2],ink]);
  for(let x=-80;x<80;x+=20){
    p.panel(x+10,9,9,14,stone[3],stone[1]);
    p.box(x+4,10,x+16,10,stone[4]);
    p.path(x+10,10,1,[-6,2,-3,2,-1,0,1,0,3,2,6,2],stone[5]);
  }
  p.strip(0,6,82,[stone[0],stone[6],stone[4],stone[1]]);
  for(let x=-80;x<=80;x+=20){
    p.panel(x,4,2,15,stone[4],stone[1]);
    p.box(x-1,6,x-1,13,stone[6]);
    p.strip(x,2,2,[gold[3],gold[4],gold[1],stone[1]]);
    p.dot(x,1,gold[6]);
    p.strip(x,14,3,[stone[5],stone[2],stone[1]]);
  }
}

// Continuous ceramic coping for the long defensive walls. The flat sections
// meet at the same height. The corner pavilions alone have upturned tips.
function wallTiles(p) {
  const r=112;
  p.strip(0,7,r,[gold[5],gold[2],glaze[3],glaze[7],glaze[4],glaze[0]]);
  for(let x=-r;x<=r;x++) {
    const t=(x+112)%7;
    for(let k=0;k<16;k++) {
      const l=[1,5,6,4,3,2,2][t]+[-1,-1,0,0,1,1,0,-1,0,1,1,0,0,0,-1,-2][k];
      p.dot(x,13+k,glaze[max(0,l)]);
    }
    const q=abs(t-3);
    p.strip(x,28,0,q===3?[ink,ink,ink,ink]:[glaze[6],glaze[3],q===0?gold[4]:glaze[4],glaze[1]]);
  }
  p.strip(0,32,r,[ink,gold[3],gold[1],red[1],red[2],red[1],ink]);
}
function wallSpine(p) {
  for(let y=2;y<62;y++){
    for(let x=-20;x<=20;x++) {
      const k=abs(x), f=(y+1)%4;
      let t=[2,6,4,3][f]-(x>0?1:0);
      if(k===20||k===16||k===4)t=1;
      if(k===19||k===2)t=6;
      if(k===0)t=8;
      p.dot(x,y,k===18?gold[2]:glaze[t]);
    }
  }
}
function wallPeak(p) {
  p.strip(0,43,28,[ink,red[2],gold[3],gold[1],red[2],red[1],ink]);
  p.strip(0,50,23,[stone[5],stone[3],stone[1]]);
  for(let x=-35;x<=35;x++) {
    const t=abs(x)/35, y0=13+round(17*(1-(1-t)**2)-6*t**8);
    const y1=40-round(10*max(0,(t-.62)/.38)**2.3);
    for(let k=y0;k<=y1;k++){
      const phase=(x*6/(k-9)+100)%1;
      let l=[2,5,7,5,3,2,2][floor(7*phase)];
      if(k>36||k<22)l--;
      if(k===30||k===35)l--;
      p.dot(x,k,glaze[l]);
    }
    p.strip(x,y1,0,[glaze[6],glaze[2],ink,gold[4],gold[1]]);
    p.strip(x,y0,0,[gold[4],gold[2],glaze[2]]);
  }
  for(const s of both) {
    gilt(p,0,13,s,[0,0,6,7,14,12,22,15,29,15,33,14,35,11,36,8],true);
    p.strip(s*20,45,3,[ink,red[3],gold[3],gold[1],ink]);
  }
  p.strip(0,11,6,[gold[4],gold[2],ink,glaze[6],glaze[2]]);
  jewel(p,0,7,4,5);
}
function baluster(p,x,y) {
  p.panel(x,y+5,4,y+23,stone[4],stone[1]);
  p.strip(x,y+3,5,[stone[6],stone[4],stone[2],stone[1]]);
  p.box(x-2,y+7,x-2,y+21,stone[6]);
  p.box(x+2,y+7,x+3,y+21,stone[3]);
  p.strip(x,y+20,5,[stone[5],stone[3],stone[2],stone[1]]);
  p.strip(x,y+1,3,[gold[4],gold[2]]);
  p.strip(x,y,1,[gold[6]]);
}
function terraceWall(p){
  for(let x=-96;x<96;x+=32) {
    p.panel(x+16,13,16,28,stone[3],stone[1]);
    p.panel(x+16,15,12,26,stone[4],stone[2]);
    for(const s of both) {
      p.path(x+16,20,s,[2,1,6,1,8,0,9,-2,8,-3,6,-3,5,-1],stone[2]);
      p.path(x+16,21,s,[2,1,6,1,8,0,9,-2,8,-3,6,-3,5,-1],stone[6]);
    }
    jewel(p,x+16,21,3,4);
  }
  p.strip(0,9,96,[stone[1],stone[6],stone[5],stone[3],stone[1]]);
  p.strip(0,27,96,[stone[5],stone[3],stone[1],stone[0]]);
  for(let x=-96;x<=96;x+=32)baluster(p,x,6);
}
function handrail(p) {
  for(let y=2;y<=61;y++) {
    for(const s of both){
      const c=[stone[5],stone[4],stone[3],stone[4],stone[6],stone[3],stone[2],stone[1],stone[0]];
      for(let x=0;x<c.length;x++)p.dot(s*x,y,c[x]);
    }
  }
  for(const y of [10,30,50]) {
    p.strip(0,y,6,[stone[2],stone[6],stone[4],stone[1]]);
    p.strip(0,y-1,3,[gold[4],gold[2]]);
    p.path(0,y,1,[-3,9,0,6,3,9,0,13,-3,9],stone[2]);
    p.path(0,y,1,[-2,10,0,8,2,10],stone[6]);
  }
}
function stairPost(p) {
  p.panel(0,16,10,41,stone[3],stone[0]);
  p.box(-8,18,7,39,stone[5]);
  p.panel(0,20,6,37,glaze[2],stone[2]);
  p.box(-4,21,-4,36,glaze[4]);
  p.strip(0,36,10,[stone[1],stone[6],stone[4],stone[2]]);
  p.strip(0,40,12,[stone[6],stone[4],stone[3],stone[1]]);
  jewel(p,0,28,5,7);
  p.strip(0,12,11,[stone[5],stone[6],stone[3],stone[2],stone[1],gold[4],gold[1],ink]);
  for(const s of both){
    gilt(p,0,11,s,[1,0,6,-2,8,-5,7,-1,4,1],true);
  }
  jewel(p,0,7,5,6);
  p.dot(-1,6,lit(gem[5],90));
}
function bridgeWall(p){
  for(let x=-45;x<=45;x++) {
    const y=round(40-(x+45)*.4);
    p.strip(x,y+2,0,[stone[0],stone[6],stone[4],stone[2],stone[1],stone[3],stone[4],stone[4],
      stone[4],stone[3],stone[3],stone[2],stone[1],stone[5],stone[2],stone[0]]);
    if((x+45)%18===0)p.strip(x,y+7,1,[stone[5],stone[4],gold[3],gold[1],stone[4]]);
  }
  for(let x=-42;x<=42;x+=21)baluster(p,x,round(37-(x+45)*.4));
}

// Ashlar blocks laid in running bond. Capstones and the granite course
// at the foot are shared by the long walls, gate piers and temple terrace.
const granite=palette('2a3447 404e62 526176 69778b 8290a1 98a4af adb5bc c6ccc9 d9dccd f6edce');
function masonry(p,low=false) {
  const r=112, floorY=low?22:49;
  p.box(-r,3,r,floorY,granite[2]);
  for(let y=4,i=0;y<floorY;y+=7,i++) {
    const n=low?14:16;
    for(let x=-r-(i%2)*(n/2);x<=r;x+=n) {
      const a=max(-r,x), b=min(r,x+n-2);
      const tone=low?7:4+((x+223+i*i*3)%7<4?1:0);
      p.box(a,y,b,y+5,granite[tone]);
      p.box(a,y,b,y,granite[tone+1]);
      p.box(a,y+5,b,y+5,granite[tone-1]);
      if(b-a>6&&((x+122+i*6)%9<3))p.path(a,y,1,[1,3,2,2,5,2],granite[tone-1]);
    }
  }
  p.strip(0,3,r,[granite[0],granite[1],granite[2],granite[3]]);
  if(!low)p.strip(0,7,r,[granite[4],granite[6],granite[3],granite[2]]);
  p.strip(0,floorY-2,r,[granite[2],granite[6],granite[7],granite[4],granite[2],granite[1]]);
  for(let x=-r;x<=r;x+=28) {
    p.box(x,floorY-1,x,floorY+3,granite[2]);
    p.box(x+1,floorY+2,x+1,floorY+3,granite[5]);
  }
}
function pier(p) {
  const c=granite;
  p.panel(0,5,15,57,c[5],c[1]);
  for(const s of both) {
    p.box(s*12-1,6,s*12+1,55,c[s<0?7:4]);
    p.box(s*10,6,s*10,55,c[3]);
  }
  p.panel(0,12,8,50,c[8],c[3]);
  p.panel(0,14,6,48,glaze[2],gold[2]);
  for(const dy of [16,41]) {
    for(const s of both)p.path(0,dy,s,[0,0,3,3,4,3,4,1,2,1],gold[4]);
  }
  p.strip(0,4,17,[ink,gold[2],red[1],red[2],gold[4],gold[1],c[1],c[3]]);
  p.strip(0,51,16,[c[2],c[7],c[5],c[3],c[1]]);
  p.strip(0,56,17,[c[6],c[4],c[2],c[1]]);
  p.box(0,21,0,39,gold[2]);
  jewel(p,0,30,6,8);
}
function gateBeam(p) {
  p.strip(0,4,90,[ink,red[1],red[3],red[2],gold[2],red[1],ink]);
  for(let i=-3;i<=3;i++) {
    p.strip(i*25,6,7,[gold[1],gold[4],red[2],red[1],ink]);
    p.strip(i*25,11,3,[gold[3],gold[1],ink]);
  }
  p.panel(0,4,23,18,gold[3],gold[0]);
  p.panel(0,5,21,17,glaze[1],gold[5]);
  for(const s of both)gilt(p,0,10,s,[5,1,9,-1,14,1,17,0],true);
  jewel(p,0,11,6,6);
}

function gatePier(p) {
  pier(p);
  // A corbel carries the lintel beyond the post, over the wall's end cap.
  p.strip(0,4,24,[ink,gold[3],red[1],red[2],red[3],gold[4],gold[1],ink]);
  p.strip(0,12,24,[granite[7],granite[5],granite[4],granite[2]]);
  p.panel(0,16,23,25,granite[5],granite[1]);
  for(const s of both) {
    p.strip(19*s,17,3,[granite[6],granite[4],granite[3],granite[3],granite[4],granite[5],granite[3]]);
  }
  cloud(p,0,20,false);
  p.strip(0,25,21,[granite[7],granite[5],granite[3],granite[1]]);
  p.strip(0,29,17,[gold[4],gold[1],ink]);
  p.panel(0,32,6,48,glaze[2],gold[2]);
  jewel(p,0,40,5,7);
}

// The entrances to the two outer residences face along the lane. A single
// ridge runs north/south over it, and the lit gable faces the player.
function sideGate(p){
  wallPeak(p);
  for(const s of both){
    lamp(p,s*26,41,3);
    p.path(0,47,s,[19,0,14,4,10,4,8,2],gold[3]);
  }
  p.panel(0,42,12,54,jade[1],gold[2]);
  p.strip(0,43,11,[gold[4],jade[4]]);
  jewel(p,0,48,6,6);
}
sprite('ThanNhaPixel',385,64*31,(p,band)=>{
  // Order matches the elevation enum in TongMonBackdrop.Architecture.
  const painters=[sacredHall,hallName,p=>guild(p),p=>gallery(p,false),
    p=>guild(p,true),p=>gallery(p,true),dojo,p=>home(p,3),
    p=>home(p,0),p=>home(p,1),p=>home(p,2),
    p=>cottage(p,false),p=>cottage(p,true),teaShop,stoneLight,porch,terraceRail,
    wallTiles,wallSpine,wallPeak,terraceWall,handrail,stairPost,bridgeWall,
    p=>masonry(p),p=>masonry(p,true),pier,gateBeam,gatePier,
    p=>guild(p,true,true),sideGate];
  assert.equal(painters.length,31);
  painters.forEach((paint,i)=>{band(i);paint(p);});
});

// 9, 7 and 3 storeys from tong_mon_layout.PAGODAS. A single roof per
// storey, with a steep hip on the last one and only the very ends lifted.
function pagoda(p,n,tread,step,foot,r,roofTiles,trim) {
  const small=n===3, main=n===9, stair=round(tread*1.4/.6);
  const base=foot-3*tread, landing=base-round(1.37*tread);
  const half=round(r+tread*2.75);
  // A raised stone podium. Match the three walkable treads in Blender.
  p.box(-half,landing-15,half,foot-round(1.5*tread),granite[2]);
  for(let i=-half;i<=half;i++){
    const edge=max(0,abs(i)-half+6);
    p.box(i,landing-14+edge,i,base,granite[5+(i<-r?1:0)]);
    p.strip(i,base,0,[granite[8],granite[6],granite[3],granite[1],granite[4]]);
    if(i%16===0)p.box(i,base+4,i,foot-round(1.5*tread),granite[3]);
  }
  p.strip(0,landing,round(r*.94),[granite[1],granite[3],granite[4]]);
  for(let i=0;i<3;i++){
    const y=base+i*tread;
    p.box(-stair,y,stair,y+tread-1,granite[6]);
    p.strip(0,y+floor(tread/2)-1,stair,[granite[9],granite[4],granite[3]]);
    p.box(-stair,y+tread-1,stair,y+tread-1,granite[2]);
  }
  for(const s of both) {
    for(const d of [stair+2,half-3]){
      p.strip(s*d,base-9,2,[gold[5],gold[2],granite[1],granite[8],
        granite[6],granite[6],granite[5],granite[5],granite[3],granite[2]]);
    }
    p.strip(s*round((stair+half)/2),base-5,floor((half-stair)/2),[granite[8],granite[4],granite[2]]);
    if(!small)for(let i=stair+11;i<half-5;i+=10)
      p.strip(s*i,base-4,1,[granite[3],granite[5],granite[4],granite[3],granite[2]]);
    p.box(s*(stair+1)-1,base,s*(stair+1)+1,foot,granite[3]);
    p.line(s*stair,base,s*stair,foot,granite[8]);
  }
  let bottom=landing;
  for(let floorNo=0;floorNo<n;floorNo++) {
    const entry=floorNo===0, last=floorNo===n-1;
    const wall=entry?round(step*.69):round(step*.51);
    const eave=bottom-wall, top=bottom-step-(entry?7:0)-(last?round(step*.48):0);
    const a=round(r*.885**floorNo), wide=a+round(tread*3.45)+3;
    const cap=last ? 1 : round(a*.87);
    // Vermilion pillars frame the gold paper lights. The library has
    // turquoise glass panels between the shutters.
    p.panel(0,eave,a+1,bottom,timber[1]);
    for(const s of both) {
      p.box(s*a-2,eave,s*a+2,bottom,red[2]);
      p.box(s*a-1,eave,s*a-1,bottom,red[4]);
      p.box(s*a,eave,s*a,bottom,red[3]);
      p.strip(s*a,bottom-4,2,[gold[3],gold[1],red[1]]);
    }
    const pane=round(a*(entry?.30:.35));
    if(entry) doors(p,0,eave+5,bottom,pane,red,main);
    else lattice(p,0,eave+4,pane,bottom-5,main && floorNo%2 ? 'diamond' : 'square');
    if(a>=20){
      for(const s of both) {
        const col=round((a+pane+1)/2);
        lattice(p,s*col,eave+4,max(2,floor((a-pane-10)/2)),bottom-5,n===7?'jade':'square');
        p.box(s*(pane+3)-1,eave,s*(pane+3)+1,bottom,red[2]);
        p.box(s*(pane+3)-1,eave,s*(pane+3)-1,bottom,red[4]);
      }
    }
    p.strip(0,bottom-2,a+3,[trim[4],red[2],red[1],ink]);
    p.strip(0,eave-6,a+6,[red[1],red[2],ink,trim[2],red[2],red[1],ink]);
    for(let k=-a;k<=a;k+=8) p.strip(k,eave-4,1,[gold[4],red[1],red[3],ink]);
    const pitch=eave-6-top, curl=round(wide*.17);
    const ridges=max(4,round(wide/(small?4:5)));
    for(let u=-wide;u<=wide;u++) {
      const ratio=abs(u)/wide, side=max(0,(abs(u)-cap)/(wide-cap));
      const bend=round(curl*ratio**6);
      const start=top+round((pitch-curl)*side**.74);
      const end=eave-6-bend;
      // Ribs converge on the hip. The stepped sheen on alternate tiles
      // leaves each row legible even on the small island pavilion.
      for(let y=start;y<=end;y++){
        const v=(y-top)/pitch;
        const w=cap+(wide-cap)*(1-(1-v)**1.6);
        const rib=u*ridges/max(w,1);
        const ribIndex=round(rib);
        let t=[5,4,2,1,2,2,3,6][floor((rib-floor(rib))*8)];
        if(y<start+4&&!last)t-=2;
        if((y-top)%6===3)t--;
        if(v>.46+.06*sin(ribIndex) && v<.65+.06*sin(ribIndex))t+=2;
        if(y>end-3)t--;
        if(ratio>.64)t--;
        else if(ribIndex%4===0)t++;
        p.dot(u,y,roofTiles[max(0,min(9,t))]);
      }
      const di=abs(u)%5;
      p.strip(u,end,0,[ink,di===2?roofTiles[8]:roofTiles[3],di===2?trim[4]:roofTiles[1],
        trim[1],trim[4],ink]);
      if(abs(u)>cap || last){
        p.strip(u,start-1,0,[trim[4],trim[2],roofTiles[1]]);
      }
    }
    for(const s of both){
      const y=eave-6-curl;
      const x=s*wide;
      for(let k=0;k<3;k++)
        p.path(x,y+k,s,[-9,5,-4,3,0,0,1,-5,1,-7],[gold[5],gold[2],roofTiles[3]][k]);
      p.dot(x+s,y-8,gold[6]);
      p.dot(x+s,y-9,gold[4]);
      if((entry||floorNo%2===0)&&!small)lamp(p,x-s*7,y+9,3);
      else p.strip(x-s*4,y+8,1,[gold[2],trim[4],gold[2],ink]);
      p.dot(x-s*4,y+12,trim[5]);
      if(last){
        const stop=round(wide*.62);
        for(let i=0;i<=stop;i++)p.strip(i*s,top+round((pitch-3)*(i/stop)**.72)-2,0,
          [trim[5],trim[2],roofTiles[2]]);
      }
    }
    if(last) {
      // A stack of diminishing bronze rings, finished with a jade drop.
      const rings=main?7:n===7?5:3;
      p.box(-1,top-8-rings*4,1,top,gold[2]);
      p.line(0,top-8-rings*4,0,top,gold[5]);
      p.strip(0,top-4,6,[trim[3],gold[2],gold[5],gold[1],ink]);
      for(let i=0;i<rings;i++)
        p.strip(0,top-7-i*4,round(5-3*i/rings),[trim[5],gold[2],gold[0]]);
      jewel(p,0,top-12-4*rings,main?7:5,main?10:7);
    }
    bottom=top;
  }
}

sprite('BaoThapPixel',193,1024,(p,band)=>{
  pagoda(p,9,7,44,509,53,glaze,gold);
  band(1,512);
  pagoda(p,7,6,36,349,39,palette('181f33 16283d 1c3853 204767 25567c 337591 488fa2 63aeb9 82cada badeec'),gold);
  band(1,864);
  pagoda(p,3,4,28,157,23,jade,palette('25334a 365669 52878b 71ae9b ddc078 fff0bc'));
});
