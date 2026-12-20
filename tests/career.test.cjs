const test = require('node:test');
const assert = require('node:assert/strict');
global.window = global;
require('../js/career.js');
const C = global.GPCareer;

test('purchases are affordable, permanent and charged once', () => {
  const c = C.initial();
  assert.equal(C.equip(c,'cars','velo'),false);
  assert.equal(c.credits,1600);
  for (const key of ['fire','ice','fire']) assert(C.equip(c,'suits',key));
  assert.equal(c.credits,1150);
  assert.equal(C.look(c,{}).suit,C.suits.fire.color);
  assert(C.equip(c,'parts','print'));
  assert.equal(c.prints,3);
  assert.equal(c.credits,850);
});

test('upgrades consume blueprints, cap at three and stay with the car', () => {
  const c = C.initial();
  c.credits=10000;
  c.prints=6;
  for(let i=0;i<3;i++) assert(C.equip(c,'parts','engine'));
  assert.equal(C.equip(c,'parts','engine'),false);
  assert.equal(c.prints,0);
  assert.equal(c.credits,7000);
  assert.equal(C.equip(c,'parts','floor'),false);
  const p = {P:100,vLim:90,dfm:1,cd:1};
  C.tune(c,p);
  assert.equal(p.vLim,93);
  assert(C.equip(c,'cars','velo'));
  assert.equal(C.levels(c).engine,0);
  assert(C.equip(c,'cars','apex'));
  assert.equal(C.levels(c).engine,3);
});

test('only completed solo races pay, once', () => {
  const c = C.initial();
  const r = {player:{fin:false},mode:'quick',laps:2};
  assert.equal(C.reward(c,r,0),'');
  r.player.fin=true;
  for(const mode of ['online','demo','tt']) assert.equal(C.reward(c,{...r,mode},0),'');
  assert(C.reward(c,r,0));
  assert.equal(C.reward(c,r,0),'');
  assert.equal(c.credits,2700);
  assert.equal(c.prints,4);
});
