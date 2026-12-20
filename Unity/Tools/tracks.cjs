// Bake uniformly spaced points in metres for both the engine and standalone tests.
const fs=require('fs'),path=require('path');
const tracks=require('./tracks.js');
const dest=path.resolve(__dirname,'../Assets/Resources');
fs.mkdirSync(dest,{recursive:true});
const dist=(a,b)=>Math.hypot(a[0]-b[0],a[1]-b[1]);
function bake(t){
 const p=t.pts,n=p.length,at=i=>p[(i+n)%n];
 const dense=[at(0)],arc=[0];
 for(let i=0;i<n;i++){
  const a=at(i-1),b=at(i),c=at(i+1),d=at(i+2);
  const length=dist(b,c),steps=Math.max(10,Math.ceil(length));
  for(let j=1;j<=steps;j++){
   const u=j/steps,h=u*u*(3-2*u);
   const q=b.map((v,k)=>v+(c[k]-v)*h+length*u*(1-u)*(
    (1-u)*(c[k]-a[k])/(dist(a,b)+length)-u*(d[k]-v)/(length+dist(c,d))));
   arc.push(arc.at(-1)+dist(dense.at(-1),q));dense.push(q);
  }
 }
 const count=Math.round(t.len/3),scale=t.len/arc.at(-1),points=[];
 let j=1;
 for(let i=0;i<count;i++){
  const s=i*arc.at(-1)/count;
  while(arc[j]<s)j++;
  const u=(s-arc[j-1])/(arc[j]-arc[j-1]);
  const [x,z]=dense[j].map((v,k)=>Math.round((dense[j-1][k]*(1-u)+v*u)*scale*100)/100);
  points.push([x,-z,0]);
 }
 if(t.id==='jpn'){
  let best=Infinity,bridge=0;
  for(let i=0;i<count;i++)for(let k=i+120;k<Math.min(count,i+count-120);k++){
   const d=dist(points[i],points[k]);if(d<best){best=d;bridge=k}
  }
  points.forEach((v,i)=>v[2]=+(4+4*Math.cos(Math.PI*Math.min(1,Math.abs(i-bridge)/60))).toFixed(3));
 }
 return [t.id,t.name,t.len,t.hw,t.time,t.theme].join('|')+'\n'+points.map(v=>v.join(',')).join('\n');
}
fs.writeFileSync(path.join(dest,'Circuits.txt'),tracks.map(bake).join('\n#\n')+'\n');
console.log('Baked '+tracks.length+' closed circuits.');
