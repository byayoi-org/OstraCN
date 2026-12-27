'use strict';
const fs=require('node:fs'), path=require('node:path'), assert=require('node:assert/strict');
const {createHash}=require('node:crypto');
const manifest=require('./manual-images.json');
const counts=[1,1,1,10,16,24,1];
const num=n=>String(n).padStart(2,'0');

function manualTable(data,book,rows,ui){
  assert.equal(book.strName,'Manual Pages');
  assert.equal(book.aValues.length,14);
  const images=new Set(),pages=new Map();
  for(const [section,count] of counts.entries()){
    const folder=book.aValues[section*2+1];
    for(let p=0;p<count;p++){
      const key='manuals/'+folder+'/'+String(p).padStart(3,'0')+'.png';
      const spec=manifest[key];
      assert.ok(spec,'unrecognized manual image '+key);
      const png=fs.readFileSync(path.resolve(data,'../images',key));
      assert.equal(png.readUInt32BE(16),spec.width);
      assert.equal(png.readUInt32BE(20),spec.height);
      assert.equal(createHash('sha256').update(png).digest('hex').toUpperCase(),spec.sha256,key);
      if(section<6)images.add(key);
    }
  }
  assert.equal(Object.keys(manifest).length,54);
  for(const r of rows){
    assert.equal(r.id,book.strName);
    assert.ok(Number.isInteger(r.index)&&r.index%2===1&&r.index>=1&&r.index<=11);
    assert.equal(r.folder,book.aValues[r.index]);
    assert.ok(Number.isInteger(r.page)&&r.page>=0&&r.page<counts[(r.index-1)/2]);
    const key='manuals/'+r.folder+'/'+String(r.page).padStart(3,'0')+'.png';
    assert.ok(images.delete(key),'invalid or duplicate manual page '+key);
    const tab=ui.get(book.aValues[r.index-1].toLowerCase());
    const [title,...lines]=r.zh.split('\n'), body=lines.join('\n');
    for(const part of [tab,title,body]){
      assert.ok(part&&part===part.trim()&&/\p{Script=Han}/u.test(part)&&!/[\u0000-\u0009\u000b-\u001f\ufffd]/.test(part),key+' invalid translation');
    }
    pages.set(key,[tab,num(r.page+1)+' / '+num(counts[(r.index-1)/2]),title,body]);
  }
  assert.equal(images.size,0,'missing pages '+[...images]);
  return pages;
}
module.exports=manualTable;
