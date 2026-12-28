'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

// Exact IDs for status and skill captions only. Do not modify condition data,
// split prose on these keys, or run this lookup on the player's input.
module.exports = function statusIds(data, ui, load, read) {
  const result = new Map(), overrides = new Map(), used = new Set();
  const simple = new Map(['simple-equipment','simple-life','simple-skills']
    .flatMap(load).map(r => [r.id,r.zhName]));
  const reviewed = new Map(Object.entries(load('condition-ids25')));
  const named = new Map(['labels','status-names','pda-status-names','story-status-names','names17']
    .flatMap(load).filter(r=>r.file.startsWith('conditions/') && r.field==='strNameFriendly')
    .map(r=>[r.id,r.zh]));
  for (const {id,zh} of load('status-ids35')) {
    assert.ok(!overrides.has(id) && !simple.has(id) && !reviewed.has(id),id);
    assert.ok(typeof zh==='string' && /\p{Script=Han}/u.test(zh),id);
    overrides.set(id,zh);
  }

  function register(id, friendly, visible, isSimple) {
    // Common words such as Death, Prone, and Refreshed are not unique to
    // condition widgets. Keep their existing context-dependent handling.
    if (!/^(?:[A-Za-z][A-Za-z0-9_]+|G-LOC(?:1|2|Cramps)|79AU_\w+)$/.test(id) ||
        !/(?:[a-z][A-Z0-9]|[_-]|^REL[A-Z]|^CRS[0-9])/.test(id) ||
        ui.has(id.toLowerCase())) return;
    const title = friendly?.trim();
    // The 7-column table has its own meanings, e.g. IsClear means
    // transparent, whereas Clear on a button means erase.
    let zh = overrides.get(id);
    if (zh) used.add(id);
    else zh = (isSimple ? simple : named).get(id) || reviewed.get(id);
    if (!zh && title && (visible || /^(?:Chronic|TraitChronic|IsSharpHearing|Pneumonitis|StatMass$)/.test(id))) {
      zh = ui.get(title.toLowerCase());
    }
    if (!zh || !/\p{Script=Han}/u.test(zh) || /[\x00-\x1f<>{}\[\]]/.test(zh)) return;
    if (result.has(id)) assert.equal(result.get(id),zh,'conflicting condition ID '+id);
    result.set(id,zh);
  }
  const dir = path.join(data,'conditions');
  for (const file of fs.readdirSync(dir).filter(f=>f.endsWith('.json')).sort()) {
    for (const r of read(path.join(dir,file))) {
      register(r.strName,r.strNameFriendly,r.nDisplaySelf>0 || r.nDisplayOther>0,false);
    }
  }
  const [{aValues:v}] = read(path.join(data,'conditions_simple','conditions_simple.json'));
  assert.equal(v.length % 7,0,'invalid simple condition table');
  for (let i=0;i<v.length;i+=7) register(v[i],v[i+1],+v[i+3]>0 || +v[i+4]>0,true);
  for (const id of overrides.keys()) assert.ok(used.has(id),'unmatched status override '+id);
  return result;
};
