// Local, single-player progression. No cash value or competitive stat bonuses.
(function(){
const cars = {
  apex: {name:'Apex 01', price:0, detail:'Balanced chassis', power:1, aero:1, drag:1},
  velo: {name:'Velo 12', price:2400, detail:'Low drag · +4% power, −5% downforce', power:1.04, aero:.95, drag:.95},
  orion: {name:'Orion R', price:3200, detail:'High grip · +9% downforce, +3% drag', power:1, aero:1.09, drag:1.03}
};
const suits = {
  ice:{name:'Polar white',price:0,color:'#e2ecfc'},
  fire:{name:'Rosso',price:450,color:'#ef2737'},
  ultraviolet:{name:'Ultraviolet',price:650,color:'#9254ff'},
  sun:{name:'Solar',price:800,color:'#ffb811'}
};
const paints = {
  team:{name:'Team colours',price:0},
  ember:{name:'Ember',price:600,colors:['#bb081c','#19191f','#ffcb46']},
  glacier:{name:'Glacier',price:700,colors:['#bcd8ff','#142353','#ff5135']},
  gold:{name:'Black gold',price:900,colors:['#17171b','#ce9940','#fff2c0']}
};
const parts = {engine:'Engine',floor:'Aero floor',brakes:'Brakes'};
const catalog={cars,suits,paints};
const initial=()=>({credits:1600,prints:2,owned:['apex','ice','team'],cars:'apex',suits:'ice',paints:'team',levels:{}});
function levels(c){return c.levels[c.cars] ||= {engine:0,floor:0,brakes:0};}
function reward(c,r,place){
  if(r.paid || !r.player.fin || !['quick','champ'].includes(r.mode))return '';
  r.paid=true;
  const cr=250*r.laps+(place<3?[600,350,200][place]:100);
  const bp=place===0?2:1;
  c.credits+=cr;c.prints+=bp;
  return '+'+cr+' CR  ·  +'+bp+' blueprint'+(bp===1?'':'s');
}
function tune(c,p){
  const a=cars[c.cars],lv=levels(c);
  p.P*=a.power*(1+.025*lv.engine);
  p.vLim+=lv.engine+(c.cars==='velo'?3:0);
  p.cd*=a.drag;
  p.dfm*=a.aero*(1+.025*lv.floor);
  p.braking=1+.03*lv.brakes;
}
function equip(c,tab,key){
  if(tab==='parts'){
    if(key==='print'){
      if(c.credits<300)return false;
      c.credits-=300;c.prints++;return true;
    }
    if(!Object.hasOwn(parts,key))return false;
    const lv=levels(c),n=lv[key]+1;
    if(n>3||c.credits<500*n||c.prints<n)return false;
    c.credits-=500*n;c.prints-=n;lv[key]=n;return true;
  }
  const item=catalog[tab]?.[key];
  if(!item)return false;
  if(!c.owned.includes(key)){
    if(c.credits<item.price)return false;
    c.credits-=item.price;c.owned.push(key);
  }
  c[tab]=key;return true;
}
function look(c,t){
  const out={...t,model:c.cars,suit:suits[c.suits].color};
  const colors=paints[c.paints].colors;
  if(colors)[out.c1,out.c2,out.c3]=colors;
  return out;
}
window.GPCareer={cars,suits,paints,parts,catalog,initial,levels,reward,tune,equip,look};
})();
