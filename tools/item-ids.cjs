'use strict';
const assert = require('node:assert/strict');

// Use the game's ID only as a lookup key. Never add fields to an object,
// rewrite a mode switch, or substitute an English short name for the ID.
function itemIds(owners, overlays, labels, manual) {
  const direct = new Map(), scoped = new Map(), missing = new Map();
  const translated = s => s && labels.get(s.trim().toLowerCase());
  const bases = new Map(owners.map(r => [r.strName,r]));
  assert.equal(bases.size,owners.length,'duplicate object definition');
  for (const {id,zh} of manual) {
    assert.ok(!missing.has(id) && typeof zh==='string' && /\p{Script=Han}/u.test(zh) &&
      !/[\x00-\x1f<>{}\[\]]/.test(zh),id);
    missing.set(id,zh);
  }
  const protectedIds = new Set(['[us]','Blank','Placeholder']);
  const contextual = new Set(['Crew01','TIL','ShipCO']);
  const used = new Set();
  for (const r of [...owners,...overlays]) {
    const key = r.strName.trim();
    const own = r.strNameFriendly?.trim();
    if (protectedIds.has(key)) {
      assert.ok(!own && !r.strCOBase && !translated(key),key);
      continue;
    }
    let zh;
    if (own) {
      zh = translated(own);
      // Fire is ambiguous in a hiring menu. Preserve intentional in-game
      // filenames including the whitespace concealing one .BIN name.
      if (key==='SysFire' && own==='Fire') zh='火焰';
      if (r.strCOBase==='DataFile' && /\.(BIN|IMG)$/.test(own) && !zh) zh=r.strNameFriendly;
    } else if (missing.has(key)) {
      used.add(key);
      zh=missing.get(key);
    } else if (r.strCOBase) {
      // Match the exact variant base, including climate, damage and removal.
      zh=translated(bases.get(r.strCOBase)?.strNameFriendly);
    } else {
      zh=translated(key); // Regolith and Cancel already have normal captions.
    }
    assert.ok(zh,'unresolved object '+key);
    if (translated(key)) {
      assert.equal(translated(key),zh,key);
      continue;
    }
    assert.match(key,/^[A-Za-z][A-Za-z0-9_]+$/);
    // Only IDs without a friendly field can appear as the normal label of
    // an untyped widget. Resolve other IDs solely in known item positions.
    const target = own || contextual.has(key) ? scoped : direct;
    assert.ok(!(target===scoped ? direct : scoped).has(key),key);
    if (target.has(key)) assert.equal(target.get(key),zh,'conflicting definitions '+key);
    target.set(key,zh);
  }
  assert.equal(used.size,missing.size,'unmatched object override');
  return {direct,scoped};
}

module.exports = itemIds;
