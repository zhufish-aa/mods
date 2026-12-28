// Only expose the compiled gallery and its media. Seek by HTTP byte ranges.
import {createServer} from 'node:http';
import {createReadStream,statSync} from 'node:fs';
const port=Number(process.env.PORT||3000);
createServer((req,res)=>{
  function error(status){res.writeHead(status);res.end();}
  if(!['GET','HEAD'].includes(req.method))return error(405);
  let path=req.url.split('?')[0];
  if(path==='/')path='/index.html';
  if(!/^\/((Crest|Dawnbreaker|Scarlet|Swell|Shoal|Breakwater|Flare|Tempest|Breakers|Rush|Impact|Jet|Surge|Undertow)\.(png|mp4)|packs\/(?:[A-Za-z]+|Stormtide\d{1,2})\.js|index\.html|effects\.html|players\/(?:w\d{1,2}|stormtide)\.html|(Crest-Compare|Crest-Minions|Swell-Polish|Swell-Compare|Swell-Reference|Swell-Minions|Shoal-Compare|Shoal-Reference|Shoal-Revision|Shoal-Minions|Breakwater-83|Breakwater-Compare|Breakwater-Reference|Katana|Flare-Minions|Flare-Compare|Tempest-Compare|Tempest-Range|Surge-Range)\.mp4|Overture\.png|Grip\.(png|mp4)|Aftertides-Studio\.html|media\/(?:w\d{1,2}|b\d{1,2}(?:-\d{1,2})?)\.mp4)$/.test(path))return error(404);
  const file=new URL(path==='/Aftertides-Studio.html'?'.'+path:'./public'+path,import.meta.url);
  const size=statSync(file,{throwIfNoEntry:false})?.size;
  if(!size)return error(404);
  res.setHeader('Content-Type',path.endsWith('.mp4')?'video/mp4':path.endsWith('.png')?'image/png':path.endsWith('.js')?'text/javascript':'text/html; charset=utf-8');
  res.setHeader('Accept-Ranges','bytes');
  res.setHeader('Cache-Control','private, no-cache');
  const range=req.headers.range?.match(/^bytes=(\d+)-(\d*)$/);
  const start=range?Number(range[1]):0, end=range?.[2]?Math.min(size-1,Number(range[2])):size-1;
  if(start>end){res.setHeader('Content-Range','bytes */'+size);return error(416);}
  if(range)res.setHeader('Content-Range','bytes '+start+'-'+end+'/'+size);
  res.writeHead(range?206:200,{'Content-Length':end-start+1});
  if(req.method==='HEAD')return res.end();
  const stream=createReadStream(file,{start,end});
  stream.on('error',()=>res.destroy());
  res.on('close',()=>stream.destroy());
  stream.pipe(res);
}).listen(port,'0.0.0.0',()=>console.log('Aftertides Studio listening on '+port));
