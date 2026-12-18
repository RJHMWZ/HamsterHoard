// Offline vector export. The editor only needs the PNGs and their stable Unity IDs.
const fs=require('node:fs'),path=require('node:path')
const {Resvg}=require('@resvg/resvg-js')
const {T,group,xml}=require('./pen')
const {cover,app}=require('./cover')
const title=require('./title')
const {portrait}=require('./captain')
const {background,port}=require('./coast')
const {lagoon,rail,wake}=require('./pool')
const {piece}=require('./pieces')
const enemies=require('./shoal')
const {marks,heart}=require('./marks')
const project=path.resolve(__dirname,'../..')
const out=path.join(project,'Builds/HarborArt')
const art=path.join(project,'Assets/HamsterHoard/Art/Port')
fs.mkdirSync(out,{recursive:true})
const install=process.argv.includes('--install')
function make(name,w,h,paths,pixels=w) {
 const svg=xml(w,h,paths)
 const png=new Resvg(svg,{font:{loadSystemFonts:false},fitTo:{mode:'width',value:pixels}}).render()
 fs.writeFileSync(path.join(out,name+'.svg'),svg.replace(/></g,'>\n<'))
 fs.writeFileSync(path.join(out,name+'.png'),png.asPng())
 if(install){
  const target=path.join(art,name==='HeartIcon'?'../HeartIcon.png':name+'.png')
  if(!fs.existsSync(target+'.meta'))throw Error('Missing import settings for '+name)
  fs.copyFileSync(path.join(out,name+'.png'),target)
 }
 console.log(name,png.width,png.height)
}
// Reuse Unity's irregular rectangles. Sprite names, IDs, pivots and scale stay stable.
function atlas(name,w,h,draw){
 const meta=fs.readFileSync(path.join(art,name+'.png.meta'),'utf8')
 const rects=[...meta.matchAll(/name: (\w+)\s+rect:\s+serializedVersion: 2\s+x: (\d+)\s+y: (\d+)\s+width: (\d+)\s+height: (\d+)/g)]
 if(rects.length!==({Captain:13,Tide:20,Insignia:19})[name])throw Error('Unexpected slice count for '+name)
 make(name,w,h,rects.map(([,id,...values])=>{
  const [x,y,width,height]=values.map(Number)
  return group(id,T(x,h-y-height,draw(id,width,height)))
 }).join(''))
}
make('Beacon',600,3200/3,cover(),1152)
make('Wordmark',544,204,T(11,5,title()),1632)
make('HighSea',600,3200/3,background(),1152)
make('AppIcon',320,320,app(),1024)
make('Lagoon',1080,1045,lagoon())
make('Rail',576,549,rail(),1152)
make('Wake',100,100,wake(false),128)
make('Surge',100,100,wake(true),128)
make('HeartIcon',99,89,T(49.5,43,heart,.96))
atlas('Tide',1122,1402,(id,w,h)=>{
 const span=/^Chest/.test(id)?86:/^Puffer/.test(id)?94:100
 const scale=Math.min((w-14)/100,(h-15)/span)
 return T(w/2,h/2+1,piece(id),scale)
})
atlas('Captain',1254,1254,(id,w,h)=>{
 if(id==='Port')return T(6,1,port(),(w-12)/600)
 if(id.startsWith('Captain_'))return T(6,5,portrait(id.slice(8)))
 const tall={Ink:85,Squid:99,ReefTurtle:79,Crab:74}
 return T(w/2,h/2,enemies[id](),Math.min((w-18)/104,(h-18)/tall[id]))
})
atlas('Insignia',1024,1280,(id,w,h)=>T(w/2,h/2,marks[id],2.27))
