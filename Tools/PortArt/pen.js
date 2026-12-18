// Common drawing primitives. All coordinates are SVG design units, Y points down.
const ink='#17354a', deep='#254860', blue='#327490', sea='#3a9fa6', foam='#fff9e7',
  sand='#ffdda1', gold='#ffca54', brass='#d88837', rust='#9e5131',
  red='#ed5741', wine='#b73536', peach='#ff9b56', white='#fffdf3', none='none'
const paint=(fill,sw,stroke)=>' fill="'+fill+'" stroke="'+(sw?stroke:none)+'" stroke-width="'+sw+'"'
const P=(d,f=none,w=0,s=ink)=>'<path d="'+d+'"'+paint(f,w,s)+'/>'
const L=(d,w=4,s=ink)=>P(d,none,w,s)
const E=(x,y,rx,ry,f,w=0,s=ink)=>'<ellipse cx="'+x+'" cy="'+y+'" rx="'+rx+'" ry="'+ry+'"'+paint(f,w,s)+'/>'
const C=(x,y,r,f,w=0,s=ink)=>E(x,y,r,r,f,w,s)
const R=(x,y,width,height,r,f,w=0,s=ink)=>'<rect x="'+x+'" y="'+y+'" width="'+width+'" height="'+height+'" rx="'+r+'"'+paint(f,w,s)+'/>'
const G=(tr,draw,extra='')=>'<g transform="'+tr+'" '+extra+'>'+draw+'</g>'
const T=(x,y,draw,scale=1,angle=0,sy=scale)=>G('translate('+x+' '+y+') rotate('+angle+') scale('+scale+' '+sy+')',draw)
const group=(name,art)=>'<g id="'+name+'">'+art+'</g>'
const repeat=(n,fn)=>Array.from({length:n},(_,i)=>fn(i)).join('')
const mirror=shape=>shape+G('scale(-1 1)',shape)
const turn=(n,shape)=>repeat(n,i=>G('rotate('+i*360/n+')',shape))
const grad=(id,a,b)=>'<defs><linearGradient id="'+id+'" x2="0" y2="1"><stop stop-color="'+a+'"/><stop offset="1" stop-color="'+b+'"/></linearGradient></defs>'
const xml=(w,h,art)=>'<svg xmlns="http://www.w3.org/2000/svg" width="'+w+'" height="'+h+'" viewBox="0 0 '+w+' '+h+'" stroke-linecap="round" stroke-linejoin="round">'+art+'</svg>'
const sparkle=(x,y,s,c=foam)=>T(x,y,P('M0 -13 Q1 -2 10 0 Q1 1 0 13 Q-2 2 -10 0 Q-1 -2 0 -13Z',c),s)
function anchor(c=gold,w=5){
 return C(0,-16,5.4,none,w,c)+L('M0 -10V19 M-11 -5H11 M-19 4Q-18 15 0 20Q18 15 19 4 M-23 10L-19 4L-12 8 M12 8L19 4L23 10',w,c)
}
module.exports={ink,deep,blue,sea,foam,sand,gold,brass,rust,red,wine,peach,white,none,P,L,E,C,R,G,T,group,repeat,mirror,turn,grad,xml,sparkle,anchor}
