const {ink,deep,blue,sea,foam,sand,gold,brass,rust,red,wine,peach,white,none,P,L,E,C,R,G,T,group,repeat,mirror,turn,grad,xml,sparkle,anchor}=require('./pen')

const {star,conch,ring,flake,fish}=require('./pieces')
const {lighthouse}=require('./coast')
function pennant(){
 return L('M3 -42V22',5)+P('M5 -41L29 -36L5 -29Z',red,4)+
  P('M-4 -35Q-28 -25 -39 9L-3 4Z',foam,4.8)+
  P('M12 -23L36 5L12 5Z',gold,4)+
  P('M-42 14H44L30 33H-25Z',red,5)+
  L('M-33 20H32',3.5,sand)+L('M-38 38Q-28 31 -18 38T2 38T22 38T42 38',5,blue)
}
function ticket(){
 const card=R(-24,-32,48,64,7,foam,5)+L('M-12 -19H11',5,brass)+T(0,8,anchor(red,6),.66)
 return T(-12,0,card,1,-13)+T(11,0,card,1,15)
}
function repair(){
 return T(-10,41,lighthouse(),.38)+T(12,12,P('M-6 32L-6 -5Q-26 -24 -9 -33V-20H6V-33Q27 -24 7 -5L7 32Z','#8db7c0',4.8)+C(0,24,3,ink),1,38)
}
function ammo(){
 return T(-17,-10,R(-12,-23,24,44,12,gold,5),1,-23)+T(12,-13,R(-13,-26,26,47,12,red,5),1,13)+R(-40,-7,80,44,5,deep,5)+L('M-30 1H28',4,blue)+T(0,17,anchor(gold),.67)
}
const plank=R(-13,-46,26,91,5,'#e7a355',4.5)+L('M-5 -39V36',3,sand)+C(5,35,3.5,ink)+C(5,-36,3.5,ink)
const tie=R(-23,-5,46,10,4,foam,3.5)
const perks={
 Sail:pennant(),
 Salvo:T(-15,-1,L('M0 -18V19',29)+L('M0 -16V20',21,brass)+ring(0,17,17,14),1,23)+
  T(15,-1,L('M0 -18V19',29)+L('M0 -16V20',21,brass)+ring(0,17,17,14),1,-23)+T(0,-15,star(),.53),
 Burst:T(-10,-5,conch(),.82)+T(13,5,ring(0,0,23,29),1,26)+sparkle(33,-22,.9,brass),
 Cold:P('M-39 30Q-32 -30 8 -35Q36 -38 33 -4Q17 -23 12 -5Q6 21 36 29Z','#5bbcd3',4.6)+T(0,5,flake(),.92,-8),
 Spines:T(0,-5,fish(true),.79)+P('M-41 -28L-24 7L0 2L24 7L41 -28L38 16L0 42L-38 16Z',blue,4.5)+P('M-13 13H13L0 32Z',gold,3),
 Repair:repair(), Tickets:ticket(), Ammo:ammo(),
 Braces:T(0,0,plank,1,-41)+T(0,0,plank,1,41)+T(0,-6,tie)+T(0,4,tie)+T(0,0,tie,1,75)
}
const book=R(-34,-39,65,78,7,red,5)+R(-31,24,62,14,5,foam,4)+L('M-19 -37V22',4,wine)+T(5,-5,anchor(foam,5.5),.82)+P('M9 29H23V45L16 41L9 45Z',gold,3.5)
const guide=P('M0 -25Q-18 -37 -43 -30V29Q-18 23 0 35Q17 24 43 29V-30Q19 -36 0 -25Z',foam,5)+L('M0 -23V33M-33 -16L-13 -13M-33 -4L-13 -1M-33 8L-20 10',4)+T(21,0,star(),.36,15)
const helm=turn(8,L('M0 -44V-11',7)+L('M0 -43V-28',3,brass))+C(0,0,30,none,12)+C(0,0,30,none,6,gold)+C(0,0,11,gold,5)
const exit=R(-32,-37,44,73,4,foam,5)+P('M-36 -32L-6 -43V27L-36 40Z','#71c8c4',5)+C(-15,-4,3.4,ink)+L('M10 0H42M27 -15L42 0L27 15',9)
const padlock=R(-21,-39,42,51,18,none,11)+R(-35,-7,70,50,9,gold,7)+L('M0 10V24',9)
const heart=P('M0 38C-12 32 -44 9 -44 -12C-44 -36 -13 -44 0 -24C13 -44 44 -36 44 -12Q44 10 0 38Z',red,6)+L('M-31 -12Q-30 -23 -19 -22',6,sand)
// The forecast has less room than the battlefield. Use head silhouettes and large eyes.
function scout(shape,color){
 return P(shape,color,5,foam)+E(0,7,32,22,'#312e51')+
   mirror(P('M4 7L26 -4Q28 15 16 17Q7 16 4 7Z',gold))
}
const marks={...perks,Logbook:book,FieldGuide:guide,Helm:helm,Leave:exit,Lock:padlock,Start:C(0,0,41,ink)+anchor(gold,5.5),
 ScoutInk:scout('M-42 29C-28 7 -45 -18 -15 -34Q-1 -43 23 -36L10 -25Q32 -22 36 4L43 30Q0 44 -42 29Z','#9259ba'),
 ScoutSquid:scout('M0 -42L45 -10L34 1L39 34L18 27L0 39L-18 27L-39 34L-34 1L-45 -10Z','#cb85da'),
 ScoutTurtle:scout('M-44 6L-36 -25L-15 -19L0 -40L15 -19L36 -25L44 6L21 35H-21Z','#46bba1'),
 ScoutCrab:scout('M-45 -33L-21 -15L0 -29L21 -15L45 -33L38 16L21 34H-21L-38 16Z',red)}
module.exports={marks,heart}
