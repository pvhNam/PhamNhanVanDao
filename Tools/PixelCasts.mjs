// Each row is one manual. Keys specify preparation, release and follow-through.
// Slots match the 25-row Unity atlases. VK follows the 100 paired techniques.
const plans = `
cup rise heart | heart seal lower
coil rush stride | guard back low
draw sweep low | low sky guard
lower cup rise | heart reach seal
cup bloom lower | cross fan heart
low sweep draw | twist thrust guard
low watch reach | cup high point
cross guard heart | knee root guard
reach pull cup | twist cross root
heart bloom seal | coil push back
high cut draw | back thrust twist
draw point guard | low cut root
twist sweep guard | draw fan stride
high cleave knee | coil thrust stride
low rush sky | seal high cleave
cup fan bloom | pull seal lower
heart high cup | knee rise push
cross bloom heart | lower guard rise
knee bloom reach | pull guard low
cup rise bloom | rise cup seal
high plant low | twist pull root
draw plant guard | root back twist
coil spiral knee | high cleave root
knee wall stride | cross clamp low
root wall high | high clamp twist
low forge guard | draw push stride
heart seal high | point pull heart
twist fling stride | reach hook guard
knee forge high | high point knee
guard twist seal | coil bloom back
knee watch low | lower soothe cup
seal watch point | high hook heart
low point stride | twist clamp reach
cross wall root | guard fan back
seal spiral high | knee reach bloom
guard hide low | hide back guard
twist hide stride | hide rush low
coil rush hide | stride hide heart
hide thrust low | cross spiral hide
low seal hide | hide back knee
cup watch seal | heart point root
seal fan lower | cross push guard
draw seal point | pull fling low
guard hook seal | twist point clamp
cup spiral watch | high plant root
coil root guard | guard rush wall
high root low | knee stamp root
heart wall reach | root beckon guard
knee cross low | root push knee
lower wall bloom | cross rise guard
root high point | mudra mountain root
draw pierce pull | cross twin fan
watch stake knee | twist orbit low
mudra eclipse cleave`.trim().split(/[|\n]/).map(x=>x.trim().split(' '));
export const castCount=plans.length;
if(new Set(plans.map(x=>x.join())).size!==castCount) throw Error('Duplicate cast');

// Torso x/y, stance width, forward foot lift, far hand x/y, blade angle,
// near hand x/y and the head tilt. Positive y is down.
const keys={
 pierce:[9,3,6,0,22,-23,-4,-15,-14,6],
 twin:[2,1,6,-6,17,-31,-46,-17,-25,-11],
 stake:[5,9,7,0,14,-8,56,13,-15,15],
 orbit:[7,4,8,0,20,-18,14,-22,-24,-6],
 eclipse:[-3,-4,4,-7,8,-40,-88,14,-27,-15],
 mudra:[-4,-2,3,1,8,-32,-86,5,-30,-7],
 mountain:[8,8,8,0,22,-15,19,9,-22,13],
 idle:[0,0,0,0,7,-18,-31,-6,-14,0],
 cup:[-2,4,1,0,11,-17,-45,5,-16,8],
 rise:[-3,-2,1,2,17,-34,-65,-15,-29,-9],
 heart:[0,2,0,0,5,-22,-53,2,-21,10],
 seal:[-2,1,2,0,13,-27,-75,6,-24,0],
 lower:[3,6,3,0,14,-12,-5,4,-13,12],
 coil:[-7,6,5,4,4,-21,-115,-13,-24,6],
 rush:[10,4,5,-7,15,-25,-10,-19,-18,-4],
 stride:[6,1,5,-3,11,-18,-32,-11,-14,4],
 guard:[-3,3,4,0,15,-23,-82,8,-20,0],
 back:[-8,2,4,7,17,-18,-38,9,-15,-8],
 low:[6,9,6,0,12,-13,4,-11,-12,12],
 draw:[-6,3,3,2,1,-15,-154,13,-24,6],
 sweep:[8,5,6,0,17,-21,4,-16,-19,-6],
 sky:[3,-2,4,-6,16,-32,-63,-14,-11,-14],
 reach:[6,2,3,0,19,-24,-24,10,-17,3],
 bloom:[-2,-2,4,0,18,-30,-45,-20,-28,-10],
 cross:[-4,5,3,0,11,-23,-70,8,-27,7],
 fan:[6,1,5,-2,17,-30,-24,-16,-14,-6],
 twist:[-6,4,4,4,0,-24,-135,13,-17,3],
 thrust:[10,4,6,0,20,-24,0,-18,-21,-5],
 watch:[-2,-1,2,2,15,-37,-58,-8,-18,-12],
 high:[-5,0,4,4,11,-39,-121,8,-30,-9],
 point:[5,1,4,0,20,-26,-7,3,-22,-5],
 knee:[4,10,5,-2,10,-16,-8,2,-12,13],
 root:[0,7,6,0,12,-17,-29,-12,-15,8],
 pull:[-7,2,2,3,7,-23,-46,-13,-16,-5],
 push:[9,4,6,0,20,-23,0,17,-17,-4],
 cut:[9,6,5,0,15,-17,17,-11,-13,7],
 cleave:[8,7,6,0,14,-16,19,10,-14,10],
 plant:[7,8,5,0,16,-10,8,11,-14,14],
 spiral:[-3,0,2,5,16,-32,-35,-13,-13,-12],
 wall:[3,4,5,0,16,-29,-83,15,-16,1],
 clamp:[6,5,5,0,13,-24,-20,13,-20,9],
 forge:[3,8,5,0,13,-14,-10,6,-17,12],
 fling:[8,2,5,-4,20,-28,-10,-16,-15,-7],
 hook:[-5,1,3,4,15,-28,-60,3,-17,-9],
 soothe:[3,5,2,0,18,-17,-20,10,-14,6],
 hide:[7,10,6,0,4,-15,-161,-13,-17,13],
 stamp:[4,7,7,0,16,-12,0,-14,-10,11],
 beckon:[3,1,3,2,14,-26,-55,-9,-17,-2]
};
function samplePose(frame,stops,list){
 const part=stops.findIndex(x=>x>=frame);
 const j=Math.max(1,part);
 const t=(frame-stops[j-1])/(stops[j]-stops[j-1]);
 return keys[list[j-1]].map((x,k)=>Math.round(x+(keys[list[j]][k]-x)*t*t*(3-2*t)));
}
// Hand positions meet the released pen, the rising tablet or the brush at
// cel five (34% of the stroke). Both feet return to rest by the final cel.
const scrollGestures=[
 ['idle','pull','point','reach','heart','idle'],
 ['idle','cup','seal','sky','beckon','idle'],
 ['idle','high','push','stamp','lower','idle']
];
export function scrollCel(move,frame){
 return {v:samplePose(frame,[0,3,5,8,11,15],scrollGestures[move]),blade:false};
}
export function castCel(i,frame){
 const v=samplePose(frame,[0,4,8,11,15],['idle',...plans[i],'idle']);
 const blade=[4,5,10,11,20,21,22,23,24,25,26,27,28,29,76,100].includes(i);
 return {v,blade:blade||i>=102||frame===0||frame===15};
}
