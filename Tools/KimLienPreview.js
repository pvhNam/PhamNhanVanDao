// Standalone sandbox. Its collection is deliberately independent of Unity saves.
const lotusRider=new Image();
lotusRider.src='data:image/png;base64,__LOTUS_RIDER__';
const lotusWard=new Image();
lotusWard.src='data:image/png;base64,__LOTUS_WARD__';
let higher=false;
function chooseRealm(up){
 higher=up;rivalTier=0;
 $('equalRealm').setAttribute('aria-pressed',!up);
 $('higherRealm').setAttribute('aria-pressed',up);
 setMode(true);
}
$('equalRealm').onclick=()=>chooseRealm(false);
$('higherRealm').onclick=()=>chooseRealm(true);
const collected=new Set(),addButtons=[],lotusSheets=new Map();
const lotusAtlas=new Image(),lotusBlast=new Image(),lotusIntro=new Image(),lotusOffsets=[];
lotusBlast.src='data:image/png;base64,__LOTUS_BLAST__';
lotusIntro.src='data:image/png;base64,__LOTUS_INTRO__';
lotusAtlas.src="data:image/png;base64,__LOTUS_ATLAS__";
const lotusFrames=new DataView(Uint8Array.from(atob("__LOTUS_FRAMES__"),c=>c.charCodeAt(0)).buffer);
const word=i=>lotusFrames.getUint16(i,true),value=i=>lotusFrames.getInt16(i,true)/1024;
let scatterStart=4;
for(let n=0;n<word(2);n++){lotusOffsets.push(scatterStart);scatterStart+=2+word(scatterStart)*13}
const scatterCount=word(scatterStart);
scatterStart+=2;
let lotusOn=false,petals=[],strengthOfLotus=0;
const groundLife=5,groundStep=.5,lotusDelay=2.4,lotusGrid=14;
const lotusArt={
 name:'Cửu Hỏa Kim Liên',realm:'Bảo mệnh · Cửu hỏa',fire:14,fx:'FFD075',gesture:12,
 contacts:[1.12,1.78,2.12,2.52,2.92].map(t=>lotusDelay+t),span:lotusDelay+3.32,
 waves:[1.65,4.6,3.65,3.65,3.65].map(r=>({areas:[{a:1,type:1,x:0,y:0,r}]}))
};
function lotusPower(i){
 const p=strengthOfLotus,burn=Math.floor(p/4);
 return [p,5*p,2*(p-burn),burn,burn][i]||0;
}
function refreshCollection(){
 const current=Array.from(collected).sort((a,b)=>tier(b)-tier(a)||a-b);
 petals=current.slice(0,9).sort((a,b)=>a-b);
 strengthOfLotus=petals.reduce((v,i)=>v+[10,16,26][tier(i)],0);
 $('progress').textContent=collected.size+' / 15 đã thu thập';
 $('collectionNote').textContent=petals.length<9?'Bấm + để thử thu thập đủ 9 loại.':'Tự chọn chín ngọn lửa mạnh nhất.';
 $('lotus').hidden=petals.length!==9;
 $('artCount').textContent='15 dị hỏa　·　'+(petals.length===9?56:55)+' chiêu';
 $('lotus').setAttribute('aria-pressed',lotusOn);
 $('reset').disabled=collected.size===0;
 for(const [k,b] of addButtons.entries()){
  const got=collected.has(k);
  b.disabled=got;b.textContent=got?'✓':'+';
  b.title=(got?'Đã thu thập ':'Thu thập ')+all[k][0].manual;
  b.setAttribute('aria-label',b.title);
 }
}
function addFire(i){
 if(collected.has(i)||!all[i])return;
 collected.add(i);refreshCollection();
 if(lotusOn)showLotus();
}
$('reset').onclick=()=>{collected.clear();select(fire);refreshCollection()};
$('lotus').onclick=showLotus;
function showLotus(){
 if(collected.size<9 || petals.length!==9)return;
 lotusOn=true;
 loadLoop(14);
 for(const id of petals)loadSpirit(id);
 buttons.forEach(b=>b.setAttribute('aria-pressed',false));
 $('lotus').setAttribute('aria-pressed',true);
 $('rule').textContent='Đồng cảnh hóa giải công pháp trong lúc tung chiêu. Đánh trúng đối thủ cao hơn từ một đại cảnh giới sẽ mất nửa máu hiện tại một lần.';
 $('element').textContent='Hợp kỹ   ◆   Chín cánh hỏa liên';
 $('name').textContent=lotusArt.name;
 $('stats').textContent='Tối đa　·　'+(strengthOfLotus*8+lotusPower(3)*10)+' sát thương';
 $('info').textContent='Tốn toàn bộ linh lực. Tu luyện hoặc dùng đan để hồi đầy. Lửa cháy thêm 5 giây, gây '+lotusPower(3)+' sát thương mỗi 0,5 giây.';
 document.documentElement.style.setProperty('--tone','#ffd075');
 $('moves').replaceChildren();
 $('moves').className='petals';
 for(const f of petals){
   const tag=document.createElement('span');tag.style.setProperty('--c',tint(f));
   tag.textContent=all[f][0].manual;tag.title=all[f][0].realm;$('moves').append(tag);
 }
 setMode(true);
}
function drawLotusTile(tile,channel,w,h){
 if(tile>=32){
   if(lotusBlast.naturalWidth)ctx.drawImage(lotusBlast,((tile-32)%8)*256,Math.floor((tile-32)/8)*256,256,256,-w/2,-h/2,w,h);
   return;
 }
 const x=tile%4*256,y=Math.floor(tile/4)*256,s=tile===25?512:256;
 if(channel===9){
   ctx.drawImage(lotusAtlas,x,y,s,s,-w/2,-h/2,w,h);return;
 }
 const colour=channel===10?'#ffbf41':tint(petals[channel]);
 const key=tile+':'+colour;
 if(!lotusSheets.has(key)){
   const c=screen(s,s);
   c.drawImage(lotusAtlas,x,y,s,s,0,0,s,s);
   c.globalCompositeOperation='multiply';c.fillStyle=colour;c.fillRect(0,0,s,s);
   c.globalCompositeOperation='destination-in';c.drawImage(lotusAtlas,x,y,s,s,0,0,s,s);
   lotusSheets.set(key,c.canvas);
 }
 ctx.drawImage(lotusSheets.get(key),-w/2,-h/2,w,h);
}
// Same screen-space clock and pivot as LotusRider in Unity. The throne
// remains underneath the caster when the smaller flower leaves their hands.
function seatRise(t){
 return ease((t-.18)/.9)*(1-ease((t-lotusDelay-2.46)/.68))*(3.32+.075*Math.sin((t-lotusDelay-release)*5.2));
}
function riderPose(t){
 if(!lotusRider.naturalWidth)return;
 const {x0,y0,unit}=view;
 const i=Math.round(clip(t/lotusArt.span)*(lotusGrid*lotusGrid-1)),w=unit*1.82*128/107;
 ctx.save();ctx.imageSmoothingEnabled=false;
 ctx.drawImage(lotusRider,i%lotusGrid*128,Math.floor(i/lotusGrid)*128,128,128,x0-w/2,y0-unit*seatRise(t)-124*w/128,w,w);
 ctx.restore();
}
function lotus(t,still=false,seat=false){
 if(petals.length!==9||!lotusAtlas.naturalWidth||t>=lotusArt.span)return;
 const frame=Math.round(t*word(0)),ptr=lotusOffsets[frame];
 const {unit,x0,y0}=view;
 const attack=t-lotusDelay,hand=palm()*ease((attack-.253)/.236);
 const origin=still?500:x0+unit*(hand+(distance-hand)*travel(clip((attack-release)/.48)));
 const seatY=y0-unit*seatRise(t);
 ctx.save();
 ctx.imageSmoothingEnabled=true;
 for(let k=0,i=ptr+2;k<word(ptr);k++,i+=13){
   const tile=lotusFrames.getUint8(i),slot=lotusFrames.getUint8(i+1);
   const attached=!!(slot&192);
   if(!!(slot&128)!==seat || (still&&attached))continue;
   const w=unit*value(i+7),h=unit*value(i+9);
   ctx.save();ctx.globalAlpha=lotusFrames.getUint8(i+2)/255;
   ctx.translate((attached?x0:origin)+unit*value(i+3),(attached?seatY:y0)-unit*value(i+5));ctx.rotate(-value(i+11)*100*Pi/180);
   if(slot&32)flame(petals[slot&15],tile/60,0,0,w);
   else drawLotusTile(tile,slot&15,w,h);
   ctx.restore();
 }
 ctx.restore();
}
function wardPreview(t){
 if(!lotusWard.naturalWidth||t>=lotusArt.span)return;
 const {x0,y0,unit}=view,idx=Math.min(63,Math.round(63*t/lotusArt.span)),w=unit*4.05;
 ctx.save();ctx.imageSmoothingEnabled=true;
 ctx.drawImage(lotusWard,(idx%8)*256,Math.floor(idx/8)*256,256,256,x0-w*.5,y0-unit*(seatRise(t)+.67)-w*.5,w,w);
 ctx.restore();
}
// This encounter demonstrates the two realm rules without spending save data.
function lotusFeedback(t){
 const {x0,y0,unit}=view,dt=t-lotusDelay-(higher?1.12:.94);
 const x=x0,y=y0-unit*(.92+seatRise(t)),life=dt>=0&&rivalTier===0?1-ease((dt-.18)/.51):0;
 ctx.save();
 if(!higher && rivalTier===0 && dt<0 && dt>-.38){
   const px=x0+unit*(.49+(distance-.49)*(-dt/.38));
   const py=y+unit*seatRise(t)*(-dt/.38);
   tile(ctx,brushes.canvas,23,px,py,unit*.9,unit*.28,0,.87);
   light(ctx,px,py,unit*.52,'#8ddaff',.89);
 }
 if(life>0){
   const tint=higher?'#fd3951':'#ffe087';
   const r=unit*(higher?1.73-1.12*ease(dt/.34):1.05+1.28*ease(dt/.48));
   light(ctx,x,y,unit*1.84,tint,life*.58);
   ellipse(x,y,r,.98*r,tint,2.7,life);
   for(let i=0;i<17;i++){
     const a=i*2.4,k=r*(.85+.22*Math.sin(i*14));
     light(ctx,x+Math.cos(a)*k,y+Math.sin(a)*k,unit*.15,tint,life);
   }
   ctx.textAlign='center';ctx.font='bold 24px "Segoe UI",sans-serif';
   ctx.lineWidth=5;ctx.strokeStyle='#160e1f';ctx.fillStyle=higher?'#ff9696':'#ffebaf';ctx.globalAlpha=life;
   const msg=higher?'Phản phệ  −50%':'Hóa giải';
   ctx.strokeText(msg,x,y-1.31*unit-28*dt);ctx.fillText(msg,x,y-1.31*unit-28*dt);
 }
 ctx.restore();
 ctx.save();
 // Leave the full height of the stage free for the halo and rising flower.
 ctx.translate(0,497);
 const hp=rivalTier===0&&higher&&dt>=0?50:100;
 ctx.fillStyle='#080e18dd';ctx.fillRect(27,32,220,85);
 ctx.font='bold 18px "Segoe UI",sans-serif';
 for(const [i,title,pct,col] of [[0,'Khí huyết',hp,'#f17371'],[1,'Linh lực',0,'#5fcdff']]){
   const y=57+i*37;
   ctx.fillStyle='#fff1d8';ctx.textAlign='left';ctx.fillText(title,39,y);
   ctx.textAlign='right';ctx.fillText(pct+'%',233,y);
   ctx.fillStyle='#374152';ctx.fillRect(39,y+8,194,5);ctx.fillStyle=col;ctx.fillRect(39,y+8,1.94*pct,5);
 }
 ctx.restore();
}
function lotusGround(seconds,cast=1){
 const rise=seconds+(lotusArt.span-lotusArt.contacts[2])/.8;
 if(rise<0||seconds>=groundLife||petals.length!==9)return;
 const {x0,y0,unit}=view,x=x0+distance*unit;
 const fade=ease(rise/.38)*ease((groundLife-seconds)/.38);
 const phase=(seconds/groundStep+4)%1,pulse=(1-phase)**3;
 const mask=petals.reduce((m,i)=>m|(1<<i),0);
 const pattern=((mask^(mask>>7))+cast*37)%scatterCount;
 function stamp(id,slot,cx,cy,w,h,opacity){
   ctx.save();ctx.translate(cx,cy);ctx.globalAlpha=clip(fade*opacity);
   drawLotusTile(id,slot,w*unit,h*unit);ctx.restore();
 }
 for(const [n,fireId] of petals.entries()){
   const point=scatterStart+4*(9*pattern+n),dx=value(point),dy=value(point+2);
   const t=clip(rise/(.26+.063*Math.hypot(dx,dy)+.022*(n%3)));
   const path=t*(1.25-.25*t),height=(1-t)*(.98+t*(2.8+.5*(n%4)));
   const px=x+dx*path*unit,py=y0-dy*path*unit*.5;
   const flicker=Math.sin(seconds*5+n*2.4),size=(1.77+.07*tier(fireId)+.09*flicker+.25*pulse)*unit*(.54+.46*t);
   const landed=ease((t-.8)/.2);
   stamp(28,9,px,py,1.74,.74,.68*landed);
   stamp(31,n,px,py,1.59,.62,landed*(.59+.32*pulse));
   light(ctx,px,py-(.16+height)*unit,unit*.83,tint(fireId),fade*(.46+.23*pulse));
   ctx.save();ctx.globalAlpha=fade;
   flame(fireId,rise+13*n/60,px,py-size*.30-height*unit,size);
   ctx.restore();
   const spark=(seconds*1.15+n*.61+2)%1;
   stamp(6,n,px+unit*flicker*.17,py-(.74+spark*.89+height)*unit,.17,.26,Math.sin(Pi*spark));
 }
}
function cancelBoth(t,f,rival){
 if(t>=.6||t<0)return;
 const u=t/.6,fade=1-ease((u-.16)/.84),{x0,y0,unit}=view;
 const cx=x0+meet.x*unit,cy=y0-1.11*unit;
 for(const [side,id] of [f,rival].entries()){
   const sign=side?1:-1,d=(side?4.56:5.8)*Math.sqrt(u+.02)*unit;
   sprite(surges[id],72+Math.floor(u*56),meet.x+sign*.24*Math.sin(Pi*u),1.11,2.25+2.05*Math.sqrt(u),sign*1.01,.96*fade);
   tile(ctx,ripples[id],Math.floor(u*16),cx,cy,d,d,0,fade);
 }
 for(let i=0;i<22;i++){
   const a=i*tau/22,r=(1-(1-u)**3)*(.8+1.41*(i*.619%1))*unit;
   const x=cx+r*Math.cos(a),y=cy-r*Math.sin(a)+unit*u*u*.61;
   if(y<y0)light(ctx,x,y,.21*unit,tint(i%2?f:rival),fade);
 }
 light(ctx,cx,cy,1.87*unit,'#fff8df',Math.exp(-t*14));
}
