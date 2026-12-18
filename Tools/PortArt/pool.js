const {ink,deep,blue,sea,foam,sand,gold,brass,rust,red,wine,peach,white,none,P,L,E,C,R,G,T,group,repeat,mirror,turn,grad,xml,sparkle,anchor}=require('./pen')

// One continuous pool. The grid spacing follows the existing cell boundaries.
function lagoon(){
 const X=[9,142,274,407,539.5,672,805,937,1071],Y=[14,148,280,409,539,669,797,923,1036]
 return grad('depth','#60b4b8','#368398')+R(0,0,1080,1045,0,'url(#depth)')+
  P('M0 95Q203 132 399 78T793 91T1100 52V136Q858 152 756 130T385 138T0 175Z M0 621Q161 649 423 615T730 603T1099 644V711Q899 663 714 666T293 703T0 678Z','#b6eddf21')+
  repeat(28,i=>{
   let x=(i*337)%1040,y=(i*83)%978+32
   return T(x,y,L('M0 0h38M-7 10h12',5,'#e2fff525'))
  })+
  X.map(x=>L('M'+x+' 14V1036',2.6,'#12486566')).join('')+
  Y.map(y=>L('M9 '+y+'H1071',2.6,'#12486566')).join('')+
  X.map(x=>Y.map(y=>T(x,y,C(0,0,3.6,'#97ddce'))).join('')).join('')
}
function rail(){
 const corner=P('M3 42V18Q3 3 17 3H42V15H24Q16 15 16 23V42Z',gold,3)+C(11,11,3,ink)
 const bar=R(2,0,14,34,3,gold,3)+L('M5 9H13M5 23H13',2.5,rust)
 return R(8,8,560,533,10,none,16,ink)+R(9,9,558,531,9,none,9,'#bb7950')+
  R(8,8,560,533,9,none,3,sand)+corner+T(576,0,corner,-1,0,1)+
  T(0,549,corner,1,0,-1)+T(576,549,corner,-1,0,-1)+
  [124,257,390].map(y=>T(0,y,bar)+T(576,y,bar,-1,0,1)).join('')+
  T(130,549,bar,1,-90)+T(411,549,bar,1,-90)
}
function wake(open){
 return repeat(2,i=>T(50,24+i*35,P('M-39 10L0 -13L39 10L33 22L0 5L-33 22Z',open?gold:foam,5)))
}
module.exports={lagoon,rail,wake}
