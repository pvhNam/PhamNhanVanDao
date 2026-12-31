// Run after PixelDiHoa.mjs and DiHoaMoves.mjs. No network or external viewer assets.
import {readFileSync,mkdirSync,writeFileSync} from 'node:fs';
const root='Assets/SkillTrial/Resources/SkillTrial/',out='../outputs/Thanh-Huyen-Tong/Di-Hoa/';
const page=readFileSync('Tools/DiHoaPreview.html','utf8')
 .replace('__LOTUS_SCRIPT__',()=>readFileSync('Tools/KimLienPreview.js','utf8'))
 .replace('__LOTUS_ATLAS__',readFileSync(root+'PixelFX/DiHoaLotus.png').toString('base64'))
 .replace('__LOTUS_RIDER__',readFileSync(root+'PixelFX/DiHoaLotusRider.png').toString('base64'))
 .replace('__LOTUS_WARD__',readFileSync(root+'PixelFX/DiHoaLotusWard.png').toString('base64'))
 .replace('__LOTUS_BLAST__',readFileSync(root+'PixelFX/DiHoaLotusBlast.png').toString('base64'))
 .replace('__LOTUS_INTRO__',readFileSync(root+'PixelFX/DiHoaLotusIntro.png').toString('base64'))
 .replace('__LOTUS_FRAMES__',readFileSync(root+'PixelFX/DiHoaLotusFrames.bytes').toString('base64'))
 .replace('__FIRE_LOOPS__',JSON.stringify(Array.from({length:15},(_,i)=>readFileSync(root+'PixelFX/DiHoaLoop'+i+'.png').toString('base64'))))
 .replace('__CAST_SHEETS__',JSON.stringify(Array.from({length:15},(_,i)=>readFileSync(root+'PixelFX/DiHoaCast'+i+'.png').toString('base64'))))
 .replace('__SURGES__',JSON.stringify(Array.from({length:15},(_,i)=>readFileSync(root+'PixelFX/DiHoaSurge'+i+'.png').toString('base64'))))
 .replace('__DATA__',readFileSync(root+'DiHoa.json','utf8').trim()+'.skills')
 .replace('__CASTER__',readFileSync(root+'PixelFX/Casting1.png').toString('base64'))
 .replace('__INVOCATIONS__',JSON.stringify(Array.from({length:10},(_,k)=>{
   const name=root+'PixelFX/DiHoa'+(k<5?'Heaven':'Sacred')+(k%5||'');
   return ['.png','Intro.png'].map(suffix=>readFileSync(name+suffix).toString('base64'));
 })))
 .replace('__DEFENDER__',readFileSync(root+'PixelFX/Ember.png').toString('base64'))
 .replace('__ATLAS__',readFileSync(root+'PixelFX/DiHoa.png').toString('base64'));
mkdirSync(out,{recursive:true});
writeFileSync(out+'Di-Hoa.html',page);
