'use strict';
const {test} = require('node:test');
const assert = require('node:assert/strict');
const path = require('node:path');
const fs = require('node:fs');
const {nativeData,uiData,checkText,localizeStrings,runtimeTable,load,allEntries,allLabels,expandEntries,spliceRecords,interfaceEntries,allStrings,version,
  equipmentFiles,combatFiles,ships,careers,jobs,dataFields,archives,archiveFiles,crimeFiles,pledgeFiles,pledgeActions,favors,storyFiles,
  encounters,encounterFiles,socialFiles,deviceFiles,plots,plotArrays,read:readGame,sourceText,
  simpleFile,simpleEntries,simpleSources,workFiles,statusFiles,noteFile,objectiveFiles,
  overlayFiles,overlayDescriptions,compartmentFiles,homeworlds,cargoFiles,ledger,duplicateFine,pdaEvents,
  ads,news,panel,panelKeys,manuals,transit,racingFiles,production,assetLabels,shipTable,mfdTable,atlasTable} = require('./generate.cjs');
const data = path.resolve(process.argv[2], 'Ostranauts_Data/StreamingAssets/data');
const dir = path.resolve(__dirname, '..');
const read = p => JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/, ''));
const entries = allEntries(data);
const ui = read(path.join(dir,'translations/ui.json'));
const values = read(path.join(data,'strings/strings.json'))[0].aValues;
const {speechTable,contactStatus,logTable}=require('./generate.cjs');
const logUI=runtimeTable(data,values,ui,allLabels());
const logs=logTable(data,logUI,entries);

test('stock skill, status, task and story IDs resolve only as unambiguous display keys',()=>{
  const {displayIds,itemIdTable}=require('./generate.cjs');
  const {StatusIds,TaskIds,StoryIds}=displayIds(data,logUI,entries);
  const {FallbackNames,ItemIds}=itemIdTable(data,logUI);
  assert.equal(StatusIds.size,2357);
  assert.equal(TaskIds.size,2490);
  assert.ok(StoryIds.size>=3000);
  for(const table of [StatusIds,TaskIds,StoryIds]) for(const [id,zh] of table) {
    assert.ok(id.length<=160 && !ItemIds.has(id) && !FallbackNames.has(id),id);
    assert.match(zh,/\p{Script=Han}/u,id);
  }
  assert.equal(StatusIds.get('SkillEngSpaceship'),'飞船工程');
  assert.equal(StatusIds.get('DcWoundBlunt04'),'骨折');
  assert.equal(TaskIds.get('GetDressed'),'穿好衣服');
  assert.equal(TaskIds.get('Wall1x1Install'),'安装：舱壁');
  assert.equal(StoryIds.get('PLOT_MedHeist_Persuade'),'请求参与劫药');
  assert.equal(StoryIds.get('FFWDEventTendingShipParts'),'摆弄飞船零件');
  for(const raw of ['Death','Greeted','Broken','Zoom','BlankTutorial','ModSkillEngSpaceship','getdressed','MooringPort','[us]'])
    assert.ok(!StatusIds.has(raw) && !TaskIds.has(raw) && !StoryIds.has(raw),raw);
});
test('32 张遭遇图逐一核对，图注仅按图像路径匹配',()=>{
  const {captions}=require('./play-table.cjs'),rows=load('encounter-art18');
  const map=captions(data,rows);
  assert.equal(map.size,11);
  assert.match(map.get('encounters/ENCCrime.png'),/1044B/);
  assert.match(map.get('encounters/ENCRacingInfo.png'),/VENC/);
  assert.ok(!map.has('encounters/EncFirstDockDerelict.png'));
  assert.throws(()=>captions(data,rows.concat(rows[0])));
});
test('教程目标使用原始标识，保留绑定占位、富文本、数值和重复词条',()=>{
  const {goals}=require('./play-table.cjs'),rows=load('goals18');
  const {fixed,keyText}=goals(rows);
  assert.equal(fixed.size+keyText.size,213);
  assert.equal(fixed.get('Unpause World'),'解除暂停');
  const inventory=rows.find(e=>e.type==='OpenInventory' && e.key);
  assert.equal(inventory.click,'Click');
  assert.deepEqual(inventory.zh.match(/\{[^{}]+\}/g),['{click}','{key}']);
  const lost=structuredClone(rows);
  const doubled=lost.find(e=>e.click);
  doubled.zh=doubled.zh.replace('{click}','{key}');
  assert.throws(()=>goals(lost));
  for(const pattern of [/\{key\}/,/<color=#[a-f0-9]+>/i,/\d+/]){
    const bad=structuredClone(rows),row=bad.find(r=>pattern.test(r.zh));
    row.zh=row.zh.replace(pattern,'错');
    assert.throws(()=>goals(bad));
  }
});
test('场景图片与原版面板一一核对，图标不替换，手册复用原有译文',()=>{
  const {artwork}=require('./play-table.cjs');
  const stock=readGame(path.join(data,'guipropmaps/guipropmaps.json'));
  const pages=new Set(Object.keys(require('./manual-images.json')));
  const rows=load('art18'),{stock:known,art}=artwork(data,rows,pages,stock);
  assert.equal([...known.keys()].filter(k=>pages.has(k)).length,2);
  assert.equal([...art.keys()].filter(k=>!known.has(k)).length,3);
  assert.equal(rows.flatMap(r=>r.variants).length,22);
  assert.throws(()=>artwork(data,rows.slice(1),pages,stock));
  assert.throws(()=>artwork(data,rows.concat(rows[0]),pages,stock));
});
test('随机遭遇与日志补译使用已有记录，分支和属性不随标题改变',()=>{
  const rows=load('events18');
  assert.equal(rows.length,26);
  assert.equal(rows.filter(r=>r.field==='strTitle').length,24);
  for(const entry of rows.filter(r=>r.field==='strAttackerName')){
    assert.match(entry.id,/^ENCPlot_Meat_GoatBoss_Z2[ac]$/);
    assert.equal(entry.zh,'山羊王的半羊人');
  }
});

test('单独核验 54 张原始手册图片、53 页译文的顺序和标题，末页不盖字',()=>{
  const table=require('./manual-table.cjs'),book=read(path.join(data,manuals))[0];
  const rows=load('tutorial17').concat(load('fusion17'));
  const pages=table(data,book,rows,logUI);
  assert.equal(pages.size,53);
  assert.deepEqual([...pages.keys()],Object.keys(require('./manual-images.json')).slice(0,53));
  assert.equal(pages.get('manuals/Fusion Reactor Manual/003.png')[1],'04 / 24');
  assert.match(pages.get('manuals/Fusion Reactor Manual/012.png')[3],/留白/);
  assert.ok(!pages.has('manuals/Left Blank/000.png'));
  assert.throws(()=>table(data,book,rows.slice(1),logUI),/missing pages/);
  assert.throws(()=>table(data,book,rows.concat(rows[13]),logUI),/duplicate/);
  assert.throws(()=>table(data,book,[{...rows[0],index:2}],logUI));
  assert.throws(()=>table(data,book,[{...rows[0],zh:'Controls\nmissing'}],logUI),/invalid translation/);
});

test('整张字符串表只有 23 个明示保留项，新增键必须重新分类',()=>{
  const keys=new Set(values.filter((_,i)=>i%2===0));
  assert.equal(values.length/2,1272);
  assert.equal(keys.size,1194);
  for(const {key} of allStrings())assert.ok(keys.delete(key),key);
  const keep=['BUG_FORM_LINK_SCRAMBLE','COLOR_TOOLTIP_SUBFONT','DEFAULT_STARSYSTEM_LOOT','STEAM_GUIDE_ID',
    'GUI_CAREER_SPECIAL_EVENTS_TITLE','GUI_REFUEL_SUB','GUI_ORBIT_XPDR_ON_2','GUI_PDA_FERRY_ARRIVAL_DEST_VALUE',
    'GUI_SOCIAL_END_CONVERSATION','NAME_EMBELLISH_SUFFIX1','NAME_EMBELLISH_SUFFIX2','TASK_RATE_END','TASK_RATE_START',
    'GUI_JOBS_MAIN_ERROR_CANNOTTAKE2','GUI_JOBS_MAIN_ERROR_INCOMPLETE2','GUI_JOBS_MAIN_TURNEDIN2',
    ...['CH4','CO','CO2','H2SO4','N2','NH3','O2'].map(s=>'GUI_MTT_GAS_'+s)];
  assert.deepEqual(keys,new Set(keep));
  assert.equal(allStrings().find(e=>e.key==='GUI_PDA_VIZ_TOGGLES_CONTOURS').zh,'轮廓');
});

test('九份谈判表的非空标题、正文和交互描述逐一对照，无缺项或多余覆盖',()=>{
  const rows=load('extra-data16'), base='tsv/output/stakes/';
  const source=[],ids=new Set();
  for (const kind of ['contexts','interactions']){
    const dir=base+kind+'/';
    for(const name of fs.readdirSync(path.join(data,dir)).filter(n=>n.endsWith('.json'))){
      const file=dir+name;
      for(const stock of readGame(path.join(data,file))){
        for(const field of ['strTitle',kind==='contexts'?'strMainText':'strDesc']){
          if (!stock[field]?.trim())continue;
          ids.add(file+'|'+stock.strName);
          source.push(JSON.stringify([file,stock.strName,field,stock[field]]));
        }
      }
    }
  }
  assert.equal(ids.size,210);
  assert.equal(rows.length,419);
  assert.equal(new Set(rows.map(r=>r.file)).size,9);
  assert.deepEqual(rows.map(r=>JSON.stringify([r.file,r.id,r.field,r.en])).sort(),source.sort());
});

test('谈判金额、角色和通信结束提示不能误改',()=>{
  const rows=load('extra-data16');
  for(const [en,bad] of [['$1M','$2M'],['[us]','[them]'],['<transmission ends>','<transmission ends>']]){
    const r=rows.find(e=>e.en.includes(en));
    const zh=r.zh.replace(en.startsWith('<')?'<通信结束>':en,bad);
    assert.notEqual(zh,r.zh);
    assert.throws(()=>checkText({...r,zh},r.id));
  }
  assert.equal(rows.filter(e=>e.zh==='<通信结束>').length,3);
});

test('新界面词条、长说明和版本欢迎页核对场景及显示值',()=>{
  const all=['extra-assets16','extra-live16'].flatMap(load);
  assert.equal(all.length,122);
  assert.equal(all.filter(e=>e.en.length>256).length,8);
  assert.equal(all.filter(e=>e.asset==='level1').length,8);
  for(const e of all){
    assert.equal(logUI.get(e.en.trim().toLowerCase()),e.zh.trim());
    assert.deepEqual(e.zh.match(/\d+/g),e.en.match(/\d+/g));
  }
});

test('制作名单保留署名、标签与段落，普通界面词典不匹配名单正文',()=>{
  const [r]=load('credits16');
  checkText(r,'GUIGameCredits');
  assert.ok(!logUI.has(r.en.trim().toLowerCase()));
  assert.ok(r.zh.includes('Daniel Fedor') && r.zh.includes('核心开发团队'));
  assert.equal(r.en.split('\n').length,r.zh.split('\n').length);
  const credited=s=>s.replaceAll('(又名 ','(a.k.a.').split('\n').filter(line=>line.includes('<alpha=#AA> - ')).map(line=>line.split('<alpha=#AA> - ')[0]);
  assert.ok(credited(r.en).length>30);
  assert.deepEqual(credited(r.zh),credited(r.en));
});

test('加载界面逐项核对进度短语，保留含参数的前缀拼写',()=>{
  const rows=load('loading-screen');
  assert.equal(rows.length,41);
  assert.equal(new Set(rows.map(r=>r.type)).size,4);
  assert.deepEqual(rows.filter(r=>r.en.endsWith(' ')).map(r=>r.en),['Finished reading ','Spawning Station: ','Spawning Ship: ']);
  for(const r of rows)checkText(r,r.en);
});

test('两组战斗动词逐项对应原版抽取表，拒绝缺项、错位和改动权重',()=>{
  const verbs=load('combat-verbs');
  assert.equal(logs.impacts.size,20);
  for(const id of ['TXTBluntVerbs','TXTCutVerbs']){
    assert.deepEqual(verbs.filter(r=>r.id===id).map(r=>r.index),Array.from({length:10},(_,i)=>i));
  }
  assert.equal(logs.impacts.get('whaled on'),'痛击');
  assert.equal(logs.impacts.get('tore open'),'撕开');
  assert.throws(()=>logTable(data,logUI,entries,verbs.slice(1)));
  for(const change of [{id:'TXTCutVerbs'},{index:1},{en:'bruised=0.1x1'}])
    assert.throws(()=>logTable(data,logUI,entries,[{...verbs[0],...change},...verbs.slice(1)]));
});
test('人体和机器人受击位置可区分，战斗规则与抽取表不进入原生汉化包',()=>{
  assert.equal(logs.sites.size,20);
  assert.equal(logs.sites.get('head'),'头部');
  assert.equal(logs.sites.get('robot head'),'机器人头部');
  assert.equal(logs.sites.get('lower left arm'),'左前臂');
  assert.ok(!entries.some(e=>/^(?:wounds|attackmodes)\/|^loot\/loot_wounds\.json$/.test(e.file)));
});
test('火焰和射线只用于战斗来源，拒绝错配原版攻击 ID 和名称',()=>{
  assert.equal(logs.attacks.size,71);
  assert.equal(logs.attacks.get('fire'),'火焰');
  assert.equal(logs.attacks.get('Ray'),'射线');
  const terms=load('attack-terms');
  assert.throws(()=>logTable(data,logUI,entries,undefined,[{...terms[0],en:'Ray'},terms[1]]));
  for(const term of ['fire','ray','armor','whaled on','high'])assert.ok(!logUI.has(term));
  assert.equal(logUI.get('broken'),'破损');
});
test('状态解除依据原版解除标记识别，区分出血、伤口重度出血和骨折',()=>{
  assert.equal(logs.expired.size,1601);
  assert.equal(logs.fixed.size,131);
  assert.equal(logs.colors.size,12);
  assert.ok(logs.colors.has('BadRemove') && logs.colors.has('Remove') && !logs.colors.has('Bad'));
  assert.equal(logs.expired.get('正在流血。'),'出血');
  assert.equal(logs.expired.get('的这处伤口正在大量出血。'),'出血：重度');
  assert.equal(logs.expired.get('骨折了。'),'骨折');
  assert.equal(logs.fixed.get('本局从第 0 关开始。'),'当前关卡：0');
  for(const key of [...logs.fixed.keys(),...logs.expired.keys()])assert.ok(!key.includes('['));
});
test('新增三项指控和登记局规章逐条核对原版显示名',()=>{
  const stock=readGame(path.join(data,'conditions/conditions.json'));
  for(const id of ['IsAccusingIllegalSalvage','IsAccusingStolenShip','IsAccusingTransponder','IsOgisoPosted']){
    const row=load('status-names').find(r=>r.id===id);
    assert.equal(row.en,stock.find(r=>r.strName===id).strNameFriendly);
    assert.equal(logUI.get(row.en.toLowerCase()),row.zh);
  }
  assert.equal(logUI.get('straining bowels'),'极力忍便');
});

test('人称表逐项对照原版四种语法形式和六个人称，禁止映射换位或遗漏',()=>{
  const {forms}=speechTable(data,entries);
  const people=['我','你','他','她','TA','它'];
  for(const [key,rows] of forms)assert.deepEqual(rows.map(r=>r.zh),
    people.map(p=>key==='pos'?p+'的':key==='reflexive'?'自己':p));
  const rows=load('pronouns');
  assert.throws(()=>speechTable(data,entries,rows.slice(1)));
  assert.throws(()=>speechTable(data,entries,rows.map((r,i)=>i===0?{...r,person:1}:r)));
  assert.throws(()=>speechTable(data,entries,rows.map((r,i)=>i===5?{...r,en:'he'}:r)));
});
test('只有已收录的中文模板参与组句，剧情覆盖字段保留原始指令',()=>{
  const {sentences}=speechTable(data,entries);
  assert.equal(sentences.size,4318);
  assert.ok(!sentences.has('[us] saw [them-obj].'));
  assert.ok(!sentences.has('[us]测试外部文本。'));
  const pronouns=/\[(?:us|them|3rd|racing_icon)-(?:pos|subj|obj|reflexive)\]/g;
  const scoped=entries.filter(e=>e.zh.match(pronouns));
  assert.equal(scoped.length,1231);
  assert.equal(scoped.flatMap(e=>e.zh.match(pronouns)).length,1628);
  for(const r of scoped){
    assert.ok(sentences.has(r.zh.replace(/^strDesc\|/,'')),r.id);
    assert.doesNotMatch(r.zh,/-pos\]的|\[they-obj\]/);
  }
  const basic=[...sentences].filter(s=>!/\[|\]/.test(s.replace(/\[(us|them|3rd)(?:-(subj|pos|obj|reflexive))?\]/g,'')));
  assert.equal(basic.length,4304);
  assert.ok(!fs.existsSync(path.join(dir,'build/generated/OstraCNPreview/data/tokens')));
});
test('医疗盗窃剧情修正原版无效代词，仍禁止其他记录交换目标',()=>{
  const r=entries.find(r=>r.id==='PLOT_MedHeist_PlanInMotionResistTrigger'&&r.field==='strDesc');
  assert.ok(r.en.includes('[they-obj]') && r.zh.includes('[them-subj]'));
  checkText(r,r.id);
  assert.throws(()=>checkText({...r,id:'Other'},'Other'));
  assert.throws(()=>checkText({...r,zh:r.zh.replace('[them-subj]','[us-subj]')},r.id));
});
test('职业、出身地、法律身份、关系和社交状态使用专用词表',()=>{
  const {contacts}=speechTable(data,entries);
  const uiTable=runtimeTable(data,values,ui,allLabels()),status=contactStatus(data,uiTable);
  assert.equal(contacts.size,89);
  assert.equal(contacts.get('Friend'),'好友');
  assert.equal(contacts.get('Shipbreaker'),'拆船人');
  assert.equal(contacts.get('Perm Res'),'永久居民');
  assert.equal(status.size,772);
  assert.equal(status.get('High'),'大麻陶醉状态');
  assert.ok(!status.has('Water') && !uiTable.has('high'));
  assert.ok(!entries.some(e=>e.file===simpleFile && ['Citizen','Perm Res'].includes(e.en)));
});
test('21 个快递委托使用快递保证金，侦察标题和任务来源不变',()=>{
  const rows=readGame(path.join(data,'jobs/jobs/jobs.json'));
  const id='JOBMVPCourierTestSetupPlayer';
  const courier=rows.filter(r=>r.strIASetupPlayer===id);
  assert.equal(courier.length,21);
  assert.ok(courier.every(r=>r.strName.includes('Courier')));
  const title=k=>entries.find(e=>e.id===k && e.field==='strTitle')?.zh;
  assert.equal(title(id),'快递零工保证金');
  assert.equal(title('JOBMVPTestSetupPlayer'),'安保侦察零工保证金');
  const power=entries.find(e=>e.id==='JOBMVPPowerItemSetupClientLocker'&&e.field==='strDesc');
  assert.ok(power.zh.includes('取货柜')&&power.zh.includes('交货柜'));
  for(const r of load('job-messages').filter(r=>/^JOB_COURIER_TXT1_0[38]$/.test(r.key)))assert.equal(r.zh,r.zh.trim());
});

test('星系和船体模板仅生成显示词典，原生 Mod 中不写入天体、站点、势力或船体引用',()=>{
  const atlas=atlasTable(data),uiTable=runtimeTable(data,values,ui,allLabels());
  assert.deepEqual(Object.values(atlas).map(r=>r.size),[52,54,60,36,18]);
  assert.equal(atlas.Bodies.get('1036 Ganymed'),'1036 号伽倪墨得');
  assert.equal(atlas.Bodies.get('Ganymede'),'木卫三');
  for(const name of atlas.Bodies.keys())assert.ok(!uiTable.has(name.toLowerCase()),name);
  for(const file of ['star_systems','ships']){
    assert.ok(!entries.some(r=>r.file.startsWith(file+'/')));
    assert.ok(!fs.existsSync(path.join(dir,'build/generated/OstraCNPreview/data',file)));
  }
});

test('天体保留原有编号和三处内部锚点，错名、漏项、重复项均拒绝生成',()=>{
  const rows=load('bodies');
  assert.equal(rows.length,55);
  for(const [id,change] of [['Earth',{en:'EARTH'}],['1036 Ganymed',{zh:'木卫三'}],['BCRS_Anchor',{zh:'锚点'}]]){
    assert.throws(()=>atlasTable(data,rows.map(r=>r.id===id?{...r,...change}:r)));
  }
  assert.throws(()=>atlasTable(data,rows.slice(1)));
  assert.throws(()=>atlasTable(data,[rows[1],...rows.slice(1)]));
});

test('公开站名与模板名称分别核对，航标和模板标记不参与替换',()=>{
  const atlas=atlasTable(data),names=load('stations'),defaults=load('station-defaults');
  assert.equal(names.length,48);
  assert.equal(defaults.length,12);
  for(const id of ['VENC_GRN','OKLG_NAV0','OKLG_NAV1','OKLG_NAV2','OKLG_NAV3','OKLG_ATC']){
    assert.ok(atlas.StationNames.has(id));
    assert.ok(!atlas.Stations.has(atlas.StationNames.get(id)));
  }
  assert.equal(atlas.StationNames.get('OKLG'),'K-Leg: Port Azikiwe');
  assert.equal(atlas.Stations.get(atlas.StationNames.get('VORB|Aux')),'金星轨道站：辅助对接港');
  assert.throws(()=>atlasTable(data,undefined,names.map(r=>r.id==='VLA01'?{...r,zh:'区域 #2'}:r)));
  assert.throws(()=>atlasTable(data,undefined,names,defaults.map(r=>r.id==='OKLG'?{...r,en:'K-Leg'}:r)));
  assert.throws(()=>atlasTable(data,undefined,names.concat(defaults),[]));
});

test('阵营和公司使用不同的 ID 来源，同名词条只允许单一译法',()=>{
  const rows=load('factions');
  const compile=a=>atlasTable(data,undefined,undefined,undefined,a);
  assert.equal(rows.filter(r=>r.group==='aFactions').length,35);
  assert.equal(rows.filter(r=>r.group==='aComps').length,3);
  assert.equal(compile(rows).Factions.get('AyoSec'),'阿尤提米瓦安保');
  assert.throws(()=>compile(rows.map(r=>r.group==='aComps'&&r.en==='AyoSec'?{...r,zh:'安保'}:r)));
  assert.throws(()=>compile(rows.map(r=>r.group==='aComps'?{...r,group:'aFactions'}:r)));
  assert.throws(()=>compile(rows.map(r=>r.group==='aComps'?{...r,id:null}:r)));
});

test('导航界面动态格式保留颜色、时间和距离，禁止覆盖同名教程',()=>{
  const {Nav}=atlasTable(data),articles=load('navigation');
  assert.equal(articles.length,48);
  assert.ok(articles.every(e=>e.file==='info/infoNodes.json' && e.id.startsWith('Tutorial')));
  assert.equal(Nav.get('<color=orange>N: '),'<color=orange>名称：');
  assert.equal([...Nav.values()].filter(r=>r.includes('{time}')).length,3);
  assert.equal([...Nav.values()].filter(r=>r.includes('{dist}')).length,1);
});

test('每条原生覆盖只改动指定显示字段，顺序、内部 ID 和其余字段沿用当前游戏',()=>{
  const files = nativeData(data,entries);
  assert.equal(files.get('info/infoNodes.json').size,68);
  assert.equal(files.get('tips/tips.json').size,23);
  assert.equal(files.get('pda_apps/pda_apps.json').size,19);
  assert.equal(entries.length,19266);
  assert.equal(entries.filter(e=>e.file===simpleFile).length,1705);
  for (const [file,records] of files) {
    const original = readGame(path.join(data,file));
    const generated = read(path.join(dir,'build/generated/OstraCNPreview/data',file));
    assert.deepEqual(generated,[...records.values()]);
    for (const row of generated) {
      for (const k of ['strNodeLabel','strArticleTitle','strArticleBody','strBody','strFriendlyName'])
        if (row[k]) assert.match(row[k],/\p{Script=Han}/u,row.strName+' '+k);
      const edits = entries.filter(e=>e.file===file && e.id===row.strName);
      assert.ok(!edits.some(e=>['strName','strNameShort'].includes(e.field) || (e.field==='strNameFriendly' && ![careers,plots,...pledgeFiles,...compartmentFiles,...racingFiles].includes(file))));
      const old = original.find(r=>r.strName===row.strName);
      const copy = structuredClone(old);
      assert.ok(edits.length);
      for (const edit of edits) {
        if(edit.index===undefined)copy[edit.field]=edit.zh;
        else copy[edit.field][edit.index]=edit.zh;
      }
      assert.deepEqual(row,copy);
    }
  }
});
test('所有玩家或旁观者可见的条件说明都有对应译文，技能、特质、训练阶段齐全',()=>{
  const file='conditions/conditions.json';
  const ids=new Set(entries.filter(e=>e.file===file&&e.field==='strDesc').map(e=>e.id));
  const source=read(path.join(data,file));
  const visible=source.filter(r=>r.nDisplaySelf>0 || r.nDisplayOther>0);
  assert.equal(visible.length,915);
  assert.ok(visible.every(r=>ids.has(r.strName)));
  assert.ok(!ids.has('IsBountyTarget'),'不得覆盖重名 ID');
  for(const [prefix,n] of [['Skill',14],['Trait',43],['DcTraining',234]]) {
    const part=source.filter(r=>r.strName.startsWith(prefix));
    assert.equal(part.length,n);
    assert.ok(part.every(r=>ids.has(r.strName)));
  }
});
test('只允许省去英语语法词，角色指代、动态目标、训练百分比和数值保持有效',()=>{
  for(const [file,id,en,zh] of [
    ['conditions/conditions.json','trait','[us] [has] [us-pos] equipment','[us]有装备'],
    ['interactions/interactions.json','item','Install TEMP','安装'],
    ['interactions/interactions.json','target','Find [them]','寻找[us]'],
    ['conditions/conditions.json','unknown','[us] [unknown]','[us]测试']
  ])assert.throws(()=>checkText({file,id,en,zh},id));
  for(const e of ['equipment','health','traits'].flatMap(load)){
    const numbers=s=>s.match(/\d+%?/g)||[];
    assert.deepEqual(numbers(e.zh),numbers(e.en),e.id);
  }
  const labels=allLabels().filter(e=>e.id.startsWith('DcTraining'));
  assert.equal(labels.length,234);
  for(const e of labels)assert.equal(e.en.match(/\d+%$/)[0],e.zh.match(/\d+%$/)[0]);
});
test('装备复用说明仅限同一表和字段，拒绝相互冲突的译文及变化过的原文',()=>{
  const expanded=expandEntries(data,load('equipment'));
  assert.equal(expanded.length,579);
  for (const file of ['condowners/condowners.json','condowners/condowners_suits.json']) {
    const rows=read(path.join(data,file)).filter(r=>r.strDesc?.trim());
    assert.deepEqual(new Set(expanded.filter(e=>e.file===file).map(e=>e.id)),new Set(rows.map(r=>r.strName)));
  }
  const e=load('equipment')[0];
  assert.throws(()=>expandEntries(data,[e,{...e,zh:'另一译名'}]));
  assert.throws(()=>expandEntries(data,[{...e,en:'changed'}]));
  const actions=expandEntries(data,load('actions'));
  assert.equal(actions.filter(e=>e.field==='strTitle').length,587);
  assert.equal(actions.filter(e=>e.field==='strTooltip').length,230);
});
test('原始记录只替换顶层显示文字，嵌套命令、重复键和数值字面值保持原样',()=>{
  const raw=String.raw`[{"strName":"item","strDesc":"old","action":{"strDesc":"old","command":"{x}\"ok"},"f":1.2300e-6,"n":9007199254740993,"n":17}]`;
  const row={...JSON.parse(raw)[0],strDesc:'新说明'};
  const text=spliceRecords(raw,new Map([['item',row]]),new Set(['strDesc']));
  assert.equal(text.trim().slice(1,-1).trim(),raw.slice(1,-1).replace('"old"','"新说明"'));
});
test('逐项核对 1171 个字符串键，其余值、重复键、键序、空白值全部保留',()=>{
  const patch=allStrings();
  const source=read(path.join(data,'strings/strings.json'));
  const result=read(path.join(dir,'build/generated/OstraCNPreview/data/strings/strings.json'));
  assert.deepEqual(result,localizeStrings(source,patch));
  const after=result[0].aValues;
  assert.equal(after.length,values.length);
  const translations=new Map(patch.map(e=>[e.key,e.zh]));
  assert.equal(translations.size,1171);
  for(let i=0;i<values.length;i+=2){
    assert.equal(after[i],values[i]);
    assert.equal(after[i+1],translations.get(values[i])??values[i+1]);
  }
  assert.throws(()=>localizeStrings(source,[...patch,patch[0]]));
  assert.throws(()=>localizeStrings(source,[{...patch[0],key:'GUI_UNKNOWN_TEST'}]));
  assert.throws(()=>localizeStrings(source,[{...patch[0],en:'stale'}]));
});
test('895 个非空 GUI 键只保留 7 条化学式、4 个结束标签、站名和分隔线',()=>{
  const translated=new Set(interfaceEntries().map(e=>e.key));
  const keep=new Set(['GUI_JOBS_MAIN_ERROR_CANNOTTAKE2','GUI_JOBS_MAIN_ERROR_INCOMPLETE2','GUI_JOBS_MAIN_TURNEDIN2',
    'GUI_ORBIT_XPDR_ON_2','GUI_PDA_FERRY_ARRIVAL_DEST_VALUE','GUI_SOCIAL_END_CONVERSATION',
    ...'CH4 CO CO2 H2SO4 N2 NH3 O2'.split(' ').map(s=>'GUI_MTT_GAS_'+s)]);
  const source=new Set(values.filter((k,i)=>i%2===0 && k.startsWith('GUI_') && values[i+1].trim()));
  assert.equal(source.size,895);
  assert.equal(translated.size,882);
  assert.deepEqual(new Set([...source].filter(k=>!translated.has(k))),keep);
});
test('PDA 标题、图标、显示状态、版本和运行时内部名称隔离',()=>{
  const output=path.join(dir,'build/generated/OstraCNPreview');
  const [metadata]=read(path.join(output,'mod_info.json'));
  assert.equal(metadata.strModVersion,version);
  assert.equal(metadata.strAuthor,'月之神社同人社团');
  assert.equal(metadata.strModURL,'https://github.com/byayoi-org/OstraCN');
  assert.match(metadata.strNotes,/Shift\+F10/);
  const userGuide=fs.readFileSync(path.join(dir,'installer/README.txt'),'utf8');
  assert.ok(userGuide.startsWith('OstraCN '+version+'　'));
  const setupName=userGuide.match(/OstraCN-Setup-(\d+\.\d+\.\d+(?:-fix[1-9]\d*)?)\.exe/);
  assert.ok(setupName,'Missing installer filename');
  assert.equal(setupName[1].split('-')[0],version);
  const desktopVersion=path.join(dir,'desktop/version.txt');
  if (fs.existsSync(desktopVersion)) assert.equal(setupName[1],fs.readFileSync(desktopVersion,'utf8').trim());
  for (const note of ['Shift+F10','左 Shift','右 Shift','默认显示中文','沿用上次选择','历史消息']) {
    assert.ok(userGuide.includes(note),'Missing language switch note '+note);
  }
  const rows=read(path.join(output,'data/pda_apps/pda_apps.json'));
  const src=read(path.join(data,'pda_apps/pda_apps.json'));
  assert.equal(rows.find(r=>r.strName==='navmap').strFriendlyName,'导航图');
  for(const row of rows) {
    const original=src.find(x=>x.strName===row.strName);
    assert.deepEqual({...row,strFriendlyName:original.strFriendlyName},original);
  }
  assert.throws(()=>nativeData(data,[{...load('apps')[0],field:'strIcon'}]));
  assert.throws(()=>localizeStrings([{strName:'Game Strings',aValues:values}],[{key:'NAME_FIRST',en:'X',zh:'名'}]));
});
test('跨键的接单、交付、应答器提示在动态插入内容后正确闭合',()=>{
  const final=read(path.join(dir,'build/generated/OstraCNPreview/data/strings/strings.json'))[0].aValues;
  const get=k=>{ const i=final.indexOf(k); assert.ok(i>=0&&i%2===0,k); return final[i+1] };
  for (const base of ['GUI_JOBS_MAIN_ERROR_CANNOTTAKE','GUI_JOBS_MAIN_ERROR_INCOMPLETE','GUI_JOBS_MAIN_TURNEDIN']){
    assert.match(get(base+'1')+'测试'+get(base+'2'),/^<align="center">[^<]*测试<\/align>$/);
  }
  assert.match(get('GUI_ORBIT_XPDR_ON_1')+'AB-12'+get('GUI_ORBIT_XPDR_ON_2'),/^<color=#4AFFB2>[^<]*AB-12<\/color>$/);
});
test('20 个悬赏原因分别在原版的三个位置上显示相同中文',()=>{
  const final=read(path.join(dir,'build/generated/OstraCNPreview/data/strings/strings.json'))[0].aValues;
  for(let n=1;n<=20;n++){
    const key='Bounty_TXT_'+n;
    const indices=values.flatMap((s,i)=>i%2===0&&s===key?[i]:[]);
    assert.equal(indices.length,3,key);
    for(const i of indices) assert.equal(final[i],key);
    const all=final.filter((s,i)=>i%2===1&&final[i-1]===key);
    assert.equal(all.length,3);
    assert.equal(new Set(all).size,1);
    assert.match(all[0],/\p{Script=Han}/u);
  }
});
test('新增文本保留首尾空白、金额、时间和数量，反应堆开关可对照面板',()=>{
  for(const e of ['systems','nav-ui','pda','commerce','messages','alerts','job-messages'].flatMap(load)){
    const tokens=s=>s.match(/^\s+|\s+$|\$|\d+(?::\d+)?/g)||[];
    const normalized=e.zh.replaceAll('氦-3','氦三').replace('第三方','第3方');
    const courier=/^JOB_COURIER_TXT1_0[38]$/.test(e.key);
    assert.deepEqual(tokens(normalized),tokens(courier?e.en.trimEnd():e.en),e.key);
  }
  const ign=load('systems').find(x=>x.key==='GUI_REACTOR_IGNITION').zh;
  for(const name of ['PWR BUS','BATT','LAS ALIGN','PELL FEED','FUEL REG','CRYO']) assert.ok(ign.includes(name),name);
});
test('物品显示名回退覆盖全部原版定义，不改写对象、模板或文件名',()=>{
  const files=dir=>fs.readdirSync(path.join(data,dir)).filter(f=>f.endsWith('.json')).sort().map(f=>dir+'/'+f);
  const co=files('condowners'),ov=files('cooverlays');
  assert.deepEqual(co,[...equipmentFiles,'condowners/condowners_chargers.json'].sort());
  assert.deepEqual(ov,[...overlayFiles].sort());
  const owners=co.flatMap(f=>readGame(path.join(data,f))), variants=ov.flatMap(f=>readGame(path.join(data,f)));
  assert.deepEqual([owners.length,variants.length],[1157,1489]);
  const records=[...owners,...variants], byId=new Map(owners.map(r=>[r.strName,r]));
  assert.equal(new Set(records.map(r=>r.strName.trim())).size,2629);
  const {FallbackNames:raw,ItemIds:scoped}=require('./generate.cjs').itemIdTable(data,logUI);
  assert.deepEqual([raw.size,scoped.size],[199,2425]);
  assert.equal(raw.get('MooringPort'),'系泊口');
  assert.equal(raw.get('Mooring Port'),'系泊口');
  assert.equal(raw.get('ItmWall1x1Loose'),'舱壁（已拆下）');
  assert.equal(raw.get('ItmCanisterN2BigLooseEmpty'),'空氮气罐（已拆下）');
  assert.equal(raw.get('ItmCargoPodRad11DmgLoose'),'防辐射货舱（损坏、已拆下）');
  assert.equal(scoped.get('SysFire'),'火焰');
  assert.equal(scoped.get('DataBINPDACracker'),'R3N-B00.BIN');
  for(const id of ['[us]','Blank','Placeholder','ItmWall1x1LooseMod','mooringport','ItmWall1x1Loose_Placeholder'])
    assert.ok(!raw.has(id)&&!scoped.has(id),id);
  for(const id of ['Crew01','TIL','ShipCO','ItmBatteryDisp01','ItmDoor05Closed'])
    assert.ok(!raw.has(id)&&scoped.has(id),id);
  let bases=0,inherited=0;
  for(const r of records){
    const id=r.strName.trim();
    if(['[us]','Blank','Placeholder'].includes(id))continue;
    const zh=raw.get(id)??scoped.get(id)??logUI.get(id.toLowerCase());
    assert.ok(zh&&!zh.includes(id),id);
    if (!r.strNameFriendly && r.strCOBase) {
      inherited++;
      const title=byId.get(r.strCOBase).strNameFriendly;
      if(id!=='ItmCanisterN2BigLooseEmpty')assert.equal(zh,logUI.get(title.toLowerCase()),id);
    } else if (!r.strNameFriendly) bases++;
    else if(logUI.has(r.strNameFriendly.trim().toLowerCase()))assert.equal(zh,logUI.get(r.strNameFriendly.trim().toLowerCase()),id);
  }
  assert.deepEqual([bases+3,inherited],[27,177]);
});
test('名称冲突、失效的基础名和过期的补译配置会在构建时被拦截',()=>{
  const ids=require('./item-ids.cjs');
  const sample=[{strName:'ItmWall1x1Loose'}],wall={id:'ItmWall1x1Loose',zh:'舱壁（已拆下）'};
  assert.throws(()=>ids(sample,[],logUI,[]));
  assert.throws(()=>ids(sample,[],logUI,[wall,wall]));
  assert.throws(()=>ids(sample,[{strName:'ItmVariant',strCOBase:'Unknown'}],logUI,[wall]));
  assert.throws(()=>ids(sample,[{strName:wall.id,strNameFriendly:'Wall'}],logUI,[wall]));
  assert.throws(()=>ids([{strName:wall.id,strNameFriendly:'Wall'}],[],logUI,[wall]));
});
test('显示词典仅引用当前版本，验证装备、技能和体征',()=>{
  const labels=allLabels();
  const dictionary=runtimeTable(data,values,ui,labels);
  assert.equal(dictionary.size,4666);
  assert.equal(dictionary.get('brain case'),'脑匣');
  assert.equal(dictionary.get('renbao cerebrum armature'),'仁宝大脑支架');
  assert.equal(dictionary.get('air pump (damaged)'),'气泵（损坏）');
  assert.equal(dictionary.get('training: hacking 50%'),'训练：黑客技术 50%');
  assert.equal(dictionary.get('nav station'),'导航台');
  assert.equal(dictionary.get('critically hypoxic'),'严重缺氧');
  assert.equal(dictionary.get('skilled in spaceship piloting'),'飞船驾驶');
  assert.equal(dictionary.get('sulaiman fusion core pump (loose, damaged)'),'苏莱曼聚变堆芯抽气泵（已拆下、损坏）');
  assert.equal(dictionary.get('ore: void opal'),'矿石：虚空欧泊');
  assert.equal(dictionary.get('combat rifle burst'),'战斗步枪点射');
  assert.throws(()=>runtimeTable(data,values,ui,[{...labels[0],field:'strName'}]));
  assert.throws(()=>runtimeTable(data,values,ui,[{...labels[0],en:'new'}]));
});
test('拒绝路径越界、功能字段、过期英文、缺失 ID 和重复记录',()=>{
  const e = entries[0];
  for (const changes of [{file:'../file.json'},{field:'strName'},{field:'strCategory'},{en:'new'},{id:'not-in-game'}])
    assert.throws(()=>nativeData(data,[{...e,...changes}]));
  assert.throws(()=>nativeData(data,[e,e]));
});
test('拒绝丢失的富文本、换行、按键标签、占位符',()=>{
  for (const marker of ['<b>','\n','␞Click␞','{0}',' XXX'])
    assert.throws(()=>checkText({en:'abc'+marker,zh:'测试'},'bad'));
  const hotkey = entries.find(e=>e.zh.includes('␞Pause␞'));
  assert.throws(()=>nativeData(data,[{...hotkey,zh:hotkey.zh.replace('Pause','暂停')}]));
});
test('教程和菜单的成对富文本标签正确嵌套，跨条目的标签按原文保留',()=>{
  for(const e of [...entries,...ui,...allStrings()]){
    const stack=[];
    for(const [,end,tag] of e.zh.matchAll(/<(\/?)(\w+)[^>]*>/g)){
      if(end) assert.equal(stack.pop(),tag,e.id||e.key);
      else stack.push(tag);
    }
    const open=/^GUI_FINANCE_SHIFT_HOURS_[1-4]$|^GUI_JOBSPDA_ROW_EMPTY2$/.test(e.key)?['size']:
      /^GUI_JOBS_MAIN_(ERROR_CANNOTTAKE|ERROR_INCOMPLETE|TURNEDIN)1$/.test(e.key)?['align']:
      e.key==='GUI_ORBIT_XPDR_ON_1'?['color']:[];
    assert.deepEqual(stack,open,e.id||e.key);
  }
});
test('界面词典包含 79 条完整短语，拒绝大小写冲突与偏移的键值对',()=>{
  const dictionary=uiData(values,ui);
  assert.equal(dictionary.size,79);
  assert.equal(dictionary.get('audio settings'),'音频设置');
  assert.throws(()=>uiData(values,[...ui,{en:'OPTIONS',zh:'选项'}]));
  assert.throws(()=>uiData(values,[{...ui[0],en:'new'}]));
});

test('专用装备说明及充电器等分表的长短名称全部有译文，物品数据不改名',()=>{
  const expanded=expandEntries(data,load('special-gear'));
  assert.equal(expanded.length,299);
  const table=runtimeTable(data,values,ui,allLabels());
  for(const file of [...equipmentFiles.slice(2),'condowners/condowners_chargers.json']) {
    const rows=read(path.join(data,file));
    const expected=rows.filter(r=>r.strDesc?.trim()).map(r=>r.strName);
    assert.deepEqual(new Set(expanded.filter(e=>e.file===file).map(e=>e.id)),new Set(expected),file);
    for(const r of rows) for(const field of ['strNameShort','strNameFriendly']){
      const en=r[field]?.trim();
      if(en)assert.ok(table.has(en.toLowerCase()),en);
    }
  }
  assert.throws(()=>nativeData(data,[{...expanded[0],field:'strNameFriendly'}]));
});
test('战斗与采矿三张表逐项覆盖，保留引信时间、角色、目标和第三方',()=>{
  const all=load('combat-actions');
  assert.equal(all.length,335);
  for(const file of combatFiles){
    const rows=read(path.join(data,file));
    for(const field of ['strTitle','strTooltip','strDesc']){
      const expected=rows.filter(r=>r[field]?.trim()).map(r=>r.strName);
      assert.deepEqual(new Set(all.filter(e=>e.file===file&&e.field===field).map(e=>e.id)),new Set(expected),file+' '+field);
    }
  }
  for(const e of [...all,...load('special-gear'),...load('ship-comms'),...load('job-actions')]){
    const details=s=>s.match(/^\s+|\s+$|\d+%?|\bHG\b|\bPledgeCombat\b/g)||[];
    assert.deepEqual(details(e.zh),details(e.en),e.id);
  }
  const hit=all.find(e=>e.id==='ACTMeleeFinalBlow'&&e.field==='strDesc');
  assert.throws(()=>checkText({...hit,zh:hit.zh.replace('[them-subj]','[us]')},hit.id));
  assert.throws(()=>checkText({...hit,en:hit.en+' [unknown]'},hit.id));
  const third=all.find(e=>e.en.includes('[3rd]'));
  assert.throws(()=>checkText({...third,zh:third.zh.replace('[3rd]','')},third.id));
});
test('新建角色的 12 个职业和 98 条生涯事件保留技能、奖励、事件关联',()=>{
  const changed=entries.filter(e=>e.file===careers);
  assert.equal(changed.length,12);
  assert.ok(changed.every(e=>e.field==='strNameFriendly'));
  assert.throws(()=>nativeData(data,[{...changed[0],field:'strLootConds'}]));
  const file='interactions/interactions.json';
  const cg=read(path.join(data,file)).filter(r=>r.strName.startsWith('CG'));
  assert.equal(cg.length,98);
  const mapped=new Set(entries.filter(e=>e.file===file).map(e=>e.id+'/'+e.field));
  for(const r of cg) for(const f of ['strDesc','strTitle']) if(r[f]?.trim())assert.ok(mapped.has(r.strName+'/'+f),r.strName);
  const events=read(path.join(data,'lifeevents/lifeevents.json'));
  assert.equal(events.length,95);
  const missing=events.map(r=>r.strInteraction).filter(id=>!mapped.has(id+'/strDesc'));
  assert.deepEqual(missing.sort(),['CGEncPokerGameAccuse','CGEncRichSchmuckIntroOriginal']);
  assert.ok(entries.every(e=>!e.file.startsWith('lifeevents/')));
});
test('舰船通信只保留一条调试交互和纯符号，舰船编号、端口号及传输数据占位符不可改',()=>{
  const rows=read(path.join(data,ships));
  const patch=load('ship-comms');
  assert.equal(patch.length,329);
  for(const r of rows) for(const field of ['strTitle','strDesc']){
    const keep=r.strName==='SHIPCheatMakeFriend'||['...','<...>',':-('].includes(r[field]);
    assert.equal(patch.some(e=>e.file===ships&&e.id===r.strName&&e.field===field),!keep,r.strName+' '+field);
  }
  const hail=patch.find(e=>e.id==='SHIPHailAllowClose' && e.field==='strDesc');
  assert.ok(hail.zh.includes('[them-shipfriendly]'));
  assert.throws(()=>checkText({...hail,id:'Unknown'},'foreign'));
  assert.throws(()=>checkText({...hail,zh:'嘿，[them-friendly]，最近怎么样？'},'missing'));
  const signal=patch.find(e=>e.id==='SHIPDerelictHailsPlayer' && e.field==='strDesc');
  assert.equal(signal.zh,signal.en.replace('<static noise>','<杂音>').replace('<transmission ended>','<通信结束>'));
  for(const token of ['[DOCKID]','[data]','[3rd-regID]','[them-captain]','<已收到握手信号>']){
    const e=patch.find(x=>x.zh.includes(token));
    assert.ok(e,token);
    assert.throws(()=>checkText({...e,zh:e.zh.replace(token,'')},e.id));
  }
});
test('71 个零工字符串在 105 个位置完整替换，重复的寻路警报内容一致',()=>{
  const patch=load('job-messages');
  const indices=values.flatMap((s,i)=>i%2===0 && s.startsWith('JOB_')?[i]:[]);
  assert.equal(indices.length,105);
  assert.equal(patch.length,71);
  assert.deepEqual(new Set(indices.map(i=>values[i])),new Set(patch.map(e=>e.key)));
  const translated=read(path.join(dir,'build/generated/OstraCNPreview/data/strings/strings.json'))[0].aValues;
  for(const i of indices)assert.match(translated[i+1],/\p{Script=Han}/u,values[i]);
  const warnings=translated.filter((v,i)=>i%2===1 && translated[i-1]==='AI_PATHFIND_NO_EVA_GRAV');
  assert.equal(warnings.length,2);
  assert.equal(warnings[0],warnings[1]);
  assert.match(warnings[0],/重力/);
});
test('零工交互仅保留两条句点，七份委托模板与对应随机片段可拼出 79 种正文',()=>{
  const rows=read(path.join(data,jobs));
  const translated=load('job-actions');
  assert.equal(translated.length,138);
  for(const r of rows) for(const field of ['strTitle','strDesc','strTooltip']){
    const original=r[field]?.trim();
    assert.equal(translated.some(e=>e.file===jobs&&e.id===r.strName&&e.field===field),!!original&&original!=='.',r.strName+' '+field);
  }
  const groups={
    JOBMVPCourierTestSetupClient00:'COURIER', JOBMVPCourierTestSetupClientLocker:'COURIER',
    JOBMVPPowerItemSetupClientLocker:'POWERITEM', JOBMVPTestSetupClient01:'RECON',
    JOBViolentHeavy1SetupClient:'HEAVY1', JOBMVPHoneypotSetupClient01:'HONEYPOT', JOBDeadBody1SetupClient01:'DEADBODY1'
  };
  const templates=translated.filter(e=>e.zh.includes('[txt1]'));
  assert.deepEqual(new Set(templates.map(e=>e.id)),new Set(Object.keys(groups)));
  let combinations=0;
  const fragments=load('job-messages');
  for(const template of templates){
    assert.throws(()=>checkText({...template,zh:template.zh.replace('[txt1]','')},template.id));
    const group=groups[template.id];
    for(const e of fragments.filter(f=>f.key.startsWith('JOB_'+group+'_TXT1_'))){
      const body=template.zh.replace('[txt1]',e.zh);
      assert.doesNotMatch(body,/\[txt1\]|[。！？]\s*[。，！？]/,e.key);
      assert.match(body.split('\n')[0].trim(),/[。！？]$/,e.key);
      combinations++;
    }
  }
  assert.equal(combinations,79);
});
test('所有原生数据分表都已纳入发布清单的原版文件校验',()=>{
  const build=fs.readFileSync(path.join(__dirname,'build.ps1'),'utf8');
  const listed=new Set([...build.matchAll(/'Ostranauts_Data\/StreamingAssets\/data\/([^']+)' = '[A-F0-9]{64}'/g)].map(m=>m[1]));
  assert.deepEqual(listed,new Set([...entries.map(e=>e.file),'strings/strings.json']));
  for(const file of dataFields.keys())assert.ok(listed.has(file),file);
});

test('日常操作逐条核对，只跳过原版主表的 11 条内部或调试说明',()=>{
  const file='interactions/interactions.json';
  const rows=readGame(path.join(data,file));
  const edits=entries.filter(e=>e.file===file && e.field==='strDesc');
  assert.equal(load('daily-actions').length,621);
  assert.equal(edits.length,717);
  const done=new Set(edits.map(e=>e.id));
  const missing=rows.filter(r=>r.strDesc?.trim()&&!done.has(r.strName)).map(r=>r.strName);
  assert.deepEqual(new Set(missing),new Set(['AIClearAttemptCO2','AIClearAttemptO2','Blank','DEBUGAskSkills','DEBUGAskSkillsAllow',
    'DEBUGAskSkillsAllowOK','DEBUGNever','Plot3MechanicsSpawn','SOCBlank','SysExtraTime','SysExtraTimeZero']));
  for(const id of ['ACTSwitchLightColorPurple','ACTSwitchCeilingLightColorPurple']){
    const e=edits.find(e=>e.id===id);
    assert.match(e.zh,/紫色/);
    assert.throws(()=>checkText({...e,id:'Unrelated'},id));
  }
});

test('原版交互目录含独立剧情共 6100 个 ID 跨表唯一，覆盖不改变记录来源',()=>{
  const sources=new Map();
  for(const folder of ['interactions','interactions/plotIAs'])
  for(const name of fs.readdirSync(path.join(data,folder)).filter(f=>f.endsWith('.json'))){
    const file=folder+'/'+name;
    for(const r of readGame(path.join(data,file))){
      const id=r.strName.toLowerCase();
      assert.ok(!sources.has(id),id+' '+file+' '+sources.get(id));
      sources.set(id,file);
    }
  }
  assert.equal(sources.size,6100);
  for(const e of entries.filter(e=>e.file.startsWith('interactions/'))){
    assert.equal(sources.get(e.id.toLowerCase()),e.file,e.id);
  }
});

const story=entries.filter(e=>storyFiles.includes(e.file)&&['strTitle','strDesc','strTooltip'].includes(e.field));
test('剧情表与安装清单中的原版路径和摘要一致，三幕测试模板不打包',()=>{
  const build=fs.readFileSync(path.join(dir,'tools/build.ps1'),'utf8');
  const hashes=new Map([...build.matchAll(/'Ostranauts_Data\/StreamingAssets\/data\/(interactions\/plotIAs\/[^']+)' = '([0-9A-F]{64})'/g)]
    .map(([,file,digest])=>[file,digest]));
  assert.deepEqual([...hashes.keys()].sort(),[...storyFiles].sort());
  const output=path.join(dir,'build/generated/OstraCNPreview/data/interactions/plotIAs');
  assert.deepEqual(fs.readdirSync(output).sort(),storyFiles.map(f=>path.basename(f)).sort());
  for(const file of storyFiles){
    const hash=require('node:crypto').createHash('sha256').update(fs.readFileSync(path.join(data,file)));
    assert.equal(hash.digest('hex').toUpperCase(),hashes.get(file),file);
  }
});
test('独立剧情十一张表逐项核对有效文本，纯占位符和分隔线留在原版',()=>{
  const edits=new Map(story.map(e=>[[e.file,e.id,e.field].join(':'),e]));
  assert.equal(edits.size,3490);
  let omitted=0, ids=0;
  for(const file of storyFiles){
    const original=readGame(path.join(data,file)), affected=new Set();
    for(const r of original) for(const k of ['strDesc','strTitle','strTooltip']){
      const s=r[k], key=[file,r.strName,k].join(':');
      if(!s?.trim())continue;
      if((file.endsWith('_merga.json') && s==='XXX') ||
         (r.strName==='79AU_Approach79_1' && k==='strDesc' && s==='-')){
        assert.ok(!edits.has(key)); omitted++; continue;
      }
      assert.equal(edits.get(key)?.en,s,key);
      assert.match(edits.get(key).zh,/\p{Script=Han}/u,key);
      affected.add(r.strName);
    }
    const rows=read(path.join(dir,'build/generated/OstraCNPreview/data',file));
    assert.deepEqual(rows.map(r=>r.strName),[...affected],file);
    ids+=affected.size;
  }
  assert.equal(ids,1799);
  assert.equal(omitted,121);
});
test('谷神星尾声保留原版草稿标记及后续指向',()=>{
  const rows=story.filter(e=>e.file.endsWith('_ceres_p5.json'));
  assert.equal(rows.length,5);
  assert.equal(rows.filter(e=>e.zh.startsWith('【原版草稿】')).length,3);
  const dataRows=read(path.join(dir,'build/generated/OstraCNPreview/data',rows[0].file));
  assert.deepEqual(dataRows.map(r=>r.aInverse),[['DenouementStart2'],['ENCFinish']]);
});
test('剧情金额、尺寸、数量、交货进度和段落首尾空白保持一致',()=>{
  const numbers=s=>(s.replace(/\[[^\]\n]+\]/g,'').match(/\$?\d+(?:[,.]\d+)*(?:%|k\b)?|\$/g)||[]).sort();
  const spaces=s=>s.replace(/\r\n/g,'\n').replace(/\t/g,' ').match(/^\s+|\s+$/g)||[];
  for(const e of story){
    // A copied title and two copied thresholds in the stock text disagree with their beats.
    let expected=numbers(e.en);
    if(e.id==='PLOT_VLAFetch05_StartTrigger' && e.field==='strTitle' && e.en==='Trigger for the VLA Fetch Plot 02 Start Beat')
      expected=['05'];
    if(e.en.includes('Plot_Lonesome_Stat')){
      assert.match(e.zh,/孤独值/);
      const match=/^PLOT_Lonesome_Stage0([234])(?:Back)?Trigger$/.exec(e.id);
      assert.ok(match && e.field==='strDesc',e.id);
      const levels=readGame(path.join(data,'condrules/condrules_plots.json')).find(r=>r.strName==='DcPlot_Lonesome').aThresholds;
      expected=[String(levels[Number(match[1])-1].fMin)];
    }
    assert.deepEqual(expected,numbers(e.zh),e.id);
    assert.deepEqual(spaces(e.en),spaces(e.zh),e.id);
  }
  const batch=story.filter(e=>e.id==='PLOT_ScavFetch02_DeliverAllowLast');
  assert.equal(batch.length,2);
  for(const e of batch)assert.match(e.zh,/康氏.*4\/4/);
  const heist=story.filter(e=>e.field==='strDesc' && /^PLOT_MedHeist_PlanInMotion(?:Support|Resist)$/.test(e.id));
  assert.equal(heist.length,2);
  assert.equal(heist[0].en,heist[1].en);
  for(const e of heist)assert.equal(e.zh.includes('没得到'),e.id.endsWith('Resist'));
});
test('拒绝损坏的角色代词、船名、性别分支和剧情专用引用',()=>{
  for(const token of ['[us-shipname]','[3rd-pos]','[them-obj]','[racing_icon-surname]','[us-fullname]','[us-homeworld]','[us-age]','[us-surname]']){
    const e=story.find(x=>x.en.includes(token));
    assert.ok(e,token);
    assert.throws(()=>checkText({...e,zh:e.zh.replace(token,'[us]')},e.id),/角色引用/);
  }
  const choices=story.filter(e=>e.en.includes('[us-custom-characterGenderCond|'));
  assert.equal(choices.length,6);
  const tokens=choices.flatMap(e=>e.en.match(/\[us-custom-characterGenderCond\|[^\]]+\]/g));
  assert.equal(tokens.length,10);
  assert.equal(new Set(tokens).size,7);
  for(const e of choices){
    assert.throws(()=>checkText({...e,zh:e.zh.replace('characterGenderCond|','characterGenderCond||')},e.id),/角色引用/);
  }
});
test('原始剧情中的字面换行和制表符可读取，生成结果只替换显示值，剧情分支与数值原样保留',()=>{
  let branches=0, nonstandard=0;
  for(const file of storyFiles){
    const input=path.join(data,file), cooked=sourceText(input);
    if(cooked!==fs.readFileSync(input,'utf8').replace(/^\uFEFF/,''))nonstandard++;
    const rows=read(path.join(dir,'build/generated/OstraCNPreview/data',file));
    const originals=new Map(JSON.parse(cooked).map(r=>[r.strName,r]));
    for(const r of rows){
      const old=originals.get(r.strName);
      for(const k of Object.keys(old).filter(k=>k==='aInverse'||k.startsWith('Loot')||k.startsWith('strLoot'))){
        assert.deepEqual(r[k],old[k],r.strName+' '+k);
      }
      branches+=r.aInverse?.length||0;
    }
  }
  assert.equal(nonstandard,7);
  assert.equal(branches,2256);
});
test('谋杀线索、检验费用与失踪歌手的同名选项按记录区分',()=>{
  const zh=(id,k='strTitle')=>story.find(e=>e.id===id&&e.field===k).zh;
  assert.match(zh('Plot_Whodunnit_ClueKillerOtherTrigger'),/非常规/);
  assert.match(zh('Plot_Whodunnit_AnalyzeBloodSelf','strTooltip'),/免费/);
  for(const n of ['08','10']){
    assert.match(zh('PLOT_Merga_WhispersFound'+n+'_Agree'),/赞同/);
    assert.match(zh('PLOT_Merga_WhispersFound'+n+'_Disagree'),/质疑/);
  }
});

test('谷神星脑匣和第四章的 392 个字段保留终端文本、时间码和角色称谓',()=>{
  const latest=story.filter(e=>/ceres_(?:bc|p4)\.json$/.test(e.file));
  assert.equal(latest.length,392);
  assert.equal(new Set(latest.map(e=>e.id)).size,192);
  assert.equal(latest.filter(e=>e.field==='strTooltip').length,8);
  const consoleRow=latest.find(e=>e.id==='ValkyrieSarcophagus119_Titan' && e.field==='strDesc');
  const numbers=Array.from({length:12},(_,i)=>'X-'+(53+i));
  assert.deepEqual(consoleRow.en.match(/X-\d+ LAUNCHED/g),numbers.map(s=>s+' LAUNCHED'));
  assert.deepEqual(consoleRow.zh.match(/X-\d+ 已发射/g),numbers.map(s=>s+' 已发射'));
  for(const wrong of ['X-54 已发射','X-53 LAUNCHED','X-53 未发射'])
    assert.throws(()=>checkText({...consoleRow,zh:consoleRow.zh.replace('X-53 已发射',wrong)},consoleRow.id));
  for(const [pattern,n] of [[/\(T\+[\d.]+\)/g,53],[/<i>rbc [^\n]+?<\/i>/g,1]]){
    const source=latest.flatMap(e=>e.en.match(pattern)||[]);
    assert.equal(source.length,n);
    assert.deepEqual(latest.flatMap(e=>e.zh.match(pattern)||[]),source);
    const e=latest.find(x=>x.en.match(pattern));
    assert.throws(()=>checkText({...e,zh:e.zh.replace(pattern,'已改动')},e.id));
  }
  const named=latest.filter(e=>e.en==='Contact the braincase');
  assert.equal(named.length,2);
  for(const e of named)assert.ok(e.zh.includes('脑匣'));
  assert.ok(latest.some(e=>e.en.includes('Pan Tan')&&e.zh.includes('潘涛')));
  assert.ok(story.some(e=>e.en.includes('New Xian Warriors')&&e.zh.includes('木卫三勇士队')));
});
test('谷神星任务目标只替换标题与说明，原样保留寻人条件、物品与图标',()=>{
  const goals=entries.filter(e=>e.field==='strSetPlotObjective');
  assert.equal(goals.length,10);
  const original=objectiveFiles.flatMap(file=>readGame(path.join(data,file))).filter(r=>r.strSetPlotObjective?.trim());
  assert.deepEqual(new Set(goals.map(e=>e.id)),new Set(original.map(r=>r.strName)));
  for(const e of goals){
    const a=e.en.split('|'),b=e.zh.split('|');
    assert.deepEqual(b.filter((_,i)=>i!==1&&i!==5),a.filter((_,i)=>i!==1&&i!==5));
    assert.throws(()=>nativeData(data,[{...e,zh:e.zh.replace('|ct|','|ct|bad')}]));
    assert.throws(()=>nativeData(data,[{...e,zh:e.zh+'|img|extra'}]));
  }
  const first=goals.find(e=>e.zh.includes('OKLG_FLOT'));
  assert.throws(()=>nativeData(data,[{...first,zh:first.zh.replace('OKLG_FLOT','bad')}]));
});
test('PDA 待办保留原指令、勾选顺序与删除线，拒绝修改其他自定义指令',()=>{
  const [note]=load('pda-notes');
  assert.equal(note.file,noteFile);
  assert.deepEqual(note.zh.match(/\[[ x]\]/g),['[x]','[x]','[ ]','[ ]']);
  assert.match(note.zh,/^PDANotesAdd=<b>.*<\/b>\n - <s>/);
  for(const zh of [note.zh.replace('PDANotesAdd','Bad'),note.zh.replace('[x]','[ ]'),note.zh+'=bad']){
    assert.throws(()=>nativeData(data,[{...note,zh}]));
  }
  assert.throws(()=>nativeData(data,[{...note,index:1}]));
  const context=entries.filter(e=>e.file==='context/context.json');
  assert.equal(context.length,10);
  assert.equal(new Set(context.map(e=>e.id)).size,5);
});
test('工作提示跨五张表按原文匹配，拆下、报废、拆解零件和堆芯更换互不混淆',()=>{
  const tips=entries.filter(e=>workFiles.includes(e.file));
  assert.equal(tips.length,2227);
  assert.equal(new Set(tips.map(e=>e.en)).size,7);
  assert.equal(new Set(tips.map(e=>e.zh)).size,7);
  const ids=new Set();
  for(const file of workFiles){
    const src=readGame(path.join(data,file));
    for(const r of src){
      assert.ok(!ids.has(r.strName.toLowerCase()),r.strName);
      ids.add(r.strName.toLowerCase());
    }
    const matched=tips.filter(e=>e.file===file);
    assert.ok(matched.every(e=>e.field==='strTooltip'));
    assert.deepEqual(new Set(matched.map(e=>e.id)),new Set(src.filter(r=>r.strTooltip?.trim()).map(r=>r.strName)));
    assert.throws(()=>nativeData(data,[{...matched[0],field:'strInteractionTemplate'}]));
  }
  assert.equal(ids.size,2244);
  for(const e of tips){
    if(e.en.startsWith('Carefully'))assert.match(e.zh,/零件.*不可撤销/);
    if(e.en.includes('ABL'))assert.match(e.zh,/ABL.*X 射线.*熔毁/);
  }
});
test('核对 144 条剧情和辖区状态与 40 条 PDA 状态，覆盖可见名称和描述',()=>{
  const table=runtimeTable(data,values,ui,allLabels());
  let count=0;
  for(const file of statusFiles){
    const src=readGame(path.join(data,file));
    const shown=src.filter(r=>r.nDisplaySelf>0||r.nDisplayOther>0);
    const edits=entries.filter(e=>e.file===file);
    assert.deepEqual(new Set(edits.map(e=>e.id)),new Set(shown.map(r=>r.strName)));
    for(const r of shown)assert.ok(table.has(r.strNameFriendly.trim().toLowerCase()),r.strName);
    assert.ok(edits.every(e=>e.field==='strDesc'));
    count+=edits.length;
    const hidden=src.find(r=>!(r.nDisplaySelf>0||r.nDisplayOther>0)&&r.strDesc?.trim());
    if(hidden)assert.throws(()=>nativeData(data,[{...edits[0],id:hidden.strName,en:hidden.strDesc}]),/隐藏状态/);
  }
  assert.equal(count,184);
  const pda=load('pda-status');
  for(const [i,keyword] of ['供电','损坏','价格','质量','热量','气压'].entries())assert.ok(pda[i].zh.includes(keyword));
});
test('基础状态七列按内部 ID 校对，完整覆盖 856 组可见说明，隐藏行及功能列不变',()=>{
  const rows=simpleSources.flatMap(load);
  const original=readGame(path.join(data,simpleFile))[0].aValues;
  const output=read(path.join(dir,'build/generated/OstraCNPreview/data',simpleFile))[0].aValues;
  assert.equal(original.length,1439*7);
  assert.equal(output.length,original.length);
  const shown=new Map(rows.map(e=>[e.id,e]));
  assert.equal(shown.size,856);
  assert.equal(rows.length,shown.size);
  let count=0;
  for(let i=0;i<original.length;i+=7){
    const r=original.slice(i,i+7), expected=r.slice();
    const e=shown.get(r[0]);
    if(Number(r[3])>0||Number(r[4])>0){
      count++;
      assert.ok(e,r[0]);
      assert.deepEqual([e.name,e.desc],r.slice(1,3));
      expected[1]=e.zhName; expected[2]=e.zhDesc;
      assert.match(e.zhDesc,/\p{Script=Han}/u,e.id);
      for(const [en,zh] of [[e.name,e.zhName],[e.desc,e.zhDesc]]){
        assert.deepEqual(zh.match(/\d/g),en.match(/\d/g),e.id);
        assert.deepEqual(zh.match(/^\s+|\s+$/g),en.match(/^\s+|\s+$/g),e.id);
      }
    }else assert.equal(e,undefined);
    assert.deepEqual(output.slice(i,i+7),expected,r[0]);
  }
  assert.equal(count,856);
  assert.deepEqual([...shown.values()].filter(r=>r.name===r.zhName).map(r=>r.name).sort(),
    ['R3N-B00','B43-B-G0N3','Jumper-Jack','NASA','PDA','PharmaCon','Ubiq'].sort());
  const [first]=simpleEntries(data,rows);
  const base=first.index-first.index%7;
  for(const off of [0,3,4,5,6])assert.throws(()=>nativeData(data,[{...first,index:base+off,en:original[base+off]}]));
  assert.throws(()=>nativeData(data,[{...first,index:1,en:original[1]}]),/隐藏状态/);
  assert.throws(()=>simpleEntries(data,[{...rows[0],name:'stale'}]));
});
test('重名状态和原文中误用的地点及设备名称按实际条目区分',()=>{
  const byId=new Map(simpleSources.flatMap(load).map(e=>[e.id,e]));
  for(const [id,key] of [['IsAlarmCO2','CO2'],['IsAlarmN2','N2'],['VisitedBWVN','BWVN'],
    ['IsVNCAVisaAuthoritySponsored','VNCA'],['IsRadarJammerOn','干扰'],['IsRadarJammer','干扰']]){
    const r=byId.get(id);
    assert.ok(r.zhName.includes(key)&&r.zhDesc.includes(key),id);
  }
  assert.doesNotMatch(byId.get('IsSensorRadarOn').zhDesc,/干扰/);
  assert.match(byId.get('IsAmmo12Gauge00').zhDesc,/00 鹿弹/);
  assert.match(byId.get('IsSpaced').zhDesc,/太空/);
  assert.equal(entries.find(e=>e.id==='ENCFirstDockBWVN2'&&e.field==='strTitle').zh,'织工之针');
});
test('通用字符串保留播报前后缀的空白，月份仅替换原游戏已提供的键',()=>{
  const other=load('general-strings');
  assert.equal(other.length,16);
  assert.equal(other.filter(e=>e.key.startsWith('MONTH')).length,11);
  assert.ok(!other.some(e=>e.key==='MONTH4'));
  for(const e of other)assert.deepEqual(e.en.match(/^\s+|\s+$/g),e.zh.match(/^\s+|\s+$/g),e.key);
  const original=read(path.join(data,'strings/strings.json'));
  assert.throws(()=>localizeStrings(original,[{key:'STEAM_GUIDE_ID',en:'3347080066',zh:'不允许'}]));
});

test('社交、关系、港务及事件表保留七组分隔线，设备与持握提示按原始状态匹配',()=>{
  const devices=expandEntries(data,load('device-actions'));
  assert.equal(devices.length,1051);
  assert.equal(entries.filter(e=>socialFiles.includes(e.file)&&e.field!=='aCustomInfos').length,1394);
  const edited=new Set(entries.map(e=>[e.file,e.id,e.field].join(':')));
  const skipped=[];
  for(const file of [...socialFiles,...deviceFiles]){
    for(const r of readGame(path.join(data,file)))for(const field of ['strDesc','strTitle','strTooltip']){
      if(!r[field]?.trim())continue;
      if(!edited.has([file,r.strName,field].join(':')))skipped.push([file,r[field]]);
    }
  }
  assert.equal(skipped.length,14);
  for(const [file,value] of skipped){
    assert.ok(file.endsWith('_stk_follow.json'));
    assert.match(value,/^[-=]+$/);
  }
  const alarms=devices.filter(e=>e.field==='strDesc' && e.en.startsWith('Warning: Sensor'));
  assert.equal(alarms.length,5);
  for(const e of alarms){
    const gases=s=>s.match(/\b(?:CO2|H2SO4|NH3|N2|O2|CO)\b/g)||[];
    assert.deepEqual(gases(e.en),gases(e.zh),e.id);
  }
});

test('遭遇表的原始换行和缩进只在 JSON 字符串内转义，382 条记录全部对齐',()=>{
  const file=path.join(data,encounters);
  const original=fs.readFileSync(file,'utf8').replace(/^\uFEFF/,'');
  const source=readGame(file);
  assert.equal(source.length,382);
  assert.equal(source.filter(r=>r.strDesc?.includes('\r\n')).length,17);
  assert.equal(source.filter(r=>r.strDesc?.includes('\t')).length,3);
  assert.equal(sourceText(file).replace(/\\r\\n/g,'\r\n').replace(/\\t/g,'\t'),
    original.replace(/\\r\\n/g,'\r\n').replace(/\\t/g,'\t'));
  const shipped=read(path.join(dir,'build/generated/OstraCNPreview/data',encounters));
  assert.deepEqual(shipped.map(r=>r.strName),source.map(r=>r.strName));
  const edits=encounterFiles.flatMap(load);
  assert.equal(edits.length,770);
  const keys=new Set(edits.map(e=>e.id+'/'+e.field));
  for(const r of source)for(const field of ['strTitle','strDesc','strTooltip']){
    assert.equal(keys.has(r.strName+'/'+field),!!r[field]?.trim(),r.strName+' '+field);
  }
});

test('剧情阶段只翻译标题，保留 STARTING、剧情触发器、空指令及阶段顺序',()=>{
  const goals=load('plot-goals');
  assert.equal(goals.filter(e=>e.field==='strNameFriendly').length,40);
  assert.equal(goals.filter(e=>e.field==='aPhaseTitles').length,104);
  const lines=load('plot-lines');
  assert.equal(lines.length,114);
  let commands=0,starts=0,nulls=0;
  for(const [file,field] of plotArrays){
    const rows=readGame(path.join(data,file));
    const out=new Map(read(path.join(dir,'build/generated/OstraCNPreview/data',file)).map(r=>[r.strName,r]));
    for(const r of rows){
      const a=r[field]||[], b=(out.get(r.strName)??r)[field]||[];
      assert.equal(a.length,b.length);
      for(let i=0;i<a.length;i++){
        const value=a[i];
        if(value==='STARTING')starts++;
        if(value==='strDesc|null')nulls++;
        const display=file===plots?value!=='STARTING':
          /^str(?:Title|Desc|Tooltip)\|/.test(value)&&value!=='strDesc|null';
        if(!display){assert.equal(b[i],value);commands++;continue;}
        assert.notEqual(b[i],value);
        if(file!==plots){
          assert.equal(b[i].split('|').length,2);
          assert.equal(b[i].split('|')[0],value.split('|')[0]);
        }
      }
    }
  }
  assert.equal(starts,33);
  assert.equal(nulls,8);
  assert.ok(commands>starts+nulls);
});

test('拒绝把显示文字写到剧情脚本、非法数组下标或其他字段，保留原始转义写法',()=>{
  const e=load('plot-lines')[0];
  for(const edit of [{index:-1},{index:0.5},{index:999},{index:undefined},{zh:'bNoWalk|true'},
      {zh:'strDesc|改字段'},{zh:'strTitle|标题|true'},{zh:'strTitle|null'},{zh:'strTitle| '}]){
    assert.throws(()=>nativeData(data,[{...e,...edit}]));
  }
  const first=load('plot-goals').find(e=>e.field==='aPhaseTitles');
  assert.throws(()=>nativeData(data,[{...first,index:0,en:'STARTING',zh:'开始'}]));
  assert.throws(()=>nativeData(data,[{...first,field:'aIADos'}]));
  assert.throws(()=>nativeData(data,[{...load('daily-actions')[0],index:0}]));
  assert.throws(()=>nativeData(data,[e,e]));
  const raw=String.raw`[{"strName":"test","aOverrideValues":[ "cond|\u0041" , "strDesc|one [them]", "strDesc|two" ],"n":1.00e-4}]`;
  const row=JSON.parse(raw)[0];
  row.aOverrideValues[1]='strDesc|目标[them]';
  const result=spliceRecords(raw,new Map([['test',row]]),new Set(['aOverrideValues']));
  assert.equal(result,raw.replace('one [them]','目标[them]').replace('[{','[\n{').replace('}]','}\n]\n'));
});

test('对话可转写英语动词，禁止吞掉角色、物品、设备数据、未知标记及任务目标',()=>{
  const all=['daily-actions','plot-lines','plot-goals','social-events','social-dialogue'].flatMap(load);
  for(const token of ['[3rd]','[us-pos]','[them-subj]','[object]','[data]','[us-fullname]','[them-surname]',
    '[contact]','[target]','[deadbody]','[lead_detective]','TEMP']){
    const e=all.find(e=>e.zh.includes(token));
    assert.ok(e,token);
    assert.throws(()=>checkText({...e,zh:e.zh.replace(token,'')},token));
  }
  const e=load('social-dialogue').find(e=>e.en.includes('[us-contractHas]'));
  assert.match(e.zh,/\[us-subj\]/);
  assert.throws(()=>checkText({...e,en:e.en+' [unknown]'},e.id));
});

test('新增剧情、社交和日常操作保留数值、金额、换行及首尾空白',()=>{
  const files=['daily-actions','social-dialogue','port-social','social-events','plot-goals','plot-lines','device-actions',...encounterFiles];
  const numbers=s=>(s.replace(/\[[^\]\n]+\]/g,'').match(/\$?\d+(?:[,.]\d+)*%?|\$/g)||[]).sort();
  const spacing=s=>s.replace(/\r\n/g,'\n').replace(/\t/g,' ').match(/^\s+|\s+$/g)||[];
  for(const e of files.flatMap(load)){
    const label=e.id+' '+e.field;
    assert.deepEqual(numbers(e.zh),numbers(e.en),label);
    assert.deepEqual(spacing(e.zh),spacing(e.en),label);
    checkText(e,label);
  }
});

const published=file=>read(path.join(dir,'build/generated/OstraCNPreview/data',file));
test('市场说明按 ID 翻译，投入、产量、周期及商品代码保持原样',()=>{
  const out=published(production), source=readGame(path.join(data,production));
  assert.equal(out.length,239);
  assert.equal(source.length,out.length);
  for(const [i,r] of out.entries()){
    assert.match(r.strFriendlyDescription,/\p{Script=Han}/u);
    assert.deepEqual({...r,strFriendlyDescription:source[i].strFriendlyDescription},source[i]);
  }
  for(const [id,key,word] of [['OFLTTrashToWeaponsConverter','AnyWeapons','武器'],
    ['OKLGIndustrialProductsToHVACConverter','AnyControlSystems','控制系统']]){
    const r=out.find(r=>r.strName===id);
    assert.equal(r.strOutputCollection,key);
    assert.ok(r.strFriendlyDescription.includes(word));
  }
  const row=load('production')[0];
  assert.throws(()=>nativeData(data,[{...row,field:'strOutputCollection'}]),/禁止修改/);
});
test('从原版 Unity 对象表读取文字，验证对象 ID、标签格式和布局定位',()=>{
  const rows=assetLabels(data), all=load('asset-labels');
  assert.deepEqual([rows.get('level0').size,rows.get('resources.assets').size],[197,3040]);
  assert.equal(all.length,576);
  assert.equal(all.filter(e=>rows.get(e.asset).get(e.pathID).kind==='Text').length,38);
  const labels=runtimeTable(data,values,ui,allLabels());
  for(const e of all){
    assert.equal(labels.get(e.en.trim().toLowerCase()),e.zh.trim(),e.en);
    assert.deepEqual(e.zh.match(/\d+/g),e.en.match(/\d+/g),e.en);
  }
  for(const [id,caption] of [[2787,'SHIP\nEDITOR'],[2693,'<CONTINUE'],[2698,'OPTIONS>'],[2717,'SHIP EDITOR>'],[2786,'<NEW GAME']])
    assert.equal(rows.get('level0').get(id).en,caption);
  assert.equal(rows.get('resources.assets').get(34246).en,'INPUT 1');
});
test('拒绝未知界面资源、变动的原文和误用的对象编号',()=>{
  const row=load('asset-labels')[0];
  for(const delta of [{asset:'../level0'},{pathID:-1},{en:'changed'}])assert.throws(()=>assetLabels(data,[{...row,...delta}]));
});
test('船只的完整说明及类别分别核对，仅保留两个占位符，船体配置不进入覆盖包',()=>{
  const rows=load('ship-text'), files=fs.readdirSync(path.join(data,'ships')).filter(f=>f.endsWith('.json'));
  const terms=new Map(rows.map(e=>[e.field+'|'+e.en.trim().toLowerCase(),e]));
  assert.equal(files.length,242);
  assert.equal(terms.size,167);
  shipTable(data,rows);
  const count={description:0,designation:0}, skipped=[];
  for(const f of files)for(const r of readGame(path.join(data,'ships',f)))for(const field of Object.keys(count)){
    if(!r[field]?.trim())continue;
    const term=terms.get(field+'|'+r[field].trim().toLowerCase());
    if(!term)skipped.push(r[field]);
    else count[field]++;
  }
  assert.deepEqual(count,{description:125,designation:175});
  assert.deepEqual(skipped.sort(),['----','w']);
  assert.ok(!entries.some(e=>e.file.startsWith('ships/')));
  assert.equal(rows.filter(e=>e.en.length>256).length,42);
  assert.throws(()=>shipTable(data,[{...rows[0],field:'publicName'}]));
  assert.throws(()=>shipTable(data,[{...rows[0],file:'ships/../ships/02.json'}]));
});
test('导航显示文字和箭头仅在专用面板词典中组装，前后缀各自核对',()=>{
  const mfd=load('mfd');
  assert.deepEqual(['line','prefix','suffix'].map(k=>mfd.filter(e=>e.kind===k).length),[64,21,7]);
  mfdTable(mfd);
  const shot=mfd.find(e=>e.en.includes('<FIRING MODE:'));
  assert.throws(()=>mfdTable([{...shot,zh:shot.zh.replace('<射','射')}]));
  assert.throws(()=>mfdTable([{...shot,zh:shot.zh.replace('#A0AFE790','#00AFE790')}]));
  assert.throws(()=>mfdTable([shot,shot]));
});
test('界面原文、换行和首尾空白不变，不重复注册同一短语',()=>{
  const added=['legacy-labels','asset-labels','hud-extra'].flatMap(load);
  const keys=added.map(e=>e.en.trim().toLowerCase());
  assert.equal(new Set(keys).size,637);
  for(const e of added){
    assert.deepEqual(e.zh.match(/^\s+|\s+$/g),e.en.match(/^\s+|\s+$/g),e.en);
    checkText(e,e.en);
  }
  const dict=runtimeTable(data,values,ui,allLabels());
  assert.equal(dict.get('credentials'),'资质');
  assert.equal(dict.get('special events'),'特殊事件');
  assert.equal(dict.get('show helmet oerlay'),'显示头盔遮罩');
  assert.equal(dict.get('input 4'),'输入 4');
  assert.equal(dict.get('ship\neditor'),'飞船\n编辑');
});
test('播报正文和栏目按原编号对应，编辑用标题绝不写入原版 ID',()=>{
  const regions=new Map();
  for(const [file,group,n] of [[ads,'ad-titles',27],[news,'news-titles',43]]){
    const source=readGame(path.join(data,file)), out=published(file), titles=load(group);
    assert.deepEqual([source.length,out.length,titles.length],[n,n,n]);
    for(const [i,r] of source.entries()){
      assert.equal(out[i].strName,r.strName);
      assert.match(out[i].strDesc,/\p{Script=Han}/u);
      const title=titles.find(t=>t.id===r.strName);
      assert.equal(title.en,r.strName);
      assert.match(title.zh,/\p{Script=Han}/u);
      if(file===news){
        assert.match(out[i].strRegion,/\p{Script=Han}/u);
        if(regions.has(r.strRegion))assert.equal(regions.get(r.strRegion),out[i].strRegion);
        regions.set(r.strRegion,out[i].strRegion);
      }
    }
    assert.throws(()=>nativeData(data,[titles[0]]),/禁止修改/);
  }
  assert.equal(regions.size,8);
  assert.equal(new Set(regions.values()).size,8);
  const note=load('news').find(e=>e.id==='Interview With A Synthetic');
  assert.throws(()=>checkText({...note,zh:note.zh.replace('[','')},note.id));
});
test('面板只改可见键的非空值，所有键、手册目录、配置和空值仍在原下标',()=>{
  const edits=load('panel-text'), rows=published(panel), original=readGame(path.join(data,panel));
  const byName=new Map(rows.map(r=>[r.strName,r.dictGUIPropMap]));
  const expected=new Set(['strFriendlyName','strTitle','strTitle01','strTitle02','strTitle03','strTitle04','strBrandSub']);
  assert.deepEqual(panelKeys,expected);
  let translated=0,empty=0;
  for(const r of original){
    const a=r.dictGUIPropMap, b=byName.get(r.strName)||a;
    assert.equal(a.length,b.length);
    assert.equal(a.length%2,0);
    for(let i=0;i<a.length;i+=2){
      assert.equal(a[i],b[i]);
      if(byName.has(r.strName)&&a[i+1]===null)empty++;
      if(expected.has(a[i])&&a[i+1]?.trim()&&a[i+1]!=='PDA'){
        assert.match(b[i+1],/\p{Script=Han}/u);
        translated++;
      }else assert.equal(a[i+1],b[i+1]);
    }
  }
  assert.deepEqual([translated,edits.length,rows.length,empty],[127,127,111,421]);
});
test('拒绝覆盖面板的键名、引用、空值、品牌、错位或未识别的数组项',()=>{
  const a=readGame(path.join(data,panel)), seed=load('panel-text')[0];
  for(const key of ['strManual','strBrand','strGUIPrefab']){
    const r=a.find(r=>r.dictGUIPropMap.includes(key));
    const index=r.dictGUIPropMap.indexOf(key)+1;
    for(const i of [index-1,index])assert.throws(()=>nativeData(data,[{...seed,id:r.strName,index:i,en:r.dictGUIPropMap[i]}]),/面板/);
  }
  const r=a.find(r=>r.dictGUIPropMap.includes(null));
  assert.throws(()=>nativeData(data,[{...seed,id:r.strName,index:r.dictGUIPropMap.indexOf(null),en:null}]),/面板/);
  const raw='[{"strName":"test","dictGUIPropMap":["a",null,"b","null","c","old"]}]';
  const item=JSON.parse(raw)[0];
  item.dictGUIPropMap[5]='新值';
  const changed=spliceRecords(raw,new Map([['test',item]]),new Set(['dictGUIPropMap']));
  assert.equal(changed.trim().replaceAll('\n',''),raw.replace('"old"','"新值"'));
});
test('交通站点完整覆盖有意义的标签，手册图片路径及线路代码不进词典',()=>{
  const dict=runtimeTable(data,values,ui,allLabels()), anchors=load('travel-names');
  const stops=readGame(path.join(data,transit)).flatMap(r=>r.aConnections).map(r=>r.strLabelNameOptional).filter(Boolean);
  assert.equal(stops.length,128);
  for(const stop of stops){
    if(stop==='MVOL_Lab')assert.ok(!dict.has(stop.toLowerCase()));
    else assert.ok(dict.has(stop.toLowerCase()),stop);
  }
  const pages=readGame(path.join(data,manuals))[0].aValues;
  for(let i=0;i<pages.length;i++)assert.equal(dict.has(pages[i].toLowerCase()),i%2===0,pages[i]);
  const tab=anchors.find(e=>e.file===manuals);
  assert.throws(()=>runtimeTable(data,values,ui,[{...tab,index:1,en:pages[1]}]));
  assert.throws(()=>runtimeTable(data,values,ui,[{...anchors[0],field:'strTargetRegID'}]));
  assert.equal(anchors.length,43);
});
test('竞速联赛门槛、航标和奖励保持不变，仅替换非空标题、赛道介绍和参赛提示',()=>{
  for(const file of racingFiles){
    const original=readGame(path.join(data,file)), out=published(file);
    assert.equal(out.length,original.length);
    original.forEach((r,i)=>{
      const copy={...out[i]};
      for(const field of dataFields.get(file))if(r[field]?.trim()){
        assert.match(copy[field],/\p{Script=Han}/u);
        copy[field]=r[field];
      }
      assert.deepEqual(copy,r);
    });
  }
  assert.equal(load('racing').length,29);
  const e=load('racing')[0];
  assert.throws(()=>nativeData(data,[{...e,field:'strEntryFeeLedgerDef'}]),/禁止修改/);
});
test('核对新闻金额、正文数字、面板输入序号、型号、货币、换行及首尾空白',()=>{
  const batch=['ads','news','news-regions','racing','panel-text','travel-names','hud'].flatMap(load);
  const tokens=s=>s.match(/^\s+|\s+$|\d+(?:[.,]\d+)*|\n+|[$¥]/g)||[];
  for(const e of batch){
    let en=e.en;
    if(e.id==='Mariner Sighted at Stellar Collision'&&e.field==='strDesc'){
      assert.ok(en.includes('400 kilotons')&&e.zh.includes('40 万吨重水'));
      en=en.replace('400 kilotons','40 万吨');
    }
    if(e.id==='Future Foods Futures Feud'&&e.field==='strDesc'){
      assert.ok(en.includes('2.2 billion yuan')&&e.zh.includes('22 亿元'));
      en=en.replace('2.2 billion yuan','22 亿元');
    }
    assert.deepEqual(tokens(e.zh),tokens(en),e.id||e.en);
    checkText(e,e.id||e.en);
  }
});
test('界面短语与动态片段分开，避免将雇用按钮 Fire、姓名、模板和编号全局翻译',()=>{
  const dict=runtimeTable(data,values,ui,allLabels());
  const fragments=load('hud-fragments');
  assert.equal(fragments.length,31);
  assert.equal(new Set(fragments.map(e=>e.en)).size,fragments.length);
  // The standalone Model: caption is resources.assets #35469. Never match a model value by prefix.
  assert.equal(dict.get('model:'),'型号：');
  for(const k of ['Fire','MVOL_Lab','TrgOnOwner','$TEMPLATE','Model: Test-15','Name: Alex','ID: 7'])assert.ok(!dict.has(k.toLowerCase()),k);
  assert.equal(load('hud').length,87);
  assert.equal(dict.get('not wanted'),'不收购');
  assert.equal(dict.get('missing'),'缺失');
  assert.equal(dict.get('azikiwe commercial\nstation'),'阿齐基韦\n商业区站');
});
test('十四张变体表的可译长名与短名均能整词命中，档案扩展名保持一致',()=>{
  const labels=runtimeTable(data,values,ui,allLabels());
  const unchanged=[],fields=['strNameFriendly','strNameShort'];
  const files=fs.readdirSync(path.join(data,'cooverlays')).filter(f=>f.endsWith('.json')).map(f=>'cooverlays/'+f);
  assert.deepEqual(new Set(files),new Set(overlayFiles));
  let matched=0;
  for(const file of files)for(const r of readGame(path.join(data,file)))for(const field of fields){
    const en=r[field];
    if(!en?.trim())continue;
    const zh=labels.get(en.trim().toLowerCase());
    if(!zh){unchanged.push(en);continue;}
    const suffix=en.match(/\.(TXT|BIN|IMG|VID|SND)$/)?.[0];
    if(suffix)assert.ok(zh.endsWith(suffix),r.strName);
    assert.match(zh,/\p{Script=Han}/u,r.strName);
    matched++;
  }
  assert.deepEqual(unchanged.sort(),['R3N-B00.BIN','B43-B-G0N3.BIN','黄金周.IMG','来得好!不然离开通过气闸!.IMG',
    '79.BIN','              .BIN','DUHRT'].sort());
  assert.equal(matched,1497);
  assert.equal(load('variant-names').length,1163);
  assert.equal(labels.get('door (closed, off)'),'舱门（关闭、断电）');
  assert.equal(labels.get('door (closed, off, locked)'),'舱门（关闭、断电、锁定）');
});
test('变体说明只覆盖一次，原版重复终端相同，保留名称、属性和交易规则',()=>{
  const originals=new Map(), descriptions=new Set(), translated=new Set();
  let repeats=0,positions=0;
  for(const file of overlayFiles){
    for(const r of readGame(path.join(data,file))){
      if(originals.has(r.strName)){
        assert.equal(file,'cooverlays/cooverlays_traders.json');
        assert.deepEqual(r,originals.get(r.strName));
        repeats++;
      }
      originals.set(r.strName,r);
      if(r.strDesc?.trim()){descriptions.add(r.strName);positions++;}
    }
    if(overlayDescriptions.includes(file))for(const r of published(file)){
      assert.ok(!translated.has(r.strName),r.strName);
      translated.add(r.strName);
      assert.match(r.strDesc,/\p{Script=Han}/u);
      assert.deepEqual({...r,strDesc:originals.get(r.strName).strDesc},originals.get(r.strName));
    }
  }
  assert.deepEqual([repeats,positions,originals.size,translated.size],[9,446,1480,444]);
  assert.deepEqual(translated,descriptions);
  const entry=load('overlay-gear')[0];
  assert.throws(()=>nativeData(data,[{...entry,field:'strNameFriendly'}]),/禁止修改/);
});
test('账单只译用途，重复编号的已付与欠款均保留原表，插件按完整文字匹配',()=>{
  const original=readGame(path.join(data,ledger)), paid=published(ledger);
  const [rule]=load('ledger-label');
  const dict=runtimeTable(data,values,ui,[rule]);
  const repeated=original.filter(r=>[duplicateFine,duplicateFine+'Debt'].includes(r.strName));
  assert.deepEqual([original.length,paid.length,repeated.length],[153,149,4]);
  for(const r of original){
    const item=paid.find(p=>p.strName===r.strName);
    if(repeated.includes(r)){
      assert.equal(item,undefined);
      assert.equal(dict.get(r.strDesc.toLowerCase()),'EJDR 罚款（扰乱公共秩序）');
    }else{
      assert.match(item.strDesc,/\p{Script=Han}/u);
      assert.deepEqual({...item,strDesc:r.strDesc},r);
    }
  }
  assert.throws(()=>nativeData(data,[rule]),/未找到唯一记录/);
  for(const delta of [{id:duplicateFine+'Debt'},{field:'strCurrency'},{en:'Fine'}])
    assert.throws(()=>runtimeTable(data,values,ui,[{...rule,...delta}]));
});
test('舱室、出身地、货物及槽位逐项匹配，区分背部、返回和左右腿',()=>{
  for(const file of [...compartmentFiles,homeworlds,...cargoFiles]){
    const field=file===homeworlds?'strColonyName':cargoFiles.includes(file)?'strFriendlyName':'strNameFriendly';
    const source=readGame(path.join(data,file)).filter(r=>r[field]?.trim());
    const output=published(file);
    assert.deepEqual(output.map(r=>r.strName),source.map(r=>r.strName));
    output.forEach((r,i)=>{
      assert.match(r[field],/\p{Script=Han}/u);
      assert.deepEqual({...r,[field]:source[i][field]},source[i]);
    });
  }
  assert.equal(published('slots/slots.json').find(r=>r.strName==='back').strNameFriendly,'背部');
  assert.equal(runtimeTable(data,values,ui,allLabels()).get('back'),'返回');
  const wounds=published('slots/slots_wounds.json');
  for(const side of ['L','R']){
    const part=wounds.find(r=>r.strName==='WoundItemLegUpper'+side);
    assert.equal(part.strNameFriendly,(side==='L'?'左':'右')+'大腿伤口（物品）');
    assert.ok(part.strHitboxImage.endsWith('LegUpper'+side));
  }
});
test('PDA 与机器人事件保留角色和程序名，全部标题、说明和提示已译',()=>{
  const rows=readGame(path.join(data,pdaEvents)), localized=published(pdaEvents);
  assert.deepEqual([rows.length,localized.length,load('pda-events').length],[28,28,68]);
  const marks=s=>s.match(/\[[^\]]+\]|R3N-B00|B43-B-G0N3|\*+|\n+/g)||[];
  rows.forEach((r,i)=>{
    for(const k of ['strTitle','strDesc','strTooltip'])if(r[k]?.trim()){
      assert.match(localized[i][k],/\p{Script=Han}/u);
      assert.deepEqual(marks(localized[i][k]),marks(r[k]));
    }
  });
});
test('本轮译文保持数字、首尾空白和原有段落',()=>{
  const batch=['overlay-gear','overlay-decor','overlay-services','compartments','cargo-goods','ledger',
    'pda-events','variant-names','ledger-label'].flatMap(load);
  const tokens=s=>s.match(/^\s+|\s+$|\d+|\n+/g)||[];
  assert.equal(batch.length,2011);
  for(const e of batch){
    assert.deepEqual(tokens(e.zh),tokens(e.en),e.id);
    assert.match(e.zh,/\p{Script=Han}/u,e.id);
    checkText(e,e.id);
  }
});
test('112 篇百科和 49 份资料逐项对应，保留内部模板、文件类型及原生线索',()=>{
  const rows=published(archives);
  const src=readGame(path.join(data,archives));
  assert.deepEqual(rows.map(r=>r.strName),src.filter(r=>r.strName!=='TEMPDataGeneric').map(r=>r.strName));
  const books=rows.filter(r=>r.strName.startsWith('DataWIKI'));
  assert.equal(books.length,112);
  assert.equal(rows.length,161);
  assert.equal(archiveFiles.flatMap(load).length,318);
  const kept=[];
  for(const r of rows){
    const old=src.find(s=>s.strName===r.strName);
    assert.match(r.strDesc,/\p{Script=Han}/u,r.strName);
    assert.deepEqual(r.aInverse,old.aInverse);
    assert.equal(r.LootCondsUs,old.LootCondsUs);
    if(r.strTitle===old.strTitle)kept.push(r.strName);
    if(r.strName.startsWith('DataWIKI'))assert.match(r.strTitle,/\p{Script=Han}/u,r.strName);
    else assert.equal(path.extname(r.strTitle),path.extname(old.strTitle),r.strName);
  }
  assert.deepEqual(kept,['DataBIN79','DataIMGXinhua','DataIMGXinhua02','DataBINMergaSuspiciousGaps']);
  const doc=load('archives').find(e=>e.field==='strTitle');
  assert.throws(()=>nativeData(data,[{...doc,zh:'改错类型.IMG'}]));
  assert.throws(()=>nativeData(data,[{...doc,id:'TEMPDataGeneric',en:'TEMPDataGeneric',zh:'测试'}]));
  assert.throws(()=>nativeData(data,[{...doc,field:'strImage'}]));
});
test('同名百科按 ID 区分，反应堆手册可对照原版灯号与控件',()=>{
  const books=new Map(published(archives).map(r=>[r.strName,r]));
  const show=books.get('DataWIKIOWNGChannelOneBroadcastSchedule');
  assert.match(show.strTitle,/节目表/);
  assert.notEqual(show.strTitle,books.get('DataWIKIOWNGAnalucia').strTitle);
  const manuals=load('archives').filter(e=>e.id.startsWith('DataTXTFusionManual')&&e.field==='strDesc');
  assert.equal(manuals.length,3);
  for(const e of manuals){
    assert.ok(e.zh.includes('X[x] TW'));
    assert.throws(()=>checkText({...e,zh:e.zh.replace('[x]','')},e.id));
  }
  for(const marker of ['FLOW','CYCLE CLOSED','CYCLE OPEN','CORE LINER','X-RAY','FWD','REAR','MHD']){
    assert.ok(manuals.some(e=>e.zh.includes(marker)),marker);
  }
});
test('十个辖区的拘捕、缴款与监禁分支保留罚金数额、结算方式和地点指令',()=>{
  assert.equal(crimeFiles.length,10);
  assert.equal(load('crime').length,620);
  for(const file of crimeFiles){
    const rows=published(file),src=readGame(path.join(data,file));
    assert.equal(rows.length,31);
    assert.deepEqual(rows.map(r=>r.strName),src.map(r=>r.strName));
    for(const [i,r] of rows.entries()){
      assert.match(r.strTitle,/\p{Script=Han}/u);
      assert.match(r.strDesc,/\p{Script=Han}/u);
      assert.equal(r.LootCondsUs,src[i].LootCondsUs);
      assert.deepEqual(r.aInverse,src[i].aInverse);
    }
    const fine=rows.find(r=>r.strName.endsWith('FineEnd'));
    const debt=rows.find(r=>r.strName.endsWith('FineDebtEnd'));
    assert.match(fine.strTitle,/一次付清/);
    assert.match(debt.strTitle,/分期/);
    assert.match(fine.strDesc,/罚款 \$15,000/);
    assert.match(debt.strDesc,/债务 \$15,000.*班次/);
    assert.match(rows.find(r=>r.strName.endsWith('PrisonEnd')).strDesc,/\n\n$/);
  }
});
test('每个 NPC 任务都保留原有触发器，按实际行为区分逮捕与攻击',()=>{
  const actions=new Map();
  for(const name of fs.readdirSync(path.join(data,'interactions')).filter(n=>n.endsWith('.json'))){
    for(const r of readGame(path.join(data,'interactions',name)))actions.set(r.strName,r);
  }
  const edits=load('pledges');
  assert.equal(edits.filter(e=>e.file===pledgeActions).length,481);
  assert.equal(edits.filter(e=>pledgeFiles.includes(e.file)).length,146);
  const police={arrest:0,attack:0};
  for(const file of pledgeFiles){
    const src=readGame(path.join(data,file)).filter(r=>r.strNameFriendly?.trim());
    const rows=published(file);
    assert.equal(rows.length,src.length);
    for(const [i,r] of rows.entries()){
      assert.deepEqual({...r,strNameFriendly:src[i].strNameFriendly},src[i]);
      const trigger=actions.get(r.strIATrigger);
      assert.ok(trigger,r.strIATrigger);
      if(r.strIATrigger.endsWith('LEOArrestDo')){
        assert.equal(trigger.strTitle,'Arresting Criminal');
        assert.equal(r.strNameFriendly,'逮捕');police.arrest++;
      }
      if(r.strIATrigger.endsWith('LEOThreat')){
        assert.match(trigger.strTitle,/Attacking Criminal/);
        assert.equal(r.strNameFriendly,'攻击');police.attack++;
      }
    }
  }
  assert.deepEqual(police,{arrest:13,attack:13});
  const e=edits.find(e=>e.field==='strNameFriendly');
  assert.throws(()=>nativeData(data,[{...e,field:'strIATrigger'}]));
  assert.throws(()=>nativeData(data,[{...e,field:'nPriority'}]));
});
test('人情谈判的同意与拒绝分支对齐，保留分隔行及 XXX 插槽',()=>{
  const rows=published(favors);
  const src=readGame(path.join(data,favors));
  assert.equal(rows.length,172);
  assert.deepEqual(rows.map(r=>r.strName),src.filter(r=>r.strTitle!=='-').map(r=>r.strName));
  assert.equal(src.filter(r=>r.strTitle==='-'&&/^=+$/.test(r.strDesc)).length,13);
  const mislabeled=src.filter(r=>r.strName.startsWith('STKTemplate_Intro_Deny_')&&r.strTitle.startsWith('Agree'));
  assert.equal(mislabeled.length,4);
  for(const r of mislabeled)assert.match(rows.find(x=>x.strName===r.strName).strTitle,/^拒绝/);
  const slot=rows.find(r=>r.strName==='STKTemplate_Gambit_XXXSelf');
  assert.match(slot.strTitle,/\bXXX\b/);
  assert.match(slot.strDesc,/\bXXX\b/);
});
test('资料、执法和承诺文本保留数字、货币、气体、角色代词和段落格式',()=>{
  const batch=[...archiveFiles,'crime','favors','pledges'].flatMap(load);
  assert.equal(batch.length,1909);
  const tokens=s=>(s.match(/\d+(?:[.,]\d+)*%?|\$|\b(?:CO2|O2|D2O|He3)\b/g)||[]).sort();
  const whitespace=s=>s.match(/^\s+|\s+$/g)||[];
  for(const e of batch){
    assert.deepEqual(tokens(e.zh),tokens(e.en),e.id);
    assert.deepEqual(whitespace(e.zh),whitespace(e.en),e.id);
    assert.match(e.zh,/\p{Script=Han}/u,e.id);
    checkText(e,e.id);
  }
  for(const [name,mark] of [['crime','[them-subj]'],['pledges','[3rd]'],['favors','[them]']]){
    const e=load(name).find(r=>r.zh.includes(mark));
    assert.ok(e,mark);
    assert.throws(()=>checkText({...e,zh:e.zh.replace(mark,'')},e.id));
    assert.throws(()=>checkText({...e,en:e.en+' [unknown]'},e.id));
  }
});
