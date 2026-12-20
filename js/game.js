// Gridline GP game engine: rendering, physics, AI, modes and menus.
{
const $=id=>document.getElementById(id);
const clamp=(v,a,b)=>v<a?a:v>b?b:v;
const lerp=(a,b,t)=>a+(b-a)*t;
const wrapA=a=>{while(a>Math.PI)a-=2*Math.PI;while(a<-Math.PI)a+=2*Math.PI;return a;};
const esc=s=>String(s).replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const fmt=t=>{if(t==null||!isFinite(t))return'--:--.---';const m=Math.floor(t/60),s=t-m*60;return m+':'+(s<10?'0':'')+s.toFixed(3);};
const rnd=(a,b)=>a+Math.random()*(b-a);
const G=9.81,KDF=0.00059,WB=3.6,H=1/120;

if(typeof THREE==='undefined'){ $('loading').textContent='The 3D engine could not load. Check your connection and reload.'; throw new Error('no three'); }

/* ---------------- DATA ---------------- */
const TRACKS=window.TRACKS;
const TEAMS=[
 {id:'you',name:'Your Team',c1:'#1f6bff',c2:'#ffffff',c3:'#ff2d3d',perf:1.0},
 {id:'fiamma',name:'Fiamma Corse',c1:'#c8102e',c2:'#ffd200',c3:'#111111',perf:0.995},
 {id:'northstar',name:'Northstar GP',c1:'#b9c2cc',c2:'#111418',c3:'#2fd3ff',perf:0.99},
 {id:'orbital',name:'Orbital Motorsport',c1:'#ff7a1a',c2:'#0b2a5b',c3:'#ffffff',perf:0.985},
 {id:'verdant',name:'Verdant Racing',c1:'#0f6b45',c2:'#c8ff3a',c3:'#ffffff',perf:0.975},
 {id:'aurora',name:'Aurora Speed',c1:'#5b2bd6',c2:'#ff9ad5',c3:'#ffffff',perf:0.97},
 {id:'kestrel',name:'Kestrel Racing',c1:'#f4f4f4',c2:'#e3175a',c3:'#1a1a1a',perf:0.965},
 {id:'tidewater',name:'Tidewater Racing',c1:'#0a7ea4',c2:'#ffffff',c3:'#ffcc00',perf:0.96},
 {id:'ironclad',name:'Ironclad GP',c1:'#2b2d31',c2:'#ff4d3d',c3:'#d9d9d9',perf:0.955},
 {id:'sunrise',name:'Sunrise Motorsport',c1:'#ffcf00',c2:'#1b1b1b',c3:'#ff5a00',perf:0.95},
];
const DRV=[null,['Alex Moreau',4],['Luca Ferrandi',16],['Mateo Ruiz',55],['Oskar Lind',3],['James Holloway',63],['Theo Marchand',10],['Kenji Arai',22],['Rafael Costa',12],['Nils Becker',27],['Aiden Brooks',31],['Yuki Tanabe',18],['Pierre Lacombe',14],['Diego Salas',24],['Erik Novak',77],['Sam Okafor',2],['Hugo Brandt',5],['Arjun Mehta',9],['Marco Villa',11],['Liam Carter',8]];
const PTS=[25,18,15,12,10,8,6,4,2,1];
const DIFF={easy:0.86,medium:0.92,hard:0.965,pro:1.0};

/* ---------------- STORAGE ---------------- */
const KEY='gridlinegp.v1';
const DEF={team:{name:'Your Team',driver:'You',number:7,c1:'#1f6bff',c2:'#ffffff',c3:'#ff2d3d',pattern:'stripe',df:0.5,gear:0.5,steer:0.5},
 set:{laps:3,field:10,diff:'medium',cam:'chase',sound:true,quality:matchMedia('(pointer:coarse)').matches?'low':'high',units:'kmh',start:'mid',track:'ita',ttTrack:'ita',rounds:5},
 best:{},champ:null,career:GPCareer.initial()};
let S=JSON.parse(JSON.stringify(DEF));
function loadS(d){ if(!d)return; S.team=Object.assign({},DEF.team,d.team||{}); S.set=Object.assign({},DEF.set,d.set||{}); S.career=d.career||GPCareer.initial(); S.best=d.best||{}; S.champ=d.champ||null; }
let lsOK=false;try{const d=JSON.parse(localStorage.getItem(KEY)||'null');if(d){loadS(d);lsOK=true;}}catch(e){}
function save(){ try{localStorage.setItem(KEY,JSON.stringify(S));}catch(e){} }
const hot=self.claude&&self.claude.hot;

/* ---------------- RENDERER ---------------- */
const canvas=$('c');
const renderer=new THREE.WebGLRenderer({canvas,antialias:true,powerPreference:'high-performance'});
renderer.outputEncoding=THREE.sRGBEncoding;
renderer.toneMapping=THREE.ACESFilmicToneMapping;renderer.toneMappingExposure=1.05;
renderer.shadowMap.type=THREE.PCFSoftShadowMap;
const camera=new THREE.PerspectiveCamera(62,1,0.2,7000);
const MAXANI=renderer.capabilities.getMaxAnisotropy();
function applyQuality(){ const hi=S.set.quality==='high'; renderer.shadowMap.enabled=hi; renderer.setPixelRatio(Math.min(devicePixelRatio||1,hi?2:1.25)); resize(); if(world)world.mats.forEach(m=>m.needsUpdate=true); }
function resize(){ const w=innerWidth,h=innerHeight; renderer.setSize(w,h,false); camera.aspect=w/h; camera.updateProjectionMatrix(); }
addEventListener('resize',resize);

/* ---------------- TEXTURES ---------------- */
function ctex(w,h,draw,rx,ry){ const c=document.createElement('canvas');c.width=w;c.height=h;const g=c.getContext('2d');draw(g,w,h);const t=new THREE.CanvasTexture(c);t.encoding=THREE.sRGBEncoding;t.wrapS=t.wrapT=THREE.RepeatWrapping;t.anisotropy=MAXANI;if(rx)t.repeat.set(rx,ry||rx);return t; }
function noise(g,w,h,n,cols,sz){ for(let i=0;i<n;i++){g.fillStyle=cols[i%cols.length];const s=sz*Math.random()+0.5;g.fillRect(Math.random()*w,Math.random()*h,s,s);} }
const TX={};
function makeTextures(){
 TX.road=ctex(256,512,(g,w,h)=>{g.fillStyle='#45484d';g.fillRect(0,0,w,h);noise(g,w,h,9000,['#3a3d42','#52555b','#2f3236','#5c5f65'],2);
  const gr=g.createLinearGradient(0,0,w,0);gr.addColorStop(0,'rgba(0,0,0,0)');gr.addColorStop(.35,'rgba(0,0,0,.18)');gr.addColorStop(.5,'rgba(0,0,0,.22)');gr.addColorStop(.65,'rgba(0,0,0,.18)');gr.addColorStop(1,'rgba(0,0,0,0)');g.fillStyle=gr;g.fillRect(0,0,w,h);
  g.fillStyle='#e9e9e6';g.fillRect(4,0,7,h);g.fillRect(w-11,0,7,h);});
 TX.grass=ctex(256,256,(g,w,h)=>{for(let i=0;i<8;i++){g.fillStyle=i%2?'#3f7a2f':'#4a8836';g.fillRect(0,i*h/8,w,h/8);}noise(g,w,h,6000,['#3a6e2a','#56963f','#33642a'],2);},1,1);
 TX.sand=ctex(256,256,(g,w,h)=>{g.fillStyle='#d1a86c';g.fillRect(0,0,w,h);noise(g,w,h,9000,['#c49a5e','#dcb57c','#b88d55','#e2c08c'],2);});
 TX.pave=ctex(256,256,(g,w,h)=>{g.fillStyle='#8d8f93';g.fillRect(0,0,w,h);noise(g,w,h,6000,['#7f8185','#9a9ca0','#76787c'],2);g.strokeStyle='rgba(0,0,0,.18)';g.lineWidth=2;for(let i=0;i<=4;i++){g.beginPath();g.moveTo(i*64,0);g.lineTo(i*64,h);g.stroke();g.beginPath();g.moveTo(0,i*64);g.lineTo(w,i*64);g.stroke();}});
 TX.gravel=ctex(256,256,(g,w,h)=>{g.fillStyle='#b9a582';g.fillRect(0,0,w,h);noise(g,w,h,12000,['#a89470','#cbb894','#9c8866','#ddd0b0'],2.5);});
 TX.runoff=ctex(256,256,(g,w,h)=>{g.fillStyle='#4f5257';g.fillRect(0,0,w,h);noise(g,w,h,7000,['#45484d','#5a5d62'],2);g.fillStyle='rgba(40,110,190,.55)';for(let i=0;i<4;i++)g.fillRect(0,i*64,w,32);});
 TX.curb=ctex(64,128,(g,w,h)=>{g.fillStyle='#d6252f';g.fillRect(0,0,w,h/2);g.fillStyle='#f2f2f2';g.fillRect(0,h/2,w,h/2);g.fillStyle='rgba(0,0,0,.12)';g.fillRect(0,0,6,h);});
 TX.check=ctex(128,32,(g,w,h)=>{for(let x=0;x<16;x++)for(let y=0;y<4;y++){g.fillStyle=(x+y)%2?'#111':'#f4f4f4';g.fillRect(x*8,y*8,8,8);}});
 const ads=['VOLTA','NIMBUS OIL','KITE AIR','HELIX','ORBIT TELECOM','PEAK WATCHES','SOLAR DRINKS','RAVEN TYRES'];
 const adc=['#1f6bff','#111','#ff2d3d','#0f6b45','#f4f4f4','#ffcf00','#5b2bd6','#ff7a1a'];
 TX.ads=ctex(2048,64,(g,w,h)=>{const n=ads.length,pw=w/n;ads.forEach((a,i)=>{g.fillStyle=adc[i];g.fillRect(i*pw,0,pw,h);g.fillStyle=(adc[i]==='#f4f4f4'||adc[i]==='#ffcf00')?'#111':'#fff';g.font='italic 900 38px Titillium Web, sans-serif';g.textAlign='center';g.textBaseline='middle';g.fillText(a,i*pw+pw/2,h/2+2);});});
 TX.crowd=ctex(256,64,(g,w,h)=>{g.fillStyle='#2a2f3a';g.fillRect(0,0,w,h);const cs=['#ff2d3d','#1f6bff','#ffd23f','#ffffff','#ff7a1a','#2fd3ff','#c8ff3a','#f0c0a0','#7a4a30'];for(let y=4;y<h;y+=8)for(let x=2;x<w;x+=5){g.fillStyle=cs[(Math.random()*cs.length)|0];g.fillRect(x+Math.random(),y+Math.random()*2,3,4);}});
 TX.win=ctex(64,128,(g,w,h)=>{g.fillStyle='#3a4150';g.fillRect(0,0,w,h);for(let y=4;y<h;y+=10)for(let x=4;x<w;x+=10){g.fillStyle=Math.random()<.5?'#ffe7a8':'#1c2230';g.fillRect(x,y,6,6);}});
 TX.winDay=ctex(64,128,(g,w,h)=>{g.fillStyle='#c9ccd2';g.fillRect(0,0,w,h);for(let y=4;y<h;y+=10)for(let x=4;x<w;x+=10){g.fillStyle=Math.random()<.5?'#6f8aa8':'#4d5f78';g.fillRect(x,y,6,6);}});
}

/* ---------------- SKY / LIGHTING ---------------- */
const TIMES={
 day:{top:'#2f6fcf',hor:'#d7e6f2',bot:'#a9bccb',sun:'#fff4e0',si:1.45,hemi:['#cfe3ff','#4a5a3a',0.6],el:0.9,az:0.6,fog:[500,3000],exp:0.92},
 dusk:{top:'#1d2a55',hor:'#f6a060',bot:'#6b4a40',sun:'#ffb070',si:1.3,hemi:['#8aa0d8','#5a4030',0.7],el:0.16,az:-1.2,fog:[400,2600],exp:1.1},
 night:{top:'#03050b',hor:'#16203a',bot:'#0a0c12',sun:'#dfe8ff',si:0.6,hemi:['#8fa4d0','#2a2a30',0.5],el:1.1,az:0.3,fog:[300,2200],exp:1.25},
};
function skyMat(tm){ return new THREE.ShaderMaterial({side:THREE.BackSide,depthWrite:false,fog:false,uniforms:{top:{value:new THREE.Color(tm.top)},hor:{value:new THREE.Color(tm.hor)},bot:{value:new THREE.Color(tm.bot)},sd:{value:new THREE.Vector3()},sc:{value:new THREE.Color(tm.sun)}},
 vertexShader:'varying vec3 vD;void main(){vD=normalize(position);gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',
 fragmentShader:'uniform vec3 top,hor,bot,sd,sc;varying vec3 vD;void main(){float h=vD.y;vec3 c=h>0.?mix(hor,top,pow(h,.55)):mix(hor,bot,pow(-h,.4));float s=max(dot(vD,sd),0.);c+=sc*(pow(s,600.)*3.+pow(s,12.)*.25);gl_FragColor=vec4(c,1.);}'}); }

/* ---------------- TRACK BUILD ---------------- */
let world=null; // {scene, T, ...}
function trackGeom(def){
 const P=def.pts;let per=0;for(let i=0;i<P.length;i++){const a=P[i],b=P[(i+1)%P.length];per+=Math.hypot(a[0]-b[0],a[1]-b[1]);}
 const s=def.len/per;let cx=0,cz=0;P.forEach(p=>{cx+=p[0];cz+=p[1];});cx/=P.length;cz/=P.length;
 const curve=new THREE.CatmullRomCurve3(P.map(p=>new THREE.Vector3((p[0]-cx)*s,0,(p[1]-cz)*s)),true,'centripetal');
 curve.arcLengthDivisions=6000;
 const L=def.len,N=Math.round(L/2),ds=L/N,scale=L/curve.getLength();
 const pts=curve.getSpacedPoints(N).slice(0,N).map(p=>p.multiplyScalar(scale));



 const T={def,N,ds,L,hw:def.hw,lim:def.hw+def.run};
 const A=()=>new Float32Array(N);
 Object.assign(T,{X:A(),Z:A(),TX:A(),TZ:A(),NX:A(),NZ:A(),K:A(),KS:A(),OFF:A(),VP:A(),LL:A(),LR:A()});
 for(let i=0;i<N;i++){T.X[i]=pts[i].x;T.Z[i]=pts[i].z;}
 T.Y=A();
 // Suzuka's back straight passes over the earlier section after Degner.
 if(def.id==='jpn'){
   let best=Infinity,bridge=0;
   for(let i=0;i<N;i+=2)for(let j=i+150;j<Math.min(N,N+i-150);j+=2){
     const d=(T.X[i]-T.X[j])**2+(T.Z[i]-T.Z[j])**2;
     if(d<best){best=d;bridge=j;}
   }
   for(let i=0;i<N;i++){
     const d=Math.min(Math.abs(i-bridge),N-Math.abs(i-bridge))*ds;
     T.Y[i]=4*(1+Math.cos(Math.PI*Math.min(1,d/180)));
   }
 }
 for(let i=0;i<N;i++){const a=(i+1)%N,b=(i-1+N)%N;let dx=T.X[a]-T.X[b],dz=T.Z[a]-T.Z[b];const l=Math.hypot(dx,dz)||1;T.TX[i]=dx/l;T.TZ[i]=dz/l;T.NX[i]=dz/l;T.NZ[i]=-dx/l;}
 for(let i=0;i<N;i++){const a=(i+1)%N,b=(i-1+N)%N;T.K[i]=((T.TX[a]-T.TX[b])*T.NX[i]+(T.TZ[a]-T.TZ[b])*T.NZ[i])/(2*ds);}
 const sm=(src,w)=>{const o=A();for(let i=0;i<N;i++){let t=0;for(let k=-w;k<=w;k++)t+=src[(i+k+N)%N];o[i]=t/(2*w+1);}return o;};
 T.KS=sm(T.K,4);const KW=sm(T.K,18);
 for(let i=0;i<N;i++){T.OFF[i]=clamp(KW[i]*1700,-(T.hw-1.6),T.hw-1.6);}
 T.OFF=sm(T.OFF,10);
 // inside-of-corner limits so barriers don't fold
 for(let i=0;i<N;i++){const k=KW[i],r=1/Math.max(Math.abs(k),1e-6);const inner=Math.max(T.hw+1.5,Math.min(T.lim,r*0.8));
  // +n side is inside when k>0
  T.LR[i]=k>0?inner:T.lim; T.LL[i]=k<0?inner:T.lim;}
 T.LR=sm(T.LR,6);T.LL=sm(T.LL,6);
 // speed profile
 for(let i=0;i<N;i++){const r=1/Math.max(Math.abs(T.KS[i]),1e-6);const den=1-G*KDF*r;T.VP[i]=den<=0.03?96:Math.min(96,Math.sqrt(G*1.6*r/den));}
 for(let p=0;p<2;p++)for(let i=N-1;i>=0;i--){const j=(i+1)%N;T.VP[i]=Math.min(T.VP[i],Math.sqrt(T.VP[j]*T.VP[j]+2*30*ds));}
 // bounds
 let mnx=1e9,mxx=-1e9,mnz=1e9,mxz=-1e9;for(let i=0;i<N;i++){mnx=Math.min(mnx,T.X[i]);mxx=Math.max(mxx,T.X[i]);mnz=Math.min(mnz,T.Z[i]);mxz=Math.max(mxz,T.Z[i]);}
 T.bounds={mnx,mxx,mnz,mxz};
 return T;
}
function buildWorld(def){
 if(world)disposeWorld();
 const T=trackGeom(def),tm=TIMES[def.time],scene=new THREE.Scene(),mats=[];
 const M=(o)=>{const m=new THREE.MeshStandardMaterial(o);mats.push(m);return m;};
 scene.fog=new THREE.Fog(tm.hor,tm.fog[0],tm.fog[1]);
 const sky=new THREE.Mesh(new THREE.SphereGeometry(5000,32,16),skyMat(tm));scene.add(sky);
 const sd=new THREE.Vector3(Math.cos(tm.az)*Math.cos(tm.el),Math.sin(tm.el),Math.sin(tm.az)*Math.cos(tm.el)).normalize();
 sky.material.uniforms.sd.value.copy(sd);
 const hemi=new THREE.HemisphereLight(tm.hemi[0],tm.hemi[1],tm.hemi[2]);scene.add(hemi);
 const sun=new THREE.DirectionalLight(tm.sun,tm.si);sun.castShadow=true;sun.shadow.mapSize.set(2048,2048);
 const sc=sun.shadow.camera;sc.left=-70;sc.right=70;sc.top=70;sc.bottom=-70;sc.near=10;sc.far=400;sun.shadow.bias=-0.0005;sun.shadow.normalBias=0.05;
 scene.add(sun,sun.target);
 renderer.toneMappingExposure=tm.exp;
 // env map from sky
 const es=new THREE.Scene();es.add(new THREE.Mesh(new THREE.SphereGeometry(100,32,16),skyMat(tm)));es.children[0].material.uniforms.sd.value.copy(sd);
 const env=null;
 const th=def.theme;
 // ground
 const gt=(th==='desert'?TX.sand:th==='city'?TX.pave:TX.grass).clone();gt.needsUpdate=true;gt.repeat.set(500,500);
 const ground=new THREE.Mesh(new THREE.PlaneGeometry(9000,9000),M({map:gt,roughness:1,metalness:0,color:def.time==='night'?0x55585e:0xffffff}));ground.rotation.x=-Math.PI/2;ground.receiveShadow=true;scene.add(ground);
 const N=T.N,ds=T.ds;
 function ribbon(fa,fb,y,vs,mat,mask){
  const pos=[],uv=[],nor=[],idx=[];
  for(let i=0;i<=N;i++){const j=i%N;const a=fa(j),b=fb(j);pos.push(T.X[j]+T.NX[j]*a,y+T.Y[j],T.Z[j]+T.NZ[j]*a,T.X[j]+T.NX[j]*b,y+T.Y[j],T.Z[j]+T.NZ[j]*b);uv.push(0,i*ds/vs,1,i*ds/vs);nor.push(0,1,0,0,1,0);}
  for(let i=0;i<N;i++){if(mask&&!mask[i])continue;const a=2*i;idx.push(a,a+2,a+1,a+1,a+2,a+3);}
  const g=new THREE.BufferGeometry();g.setAttribute('position',new THREE.Float32BufferAttribute(pos,3));g.setAttribute('uv',new THREE.Float32BufferAttribute(uv,2));g.setAttribute('normal',new THREE.Float32BufferAttribute(nor,3));g.setIndex(idx);
  const m=new THREE.Mesh(g,mat);m.receiveShadow=true;scene.add(m);return m;}
 function wall(fo,h,vs,mat){
  const pos=[],uv=[],idx=[];
  for(let i=0;i<=N;i++){const j=i%N,o=fo(j);const x=T.X[j]+T.NX[j]*o,z=T.Z[j]+T.NZ[j]*o;pos.push(x,T.Y[j],z,x,T.Y[j]+h,z);uv.push(i*ds/vs,0,i*ds/vs,1);}
  for(let i=0;i<N;i++){const a=2*i;idx.push(a,a+2,a+1,a+1,a+2,a+3);}
  const g=new THREE.BufferGeometry();g.setAttribute('position',new THREE.Float32BufferAttribute(pos,3));g.setAttribute('uv',new THREE.Float32BufferAttribute(uv,2));g.setIndex(idx);g.computeVertexNormals();
  const m=new THREE.Mesh(g,mat);m.castShadow=false;m.receiveShadow=true;scene.add(m);return m;}
 const hw=T.hw;
 const roadM=M({map:TX.road,roughness:0.86,metalness:0,side:THREE.DoubleSide});
 ribbon(()=>-hw,()=>hw,0.04,22,roadM);
 const runT=(th==='city'?TX.runoff:th==='desert'?TX.runoff:TX.gravel);
 const runM=M({map:runT,roughness:1,side:THREE.DoubleSide});
 ribbon(j=>-T.LL[j],()=>-hw-1.3,0.02,12,runM);ribbon(()=>hw+1.3,j=>T.LR[j],0.02,12,runM);
 // curbs
 const mask=new Uint8Array(N);for(let i=0;i<N;i++)if(Math.abs(T.KS[i])>1/230)for(let k=-4;k<=4;k++)mask[(i+k+N)%N]=1;
 const curbM=M({map:TX.curb,roughness:0.7,side:THREE.DoubleSide,polygonOffset:true,polygonOffsetFactor:-2});
 ribbon(()=>-hw-1.4,()=>-hw+0.1,0.05,4,curbM,mask);ribbon(()=>hw-0.1,()=>hw+1.4,0.05,4,curbM,mask);
 // barriers
 const adM=M({map:TX.ads,roughness:0.6,side:THREE.DoubleSide});
 wall(j=>-T.LL[j],1.15,-70,adM);wall(j=>T.LR[j],1.15,70,adM);
 const fenceM=M({color:0x9aa0a8,metalness:0.6,roughness:0.5,transparent:true,opacity:0.35,side:THREE.DoubleSide,depthWrite:false});
 if(th!=='city'){const f1=wall(j=>-T.LL[j]-0.3,3.2,10,fenceM),f2=wall(j=>T.LR[j]+0.3,3.2,10,fenceM);f1.position.y=1.15;f2.position.y=1.15;f1.scale.y=1;}
 // align helper
 const place=(o,i,lat,y)=>{o.position.set(T.X[i]+T.NX[i]*lat,(y||0)+T.Y[i],T.Z[i]+T.NZ[i]*lat);o.rotation.y=Math.atan2(T.TX[i],T.TZ[i]);scene.add(o);return o;};
 // Distance boards before low-speed corners. Skip closely spaced bends.
 const boards=[150,100,50].map(distance=>{
   const texture=ctex(256,128,(g,w,h)=>{
     g.fillStyle='#f9f8ee';g.fillRect(0,0,w,h);g.fillStyle='#101419';
     g.font='900 106px Arial';g.textAlign='center';g.fillText(distance,w/2,103);
   });
   return M({map:texture,roughness:.78,emissiveMap:texture,emissive:0x555555});
 });
 let previous=-Infinity;
 for(let i=0;i<N;i++){
   if(T.VP[i]>43 || T.VP[(i+N-1)%N]<T.VP[i] || T.VP[(i+1)%N]<=T.VP[i] ||
      T.VP[(i+N-80)%N]<52 || i-previous<110)continue;
   previous=i;
   const outside=T.KS[i]>0?-1:1;
   boards.forEach((mat,k)=>{
     const j=(i+N-Math.round((150-50*k)/ds))%N;
     const board=new THREE.Mesh(new THREE.PlaneGeometry(2.4,1.2),mat);
     place(board,j,outside*((outside>0?T.LR[j]:T.LL[j])-.25),1.85);
     board.rotateY(Math.PI);
   });
 }
 // start line
 const sl=new THREE.Mesh(new THREE.PlaneGeometry(hw*2,1.6),M({map:TX.check,roughness:.8,polygonOffset:true,polygonOffsetFactor:-3}));sl.geometry.rotateX(-Math.PI/2);place(sl,0,0,0.06);
 // grid slots
 const slotM=M({color:0xf2f2f2,roughness:.8,polygonOffset:true,polygonOffsetFactor:-3});
 for(let k=0;k<20;k++){const g=gridPose(T,k);const m=new THREE.Mesh(new THREE.PlaneGeometry(2.4,0.3),slotM);m.geometry.rotateX(-Math.PI/2);place(m,g.i,g.lat,0.06).position.add(new THREE.Vector3(T.TX[g.i]*2.6,0,T.TZ[g.i]*2.6));}
 // gantry + lights
 const darkM=M({color:0x22252b,metalness:.5,roughness:.5});
 const gw=hw*2+4;const gan=new THREE.Group();
 const post=new THREE.BoxGeometry(0.5,7,0.5);[-1,1].forEach(s=>{const p=new THREE.Mesh(post,darkM);p.position.set(s*gw/2,3.5,0);p.castShadow=true;gan.add(p);});
 const beam=new THREE.Mesh(new THREE.BoxGeometry(gw,1.1,0.8),darkM);beam.position.y=6.8;beam.castShadow=true;gan.add(beam);
 const lampM=[];for(let k=0;k<5;k++){const m=M({color:0x330508,emissive:0x000000,roughness:.4});lampM.push(m);const l=new THREE.Mesh(new THREE.BoxGeometry(0.7,0.7,0.2),m);l.position.set((k-2)*1.2,6.8,-0.5);gan.add(l);}
 place(gan,(N+4)%N,0,0);
 // grandstands
 const crowdM=M({map:TX.crowd,roughness:.9});const roofM=M({color:0xdde2e8,metalness:.3,roughness:.5});
 function stand(i,side,len){const g=new THREE.Group();for(let r=0;r<5;r++){const b=new THREE.Mesh(new THREE.BoxGeometry(len,1.3,2.4),r%2?crowdM:crowdM);b.position.set(0,0.65+r*1.3,side*(r*2.2));b.castShadow=true;b.receiveShadow=true;g.add(b);}
  const roof=new THREE.Mesh(new THREE.BoxGeometry(len+2,0.3,13),roofM);roof.position.set(0,9.5,side*4.6);roof.castShadow=true;g.add(roof);
  for(let x=-len/2;x<=len/2;x+=len/4){const p=new THREE.Mesh(new THREE.BoxGeometry(0.3,9.5,0.3),darkM);p.position.set(x,4.75,side*10);g.add(p);}
  const lat=side*((side>0?T.LR[i]:T.LL[i])+6);const o=new THREE.Group();g.rotation.y=Math.PI/2;o.add(g);place(o,i,lat,0);
 }
 stand(Math.round(N*0.012),1,60);stand(Math.round(N*0.03),1,60);stand(Math.round(N*0.995)%N,-1,60);
 for(let q=0;q<3;q++){let best=0,bi=0;for(let i=0;i<N;i+=7){const v=Math.abs(T.KS[i]);if(v>best&&!(Math.abs(i-N*(q/3+0.15))>N*0.2)){best=v;bi=i;}}stand(bi,T.KS[bi]>0?-1:1,50);}
 // pit building
 const pit=new THREE.Mesh(new THREE.BoxGeometry(8,6,160),M({color:0xe8ecf0,roughness:.6}));pit.castShadow=true;pit.receiveShadow=true;place(pit,Math.round(N*0.02),-(T.LL[Math.round(N*0.02)]+12),3);
 // scenery
 const far=(x,z,d)=>{const d2=d*d;for(let i=0;i<N;i+=3){const dx=x-T.X[i],dz=z-T.Z[i];if(dx*dx+dz*dz<d2)return false;}return true;};
 const B=T.bounds,pad=260;const dummy=new THREE.Object3D();const col=new THREE.Color();
 if(th==='city'){
  const n=260;const bm=M({map:def.time==='night'?TX.win:TX.winDay,emissiveMap:def.time==='night'?TX.win:null,emissive:def.time==='night'?0xffffff:0x000000,emissiveIntensity:def.time==='night'?0.9:0,roughness:.5,metalness:.2});
  const inst=new THREE.InstancedMesh(new THREE.BoxGeometry(1,1,1),bm,n);let c=0;
  for(let t=0;t<4000&&c<n;t++){const x=rnd(B.mnx-pad,B.mxx+pad),z=rnd(B.mnz-pad,B.mxz+pad);const w=rnd(14,34),d=rnd(14,34);if(!far(x,z,T.lim+Math.max(w,d)*0.75+6))continue;const h=rnd(12,def.time==='night'?110:70);dummy.position.set(x,h/2,z);dummy.scale.set(w,h,d);dummy.rotation.y=rnd(0,3);dummy.updateMatrix();inst.setMatrixAt(c,dummy.matrix);col.setHSL(rnd(0.55,0.65),rnd(0,.2),rnd(.55,.9));inst.setColorAt(c,col);c++;}
  inst.count=c;inst.castShadow=true;inst.receiveShadow=true;scene.add(inst);
 } else {
  const n=th==='desert'?140:420;
  const fol=new THREE.InstancedMesh(new THREE.ConeGeometry(1,1,7),M({color:0xffffff,roughness:.9}),n);
  const tr=new THREE.InstancedMesh(new THREE.CylinderGeometry(0.25,0.35,1,5),M({color:0x5a4030,roughness:1}),n);let c=0;
  for(let t=0;t<6000&&c<n;t++){const x=rnd(B.mnx-pad,B.mxx+pad),z=rnd(B.mnz-pad,B.mxz+pad);if(!far(x,z,T.lim+12))continue;const s=rnd(0.7,1.5);
   const fh=th==='desert'?3*s:9*s,fr=th==='desert'?2.2*s:3.2*s;dummy.position.set(x,2.5*s+fh/2,z);dummy.scale.set(fr,fh,fr);dummy.rotation.set(0,rnd(0,6),0);dummy.updateMatrix();fol.setMatrixAt(c,dummy.matrix);
   col.setHSL(th==='desert'?rnd(0.18,0.25):rnd(0.25,0.33),rnd(.35,.6),th==='desert'?rnd(.25,.35):rnd(.16,.28));fol.setColorAt(c,col);
   dummy.position.set(x,1.25*s,z);dummy.scale.set(s,2.5*s,s);dummy.updateMatrix();tr.setMatrixAt(c,dummy.matrix);c++;}
  fol.count=tr.count=c;fol.castShadow=true;scene.add(fol,tr);
 }
 // horizon hills
 const hillM=M({color:th==='desert'?0xa98a64:th==='city'?0x5a6270:0x6a8466,roughness:1});
 const cxm=(B.mnx+B.mxx)/2,czm=(B.mnz+B.mxz)/2,R=Math.max(B.mxx-B.mnx,B.mxz-B.mnz)/2+900;
 for(let k=0;k<26;k++){const a=k/26*Math.PI*2+rnd(0,.2);const h=th==='city'?rnd(60,200):rnd(120,380);const m=new THREE.Mesh(new THREE.SphereGeometry(1,24,12,0,Math.PI*2,0,Math.PI/2),hillM);m.scale.set(rnd(300,620),h*0.7,rnd(300,620));m.position.set(cxm+Math.cos(a)*R*rnd(1,1.25),-4,czm+Math.sin(a)*R*rnd(1,1.25));scene.add(m);}
 // night floodlights
 if(def.time!=='day'){
  const n=Math.floor(N/40);const pm=new THREE.InstancedMesh(new THREE.CylinderGeometry(0.15,0.2,1,5),darkM,n*1);
  const hm=new THREE.InstancedMesh(new THREE.BoxGeometry(1.6,0.4,0.8),M({color:0xffffff,emissive:0xfff2d0,emissiveIntensity:2}),n);
  for(let k=0;k<n;k++){const i=k*40,s=k%2?1:-1;const o=s*((s>0?T.LR[i]:T.LL[i])+2.5);const x=T.X[i]+T.NX[i]*o,z=T.Z[i]+T.NZ[i]*o;dummy.rotation.set(0,0,0);dummy.position.set(x,7,z);dummy.scale.set(1,14,1);dummy.updateMatrix();pm.setMatrixAt(k,dummy.matrix);dummy.position.set(x-T.NX[i]*s*0.6,14,z-T.NZ[i]*s*0.6);dummy.scale.set(1,1,1);dummy.rotation.y=Math.atan2(T.TX[i],T.TZ[i]);dummy.updateMatrix();hm.setMatrixAt(k,dummy.matrix);}
  scene.add(pm,hm);
 }
 // minimap path
 const mm={};const bw=B.mxx-B.mnx,bh=B.mxz-B.mnz,sz=Math.max(bw,bh);mm.s=300/sz;mm.ox=170-(B.mnx+bw/2)*mm.s;mm.oz=170-(B.mnz+bh/2)*mm.s;
 // tv cams
 const tv=[];for(let k=0;k<14;k++){const i=Math.floor(k*N/14);const s=T.KS[i]>0?-1:1;const o=s*((s>0?T.LR[i]:T.LL[i])+8);tv.push(new THREE.Vector3(T.X[i]+T.NX[i]*o,T.Y[i]+6+rnd(0,6),T.Z[i]+T.NZ[i]*o));}
 world={boards,scene,T,def,sun,sd,sky,lampM,mats,mm,tv,env,fx:makeFX(scene,T)};
 applyQuality();
 return world;
}
/* ---------------- EFFECTS: tyre smoke, dust, skid marks ---------------- */
function makeFX(scene,T){
 const NP=500,pos=new Float32Array(NP*3),al=new Float32Array(NP),sz=new Float32Array(NP),col=new Float32Array(NP*3),vel=new Float32Array(NP*3),life=new Float32Array(NP),max=new Float32Array(NP);let pi=0;
 const g=new THREE.BufferGeometry();g.setAttribute('position',new THREE.BufferAttribute(pos,3));g.setAttribute('al',new THREE.BufferAttribute(al,1));g.setAttribute('sz',new THREE.BufferAttribute(sz,1));g.setAttribute('c',new THREE.BufferAttribute(col,3));
 const tex=ctex(64,64,(x,w,h)=>{const r=x.createRadialGradient(32,32,2,32,32,32);r.addColorStop(0,'rgba(255,255,255,1)');r.addColorStop(1,'rgba(255,255,255,0)');x.fillStyle=r;x.fillRect(0,0,w,h);});
 const mat=new THREE.ShaderMaterial({transparent:true,depthWrite:false,uniforms:{map:{value:tex},ps:{value:renderer.getPixelRatio()*innerHeight*0.5}},
  vertexShader:'attribute float al;attribute float sz;attribute vec3 c;varying float vA;varying vec3 vC;uniform float ps;void main(){vA=al;vC=c;vec4 mv=modelViewMatrix*vec4(position,1.);gl_PointSize=sz*ps/max(-mv.z,.5);gl_Position=projectionMatrix*mv;}',
  fragmentShader:'uniform sampler2D map;varying float vA;varying vec3 vC;void main(){float a=texture2D(map,gl_PointCoord).a*vA;if(a<.01)discard;gl_FragColor=vec4(vC,a);}'});
 const pts=new THREE.Points(g,mat);pts.frustumCulled=false;scene.add(pts);
 function emit(x,y,z,vx,vz,c,size,lf){const i=pi;pi=(pi+1)%NP;pos[i*3]=x;pos[i*3+1]=y;pos[i*3+2]=z;vel[i*3]=vx+rnd(-1,1);vel[i*3+1]=rnd(0.6,1.6);vel[i*3+2]=vz+rnd(-1,1);col[i*3]=c[0];col[i*3+1]=c[1];col[i*3+2]=c[2];life[i]=max[i]=lf;sz[i]=size;al[i]=0.5;}
 // skid marks: ring buffer of quads
 const NS=2400,sp=new Float32Array(NS*18),sa=new Float32Array(NS*6);let si=0;
 const sg=new THREE.BufferGeometry();sg.setAttribute('position',new THREE.BufferAttribute(sp,3));sg.setAttribute('a',new THREE.BufferAttribute(sa,1));
 const sm=new THREE.ShaderMaterial({transparent:true,depthWrite:false,polygonOffset:true,polygonOffsetFactor:-4,vertexShader:'attribute float a;varying float vA;void main(){vA=a;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',fragmentShader:'varying float vA;void main(){gl_FragColor=vec4(.04,.04,.045,vA);}'});
 const skid=new THREE.Mesh(sg,sm);skid.frustumCulled=false;scene.add(skid);
 function mark(ax,az,bx,bz,a,height){const dx=bx-ax,dz=bz-az,l=Math.hypot(dx,dz);if(l<0.05||l>4)return;const nx=-dz/l*0.17,nz=dx/l*0.17,y=height+0.065,o=si*18;
  const v=[ax+nx,y,az+nz, ax-nx,y,az-nz, bx+nx,y,bz+nz, ax-nx,y,az-nz, bx-nx,y,bz-nz, bx+nx,y,bz+nz];sp.set(v,o);sa.fill(a,si*6,si*6+6);si=(si+1)%NS;sg.attributes.position.needsUpdate=true;sg.attributes.a.needsUpdate=true;}
 const W=[[0.78,-1.82],[-0.78,-1.82],[0.8,1.78],[-0.8,1.78]];
 const SMOKE=[0.86,0.86,0.88],DUST=th=>th==='desert'?[0.78,0.64,0.45]:th==='city'?[0.6,0.6,0.62]:[0.55,0.47,0.33];
 return {update(dt,cars,cam){
  for(const c of cars){const dx=c.x-cam.position.x,dz=c.z-cam.position.z;if(dx*dx+dz*dz>160*160){c.wl=null;continue;}
   const sh=Math.sin(c.h),ch=Math.cos(c.h),v=Math.max(0,c.v);const lock=c.brk>0.85&&v>28&&!c.remote,slide=c.slip>0.35&&v>8,dirt=c.off&&v>10;
   const wp=W.map(([x,z])=>[c.x+ch*x+sh*z,c.z-sh*x+ch*z]);
   if(slide||lock){for(let k=0;k<(lock?4:2);k++){const p=wp[lock?2+k%2:k%2];if(Math.random()<dt*40)emit(p[0],T.Y[c.idx]+0.3,p[1],-sh*v*0.15,-ch*v*0.15,SMOKE,lock?1.2:2.2,1.6);}}
   if(dirt){for(let k=0;k<2;k++){const p=wp[k];if(Math.random()<dt*50)emit(p[0],T.Y[c.idx]+0.3,p[1],-sh*v*0.2,-ch*v*0.2,DUST(world.def.theme),2.6,1.2);}}
   const doMark=(slide||lock)&&!c.off;
   if(doMark&&c.wl){const ks=lock?[0,1,2,3]:[0,1];ks.forEach(k=>mark(c.wl[k][0],c.wl[k][1],wp[k][0],wp[k][1],lock?0.35:0.5,T.Y[c.idx]));}
   c.wl=doMark?wp:null;}
  for(let i=0;i<NP;i++){if(life[i]<=0){al[i]=0;continue;}life[i]-=dt;const t=1-life[i]/max[i];pos[i*3]+=vel[i*3]*dt;pos[i*3+1]+=vel[i*3+1]*dt;pos[i*3+2]+=vel[i*3+2]*dt;vel[i*3]*=0.97;vel[i*3+2]*=0.97;sz[i]+=dt*3.2;al[i]=0.45*(1-t)*(1-t);}
  g.attributes.position.needsUpdate=g.attributes.al.needsUpdate=g.attributes.sz.needsUpdate=g.attributes.c.needsUpdate=true;
 }};
}
function disposeWorld(){ world.boards.forEach(m=>m.map.dispose());world.scene.traverse(o=>{if(o.geometry)o.geometry.dispose();if(o.material){(Array.isArray(o.material)?o.material:[o.material]).forEach(m=>m.dispose());}}); world=null; }
function gridPose(T,k){ const i=(T.N-8-k*4+T.N)%T.N; return {i,lat:(k%2?-1:1)*2.8}; }

/* ---------------- CAR MODEL ---------------- */
const geoCache={};
function gC(k,f){return geoCache[k]||(geoCache[k]=f());}
function numTex(num,fg,bg){ return ctex(128,128,(g,w,h)=>{g.fillStyle=bg;g.fillRect(0,0,w,h);g.font='italic 900 92px Titillium Web, sans-serif';g.textAlign='center';g.textBaseline='middle';g.lineWidth=8;g.strokeStyle=bg;g.fillStyle=fg;g.fillText(String(num),w/2,h/2+6);}); }
function makeCar(L,ghost){ return window.GPCar.make(L,ghost); }

/* ---------------- ROSTER ---------------- */
function teamOf(ti){ return ti===0?{id:'you',name:S.team.name||'Your Team',c1:S.team.c1,c2:S.team.c2,c3:S.team.c3,perf:0.975}:TEAMS[ti]; }
function roster(n){
 const list=[{key:'p',name:S.team.driver||'You',num:S.team.number,ti:0,player:true},{key:'d1',name:DRV[1][0],num:DRV[1][1],ti:0}];
 for(let t=1;t<10;t++)list.push({key:'d'+(t*2),name:DRV[t*2][0],num:DRV[t*2][1],ti:t});
 for(let t=1;t<10;t++)list.push({key:'d'+(t*2+1),name:DRV[t*2+1][0],num:DRV[t*2+1][1],ti:t});
 return list.slice(0,n);
}
const code=n=>{const p=n.trim().split(/\s+/);return (p[p.length-1]||'YOU').slice(0,3).toUpperCase();};

/* ---------------- CARS / PHYSICS ---------------- */
function params(setup,perf){
 const df=setup.df,gear=setup.gear;
 const dfm=0.78+0.44*df, cd=0.00031*(0.86+0.3*df);
 return {dfm,cd,P:0.00031*Math.pow(96,3)*perf,vLim:86+14*gear,aTr:13.5-3*gear,steer:0.8+0.4*setup.steer,mech:0.985+0.015*perf};
}
function spawnCar(entry,k,T,isAI){
 const lv=entry.liv;const tm=lv?{id:'net',name:lv.clan||'Independent',c1:lv.c1,c2:lv.c2,c3:lv.c3,perf:1}:teamOf(entry.ti);
 let L=lv&&!entry.player?{c1:lv.c1,c2:lv.c2,c3:lv.c3,pattern:lv.pattern,number:lv.number}:entry.player?{c1:S.team.c1,c2:S.team.c2,c3:S.team.c3,pattern:S.team.pattern,number:S.team.number}:{c1:tm.c1,c2:tm.c2,c3:tm.c3,pattern:entry.ti%3===0?'chevron':entry.ti%3===1?'stripe':'split',number:entry.num};
  if(entry.player)L=GPCareer.look(S.career,L);
  else if(lv){L.model=lv.model;if(/^#[0-9a-f]{6}$/i.test(lv.suit))L.suit=lv.suit;}
  else L.model=['apex','velo','orion'][entry.ti%3];
 const mesh=makeCar(L);world.scene.add(mesh);
 const gp=gridPose(T,k);
 const c={e:entry,tm,mesh,x:T.X[gp.i]+T.NX[gp.i]*gp.lat,z:T.Z[gp.i]+T.NZ[gp.i]*gp.lat,h:Math.atan2(T.TX[gp.i],T.TZ[gp.i]),v:0,steer:0,thr:0,brk:0,idx:gp.i,lat:gp.lat,
  laps:-1,half:true,buf:[],lapStart:0,last:null,best:null,fin:false,finT:null,prog:0,off:false,slip:0,wallT:0,stuck:0,ai:isAI,avoid:0,wrong:0,pos:k+1,spin:0};
 const perf=entry.player?0.995:tm.perf;
 c.p=params(entry.player?S.team:{df:.5,gear:.5,steer:.5},perf);
  if(entry.player && ['quick','champ'].includes(race.mode))GPCareer.tune(S.career,c.p);
  c.temp=78;c.wear=0;c.flap=0;
 const d=DIFF[race?race.diff:'medium']||0.92;
 c.skill=entry.player?1:d*(0.975+(tm.perf-0.95)*0.55)*rnd(0.993,1.007);
 c.prog=progOf(c,T);
 return c;
}
function progOf(c,T){ return c.laps*T.N+c.idx-(c.laps<0?0:0); }
function stepCar(c,h,T){
 const p=c.p;let v=c.v;const sp=Math.abs(v);
 const onKerb=Math.abs(c.lat)>T.hw-.45 && Math.abs(c.lat)<T.hw+1.3 && Math.abs(T.KS[c.idx])>1/230;
 const load=Math.min(1,sp/55)*(c.slip+.65*c.brk+.18*c.thr);
 c.temp+=h*((72+load*54-c.temp)*.075-(c.off?1:0));
 c.wear=Math.min(1,c.wear+h*sp*(.0000025+.000006*load));
 const grip=1-Math.min(.12,Math.abs(c.temp-92)*.0015)-.14*c.wear;
 const surf=(onKerb?.9:c.off?.62:1)*grip*Math.sqrt(1-.36*c.brk*c.brk);
 c.kerb=onKerb;
 // Automatic straight-line flap and slipstream, with a brake override.
 const open=sp>42 && c.thr>.85 && c.brk<.03 && !c.off && Math.abs(c.steer)<.17 && Math.abs(T.KS[c.idx])<.0015;
 c.flap=clamp(c.flap+h*(open?3:-10),0,1);
 c.tow=0;
 if(sp>30 && !race.net)for(const other of race.cars){
   const gap=(other.prog-c.prog)*T.ds;
   if(gap>4 && gap<55 && Math.abs(c.lat-other.lat)<2 && other.v>25)c.tow=Math.max(c.tow,1-gap/55);
 }
 const aLat=G*(1.6*p.mech+KDF*p.dfm*v*v*(1-.15*c.flap))*surf;
 // longitudinal
 if(c.brk>0.3&&v<=0.6&&c.thr<0.1){ v=Math.max(-9,v-7*h); }
 else{
  let a=0;
  if(v<0){a+=12;}
  else{
   if(c.thr>0&&v<p.vLim)a+=c.thr*Math.min(p.aTr*(c.off?0.65:1),p.P/Math.max(v,5));
   a-=p.cd*v*v*(1-.13*c.flap-.12*c.tow)+0.3+(c.off?2.6+0.0045*v*v:0);
   if(c.brk>0)a-=c.brk*(p.braking||1)*grip*(26+0.0042*v*v*p.dfm)*(c.off?0.55:1);
  }
  v+=a*h;if(c.v>=0&&v<0&&c.thr===0)v=0;if(c.v<0&&v>0)v=0;
 }
 // steering (positive = right)
 const dMax=0.47*p.steer/(1+sp/24);
 const delta=c.steer*dMax;
 let yaw=v*Math.tan(delta)/WB;
 const aReq=Math.abs(yaw*v);
 if(aReq>aLat&&sp>4){ const over=aReq-aLat; yaw=Math.sign(yaw)*aLat*1.05/sp; v-=Math.sign(v)*Math.min(sp,over*0.1)*h; c.slip=Math.min(1,over/aLat); } else c.slip*=0.92;
 c.v=v;c.h-=yaw*h;c.delta=delta;
 c.x+=Math.sin(c.h)*v*h;c.z+=Math.cos(c.h)*v*h;
 trackUpdate(c,T);
}
function trackUpdate(c,T){
 const N=T.N;let best=1e18,bi=c.idx;
 for(let o=-30;o<=30;o++){const j=(c.idx+o+N)%N;const dx=c.x-T.X[j],dz=c.z-T.Z[j];const d=dx*dx+dz*dz;if(d<best){best=d;bi=j;}}
 if(best>3600){for(let j=0;j<N;j++){const dx=c.x-T.X[j],dz=c.z-T.Z[j];const d=dx*dx+dz*dz;if(d<best){best=d;bi=j;}}}
 const prev=c.idx;c.idx=bi;
 c.lat=(c.x-T.X[bi])*T.NX[bi]+(c.z-T.Z[bi])*T.NZ[bi];
 if(bi>N*0.4&&bi<N*0.6)c.half=true;
 if(prev>N*0.75&&bi<N*0.25){ if(c.half)lapCross(c); }
 else if(prev<N*0.25&&bi>N*0.75){ c.laps--; c.half=true; }
 // barriers
 const lim=(c.lat>0?T.LR[bi]:T.LL[bi])-1.1;
 if(Math.abs(c.lat)>lim){const s=Math.sign(c.lat),push=Math.abs(c.lat)-lim;c.x-=T.NX[bi]*push*s;c.z-=T.NZ[bi]*push*s;c.lat=s*lim;
  const tang=Math.atan2(T.TX[bi],T.TZ[bi]);let dh=wrapA(tang-c.h);if(Math.abs(dh)>Math.PI/2)dh=wrapA(tang+Math.PI-c.h);
  if(c.wallT<=0){c.v*=1-Math.min(0.75,Math.abs(Math.sin(dh))*1.3);if(c===race?.player)shake=0.5;}
  c.h+=dh*0.08;c.v*=0.996;c.wallT=0.3;}
 c.off=Math.abs(c.lat)>T.hw+1.2;
 // wrong way
 const dot=Math.sin(c.h)*T.TX[bi]+Math.cos(c.h)*T.TZ[bi];
 c.wrong=dot<-0.3&&c.v>3?c.wrong+H:Math.max(0,c.wrong-H*2);
 c.prog=c.laps*N+bi;
}
function lapCross(c){
 c.half=false;c.laps++;
 const R=race;
 if(c.laps>0){const lt=R.t-c.lapStart;c.last=lt;if(c.best==null||lt<c.best)c.best=lt;
  if(R.mode!=='tt'&&!R.demo&&(R.fast==null||lt<R.fast.t)){R.fast={t:lt,c};if(c===R.player)flash('Fastest lap',fmt(lt),1.8);}
  if(R.mode==='tt'&&c===R.player)ttLap(lt);
 }
 if(R.mode==='tt'||c.laps>0)c.lapStart=R.t;
 if(R.mode==='tt'&&c===R.player){R.rec=[];R.recT=0;}
 if(R.mode!=='tt'&&!R.demo&&c.laps>=R.laps&&!c.fin){c.fin=true;c.finT=R.t;R.order.push(c);if(c===R.player)playerFinished();}
 if(c===R.player&&R.mode!=='tt'&&c.laps===R.laps-1&&R.laps>1)flash('Final lap','',1.6);
}
function collide(cars){
 for(let i=0;i<cars.length;i++)for(let j=i+1;j<cars.length;j++){
  const a=cars[i],b=cars[j];const dx=b.x-a.x,dz=b.z-a.z;if(dx*dx+dz*dz>30)continue;if(Math.abs(world.T.Y[a.idx]-world.T.Y[b.idx])>2)continue;
  for(const sa of[-1.3,1.3])for(const sb of[-1.3,1.3]){
   const ax=a.x+Math.sin(a.h)*sa,az=a.z+Math.cos(a.h)*sa,bx=b.x+Math.sin(b.h)*sb,bz=b.z+Math.cos(b.h)*sb;
   const ex=bx-ax,ez=bz-az,d=Math.hypot(ex,ez),r=2.1;
   if(d<r&&d>1e-4){const o=(r-d)/2,nx=ex/d,nz=ez/d;a.x-=nx*o;a.z-=nz*o;b.x+=nx*o;b.z+=nz*o;
    const behind=a.prog<b.prog?a:b,front=behind===a?b:a;if(behind.v>front.v){const dv=behind.v-front.v;behind.v-=dv*0.5;front.v+=dv*0.3;}
    if(a===race.player||b===race.player)shake=Math.max(shake,0.25);}
  }}
}
function aiDrive(c,T,h){
 const N=T.N,v=Math.max(c.v,0);
 const look=Math.round(5+v*0.3);const j=(c.idx+look)%N;
 let off=clamp(T.OFF[j]*0.9+c.avoid,-(T.hw-1.2),T.hw-1.2);
 const tx=T.X[j]+T.NX[j]*off,tz=T.Z[j]+T.NZ[j]*off;
 const dx=tx-c.x,dz=tz-c.z,Ld=Math.hypot(dx,dz)||1;
 const ang=wrapA(Math.atan2(dx,dz)-c.h);
 const dMax=0.47*c.p.steer/(1+v/24);
 c.steer=clamp(-Math.atan(2*WB*Math.sin(ang)/Ld)/dMax,-1,1);
 const jv=(c.idx+Math.round(2+v*0.1))%N;let tv=T.VP[jv]*c.skill;
 if(c.fin||race.demoSlow)tv*=c.fin?0.7:1;
 // traffic
 let tgtAvoid=0,block=false;
 for(const o of race.cars){if(o===c)continue;const dp=o.prog-c.prog;if(dp>0&&dp<9){const dl=o.lat-c.lat;if(Math.abs(dl)<2.6){if(o.v<c.v+0.5){tgtAvoid=dl>0?-3.2:3.2;if(dp<4)block=true;}}}}
 c.avoid=lerp(c.avoid,tgtAvoid,h*1.6);
 if(v<tv-0.5){c.thr=1;c.brk=0;}else if(v>tv+1.2){c.thr=0;c.brk=clamp((v-tv)/6,0.15,1);}else{c.thr=0.35;c.brk=0;}
 if(block&&!c.fin){c.thr=Math.min(c.thr,0.25);}
 if(Math.abs(c.lat)>T.hw+1&&v>30){c.thr=Math.min(c.thr,0.5);}
}
function resetCar(c,T){ const i=(c.idx+2)%T.N;c.x=T.X[i];c.z=T.Z[i];c.h=Math.atan2(T.TX[i],T.TZ[i]);c.v=0;c.steer=0;c.idx=i;c.lat=0;c.stuck=0; }

/* ---------------- INPUT ---------------- */
const K={up:0,down:0,left:0,right:0};
const keymap={ArrowUp:'up',KeyW:'up',ArrowDown:'down',KeyS:'down',ArrowLeft:'left',KeyA:'left',ArrowRight:'right',KeyD:'right'};
addEventListener('keydown',e=>{
 if(e.target&&/INPUT|SELECT|TEXTAREA/.test(e.target.tagName))return;
 const k=keymap[e.code];if(k){K[k]=1;if(race&&!race.demo)e.preventDefault();}
 if(!race||race.demo)return;
 if(e.code==='KeyC'){const m=['chase','far','cockpit','tv'];S.set.cam=m[(m.indexOf(S.set.cam)+1)%m.length];save();flash('','Camera: '+S.set.cam,1);}
 if(e.code==='KeyR'&&race.go&&!race.player.fin){resetCar(race.player,world.T);}
 if(e.code==='KeyP'||e.code==='Escape'){race.paused?ACT.resume():ACT.pause();}
 if(e.code==='KeyM'){S.set.sound=!S.set.sound;save();flash('','Sound '+(S.set.sound?'on':'off'),1);}
});
addEventListener('keyup',e=>{const k=keymap[e.code];if(k)K[k]=0;});
addEventListener('blur',()=>{for(const k in K)K[k]=0;});
const isTouch=matchMedia('(pointer:coarse)').matches;
if(isTouch)document.body.classList.add('touch');
document.querySelectorAll('#touch button').forEach(b=>{const k=b.dataset.k;
 const on=e=>{e.preventDefault();K[k]=1;b.classList.add('on');try{b.setPointerCapture(e.pointerId);}catch(_){} initAudio();};
 const off=e=>{K[k]=0;b.classList.remove('on');};
 b.addEventListener('pointerdown',on);b.addEventListener('pointerup',off);b.addEventListener('pointercancel',off);b.addEventListener('lostpointercapture',off);
 b.addEventListener('contextmenu',e=>e.preventDefault());});
function readPad(){ try{const ps=navigator.getGamepads?navigator.getGamepads():[];for(const p of ps){if(p&&p.connected)return p;}}catch(e){} return null; }
function playerInput(c,h){
 const pad=readPad();let st=(K.right?1:0)-(K.left?1:0),thr=K.up?1:0,brk=K.down?1:0,analog=false;
 if(pad){const ax=pad.axes[0]||0;if(Math.abs(ax)>0.08){st=Math.sign(ax)*Math.pow(Math.abs(ax),1.5);analog=true;}const rt=pad.buttons[7]?pad.buttons[7].value:0,lt=pad.buttons[6]?pad.buttons[6].value:0;if(rt>0.05)thr=rt;if(lt>0.05)brk=lt;if(pad.buttons[0]&&pad.buttons[0].pressed)thr=1;if(pad.buttons[1]&&pad.buttons[1].pressed)brk=1;}
 if(analog)c.steer=st;else{const rate=st===0?6:(Math.sign(st)!==Math.sign(c.steer)&&c.steer!==0?7:3.2);c.steer+=clamp(st-c.steer,-rate*h,rate*h);}
 c.thr=thr;c.brk=brk;
}

/* ---------------- AUDIO ---------------- */
let AC=null,eng=null;
function initAudio(){ if(AC||!S.set.sound)return; try{AC=new(window.AudioContext||window.webkitAudioContext)();
 const o1=AC.createOscillator();o1.type='sawtooth';const o2=AC.createOscillator();o2.type='square';const g2=AC.createGain();g2.gain.value=0.35;
 const f=AC.createBiquadFilter();f.type='lowpass';f.frequency.value=900;const g=AC.createGain();g.gain.value=0;
 o1.connect(f);o2.connect(g2);g2.connect(f);f.connect(g);g.connect(AC.destination);o1.start();o2.start();
 const nb=AC.createBuffer(1,AC.sampleRate,AC.sampleRate),d=nb.getChannelData(0);for(let i=0;i<d.length;i++)d[i]=Math.random()*2-1;
 const ns=AC.createBufferSource();ns.buffer=nb;ns.loop=true;const bp=AC.createBiquadFilter();bp.type='bandpass';bp.frequency.value=1800;bp.Q.value=2;const ng=AC.createGain();ng.gain.value=0;ns.connect(bp);bp.connect(ng);ng.connect(AC.destination);ns.start();
 eng={o1,o2,f,g,ng};}catch(e){AC=null;} }
function beep(f,d){ if(!AC||!S.set.sound)return; try{const o=AC.createOscillator(),g=AC.createGain();o.frequency.value=f;g.gain.value=0.08;o.connect(g);g.connect(AC.destination);o.start();g.gain.setTargetAtTime(0,AC.currentTime+d*0.6,0.02);o.stop(AC.currentTime+d);}catch(e){} }
function audioUpdate(rpm,thr,slip,on){ if(!eng)return;const t=AC.currentTime;const live=on&&S.set.sound;
 const fq=rpm/60*2;eng.o1.frequency.setTargetAtTime(fq,t,0.03);eng.o2.frequency.setTargetAtTime(fq*0.5,t,0.03);eng.f.frequency.setTargetAtTime(500+rpm*0.1+thr*900,t,0.05);
 eng.g.gain.setTargetAtTime(live?0.04+0.06*thr:0,t,0.05);eng.ng.gain.setTargetAtTime(live?slip*0.05:0,t,0.05); }

/* ---------------- RACE ---------------- */
let race=null,shake=0,camH=0,flashT=0,tvIdx=0,tvHold=0;
const camPos=new THREE.Vector3(),camLook=new THREE.Vector3();
function startRace(o){
 // o: {mode:'quick'|'tt'|'champ'|'demo', track, laps, field, diff, start}
 const def=TRACKS.find(t=>t.id===o.track)||TRACKS[0];
 if(race)endRace();
 buildWorld(def);
 const T=world.T;
 race={mode:o.mode,demo:o.mode==='demo',laps:o.laps||3,diff:o.diff||'medium',cars:[],order:[],t:0,go:false,count:0,lightsOut:5+rnd(0.3,1.4),acc:0,paused:false,passT:[],fast:null,fin:false,finAt:0,player:null,track:def,rec:[],recT:0,ghost:null};
 if(o.mode==='online'){
  const net=o.net;race.net=net;
  net.players.forEach((pl,k)=>{const me=pl.id===net.me;const e={key:pl.id,name:pl.name,num:pl.number,ti:0,player:me,liv:pl};const c=spawnCar(e,k,T,false);c.remote=!me;race.cars.push(c);if(me)race.player=c;});
  race.lightsOut=5;race.count=5-(net.startAt-Date.now())/1000;
 } else if(o.mode==='tt'){
  const e={key:'p',name:S.team.driver,num:S.team.number,ti:0,player:true};
  const c=spawnCar(e,0,T,false);race.cars.push(c);race.player=c;
  // ghost
  const b=S.best[def.id+'-v2'];if(b&&b.g){race.ghost={data:b.g,mesh:makeCar({c1:'#ffffff',c2:'#9ad0ff',c3:'#ffffff',pattern:'solid',number:0},true)};world.scene.add(race.ghost.mesh);race.ghost.mesh.visible=false;}
  race.go=true;race.count=99;
 } else {
  const list=roster(o.mode==='demo'?10:o.field);
  let ai=list.filter(e=>!e.player),pl=list.find(e=>e.player);
  // grid: AI by strength
  const str=e=>teamOf(e.ti).perf+(e.key.length>2?0:0)+Math.random()*0.006;
  ai.sort((a,b)=>str(b)-str(a));
  let order=ai.slice();
  if(o.mode!=='demo'){let at=o.start==='pole'?0:o.start==='back'?order.length:Math.floor(order.length/2);order.splice(at,0,pl);}
  order.forEach((e,k)=>{const c=spawnCar(e,k,T,o.mode==='demo'||!e.player);race.cars.push(c);if(e.player&&o.mode!=='demo')race.player=c;});
  if(o.mode==='demo'){race.go=true;race.count=99;race.laps=9999;race.focus=race.cars[0];}
 }
 race.focus=race.player||race.cars[0];
 const f=race.focus;camH=f.h;camPos.set(f.x-Math.sin(f.h)*9,3.5,f.z-Math.cos(f.h)*9);
 $('hud').hidden=race.demo;$('touch').hidden=race.demo||!isTouch;
 $('hLapL').textContent=race.mode==='tt'?'Laps':'Lap';
 $('hDeltaBox').hidden=race.mode!=='tt';
 $('tower').hidden=race.mode==='tt';
 $('lights').hidden=race.mode==='tt'||race.demo;
 $('lights').querySelectorAll('i').forEach(i=>i.classList.remove('on'));
 $('msg').innerHTML='';
 if(race.mode==='tt'&&!race.demo){const b=S.best[def.id+'-v2'];flash(def.name,b?'Best '+fmt(b.t)+'. Cross the line to start your lap.':'Cross the line to start a timed lap.',3);}
 drawMapBase();
}
function freeMesh(m){ (m.userData.mats||[]).forEach(x=>x.dispose()); }
function endRace(){ if(!race)return; race.cars.forEach(c=>{world.scene.remove(c.mesh);freeMesh(c.mesh);}); if(race.ghost){world.scene.remove(race.ghost.mesh);freeMesh(race.ghost.mesh);} race=null; }
function ttLap(lt){
 const id=race.track.id,key=id+'-v2',b=S.best[key];
 if(window.GPNet)try{GPNet.submitLap(id,lt);}catch(e){}
 if(!b||lt<b.t){S.best[key]={t:lt,g:race.rec.slice()};save();flash('New best lap',fmt(lt),2.5);race.ghost&&world.scene.remove(race.ghost.mesh);
  race.ghost={data:S.best[key].g,mesh:makeCar({c1:'#ffffff',c2:'#9ad0ff',c3:'#ffffff',pattern:'solid',number:0},true)};world.scene.add(race.ghost.mesh);}
 else flash('Lap '+fmt(lt),'+'+(lt-b.t).toFixed(3)+' to your best',2);
}
function playerFinished(){ const R=race;const p=R.cars.slice().sort(rankCmp).indexOf(R.player)+1;flash(p===1?'You win!':'Finished P'+p,R.track.name,4);R.player.ai=true;R.fin=true;R.finAt=R.t; }
function rankCmp(a,b){ if(a.fin&&b.fin)return a.finT-b.finT; if(a.fin)return -1; if(b.fin)return 1; return b.prog-a.prog; }
function flash(big,small,d){ $('msg').innerHTML=(big?esc(big):'')+(small?'<small>'+esc(small)+'</small>':''); flashT=d; }
function simulate(dt){
 const R=race,T=world.T;R.acc+=Math.min(dt,0.1);
 while(R.acc>=H){R.acc-=H;
  if(!R.go){R.count+=H;const n=Math.min(5,Math.floor(R.count));
   const ls=$('lights').children;for(let k=0;k<5;k++)ls[k].classList.toggle('on',k<n);
   world.lampM.forEach((m,k)=>m.emissive.setHex(k<n?0xff1020:0));
   if(n>(R.lit||0)){R.lit=n;beep(520,0.15);}
   if(R.count>=R.lightsOut){R.go=true;R.t=0;R.cars.forEach(c=>c.lapStart=0);ls[0].parentNode.querySelectorAll('i').forEach(i=>i.classList.remove('on'));world.lampM.forEach(m=>m.emissive.setHex(0));flash('Go!','',1);beep(880,0.3);setTimeout(()=>{if(race&&race===R)$('lights').hidden=true;},1200);}
  }
  for(const c of R.cars){
   if(c.remote)continue;
   if(c.ai)aiDrive(c,T,H);else if(R.paused){c.thr=0;c.brk=0;c.steer=0;}else playerInput(c,H);
   if(!R.go){c.rev=c.thr;continue;}
   stepCar(c,H,T);
   if(c.wallT>0)c.wallT-=H;
   if(c.ai){if(c.v<2&&R.t>3)c.stuck+=H;else c.stuck=0;if(c.stuck>3||c.wrong>2)resetCar(c,T);}
  }
  if(R.go&&R.cars.length>1)collide(R.net?R.cars.filter(c=>!c.remote):R.cars);
  if(R.go){R.t+=H;
   if(!R.demo&&R.mode!=='tt'){for(const c of R.cars){const b=Math.floor(c.prog/10)+20;if(b>=0&&R.passT[b]===undefined)R.passT[b]=R.t;}}
   if(R.mode==='tt'){if(R.recT%12===0){const p=R.player;R.rec.push(+p.x.toFixed(2),+p.z.toFixed(2),+p.h.toFixed(3),p.idx);}R.recT++;}
  }
 }
 if(R.net){R.netT=(R.netT||0)+dt;if(R.netT>=0.1){R.netT=0;const p=R.player;R.net.send({x:+p.x.toFixed(2),z:+p.z.toFixed(2),h:+p.h.toFixed(3),v:+p.v.toFixed(1),l:p.laps,i:p.idx,f:p.fin,ft:p.finT,a:+p.flap.toFixed(2),b:+p.brk.toFixed(2),s:+(p.delta||0).toFixed(2)});}}
 if(R.fin&&R.t-R.finAt>4&&!R.shown){R.shown=true;showResults();}
}
function render3D(dt){
 const R=race,T=world.T;
 if(R.net){const now=performance.now()-150;for(const c of R.cars){if(!c.remote||!c.buf.length)continue;const b=c.buf;while(b.length>2&&b[1].t<=now)b.shift();const a=b[0],n=b[1]||b[0];const k=n===a?1:clamp((now-a.t)/(n.t-a.t),0,1.5);
  c.x=lerp(a.x,n.x,k);c.z=lerp(a.z,n.z,k);c.h=a.h+wrapA(n.h-a.h)*k;c.v=n.v;c.delta=n.s;c.flap=n.a||0;c.brk=n.b||0;c.laps=n.l;c.idx=n.i;c.prog=n.l*T.N+n.i;if(n.f&&!c.fin){c.fin=true;c.finT=n.ft;}}}
 for(const c of R.cars){const m=c.mesh;m.position.set(c.x,T.Y[c.idx],c.z);m.rotation.y=c.h;m.rotation.z=0;
  m.rotation.order='YXZ';
  m.rotation.x=-Math.atan2(T.Y[(c.idx+2)%T.N]-T.Y[(c.idx+T.N-2)%T.N],4*T.ds);
  const u=m.userData;c.spin=(c.spin+c.v*dt/0.36)%(Math.PI*2);u.wheels.forEach(w=>w.rotation.x=c.spin);u.fronts.forEach(f=>f.rotation.y=-(c.delta||0));
  u.flap.rotation.x=-.55+.53*c.flap;
  u.head.rotation.y=clamp(-(c.delta||0)*1.9,-.32,.32);
  u.head.rotation.z=clamp((c.al||0)*.002,-.09,.09);
  u.steering.rotation.z=clamp(-(c.delta||0)*4,-1,1);
  u.lightM.emissiveIntensity=(c.brk>0.2||world.def.time!=='day')?(Math.floor(performance.now()/120)%2?2.2:0.6):0.3;
  if(u.body&&dt>0){const ax=(c.v-(c.pv==null?c.v:c.pv))/dt,dh=wrapA(c.h-(c.ph==null?c.h:c.ph))/dt;c.pv=c.v;c.ph=c.h;
   c.ax=lerp(c.ax||0,ax,Math.min(1,dt*6));c.al=lerp(c.al||0,c.v*dh,Math.min(1,dt*6));
   u.body.rotation.x=clamp(-c.ax*0.0011,-0.018,0.03);u.body.rotation.z=clamp(c.al*0.0007,-0.025,0.025);u.body.position.y=(c.kerb?Math.sin(c.spin*2)*.012:0)-Math.min(0.03,Math.max(0,c.v)*c.v*0.000004);}}
 world.fx.update(dt,R.cars,camera);
 // ghost
 if(R.ghost&&R.mode==='tt'){const g=R.ghost,p=R.player;const lt=R.t-p.lapStart;const fi=lt/0.1,i=Math.floor(fi)*4;const d=g.data;
  if(p.laps>=0&&i+7<d.length){const t=fi-Math.floor(fi);g.mesh.visible=true;g.mesh.position.set(lerp(d[i],d[i+4],t),T.Y[d[i+3]],lerp(d[i+1],d[i+5],t));g.mesh.rotation.y=d[i+2]+wrapA(d[i+6]-d[i+2])*t;
   // delta: find ghost sample nearest player progress
   let bi=0,bd=1e18;for(let k=Math.max(0,i-120);k<Math.min(d.length,i+120);k+=4){const dx=d[k]-p.x,dz=d[k+1]-p.z,q=dx*dx+dz*dz;if(q<bd){bd=q;bi=k;}}
   R.delta=lt-bi/4*0.1;} else {g.mesh.visible=false;R.delta=null;}}
 // camera
 const f=R.focus;const fx=Math.sin(f.h),fz=Math.cos(f.h);
 let mode=R.demo?'tv':S.set.cam;
 camH+=wrapA(f.h-camH)*Math.min(1,dt*(mode==='cockpit'?30:6));
 const hx=Math.sin(camH),hz=Math.cos(camH);
 let fov=60+Math.max(0,f.v)*0.13;
 if(mode==='tv'){tvHold-=dt;let bi=0,bd=1e18;world.tv.forEach((p,k)=>{const d=(p.x-f.x)**2+(p.z-f.z)**2;if(d<bd){bd=d;bi=k;}});
  if(bi!==tvIdx&&tvHold<=0){tvIdx=bi;tvHold=2.5;}const p=world.tv[tvIdx];const dist=Math.hypot(p.x-f.x,p.z-f.z);
  if(dist>260){mode='chase';} else {camPos.copy(p);camLook.set(f.x,1+T.Y[f.idx],f.z);fov=clamp(2400/Math.max(dist,20),8,55);}
  if(R.demo){// demo: switch focus car occasionally
   R.dt2=(R.dt2||0)+dt;if(R.dt2>14){R.dt2=0;R.focus=R.cars[(R.cars.indexOf(R.focus)+3)%R.cars.length];}}}
 if(mode==='chase'||mode==='far'){const back=mode==='far'?11:6.4,up=mode==='far'?4.2:1.95;
  const tx=f.x-hx*back,tz=f.z-hz*back;const k=1-Math.exp(-dt*14);camPos.x=lerp(camPos.x,tx,k);camPos.z=lerp(camPos.z,tz,k);camPos.y=lerp(camPos.y,up+T.Y[f.idx]+clamp(-(f.ax||0)*.007,-.1,.19),k);
  camLook.set(f.x+hx*5,0.95+T.Y[(f.idx+3)%T.N],f.z+hz*5);}
 if(mode==='cockpit'){camPos.set(f.x+fx*0.49,1.04+T.Y[f.idx],f.z+fz*0.49);camLook.set(f.x+fx*30,.7+T.Y[(f.idx+15)%T.N],f.z+fz*30);fov=70+Math.max(0,f.v)*0.08;}
 camera.position.copy(camPos);
 if(shake>0){camera.position.x+=rnd(-1,1)*shake*0.25;camera.position.y+=rnd(-1,1)*shake*0.2;shake=Math.max(0,shake-dt*2);}
 if(mode!=='tv'&&f.off&&f.v>10){camera.position.y+=rnd(-1,1)*0.03;}
 camera.lookAt(camLook);
 camera.fov=lerp(camera.fov,fov,Math.min(1,dt*(mode==='tv'?20:4)));camera.updateProjectionMatrix();
 world.sky.position.copy(camera.position);
 world.sun.position.set(f.x+world.sd.x*150,world.sd.y*150,f.z+world.sd.z*150);world.sun.target.position.set(f.x,0,f.z);
}
/* ---------------- HUD ---------------- */
let hudT=0;
function gearOf(v,vl){ const th=[0,.17,.3,.42,.54,.65,.76,.88,1.01];if(v<0.5)return['N',0.12];for(let g=1;g<=8;g++){if(v<th[g]*vl||g===8){const lo=th[g-1]*vl,hi=th[g]*vl;return[g,clamp((v-lo)/(hi-lo),0,1)];}}return[8,1]; }
function hud(dt){
 const R=race;if(R.demo){audioUpdate(0,0,0,false);return;}const p=R.player,T=world.T;
 if(flashT>0){flashT-=dt;if(flashT<=0)$('msg').innerHTML='';}
 if(p.wrong>1.2&&flashT<=0){$('msg').innerHTML='Wrong way';R.ww=1;}else if(R.ww&&p.wrong<=1.2&&flashT<=0){$('msg').innerHTML='';R.ww=0;}
 const v=Math.max(0,p.v);const[g,fr]=gearOf(v,p.p.vLim);const rpm=g==='N'?4000+(p.thr||0)*7000:6500+fr*5500;
 audioUpdate(R.go?rpm:4000+(p.thr||0)*8000,p.thr,R.go?p.slip+(p.off&&v>8?0.4:0):0,!R.paused&&!R.shown);
 hudT-=dt;if(hudT>0)return;hudT=0.08;
 const kmh=S.set.units==='mph'?v*2.237:v*3.6;
  $('telemetry').textContent=(p.flap>.9?'AERO OPEN · ':p.tow>.1?'TOW · ':'')+Math.round(p.temp)+'°C · TYRES '+Math.round(100-p.wear*100)+'%';
 $('hSpd').textContent=Math.round(kmh);$('hUnit').textContent=S.set.units==='mph'?'mph':'km/h';$('hGear').textContent=g;$('hRev').style.width=((g==='N'?0.1:fr)*100)+'%';
 const lt=R.go?R.t-p.lapStart:0;
 $('hCur').textContent=fmt(R.mode==='tt'&&p.laps<0?0:lt);$('hLast').textContent=fmt(p.last);
 if(R.mode==='tt'){const b=S.best[R.track.id+'-v2'];$('hBest').textContent=fmt(b?b.t:null);$('hLap').textContent=Math.max(0,p.laps);$('hPos').textContent='TT';
  const d=R.delta;$('hDelta').textContent=d==null?'--':(d>=0?'+':'')+d.toFixed(2);$('hDelta').style.color=d==null?'':d>0?'#ff6b6b':'#4ce38a';}
 else{const sorted=R.cars.slice().sort(rankCmp);R.cars.forEach(c=>c.pos=sorted.indexOf(c)+1);
  $('hPos').textContent='P'+p.pos+'/'+R.cars.length;$('hLap').textContent=Math.min(R.laps,Math.max(1,p.laps+1))+'/'+R.laps;$('hBest').textContent=fmt(p.best);
  const lead=sorted[0];
  $('tower').innerHTML=sorted.map((c,k)=>{let gap;if(k===0)gap=c.fin?'Finish':'Lap '+Math.min(R.laps,Math.max(1,c.laps+1));else if(c.fin&&lead.fin)gap='+'+(c.finT-lead.finT).toFixed(1);else{const ld=lead.laps-c.laps-(lead.idx<c.idx?1:0);if(ld>=1)gap='+'+ld+' lap'+(ld>1?'s':'');else{const b=Math.floor(c.prog/10)+20;gap=R.passT[b]!=null?'+'+Math.max(0,R.t-R.passT[b]).toFixed(1):'';}}
   return '<div class="'+(c===p?'me':'')+'"><span>'+(k+1)+'</span><i style="background:'+esc(c.tm.c1)+'"></i><span>'+esc(code(c.e.name))+'</span><span>'+esc(gap)+'</span></div>';}).join('');}
 drawMap();
}
let mapBase=null;
function drawMapBase(){ const T=world.T,mm=world.mm;const c=document.createElement('canvas');c.width=c.height=340;const g=c.getContext('2d');
 g.lineJoin='round';g.beginPath();for(let i=0;i<=T.N;i+=4){const j=i%T.N;const x=T.X[j]*mm.s+mm.ox,y=T.Z[j]*mm.s+mm.oz;i?g.lineTo(x,y):g.moveTo(x,y);}g.closePath();
 g.strokeStyle='rgba(0,0,0,.6)';g.lineWidth=12;g.stroke();g.strokeStyle='#e8edf3';g.lineWidth=6;g.stroke();
 const x=T.X[0]*mm.s+mm.ox,y=T.Z[0]*mm.s+mm.oz;g.fillStyle='#ff2d3d';g.fillRect(x-5,y-5,10,10);mapBase=c; }
function drawMap(){ const cv=$('map'),g=cv.getContext('2d'),mm=world.mm;g.clearRect(0,0,340,340);if(mapBase)g.drawImage(mapBase,0,0);
 for(const c of race.cars){const me=c===race.player;g.beginPath();g.arc(c.x*mm.s+mm.ox,c.z*mm.s+mm.oz,me?9:6,0,7);g.fillStyle=c.tm.c1;g.fill();g.lineWidth=me?4:2;g.strokeStyle=me?'#ffd23f':'#000';g.stroke();}
 if(race.ghost&&race.ghost.mesh.visible){const m=race.ghost.mesh.position;g.beginPath();g.arc(m.x*mm.s+mm.ox,m.z*mm.s+mm.oz,6,0,7);g.fillStyle='rgba(255,255,255,.6)';g.fill();} }

/* ---------------- GARAGE SCENE ---------------- */
let garage=null;
function buildGarage(){
 const scene=new THREE.Scene();scene.background=new THREE.Color(0x0b0e15);scene.fog=new THREE.Fog(0x0b0e15,14,40);
 scene.add(new THREE.HemisphereLight(0xbfd4ff,0x202020,0.7));
 const key=new THREE.DirectionalLight(0xffffff,1.6);key.position.set(5,9,6);key.castShadow=true;key.shadow.mapSize.set(1024,1024);scene.add(key);
 const rim=new THREE.DirectionalLight(0x88aaff,0.8);rim.position.set(-6,4,-6);scene.add(rim);
 const floor=new THREE.Mesh(new THREE.CircleGeometry(6,48),new THREE.MeshStandardMaterial({color:0x1a1f2a,roughness:.35,metalness:.4}));floor.rotation.x=-Math.PI/2;floor.receiveShadow=true;scene.add(floor);
 const ring=new THREE.Mesh(new THREE.RingGeometry(5.9,6.05,64),new THREE.MeshBasicMaterial({color:0xff2d3d}));ring.rotation.x=-Math.PI/2;ring.position.y=0.01;scene.add(ring);
 const tm=TIMES.day;const es=new THREE.Scene();es.add(new THREE.Mesh(new THREE.SphereGeometry(100,32,16),skyMat({top:'#1a2030',hor:'#8090a8',bot:'#101318',sun:'#ffffff'})));
 
 garage={scene,car:null,a:0.6};
 refreshGarageCar();
}
function refreshGarageCar(){
 if(!garage)return;
 if(garage.car){garage.scene.remove(garage.car);freeMesh(garage.car);}
 garage.car=makeCar(GPCareer.look(preview||S.career,S.team));garage.scene.add(garage.car);
}
const W0=()=>innerWidth;
function renderGarage(dt){ garage.a+=dt*0.25;const r=W0()>760?8.6:Math.max(9,8*innerHeight/innerWidth);const W=innerWidth,Hh=innerHeight,wide=W>760;camera.position.set(Math.sin(garage.a)*r,2.3,Math.cos(garage.a)*r);camera.fov=wide?38:46;camera.lookAt(0,0.45,0);
 if(wide)camera.setViewOffset(W,Hh,W*0.2,0,W,Hh);else camera.setViewOffset(W,Hh,0,Hh*0.28,W,Hh);camera.updateProjectionMatrix();
 garage.car.userData.wheels.forEach(w=>w.rotation.x=0); renderer.render(garage.scene,camera); camera.clearViewOffset(); }

/* ---------------- UI SCREENS ---------------- */
const ui=$('ui');let screen='menu';
function show(html,name){ if(name!==screen)ui.scrollTop=0;ui.innerHTML=html;ui.hidden=false;screen=name; }
function hideUI(){ ui.hidden=true;ui.innerHTML='';screen='none'; }
const outlines={};
function outline(def){ if(outlines[def.id])return outlines[def.id]; const T=trackGeom(def);const b=T.bounds,w=b.mxx-b.mnx,h=b.mxz-b.mnz,s=Math.max(w,h);let d='';for(let i=0;i<T.N;i+=6){d+=(i?'L':'M')+((T.X[i]-b.mnx)/s*90+55+(s-w)/s*45).toFixed(1)+' '+((T.Z[i]-b.mnz)/s*90+5+(s-h)/s*45).toFixed(1);}
 return outlines[def.id]={d:d+'Z',len:T.L,corners:countCorners(T)}; }
function countCorners(T){let n=0,inC=false;for(let i=0;i<T.N;i++){const c=Math.abs(T.KS[i])>1/180;if(c&&!inC)n++;inC=c;}return n;}
function trackCards(sel,act){ return '<div class="grid">'+TRACKS.map(t=>{const o=outline(t);const b=S.best[t.id+'-v2'];return '<button class="trk" data-act="'+act+'" data-arg="'+t.id+'" aria-pressed="'+(t.id===sel)+'"><svg viewBox="0 0 200 100" aria-hidden="true"><path d="'+o.d+'" fill="none" stroke="#e8edf3" stroke-width="3.5" stroke-linejoin="round"/></svg><b>'+esc(t.name)+'</b><small>'+esc(t.country)+' · '+(o.len/1000).toFixed(2)+' km · '+(t.time==='day'?'day':t.time)+'</small>'+(act==='ttTrack'&&b?'<small>Best '+fmt(b.t)+'</small>':'')+'</button>';}).join('')+'</div>'; }
const sel=(id,label,val,opts)=>'<label class="f">'+label+'<select id="'+id+'">'+opts.map(o=>'<option value="'+o[0]+'"'+(String(o[0])===String(val)?' selected':'')+'>'+o[1]+'</option>').join('')+'</select></label>';
function menu(){
 preview=null;
 if(!race||!race.demo){startRace({mode:'demo',track:TRACKS[Math.floor(Math.random()*TRACKS.length)].id});}
 show('<div class="menu"><div class="brand"><h1>Gridline <b>GP</b></h1><p>'+GPCareer.cars[S.career.cars].name+' · '+S.career.credits+' CR · '+S.career.prints+' blueprints</p></div><nav class="mbtns">'+
 '<button data-act="setup" data-arg="quick"><span>Quick race</span><small>Pick a circuit and race the field</small></button>'+
 '<button data-act="setup" data-arg="tt"><span>Time trial</span><small>Hot laps against your own ghost</small></button>'+
 '<button data-act="setup" data-arg="champ"><span>Championship</span><small>'+(S.champ?'Round '+(S.champ.round+1)+' of '+S.champ.rounds.length+' in progress':'A season across the world')+'</small></button>'+
 (window.GPNet?'<button data-act="online"><span>Online</span><small>'+esc(GPNet.status())+'</small></button>':'')+
  '<button data-act="shop" data-arg="cars"><span>Workshop</span><small>Cars, racewear, paint and upgrades</small></button>'+
 '<button data-act="garage"><span>Garage</span><small>'+esc(S.team.name)+' · car #'+esc(S.team.number)+'</small></button>'+
 '<button data-act="settings"><span>Settings</span><small>Graphics, camera, sound, units</small></button></nav>'+
 '<p class="hint">'+(isTouch?'Touch: arrows on the left steer, arrows on the right accelerate and brake. Tap II to pause.':'Keyboard: arrows or WASD to drive, C camera, R reset to track, P pause, M sound. A gamepad works too.')+'</p></div>','menu');
}
function setup(mode){
 const s=S.set;let h='<div class="panel"><div class="top"><div><h2>'+(mode==='quick'?'Quick race':mode==='tt'?'Time trial':'Championship')+'</h2><p class="sub">'+(mode==='quick'?'Choose a circuit, set the race, and line up on the grid.':mode==='tt'?'Your fastest lap on each circuit is saved, with a ghost car to chase.':'Score points across a season. Standings are saved between visits.')+'</p></div><button class="back" data-act="menu">Back</button></div>';
 if(mode==='champ'){
  const c=S.champ;
  if(c){h+='<h3>Season in progress</h3><p class="sub">Round '+(c.round+1)+' of '+c.rounds.length+': '+esc(trackById(c.rounds[c.round]).name)+', '+esc(trackById(c.rounds[c.round]).country)+'</p>'+standingsHTML(c,true)+'<div class="row"><button class="go" data-act="champNext">Race round '+(c.round+1)+'</button><button class="sec" data-act="champNew">Abandon and start over</button></div>';}
  else{h+='<div class="opts">'+sel('oRounds','Season length',s.rounds,[[3,'3 rounds'],[5,'5 rounds'],[10,'Full season, 10 rounds']])+sel('oLaps','Laps per race',s.laps,[[1,'1 lap'],[2,'2 laps'],[3,'3 laps'],[5,'5 laps'],[10,'10 laps']])+sel('oField','Field size',s.field,[[6,'6 cars'],[10,'10 cars'],[14,'14 cars'],[20,'20 cars']])+sel('oDiff','AI difficulty',s.diff,[['easy','Easy'],['medium','Medium'],['hard','Hard'],['pro','Pro']])+'</div>'+
   '<div class="row"><button class="go" data-act="champStart">Start season</button></div>';}
 } else {
  h+=trackCards(mode==='tt'?s.ttTrack:s.track,mode==='tt'?'ttTrack':'qTrack');
  if(mode==='quick')h+='<div class="opts">'+sel('oLaps','Laps',s.laps,[[1,'1 lap'],[2,'2 laps'],[3,'3 laps'],[5,'5 laps'],[10,'10 laps'],[20,'20 laps']])+sel('oField','Field size',s.field,[[2,'2 cars'],[6,'6 cars'],[10,'10 cars'],[14,'14 cars'],[20,'20 cars']])+sel('oDiff','AI difficulty',s.diff,[['easy','Easy'],['medium','Medium'],['hard','Hard'],['pro','Pro']])+sel('oStart','Grid slot',s.start,[['pole','Pole position'],['mid','Middle of the grid'],['back','Back of the grid']])+'</div>';
  h+='<div class="row"><button class="go" data-act="'+(mode==='tt'?'ttGo':'quickGo')+'">'+(mode==='tt'?'Start time trial':'Start race')+'</button></div>';
 }
 show(h+'</div>','setup:'+mode);
}
const trackById=id=>TRACKS.find(t=>t.id===id)||TRACKS[0];
function readOpts(){ const g=id=>{const e=$(id);return e?e.value:null;};const s=S.set;
 if(g('oLaps'))s.laps=+g('oLaps');if(g('oField'))s.field=+g('oField');if(g('oDiff'))s.diff=g('oDiff');if(g('oStart'))s.start=g('oStart');if(g('oRounds'))s.rounds=+g('oRounds');save(); }
let shopTab='cars',preview=null;
function workshop(tab=shopTab,key){
 if(race)endRace();
 shopTab=tab;
 const c=S.career,C=GPCareer;
 preview={...c};
 if(key && tab!=='parts')preview[tab]=key;
 if(!garage)buildGarage();else refreshGarageCar();
 const lv=C.levels(c);
 const labels={cars:'Cars',suits:'Racewear',paints:'Paint',parts:'Upgrades'};
 let html='<div class="garage workshop"><section class="stage"><p>GRIDLINE  /  DEVELOPMENT</p><h2>'+C.cars[preview.cars].name+'</h2><p>'+C.cars[preview.cars].detail+'</p></section><section class="panel">'+
 '<div class="shophead"><button class="sec" data-act="menu">‹ Menu</button><strong>'+c.credits+' CR · '+c.prints+' BP</strong></div>'+
 '<h2>Workshop</h2><nav>'+Object.entries(labels).map(([k,v])=>'<button aria-pressed="'+(k===tab)+'" data-act="shop" data-arg="'+k+'">'+v+'</button>').join('')+'</nav>';
 function row(name,detail,k,label,disabled,colour){
   return '<div class="stock"><div>'+(colour?'<i style="background:'+colour+'"></i>':'')+'<b>'+name+'</b><small>'+detail+'</small></div><button data-act="shopBuy" data-arg="'+k+'" '+(disabled?'disabled':'')+'>'+label+'</button></div>';
 }
 if(tab==='parts'){
   html+='<p>Installed on '+C.cars[c.cars].name+' · Quick race and Championship only</p>';
   for(const [k,name] of Object.entries(C.parts)){
     const n=lv[k]+1;
     html+=row(name+' · '+lv[k]+'/3',['+2.5% power and +3.6 km/h limit','+2.5% downforce','+3% braking'][Object.keys(C.parts).indexOf(k)]+' per level',k,n>3?'Max':500*n+' CR + '+n+' BP',n>3||c.credits<500*n||c.prints<n);
   }
   html+=row('Blueprint','One upgrade component','print','Buy · 300 CR',c.credits<300);
 }else{
   for(const [k,item] of Object.entries(C.catalog[tab])){
     const owned=c.owned.includes(k),active=c[tab]===k;
     html+='<div class="stock"><button class="sample" aria-pressed="'+(preview[tab]===k)+'" data-act="preview" data-arg="'+k+'">'+
     (item.color||item.colors?'<i style="background:'+(item.color||'linear-gradient(120deg,'+item.colors.join(',')+')')+'"></i>':'')+
     '<b>'+item.name+'</b><small>'+(item.detail|| (tab==='suits'?'Suit, gloves and helmet':'Livery palette'))+'</small></button>'+
     '<button data-act="shopBuy" data-arg="'+k+'" '+(active||(!owned&&c.credits<item.price)?'disabled':'')+'>'+(active?'Equipped':owned?'Equip':'Buy · '+item.price+' CR')+'</button></div>';
   }
 }
 show(html+'<p>Tap a design to preview. Purchases equip immediately. Finish quick races or championship rounds for credits and blueprints. Saved in this browser.</p></section></div>','shop');
}

function garageUI(){
 preview=null;
 if(race){endRace();}
 if(!garage)buildGarage();else refreshGarageCar();
 const t=S.team;
 const pats=[['stripe','Center stripe'],['split','Split'],['chevron','Chevron'],['solid','Solid']];
 const sr=(id,label,v,lo,hi)=>'<div class="setrow"><span>'+label+'</span><input type="range" id="'+id+'" min="0" max="100" value="'+Math.round(v*100)+'"><em id="'+id+'v">'+(v<0.34?lo:v>0.66?hi:'Balanced')+'</em></div>';
 show('<div class="garage"><div class="stage"><h2 id="gName">'+esc(t.name)+'</h2><p id="gDrv">'+esc(t.driver)+' · #'+esc(t.number)+'</p></div><div class="panel"><div class="top"><h2>Garage</h2><button class="back" data-act="menu">Done</button></div>'+
 '<div class="opts" style="grid-template-columns:repeat(auto-fill,minmax(160px,1fr))"><label class="f">Team name<input type="text" id="tName" maxlength="24" value="'+esc(t.name)+'"></label><label class="f">Driver name<input type="text" id="tDrv" maxlength="24" value="'+esc(t.driver)+'"></label><label class="f">Car number<input type="number" id="tNum" min="1" max="99" value="'+esc(t.number)+'"></label></div>'+
 '<h3>Livery</h3><p class="note">Editing colours switches to team paint.</p><div class="opts" style="grid-template-columns:repeat(3,minmax(0,1fr))"><label class="f">Body<input type="color" id="tC1" value="'+esc(t.c1)+'"></label><label class="f">Wings and trim<input type="color" id="tC2" value="'+esc(t.c2)+'"></label><label class="f">Accents and wheels<input type="color" id="tC3" value="'+esc(t.c3)+'"></label></div>'+
 '<div class="pats" style="margin-top:10px">'+pats.map(p=>'<button data-act="pat" data-arg="'+p[0]+'" aria-pressed="'+(t.pattern===p[0])+'">'+p[1]+'</button>').join('')+'</div>'+
 '<h3>Car setup</h3><div style="display:grid;gap:8px">'+sr('sDf','Downforce',t.df,'Low drag','High grip')+sr('sGear','Gearing',t.gear,'Short','Long')+sr('sSteer','Steering',t.steer,'Calm','Sharp')+'</div>'+
 '<p class="note">More downforce gives grip in corners but costs top speed. Short gears pull harder out of slow corners; long gears reach a higher top speed.</p></div></div>','garage');
 const upd=()=>{t.name=$('tName').value.trim()||'Your Team';t.driver=$('tDrv').value.trim()||'You';t.number=clamp(parseInt($('tNum').value)||7,1,99);$('gName').textContent=t.name;$('gDrv').textContent=t.driver+' · #'+t.number;save();};
 ['tName','tDrv'].forEach(id=>$(id).addEventListener('input',upd));$('tNum').addEventListener('change',()=>{upd();refreshGarageCar();});
 ['tC1','tC2','tC3'].forEach((id,k)=>$(id).addEventListener('input',()=>{S.career.paints='team';t['c'+(k+1)]=$(id).value;save();refreshGarageCar();}));
 [['sDf','df','Low drag','High grip'],['sGear','gear','Short','Long'],['sSteer','steer','Calm','Sharp']].forEach(([id,key,lo,hi])=>$(id).addEventListener('input',()=>{const v=$(id).value/100;t[key]=v;$(id+'v').textContent=v<0.34?lo:v>0.66?hi:'Balanced';save();}));
}
function settingsUI(){ const s=S.set;
 show('<div class="panel" style="max-width:640px"><div class="top"><h2>Settings</h2><button class="back" data-act="menu">Done</button></div><div class="opts">'+
 sel('sQ','Graphics',s.quality,[['high','High: shadows, sharp'],['low','Low: faster on phones']])+sel('sCam','Camera',s.cam,[['chase','Chase'],['far','Far chase'],['cockpit','Cockpit'],['tv','TV cameras']])+sel('sU','Speed units',s.units,[['kmh','km/h'],['mph','mph']])+sel('sSnd','Sound',s.sound?'on':'off',[['on','On'],['off','Off']])+
 '</div><h3>Saved data</h3><p class="sub">Best laps, ghosts, your team and championship progress are kept in this browser only.</p><button class="sec" data-act="wipeBest">Clear best laps</button></div>','settings');
 $('sQ').addEventListener('change',e=>{s.quality=e.target.value;save();applyQuality();});$('sCam').addEventListener('change',e=>{s.cam=e.target.value;save();});
 $('sU').addEventListener('change',e=>{s.units=e.target.value;save();});$('sSnd').addEventListener('change',e=>{s.sound=e.target.value==='on';save();if(s.sound)initAudio();});
}
function pauseUI(){ show('<div class="panel" style="max-width:420px;margin-top:12vh"><h2>Paused</h2><p class="sub">'+esc(race.track.name)+', '+esc(race.track.country)+'</p><div style="display:grid;gap:8px">'+
 '<button class="go" data-act="resume">Resume</button>'+(race.net?'':'<button class="sec" data-act="restart">Restart</button>')+'<button class="sec" data-act="camCycle">Camera: '+esc(S.set.cam)+'</button><button class="sec" data-act="quit">Quit to menu</button></div></div>','pause'); }
function resultRows(){ const R=race,sorted=R.cars.slice().sort(rankCmp),lead=sorted[0];
 return sorted.map((c,k)=>{let t;if(k===0)t=c.fin?fmt(c.finT):'';else if(c.fin&&lead.fin)t='+'+(c.finT-lead.finT).toFixed(3);else{const ld=lead.laps-c.laps-(lead.idx<c.idx?1:0);const b=Math.floor(c.prog/10)+20;t=ld>=1?'+'+ld+' lap'+(ld>1?'s':''):'+'+(R.passT[b]!=null?R.t-R.passT[b]:0).toFixed(3);}
  return {c,k,t};}); }
function showResults(){
 const R=race;const rows=resultRows();let pts=null;
 if(R.mode==='champ'){const ch=S.champ;pts={};rows.forEach(r=>{let p=PTS[r.k]||0;if(R.fast&&R.fast.c===r.c&&r.k<10)p+=1;pts[r.c.e.key]=p;ch.pts[r.c.e.key]=(ch.pts[r.c.e.key]||0)+p;ch.cpts[r.c.e.ti]=(ch.cpts[r.c.e.ti]||0)+p;});
  ch.results.push({track:R.track.id,order:rows.map(r=>r.c.e.key)});ch.round++;save();}
 const me=rows.find(r=>r.c===R.player);
  const reward=GPCareer.reward(S.career,R,me.k);if(reward)save();
 let h='<div class="panel" style="max-width:760px"><h2>'+(me.k===0?'Victory at ':'P'+(me.k+1)+' at ')+esc(R.track.name)+'</h2>'+(reward?'<h3>'+reward+'</h3>':'')+'<p class="sub">'+esc(R.track.country)+' · '+R.laps+' laps'+(R.fast?' · Fastest lap '+esc(R.fast.c.e.name)+' '+fmt(R.fast.t):'')+'</p><div class="scroll"><table><thead><tr><th>Pos</th><th>Driver</th><th>Team</th><th class="n">Time</th><th class="n">Best lap</th>'+(pts?'<th class="n">Pts</th>':'')+'</tr></thead><tbody>'+
 rows.map(r=>'<tr class="'+(r.c===R.player?'me':'')+'"><td>'+(r.k+1)+'</td><td><span class="sw" style="background:'+esc(r.c.tm.c1)+'"></span>'+esc(r.c.e.name)+'</td><td>'+esc(r.c.tm.name)+'</td><td class="n">'+esc(r.t)+'</td><td class="n">'+fmt(r.c.best)+'</td>'+(pts?'<td class="n">'+pts[r.c.e.key]+'</td>':'')+'</tr>').join('')+'</tbody></table></div>';
 if(R.mode==='champ'){const ch=S.champ;if(ch.round>=ch.rounds.length){h+='<h3>Season complete</h3>'+standingsHTML(ch,false)+'<div class="row"><button class="go" data-act="champEnd">Finish season</button></div>';}
  else h+='<h3>Standings after round '+ch.round+'</h3>'+standingsHTML(ch,false)+'<div class="row"><button class="go" data-act="champNext">Next: '+esc(trackById(ch.rounds[ch.round]).name)+'</button><button class="sec" data-act="quit">Menu</button></div>';}
 else if(R.mode==='online')h+='<div class="row"><button class="go" data-act="onlineLobby">Back to the lobby</button></div>';
 else h+='<div class="row"><button class="go" data-act="restart">Race again</button><button class="sec" data-act="quit">Menu</button></div>';
 show(h+'</div>','results');$('hud').hidden=true;$('touch').hidden=true;
}
function standingsHTML(ch,short){ const list=roster(ch.field);const d=list.map(e=>({e,p:ch.pts[e.key]||0})).sort((a,b)=>b.p-a.p);
 const teams={};list.forEach(e=>{teams[e.ti]=1;});const tl=Object.keys(teams).map(ti=>({t:teamOf(+ti),p:ch.cpts[ti]||0})).sort((a,b)=>b.p-a.p);
 const dr=(short?d.slice(0,6):d);
 return '<div class="cols"><div class="scroll"><table><thead><tr><th>Pos</th><th>Driver</th><th class="n">Pts</th></tr></thead><tbody>'+dr.map((r,k)=>'<tr class="'+(r.e.player?'me':'')+'"><td>'+(k+1)+'</td><td><span class="sw" style="background:'+esc(teamOf(r.e.ti).c1)+'"></span>'+esc(r.e.name)+'</td><td class="n">'+r.p+'</td></tr>').join('')+'</tbody></table></div>'+
 '<div class="scroll"><table><thead><tr><th>Pos</th><th>Team</th><th class="n">Pts</th></tr></thead><tbody>'+(short?tl.slice(0,6):tl).map((r,k)=>'<tr class="'+(r.t.id==='you'?'me':'')+'"><td>'+(k+1)+'</td><td><span class="sw" style="background:'+esc(r.t.c1)+'"></span>'+esc(r.t.name)+'</td><td class="n">'+r.p+'</td></tr>').join('')+'</tbody></table></div></div>'; }

const ACT={
 shop(tab){workshop(tab);},preview(key){workshop(shopTab,key);},
 shopBuy(key){if(GPCareer.equip(S.career,shopTab,key)){save();workshop(shopTab);}},
 menu(){ if(race&&!race.demo)endRace(); menu(); },
 setup(m){ setup(m); },
 qTrack(id){ S.set.track=id;save();document.querySelectorAll('.trk').forEach(b=>b.setAttribute('aria-pressed',b.dataset.arg===id)); if(race&&race.demo&&race.track.id!==id)startRace({mode:'demo',track:id}); },
 ttTrack(id){ S.set.ttTrack=id;save();document.querySelectorAll('.trk').forEach(b=>b.setAttribute('aria-pressed',b.dataset.arg===id)); if(race&&race.demo&&race.track.id!==id)startRace({mode:'demo',track:id}); },
 quickGo(){ readOpts();const s=S.set;hideUI();startRace({mode:'quick',track:s.track,laps:s.laps,field:s.field,diff:s.diff,start:s.start});race.cfg={mode:'quick',track:s.track,laps:s.laps,field:s.field,diff:s.diff,start:s.start}; },
 ttGo(){ hideUI();startRace({mode:'tt',track:S.set.ttTrack});race.cfg={mode:'tt',track:S.set.ttTrack}; },
 champStart(){ readOpts();const s=S.set;const ids=TRACKS.map(t=>t.id);let rounds=s.rounds>=10?ids:ids.slice().sort(()=>Math.random()-0.5).slice(0,s.rounds);
  S.champ={rounds,round:0,laps:s.laps,field:s.field,diff:s.diff,pts:{},cpts:{},results:[]};save();ACT.champNext(); },
 champNext(){ const c=S.champ;if(!c)return menu();hideUI();const o={mode:'champ',track:c.rounds[c.round],laps:c.laps,field:c.field,diff:c.diff,start:'mid'};startRace(o);race.cfg=o; },
 champNew(){ S.champ=null;save();setup('champ'); },
 champEnd(){ const c=S.champ;const list=roster(c.field);const d=list.map(e=>({e,p:c.pts[e.key]||0})).sort((a,b)=>b.p-a.p);const me=d.findIndex(r=>r.e.player)+1;S.champ=null;save();endRace();
  menu();setTimeout(()=>flashMenu(me===1?'You are the world champion':'You finished the season P'+me),50); },
 garage(){ garageUI(); },
 pat(p){ S.team.pattern=p;save();refreshGarageCar();document.querySelectorAll('.pats button').forEach(b=>b.setAttribute('aria-pressed',b.dataset.arg===p)); },
 settings(){ settingsUI(); },
 wipeBest(){ S.best={};save();settingsUI(); },
 pause(){ if(!race||race.demo||race.shown)return;race.paused=true;for(const k in K)K[k]=0;pauseUI(); },
 resume(){ if(!race)return;race.paused=false;hideUI(); },
 restart(){ if(!race)return;const o=race.cfg;if((race.mode==='champ'&&race.shown)||race.net){return;}hideUI();startRace(o);race.cfg=o; },
 camCycle(){ const m=['chase','far','cockpit','tv'];S.set.cam=m[(m.indexOf(S.set.cam)+1)%m.length];save();pauseUI(); },
 quit(){ if(race&&race.net&&window.GPNet)GPNet.leaveRace(); endRace();$('hud').hidden=true;$('touch').hidden=true;menu(); },
};
function flashMenu(t){ const n=document.querySelector('.brand p');if(n)n.textContent=t; }
ui.addEventListener('click',e=>{const b=e.target.closest('[data-act]');if(!b)return;initAudio();if(AC&&AC.state==='suspended')AC.resume();const f=ACT[b.dataset.act];if(f)f(b.dataset.arg,b);});
$('pbtn').addEventListener('click',()=>{initAudio();ACT.pause();});
document.addEventListener('visibilitychange',()=>{if(document.hidden&&race&&!race.demo&&!race.shown&&!race.paused)ACT.pause();});

/* ---------------- LOOP ---------------- */
let lastT=performance.now();
function frame(now){
 requestAnimationFrame(frame);
 const dt=Math.min(0.05,(now-lastT)/1000);lastT=now;
 if((screen==='garage'||screen==='shop')&&garage){renderGarage(dt);audioUpdate(0,0,0,false);return;}
 if(race&&world){ if((!race.paused||race.net)&&!race.shown)simulate(dt); render3D(dt); hud(dt); renderer.render(world.scene,camera); }
 if(race&&race.paused)audioUpdate(0,0,0,false);
}
function boot(d){
 if(d&&d.S&&!lsOK){const b=S.best;loadS(d.S);S.best=b;}
 makeTextures();resize();
 $('loading').remove();
 menu();
 requestAnimationFrame(frame);
}
if(hot){hot.snapshot(()=>({S:{team:S.team,set:S.set,best:{},champ:S.champ}}));}
hot&&hot.ready?hot.ready(boot):boot(hot&&hot.data||{});
function netIn(id,st){ if(!race||!race.net)return;const c=race.cars.find(c=>c.e.key===id);if(!c||!c.remote)return;st.t=performance.now();c.buf.push(st);if(c.buf.length>30)c.buf.shift(); }
function netLeave(id){ if(!race||!race.net)return;const c=race.cars.find(c=>c.e.key===id);if(c&&c.remote&&!c.fin){c.e.name+=' (left)';} }
window.__gp={get race(){return race;},get world(){return world;},get screen(){return screen;},show,hideUI,menu,startRace,endRace,esc,fmt,trackCards,TRACKS,netIn,netLeave,ACT,K,S,sim(sec){for(let i=0;i<sec*20;i++)simulate(0.05);},renderer};
}
