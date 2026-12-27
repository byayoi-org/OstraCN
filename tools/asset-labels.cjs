'use strict';
const fs=require('node:fs');
const assert=require('node:assert/strict');

// Unity 6000.3.27f2, no type tree. Match both the managed script and its
// serialized layout. An unfamiliar layout must never be parsed as a label.
const layouts=new Map([
  ['a7ecf654d2567b196da74c9ccb5ca30eb5007673bbbdb9d12597a1d8201370f5',
    {kind:'Text',offset:144,script:741}],
  ['9d78549f3bcd9676722727d2a69755b2fef7b1de2fd1557ad8228e9840b78b9c',
    {kind:'TMP',offset:88,script:1954}]
]);
// World-space TextMeshPro uses a different MonoScript. Its labels are only
// included in the read-only audit, never in the default translation input.
const worldLayout='adb8078c2115f88eb1f720b9ddd34dc0999ec126b5cbe7a9728c32f41b049731';

// Read the object directory, not a scan for English bytes. Both scenes and
// prefabs can contain identical strings, so path IDs are local to one file.
function readDisplay(assetPath, audit) {
  const b=fs.readFileSync(assetPath);
  const utf8=new TextDecoder('utf-8',{fatal:true,ignoreBOM:true});
  const fail='无法识别界面资源 '+assetPath;
  assert.ok(b.length>=48 && b.readUInt32BE(8)===22 && b[16]===0,fail);
  assert.equal(b.readBigUInt64BE(24),BigInt(b.length),fail);
  const base=Number(b.readBigUInt64BE(32)), metadataEnd=48+b.readUInt32BE(20);
  assert.ok(metadataEnd<=base && base<=b.length,fail);
  const versionEnd=b.indexOf(0,48);
  assert.ok(versionEnd>=48 && versionEnd+6<=metadataEnd,fail);
  assert.equal(b.toString('ascii',48,versionEnd),'6000.3.27f2',fail);
  assert.equal(b[versionEnd+5],0,fail);
  let p=versionEnd+6;
  const readCount=()=>{
    assert.ok(p+4<=metadataEnd,fail);
    const n=b.readUInt32LE(p); p+=4;
    return n;
  };
  const types=[], typeCount=readCount();
  if(audit) audit.objects=new Map();
  for(let i=0;i<typeCount;i++){
    const classID=readCount(), mono=classID===114;
    p+=3; // stripped flag and script type index
    const end=p+(mono?32:16);
    assert.ok(end<=metadataEnd,fail);
    const hash=b.toString('hex',p,end);
    const layout=mono && audit && hash===worldLayout ? {kind:'TMP3D',offset:88,script:1200} : layouts.get(hash);
    types.push({classID,layout});
    p=end;
  }
  const rows=new Map(), objectCount=readCount();
  p=Math.ceil(p/4)*4;
  assert.ok(p+24*objectCount<=metadataEnd,fail);
  for(let i=0;i<objectCount;i++,p+=24){
    const type=b.readUInt32LE(p+20);
    assert.ok(type<types.length,fail);
    const {classID,layout}=types[type];
    if(!layout&&!audit)continue;
    const pathID=Number(b.readBigInt64LE(p));
    const start=base+Number(b.readBigUInt64LE(p+8)), size=b.readUInt32LE(p+16);
    const label=fail+' #'+pathID;
    if(audit) {
      assert.ok(Number.isSafeInteger(pathID)&&!audit.objects.has(pathID)&&start+size<=b.length,label);
      audit.objects.set(pathID,{pathID,classID,raw:b.subarray(start,start+size)});
      if(!layout)continue;
    }
    assert.ok(Number.isSafeInteger(pathID)&&!rows.has(pathID),label);
    assert.ok(start+size<=b.length && size>=layout.offset+4,label);
    // m_Script points at globalgamemanagers.assets, m_Name is empty, and
    // the serialized graphics in these two files have no cull callbacks.
    assert.equal(b.readInt32LE(start+16),1,label);
    assert.equal(b.readBigInt64LE(start+20),BigInt(layout.script),label);
    assert.equal(b.readInt32LE(start+28),0,label);
    assert.equal(b.readInt32LE(start+84),0,label);
    const pos=start+layout.offset, bytes=b.readUInt32LE(pos);
    const fixed=size-Math.ceil(bytes/4)*4;
    assert.ok(layout.kind==='Text'?fixed===148:fixed===516||fixed===512,label);
    const en=utf8.decode(b.subarray(pos+4,pos+4+bytes));
    const row={en,kind:layout.kind};
    if(audit) row.padding=size-fixed;
    rows.set(pathID,row);
  }
  assert.ok(rows.size>0||audit,fail);
  return rows;
}
module.exports={readDisplay};
