const {ink,deep,blue,sea,foam,sand,gold,brass,rust,red,wine,peach,white,none,P,L,E,C,R,G,T,group,repeat,mirror,turn,grad,xml,sparkle,anchor}=require('./pen')

// Geometry is centered at (0,0). Do not depend on glints or labels for tier changes.
const green='#a5cd53',leaf='#529550',mint='#e2ef9a',cyan='#84e8eb',ice='#399ace',plum='#754e98',mauve='#bc91ed'
function star(){
 const shape='M-7 -39Q0 -53 7 -39L17 -17L40 -14Q54 -12 43 0L24 15L28 38Q29 51 16 43L0 32L-17 43Q-31 49 -28 35L-24 14L-43 -2Q-53 -12 -39 -15L-16 -17Z'
 return P(shape,gold,5.5)+P('M-23 12L-2 24L20 9L42 -7L21 15L25 41L0 27L-25 41Z','#f29839')+
  L('M-33 -6L-10 -10L-2 -29',6,'#ffed9c')+
  C(0,3,7,brass)+turn(5,C(0,-18,3.6,brass))
}
function conch(){
 return P('M-18 35Q-43 32 -44 3C-45 -26 -12 -48 21 -40Q43 -35 39 -11Q51 1 39 10Q49 24 25 31Q17 45 -11 40Z',red,5.5)+
 P('M-41 3Q-30 35 -3 23Q16 12 5 -1L36 -9Q46 1 34 9Q42 20 20 28Q9 50 -21 32Q-40 27 -41 3',wine)+
 L('M35 -12C23 -42 -22 -26 -27 -4Q-33 21 -12 22C14 26 23 -10 0 -12Q-14 -12 -14 2Q-12 10 -4 6',5.7,'#712e37')+
 L('M-35 -7Q-25 -28 -3 -31M-14 -11Q-6 -18 5 -17',5,'#ffb38a')+
 L('M23 2L38 9M18 16L24 30M6 25L7 37',4,'#7e333e')
}
function crystal(){
 const outline='M-22 0L-24 -19L1 -46L24 -20L20 -1L39 -10L36 20L0 45L-36 20L-40 -8Z'
 return P(outline,cyan,5.5)+P('M0 -41L-18 -18L0 25L18 -18Z',foam)+
 P('M0 -41L0 31L20 -19Z','#49b9ef')+P('M-19 -14L0 36L-34 -2L-32 17L0 41L32 18L36 -2L7 29L19 -13L0 18Z',ice)+
 L('M-19 -17L0 -5L18 -17M0 -36V-8',3,white)
}
function fish(angry=false){
 const body='M-32 -20L-31 -36L-16 -30Q-11 -34 -8 -33L0 -46L9 -33L17 -29L32 -35L31 -18L38 -7L46 -10L44 10L34 11L31 23L32 34L17 31Q0 43 -17 31L-32 34L-31 21L-36 10L-45 10L-46 -10L-36 -6Z'
 return P(body,green,5)+P('M-31 14Q-3 -2 31 13Q25 34 0 35Q-22 33 -31 14',mint)+
 mirror(E(17,-5,9,11,ink)+C(14,-9,3,white)+C(27,9,3,leaf)+C(12,22,2.5,leaf)+(angry?L('M6 -10L24 -22',5):''))+
 L('M-10 -23L-6 -24',5,mint)+E(0,10,9,8,gold,3.5)+C(0,10,4,rust)
}
function ring(cx,cy,rx,ry){
 return E(cx,cy,rx,ry,gold,4.5)+E(cx,cy,rx*.62,ry*.62,ink)+L('M'+(cx-rx*.42)+' '+(cy-ry*.73)+'l'+(rx*.42)+' -1.2',2.4,sand)
}
function bed(){
 return R(-34,19,68,22,5,deep,4.5)+L('M-26 25H25',3,blue)+mirror(C(25,33,3,gold))
}
function starGun(i){
 const gun=(x,y,r)=>T(x,y,P('M-11 -26H11L16 0H-16Z',brass,4)+L('M-5 -19L-7 -6',4,gold)+ring(0,0,16,15),r)
 return bed()+P('M-34 13Q-34 -28 0 -27Q34 -27 34 13Z',brass,4.8)+
  (i===1?gun(0,20,1.38):i===2?gun(-18,20,1)+gun(18,20,1):gun(-30,13,.86)+gun(30,13,.86)+gun(0,25,1.13))+
  T(0,-22,star(),.56)
}
function conchGun(i){
 const tube=(x,y,k)=>T(x,y,P('M-36 -10L0 -13V13L-36 11Z',red,4.5)+
 L('M-24 -5H-9',3.5,peach)+ring(0,0,10,15),k)
 return bed()+T(-14,i===1?-6:0,conch(),.72)+
 (i===1?tube(28,-5,1.37):i===2?tube(33,-17,.93)+tube(33,16,.93):
  P('M1 -23L39 -42V36L1 24Z',wine,5)+
  P('M33 -40Q51 -45 45 0Q50 40 33 37Q14 30 19 0Q14 -34 33 -40Z',gold,4.8)+
  E(33,-18,7,12,ink)+E(33,15,7,12,ink)+
  L('M10 -19V21',5,peach))
}
function flake(){
 return turn(6,L('M0 0V-31M-9 -24L0 -15L9 -24',13,ink))+
 turn(6,L('M0 0V-31M-9 -24L0 -15L9 -24',6.5,cyan))+C(0,0,8,white,3,ice)
}
function iceGun(i){
 return bed()+E(0,17,42,17,ice,4.5)+E(0,9,42,17,cyan,4)+E(0,9,29,10,blue,3)+
 (i===1?mirror(P('M11 6L14 -17L27 -29L35 -12L32 9Z',cyan,4)+P('M24 5L26 -22L31 -13L29 5',white))+P('M-10 11L0 -11L10 11L0 19Z',white,3):
 i===2?mirror(P('M8 9L11 -28L27 -42L37 -27L32 12L22 18Z',cyan,4.5)+P('M12 7L26 -32L20 12Z',foam)+P('M24 13L33 -24L30 9Z',ice)):
 T(0,-8,flake(),1.02))
}
function wall(i){
 const board=P('M19 28V-18L32 -36L45 -18V30Z','#7299a5',4)+L('M33 -22V20',5,cyan)
 return bed()+T(0,i===1?-4:-1,fish(true),.68)+
 (i===1?mirror(R(13,2,32,30,8,'#d49345',4.7)+L('M19 11H38',4,sand)):
  i===2?mirror(board):
  P('M-37 -9V-26L-23 -34L0 -45L24 -34L37 -25V-9L0 -16Z',blue,4.5)+
  P('M-44 6L-20 10L0 2L21 10L44 6V25L0 43L-44 25Z',blue,5)+
  P('M0 7L18 14L12 27L0 38L-12 27L-18 14Z',gold,4)+
  L('M0 -36V-20M-34 16L-23 20M34 16L23 20',4,sand))
}
function chest(i){
 let trim=i===0?'#d3baeb':gold
 return (i===1?R(-19,-41,38,31,10,brass,5)+R(-10,-34,20,11,3,ink):'')+
  R(-38,-3,76,39,5,plum,5)+
  P(i>=2?'M-41 3Q-42 -39 0 -39Q42 -39 41 3Z':'M-41 2V-13Q-41 -30 -25 -30H25Q41 -30 41 -13V2Z',mauve,5)+
  mirror(L(i<2?'M29 -24V31':'M23 -30L32 30',i===0?6:9,trim))+
  (i===3?R(-43,23,86,17,4,brass,4.5)+L('M-34 30H33',3,gold):'')+
  R(-43,-2,86,10,3,trim,4)+
  (i<2?R(-11,-6,22,25,5,gold,4)+L('M0 4V10',6):
   i===2?C(0,1,18,gold,4)+C(0,1,10,deep)+C(-3,-2,3,foam):
   C(0,-3,25,gold,4.5)+C(0,-3,19,deep)+T(0,-3,P('M0 -19L8 0L0 19L-8 0Z',foam)+P('M0 -19L8 0H-8Z',red),1,28))
}
function piece(name){
 const i=Number(name.slice(-1))
 switch(name.slice(0,-1)){
  case 'Star':return i?starGun(i):star()
  case 'Conch':return i?conchGun(i):conch()
  case 'Ice':return i?iceGun(i):crystal()
  case 'Puffer':return i?wall(i):fish()
  case 'Chest':return chest(i)
  default:throw Error(name)
 }
}
module.exports={piece,star,conch,crystal,fish,ring,bed,starGun,conchGun,flake,wall,chest}
