'use strict';
const assert = require('node:assert/strict');
const {deflateRawSync} = require('node:zlib');

// Reverse only fields installed by our native data mod. Never replace words
// inside arbitrary strings or expose the objective/override control records.
module.exports = function englishTable(entries,strings) {
  const choices=new Map();
  // Several unrelated options can have the same Chinese caption. Track
  // their owning record so the original field wins over a textual match.
  const tables={
    interactions:'dictInteractions',contexts:'dictContext',context:'dictContext',
    info:'dictInfoNodes',pda_apps:'dictPDAAppIcons',slots:'dictSlots',pledges:'dictPledges',
    careers:'dictCareers',plots:'dictPlots',homeworlds:'dictHomeworlds',rooms:'dictRoomSpecsTemp',
    market:'dictMarketConfigs',ledgerdefs:'dictLedgerDefs',cooverlays:'dictCOOverlays',
    condowners:'dictCOs',conditions:'dictConds',conditions_simple:'dictSimple'
  };
  function add(zh,en,id=''){
    if(!zh || !en || zh===en || !/[\u3400-\u9fff]/.test(zh))return;
    assert(!/[\x1e\x1f]/.test(zh+en+id));
    if(!choices.has(zh)) choices.set(zh,new Map());
    const group=choices.get(zh);
    if(!group.has(en)) group.set(en,[]);
    group.get(en).push(id);
  }
  for(const {zh,en,id,field,file} of entries){
    if(field==='strSetPlotObjective'||field==='aOverrideValues'||field==='aOverrideTriggerIAValues'){
      const a=zh.split('|'),b=en.split('|');
      for(let i=0;i+1<a.length;i+=2){
        if(a[i]===b[i] && /^(name|desc|strTitle|strDesc|strTooltip)$/.test(a[i])) add(a[i+1],b[i+1]);
      }
    }else if(field==='aCustomInfos'){
      if(zh.startsWith('PDANotesAdd=')&&en.startsWith('PDANotesAdd='))add(zh.slice(12),en.slice(12));
     }else{
      const dir=file.split('/');
      const table=tables[dir[0]==='tsv'?dir.at(-2):dir[0]];
      add(zh,en,table?[table,id,field].join('\t'):'');
    }
  }
  for(const {key,zh,en} of strings)add(zh,en,'dictStrings\t'+key+'\t');
  const rows=[];
  for(const [zh,group] of choices){
    const sorted=[...group];
    // In the absence of an owner, prefer the authored interaction over
    // generated copies of an option in the stakes tables.
    if(!sorted.some(([,ids])=>ids.some(id=>id.startsWith('dictInteractions\t'))))
      sorted.sort((a,b)=>b[1].length-a[1].length);
    rows.push(['',zh,sorted[0][0]]);
    for(const [en,ids] of sorted.slice(1)){
      for(const id of new Set(ids))if(id)rows.push([id,zh,en]);
    }
  }
  const bytes=deflateRawSync(rows.map(a=>a.join('\x1f')).join('\x1e'),{level:9});
  const chunks=bytes.toString('base64').match(/.{1,12000}/g);
  console.log('English display strings: %d, compressed bytes: %d',choices.size,bytes.length);
  return ['    internal static string EnglishPairs() { return String.Concat(new string[] {',
    ...chunks.map(s=>'        '+JSON.stringify(s)+','),'    }); }'];
};
