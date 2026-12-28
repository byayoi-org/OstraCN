'use strict';
const assert=require('node:assert/strict');
const fs=require('node:fs'), path=require('node:path');
const itemIds=require('./item-ids.cjs');

// Display-only exact identifiers. No loot tables, interaction templates,
// objective variables, location slots or generic job verbs are exported.
module.exports=function taskIds(data,ui,load,read){
  const rows=f=>read(path.join(data,f));
  const group=dir=>fs.readdirSync(path.join(data,dir)).filter(f=>f.endsWith('.json'))
    .sort().flatMap(f=>rows(dir+'/'+f));
  const result=new Map(), manual=new Map();
  for(const {id,zh} of load('task-ids35')){
    assert.ok(!manual.has(id),id);
    manual.set(id,zh);
  }
  function override(id){
    const zh=manual.get(id);
    assert.ok(manual.delete(id),'missing task caption '+id);
    return zh;
  }
  function add(id,zh){
    assert.match(id,/^[A-Za-z][A-Za-z0-9_]+$/);
    assert.ok(!ui.has(id.toLowerCase())&&!result.has(id),'ambiguous task ID '+id);
    assert.ok(zh && zh.trim()===zh && /\p{Script=Han}/u.test(zh) &&
      !/[\x00-\x1f<>{}\[\]]/.test(zh),'invalid task caption '+id);
    result.set(id,zh);
  }
  const excluded=new Set(['Zoom','BlankTutorial','WaitForChargen','TutorialStub','HallwayConduitStart']);
  for(const r of load('goals18')){
    if(r.field==='ObjectiveName'&&!excluded.has(r.type))add(r.type,r.zh);
  }
  const strings=rows('strings/strings.json')[0].aValues;
  for(const r of ['alerts','commerce','pda'].flatMap(load)){
    if(!/^(?:GUI_(?:PDA_(?:GIG|JOB|TASK|OBJECTIVE)|JOBS_)|OBJV_|OBJECTIVE_)/.test(r.key))continue;
    // Skip full messages with substitution slots, prefixes and markup.
    if(!r.zh || r.zh.trim()!==r.zh || /[\x00-\x1f<>{}\[\]$]/.test(r.zh+r.en))continue;
    const i=strings.indexOf(r.key);
    assert.ok(i>=0&&i%2===0&&strings[i+1]===r.en,r.key);
    add(r.key,r.zh);
  }
  function named(file,source,field){
    const labels=new Map(load(source).filter(r=>r.file===file&&r.field===field).map(r=>[r.id,r]));
    for(const row of rows(file)){
      const id=row.strName;
      if(!row[field]){add(id,override(id));continue;}
      const entry=labels.get(id);
      assert.equal(entry?.en,row[field],id);
      add(id,entry.zh);
    }
  }
  named('jobitems/jobitems.json','cargo-goods','strFriendlyName');
  named('interactions/interactions_jobs.json','job-actions','strTitle');
  for(const row of rows('jobs/bounties/bounties.json'))add(row.strName,override(row.strName));
  for(const row of rows('jobs/jobs/jobs.json')){
    const id=row.strName, courier=/^MVPCourierTestDeliverCO(ShortHop)?([A-Z]{4})?$/.exec(id);
    // The four-letter code identifies a variant, not necessarily the destination.
    const title=courier ? (courier[1]?'短途快递':'快递')+(courier[2]?'（'+courier[2]+'）':'')
      : result.get(row.strIASetupClient);
    add(id,title);
  }

  // Follow each actual work definition, not suffix guesses on arbitrary UI text.
  // Repair, refurbishment, software debugging and liner replacement all use
  // job type "repair" but have different interaction templates.
  const verbs=new Map(Object.entries({
    ACTInstallTEMP:'安装',ACTInstallNoSparksTEMP:'安装',
    ACTUninstallTEMP:'拆卸',ACTUninstallNoSparksTEMP:'拆卸',
    ACTDismantleTEMP:'拆解',ACTDismantleNoSparksTEMP:'拆解',
    ACTScrapTEMP:'拆成废料',ACTLockResetTEMP:'恢复出厂设置',ACTDebugTEMP:'排查软件故障',
    ACTRepairTEMP:'维修',ACTRepairNoSparksTEMP:'维修',
    ACTUndamageTEMP:'翻新',ACTUndamageNoSparksTEMP:'翻新',ACTUndamageABLTEMP:'更换烧蚀式堆芯内衬'
  }));
  const {direct,scoped}=itemIds(group('condowners'),group('cooverlays'),ui,load('item-ids'));
  const item=id=>direct.get(id)||scoped.get(id);
  for(const row of group('installables')){
    const id=row.strName, source=row.strActionCO, verb=verbs.get(row.strInteractionTemplate);
    assert.ok(verb,id);
    if(id==='FloorGrate04Undamage'&&source==='ItmFloorGrate04'){add(id,override(id));continue;}
    let target=item(source);
    // Some damaged source variants exist only in installables. Keep damage
    // visible while borrowing the exact undamaged counterpart's label.
    if(!target&&/Dmg(?:Loose)?$/.test(source)){
      const base=item(source.replace(/Dmg(?=Loose$|$)/,''));
      assert.ok(base,source);
      target=base+'（损坏）';
    }
    assert.ok(target,source);
    if(row.strJobType==='install')target=target.replace(/（已拆下）$/,'').replace(/（已拆下、/,'（').replace(/、已拆下）$/,'）');
    target=target.replace(/（已拆下）（损坏）$/,'（损坏、已拆下）');
    add(id,verb+'：'+target);
  }
  assert.equal(manual.size,0,'unused task overrides');
  return result;
};
