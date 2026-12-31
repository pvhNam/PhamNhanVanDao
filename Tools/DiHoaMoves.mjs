// node Tools/DiHoaMoves.mjs. Positions are measured in metres along/across
// the locked heading. [0,0,0] = caster, [1,0,0] = target. Time is in clip seconds.
import {writeFileSync} from 'node:fs';
const {cos,sin,PI}=Math,T=PI*2;
const skills=[],elements=['Kim','Mộc','Thủy','Hỏa','Thổ'];
const S=[0,0,0],G=[1,0,0];
const pt=([a,x,y],r,angle)=>[a,x+r*cos(angle),y+r*sin(angle)];
const each=(n,cb)=>Array.from({length:n},(_,i)=>cb(i,T*i/n));
let fire=-1,manual,fx,num=0,areas;
function flame(name,hex){fire++;manual=name;fx=hex;num=0}
function ray([a,x,y],[b,u,v],r=.44,brush=0){areas.push({a,x,y,b,u,v,r,brush,type:0})}
function circle([a,x,y],r,brush=7,hole=0){areas.push({a,x,y,r,brush,hole,type:hole?2:1})}
function fan(angle,r=6.4,point=S){const [a,x,y]=point;areas.push({a,x,y,r,angle,type:3,brush:10})}
function spokes(p,n,rotation,brush,length=5.9,r=.35){each(n,(_,angle)=>ray(p,pt(p,length,rotation+angle),r,brush))}
function lanes(n,brush,w,shift=0,skip=-1){
 each(n,k=>{let y=(k-(n-1)/2)*w+shift;if(k!==skip)ray([0,-.5,y],[1,1.8,y],w*.34,brush)});
}
function through(a,brush,w=.47){ray(pt(G,-4,a),pt(G,4,a),w,brush)}
function burst(n,brush,len,r,offset=0){each(n,(k,a)=>circle(pt(G,len,a+offset),r,brush))}
function move(name,description,count,step,draw){
 const contacts=[],waves=[];
 for(let i=0;i<count;i++){
  areas=[];draw(i,i/(count-1||1));
  if(!areas.length)throw Error(name);
  contacts.push(1.12+i*step);waves.push({areas});
 }
 const rank=Math.floor(fire/5),part=++num,scale=[1,1.6,2.6][rank];
 // Pick an unarmed animation from Casting1 based on the first offensive shape.
 const type=waves[0].areas[0].type;
 const pose=[[31,34,41,47,32],[33,36,38,42,40],[44,39,48,49,37],[30,35,46,31,34]][type][fire%5];
 const gesture=part===4?44:pose;
 const id='DH'+String(fire+1).padStart(2,'0')+'-'+part;
 skills.push({id,name,school:'Dị hỏa',manual,fx,kind:elements[fire%5],group:'flame',target:'Khu vực',mode:'DiHoa',
  realm:['Địa giai','Thiên giai','Thánh giai'][rank],scale,gesture,
  qi:7+part*2+rank,cd:3+part,range:6,radius:5,span:contacts.at(-1)+.9,
  power:Math.round((98+part*26)*scale/Math.pow(count,.7)),description,fire,contacts,waves});
}
// I. Địa giai
flame('Ngân Mang Hỏa','95ceff');
move('Ngân Châm Xuyên Vân','Ba mũi ngân châm xuyên thẳng về điểm khóa.',3,.31,i=>ray([0,0,(i-1)*.53],[1,1,(1-i)*.18],.33,14));
move('Bát Phương Ngân Mang','Hai lượt châm bạc tỏa tám hướng, lượt sau lấp khoảng trống giữa các tia.',2,.59,i=>spokes(S,8,i*PI/8,0,6.5));
move('Địa Dũng Ngân Tiêm','Sáu mũi bạc trồi lên dưới chân rồi khép vào tâm.',3,.35,(i,t)=>burst(6,4,1.5-1.12*t,.76,i*.29));
flame('Thanh Đằng Diễm','60ff72');
move('Song Đằng Giao Địa','Hai dây leo cắt nhau ngay điểm khóa.',2,.34,i=>through(i*PI/2,3,.51));
move('Căn Mạch Bôn Đằng','Ba rễ chính vươn về trước, sau đó phân nhánh.',2,.48,i=>{
 for(let j of [-1,0,1]){
  if(!i)ray(S,[1,0,j*1.58],.44,3);
  else for(let s of [-1,1])ray([.65,0,j],[1,1.1,j*1.9+s*.76],.45,3);
 }
});
move('Thanh Đằng Tỏa Lung','Vòng gai thu hẹp dần, dây trúc khóa kín bên trong.',4,.37,(i,t)=>i<3?circle(G,2.7-t*2.7,13,1.95-t*2.7):circle(G,1.28,5));
flame('Trầm Lân Hỏa','37aaff');
move('Quỷ Đăng Vi Thành','Tám quỷ đăng bao vây, lần lượt phát nổ rồi bùng ở tâm.',3,.4,i=>i===2?circle(G,1.7,9):burst(4,11,1.7,.94,i*PI/4));
move('Thủy Lân Thổ Tức','Hơi lạnh phả thành quạt theo ba nhịp.',3,.29,i=>fan((i-1)*.36));
move('Tam Lân Du Hồn','Ba hồn lửa xoáy từ tâm ra ba hướng.',10,.145,(i,t)=>burst(3,7,.25+3.8*t,.8,t*4.6));
flame('Xích Sa Diễm','ff8a34');
move('Xích Sa Toàn Luân','Cát lửa quét bốn góc vuông liên tiếp.',4,.4,i=>fan(i*PI/2));
move('Sa Bích Hoành Tảo','Năm luồng cát nóng, kế đến bốn luồng xen kẽ.',2,.68,i=>lanes(5-i,15,1.2));
move('Sa Long Bàn Toàn','Hai đầu rồng lửa cuộn ngược quanh điểm khóa.',10,.145,(i,t)=>burst(2,11,.26+t*3.14,.94,t*5.8));
flame('Thạch Tủy Diễm','ffd366');
move('Thạch Long Xuất Mạch','Hai vết nứt mở từ hai bên, hội tụ ở chân mục tiêu.',2,.39,i=>ray([0,0,i?1:-1],[1,1,0],.62,2));
move('Tam Trụy Thạch Nhũ','Ba khối đá nóng rơi liên tiếp, khối cuối đánh thẳng vào tâm.',3,.46,i=>circle(pt(G,i===2?0:1.05,i*PI),1.37,15));
move('Tủy Dịch Mạn Địa','Ba hồ dung nham lan rộng rồi nối nhau.',4,.43,(i,t)=>burst(3,7,1.36,.78+1.35*t));
// II. Thiên giai
flame('Vân Hải Lôi Diễm','d0a1ff');
move('Vân Lôi Cầu','Ba lôi cầu kết lưới điện rồi chập vào nhau.',3,.39,(i,t)=>each(3,(k,a)=>{
 let p=pt(G,1.8-1.38*t,a+t);circle(p,.77,11);ray(p,pt(G,1.8-1.38*t,a+t+T/3),.3,1);
}));
move('Cửu Thiên Lôi Giáng','Mười ba tia sét lần lượt đánh vào trong vòng trận.',13,.124,i=>circle(pt(G,i%3===0?0:1.05+i%4*.36,i*2.4),.93,1));
move('Vân Hải Triều Sinh','Năm vòng sấm lan từ chân người thi triển.',5,.35,i=>circle(S,1.6+i*1.23,8,.14+i*1.23));
move('Liên Tâm Lôi Tỏa','Sét khóa từ trên cao, nối mỗi dấu lôi về tâm.',4,.49,i=>{
 circle(G,1.3,1);let end=pt(G,3,i*PI/2);ray(end,G,.5,1);circle(end,.9,1);
});
flame('Tử Trúc Linh Diễm','cb7bff');
move('Trúc Diệp Phi Nhận','Hai chùm năm lá trúc xòe về phía đối thủ.',2,.56,i=>each(5,k=>ray(S,pt(S,6.7,(k-2)*.35+i*.11),.34,17)));
move('Nhất Duẩn Khai Lâm','Măng nhọn mọc thành rừng theo từng lớp.',3,.36,i=>i===0?circle(G,1,5):burst(6,5,i*1.32,.86,i*.33));
move('Tam Trúc Luân Chuyển','Ba quạt trúc xoay quanh người tung chiêu.',5,.33,i=>each(3,(k,a)=>fan(a+i*.47,6.21)));
move('Tam Tiết Trúc Trận','Chín đốt trúc bật lên, lần lượt quét hàng rồi cột.',3,.48,i=>each(3,k=>{
 let v=(k-1)*1.63;
 if(!i)each(3,j=>circle([1,v,(j-1)*1.63],.77,5));
 else if(i===1)ray([1,-2.46,v],[1,2.46,v],.51,3);
 else ray([1,v,2.46],[1,v,-2.46],.51,3);
}));
flame('Sương Phách Diễm','84f7ff');
move('Hàn Vụ Thổ Tức','Sương lạnh tràn về trước, băng nhọn chặn lối đi.',2,.58,i=>i?each(5,k=>circle([1,0,k-2],.83,4)):fan(0));
move('Sương Nguyệt Hoàn','Vành băng lan rộng, chừa vùng trống ở giữa.',3,.44,i=>circle(S,3.4+i*1.55,13,1.34+i*1.55));
move('Băng Phách Truy Ảnh','Bốn mũi băng mọc dần về điểm khóa.',4,.39,(i,t)=>circle([.4+t*.6,0,0],.77+t*.74,4));
move('Băng Trụ Tị Hàn','Bốn cột băng dựng lên, hơi lạnh tràn khắp trận.',2,.93,i=>i?circle(G,4.6,8):burst(4,4,2.3,1.06,PI/4));
flame('Liệt Uyên Hồng Diễm','ff3950');
move('Lục Đạo Liệt Phùng','Sáu vết nứt xé mặt đất. Nham hỏa phụt lên ở cuối đường.',2,.59,i=>i?burst(6,6,3.4,1.18):spokes(G,6,0,2,3.5,.46));
move('Bộ Bộ Sinh Viêm','Sáu bước lửa nối nhau đuổi tới mục tiêu.',6,.23,(i,t)=>circle([.22+t*.86,0,sin(t*T)*.37],1,6));
move('Uyên Khẩu Hợp Long','Bốn vòng hỏa ngục khép lại từ ngoài vào trong.',4,.42,i=>circle(G,4.4-i*1.07,8,Math.max(0,3.07-i*1.07)));
move('Nhất Uyên Phân Ngạn','Một nhát chẻ đôi trận địa, hai bờ lần lượt bùng lửa.',3,.62,i=>i===0?through(0,2):ray([1,-3,(i-1.5)*3],[1,3,(i-1.5)*3],1.56,2));
flame('Tinh Vẫn Hoàng Diễm','ffb735');
move('Vẫn Tinh Liệt Quỹ','Ba đợt sao băng trượt dọc các đường song song.',3,.47,i=>lanes(i===1?4:5,15,1.13));
move('Hồi Quỹ Vẫn Tinh','Thiên thạch lướt qua đối thủ rồi quay ngược trở lại.',2,.53,i=>i?ray([1,1.8,0],S,.73,15):ray(S,[1,1.8,0],.73,15));
move('Ngũ Giác Tinh Mang','Năm tia khép thành ngôi sao, sau đó nổ ở tâm.',2,.68,i=>i?circle(G,1.83,9):each(5,(k,a)=>ray(pt(G,2.95,a),pt(G,2.95,a+T*.4),.43)));
move('Cự Tinh Trụy Khung','Một thiên thạch khổng lồ giáng xuống, vỡ làm sáu mảnh.',2,.57,i=>i?spokes(G,6,.12,15,4,.46):circle(G,2.17,15));
// III. Thánh giai
flame('Tinh Hà Lưu Diễm','73acff');
move('Ngân Hà Tảo Nguyệt','Năm lần quét ánh sao qua lại hình cánh cung.',5,.31,i=>fan(.88*sin(i*PI/2)));
move('Lưu Tinh Vũ','Mười sao băng rơi theo hình xoắn ốc.',10,.18,i=>circle(pt(G,(9-i)*.31,2.4*i),1.13,15));
move('Tinh Toàn Quy Nguyên','Ba nhánh tinh vân xoáy vào tâm rồi vỡ tung.',7,.23,(i,t)=>i===6?circle(G,2,9):burst(3,7,3.22*(1-t),1,i*.77));
move('Song Trùng Tinh Lãng','Sóng sao tỏa ra ngoài, tiếp đó tâm trận phát nổ.',3,.46,i=>i===2?circle(G,2.33,9):circle(G,2.76+i*1.54,8,1.1+i*1.54));
flame('Vạn Yêu Hoang Diễm','baff38');
move('Hoang Thú Trường Hống','Tiếng gầm dội thành quạt rồi phát ra ba đợt vuốt thú.',2,.61,i=>i?each(3,k=>ray(S,[1,1,(k-1)*2],.7,16)):fan(0));
move('Yêu Trảo Liệt Không','Ba vệt vuốt giao nhau, cào xuyên tâm trận.',3,.26,i=>through((i-1)*.74,2,.53));
move('Vạn Yêu Xuất Sào','Bốn hang yêu mở quanh mục tiêu, đàn thú lao vào giữa.',2,.68,i=>i?each(4,(k,a)=>ray(pt(G,3,a),G,.65,16)):burst(4,7,3,.98));
move('Vạn Yêu Bôn Đằng','Ba hàng linh thú nối nhau xông tới, mỗi hàng chừa một lối tránh.',3,.54,i=>lanes(7,16,1,0,[2,5,1][i]));
flame('Quy Khư Triều Diễm','24e3f9');
move('Hắc Triều Song Luân','Hai luồng nước đối xứng quay như bánh xe.',6,.31,i=>{fan(i*.55);fan(i*.55+PI)});
move('Tam Nhãn Hải Toàn','Ba mắt biển xoay vào nhau rồi hợp làm một.',4,.36,(i,t)=>burst(3,7,2.44-1.63*t,1.26,i*.63));
move('Triều Khởi Triều Lạc','Hai nhịp triều dâng rồi hai nhịp triều rút ngược về tâm.',4,.51,i=>{
 const r=[3.8,6.3,5.4,3.25][i];circle(S,r,8,r-2.3);
});
move('Quy Khư Thôn Thổ','Sóng nước cuộn vào tâm trước khi trào ngược ra ngoài.',5,.44,i=>{
 if(i===3)circle(G,1.93,7);else if(i===4)spokes(G,8,0,0,4,.59);else circle(G,4.2-i*1.12,8,2.71-i*1.12);
});
flame('Hư Không U Diễm','db55ff');
move('Hồi Ảnh Phệ Tung','Tám dư ảnh nối đuôi nhau, nổ trễ dọc đường bay.',8,.217,(i,t)=>circle([.34+.66*t,0,.71*sin(T*t)],.92,12));
move('Hư Động Thực Địa','Bảy hư động rung lên ba lần quanh điểm khóa.',3,.67,i=>{burst(6,12,2.56,1+i*.11);circle(G,1.09,12)});
move('Không Võng Thiên La','Năm khe nứt quét ngang trận địa từ trái sang phải.',5,.28,i=>ray([1,i-2,-3.8],[1,i-2,3.8],.57,1));
move('Vạn Khích Quy Tâm','Sáu khe nứt siết vào tâm rồi nổ tung.',3,.48,i=>i===2?circle(G,2.24,12):each(6,(k,a)=>ray(pt(G,4,a+i*.51),G,.4,1)));
flame('Thần Hải Chúc Diễm','ffda8e');
move('Cốt Chướng Hợp Thập','Hai vách nến ép vào giữa như đôi bàn tay.',4,.35,(i,t)=>{
 for(let s of [-1,1])ray([1,-3,s*(2.8-t*2.52)],[1,3,s*(2.8-t*2.52)],.55,0);
});
move('Cốt Linh Bạo Khởi','Bảy ngọn nến đồng loạt phóng bảy luồng hỏa quang.',2,.66,i=>i?spokes(S,7,0,0,6.4,.53):each(7,(k,a)=>circle(pt(S,1.75,a),.75,6)));
move('Song Đồng Thẩm Thị','Hai tia sáng quét ngược chiều, giao nhau ở đối thủ.',6,.24,(i,t)=>{
 for(let s of [-1,1])ray([0,0,.95*s],[1,1.54,s*(3.3-t*3.8)],.51,0);
});
move('Trường Minh Cổ Chúc','Ba ngọn cổ chúc thắp sáng. Cả vòng trận bừng lên khi ngọn cuối cùng cháy.',4,.55,i=>i===3?circle(G,4.76,9):circle(pt(G,2.27,i*T/3),1.1,6));

if(fire!==14||skills.length!==55||new Set(skills.map(s=>s.id)).size!==55)throw Error('Invalid flame catalogue');
const out='Assets/SkillTrial/Resources/SkillTrial/DiHoa.json';
writeFileSync(out,'{\n"skills":[\n'+skills.map(s=>JSON.stringify(s,(_,v)=>typeof v==='number'?+v.toFixed(4):v)).join(',\n')+'\n]}\n');
writeFileSync(out+'.meta','fileFormatVersion: 2\nguid: 2406195735674b00b6ce0eacc288508e\nTextScriptImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n');
console.log(skills.length,'skills,',skills.reduce((n,s)=>n+s.waves.length,0),'beats');
