'use strict';
const assert=require('node:assert/strict'), path=require('node:path'), fs=require('node:fs');
const {createHash}=require('node:crypto');
const manifest=require('./scene-images.json');
const {stringify:q}=JSON;
function goals(rows){
  const fixed=new Map(), keyText=new Map(), ids=new Set();
  for(const {type,field,key,en,zh,click} of rows){
    const id=type+'.'+field;
    assert.ok(!ids.has(id),id);ids.add(id);
    assert.match(field,/^Objective(Name|Desc|DescComplete)$/);
    assert.ok(type && en && zh && zh.trim()===zh && /\p{Script=Han}/u.test(zh),id);
    for(const pattern of [/\{[^{}]+\}|<\/?[a-z]+(?:=#[0-9a-f]+)?>/ig,/\d+(?:\.\d+)?/g])
      assert.deepEqual(en.match(pattern),zh.match(pattern),id);
    assert.equal(en.split('{key}').length,key?2:1,id);
    assert.equal(en.split('{click}').length,click?2:1,id);
    if(click)assert.ok(click==='Click' && key==='Player Inventory' && type==='OpenInventory');
    const map=key?keyText:fixed;
    if(map.has(en))assert.equal(map.get(en),zh,id);
    map.set(en,zh);
  }
  assert.equal(rows.length,218);assert.equal(rows.filter(e=>e.key).length,25);
  return {fixed,keyText};
}
function artwork(data,rows,manuals,maps){
  const paths=new Set(),art=new Map(),stock=new Map();
  for(const entry of maps){
    const props=entry.dictGUIPropMap;
    if(props[1]!=='GUIOneSheet')continue;
    const ix=props.indexOf('strPNG'); assert.ok(ix>0);
    const key=props[ix+1];
    assert.ok(!stock.has(key));stock.set(key,entry.strName);
  }
  assert.equal(stock.size,15);
  for(const r of rows){
    assert.ok(!manuals.has(r.path) && r.title.trim() && r.zh.trim() && /\p{Script=Han}/u.test(r.zh));
    const poster=r.path.startsWith('manuals/DecorPosters/');
    const suffixes=poster?['-pst.png','-sm.png']:[];
    assert.deepEqual([...r.variants].sort(),suffixes.map(s=>r.path.slice(0,-4)+s));
    for(const key of [r.path,...r.variants]){
      const spec=manifest[key]; assert.ok(spec && !paths.has(key),key);
      const bytes=fs.readFileSync(path.join(data,'../images',key));
      assert.equal(bytes.readUInt32BE(16),spec.width);
      assert.equal(bytes.readUInt32BE(20),spec.height);
      assert.equal(createHash('sha256').update(bytes).digest('hex').toUpperCase(),spec.sha256,key);
      paths.add(key);
    }
    art.set(r.path,[poster?'装饰海报':'空间站告示',poster?'海报':'单页',r.title,r.zh]);
  }
  assert.equal(paths.size,38);assert.equal(art.size,16);
  for(const key of stock.keys())assert.ok(art.has(key)||manuals.has(key),key);
  assert.equal([...stock.keys()].filter(k=>art.has(k)).length,13);
  return {art,stock};
}
function captions(data,rows){
  const specs=require('./encounter-images.json'),result=new Map();
  assert.equal(Object.keys(specs).length,32);
  for(const [name,image] of Object.entries(specs)){
    const png=fs.readFileSync(path.join(data,'../images',name));
    assert.equal(createHash('sha256').update(png).digest('hex').toUpperCase(),image.sha256,name);
    assert.equal(png.readUInt32BE(16),image.width);
    assert.equal(png.readUInt32BE(20),image.height);
  }
  for(const r of rows){
    assert.ok(specs[r.path] && !result.has(r.path),r.path);
    for(const s of [r.title,r.zh])assert.ok(s && /\p{Script=Han}/u.test(s) && s.trim()===s && !/[<>{}\u0000-\u0009]/.test(s),r.path);
    result.set(r.path,'【图中文字 · '+r.title+'】\n'+r.zh);
  }
  assert.equal(result.size,11);
  return result;
}
function generate(data,load,manuals,maps){
  const {fixed,keyText}=goals(load('goals18'));
  const {art,stock}=artwork(data,load('art18'),manuals,maps);
  const guide=new Map(load('guide18').map(e=>[e.en,e.zh]));
  const panels=new Map([['Docking Controls','对接面板']]);
  for(const row of load('panel-text').filter(r=>r.index===3)){
    if(panels.has(row.en))assert.equal(panels.get(row.en),row.zh);
    panels.set(row.en,row.zh);
  }
  const info=JSON.parse(fs.readFileSync(path.join(data,'info/infoNodes.json'),'utf8').replace(/^\ufeff/,''));
  assert.deepEqual(new Set(guide.keys()),new Set(info.map(e=>e.strLookup).filter(Boolean)));
  for(const title of guide.values())assert.match(title,/\p{Script=Han}/u);
  const dict=(name,map)=>['    internal static readonly Dictionary<string,string> '+name+' = new Dictionary<string,string>(StringComparer.Ordinal) {',
       ...[...map].map(([k,v])=>'        { '+q(k)+', '+q(v)+' },'),'    };'];
  return [...dict('Objectives',fixed),...dict('GuideSections',guide),...dict('Panels',panels),
     ...dict('EncounterCaptions',captions(data,load('encounter-art18'))).map(s=>s.replace('StringComparer.Ordinal)','StringComparer.OrdinalIgnoreCase)')),
     '    internal static readonly string[][] ObjectiveKeys = new string[][] {',
     ...[...keyText].map(([s,t])=>'        new string[] { '+[...s.split(/\{(?:key|click)\}/),...t.split(/\{(?:key|click)\}/)].map(x=>q(x)).join(', ')+' },'),'    };',
     ...dict('SheetIds',stock),
     '    internal static readonly Dictionary<string,string[]> Artwork = new Dictionary<string,string[]>(StringComparer.Ordinal) {',
     ...[...art].map(([key,v])=>'        { '+q(key)+', new string[]{'+v.map(x=>q(x)).join(', ')+'} },'),'    };'];
}
module.exports={goals,artwork,generate,captions};
