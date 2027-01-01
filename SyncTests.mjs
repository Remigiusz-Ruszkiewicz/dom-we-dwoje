import {update} from '../Browser/wwwroot/sync.mjs';
import assert from 'node:assert/strict';
const first=update('0','A')(null);
assert.equal(first.rev,1);
assert.equal(update('0','B')(first),undefined);
const saved=update('1','C')(first);
assert.equal(update('1','D')(saved),undefined);
assert.deepEqual(update('2','CD')(saved),{rev:3,payload:'CD'});
console.log('OK blokada zapisu starszej wersji');
