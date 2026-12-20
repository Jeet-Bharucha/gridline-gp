// One private room per relay. No account data, file access or external dependencies.
const dgram=require('node:dgram');
const pin=process.env.GRIDLINE_ROOM;
if(!/^[1-9][0-9]{7}$/.test(pin||'')) throw Error('Set GRIDLINE_ROOM to an eight-digit invite starting with 1-9');
const socket=dgram.createSocket('udp4'), slots=[null,null];
socket.on('message',(m,from)=>{
  if(m.length!==56||m.readUInt32LE(0)!==0x47503531||m.readUInt32LE(52)!==Number(pin))return;
  const role=m.readUInt32LE(48), now=Date.now();
  if(role>1)return;
  const mine=slots[role],other=slots[1-role];
  const same=p=>p&&p.address===from.address&&p.port===from.port;
  if(same(other)||mine&&now-mine.at<12000&&(!same(mine)||now-mine.at<16))return;
  slots[role]={address:from.address,port:from.port,at:now};
  if(other&&now-other.at<12000)socket.send(m,other.port,other.address);
});
socket.on('error',err=>{console.error(err.message);process.exit(1)});
socket.bind(41787,process.env.GRIDLINE_BIND||'127.0.0.1',()=>console.log('Gridline relay ready on UDP 41787'));
