'use strict';
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const {isDeepStrictEqual} = require('node:util');
const root = path.resolve(__dirname, '..');
const version=fs.readFileSync(path.join(root,'version.txt'),'utf8').trim();
assert.match(version,/^\d+\.\d+\.\d+$/);
const encounterFiles=['embassy-events','first-docks','raam-events','earth-docks','research-docks',
  'inner-docks','venus-docks','service-events','memory-events'];
const archiveFiles=['archives','wiki-colonies','wiki-history','wiki-brands'];
const storySources=['story-whodunnit','story-79au','story-meat','story-merga','story-ceres-opening',
  'story-ceres-scholar','story-ceres-reform','story-quests','story-braincase-opening','story-braincase-truth',
  'story-braincase-finale','story-ceres-valkyrie','story-ceres-aftermath','story-ceres-epilogue'];
const storyFiles=['','_whodunnit','_79au','_meat','_merga','_ceres_p1','_ceres_p2','_ceres_p3','_ceres_triggers',
  '_ceres_bc','_ceres_p4','_ceres_p5']
  .map(s=>'interactions/plotIAs/interactions_plots'+s+'.json');
const sourceFiles = ['native','tutorial','inventory','navigation','docking','apps','combat-actions','career-events','ship-comms','job-actions',
  'daily-actions','social-dialogue','social-events','port-social','plot-goals','plot-lines',...encounterFiles,
  ...archiveFiles,'crime','pledges','favors',...storySources,'ceres-objectives','pda-notes','negotiations',
  'pda-status','story-status','compartments','cargo-goods','ledger','pda-events',
  'overlay-gear','overlay-decor','overlay-services','ads','news','news-regions','panel-text','racing','production','extra-data16','events18'];
const stakesPath='tsv/output/stakes/';
const stakesContexts=['Dissuade','Persuade'].map(x=>stakesPath+'contexts/contexts_STKMedHeist'+x+'.json');
const stakesInteractions=['MedHeistDissuade','MedHeistPersuade','ShipSurrender_AIDemand','ShipSurrender_AIOffer',
  'ShipSurrender_PlayerDemand','ShipSurrender_PlayerOffer','StrangerMeet'].map(x=>stakesPath+'interactions/interactions_STK'+x+'.json');
const meetingVerbs=new Set(("approaches pauses seems rolls peers recoils winces says us-doesn't tells doesn't tries looks "+
  "softens starts shoots hides refuses opens attempts glances is swoons gives stomps pretends pulls apologizes brushes").split(' '));
const labelFiles = ['labels','item-names','status-names','special-names','pda-status-names','story-status-names',
  'variant-names','ledger-label','travel-names','names17'];
const allLabels = () => labelFiles.flatMap(load);
const overlayFiles=['','_body','_cargopods','_clothes','_containers','_datafiles','_decor','_floors',
  '_legacy','_markets','_navmods','_plots','_traders','_walls'].map(s=>'cooverlays/cooverlays'+s+'.json');
// Market and trader kiosks share IDs. Emit each description just once from the trader table.
const overlayDescriptions=overlayFiles.filter(f=>!(/_(body|cargopods|markets|walls)\.json$/.test(f)));
const compartmentFiles=['rooms/rooms.json','slots/slots.json','slots/slots_wounds.json'];
const homeworlds='homeworlds/homeworlds.json';
const cargoFiles=['market/CoCollections/cocollections.json','jobitems/jobitems.json'];
const ledger='ledgerdefs/ledgerdefs.json';
const duplicateFine='ENCHeatEJDRFinePublicDisorder';
const pdaEvents='interactions/interactions_hacking.json';
const news='headlines/headlines.json', ads='ads/ads.json', panel='guipropmaps/guipropmaps.json';
const transit='transit/transit.json', manuals='manpages/manpages.json';
const racingFiles=['racing/leagues/leagues.json','racing/tracks/racetracks.json'];
const production='market/Production/production_maps.json';
const panelKeys=new Set(['strFriendlyName','strTitle','strBrandSub','strTitle01','strTitle02','strTitle03','strTitle04']);
const equipmentFiles = ['condowners/condowners.json','condowners/condowners_suits.json',
  ...['combat','legacy','meat','mining','navmods','plots','reactor','ship_combat','smoking','wounds']
    .map(name=>'condowners/condowners_'+name+'.json')];
const combatFiles = ['combat','mining','modeswitch_mining'].map(name=>'interactions/interactions_'+name+'.json');
const ships='interactions/interactions_ship_to_ship.json';
const jobs='interactions/interactions_jobs.json';
const careers='careers/careers.json';
const encounters='interactions/interactions_encounters.json';
const archives='interactions/interactions_datafiles.json';
const favors='interactions/interactions_stk_template.json';
const pledgeActions='interactions/interactions_pledges.json';
const jurisdictions=['BCER','EJDR','HQCH','JATL','JFTS','MHNG','MSUZ','MTRS','MVOL','SVIR'];
const crimeFiles=jurisdictions.map(code=>'interactions/interactions_crime_'+code+'.json');
const statusFiles=['pda','plots',...jurisdictions.map(code=>'crime_'+code)].map(n=>'conditions/conditions_'+n+'.json');
const workFiles=['','_dismantle','_legacy','_repair','_undamage'].map(n=>'installables/installables'+n+'.json');
const simpleFile='conditions_simple/conditions_simple.json';
const simpleSources=['simple-equipment','simple-life','simple-skills'];
const noteFile='interactions/interactions2.json';
const objectiveFiles=storyFiles.filter(f=>/_ceres_p[12]\.json$/.test(f));
const pledgeFiles=['pledges/pledges.json',...jurisdictions.map(code=>'pledges/pledges_crime_'+code+'.json')];
const plots='plots/plots.json';
const plotArrays=new Map([[plots,'aPhaseTitles'],
  ['interaction_overrides/interaction_overrides.json','aOverrideValues'],
  ['plot_beat_overrides/plot_beat_overrides.json','aOverrideTriggerIAValues']]);
const socialFiles=['interactions/interactions2.json',...['events','events_ffwd','relationships','social_core',
  'social_relationships','fixer','honeypot','port_authority','stk_follow'].map(x=>'interactions/interactions_'+x+'.json')];
const deviceFiles=['modeswitch','slots','slots_wield','legacy','qol'].map(x=>'interactions/interactions_'+x+'.json');
const dialogueFiles=new Set(['interactions/interactions.json',encounters,...socialFiles,...deviceFiles,pdaEvents]);
const dialogueVerbs=new Set(require('./dialogue-verbs.json'));
const storyVerbs=new Set([...dialogueVerbs,...(
  'snaps will them-needs explains awaits speaks reports ends folds vows claims requires moves shares wrinkles notices '+
  'pounds manages slips smooths scratches comes aspires provides improves increases transfers advances imagines jokes '+
  'primps fusses burns fuels employs us-shares 3rd-has us-inquires us-agrees us-asks us-needs represents recommends alerts '+
  'reveals learns recounts discusses hacks unearths devours renounces interprets inclines hears us-insists pulsates expands '+
  'prostrates begs senses receives grumbles gossips replies advises retrieves undocks darts giggles loves searches notes '+
  'examines exults confesses reminds realizes presses hates delights talks voices finalizes salutes conveys files grouses '+
  'musters grieves crows pushes gifts rattles mourns concludes introduces records breaks us-gains us-hacks').split(' ')]);
// Only the alternatives are display strings. The engine reads the prefix and branch order.
const storyChoices=new Map([
  ['[us-custom-characterGenderCond|man|woman|hero]','[us-custom-characterGenderCond|大功臣|大功臣|大功臣]'],
  ['[us-custom-characterGenderCond|man|lady|... person]','[us-custom-characterGenderCond|小伙子|姑娘|……年轻人]'],
  ['[us-custom-characterGenderCond|him|her|them]','[us-custom-characterGenderCond|他|她|TA]'],
  ['[us-custom-characterGenderCond|his|her|their]','[us-custom-characterGenderCond|他的|她的|TA的]'],
  ["[us-custom-characterGenderCond|he doesn't|she doesn't|they don't]",'[us-custom-characterGenderCond|他再不|她再不|TA再不]'],
  ["[us-custom-characterGenderCond|he's|she's|they're]",'[us-custom-characterGenderCond|他|她|TA]'],
  ['[us-custom-characterGenderCond|He is?|She is?|They are?]','[us-custom-characterGenderCond|他来？|她来？|TA来？]']
]);
const labelSources = new Set(['conditions/conditions.json',...statusFiles,...equipmentFiles,...overlayFiles,'condowners/condowners_chargers.json',
  'attackmodes/coAttacks/attackmodes.json','attackmodes/coAttacks/attackmodes_plots.json']);
const interfaceFiles = ['strings','systems','nav-ui','pda','commerce'];
const interfaceEntries = () => [...interfaceFiles.flatMap(load),...load('ui').filter(x=>x.key)];
const allStrings = () => [...interfaceEntries(),...['messages','alerts','job-messages','general-strings'].flatMap(load)];
const load = name => read(path.join(root,'translations',name+'.json'));
function sourceText(file) {
  const raw=fs.readFileSync(file,'utf8').replace(/^\uFEFF/,'');
  if(path.basename(file)==='conditions_simple.json')
    return raw.replace(/^[ \t]*\/\/ \[strName\], \[strNameFriendly\], \[strDesc\], \[nDisplaySelf\], \[nDisplayOther\], \[strColor\], \[bInvert\][ \t]*$/m,'');
  // Several vanilla encounters and plot scripts contain literal CRLFs and tabs.
  // Escape only these characters inside JSON strings, retaining all other spelling.
  if(path.basename(file)!=='interactions_encounters.json' && path.basename(path.dirname(file))!=='plotIAs')return raw;
  return raw.replace(/"(?:\\.|[^"\\])*"/g,s=>s.replace(/\r/g,'\\r').replace(/\n/g,'\\n').replace(/\t/g,'\\t'));
}
const read = file => JSON.parse(sourceText(file));
function visibleArrayItem(file,s) {
  if(typeof s!=='string'||!s.trim())return false;
  if(file===plots)return s!=='STARTING'&&!s.includes('|');
  const parts=s.split('|');
  return parts.length===2 && ['strTitle','strDesc','strTooltip'].includes(parts[0]) &&
    !!parts[1].trim() && parts[1].trim().toLowerCase()!=='null';
}
const dataFields = new Map([
  [production,new Set(['strFriendlyDescription'])],
  [ads,new Set(['strDesc'])],[news,new Set(['strDesc','strRegion'])],
  [panel,new Set(['dictGUIPropMap'])],
  [racingFiles[0],new Set(['strNameFriendly','strDescription','strRequirementDescription'])],
  [racingFiles[1],new Set(['strNameFriendly','strDescription'])],
  ...['conditions/conditions.json',...statusFiles,...equipmentFiles,...overlayDescriptions,ledger].map(f=>[f,new Set(['strDesc'])]),
  ...compartmentFiles.map(f=>[f,new Set(['strNameFriendly'])]),
  ...cargoFiles.map(f=>[f,new Set(['strFriendlyName'])]),
  [homeworlds,new Set(['strColonyName'])],
  ...workFiles.map(f=>[f,new Set(['strTooltip'])]),
  [simpleFile,new Set(['aValues'])],
  ['context/context.json',new Set(['strTitle','strMainText'])],
  ...stakesContexts.map(f=>[f,new Set(['strTitle','strMainText'])]),
  ...stakesInteractions.map(f=>[f,new Set(['strTitle','strDesc'])]),
  ...[...dialogueFiles,...combatFiles,ships,jobs,...storyFiles].map(f=>[f,new Set(['strTitle','strTooltip','strDesc'])]),
  ...[archives,favors,pledgeActions,...crimeFiles].map(f=>[f,new Set(['strTitle','strDesc'])]),
  ...pledgeFiles.map(f=>[f,new Set(['strNameFriendly'])]),
  ...[...plotArrays].map(([file,key])=>[file,new Set(file===plots?[key,'strNameFriendly']:[key])]),
  [careers,new Set(['strNameFriendly'])]
]);
dataFields.get(noteFile).add('aCustomInfos');
dataFields.get('interactions/plotIAs/interactions_plots_meat.json').add('strAttackerName');
for(const f of objectiveFiles)dataFields.get(f).add('strSetPlotObjective');
const dataFiles=[...dataFields.keys()];
const allowed = new Map([
  ...dataFields,
  ['pda_apps/pda_apps.json',new Set(['strFriendlyName'])],
  ['tips/tips.json', new Set(['strBody'])],
  ['info/infoNodes.json', new Set(['strNodeLabel', 'strArticleTitle', 'strArticleBody'])]
]);

// These tokens are English conjugations, not references to an entity or its numeric state.
const verbTokens=new Set(("suffers tends has is feels wishes drinks dabbles savors isn't fatigues doesn't "+
  "looks was needs radiates makes takes inspires disapproves uses shows delights overconsumes indulges enjoys digests sees had harbors").split(' '));
const statusVerbs=new Set('is wants wonders burns assumes feels has'.split(' '));
const simpleVerbs=new Set('is has buys sells practices refrigerates includes owns allows requires'.split(' '));
const actionVerbs=new Set(('prepares is stops tries attempts fails trips pulls tackles stands strikes swings attacks drops '+
  'surrenders us-prepares them-prepares says demands refuses offers accepts waits watches chooses begs orders agrees '+
  'mines extracts triggers disarms').split(' '));
const jobVerbs=new Set('attempts claims reaches hands snaps sends tells is examines takes shares says'.split(' '));
const policeVerbs=new Set('says shouts goes tells has us-shouts speaks reports is fails gains'.split(' '));
const pledgeVerbs=new Set([...policeVerbs,...('checks decides grumbles enjoys begins plans learns prepares finishes '+
  'abandons transports menaces submits removes tends hawks follows accesses sits').split(' ')]);
// Some ship transmissions use angle brackets for on-screen text, not markup.
const shipText=new Map([
  ['<Configuring Docking Procedure>','<正在配置对接程序>'],
  ['<Handshake received>','<已收到握手信号>'],['<static>','<杂音>'],
  ['<static noise>','<杂音>'],['<transmission ended>','<通信结束>']
]);
function checkText({en, zh, id, file,field}, label) {
  assert.ok(typeof en === 'string' && en.trim() && typeof zh === 'string' && zh.trim() && zh !== en,
    label + ' 原文或译文无效');
  assert.ok(!/[\x00-\x08\x0B-\x1F\uFFFD]/.test(zh), label + ' 存在控制字符或乱码');
  const marks = s => s.replace(/\r\n/g,'\n').match(/␞[^␞]*␞|␞|<[^>\n]+>|\{[^{}\n]*\}|\n+|\bXXX\b/g) || [];
  // One vanilla article opens an italic phrase with a closing tag.
  const formatted = id === 'TutorialRoomAtmosphere7' && en.startsWith("</i>... 'reasonably infer'")
    ? en.replace(/^<\/i>/,'<i>') : en;
  const expected=marks(formatted).map(t=>{
    if (file===ships && field==='strDesc')return shipText.get(t)??t;
    if (file===stakesPath+'interactions/interactions_STKShipSurrender_PlayerDemand.json' &&
        field==='strDesc' && t==='<transmission ends>')return '<通信结束>';
    return t;
  });
  assert.deepEqual(marks(zh), expected, label + ' 按键、标签、占位符或换行不匹配');
  if (dataFiles.includes(file)) {
    const vars=s=>s.match(/\[[^\]\n]+\]|\bTEMP\b/g)||[];
    let refs=vars(en);
    if(file===ships && field==='strDesc' && id==='SHIPHailAllowClose' && en==="Hey [them-friendly], how's it going?"){
      // PrepareToken recognizes shipfriendly, but not the spelling used by this greeting.
      refs=['[them-shipfriendly]'];
    } else if(file===news && id==='Interview With A Synthetic' && field==='strDesc'){
      // A bracketed editor's note, not a game token.
      const note="[Excerpt from a profile on Locus, Hangzhou's AI caretaker]";
      const translated='[摘自杭州宫 AI 管家洛库斯专访]';
      assert.ok(en.startsWith(note+'\n')&&zh.startsWith(translated+'\n'),label);
      refs=refs.map(x=>x===note?translated:x);
    } else if(file==='conditions/conditions.json'||file===simpleFile||statusFiles.includes(file)) {
      const verbs=file===simpleFile?simpleVerbs:statusFiles.includes(file)?statusVerbs:verbTokens;
      refs=refs.filter(x=>!verbs.has(x.slice(1,-1))).map(x=>x.replace(/^\[us-contract(?:Is|Has)\]$/,'[us-subj]'));
    } else if((combatFiles.includes(file)||file===jobs) && field==='strDesc') {
      const verbs=file===jobs?jobVerbs:actionVerbs;
      refs=refs.filter(x=>!verbs.has(x.slice(1,-1))).map(x=>x==='[them-contractIs]'?'[them-subj]':x);
    } else if(file===jobs && field==='strTitle' && id==='JOBMVPPowerItemSetupClientLocker' &&
      en==='SENSITIVE ITEM DELIVERY (POWER, TEMP)') {
      // This title abbreviates temperature. All other occurrences of TEMP are dynamic targets.
      assert.ok(zh.includes('温度'),label);
      refs=[];
    } else if((file===pledgeActions || crimeFiles.includes(file)) && field==='strDesc') {
      const verbs=file===pledgeActions?pledgeVerbs:policeVerbs;
      refs=refs.filter(x=>!verbs.has(x.slice(1,-1)));
    } else if(storyFiles.includes(file)) {
      // The stock sentence uses an undefined alias as the subject of "attempt".
      if (id==='PLOT_MedHeist_PlanInMotionResistTrigger' && field==='strDesc' &&
          en==='[us] could turn [them] in before [they-obj] attempt [them-pos] dangerous plan.')
        refs=refs.map(x=>x==='[they-obj]'?'[them-subj]':x);
      // A few story lines show literal commands or readouts. Their numbers alone
      // do not identify them, so check the full command or clock prefix in order.
      const literals=s=>s.match(/<i>rbc [^\n]+?<\/i>|\(T\+\d+(?:\.\d+)?\)|X-\d+ (?:LAUNCHED|已发射)|\b(?:BCRS_ROOF|strPlot|OKLG_FLOT)\b/g)||[];
      const editorHint=field==='strTooltip' && ['ValkyrieTitanIntro1','ValkyrieBorderIntro','ValkyrieBorderIntroTorture'].includes(id) &&
        en==="PLACEHOLDER: The player sees this by stepping on a zone trigger on BCRS_ROOF. Zone triggers have no strPlot set, so we set it manually.";
      const expected=editorHint ? [] : literals(en).map(s=>s.replace(/^(X-\d+) LAUNCHED$/,'$1 已发射'));
      assert.deepEqual(literals(zh),expected,label+' 原版终端编号、时间码或指令不一致');
      if(field==='strSetPlotObjective'){
        const parts=en.split('|'),translated=zh.split('|');
        assert.match(en,/^name\|[^|]+\|ct\|[^|]+\|desc\|[^|]+(?:\|img\|[^|]+)?$/,label);
        for(const i of [1,5]){
          assert.match(translated[i],/\p{Script=Han}/u,label);
          parts[i]=translated[i];
        }
        assert.deepEqual(translated,parts,label+' 任务条件、图片或分隔符变化');
      }
      refs=refs.filter(x=>!storyVerbs.has(x.slice(1,-1))).map(x=>storyChoices.get(x)??
        x.replace(/^\[(us|them|3rd)-contract(?:Is|Has|Have|Will|Would)\]$/,'[$1-subj]'));
    } else if(stakesInteractions.includes(file)||stakesContexts.includes(file)){
      if(file.endsWith('_STKStrangerMeet.json') && field==='strDesc')refs=refs.filter(x=>!meetingVerbs.has(x.slice(1,-1)));
      assert.deepEqual(vars(zh),refs,label+' 谈判角色顺序变化');
      const price=s=>s.match(/\$[\d,.]+[kM]?|\bCCRE\b/g)||[];
      assert.deepEqual(price(zh),price(en),label+' 谈判金额或单位变化');
    } else if(dialogueFiles.has(file) || (plotArrays.has(file) && file!==plots)) {
      refs=refs.filter(x=>!dialogueVerbs.has(x.slice(1,-1)))
        .map(x=>x.replace(/^\[(us|them)-contract(?:Is|Has|Would)\]$/,'[$1-subj]'));
      if(file==='interactions/interactions.json' && field==='strDesc' &&
         ['ACTSwitchLightColorPurple','ACTSwitchCeilingLightColorPurple'].includes(id)){
        assert.ok(zh.includes('紫色'),label);
        refs=refs.filter(x=>x!=='[purple]');
      }
    }
    assert.deepEqual(vars(zh).sort(),refs.sort(),label+' 角色引用或目标标记变化');
    if(file===archives){
      assert.notEqual(id,'TEMPDataGeneric','不可覆盖通用资料模板');
      if(field==='strTitle'&&!id.startsWith('DataWIKI')){
        const ext=en.match(/\.(TXT|BIN|IMG|SND|VID)$/)?.[0];
        assert.ok(ext && zh.endsWith(ext),label+' 档案扩展名必须保持一致');
      }
    }
  }
}

// Reuse exact text only within the same file and field. Never match by an ID prefix.
function expandEntries(dataDir, seeds) {
  const out=[], byFile=new Map(), unique=new Set();
  for(const e of seeds) {
    const {file,field,id,en}=e;
    assert.ok(dataFiles.includes(file)&&allowed.get(file).has(field),'不支持此字段 '+file+' '+field);
    if(!byFile.has(file)) byFile.set(file,read(path.join(dataDir,file)));
    const rows=byFile.get(file);
    assert.ok(rows.some(r=>r.strName===id && r[field]===en),'锚点原文已变化 '+file+' '+id);
    const key=JSON.stringify([file,field,en]);
    assert.ok(!unique.has(key),'重复的原文映射 '+key);
    unique.add(key);
    for(const r of rows) if(r[field]===en) out.push({...e,id:r.strName});
  }
  return out;
}
// Each condition has seven slots. Match by its internal ID; only name and description are text.
function simpleEntries(dataDir,seeds=simpleSources.flatMap(load)){
  const source=read(path.join(dataDir,simpleFile));
  assert.equal(source.length,1);
  const {strName:id,aValues:values}=source[0], offsets=new Map(), entries=[];
  assert.equal(id,'Simple Conditions');
  assert.equal(values.length%7,0);
  for(let i=0;i<values.length;i+=7){
    assert.ok(!offsets.has(values[i]),'基础状态 ID 重复 '+values[i]);
    offsets.set(values[i],i);
  }
  for(const r of seeds){
    const start=offsets.get(r.id);
    assert.notEqual(start,undefined,'未知状态 '+r.id);
    assert.equal(values[start+1],r.name,r.id);
    assert.equal(values[start+2],r.desc,r.id);
    assert.ok(Number(values[start+3])>0||Number(values[start+4])>0,r.id+' 不可见');
    for(const [slot,en,zh] of [[1,r.name,r.zhName],[2,r.desc,r.zhDesc]]){
      if(slot===1 && zh===en)continue;
      entries.push({file:simpleFile,id,field:'aValues',index:start+slot,en,zh});
    }
  }
  return entries;
}
function allEntries(dataDir){
  return [...sourceFiles.flatMap(load),...load('health'),...load('traits'),...load('environment'),
    ...simpleEntries(dataDir),...expandEntries(dataDir,['equipment','special-gear','actions','device-actions','work-tips'].flatMap(load))];
}

// Copy the original objects, editing only top-level string literals. This preserves
// the byte spelling of decimal numbers, repeated keys and nested game commands.
function spliceRecords(raw, edited, fields) {
  const source=JSON.parse(raw);
  const result=[];
  let depth=0, start=0, index=0, pos=0, body='', row, changed;
  const tokens=/"(?:\\.|[^"\\])*"|[{}]/g;
  for (const token of raw.matchAll(tokens)) {
    const t=token[0], i=token.index;
    if (t==='{') {
      if(depth++===0){
        start=pos=i; body=''; changed=new Set();
        row=edited.get(source[index++].strName);
      }
    } else if (t==='}') {
      if(--depth===0 && row){
        for(const k of fields) if(!isDeepStrictEqual(row[k],source[index-1][k])) assert.ok(changed.has(k),row.strName+' '+k);
        result.push(body+raw.slice(pos,i+1));
      }
    } else if(depth===1 && row && i>=pos) {
      const key=JSON.parse(t);
      if (!fields.has(key) || isDeepStrictEqual(row[key],source[index-1][key])) continue;
      const next=raw.slice(i+t.length,i+t.length+256).match(/^\s*:\s*(?=["\[])/);
      if(!next) continue;
      const valueStart=i+t.length+next[0].length;
      const array=Array.isArray(row[key]);
      const str=array ? /\[(?:[^\[\]"]|"(?:\\.|[^"\\])*")*\]/y : /"(?:\\.|[^"\\])*"/y;
      str.lastIndex=valueStart;
      const value=str.exec(raw);
      assert.ok(value && !changed.has(key) && isDeepStrictEqual(JSON.parse(value[0]),source[index-1][key]),
        '重复或不匹配的显示字段 '+row.strName+' '+key+' @'+start);
      let item=0;
      // The plot tables mix display strings with commands in flat arrays. Preserve
      // the original escapes and separators of every element we did not edit.
      const encoded=array ? value[0].replace(/"(?:\\.|[^"\\])*"|\bnull\b/g,original=>{
        const replacement=row[key][item++];
        return JSON.parse(original)===replacement?original:JSON.stringify(replacement);
      }) : JSON.stringify(row[key]);
      if(array)assert.equal(item,row[key].length,row.strName+' '+key+' 未识别的数组值');
      body+=raw.slice(pos,valueStart)+encoded;
      pos=str.lastIndex;
      changed.add(key);
    }
  }
  assert.equal(index,source.length);
  assert.equal(result.length,edited.size);
  const encoded='[\n'+result.join(',\n')+'\n]\n';
  assert.deepEqual(JSON.parse(encoded),source.filter(r=>edited.has(r.strName)).map(r=>edited.get(r.strName)));
  return encoded;
}

function nativeData(dataDir, entries) {
  const out = new Map(), seen = new Set(), files = new Map();
  for (const e of entries) {
    const {file, id, field, en, zh, index} = e;
    const plotIndex=plotArrays.has(file)&&plotArrays.get(file)===field;
    const note=file===noteFile && field==='aCustomInfos';
    const indexed=plotIndex||note||file===simpleFile||file===panel;
    const label = [file,id,field].join(':')+(indexed?'['+index+']':'');
    assert.ok(allowed.get(file)?.has(field), '禁止修改 ' + label);
    if(file===simpleFile){
      assert.ok(id==='Simple Conditions' && Number.isSafeInteger(index) && index>=0 && [1,2].includes(index%7),label);
    } else if(file===panel){
      assert.ok(Number.isSafeInteger(index)&&index>0&&index%2===1,label+' 必须指向面板值');
    } else if(note){
      assert.ok(id==='SOCOrgToDosWithPDANotes' && index===0 && [en,zh].every(s=>/^PDANotesAdd=[^=]*$/.test(s)),label);
      const boxes=s=>s.match(/\[[ x]\]/g);
      assert.deepEqual(boxes(zh),boxes(en),label);
    } else if(plotIndex) {
      assert.ok(Number.isSafeInteger(index)&&index>=0&&visibleArrayItem(file,en)&&visibleArrayItem(file,zh),'非法剧情文本 '+label);
      if(file!==plots)assert.equal(en.split('|')[0],zh.split('|')[0],'禁止更改剧情指令 '+label);
    } else assert.equal(index,undefined,'非数组字段禁止指定下标 '+label);
    assert.ok(typeof id === 'string' && id.length && !seen.has(label), '重复或缺少 ID ' + label);
    seen.add(label);
    if (!files.has(file)) {
      const rows = read(path.join(dataDir,file));
      assert.ok(Array.isArray(rows), file);
      files.set(file,rows);
      out.set(file,new Map());
    }
    const hits = files.get(file).filter(r => r.strName === id);
    assert.equal(hits.length,1,label + ' 未找到唯一记录');
    if(statusFiles.includes(file))assert.ok(hits[0].nDisplaySelf>0||hits[0].nDisplayOther>0,'禁止改动隐藏状态 '+label);
    const original=hits[0][field];
    if(file===simpleFile){
      const start=index-index%7;
      assert.ok(Number(original[start+3])>0||Number(original[start+4])>0,'禁止改动隐藏状态 '+label);
    }
    if(file===panel){
      assert.ok(Array.isArray(original)&&original.length%2===0&&index<original.length&&
        original.every((s,i)=>typeof s==='string'||(i%2===1&&s===null)),label);
      assert.ok(panelKeys.has(original[index-1])&&original[index]?.trim()&&original[index]!=='PDA',
        label+' 拒绝面板配置、空值或保留缩写');
    } else if(indexed)assert.ok(Array.isArray(original)&&original.every(s=>typeof s==='string')&&index<original.length,label);
    assert.equal(indexed?original[index]:original,en,label + ' 英文已更新，请重新校对');
    checkText(e,label);
    const copies = out.get(file);
    if (!copies.has(id)) copies.set(id,{...hits[0]});
    const target=copies.get(id);
    if(indexed){
      if(target[field]===original)target[field]=original.slice();
      target[field][index]=zh;
    }else target[field]=zh;
  }
  // The loading order of related game objects may be significant.
  for (const [file,changes] of out) {
    out.set(file,new Map(files.get(file).filter(r=>changes.has(r.strName)).map(r=>[r.strName,changes.get(r.strName)])));
  }
  return out;
}

function uiData(values, entries) {
  assert.ok(Array.isArray(values) && values.length % 2 === 0, '原版字符串表格式异常');
  const out = new Map();
  for (const e of entries) {
    checkText(e,e.key || e.en);
    if (e.key) {
      const source = values.filter((v,i) => i%2===1 && values[i-1] === e.key);
      assert.deepEqual(source,[e.en], e.key + ' 当前版本已变化或键不唯一');
    }
    const key = e.en.toLowerCase();
    assert.ok(!out.has(key), '重复显示文字 ' + key);
    out.set(key,e.zh);
  }
  return out;
}

// The game uses alternating keys and values. Never collapse duplicate keys or reorder rows.
function localizeStrings(source, entries) {
  assert.ok(source.length===1 && source[0].strName==='Game Strings','字符串表结构变化');
  const original=source[0].aValues;
  assert.ok(Array.isArray(original) && original.length%2===0,'键值对不完整');
  const pending=new Map();
  for (const e of entries) {
    assert.ok(/^(?:GUI|ATC|COMMS|NAV_LOG|PDA_TIMER|PDA_VIZ|TRADE|Bounty_TXT|AI_PATHFIND|AI_REL|AUTOPAUSE|COMBAT|CREW|DAMAGE_DESC|ERROR|IA_FAIL|JOB|LOAD|LOG|OBJECTIVE|OBJV|PLOT|QAB_IA_TITLE|ROOM_NAME|SHIFT|SHIP|SOCIAL_STAKES|TASK_RATE|TOOLTIP|WEAPON)_\w+$/.test(e.key) ||
      /^(?:NAV_BOARDING_LEO|MONTH(?:[1-9]|1[012])|ADS_PREFIX|NEWS_SUFFIX|NOT_APPLICABLE|DONE|LEDGER_PAYOR_CERES_PLOT_INCOME)$/.test(e.key),'无效的显示键 '+e.key);
    assert.ok(!pending.has(e.key),'重复的显示键 '+e.key);
    checkText(e,e.key);
    pending.set(e.key,e);
  }
  const values=original.slice(), found=new Set();
  for (let i=0;i<original.length;i+=2) {
    const key=original[i], e=pending.get(key);
    if (!e) continue;
    assert.equal(original[i+1],e.en,'界面原文变化 '+key);
    values[i+1]=e.zh;
    found.add(key);
  }
  assert.equal(found.size,pending.size,'缺少键 '+[...pending.keys()].filter(k=>!found.has(k)));
  return [{...source[0],aValues:values}];
}

function runtimeTable(data,values,ui,labels) {
  const index=new Map();
  for (const e of labels) {
    assert.ok(e.en.length<=256 && e.en.match(/^\s*|\s*$/g).join()===e.zh.match(/^\s*|\s*$/g).join(), '运行期匹配长度或空白不符 '+e.id);
    if(e.file===ledger) {
      // Two IDs occur twice each. Never override these records or make one stand in for the other.
      assert.equal(e.id,duplicateFine);
      assert.equal(e.field,'strDesc');
      const original=read(path.join(data,ledger));
      for(const id of [duplicateFine,duplicateFine+'Debt']){
        const copies=original.filter(r=>r.strName===id);
        assert.equal(copies.length,2,id);
        assert.deepEqual(copies[0],copies[1],id);
        assert.equal(copies[0].strDesc,e.en,id);
      }
      continue;
    }
    assert.ok(labelSources.has(e.file)||e.file===transit||e.file===manuals,'不支持此名称来源 '+e.file);
    if (!index.has(e.file)) {
      const rows=new Map();
      for (const r of read(path.join(data,e.file))) rows.set(r.strName,rows.has(r.strName)?null:r);
      index.set(e.file,rows);
    }
    const obj=index.get(e.file).get(e.id);
    if(e.file===transit){
      assert.ok(obj&&e.field==='strLabelNameOptional'&&Number.isSafeInteger(e.index)&&
        obj.aConnections[e.index]?.strLabelNameOptional===e.en&&e.en!=='MVOL_Lab',e.id);
    }else if(e.file===manuals){
      // Only even slots are tab captions. Odd slots are manual image directories.
      assert.ok(obj&&e.field==='aValues'&&Number.isSafeInteger(e.index)&&e.index%2===0&&obj.aValues[e.index]===e.en,e.id);
    }else{
      assert.ok(['strNameShort','strNameFriendly'].includes(e.field));
      assert.ok(obj && obj[e.field]===e.en, '显示名称变更或 ID 不唯一 '+e.id);
    }
  }
  // UI literals have no native string key. Each is also checked against the
  // named CIL method in the pinned game build by verify.ps1.
  const extra=['hud','legacy-labels','hud-extra','asset-labels','extra-assets16','extra-live16'].flatMap(load);
  return uiData(values,[...ui,...[...labels,...extra].map(e=>({...e,en:e.en.trim(),zh:e.zh.trim()}))]);
}

function assetLabels(data,entries=['asset-labels','extra-assets16','extra-live16'].flatMap(load)){
  const {readDisplay}=require('./asset-labels.cjs');
  const rows=new Map();
  for(const e of entries){
    assert.ok(['level0','level1','level2','sharedassets0.assets','resources.assets'].includes(e.asset)&&Number.isSafeInteger(e.pathID),'非法资源来源');
    if(!rows.has(e.asset))rows.set(e.asset,readDisplay(path.resolve(data,'../..',e.asset)));
    const row=rows.get(e.asset).get(e.pathID);
    assert.equal(row?.en,e.en,e.asset+' #'+e.pathID+' 文字已变化');
    assert.ok(e.en.trim().length<=1024);
    assert.deepEqual(e.zh.match(/^\s+|\s+$/g),e.en.match(/^\s+|\s+$/g),e.en);
    checkText(e,e.en);
  }
  return rows;
}

function shipTable(data,entries=load('ship-text')){
  const files=new Map(), seen=new Set();
  for(const e of entries){
    assert.ok(/^ships\/[^\\/:]+\.json$/i.test(e.file)&&['designation','description'].includes(e.field),e.file);
    if(!files.has(e.file))files.set(e.file,read(path.join(data,e.file)));
    assert.ok(files.get(e.file).some(r=>r[e.field]===e.en),'船只原文已变化 '+e.file);
    const key=e.field+'|'+e.en.trim().toLowerCase();
    assert.ok(!seen.has(key)&&e.en.length<=1024&&!['w','----'].includes(e.en.trim()),key);
    seen.add(key);
    assert.deepEqual(e.zh.match(/^\s+|\s+$/g),e.en.match(/^\s+|\s+$/g),e.file);
    checkText({en:e.en.replaceAll('\r\n','\n'),zh:e.zh.replaceAll('\r\n','\n')},e.file);
  }
  return ['designation','description'].flatMap(field=>[
    '    internal static readonly Dictionary<string,string> Ship'+(field==='designation'?'Class':'Text')+' = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {',
    ...entries.filter(e=>e.field===field).map(e=>'        { '+JSON.stringify(e.en.trim())+', '+JSON.stringify(e.zh.trim())+' },'),
    '    };'
  ]);
}

// Body names double as orbital references. Match the stock records exactly and
// emit display-only tables, never a copy of star_system.json or a ship template.
function atlasTable(data,bodies=load('bodies'),explicit=load('stations'),defaults=load('station-defaults'),groups=load('factions')){
  const [system]=read(path.join(data,'star_systems/star_system.json'));
  const anchors=new Set(['OKLGAsteroidFieldCentral','CeresAsteroidFieldCentral','BCRS_Anchor']);
  const beacons=new Set(['OKLG_NAV0','OKLG_NAV1','OKLG_NAV2','OKLG_NAV3','OKLG_ATC','VENC_GRN']);
  const tables={Bodies:new Map(),Stations:new Map(),StationNames:new Map(),Factions:new Map()};
  function match(rows,stock,name,keep=new Set(),group){
    const keys=new Map(stock);
    assert.equal(keys.size,stock.length,'重复的原版编号 '+name);
    for(const row of rows){
      const {id,en,zh}=row;
      assert.equal(row.group,group,id);
      assert.ok(keys.has(id)&&en===keys.get(id)&&en,name+' 原文或编号不匹配 '+id);
      keys.delete(id);
      if(name==='Stations'){
        assert.ok(!tables.StationNames.has(id),'重复的站点编号 '+id);
        tables.StationNames.set(id,en);
      }
      if(keep.has(id)){
        assert.equal(zh,en,'保留原版代号 '+id);
        continue;
      }
      checkText(row,name+' '+id);
      assert.match(zh,/\p{Script=Han}/u,id);
      assert.doesNotMatch(zh,/[\r\n<>]/,id);
      const numbers=s=>s.match(/#|\d+/g)||[];
      assert.deepEqual(numbers(en),numbers(zh),'名称中的编号变化 '+id);
      if(tables[name].has(en))assert.equal(tables[name].get(en),zh,'同名译法不一致 '+en);
      tables[name].set(en,zh);
    }
    assert.equal(keys.size,0,name+' 缺少 '+[...keys.keys()].join(', '));
  }
  match(bodies,system.aSpawnBodies.map(r=>[r.strName,r.strName]),'Bodies',anchors);
  const stations=system.aSpawnStations;
  match(explicit,stations.filter(r=>r.strPublicName).map(r=>[r.strName,r.strPublicName]),'Stations',beacons);
  match(defaults,stations.filter(r=>!r.strPublicName).map(r=>{
    assert.match(r.strShipType,/^[\w .-]+$/);
    const [ship]=read(path.join(data,'ships',r.strShipType+'.json'));
    return [r.strName,ship.publicName];
  }),'Stations',beacons);
  assert.equal(groups.length,system.aFactions.length+system.aComps.length);
  match(groups.filter(r=>r.group==='aFactions'),system.aFactions.map(r=>[r.strName,r.strNameFriendly]),'Factions',undefined,'aFactions');
  match(groups.filter(r=>r.group==='aComps'),system.aComps.map(r=>[r.strRegID??r._strName,r._strName]),'Factions',undefined,'aComps');
  tables.Nav=new Map();
  for(const row of load('nav-display')){
    const {en,zh}=row;
    const collision=en.includes('with ');
    const tokens=collision?['{body}','{time}']:en.startsWith('ALL CLEAR:')?['{body}','{dist}']:[];
    assert.deepEqual((zh.match(/\{[^}]*\}/g)||[]).sort(),tokens,en);
    assert.ok(!tables.Nav.has(en),en);
    checkText({...row,zh:zh.replace(/\{[^}]*\}/g,'')},en);
    tables.Nav.set(en,zh);
  }
  return tables;
}

function speechTable(data,entries,pronouns=load('pronouns')){
  const [grammar]=read(path.join(data,'tokens/grammar.json'));
  const forms=new Map(),sentences=new Set(),contacts=new Map();
  const keys=['subj','pos','obj','reflexive'];
  assert.deepEqual(grammar.tokens.slice(0,4),keys);
  assert.equal(pronouns.length,24);
  for(const [i,r] of pronouns.entries()){
    const group=Math.floor(i/6);
    assert.equal(r.category,keys[group]);
    assert.equal(r.person,i%6);
    assert.equal(r.en,grammar.tokens2[group][r.person]);
    checkText(r,r.category+' '+r.person);
    assert.match(r.zh,/^(?:(?:我|你|他|她|TA|它)的?|自己)$/u);
    if (!forms.has(r.category)) forms.set(r.category,[]);
    forms.get(r.category).push(r);
  }
  // Only admit entire Chinese strings included in this build. Plot overrides
  // are stored as "strDesc|text" but GrammarUtils receives just the value.
  const token=/\[(?:us|them|3rd|racing_icon)(?:-(?:subj|obj|pos|reflexive))?\]/;
  for (const r of entries) {
    if ([careers,homeworlds].includes(r.file))contacts.set(r.en,r.zh);
    if (!token.test(r.zh)) continue;
    const s=r.zh.replace(/^strDesc\|/,'');
    if (r.field==='strDesc' && r.id==='ACTFeedItem') {
      // The game copies the parsed offsets and discards only the last token
      // when it substitutes a part or a battery of arbitrary length.
      assert.deepEqual(s.match(/\[[^\]]+\]/g),['[us]','[them]','[object]'],r.id);
    }
    assert.match(s,/\p{Script=Han}/u,r.id);
    assert.doesNotMatch(s,/\[they-obj\]/,r.id);
    sentences.add(s);
  }
  for (const r of simpleSources.flatMap(load)) {
    if (/^(?:REL|IsStrata)/.test(r.id))contacts.set(r.name,r.zhName);
  }
  // Hidden tags can still be displayed as legal status. Never export them
  // as editable conditions or expose them to the general label dictionary.
  const values=read(path.join(data,simpleFile))[0].aValues;
  for (const [id,en,zh] of [['IsStrataCitizen','Citizen','公民'],['IsStrataPermRes','Perm Res','永久居民']]){
    const i=values.indexOf(id);
    assert.ok(i>=0 && i%7===0 && values[i+1]===en,id);
    contacts.set(en,zh);
  }
  assert.equal(contacts.size,89);
  return {sentences,forms,contacts};
}

function contactStatus(data,ui){
  const filters=read(path.join(data,'loot/loot.json')).filter(r=>/^CONDSocialGUIFilter/.test(r.strName));
  const ids=new Set(filters.flatMap(r=>r.aCOs.map(s=>s.split('=')[0])));
  assert.equal(ids.size,791);
  const result=new Map();
  function add(id,en,zh){
    assert.ok(ids.delete(id)&&en&&zh,id);
    if (result.has(en)) assert.equal(result.get(en),zh,en);
    result.set(en,zh);
  }
  for(const r of simpleSources.flatMap(load))if(ids.has(r.id))add(r.id,r.name,r.zhName);
  const dir=path.join(data,'conditions');
  for(const file of fs.readdirSync(dir).filter(f=>f.endsWith('.json')).sort()){
    for(const r of read(path.join(dir,file))){
      if(!ids.has(r.strName)||r.strName==='AntiHypoVStim2')continue;
      const en=r.strNameFriendly.trim();
      const high=['CannabisHigh','CannabisIndicaHigh'].includes(r.strName);
      if(high)assert.equal(en,'High');
      add(r.strName,en,high?'大麻陶醉状态':ui.get(en.toLowerCase()));
    }
  }
  assert.deepEqual([...ids],['AntiHypoVStim2']);
  return result;
}

function speechCode(data,entries,labels,ui){
  const {sentences,forms,contacts}=speechTable(data,entries);
  // A trigger may list raw IDs instead of Condition.strNameFriendly.
  // Scope the ID lookup to parsed requirements to protect names in prose.
  const conditionPairs=[
    ...labels.filter(e=>e.file.startsWith('conditions/') && e.field==='strNameFriendly').map(e=>[e.id,e.zh]),
    ...simpleSources.flatMap(load).map(e=>[e.id,e.zhName]),
    ...Object.entries(load('condition-ids25'))
  ];
  assert(conditionPairs.every(([id,value])=>id && value));
  assert.equal(new Map(conditionPairs).size,conditionPairs.length,'duplicate condition id');
  const quote=s=>JSON.stringify(s);
  const storyTokens=entries.filter(e=>e.field==='strDesc' && /\[us-(?:custom-|homeworld\]|shipname\])/.test(e.zh));
  assert.equal(storyTokens.length,8);
  const shipTokens=new Set(entries.filter(e=>e.field==='strDesc' && /\[(?:us|them)-shipfriendly\]/.test(e.zh)).map(e=>e.zh));
  assert.equal(shipTokens.size,20);
  const lines=[
    '    internal static readonly HashSet<string> ShipTokens = new HashSet<string>(StringComparer.Ordinal) {',
    ...[...shipTokens].map(s=>'        '+quote(s)+','),'    };',
    '    internal static readonly HashSet<string> StoryTokens = new HashSet<string>(StringComparer.Ordinal) {',
    ...storyTokens.map(e=>'        '+quote(e.zh)+','),'    };',
    '    internal static readonly HashSet<string> Conditions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {',
    ...labels.filter(e=>e.file.startsWith('conditions/')).map(e=>'        '+quote(e.en.trim())+','),
    '    };',
    '    internal static readonly Dictionary<string,string> ConditionDisplayById = new Dictionary<string,string>(StringComparer.Ordinal) {',
    ...conditionPairs.map(([id,zh])=>[id,id==='DcWoundBlunt04'?'骨折':zh]).map(([id,zh])=>'        { '+quote(id)+', '+quote(zh)+' },'),'    };',
    '    internal static readonly Dictionary<string,string> ContactTerms = new Dictionary<string,string>(StringComparer.Ordinal) {',
    ...[...contacts].map(([en,zh])=>'        { '+quote(en)+', '+quote(zh)+' },'),'    };',
    '    internal static readonly Dictionary<string,string> ContactStatus = new Dictionary<string,string>(StringComparer.Ordinal) {',
    ...[...contactStatus(data,ui)].map(([en,zh])=>'        { '+quote(en)+', '+quote(zh)+' },'),'    };',
    '    internal static readonly HashSet<string> Sentences = new HashSet<string>(StringComparer.Ordinal) {',
    ...[...sentences].map(s=>'        '+quote(s)+','),'    };'
  ];
  for(const [name,lang] of [['FormsEn','en'],['FormsZh','zh']]){
    lines.push('    internal static readonly Dictionary<string,string[]> '+name+' = new Dictionary<string,string[]>(StringComparer.Ordinal) {',
      ...[...forms].map(([category,rows])=>'        { '+quote(category)+', new string[] { '+rows.map(r=>quote(r[lang])).join(', ')+' } },'),'    };');
  }
  return lines;
}

// Combat and status logs are formatted from the original records. Do not
// override loot probabilities, hit locations, attack modes or condition rules.
function logTable(data,ui,entries,verbs=load('combat-verbs'),special=load('attack-terms')){
  const rows=f=>read(path.join(data,f));
  const loot=rows('loot/loot_wounds.json').filter(r=>r.strType==='text');
  const impacts=new Map(),sites=new Map(),attacks=new Map(),expired=new Map(),fixed=new Map();
  const colors=new Set();
  assert.deepEqual(loot.map(r=>r.strName),['TXTBluntVerbs','TXTCutVerbs']);
  assert.equal(verbs.length,20);
  for(const v of verbs){
    const r=loot.find(r=>r.strName===v.id);
    assert.ok(r && Number.isSafeInteger(v.index) && r.aCOs[v.index]===v.en+'=1.0x1',v.en);
    checkText(v,v.id);
    assert.match(v.zh,/^\p{Script=Han}+$/u);
    assert.ok(!impacts.has(v.en),v.en);
    impacts.set(v.en,v.zh);
  }
  assert.equal(loot.flatMap(r=>r.aCOs).length,impacts.size);
  const parts=rows('condowners/condowners_wounds.json');
  const wounds=rows('wounds/wounds.json');
  assert.equal(wounds.length,20);
  for(const wound of wounds){
    assert.equal(wound.strLootBluntVerbs,'TXTBluntVerbs');
    if(wound.strLootCutVerbs)assert.equal(wound.strLootCutVerbs,'TXTCutVerbs');
    const site=parts.find(p=>p.strName===wound.strName).strNameFriendly.toLowerCase();
    assert.ok(ui.has(site),site);
    sites.set(site,ui.get(site));
  }
  const sources=['attackmodes','attackmodes_plots'].flatMap(n=>rows('attackmodes/coAttacks/'+n+'.json'));
  assert.equal(special.length,2);
  for(const s of special){
    checkText(s,s.id);
    assert.ok(sources.some(r=>r.strName===s.id && r.strNameFriendly===s.en) &&
      ['AModeDefaultFire','AModeShipRay'].includes(s.id),s.id);
  }
  for(const r of sources){
    if (r.strName==='AModeBlank')continue;
    const en=r.strNameFriendly,zh=special.find(s=>s.id===r.strName)?.zh??ui.get(en.toLowerCase());
    assert.ok(zh,en);
    attacks.set(en,zh);
  }
  assert.equal(attacks.size,71);

  // A condition ending and starting may have identical translated descriptions.
  // Only name the ended condition when its description identifies it uniquely.
  const register=(zh,name,color)=>{
    assert.ok(zh&&name,zh);
    colors.add((color??'')+'Remove');
    let map,key;
    if(/^\[us\][^\[]+$/.test(zh)){map=expired;key=zh.slice(4);}
    else if(!zh.includes('[')){map=fixed;key=zh;}
    else return;
    map.set(key,map.has(key)&&map.get(key)!==name ? null : name);
  };
  const desc=new Map(entries.filter(r=>r.field==='strDesc'&&r.file.startsWith('conditions/')).map(r=>[r.file+'|'+r.id,r.zh]));
  for(const file of fs.readdirSync(path.join(data,'conditions')).filter(f=>f.endsWith('.json')).sort()){
    for(const r of rows('conditions/'+file)){
      if (r.nDisplaySelf!==2 && r.nDisplayOther!==2)continue;
      const name=r.strName==='DcWoundBlunt04'?'骨折':r.strNameFriendly==='High'?'大麻陶醉状态':ui.get(r.strNameFriendly.trim().toLowerCase());
      register(desc.get('conditions/'+file+'|'+r.strName),name,r.strColor);
    }
  }
  const values=rows(simpleFile)[0].aValues;
  for(const r of simpleSources.flatMap(load)){
    const i=values.indexOf(r.id);
    if (Number(values[i+3])===2||Number(values[i+4])===2)register(r.zhDesc,r.zhName,values[i+5]);
  }
  for(const map of [expired,fixed])for(const [key,term] of map)if(!term)map.delete(key);
  return {impacts,sites,attacks,expired,fixed,colors};
}

function logCode(data,ui,entries){
  const {impacts,sites,attacks,expired,fixed,colors}=logTable(data,ui,entries);
  const pairs={Impacts:impacts,HitSites:sites,Attacks:attacks,Expired:expired,ExpiredFixed:fixed};
  return [
    '    internal static readonly HashSet<string> EndColors = new HashSet<string>(StringComparer.Ordinal) { '+
      [...colors].map(s=>JSON.stringify(s)).join(', ')+' };',
    ...Object.entries(pairs).flatMap(([name,map])=>[
      '    internal static readonly Dictionary<string,string> '+name+' = new Dictionary<string,string>(StringComparer.Ordinal) {',
      ...[...map].map(([en,zh])=>'        { '+JSON.stringify(en)+', '+JSON.stringify(zh)+' },'),'    };'
    ])
  ];
}

function mfdTable(rows=load('mfd')){
  const result=[],seen=new Set();
  const format=s=>s.match(/<\/?(?:color|size|b|i)(?:=[^<>\n]+)?>|[<>]|^\s+|\s+$/g)||[];
  for(const row of rows){
    assert.ok(['line','prefix','suffix'].includes(row.kind)&&row.en&&row.zh&&row.zh!==row.en,row.en);
    assert.ok(!seen.has(row.en),'重复的 MFD 短语 '+row.en);
    seen.add(row.en);
    assert.deepEqual(format(row.zh),format(row.en),row.en);
    assert.doesNotMatch(row.zh,/[\x00-\x1F\uFFFD]/);
  }
  for(const kind of ['Line','Prefix','Suffix']){
    const items=rows.filter(e=>e.kind===kind.toLowerCase()).sort((a,b)=>b.en.length-a.en.length);
    result.push('    internal static readonly Dictionary<string,string> Mfd'+kind+' = new Dictionary<string,string>(StringComparer.Ordinal) {',
      ...items.map(e=>'        { '+JSON.stringify(e.en)+', '+JSON.stringify(e.zh)+' },'),'    };');
  }
  return result;
}

// Generate the individual fragments used by the stock UI from the same bilingual
// entries as the native string table. Never guess boundaries in arbitrary prose.
function dynamicTable(data) {
  const keyed=new Map(allStrings().map(e=>[e.key,e]));
  const text=(k,lang)=>keyed.get(k)[lang];
  const states=lang=>[text('TRADE_PRISTINE',lang),...[0,1,2,3].map(i=>
    text('TRADE_REFURBISHED',lang)+text('DAMAGE_DESC_'+i,lang))];
  const connections=read(path.join(data,transit)).flatMap(r=>r.aConnections);
  const routes=connections.filter(c=>c.strTargetRegID?.endsWith('|')).map(c=>c.strLabelNameOptional);
  const stops=[...new Set(connections.map(c=>c.strLabelNameOptional).filter(Boolean))];
  const slots=load('compartments').filter(e=>e.file==='slots/slots.json');
  const names=new Map(slots.flatMap(e=>[[e.en,e.zh],[e.zh,e.zh]]));
  const list=a=>a.map(s=>JSON.stringify(s)).join(', ');
  const literal=(name,values)=>'    internal static readonly string[] '+name+' = { '+list(values)+' };';
  return [
    literal('TermsEn',states('en')),literal('TermsZh',states('zh')),
    literal('Trades',['en','zh'].map(lang=>text('GUI_TRADE_LOG_BUY',lang))),
    ...['en','zh'].map(lang=>literal(lang==='en'?'BlockedEn':'BlockedZh',
      [0,1,2].map(i=>text('GUI_INV_SLOT_BLOCKED_'+i,lang)))),
    literal('TransitWithId',[...new Set(routes)]),
    '    internal static readonly HashSet<string> TransitStops = new HashSet<string>(StringComparer.Ordinal) { '+list(stops)+' };',
    '    internal static readonly Dictionary<string,string> Fragments = new Dictionary<string,string>(StringComparer.Ordinal) {',
    ...load('hud-fragments').map(e=>'        { '+list([e.en,e.zh])+' },'),'    };',
    '    internal static readonly Dictionary<string,string> Goods = new Dictionary<string,string>(StringComparer.Ordinal) {',
    ...load('cargo-goods').filter(e=>e.file===cargoFiles[0]).map(e=>'        { '+list([e.id,e.zh])+' },'),'    };',
    '    internal static readonly Dictionary<string,string> Slots = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {',
    ...[...names].map(pair=>'        { '+list(pair)+' },'),'    };'
  ];
}
function itemIdTable(data,ui) {
  const rows=file=>read(path.join(data,file));
  const owners=[...equipmentFiles,'condowners/condowners_chargers.json'].flatMap(rows);
  const {direct,scoped}=require('./item-ids.cjs')(owners,overlayFiles.flatMap(rows),ui,load('item-ids'));
  const port=rows(simpleFile)[0].aValues;
  const index=port.indexOf('IsMooringPort');
  assert.ok(index>=0 && index%7===0 && port[index+1]==='Mooring Port');
  direct.set(port[index+1],direct.get('MooringPort'));
  for(const id of ['SysLootSpawner','SysLootSpawnerLot']) {
    const short=owners.find(r=>r.strName===id).strNameShort;
    assert.ok(short && !ui.has(short.toLowerCase()) && !direct.has(short));
    direct.set(short,direct.get(id));
  }
  return {FallbackNames:direct,ItemIds:scoped};
}

function displayIds(data,ui,entries) {
  const ids = {
    StatusIds:require('./status-ids.cjs')(data,ui,load,read),
    TaskIds:require('./task-ids.cjs')(data,ui,load,read),
    StoryIds:require('./story-ids.cjs')(data,ui,load,read,entries)
  };
  const used=new Set();
  for (const table of Object.values(ids)) for (const [key,value] of table) {
    assert.ok(!used.has(key) && !ui.has(key.toLowerCase()),'ambiguous display ID '+key);
    assert.ok(value && value===value.trim() && !/[<>\[\]{}\r\n]/.test(value),key);
    used.add(key);
  }
  return ids;
}

function generate(gameDir) {
  const data = path.resolve(gameDir,'Ostranauts_Data/StreamingAssets/data');
  const entries = allEntries(data);
  const records = nativeData(data,entries);
  const source=read(path.join(data,'strings/strings.json'));
  const strings=localizeStrings(source,allStrings());
  const labels = allLabels();
  // The career grid can strip the English prefix. Its tooltip and the change
  // list can retain the full name, including names from conditions_simple.
  const skillNames=[
    ...labels.filter(e=>e.file==='conditions/conditions.json'&&e.id.startsWith('Skill')).map(e=>[e.en,e.zh]),
    ...load('simple-skills').filter(e=>e.id.startsWith('Skill')).map(e=>[e.name,e.zhName])
  ];
  assert.equal(new Map(skillNames).size,82);
  const skills=new Map();
  for(const [en,zh] of skillNames) {
    assert.doesNotMatch(zh,/^(?:精通|擅长|熟悉|熟练)/,en);
    for(const key of [en,en.replace(/^(?:Skilled in |Skilled |Fluent in )/,'')]) {
      if(skills.has(key))assert.equal(skills.get(key),zh,key);
      skills.set(key,zh);
    }
  }
  const traitIds=new Set(read(path.join(data,'traitscores/traitscores.json'))[0].aValues
    .filter(v=>v.endsWith(',1')).map(v=>v.split(',')[0]));
  for(const e of labels)if(e.file==='conditions/conditions.json'&&traitIds.has(e.id)) {
    if(skills.has(e.en))assert.equal(skills.get(e.en),e.zh,e.en);
    skills.set(e.en,e.zh);
  }
  const assets=assetLabels(data);
  const scene=assets.get('level2');
  const filler=scene.get(7651).en;
  assert.ok(filler.startsWith('Lorem ipsum dolor sit amet, ') && filler.length===694);
  assert.equal(filler,assets.get('resources.assets').get(39567).en);
  for(const [id,prefab,labels] of [[8261,34653,['<ATC UPLINK','<STATUS','<EMERG']],[8377,36206,['NAV IDENT>','MESSAGE LOG>']]]){
    const text=scene.get(id).en;
    assert.equal(text,assets.get('resources.assets').get(prefab).en);
    for(const caption of labels)assert.ok(text.includes('>'+caption+'</color>'));
  }
  const [credits]=load('credits16');
  assert.equal(assets.get(credits.asset).get(credits.pathID).en,'Main Credits');
  checkText(credits,'GUIGameCredits');
  assert.equal(credits.en.length,3963);
  const shipsDisplay=shipTable(data);
  const atlas=Object.entries(atlasTable(data)).flatMap(([name,values])=>[
    '    internal static readonly Dictionary<string,string> '+name+' = new Dictionary<string,string>(StringComparer.Ordinal) {',
    ...[...values].map(([en,zh])=>'        { '+JSON.stringify(en)+', '+JSON.stringify(zh)+' },'),'    };'
  ]);
  const ui = runtimeTable(data,source[0].aValues,load('ui'),labels);
  const pages=require('./manual-table.cjs')(data,read(path.join(data,manuals))[0],load('tutorial17').concat(load('fusion17')),ui);
  const loading=new Map();
  for(const e of load('loading-screen')){
    checkText(e,e.en);
    if(loading.has(e.en))assert.equal(loading.get(e.en),e.zh);
    loading.set(e.en,e.zh);
  }
  const dir = path.join(root,'build/generated');
  const write = (file,obj) => {
    const dest = path.join(dir,file);
    fs.mkdirSync(path.dirname(dest), {recursive:true});
    fs.writeFileSync(dest,typeof obj === 'string' ? obj : JSON.stringify(obj,null,2)+'\n');
  };
  let count = 0;
  for (const [file,rows] of records) {
    const output=dataFiles.includes(file)
      ? spliceRecords(sourceText(path.join(data,file)),rows,allowed.get(file))
      : [...rows.values()];
    write('OstraCNPreview/data/'+file,output);
    count += rows.size;
  }
  write('OstraCNPreview/data/strings/strings.json',strings);
  write('OstraCNPreview/mod_info.json',[{
    strName:'OstraCN 简体中文汉化',strAuthor:'月之神社同人社团',strModURL:'https://github.com/byayoi-org/OstraCN',
    strGameVersion:'1.1.0.13',strModVersion:version,
    strNotes:'由月之神社同人社团开发维护。https://byayoi.org/　按 Shift+F10 切换中英文，左右 Shift 键均可。默认中文，游戏会记住上次选择。历史消息可能保留生成时的语言。含主菜单、角色创建、教程、手册、告示、船员职责、随机遭遇、战斗日志、零工与剧情。需搭配 OstraCN 字体与显示插件。'
  }]);
  const pairs = [...ui].map(([en,zh]) => '        { '+JSON.stringify(en)+', '+JSON.stringify(zh)+' },');
  write('Table.g.cs',[
    'using System;', 'using System.Collections.Generic;',
    'namespace OstraCN { internal static class Table {',
    '    internal const string Version = "'+version+'";',
    '    internal const string CreditsEn = '+JSON.stringify(credits.en)+';',
    '    internal const string CreditsZh = '+JSON.stringify(credits.zh)+';',
    '    internal const string CrewPlaceholder = '+JSON.stringify(filler)+';',
    '    internal const string AtcLeft = '+JSON.stringify(scene.get(8261).en)+';',
    '    internal const string AtcRight = '+JSON.stringify(scene.get(8377).en)+';',
    '    internal static readonly Dictionary<string,string> Labels = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {',
    ...pairs,'    };',
    ...Object.entries({...itemIdTable(data,ui),...displayIds(data,ui,entries)}).flatMap(([name,table])=>[
      '    internal static readonly Dictionary<string,string> '+name+' = new Dictionary<string,string>(StringComparer.Ordinal) {',
      ...[...table].map(([id,zh])=>'        { '+JSON.stringify(id)+', '+JSON.stringify(zh)+' },'),'    };'
    ]),
    '    internal static readonly Dictionary<string,string[]> Manuals = new Dictionary<string,string[]>(StringComparer.Ordinal) {',
    ...[...pages].map(([key,values])=>'        { '+JSON.stringify(key)+', new string[]{'+values.map(s=>JSON.stringify(s)).join(', ')+'} },'),'    };',
    ...require('./play-table.cjs').generate(data,load,pages,read(path.join(data,'guipropmaps/guipropmaps.json'))),
    '    internal static readonly Dictionary<string,string> CareerSkills = new Dictionary<string,string>(StringComparer.Ordinal) {',
    ...[...skills].map(([en,zh])=>'        { '+JSON.stringify(en)+', '+JSON.stringify(zh)+' },'),'    };',
    '    internal static readonly Dictionary<string,string> Loading = new Dictionary<string,string>(StringComparer.Ordinal) {',
    ...[...loading].map(([en,zh])=>'        { '+JSON.stringify(en)+', '+JSON.stringify(zh)+' },'),'    };',
    '    internal static readonly HashSet<string> Items = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {',
    ...labels.filter(e=>e.file.startsWith('condowners/')||overlayFiles.includes(e.file)).map(e=>'        '+JSON.stringify(e.en.trim())+','),
    '    };',...dynamicTable(data),...mfdTable(),...shipsDisplay,...atlas,...speechCode(data,entries,labels,ui),...logCode(data,ui,entries),
    ...require("./english-table.cjs")(entries,allStrings()),'} }',''
  ].join('\n'));
  console.log('Native records: %d, translated fields: %d, UI phrases: %d',count,entries.length,ui.size);
}
if (require.main === module) generate(process.argv[2]);
module.exports = {displayIds,itemIdTable,nativeData,uiData,checkText,localizeStrings,runtimeTable,load,sourceFiles,interfaceEntries,allStrings,version,
  dataFiles,dataFields,equipmentFiles,combatFiles,ships,careers,jobs,allLabels,allEntries,expandEntries,spliceRecords,
  encounters,encounterFiles,socialFiles,deviceFiles,plots,plotArrays,visibleArrayItem,sourceText,read,
  archives,archiveFiles,crimeFiles,pledgeFiles,pledgeActions,favors,storyFiles,storySources,
  simpleFile,simpleEntries,simpleSources,noteFile,objectiveFiles,workFiles,statusFiles,
  overlayFiles,overlayDescriptions,compartmentFiles,homeworlds,cargoFiles,ledger,duplicateFine,pdaEvents,
  news,ads,panel,panelKeys,manuals,transit,racingFiles,production,mfdTable,assetLabels,shipTable,atlasTable,speechTable,contactStatus,logTable};
