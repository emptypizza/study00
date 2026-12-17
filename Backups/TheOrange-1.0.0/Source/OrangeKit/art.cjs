// All illustrations are original SVG paths. Bake to one padded texture for uGUI.
'use strict';
const fs=require('fs'), path=require('path'),{Resvg}=require('@resvg/resvg-js'),{PNG}=require('pngjs'),ot=require('opentype.js');
const home=path.resolve(__dirname,'..'), art=path.join(home,'Assets/TheOrange/Art');
const font=ot.loadSync(path.join(__dirname,'Fonts/Jua-Regular.ttf'));
const ink='#552d29',cream='#fff7dc',light='#fffef2',moss='#22624b';
let artItems=[],sequence=0,defs='',state=516,debug=path.join(home,'Artifacts/ArtCheck');
fs.mkdirSync(debug,{recursive:true});
const rnd=()=>((state=Math.imul(1664525,state)+1013904223>>>0)/4294967296);
const s=(outline,width)=>outline?` stroke="`+outline+`" stroke-width="`+width+`" stroke-linejoin="round" stroke-linecap="round"`:'';
const shape=(name,atts,f,o,w=4,a=1)=>`<${name} ${atts} fill="${f||'none'}"${s(o,w)} opacity="${a}"/>`;
const rect=(x,y,w,h,r,...v)=>shape('rect',`x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}"`,...v);
const ell=(x,y,w,h,...v)=>shape('ellipse',`cx="${x}" cy="${y}" rx="${w}" ry="${h}"`,...v);
const ball=(x,y,r,...v)=>ell(x,y,r,r,...v);
const p=(d,...v)=>shape('path',`d="${d}"`,...v);
const line=(d,c,w,a=1)=>p(d,'none',c,w,a);
const g=(data,t='',a=1)=>`<g transform="${t}" opacity="${a}">${data}</g>`;
const put=(data,x,y,k=1,deg=0,a=1)=>g(data,`translate(${x},${y}) rotate(${deg}) scale(${k})`,a);
function grad(colors,radial=false,attrs=''){
 let type=radial?'radialGradient':'linearGradient',id='g'+(++sequence);
 attrs=attrs||(radial?'cx="34%" cy="25%" r="81%"':'x1="0%" y1="0%" x2="0%" y2="100%"');
 defs+=`<${type} id="${id}" ${attrs}>`+colors.map((c,i)=>`<stop offset="${i/(colors.length-1)}" stop-color="${c}"/>`).join('')+`</${type}>`;
 return `url(#${id})`;
}
function svg(w,h,view,data){
 return `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="${view}"><defs>${defs}</defs>${data}</svg>`;
}
function sprite(name,w,h,view,data,info={}){
 if(artItems.some(s=>s.name===name))throw Error('Duplicate atlas entry '+name);
 const raw=new Resvg(svg(w,h,view,data),{font:{loadSystemFonts:false}}).render();
 const img={name,w,h,pixels:raw.pixels,info};
 artItems.push(img);
 if(!name.startsWith('g_'))fs.writeFileSync(path.join(debug,name+'.png'),raw.asPng());
 defs='';
}
function four(x,y,n,c='#ffffff'){
 return put(p('M0 -1 Q.12 -.15 1 0 Q.12 .11 0 1 Q-.15 .1 -1 0 Q-.12 -.13 0 -1Z',c),x,y,n);
}
function leaf(x,y,sz,angle,c1='#a5e348',c2='#40ad59',edge='#316c39',width=4){
 return put(p('M0 0 Q4 -31 57 -22 Q38 14 0 0',grad([c1,c2]),edge,width)+line('M4 -2 Q19 -13 39 -15',edge,width*.64,.82),x,y,sz,angle);
}
let styles=[
 ['#ffb8d1','#fe537d','#e62b62','#b4234d','#8e1e42'],
 ['#ffb0ac','#ff6255','#f8464b','#cc294f','#9c2440'],
 ['#eeff83','#b5ea48','#7ec943','#44ae48','#39763d'],
 ['#eca0ff','#be72eb','#9652ce','#7040a9','#572d7c'],
 ['#fff4ce','#ffbbab','#ff9297','#f16f82','#b74160'],
 ['#fffbd5','#ffeb80','#ffca49','#eda13a','#9c6028'],
 ['#ffb290','#ff6854','#f64031','#c82a2b','#952726'],
 ['#fff37c','#ffc03f','#ff9022','#ef5915','#ba400f']
];
function face(i,cheer=false){
 let v='', faceInk=i===3?'#38204a':'#4a2423';
 function eye(x,blink){
   if(blink) return line(`M${x-10} 13 q10 -14 20 0`,faceInk,7);
   return ell(x,11,8.3,i===2?9.3:11,faceInk)+ball(x-2,6.8,2.45,'#fff');
 }
 for(const sign of [-1,1]){
   v+=ell(45*sign,25,13.5,7,i===3?'#ffacc3':'#ef5670',null,0,i===0||i===1||i===6?.9:.66);
   v+=line(`M${45*sign-7} 26 l3 -4 m4 5 l3 -4`,'#ffe2ce',2.6,.86);
   v+=eye(34*sign,cheer||i===4||i===7&&sign===1);
 }
 if(cheer||i===7||i===2||i===1){
   v+=p('M-14 18 Q0 21 14 18 Q12 39 0 39 Q-11 39 -14 18',faceInk,faceInk,4)+p('M-9 30 Q0 24 9 30 Q0 44 -9 30','#ff8896');
 }else if(i===3)v+=ell(0,26,6,7.5,faceInk);
 else if(i===5)v+=line('M-15 20 Q-9 31 0 21 Q8 31 15 20',faceInk,5.5);
 else v+=line('M-12 21 Q-1 36 12 21',faceInk,6.2);
 if(i===6)v+=line('M-46 -6 l17 -5 M28 -11 l15 5',faceInk,5.5);
 return v;
}
function fruit(i){
 let [lit,top,mid,low,stroke]=styles[i],body=grad([lit,top,mid,low],true);
 let d='',mark='',base='',cap='',hi='';
 let basic='M0 -87 C51 -87 89 -53 89 -1 S53 87 0 87 S-89 50 -89 -1 S-51 -87 0 -87Z';
 d=basic;
 if(i===0){
   d='M-3 -66 C-40 -88 -89 -55 -89 -3 C-89 52 -51 87 0 82 C56 88 89 45 89 2 C93 -48 54 -84 10 -66 Z';
   cap+=line('M0 -64 Q2 -92 27 -107','#763e27',9)+leaf(13,-90,.93,181);
 }else if(i===1){
   d='M0 -81 C61 -88 95 -56 85 -7 Q63 70 2 88 Q-56 73 -83 -9 C-95 -55 -51 -86 0 -81Z';
   cap+=p('M0 -95 C16 -105 30 -98 26 -87 Q61 -93 71 -66 Q44 -70 34 -63 L41 -44 Q11 -51 1 -65 Q-20 -49 -38 -45 L-35 -63 Q-55 -69 -68 -63 Q-56 -91 -18 -87Z',grad(['#b6e641','#57af40']),moss,5);
   for(const [x,y] of [[-64,-26],[-34,-30],[3,-37],[38,-29],[65,-17],[-66,11],[63,10],[0,58],[-31,41],[32,40]])mark+=ell(x,y,3.1,5.3,'#ffdf9b');
 }else if(i===2){
   cap=leaf(-1,-80,.82,-10);
   for(let a=0;a<12;a++)mark+=put(ell(0,-70,2.4,4,'#469f38',null,0,.56),0,0,1,a*30);
   mark+=line('M-28 -51 Q-1 -65 29 -51','#fffbb9',6,.7);
 }else if(i===3){
   cap+=line('M1 -80 Q9 -107 30 -106','#6c4638',7)+leaf(7,-91,.79,175,'#c3ed83','#6ec852');
   mark+=line('M11 -72 Q39 -39 20 -12',stroke,4,.38);
   for(let j=0;j<7;j++)mark+=ball(40+rnd()*26,-20-rnd()*27,rnd()*3+1,'#f3caef',null,0,.53);
 }else if(i===4){
   d='M-3 -70 C-48 -86 -98 -48 -88 8 Q-77 68 0 89 Q85 64 90 2 C93 -49 51 -84 -3 -70Z';
   cap+=leaf(2,-69,.99,-14)+leaf(-2,-69,.83,190);
   mark+=line('M-2 -65 Q21 -39 5 -18 M10 49 Q11 71 0 82','#e95f72',4,.6);
 }else if(i===5){
   d='M0 -92 Q26 -95 42 -68 Q50 -46 66 -33 C111 23 75 91 0 88 C-78 91 -107 26 -68 -28 Q-46 -49 -41 -67 Q-26 -94 0 -92Z';
   cap=leaf(2,-84,.76,170)+line('M2 -89 l4 -20','#86422b',8);
   for(let j=0;j<19;j++){let a=rnd()*6.28;mark+=ball(67*Math.sin(a),62*Math.cos(a)+8,1.5+rnd()*1.7,'#d2841b',null,0,.48);}
 }else if(i===6){
   d='M-1 -67 C34 -90 98 -59 88 4 C80 59 48 99 2 80 C-46 97 -83 57 -89 2 C-96 -58 -34 -90 -1 -67Z';
   cap=line('M-3 -66 Q-3 -88 -21 -104','#633520',11)+leaf(-6,-84,1,5);
   mark+=four(51,-29,11,'#ffd7b6');
 }else{
   for(let j=0;j<48;j++){
    let a=rnd()*6.28,r=54+rnd()*24;
    mark+=ball(Math.sin(a)*r,Math.cos(a)*r,1+rnd()*2.35,'#db5413',null,0,.5);
   }
   cap+=line('M0 -82 Q2 -97 -10 -106','#6f4520',8)+leaf(1,-84,1.03,2)+leaf(-4,-82,.7,191);
   mark+=four(53,-25,12)+four(64,-13,4.8);
 }
 if(i===5) hi=g(ell(-26,-46,12,7,light,null,0,.85),'rotate(-46 -26 -46)');
 else if(i===1) hi=ell(-51,-46,11,6,'#ffe6d3',null,0,.95);
 else hi=g(ell(-43,-47,21,10,light,null,0,.77),'rotate(-34 -43 -47)')+ball(-23,-57,4.4,light,null,0,.8);
 let gloss=line('M-53 50 Q0 90 53 50',lit,4,.36);
 if(i===1)gloss=line('M-32 54 L1 76 32 54',lit,4,.24);
 return base+p(d,body,stroke,5.5)+gloss+mark+hi+cap+face(i);
}
for(let i=0;i<8;i++)sprite('fruit'+i,288,288,'-114 -114 228 228',fruit(i));
sprite('stone',204,204,'-104 -104 208 208',p('M-53 -69 L10 -88 73 -54 91 2 63 65 -9 88 -67 59 -88 -12Z',grad(['#b8a7a1','#7f747c','#594c5b']),'#392f3b',7)+p('M-64 -21 L-45 -58 14 -80 49 -55 -3 -41 -35 -16Z','#cbbcb1')+line('M-2 -76 L-18 -38 8 -30 -7 -8','#63535b',7)+line('M-58 8 l26 6 M28 14 l26 -6 M-13 40 q13 -9 27 0','#342534',9));
sprite('white',12,12,'0 0 12 12',rect(0,0,12,12,0,'white'));
sprite('disc',128,128,'-64 -64 128 128',ball(0,0,63,'#fff'));
sprite('flare',96,96,'-1 -1 2 2',four(0,0,1));
sprite('fleck',80,40,'0 0 80 40',ell(40,20,40,20,'white'));
sprite('halo',240,240,'-120 -120 240 240',Array.from({length:64},(_,i)=>ball(0,0,120-i*1.85,'white',null,0,i/1750+.006)).join(''));
sprite('shine',200,200,'-100 -100 200 200',Array.from({length:14},(_,i)=>put(line('M0 -64 V-94','white',5),0,0,1,i*360/14)).join(''));

const tileColors=[
 ['#ffcfce','#ff838e','#ed596c','#c9395a','#9d2d45'],
 ['#ffe1bd','#ff987c','#f26d5d','#d14445','#a13837'],
 ['#f3fdaf','#c4ea66','#96d242','#69ad28','#498437'],
 ['#ead7ff','#c4a0fe','#ac7ee4','#8852be','#693e98'],
 ['#ffe8e0','#ffbfb9','#fd9da9','#e97891','#b34865'],
 ['#fff6be','#ffe16c','#ffc350','#d39523','#b46718'],
 ['#ffd4b5','#ff8b5b','#f45b37','#cd3c24','#a83221'],
 ['#fff4a4','#ffcd3e','#ff9e25','#ee7813','#bc5919'],
 ['#ecfff2','#9bffe0','#4cd9b9','#18afa7','#197f82']
];
for(let i=0;i<tileColors.length;i++){
 let [top,mid,base,bot,edge]=tileColors[i];
 let v=rect(4,9,180,141,29,edge,ink,4);
 v+=rect(4,4,180,132,29,grad([top,mid,base]),edge,5);
 v+=rect(12,12,164,115,22,'none',top,3,.82);
 v+=p('M17 51 Q10 11 45 14 H142 Q177 13 172 43 L171 49 Q85 77 17 51','#fff',null,0,.22);
 v+=line('M25 40 Q24 22 47 22 h31 M89 22 h10',light,6,.8);
 v+=line('M29 116 Q90 126 151 114',bot,6,.57);
 v+=ell(61,112,34,6,edge,null,0,.31);
 sprite('tile'+i,210,173,'0 0 188 155',v);
}
function panel(name,w,h,r,bg,edge,base,gloss,depth=10,sw=4){
 let v=rect(3,3+depth,w-6,h-depth-7,r,base,edge,sw);
 v+=rect(3,3,w-6,h-depth-7,r,Array.isArray(bg)?grad(bg):bg,edge,sw);
 if(gloss)v+=line(`M12 ${r+3} Q12 12 ${r+2} 12 H${w-r-5} Q${w-11} 12 ${w-11} ${r+4}`,gloss,5,.72);
 sprite(name,w,h,`0 0 ${w} ${h}`,v);
}
panel('cream',176,125,30,['#fffee9','#fff2ca'],'#ad6038','#e7ac60','#fff');
panel('gold',164,108,31,['#fff285','#ffa92f'],'#9e4119','#dc6412','#ffffd3',11);
panel('teal',164,108,32,['#62efbd','#15bd9d'],'#176159','#0a8378','#edffcb',11);
panel('berry',164,108,32,['#ffb491','#f66555'],'#8b3831','#c84438','#fffdd6',11);
panel('dim',164,104,30,['#ece2c1','#d6c8aa'],'#896044','#bba580','#fff4e1',9);
panel('score',160,100,42,['#af6436','#7a402b'],'#743422','#c57735','#e7a557',6);
panel('mint',178,104,36,['#2d8982','#196972'],'#174d59','#174252','#87c9ab',7);
panel('milk',180,128,42,['#ffffed','#fff4d9'],'#f6cc8a','#ffdb91','#fff',5,4);
panel('pause',136,136,60,['#fffdf1','#fee291'],'#a25b2f','#da9245','#fff',12);
panel('drawer',308,304,54,['#ffffed','#fff1d1','#fff6d3'],'#955332','#d99752','#fff',16,7);
sprite('round',92,92,'0 0 92 92',rect(1,1,90,90,35,'white'));
sprite('ring',164,164,'0 0 164 164',ball(82,82,76,'none','white',10));
sprite('leaf',145,96,'-5 -32 68 45',leaf(0,0,1,0));
sprite('seed',150,150,'-64 -64 128 128',
  ball(0,2,57,'#f08a18','#a85021',6)+ball(0,-4,53,grad(['#fffdad','#ffe345','#ffb11e'],true),'#ffc044',3)+
  ball(0,-4,39,'#ffbd20','#ee8212',4)+
  g(p('M0 29 Q-34 2 -2 -31 Q32 -12 0 29',cream,'#ad531a',5),'rotate(27)')+
  line('M-44 -21 Q-38 -40 -21 -44','#fffbd4',7)+four(42,24,12));
sprite('pip',100,100,'-50 -50 100 100',ball(0,1,46,'#ffcb36','#8e5832',5)+ball(0,-4,39,grad(['#fff','#fffccc','#ffd238'],true),'#fffef4',6)+ball(-11,-20,12,'#fff'));
sprite('ballUp',154,140,'0 0 154 140',
  ball(48,86,37,grad(['#fff','#ffeb75','#ff9628'],true),ink,6)+
  ball(64,40,32,grad(['#fff','#fff8a0','#ffb629'],true),ink,6)+
  ball(103,86,40,grad(['#fff','#fff284','#ff9a18'],true),ink,6)+
  line('M85 88h37 M104 69v38',ink,16)+line('M85 88h37 M104 69v38','#ffffec',8));
sprite('bolt',132,154,'-66 -77 132 154',p('M6 -69 L-54 12 -16 14 -30 68 51 -17 10 -17 35 -69Z',grad(['#fff4aa','#ffcf17','#ff7520']),ink,7)+line('M12 -56 L-35 4 H-7','#fffbe4',6)+four(46,28,14,'#ffa611')+four(-42,-43,10,'#ffa611'));
sprite('crate',172,156,'0 0 172 156',rect(15,54,144,88,19,grad(['#ffe298','#f98b35']),ink,6)+rect(7,42,158,22,8,'#ffd65b',ink,6)+
 line('M32 78h106 M32 113h106','#a45527',5)+ball(31,93,4,ink)+ball(142,93,4,ink)+
 p('M86 4 L48 43 H68 V100 H104 V43 H125Z','#4bdfb1',ink,7)+line('M85 25 V83','#b5ffb2',5));
sprite('crown',180,156,'0 0 180 156',p('M29 117 L13 46 56 66 90 23 126 66 167 46 150 117Z',grad(['#ffffa8','#ffce32','#f29b20']),ink,6)+
 rect(27,107,127,32,13,'#f9ac1d',ink,6)+line('M42 117h89','#fff19c',6)+
 [ [14,44],[90,21],[166,44]].map(([x,y])=>ball(x,y,10,'#ffea80',ink,5)).join('')+
 p('M89 49 L104 73 89 95 74 73Z','#fd6574',ink,5));

function cat(wink){
 let v=p('M-80 -13 L-80 -75 Q-79 -88 -65 -82 L-30 -61 Q-8 -67 32 -61 L69 -83 Q80 -89 81 -75 L80 -12 Q99 33 65 50 Q5 71 -65 50 Q-100 30 -80 -13Z',grad(['#ffb537','#ff8b2b']),ink,7);
 v+=p('M-73 -39 L-70 -70 -44 -51 M73 -39 L70 -70 44 -51','#ff8c78',ink,4);
 v+=p('M-76 4 Q-41 11 -24 -6 Q-12 -22 1 -23 Q15 -24 25 -6 Q43 14 76 4 C89 56 37 52 0 55 C-50 56 -89 47 -76 4Z','#fff3cd');
 v+=line('M-16 -58l4 14 M2 -58v17 M20 -57l-4 13','#be602a',7);
 v+=line('M-71 -18L-17 -15 Q0 -23 17 -15 L71 -18',ink,9);
 for(const side of [-1,1]){
  let x=side*38;
  v+=rect(x-29,-33,58,47,16,grad(['#dcffec','#64dbcf']),ink,6);
  v+=wink&&side>0?line('M28 -6 q11 -16 20 0',ink,6):ell(x,-9,6.5,9.5,ink);
  v+=line(`M${x-18} -15 l7 -8`,'#fff',5);
  v+=ell(side*47,25,12,6,'#ff8c7b');
  v+=line(`M${side*70} 10l${side*18} -2 M${side*70} 19l${side*18} 4`,ink,4);
 }
 v+=p('M-8 7h16L0 16Z',ink,ink,3)+line('M-17 18 Q-9 31 0 17 Q8 31 17 18',ink,5);
 v+=leaf(3,-64,.82,-10)+leaf(3,-64,.64,182);
 return v;
}
sprite('captain',243,203,'-102 -102 204 170',cat(false));
sprite('wink',243,203,'-102 -102 204 170',cat(true));
for(let i=0;i<2;i++){
 let v=rect(5,7,92,81,33,grad(['#ffffd5','#ffd466','#ff9626']),'#844121',5)+
 rect(15,19,72,57,23,'#f3972b','#9d4525',5)+rect(18,22,66,47,18,grad(['#66372e','#3e2731']));
 if(i===0)v+=line('M38 36v18 M60 36v18',cream,8);
 else v+=p('M41 31L66 46 41 62Z',cream,cream,5);
 sprite(i?'resume':'pauseMark',142,134,'0 0 102 96',v);
}
sprite('hand',172,192,'0 0 150 168',g(p('M29 122L9 90 Q4 74 18 72 Q25 71 42 87 V22 Q42 5 56 5 Q70 7 70 21V61Q83 44 96 62 Q110 53 119 70 Q141 65 139 93 V109Q133 143 111 154 H66Z',grad(['#fffef9','#fff3dc','#ffda9b']),ink,6)+
line('M70 61v15 M96 63v15 M119 70v12','#a46243',5)+rect(55,132,69,28,10,'#49d4ae',ink,6),'rotate(-7 70 80)'));
sprite('wave',164,166,'0 0 164 166',p('M61 14 L7 73 Q-4 83 8 94 L60 153 Q72 162 72 142 L72 111 H142 Q156 111 156 96 V70 Q156 54 143 54 H72 V24 Q72 5 61 14Z','white'));
sprite('rim',360,70,'0 0 360 70',rect(3,9,354,57,20,grad(['#cd7531','#a45430']),'#743722',6)+
 rect(3,4,354,48,19,grad(['#ffe9a1','#ffbe53','#f79539']),'#8c4922',6)+line('M17 31Q16 15 39 15 H320','#fff4bc',7)+
 line('M31 42 H145 M177 40H233 M253 40H281','#de7834',4,.58)+ball(20,30,6,'#9c5a26')+ball(340,30,6,'#9c5a26'));
sprite('juice',160,184,'0 0 160 184',line('M74 49L98 13 125 5',ink,16)+line('M74 49L98 13 125 5','#39ad83',8)+
 p('M25 44 H140 L120 158 Q118 176 100 176 H68 Q47 176 46 159Z',grad(['#fff7c6','#ffcc53','#ff8a14']),ink,7)+rect(15,36,136,21,10,'#fffde8',ink,7)+ball(81,110,31,'#fff8c6','#ee8a31',5)+
 p('M83 83 L64 113 78 113 74 131 101 104 87 104Z','#fa8114')+leaf(110,73,.68,3));
sprite('buttonX',108,108,'-54 -54 108 108',ball(0,0,47,'#ffe0a3','#854426',6)+line('M-17 -17L17 17 M-17 17L17 -17','#90472a',11));
sprite('hint',154,124,'-77 -62 154 124',p('M-72 17 Q-62 -14 -30 -15L16 -15 V-49 L70 -4 L16 47 V15Z','white'));
function cloud(cx,cy,scale){
 let v=ell(0,11,110,27,'#fff')+ball(-45,1,34,'#fff')+ball(2,-18,54,'#fff')+ball(58,0,36,'#fff');
 return put(v,cx,cy,scale);
}
function sky(){
 let v=rect(0,0,1000,2220,0,grad(['#80dcd9','#dbf3c5','#fff0a4','#ffd176','#ffb750']));
 for(let i=0;i<20;i++)v+=put(p('M-32 -65 L-122 -850 H122 L32 -65Z','#fffecc'),655,620,1,i*18,.19);
 v+=ball(655,620,197,'#fffed6',null,0,.36)+ball(655,620,136,'#fff7be');
 for(let i=0;i<8;i++)v+=g(cloud(rnd()*1040,140+i*106,.52+rnd()*.99),'',.67);
 v+=p('M0 910 Q163 635 398 829 Q585 685 757 788 Q885 701 1000 684V1830H0Z',grad(['#aace76','#c5e58e']));
 v+=p('M0 942Q230 843 526 977 Q730 798 1000 888V1840H0Z',grad(['#88cc77','#bed65b']));
 v+=p('M0 1050 Q230 1100 400 1000 Q744 937 1000 1111V1420H0Z','#ffe781');
 v+=p('M0 1490 Q334 1276 595 1374 Q834 1263 1000 1272 V2040H0Z',grad(['#fac75b','#f6ac49']));
 for(let a=0;a<2;a++){
  let leaves='';
  for(let i=0;i<56;i++){
   let y=rnd()*2000,x=rnd()*125-51;
   if(y>230&&y<630) x-=42;
   if(y<220)x+=190-y*.57;
   let r=rnd()*70+36;
   leaves+=ball(x,y,r,grad(['#bade45','#6db74c','#338662'],true),'#4a904c',3);
   if(i%3==0)leaves+=leaf(x+4,y-24,1.1,rnd()*156-45,'#deed62','#7aca44','#5b9745',2);
   if(i%4==0)leaves+=ball(x+30,y+25,r*.4,grad(['#fff8a5','#ffba2b','#ff861d'],true),'#e38827',3)+leaf(x+15,y-2,.55,-13);
  }
  v+=a?g(leaves,'translate(1000 0) scale(-1 1)'):leaves;
 }
 for(let i=0;i<80;i++)v+=four(rnd()*1000,rnd()*1900,rnd()*6+3,'#ffffdc');
 v+=rect(0,1850,1000,390,0,grad(['#ffe098','#f7b65c','#e69032']));
 for(let i=0;i<9;i++)v+=line(`M0 ${1850+i*52}H1000`,'#f7ab57',3,.7);
 return v;
}
sprite('orchard',1040,2310,'0 0 1000 2220',sky());


// A continuous glass panel gives the moving balls a low-contrast backdrop.
function field(){
 let v=rect(0,0,700,572,25,grad(['#82cabc','#afe5ce','#cff1d3','#f4f6bc']));
 v+=g(cloud(150,182,.79)+cloud(555,299,.73)+cloud(282,353,.43),'',.23);
 for(let j=0;j<8;j++)v+=line(`M${j*100} 0V571`,'#4c9483',.8,.1);
 v+=p('M0 490Q65 408 156 480Q265 395 405 493Q568 394 700 474 V541 Q700 572 675 572H25 Q0 572 0 545Z','#80cf95',null,0,.20);
 v+=p('M0 522Q139 460 348 517Q567 482 700 521V548Q700 572 675 572H25Q0 572 0 546Z','#64c295',null,0,.28);
 for(let i=0;i<2;i++){
  let b='';
  for(let j=0;j<6;j++){
    const x=14+22*j,y=537+j*3;
    b+=ball(x,y,15+(j*37)%14,'#74c987');
    b+=ball(x+5,y-10,3.5,'#ffe574');
    b+=line(`M${x-8} ${y-28}q4 -5 10 -4`,'#fffbc3',3);
  }
  v+=g(b,i?'translate(700 0) scale(-1 1)':'',.48);
 }
 v+=line('M7 259V31Q7 9 32 9H664Q692 9 692 32V184','#5abaaf',8,.44);
 v+=line('M14 273V38Q14 14 40 14H631','#fdfff1',3,.44);
 return v;
}
sprite('field',1040,850,'0 0 700 572',field());
function glass(){
 let v=rect(0,0,700,411,12,grad(['#ffe49c','#fff2bd','#fff6d3','#fff4cd','#ffe597']));
 v+=line('M14 128V313 M19 100V128 M685 31V163 M688 180V227','white',9,.48);
 return v;
}
sprite('glass',704,414,'0 0 700 411',glass());

let logo='';
function lettering(text,size,x,y,color,edge,w,spacing=0){
 let str='',left=x;
 for(const ch of text){
  const glyph=font.charToGlyph(ch);
  let d=glyph.getPath(left,y,size).toPathData(2);
  str+=p(d,color,edge,w);
  left+=glyph.advanceWidth*size/font.unitsPerEm+spacing;
 }
 return str;
}
const label='THE ORANGE';
for(const [y,c,o,w] of [[82,ink,ink,16],[76,'#ffce40',ink,16],[76,'#ffb71f',cream,8],[76,grad(['#fff59e','#ffbf19','#fb6316']),null,0]])
 logo+=lettering(label,86,13,y,c,o,w,1);
logo+=leaf(245,23,.67,-4);
const logoWidth=Math.ceil(font.getAdvanceWidth(label,86,{kerning:false})+label.length+28);
sprite('logo',logoWidth*2,210,'0 0 '+logoWidth+' 105',logo);
function icon(){
 let v=rect(0,0,512,512,0,grad(['#fffad4','#ffce68','#f18a38']));
 for(let i=0;i<14;i++)v+=put(p('M0 0 L-50 -375 H50Z','#fff6b8'),256,235,1,i*360/14,.4);
 v+=ball(256,278,218,'#fff9ce',ink,10);
 v+=put(fruit(7),256,277,2.34,-8);
 v+=four(63,144,36)+four(440,377,37)+four(461,320,18);
 return v;
}
const iconPng=new Resvg(svg(512,512,'0 0 512 512',icon())).render().asPng();
fs.writeFileSync(path.join(art,'AppIcon.png'),iconPng);fs.writeFileSync(path.join(debug,'icon.png'),iconPng);defs='';
let chars='1234567890abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ!?.,:/*+-%()#~><= ·';
function scan(d){
 for(let e of fs.readdirSync(d,{withFileTypes:true})){
  const f=path.join(d,e.name);
  if(e.isDirectory())scan(f);
  else if(e.name.endsWith('.cs')) chars+=(fs.readFileSync(f,'utf8').match(/[가-힣]/gu)||[]).join('');
 }
}
scan(path.join(home,'Assets/TheOrange/Runtime'));
const glyphs=Array.from(new Set([...chars])).sort();
for(const ch of glyphs){
 if(ch===' ')continue;
 const code=ch.charCodeAt(0);
 const glyph=font.charToGlyph(ch);
 if(ch==='·'){
  sprite('g_'+code,42,88,'0 0 42 88',ball(21,42,5,'white'),{code,advance:28});
  continue;
 }
 if(!glyph.index)throw Error('Missing glyph '+ch);
 const size=72, advance=glyph.advanceWidth*size/font.unitsPerEm;
 const d=glyph.getPath(7,66,size).toPathData(2);
 const w=Math.ceil(advance+14);
 sprite('g_'+code,w,88,'0 0 '+w+' 88',p(d,'white'),{code,advance});
}
// Vertical shelf packing. Transparent gutters keep the filter inside each sprite.
function pack(){
 let width=4096,H=4096;
 const sorted=artItems.slice().sort((a,b)=>b.h-a.h);
 const sheet=new PNG({width,height:H});
 let shelves=[];
 let items=[];
 for(const item of sorted){
  const {name,w,h,pixels,info}=item;
  let row=shelves.find(q=>q.x+w+5<width && q.h>=h+8);
  if(!row){row={x:4,y:(shelves.at(-1)?.y||4)+(shelves.at(-1)?.h||0),h:h+8};shelves.push(row);}
  const {x,y}=row;
  if(y+h>=H)throw Error('Atlas full at '+name);
  for(let j=0;j<h;j++){
   const dst=((y+j)*width+x)*4;
   for(let i=0;i<w;i++){
    let k=4*(j*w+i), t=dst+4*i,a=pixels[k+3];
    // resvg-js exposes premultiplied RGBA. uGUI uses straight alpha.
    for(let c=0;c<3;c++)sheet.data[t+c]=a?Math.min(255,Math.round(pixels[k+c]*255/a)):0;
    sheet.data[t+3]=a;
   }
  }
  items.push({name,x,y,w,h,...info});
  row.x+=w+8;
 }
 let used=shelves.at(-1).y+shelves.at(-1).h;
 let data=PNG.sync.write({width,height:used,data:sheet.data.subarray(0,width*used*4)});
 fs.writeFileSync(path.join(art,'Orchard.png'),data);
 fs.writeFileSync(path.join(art,'Sprites.json'),JSON.stringify({width,height:used,items}));
 console.log('Orchard',items.length,'sprites',width+'x'+used,Math.ceil(data.length/1024)+' KB');
}
pack();

