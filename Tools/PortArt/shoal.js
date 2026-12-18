const {ink,deep,blue,sea,foam,sand,gold,brass,rust,red,wine,peach,white,none,P,L,E,C,R,G,T,group,repeat,mirror,turn,grad,xml,sparkle,anchor}=require('./pen')

// Front-facing enemies share the same wedge of gold around their eyes.
const violet='#9154b7', plum='#463468', dark='#312e51', lilac='#cb95df'
function eyes(x,y,s){
 return T(x,y,mirror(P('M5 9L34 -6Q36 16 22 18Q10 19 5 9Z',gold,4.5,dark)+C(16,9,3.6,dark)),s)
}
function inkling(){
 const body='M-44 33Q-55 31 -42 21C-31 8 -47 -4 -34 -25C-24 -42 -1 -48 23 -35Q11 -33 8 -25C37 -23 30 14 45 22Q55 34 35 34Q30 45 12 37Q0 46 -15 37Q-38 44 -44 33Z'
 return P(body,violet,5,dark)+P('M-37 26Q-26 20 -32 4Q-28 -21 -6 -18C21 -20 31 -9 32 10Q31 22 42 29Q8 19 -9 31Q-22 31 -37 26',plum)+
 L('M-30 -22Q-24 -32 -10 -34',5,lilac)+eyes(-2,0,.83)+L('M-24 33L-32 33M13 31Q21 34 24 32',4,lilac)
}
function squid(){
 return mirror(P('M-7 11Q6 52 22 38Q12 35 17 16Q23 45 40 32Q50 24 43 18Q38 12 34 20Q45 28 37 28Q30 30 29 3Z',violet,4.5))+
 P('M-32 0L-44 -6Q-44 -18 -5 -42Q2 -46 10 -39L43 -11L32 0Q30 24 0 24Q-33 21 -32 0Z',lilac,5)+
 P('M-31 -7Q-19 -22 0 -21Q22 -21 31 -7L27 4H-28Z',violet)+P('M-29 -3Q0 -15 29 -3Q27 22 0 21Q-28 20 -29 -3',plum)+eyes(0,-5,.73)+
 L('M-26 -17L-10 -29',4,foam)+C(8,-26,3,foam)
}
function turtle(){
 return mirror(P('M14 3Q41 -2 47 32Q37 40 19 26L12 23Z','#64c3aa',4)+L('M35 17L38 24',3,sea))+
 P('M-37 7L-39 -22L-25 -18L-10 -26L0 -36L12 -24L26 -18L38 -21L37 5Z',deep,4.5)+
 P('M-13 -21L0 -36L13 -21L0 -13Z','#63869b',4)+
 E(0,8,26,25,'#51bfa8',4.5)+P('M-21 16Q0 25 21 16Q7 41 -10 28Z',sand)+
 P('M-37 11Q-5 -13 37 11L41 3Q2 -26 -41 3Z','#7198a5',4)+eyes(0,1,.64)
}
function crab(){
 return mirror(P('M14 2L34 11L43 28L19 20L20 31L10 20Z',wine,3.5))+
 P('M-26 3L-13 -15L-7 -11L0 -24L8 -11L17 -15L28 4L19 21Q0 34 -19 21Z',red,4)+
 P('M-16 17Q-4 10 0 18Q5 9 17 17Q5 31 -13 22Z',foam)+eyes(0,0,.61)+
 mirror(P('M27 12Q11 -11 30 -27L32 -13L43 -24Q58 -2 38 12L36 19L29 18Z',red,4)+L('M39 2Q46 -3 44 -10',3,peach))
}
module.exports={Ink:inkling,Squid:squid,ReefTurtle:turtle,Crab:crab}
