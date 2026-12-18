const {ink,deep,blue,sea,foam,sand,gold,brass,rust,red,wine,peach,white,none,P,L,E,C,R,G,T,group,repeat,mirror,turn,grad,xml,sparkle,anchor}=require('./pen')

const {face,scarf,paw}=require('./captain')
const {lighthouse,cloud,gull,sky,surface,house,buoy}=require('./coast')
const {Ink}=require('./shoal')

function cannon(){
 // Turn the near rim towards the camera. Short strokes only on the brass.
 return P('M-14 -69L164 -44Q237 -43 219 32Q209 63 154 57L-14 73Z','#c87939',7)+
  P('M-11 -65L167 -40Q210 -39 216 0L6 -6Z','#ffc557')+
  L('M28 -44L126 -30',10,sand)+P('M107 -49L121 -48Q161 0 119 58L101 60Q134 -4 107 -49',gold,5)+
  E(5,0,59,82,brass,7)+E(-10,0,59,81,gold,7)+
  E(-11,0,41,60,'#804737',6)+E(-17,1,32,51,ink)+
  L('M-48 -51Q-22 -90 8 -65',6,foam)+
  P('M116 82L134 3Q138 -19 163 -19H178Q197 -18 201 4L221 83Z','#a95838',6)+
  P('M98 80L121 7Q130 -21 158 -15Q183 -16 190 17L198 85Z','#de893d',6)+
  C(154,21,19,ink)+C(154,21,12,gold)+C(149,17,4,foam)
}
function swell(x,y,k=1){
 return T(x,y,P('M0 90Q18 37 67 51Q136 57 133 24Q129 7 113 22Q117 -14 161 7Q196 23 214 65Q251 110 346 112L346 146H0Z','#48bcbc')+
 P('M0 83Q18 37 67 51Q136 57 133 24Q129 7 113 22Q117 -14 161 7Q187 16 196 43Q167 23 163 33Q165 54 143 66L146 51Q110 80 63 63Q25 56 0 83Z',foam)+
 P('M0 104Q41 73 77 82Q165 102 184 52Q185 90 252 108L316 123L300 146H0Z','#217f93')+
 C(95,23,5,foam)+C(127,-10,3.5,foam)+L('M34 75L71 75 M172 5L182 11',5,foam),k)
}
function cover(){
 return group('morning',sky(532,475,367)+cloud(38,294,1.3)+cloud(580,266,.7)+
  cloud(606,442,.78)+cloud(178,398,1.08)+cloud(6,111,.39)+
  gull(67,346,.76,-6)+gull(124,322,.49,12)+gull(430,278,.43,-9)+
  P('M0 531V434Q76 457 123 489Q159 454 252 523Z','#73b8ad')+
  P('M0 530V483Q92 477 139 530Z','#439d9e')+surface(532))+
  group('headland',T(489,511,lighthouse(),.86)+T(557,507,house(0,0,.75,red))+
  P('M368 551L412 507L459 496L498 499L530 486L600 484V553Z','#457381',4)+
  P('M396 522L427 496L478 486L518 491Q570 468 610 475V507L560 502L526 513L464 502Z','#77aa68',4)+
  L('M578 521L554 537M518 531L511 542M529 526L520 537',5,deep)+
  L('M399 553H589M511 564H623',5,foam))+
  group('distant-ink',T(43,576,Ink(),.69,-12)+L('M8 602H88',6,foam))+
  group('sailor',T(300,483,
   P('M-123 161Q-119 64 -64 43L55 42Q120 58 102 179L43 186Z',deep,7)+
   P('M-4 92Q51 48 88 103L75 158L-15 125Z',foam,6)+
   L('M17 81Q53 72 71 115M37 79Q71 83 77 104',8,blue)+
   scarf(true)+T(-12,-12,face('Hero'),1.12,-6)+paw(-133,94,-9),1.09))+
  group('gun',T(136,587,cannon(),1.02,14)+T(319,613,paw(0,0,25),1.43))+
  group('dock',P('M19 752L72 656L171 677L314 670L435 646L481 685L508 751Z',deep,5)+
  P('M31 668L409 647L464 691L383 763H86Z','#a55d3b',6)+
  P('M25 668L418 639L424 670L39 700Z','#d68a48',6)+L('M62 676L395 650',5,sand)+
  T(252,697,C(0,0,39,deep,5)+C(0,0,32,ink,3,gold)+anchor(gold,5),1,-4)+
  T(373,691,buoy(),1.52,-20))+
  group('foreground-ink',T(505,626,Ink(),1.03,11))+
  group('rollers',swell(-106,636,1.12)+T(705,649,swell(0,0),-1.18,0,1.18)+
  P('M-20 756Q92 708 186 731T385 728Q494 687 628 742V1080H-20Z','#1a7488')+
  P('M-20 788Q92 730 217 760T402 757Q526 720 628 766V1080H-20Z','#14516c')+
  L('M-30 763Q20 734 75 735M394 733Q456 710 521 716 M27 702L65 704',6,foam)+
  L('M22 811L78 811M493 788H548M-20 960H36M485 1027H615M67 1018H122',5,'#2c7285')+
  sparkle(56,782,.75)+sparkle(566,842,.75)+sparkle(531,831,.4)+sparkle(90,1060,.55))
}
function app(){
 return R(0,0,320,320,0,'#79d4d2')+C(256,148,126,'#ffdb81')+
  T(158,178,P('M-147 147L-85 52H74L119 157Z',blue,6)+scarf(true)+face('Hero'),1.14,-5)
}
module.exports={cover,app}
