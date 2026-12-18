const {ink,deep,blue,sea,foam,sand,gold,brass,rust,red,wine,peach,white,none,P,L,E,C,R,G,T,group,repeat,mirror,turn,grad,xml,sparkle,anchor}=require('./pen')

// One face construction for the launch portrait, small expressions and app icon.
function hat(){
 const crown='M-81 -13C-110 -28 -95 -48 -76 -51Q-4 -88 74 -54C108 -40 103 -23 85 -14L76 8Q1 -3 -76 13Z'
 return P(crown,deep,6)+P('M-89 -32Q-36 -60 18 -56Q69 -51 84 -39Q59 -65 3 -67Q-62 -67 -89 -32',blue)+
  P('M-83 -11Q-20 -24 85 -17L77 6L-74 13Z',ink)+
  P('M-74 3Q-3 -9 74 1Q54 20 24 19Q-18 20 -83 27Q-95 22 -74 3Z',ink,6)+
  L('M-75 19Q-42 12 7 12',3.5,blue)+
  L('M-72 4Q-23 -9 12 -5Q54 -5 78 -1',6,gold)+
  mirror(C(75,0,7,gold,3.5)+C(74,-2,2,foam))+
  T(1,-26,C(0,0,26,ink)+anchor(gold,5.8),.96)
}
function face(mood='Idle'){
 const faceShape='M-106 -22Q-109 -67 -111 -105Q-111 -127 -94 -118Q-64 -107 -40 -78Q0 -89 40 -78Q69 -109 100 -116Q112 -118 110 -99L103 -23Q118 -8 120 13L132 23L119 31L125 43L105 47C73 91 -83 92 -108 45L-127 43L-119 32L-132 23L-120 12Q-118 -9 -106 -22Z'
 const smile=['Cute','BigHappy','Happy','Hero'].includes(mood)
 const stern=['Hero','Strict'].includes(mood)
 let eyes=''
 for(const side of [-1,1]){
  let eye=E(51,7,14.5,21,ink)+P('M40 15Q50 21 62 14Q59 27 50 26Q43 25 40 15',brass)+C(46,-1,5,white)
  if(mood==='BigHappy'||mood==='Happy'||(mood==='Cute'&&side===1))
   eye=L(mood==='BigHappy'?'M64 -6L39 6L64 13':'M36 11Q48 -11 66 6',8)
  if(mood==='Sleep')eye=L('M34 3Q49 20 67 3',7)
  if(mood==='Worried')eye+=P('M46 19Q55 15 64 19Q75 37 62 40Q49 42 46 19Z','#85d2eb',3)+L('M31 -26Q41 -14 62 -21',6)
  if(stern)eye+=L('M32 -8Q49 -9 67 -22',7)
  if(mood==='Surprised')eye=C(50,6,17,ink)+C(45,0,5,white)+L('M37 -25Q48 -31 60 -26',5)
  eyes+=G('scale('+side+' 1)',eye)
 }
 const mouth=smile?P('M-19 29Q-3 30 0 24Q4 30 19 29Q17 55 0 55Q-15 54 -19 29Z',wine,5)+P('M-12 41Q1 32 13 40Q0 63 -12 41',red)
 :mood==='Worried'?L('M-14 43Q0 28 14 43',5)
 :mood==='Surprised'||mood==='Sleep'?E(0,39,9,12,wine,5)
 :mood==='Strict'?L('M-10 34L0 29L11 34',5):''
 return P(faceShape,foam,6)+
  mirror(P('M106 -98Q111 -118 95 -112Q65 -100 39 -75L75 -48Q80 -60 102 -41Z',peach)+
    P('M96 -93Q98 -70 94 -47L67 -72Z','#f47a57')+
    L('M59 -63Q86 -50 96 -32',4.5)+
    P('M111 21L96 22L111 13Z M106 34L86 30L104 26Z',peach))+
  P('M-110 41Q-4 92 107 41Q77 79 -2 79Q-88 78 -110 41','#f7d3a0')+
  P('M-39 -72L39 -80Q39 -37 25 -27L19 -50L5 -23Q1 -15 -3 -23L-15 -49L-20 -28Q-36 -35 -39 -72Z','#f79a46')+
  P(faceShape,none,6)+
  mirror(E(79,27,14,7,'#ffae86')+L('M99 29L143 20M98 37L137 46',4.7))+
  eyes+mouth+
  (!['Worried','Surprised','Sleep','Strict'].includes(mood)?L('M-22 23Q-18 39 0 24Q18 39 22 23',5):'')+
  P('M-8 14Q-9 9 0 9Q10 9 8 14L2 20Q0 22 -3 19Z',ink)+
  T(-6,-87,hat(),1,-9)
}
function scarf(tail=false){
 return (tail?P('M35 78C105 23 123 57 164 42C197 30 220 -6 260 1L237 27L260 39C194 31 214 93 135 78L179 102Q118 116 69 86Z',red,6)+
  P('M85 77Q136 57 161 63Q201 67 220 35Q198 84 135 75L170 102Q122 107 85 77Z',wine)+
  L('M191 32Q227 6 243 8',5,'#ff9162'):'')+
  P('M-83 52Q-15 79 79 52L87 78Q10 119 -75 84Z',red,6)+
  P('M-56 80Q-8 94 46 77Q11 103 -56 80',wine)+
  P('M41 70Q60 53 76 69Q88 91 65 96Q46 99 41 70Z',red,5)
}
function paw(x,y,rotation=0,up=false){
 return T(x,y,E(0,0,29,24,foam,6)+P('M-24 5Q-5 22 24 5Q14 22 0 21Q-19 19 -24 5','#f5ca9c')+
  (up?E(0,6,12,8,'#fc8a74')+[-1,0,1].map(i=>C(i*12,-9+Math.abs(i)*4,4,red)).join(''):L('M-10 11L-9 20M6 12L6 21',3.8)),1,rotation)
}
function portrait(mood){
 let happy=mood==='BigHappy', y=happy?44:83
 return T(150,167,
  P('M-7 71L12 102L37 119L40 97L67 103L54 66Z',red,5)+
  P('M65 65Q101 49 126 72L110 78L117 97L64 83Z',red,5)+
  scarf()+face(mood)+paw(-82,y,18,happy)+paw(82,y,-18,happy),.97)
}
module.exports={face,scarf,paw,portrait}
