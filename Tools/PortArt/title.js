const {ink,deep,blue,sea,foam,sand,gold,brass,rust,red,wine,peach,white,none,P,L,E,C,R,G,T,group,repeat,mirror,turn,grad,xml,sparkle,anchor}=require('./pen')

// Four custom glyphs, 120 x 112 units per em. Keep outlines joined where strokes meet.
const glyphs=[
 ['M8 34H29V83H8ZM8 86V32M43 23H107M59 9V34M92 8V33M46 47H105V100H46ZM46 75H104M76 49V99',-4,5],
 ['M52 7L63 15M12 42L14 24H106L103 42M12 53H108M77 40V91Q77 104 57 99M28 70L41 83',3,-3],
 ['M23 10Q28 77 5 98M7 36L5 53M28 49L44 30M26 74L44 91M52 21H111M86 23V91Q86 104 64 99',-4,2],
 ['M19 17V81M5 43H34M6 90L34 76M48 22H109M61 9V30M96 8V30M40 61Q59 53 77 35Q90 50 113 58M62 60H93M51 76H102V102H51Z',4,5]
]
function title(){
 function letters(c,w,dy){
  return glyphs.map(([strokes,a,y],i)=>T(83+i*123,92+y+dy,G('translate(-58 -53)',L(strokes,w,c)),1,a)).join('')
 }
 const ears=P('M33 60Q23 7 34 9L77 34L104 6Q115 2 114 55Z',ink,9,foam)+
  P('M39 38L36 19L59 36M88 39L105 17L106 42',peach)
 return ears+letters(ink,34,7)+letters(foam,31,0)+letters(ink,16,0)+
  T(254,172,L('M-148 0Q-133 -11 -117 -3T-87 -3T-57 -3T-27 -3M27 -3Q43 -11 57 -3T87 -3T117 -3T148 0',6,ink)+sparkle(0,0,1.45,red))+
  T(10,74,L('M-5 -6L3 1M-7 12L1 12',5,red))
}
module.exports=title
