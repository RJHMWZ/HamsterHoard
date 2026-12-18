const {ink,deep,blue,sea,foam,sand,gold,brass,rust,red,wine,peach,white,none,P,L,E,C,R,G,T,group,repeat,mirror,turn,grad,xml,sparkle,anchor}=require('./pen')

// A flat cut-paper coast. The same lighthouse sits on both horizons.
function gull(x,y,k=1,a=0,c=ink){
 return T(x,y,P('M-25 -6Q-10 -8 0 2Q10 -11 29 -8Q8 -4 1 10Q-7 -1 -25 -6',c),k,a)
}
function cloud(x,y,k=1){
 return T(x,y,P('M-122 0Q-128 -8 -103 -8H-79C-91 -35 -54 -45 -42 -34C-35 -92 45 -91 51 -43Q88 -54 89 -16L119 -14Q140 -6 132 0Z',foam)+
  R(-161,8,69,6,3,foam)+R(50,7,46,5,2,foam),k)
}
function sky(h,sunX,sunY){
 return grad('sky','#75cad7','#ffe7b4')+R(0,0,600,h,0,'url(#sky)')+
 C(sunX,sunY,h*.192,'#ffcf6a')+C(sunX,sunY,h*.166,'#ffe39b')
}
function lighthouse(){
 const shaft='M-20 -132H20L35 -2H-35Z'
 return P(shaft,foam,4.5)+P('M-24 -101H24L28 -66H-28ZM-31 -36H31L35 -3H-35Z',red)+
  P('M13 -130H21L35 -3L12 -3Z','#17354a29')+P(shaft,none,4)+
  R(-11,-34,22,32,9,deep,3)+C(4,-17,2,gold)+
  R(-5,-94,10,18,5,ink)+R(-6,-60,12,16,5,ink)+
  R(-39,-7,78,9,2,deep,4)+
  L('M-33 -138V-157H33V-138 M-25 -156V-140M25 -156V-140',3.5)+
  R(-19,-177,38,38,2,gold,4)+P('M-16 -151L-4 -174H11L-4 -143H-16Z',foam)+
  L('M0 -175V-142',3)+R(-37,-141,74,10,3,deep,4)+
  L('M-27 -138H23',2.5,blue)+L('M0 -199V-226',4)+
  P('M0 -226Q13 -233 29 -223L48 -225Q37 -209 22 -215Q8 -220 0 -213Z',red,3.5)+
  P('M-25 -179Q-23 -192 0 -202Q21 -193 25 -179Z',red,4)+R(-27,-182,54,6,1,deep,3)
}
function surface(horizon){
 return grad('sea','#66cfcb','#105574')+R(0,horizon,600,1070-horizon,0,'url(#sea)')+
 L('M0 '+horizon+'H600',5,foam)+repeat(21,i=>{
  let x=(i*89+10)%610-45,y=horizon+16+((i*37)%410)
  return R(x,y,17+(i%5)*16,3+(i%2)*2,2,'#fff6dc77')
 })
}
function background(){
 return sky(246,132,161)+cloud(-14,136,1.1)+cloud(475,202,1.16)+cloud(74,198,.65)+
 gull(144,117,.46,7,deep)+gull(183,146,.32,-8,deep)+gull(383,132,.36,-15,deep)+
 P('M0 246V213Q55 166 117 237Q201 212 246 246M410 246Q450 213 487 230Q546 186 600 207V246','#72a7a2')+
 surface(246)+
 P('M0 805Q80 780 181 822T424 835T600 806V1067H0Z','#176583')+
 P('M0 870Q122 910 259 873T600 883V1067H0Z','#175570')+
 repeat(11,i=>R((i*107)%650-40,818+(i*39)%228,17+i*3,4,2,'#78c5cb70'))+
 sparkle(54,843,.7)+sparkle(547,824,.5)+sparkle(41,1038,.5)
}
function house(x,y,k,roof){
 const shape=P('M-39 0V-47L0 -82L39 -48V0Z',foam,4)+
   R(17,-82,12,30,1,'#c58858',4)+P('M-51 -44L-5 -90H6L51 -44L43 -35L0 -73L-43 -35Z',roof,4)+
   R(-9,-29,18,29,5,deep)+C(0,-48,8,blue,3.5)+
   mirror(R(18,-31,11,16,2,gold,3))
 return T(x,y,shape,k)
}
function buoy(){
 return C(0,0,20,foam,4)+turn(4,L('M-5 -15H5',10,red))+C(0,0,9,deep,3)
}
function lookout(){
 // Rest the paws on the top rail. Keep the midline clear for the scarf.
 return P('M-60 50L-49 119H49L60 50Z',deep,4)+
  P('M-55 62L-52 79H52L55 62Z',blue)+
  mirror(P('M-57 65L-41 68L-35 112L-48 113Z','#b97144',3.5)+
    L('M-45 75L-43 91',3,sand))+
  R(-66,46,132,18,6,'#ce8345',4)+L('M-60 51H60',4,sand)+
  T(0,89,buoy(),.92,-16)
}
function port(){
 return P('M3 130Q4 93 40 97Q68 44 115 82Q134 37 171 70Q211 49 235 103L391 104Q408 68 444 78Q467 36 516 88Q572 82 594 134Z','#4c9691',3.5)+
  T(454,125,lighthouse(),.606)+house(94,120,.82,red)+house(162,120,.92,blue)+house(211,120,.62,red)+house(389,120,.78,red)+
  P('M410 128L424 104L440 99L462 107L481 98L496 111L528 99L551 111L569 107L594 131Z','#63899b',3)+
  L('M22 112V36M23 41Q77 90 157 33',3.6)+C(22,35,5,gold,2.5)+
  P('M30 48L48 55L34 68Z M70 61L86 61L79 77Z M112 55L128 48L128 66Z',red,2.8)+
  P('M49 56L68 60L54 74Z M90 60L109 56L104 74Z',gold,2.8)+
  T(300,0,lookout())+R(6,117,588,32,6,rust,4)+R(6,112,588,20,5,'#d59153',4)+
  L('M12 116H588',3,sand)+repeat(7,i=>L('M'+(56+80*i)+' 116v13',3))+
  repeat(5,i=>T(24+138*i,109,R(-11,0,22,44,4,'#b7663c',4)+R(-13,6,26,9,3,gold,3.5)+L('M-5 22V36',3.5,sand)))+
  T(95,119,buoy(),1,-12)+
  P('M0 154L15 139L52 133L69 144L88 138L110 154M507 154L530 136L544 140L570 123L596 139L600 154',deep,4)
}
module.exports={sky,cloud,surface,lighthouse,house,buoy,gull,background,port}
