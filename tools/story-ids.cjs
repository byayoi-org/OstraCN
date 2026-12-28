'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

// For isolated interaction and plot IDs only. Never derive a visible title from
// a description, an outcome, a hidden condition, or a template's name.
module.exports = function storyIds(data, ui, load, read, entries) {
  const result = new Map(), blocked = new Set(), seen = new Set(), titles = new Map();
  const rows = file => read(path.join(data,file));
  const files = dir => fs.readdirSync(path.join(data,dir),{recursive:true})
    .filter(f=>f.endsWith('.json')).sort().map(f=>dir+'/'+f.replaceAll('\\','/'));
  // The public four-argument entry point can also run independently of generate.cjs.
  // Only action seed tables are expanded by matching equal titles within one file.
  const actionTitles = new Map();
  if (!entries) {
    const sources = [
      'combat-actions','career-events','ship-comms','daily-actions','social-dialogue',
      'social-events','port-social','plot-goals','plot-lines','embassy-events',
      'first-docks','raam-events','earth-docks','research-docks','inner-docks',
      'venus-docks','service-events','memory-events','crime','pledges','favors',
      'story-whodunnit','story-79au','story-meat','story-merga','story-ceres-opening',
      'story-ceres-scholar','story-ceres-reform','story-quests','story-braincase-opening',
      'story-braincase-truth','story-braincase-finale','story-ceres-valkyrie',
      'story-ceres-aftermath','story-ceres-epilogue','negotiations','pda-events','extra-data16','events18'
    ];
    entries = sources.flatMap(load);
    for (const e of ['actions','device-actions'].flatMap(load)) {
      if (e.field==='strTitle') actionTitles.set(e.file+'\t'+e.en,e.zh);
    }
  }
  for (const e of entries) {
    if (e.field==='strTitle' || e.field==='strNameFriendly' ||
        (e.field==='aOverrideValues' && e.en.startsWith('strTitle|')))
      titles.set([e.file,e.id,e.field,e.en].join('\t'),e.zh);
  }
  const manual = new Map();
  for (const {id,zh} of load('story-ids35')) {
    assert.ok(!manual.has(id),id);
    manual.set(id,zh);
  }
  for (const dir of ['conditions','cooverlays','condowners','loot','ledgerdefs','guipropmaps','colors','tsv/output/stakes/loot']) {
    for (const file of files(dir)) for (const r of rows(file)) if (r.strName) blocked.add(r.strName);
  }
  function add(id,en,zh) {
    if (typeof id!=='string' || !/^[A-Za-z][A-Za-z0-9_]+$/.test(id) || !/(?:[a-z][A-Z0-9]|_|^[A-Z]{2,}[A-Z][a-z])/.test(id) ||
        /^(?:AI|GUI|MS|Data|PLG|AF_|SLOT|UNSLOT|Seek|QAB|PSP|Temp)|TEMP|XYZ|Test|AIReserve/.test(id) ||
        /template|divider|placeholder|blank|debug|cheat|trigger|shim|DNU|spawn|XXX|dummy/i.test(id) ||
        blocked.has(id) || ui.has(id.toLowerCase())) return;
    if (seen.has(id)) { result.delete(id); return; }
    seen.add(id);
    if (!zh || !/\p{Script=Han}/u.test(zh) || /[\x00-\x1f<>{}\[\]|$%]|模板|占位|调试|placeholder|XXX/i.test(en+zh) || /TEMP/.test(en+zh)) return;
    // A few attack buttons append a weapon after a colon. Bare captions do not.
    result.set(id,zh.trim().replace(/[:：]$/,''));
  }
  for (const dir of ['interactions','tsv/output/stakes/interactions','context','tsv/output/stakes/contexts','plots']) {
    for (const file of files(dir)) {
      if (file.endsWith('/interactions_jobs.json') || /archive/i.test(file)) continue;
      const field = dir==='plots' ? 'strNameFriendly' : 'strTitle';
      for (const r of rows(file)) {
        const id = r.strName, en = r[field] || '';
        const fallback = !en && r.strDesc && manual.get(id);
        add(id,en,fallback || titles.get([file,id,field,en].join('\t')) || actionTitles.get(file+'\t'+en));
      }
    }
  }
  // Generated IDs differ from the override row's name. Only explicit title
  // overrides have a trustworthy localized caption.
  const file = 'interaction_overrides/interaction_overrides.json';
  for (const r of rows(file)) {
    const en = r.aOverrideValues?.find(v=>v.startsWith('strTitle|'));
    if (!en || !r.strFind || !r.strTemplateIA?.includes(r.strFind)) continue;
    const zh = titles.get([file,r.strName,'aOverrideValues',en].join('\t'));
    if (zh?.startsWith('strTitle|')) add(r.strTemplateIA.replaceAll(r.strFind,r.strReplace),en.slice(9),zh.slice(9));
  }
  for (const id of manual.keys()) assert.ok(result.has(id),'unmatched story override '+id);
  return result;
};
