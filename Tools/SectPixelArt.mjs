// RGBA writer for original pixel art in Thanh Huyền Tông.
import {writeFileSync} from 'node:fs';
import {join} from 'node:path';
import {deflateSync,crc32} from 'node:zlib';
export const art='Assets/Art/ThanhHuyenTong/';
const {floor}=Math;
export const pal=s=>s.split(' ').map(t=>0xff000000|parseInt(t,16));
function uint(x){const b=Buffer.alloc(4);b.writeUInt32BE(x);return b;}
function chunk(name,buf){
  const body=Buffer.concat([Buffer.from(name),buf]);
  return Buffer.concat([uint(buf.length),body,uint(crc32(body))]);
}
export function save(name,w,h,img,folder=art){
  const data=Buffer.alloc((w*4+1)*h);
  for(let i=0;i<img.length;i++){
    const c=img[i],p=i*4+floor(i/w)+1;
    data[p]=c>>16;data[p+1]=c>>8;data[p+2]=c;data[p+3]=c>>>24;
  }
  const file=Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
    chunk('IHDR',Buffer.concat([uint(w),uint(h),Buffer.from([8,6,0,0,0])])),
    chunk('IDAT',deflateSync(data,{level:9})),chunk('IEND',Buffer.alloc(0))]);
  writeFileSync(join(folder,name+'.png'),file);
  console.log(name,w,h,file.length);
}
