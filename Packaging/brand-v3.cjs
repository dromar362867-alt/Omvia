// Regenerate the Omvia identity with @resvg/resvg-js 2.6.2 installed in Packaging/work/brand.
const {Resvg}=require('./work/brand/node_modules/@resvg/resvg-js')
const fs=require('node:fs')
const dir='Brand-V3/'
fs.mkdirSync(dir,{recursive:true})
const defs=`<defs>
<linearGradient id="glass" x2=".2" y2="1"><stop stop-color="#FFFFFF"/><stop offset=".58" stop-color="#F5F7F9"/><stop offset="1" stop-color="#DBE1E7"/></linearGradient>
<linearGradient id="rim" x2="0" y2="1"><stop stop-color="#fff"/><stop offset="1" stop-color="#BAC3CD"/></linearGradient>
<linearGradient id="a" x1=".1" y1=".04" x2=".76" y2=".98"><stop stop-color="#3ec3d4"/><stop offset=".25" stop-color="#c4edf2"/><stop offset=".55" stop-color="#b0cbdc"/><stop offset=".83" stop-color="#698ba2"/><stop offset="1" stop-color="#38546f"/></linearGradient>
<linearGradient id="b" x1=".05" y1=".05" x2=".89" y2="1"><stop stop-color="#ff9352"/><stop offset=".22" stop-color="#ffdec2"/><stop offset=".5" stop-color="#e2cfc5"/><stop offset=".85" stop-color="#9d8b8e"/><stop offset="1" stop-color="#625765"/></linearGradient>
<linearGradient id="lens" gradientUnits="userSpaceOnUse" x1="68" y1="51" x2="58" y2="110"><stop stop-color="#ffffff"/><stop offset=".44" stop-color="#dfecf4"/><stop offset=".86" stop-color="#9eacbf"/><stop offset="1" stop-color="#6b798e"/></linearGradient>
<linearGradient id="edge" x1=".15" y1="0" x2=".76" y2=".96"><stop stop-color="#ffffff" stop-opacity=".88"/><stop offset=".68" stop-color="#fff" stop-opacity=".06"/><stop offset="1" stop-color="#fff" stop-opacity=".62"/></linearGradient><clipPath id="overlap"><path d="M 64 110 C 31 110 11 81 12 34 C 12 23 18 20 28 24 C 62 37 82 69 77 94 Q 75 110 64 110 Z"/></clipPath></defs>`
const svg=(width,height,body)=>`<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${width} ${height}" role="img" aria-label="Omvia">${defs}${body}</svg>\n`
const group=(x,y,k,body)=>`<g transform="translate(${x} ${y}) scale(${k})">${body}</g>`
const wing='M 64 110 C 31 110 11 81 12 34 C 12 23 18 20 28 24 C 62 37 82 69 77 94 Q 75 110 64 110 Z'
const side=(id,small)=>`<path d="${wing}" fill="url(#${id})"/>${small?'':'<path d="M 64 110 C 31 110 11 81 12 34 C 12 23 18 20 28 24 C 20 22 14 26 15 35 C 18 75 33 102 64 110" fill="url(#edge)" opacity=".68"/>'}`
const mark=small=>side('a',small)+'<g transform="translate(128 0) scale(-1 1)">'+side('b',small)+'</g><g clip-path="url(#overlap)"><path transform="translate(128 0) scale(-1 1)" fill="url(#lens)" d="'+wing+'"/></g>'
const icon=small=>`<path d="M64 2 C91 2 105 2 115 13 S126 37 126 64 S126 105 115 115 S91 126 64 126 S23 126 13 115 S2 91 2 64 S2 23 13 13 S37 2 64 2Z" fill="url(#glass)" stroke="url(#rim)" stroke-width="1.3"/>${group(7.68,5.92,.88,mark(small))}`
const word=ink=>`<g fill="none" stroke="${ink}" stroke-width="8" stroke-linecap="round" stroke-linejoin="round">
<path d="M40 10 C-2 10 -2 78 40 78 C82 78 82 10 40 10 Z"/>
<path d="M91 31V77 M91 50 C91 24 126 22 126 48 V77 M126 50 C126 24 161 22 161 48 V77"/>
<path d="M177 31 L197 77 H200 L220 31 M237 31 V77"/>
<path d="M302 31V77 M302 54 C302 22 258 22 258 54 C258 86 302 86 302 54 Z"/>
</g><circle cx="237" cy="12" r="5" fill="${ink}"/>`
const lock=(ink)=>group(-10,-6.4,1.1,mark(false))+group(133,20,1,word(ink))
const png=(src,w)=>new Resvg(src,{fitTo:{mode:'width',value:w}}).render().asPng()
function asset(file,src,w){
  fs.writeFileSync(dir+file+'.svg',src)
  fs.writeFileSync(dir+file+'.png',png(src,w))
}
asset('Omvia',svg(448,128,lock('#202328')),1872)
asset('Omvia-light',svg(448,128,lock('#F8FAFF')),1872)
asset('Omvia-icon',svg(128,128,icon(false)),1024)
asset('Omvia-symbol',svg(128,128,mark(false)),1024)
const sizes=[16,20,24,32,40,48,64,96,128,256]
const header=Buffer.alloc(6+16*sizes.length)
header.writeUInt16LE(1,2);header.writeUInt16LE(sizes.length,4)
let offset=header.length
const frames=sizes.map((size,i)=>{
  const buffer=png(svg(128,128,icon(size<=32)),size)
  const at=6+16*i
  header[at]=header[at+1]=size%256
  header.writeUInt16LE(1,at+4);header.writeUInt16LE(32,at+6)
  header.writeUInt32LE(buffer.length,at+8);header.writeUInt32LE(offset,at+12)
  offset+=buffer.length
  return buffer
})
fs.writeFileSync(dir+'Omvia.ico',Buffer.concat([header,...frames]))
const preview=svg(1024,620,`<rect width="1024" height="620" fill="#f5f6f8"/>${group(165,99,1.55,lock('#17191d'))}<rect y="392" width="1024" height="228" fill="#141519"/>${group(94,430,1.19,icon(false))}${group(347,447,.92,lock('#FAFBFC'))}${group(852,474,.50,icon(false))}`)
fs.writeFileSync(dir+'Preview.png',png(preview,1024))


// Inno Setup needs Windows bitmaps. Render the same vector symbol at double size.
function wizard(width,height,size,file){
  const source=svg(width,height,'<rect width="100%" height="100%" fill="white"/>'+group((width-size)/2,(height-size)/2,size/128,mark(false)))
  const rgba=new Resvg(source).render().pixels
  const stride=(width*3+3)&~3
  const bmp=Buffer.alloc(54+height*stride)
  bmp.write('BM');bmp.writeUInt32LE(bmp.length,2);bmp.writeUInt32LE(54,10)
  bmp.writeUInt32LE(40,14);bmp.writeUInt32LE(width,18);bmp.writeUInt32LE(height,22)
  bmp.writeUInt16LE(1,26);bmp.writeUInt16LE(24,28)
  for(let y=0;y<height;y++)for(let x=0;x<width;x++){
    const i=4*(y*width+x), j=54+stride*(height-y-1)+3*x
    bmp[j]=rgba[i+2];bmp[j+1]=rgba[i+1];bmp[j+2]=rgba[i]
  }
  fs.writeFileSync('Packaging/Omvia-'+file+'.bmp',bmp)
}
wizard(328,628,286,'large')
wizard(110,110,108,'small')
