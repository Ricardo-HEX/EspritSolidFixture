/* File decoding stays in this browser worker. Nothing is uploaded. */
importScripts('./vendor/bzip2.js');
let occtPromise;
class Reader {
  constructor(bytes) {this.bytes=bytes;this.v=new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength);this.p=0;}
  u(){const v=this.v.getUint32(this.p,true);this.p+=4;return v;}
  d(){const v=this.v.getFloat64(this.p,true);this.p+=8;if(!Number.isFinite(v))throw Error('Coordenada no válida');return v;}
  vec(){return [this.d(),this.d(),this.d()];}
  count(max=5000000){const n=this.u();if(n>max)throw Error('Malla demasiado grande o formato no compatible');return n;}
  ints(){return Array.from({length:this.count()},()=>this.u());}
  vectors(){return Array.from({length:this.count()},()=>this.vec());}
}
function legacy(bytes) {
  const header=new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength);
  if(header.getUint32(0,true)!==3 || header.getUint32(4,true)!==bytes.length)throw Error('Versión de malla GDML no compatible');
  let pos=header.getUint32(8,true),blocks=[];
  while(pos<bytes.length){
    const size=header.getUint32(pos,true),packed=header.getUint32(pos+4,true);pos+=8;
    if(size>160000000||pos+packed>bytes.length)throw Error('Bloque GDML no válido');
    const raw=bzip2.simple(bzip2.array(bytes.subarray(pos,pos+packed)));
    if(raw.length!==size)throw Error('Bloque GDML incompleto');
    blocks.push(new Reader(Uint8Array.from(raw)));pos+=packed;
  }
  if(blocks.length!==4)throw Error('Estructura GDML no compatible');
  const vertices=blocks[0].vectors(),r=blocks[3],count=r.count(),polygons=[];
  for(let i=0;i<count;i++){
    const indices=r.ints();r.u();const flag=r.bytes[r.p++];if(flag>1)throw Error('Normal GDML no compatible');
    const normal=flag?r.vec():null;const face=r.u();r.u();polygons.push({indices,normal,face});
  }
  if(r.p!==r.bytes.length)throw Error('Datos de caras GDML no reconocidos');
  return {vertices,polygons};
}
async function modern(bytes){
  if(bytes.length<57)throw Error('Malla BS_FaceMesh incompleta');
  const packed=new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).getUint32(45,true);
  const end=49+packed;
  if(end+8!==bytes.length)throw Error('Cierre BS_FaceMesh incompleto o no compatible. Vuelve a exportar el archivo con el visor actualizado.');
  const view=new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength);
  let crc=0xffffffff;for(const byte of bytes.subarray(45,end)){crc^=byte;for(let bit=0;bit<8;bit++)crc=(crc>>>1)^((crc&1)?0xedb88320:0);}
  if(view.getUint32(end,true)!==((crc^0xffffffff)>>>0)||view.getUint32(end+4,true)!==0xffffffff)throw Error('Integridad BS_FaceMesh no válida');
  const stream=new Blob([bytes.subarray(49,49+packed)]).stream().pipeThrough(new DecompressionStream('deflate-raw'));
  const r=new Reader(new Uint8Array(await new Response(stream).arrayBuffer()));
  if(r.bytes.length>160000000)throw Error('Malla demasiado grande');
  r.p=48;const materials=r.count();for(let i=0;i<materials;i++){const size=r.count(1000000);r.p+=size;}
  const indices=r.ints();r.ints();const vertices=r.vectors();r.vectors();const count=r.count(),polygons=[];
  for(let i=0;i<count;i++){
    const normal=r.vec(),length=r.count(),first=r.u();r.u();const face=r.u();r.u();r.u();
    if(first+length>indices.length)throw Error('Índices de cara no válidos');
    polygons.push({normal,indices:indices.slice(first,first+length),face});
  }
  if(r.bytes.length-r.p!==4)throw Error('Variante GDML no compatible');
  return {vertices,polygons};
}
async function step(bytes){
  if(!occtPromise){importScripts('./vendor/occt-import-js.js');occtPromise=occtimportjs({locateFile:p=>'./vendor/'+p});}
  const occt=await occtPromise;
  const result=occt.ReadStepFile(bytes,{linearUnit:'millimeter',linearDeflectionType:'absolute_value',linearDeflection:0.05,angularDeflection:0.15});
  if(!result.success)throw Error('No se ha podido leer el STEP');
  // OCCT may omit MANIFOLD_SOLID_BREP labels. Match an unnamed mesh to a
  // uniquely identified shell by its BREP face count; never guess by color/size.
  const text=new TextDecoder().decode(bytes),shells=new Map();
  for(const m of text.matchAll(/#(\d+)\s*=\s*CLOSED_SHELL\s*\(\s*'(?:''|[^'])*'\s*,\s*\(([^)]*)\)\s*\)/gi))shells.set(m[1],(m[2].match(/#\d+/g)??[]).length);
  const entities=new Map([...text.matchAll(/#(\d+)\s*=\s*([A-Z_]+)\s*\(([\s\S]*?)\)\s*;/gi)].map(m=>[m[1],{type:m[2].toUpperCase(),args:m[3]}]));
  const vertexPoints=shell=>{
    const visited=new Set(),points=[];
    function visit(id){if(visited.has(id))return;visited.add(id);const e=entities.get(id);if(!e)return;
      if(e.type==='VERTEX_POINT'){const ref=e.args.match(/#(\d+)/)?.[1],point=entities.get(ref);const numbers=point?.args.match(/,\s*\(([^)]+)\)/)?.[1]?.split(',').map(Number);if(numbers?.length===3&&numbers.every(Number.isFinite))points.push(numbers);return;}
      if(!/^(CLOSED_SHELL|ADVANCED_FACE|FACE_BOUND|FACE_OUTER_BOUND|EDGE_LOOP|ORIENTED_EDGE|EDGE_CURVE)$/.test(e.type))return;
      for(const ref of e.args.matchAll(/#(\d+)/g))visit(ref[1]);
    }visit(shell);return points;
  };
  const labels=[...text.matchAll(/MANIFOLD_SOLID_BREP\s*\(\s*'((?:''|[^'])*)'\s*,\s*#(\d+)\s*\)/gi)].map(m=>({name:m[1].replace(/''/g,"'"),faces:shells.get(m[2]),points:vertexPoints(m[2])}));
  return result.meshes.map(mesh=>{
    const a=mesh.attributes.position.array,vertices=[];for(let i=0;i<a.length;i+=3)vertices.push(a.slice(i,i+3));
    const polygons=[];const indices=mesh.index.array;
    const normals=mesh.attributes.normal?.array;
    for(let f=0;f<mesh.brep_faces.length;f++)for(let i=mesh.brep_faces[f].first;i<=mesh.brep_faces[f].last;i++){
      const ids=indices.slice(i*3,i*3+3);
      polygons.push({indices:ids,face:f,normal:null,vertexNormals:normals?ids.map(id=>normals.slice(id*3,id*3+3)):null});
    }
    const matches=labels.filter(l=>l.faces===mesh.brep_faces.length);
    const spatial=matches.filter(label=>label.points.length&&label.points.every(p=>vertices.some(v=>v.every((n,i)=>Math.abs(n-p[i])<.001))));
    const unique=result.meshes.filter(m=>m.brep_faces.length===mesh.brep_faces.length).length===1;
    const identified=spatial.length===1?spatial[0]:matches.length===1&&unique?matches[0]:null;
    return {name:identified?.name||mesh.name||'',color:mesh.color,vertices,polygons};
  });
}
onmessage=async({data})=>{try{
  const bytes=new Uint8Array(data.bytes);
  const result=data.type==='step'?await step(bytes):(bytes[0]===66?await modern(bytes):legacy(bytes));
  postMessage({id:data.id,result});
}catch(e){postMessage({id:data.id,error:'No se pudo leer la geometría: '+e.message});}};
