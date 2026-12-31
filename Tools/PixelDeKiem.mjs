// Huyền Văn phong. The dragon, sword and glyphs use the vacant
// 2048-square under the first batch of strokes in ThanhQuangFrames.
import {readFileSync} from 'node:fs';
import {inflateSync} from 'node:zlib';
import {brush,lighting} from './PixelKiem.mjs';
import {paintDragon} from './PixelKimLong.mjs';
const {floor,abs}=Math;
const ink=0x230c1b, dark=0x510f13, red=0xb81e09, flame=0xff4a0c,
      amber=0xff9817, gold=0xffd059, cream=0xfff6bd, white=0xfffdf2;
function sword(b){
  const {air,face,line,star}=b;
  air(0,27,38,97,red,.77);
  for(const s of [-1,1]){
    const q=p=>p.map(([x,y])=>[x*s,y]);
    const w=13;
    face(q([[0,-60],[w,-55],[w,76],[0,119]]),flame);
    face(q([[0,-55],[w*.61,-42],[w*.56,72],[0,119]]),s<0?cream:amber);
    line(q([[w,-53],[w,77],[0,119]]),cream,1.85);
    line(q([[0,-54],[0,112]]),white,2);
    line(q([[0,-114],[4,-102],[4,-57],[0,-53]]),ink,4);
    for(let j=0;j<8;j++)line(q([[0,-102+j*5],[4,-105+j*5]]),gold,1.6);
    const wing=q([[0,-66],[17,-56],[34,-71],[29,-56],[12,-50],[0,-34]]);
    face(wing,dark);line(wing,gold,2);line(q([[1,-45],[28,-52],[34,-71]]),cream,1.5);
    for(let j=0;j<4;j++)line(q([[0,-33+j*12],[5,-27+j*12],[0,-20+j*12]]),amber,1.3);
  }
  for(const y of [-110,-52]){
    const w=y===-52?9:5;
    const gem=[[0,y-1.6*w],[w,y],[0,y+1.6*w],[-w,y],[0,y-1.6*w]];
    face(gem,red);line(gem,gold,2);star(0,y,w*.63,flame);
  }
}

// The painted head keys and the blade silhouette are RGBA sources.
// The cast controls the jet, vortex and sword movement in world space.
// Unpack the RGBA8 sources without adding dependencies to the PixelFX build.
function source(name,width,height){
  const bytes=readFileSync(new URL('./DeKiem/'+name+'.png',import.meta.url));
  if(bytes.toString('hex',0,8)!=='89504e470d0a1a0a'||bytes.readUInt32BE(16)!==width||
     bytes.readUInt32BE(20)!==height||bytes.toString('hex',24,29)!=='0806000000')
    throw Error('Unexpected dimensions or format for '+name+' (non-interlaced RGBA8 required)');
  const blocks=[];
  for(let i=8;i<bytes.length;){
    const n=bytes.readUInt32BE(i);
    if(bytes.toString('ascii',i+4,i+8)==='IDAT')blocks.push(bytes.subarray(i+8,i+8+n));
    i+=n+12;
  }
  const stride=width*4+1;
  const data=inflateSync(Buffer.concat(blocks),{maxOutputLength:stride*height});
  if(data.length!==stride*height)throw Error('Incomplete image '+name);
  for(let y=0;y<height;y++){
    const row=y*stride,filter=data[row];
    if(filter>4)throw Error('Invalid scanline in '+name);
    for(let j=row+1;j<row+stride;j++){
      const a=j>row+4?data[j-4]:0,b=y?data[j-stride]:0,c=y&&j>row+4?data[j-stride-4]:0;
      if(filter===1)data[j]+=a;
      if(filter===2)data[j]+=b;
      if(filter===3)data[j]+=(a+b)>>1;
      if(filter===4){
        const pa=abs(b-c),pb=abs(a-c),pc=abs(a+b-2*c);
        data[j]+=pa<=pb&&pa<=pc?a:pb<=pc?b:c;
      }
    }
  }
  return (x,y,yStep=1)=>(px,size)=>{
    for(let i=0;i<size;i++){
      const row=y+i*yStep;
      if(row<0||row>=height)continue;
      const start=1+row*stride+x*4;
      px.set(data.subarray(start,start+size*4),i*size*4);
    }
  };
}

// Two periods of the same noise in each direction, so the mesh can roll
// the fire through the whole column without sampling a neighbouring sprite.
function furnace(px,size){
  const lerp=(a,b,x)=>a+(b-a)*x, smooth=x=>x*x*(3-2*x);
  function sample(u,v,n){
    const x=u*n,y=v*n,i=floor(x),j=floor(y),f=smooth(x-i),g=smooth(y-j);
    function hash(a,b){
      let k=Math.imul((a&(n-1))+257*(b&(n-1))+n,0x7feb352d);
      k=Math.imul(k^(k>>>15),0x846ca68b);
      return ((k^(k>>>16))>>>0)/4294967296;
    }
    return lerp(lerp(hash(i,j),hash(i+1,j),f),lerp(hash(i,j+1),hash(i+1,j+1),f),g);
  }
  const period=(size-8)/2;
  for(let y=0;y<size;y++)for(let x=0;x<size;x++){
    const u=(x-4)/period,v=(y-4)/period;
    const a=u+.19*sample(u,v,4),b=v+.18*sample(u+.4,v,4);
    const t=Math.max(0,Math.min(1,(sample(a,b,4)*.45+sample(a,b,8)*.28+
      sample(a,b,16)*.16+sample(a,b,32)*.08+sample(a,b,64)*.03-.19)*1.59));
    const k=(y*size+x)*4;
    px[k]=255;px[k+1]=53+202*t*t;px[k+2]=17+190*t**4;px[k+3]=255*smooth(t);
  }
}
// Three hand-shaped cloud banks. Backlit scallops, shadowed cores and
// curled wind streaks read separately even on a 2D night map.
function thunderhead(b,kind){
  const {line,face}=b;
  const {sin,cos,PI}=Math;
  const banks=[
    [[-82,13,31],[-53,-8,48],[-7,-31,65],[34,-20,51],[65,6,38],[95,15,23],[35,24,35],[-18,15,42],[-60,37,26]],
    [[-89,19,23],[-43,-13,57],[23,-8,61],[77,22,36],[6,32,42],[-47,31,30]],
    [[-83,6,32],[-51,-24,49],[-10,-10,65],[64,-17,44],[87,18,26],[35,24,47],[-36,35,32]]
  ][kind];
  const shades=[0xfca249,0xa24837,0x63374a,0x3a263d,0x201e36,0x16182e];
  for(const [x,y,r] of banks){
    const pts=(x,y,rx,ry)=>Array.from({length:42},(_,i)=>{
      const a=2*PI*i/41;
      return [x+rx*cos(a),y+ry*sin(a)];
    });
    const shape=pts(x,y,r,r*.86);
    line(shape,0x180f22,6);
    for(let j=0;j<6;j++)face(pts(x,y-r*j*.055,r*(1-.041*j),r*(.86-.035*j)),shades[j]);
    const scroll=Array.from({length:38},(_,i)=>{
      const u=i/37,a=u*PI*2.32-.48,q=1-u*.89;
      return [x+r*q*cos(a)*.88,y+r*q*sin(a)*.67];
    });
    line(scroll,0x553247,4.1);
    line(scroll.slice(0,24),0xaa5948,2);
    line(scroll.slice(3,12),0xffc775,1.55);
  }
  for(let i=0;i<3;i++){
    const y=40+i*15,x=-117+12*i;
    const trail=[[x,y],[x+47,y-8],[x+98,y-4],[x+149,y+7],[x+195,y],[x+153,y+15],[x+76,y+3],[x,y]];
    if(kind===1 || i===1){face(trail,0x3f2940);line(trail.slice(4),0xdb7946,1.7);}
  }
}

export function paintImperial(cell){
  paintDragon(cell,source('Kim-Long-Nghieng',1254,1254),source('Kim-Long-Chinh-Dien',1254,1254));
  cell(1536,2048,512,512,null,furnace);
  // Keep the blade's edge at full horizontal resolution. The renderer
  // restores the narrow aspect ratio and measures the tip in atlas space.
  // Long Ấn: pommel, ruby and tip fall on rows 3, 118 and 436.
  cell(3328,3584,443,443,null,source('De-Kiem-Long-An',724,2172)(140,-12,5));
  // 天地玄黃 · 金龍出海 · 萬劍歸宗 · 帝劍破雲. The dark brush outline
  // separates the illuminated script from scales, flame and light ground.
  const strokes=source('Long-Van',2048,128);
  for(let j=0;j<16;j++)cell(128*j,3584,128,128,null,strokes(j*128,0));
  for(let i=0;i<3;i++)cell(2560+i*256,3840,256,256,null,(px,n)=>thunderhead(brush(px,n),i));
  cell(3840,3584,256,256,null,px=>{
    sword(brush(px,256));
    lighting(px,256,flame,.88);
  });
}
