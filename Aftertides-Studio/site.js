'use strict';
const $ = id => document.getElementById(id);
const player = $('player'), video = player.querySelector('video');
const paths = {
  blade:'M21 3l-1 6-10.5 10.5-5-5L15 4zM6 12l6 6M3 21l4-4M10 14l7-7',
  boss:'M3 4l5 5 4-4 4 4 5-5-2 10-2 4-5 3-5-3-2-4zM8 12l2 2m6-2-2 2M12 18v-1',
  info:'M22 12a10 10 0 1 0-20 0 10 10 0 0 0 20 0M12 11v6m0-10v.5',
  search:'M18 10.5a7.5 7.5 0 1 1-15 0 7.5 7.5 0 0 1 15 0M16 16l5 5',
  grid:'M3 3h7v7H3zM14 3h7v7h-7zM3 14h7v7H3zM14 14h7v7h-7z',
  left:'M15 5l-7 7 7 7', right:'M9 5l7 7-7 7', close:'M6 6l12 12M18 6 6 18',
  play:'M6 4l14 8-14 8z',pause:'M6 4h3.5v16H6zM14.5 4H18v16h-3.5z',
  back:'M5 5v14m14-14L9 12l10 7z',forward:'M19 5v14M5 5l10 7-10 7z',
  loud:'M11 4 5 9H2v6h3l6 5Z M15 8a5 5 0 0 1 0 8 M18 5a9 9 0 0 1 0 14',
  silent:'M11 4 5 9H2v6h3l6 5Z M16 9l6 6 M22 9l-6 6',
  loop:'M3 12V9a3 3 0 0 1 3-3h14l-3-3m3 3-3 3M21 12v3a3 3 0 0 1-3 3H4l3 3m-3-3 3-3',
  rewind:'M4 4v6h6M4 10a8.5 8.5 0 1 1 1 7',
  save:'M12 3v12m-5-5 5 5 5-5M4 15v5h16v-5',
  full:'M3 9V4h6M15 4h6v5m0 6v5h-6M9 20H3v-5',
  shield:'M12 3l8 3v6c0 4-4 7-8 9-4-2-8-5-8-9V6z',
  health:'M12 21 4 13C-3 5 8 0 12 7c4-7 15-2 8 6z',
  clock:'M22 12a10 10 0 1 0-20 0 10 10 0 0 0 20 0M12 6v6l4 2',
  mana:'M12 3C9 8 5 11 5 15a7 7 0 0 0 14 0c0-4-4-7-7-12z',
  star:'M10 3c1 7 2 8 8 9-6 1-7 2-8 9-1-7-2-8-8-9 6-1 7-2 8-9zM19 2v6m-3-3h6'
};
function icon(key){
  const fill = ['play','pause'].includes(key) ? ' fill="currentColor"' : '';
  return '<svg viewBox="0 0 24 24" aria-hidden="true"><path'+fill+' d="'+paths[key]+'"/></svg>';
}
document.querySelectorAll('[data-i]').forEach(i=>i.outerHTML=icon(i.dataset.i));
function el(tag,text,cls){
  const node=document.createElement(tag);
  if(text!==undefined) node.textContent=text;
  if(cls) node.className=cls;
  return node;
}
function picture(row){
  const img=el('img');img.alt='';img.src='data:image/png;base64,'+row.icon;
  return img;
}
$('favicon').href=$('brand').src='data:image/png;base64,'+catalog.logo;
const sets={w:catalog.weapons,b:catalog.bosses};
const entries=new Map([...sets.w,...sets.b].map(row=>[row.clip,row]));
const editions=[
  ['本次 1/3',['w11','w2','w18','w82','w84']],
  ['本次 2/3',['w4','w12','w20','w24','w36']],
  ['本次 3/3',['w44','w52','w60','w72','w76']],
  ['上期重制',['w49','w74','w8','w28','w40']],
  ['往期重制',['w7','w10','w58','w64','w80']],
  ['往期重制',['w81','w1','w83','w30','w42']],
  ['往期重制',['w73','w26','w71','w16','w56']],
  ['往期重制',['w33','w48','w32','w39','w23']],
  ['往期重制',['w45','w68','w57','w65','w55']],
  ['往期重制',['w41','w29','w47','w78','w14']],
  ['往期重制',['w69','w61','w38','w3','w63']],
  ['往期重制',['w66','w70','w62','w46','w25']],
  ['往期重制',['w5','w77','w51','w54','w59']],
  ['往期重制',['w79','w50','w43','w75','w35']],
  ['往期重制',['w67','w27','w37','w53']]
];
for(const clip of editions.flatMap(([,clips])=>clips)){
  const row=entries.get(clip);
  const b=el('button');b.dataset.key=clip;b.title=row.name;
  b.setAttribute('aria-label',row.name);
  b.append(picture(row),'#'+row.id);
  b.onclick=()=>show(row);
  $('reworks').append(b);
}
const schools=['近战','远程','魔法','召唤'];
const filters={w:['全部',...schools,'本次'],b:['全部','重制','主线','支线']};
// The shared link plays all three short lists in the same order as the reel.
const crestRows=editions.flatMap(([,clips])=>clips).map(key=>entries.get(key)).filter(row=>row.sequence);
function crestOnly(){return tab==='w' && filters.w[activeFilter]==='本次';}
const mobile=matchMedia('(max-width:900px)');
const reduced=matchMedia('(prefers-reduced-motion:reduce)').matches;
const pad=n=>String(n).padStart(2,'0');
const last={w:crestRows[0],b:entries.get('b14')};
const kindOf=row=>row.school===undefined?(row.id===21?'支线':'主线'):schools[row.school];
let tab, current, take, activeCue=-1, activeFilter=0, results=[], url, suspended=null, fxURL;
function drawer(open){
  document.body.classList.toggle('open',open&&mobile.matches);
  $('openShelf').setAttribute('aria-expanded',String(open&&mobile.matches));
  if(open) reveal();
}
$('openShelf').onclick=()=>drawer(true);
$('closeShelf').onclick=$('shade').onclick=()=>drawer(false);
mobile.addEventListener('change',()=>drawer(false));
function reveal(){
  const selected=$('list').querySelector('[aria-current=true]');
  if(!selected) return;
  const box=$('list').getBoundingClientRect(), tile=selected.getBoundingClientRect();
  if(tile.top<box.top||tile.bottom>box.bottom) $('list').scrollTop += tile.top-box.top-(box.height-tile.height)/2;
}
function matches(row){
  const term=$('query').value.trim().toLowerCase().replace(/^#/,'');
  const filter=filters[tab][activeFilter];
  if(activeFilter && (crestOnly() ? !row.sequence : filter==='重制' ? !row.takes : kindOf(row)!==filter)) return false;
  if(/^\d+$/.test(term)) return row.id===Number(term);
  if(/^[wb]\d+$/.test(term)) return row.clip===term[0]+Number(term.slice(1));
  const boss=tab==='w'?sets.b[row.group-1].name:'';
  return [row.name,row.en,row.key,boss,...(row.aliases||[])].some(s=>s.toLowerCase().includes(term));
}
function refresh(reset=false){
  results=(crestOnly()?crestRows:sets[tab]).filter(matches);
  if(location.protocol==='http:' || location.protocol==='https:'){
    const link=new URL(location.href);
    if(crestOnly()) link.searchParams.set('set','crest');
    else if(link.searchParams.get('set')==='crest') link.searchParams.delete('set');
    if(link.href!==location.href) history.replaceState(null,'',link);
  }
  $('count').textContent=results.length+' / '+sets[tab].length;
  $('shelfTitle').textContent=tab==='w'?'武器图鉴':'Boss 图鉴';
  $('filters').replaceChildren(...filters[tab].map((name,i)=>{
    const b=el('button',name);b.setAttribute('aria-pressed',String(i===activeFilter));
    b.onclick=()=>{activeFilter=i;refresh(true);};return b;
  }));
  const list=$('list');
  list.className=tab==='w'?'':'boss';
  list.replaceChildren(...results.map(row=>{
    const b=el('button');b.dataset.clip=row.clip;b.title=row.name+' · '+kindOf(row)+' · '+row.en;
    b.setAttribute('aria-current',String(current===row));
    b.append(el('small',pad(row.id)),picture(row),el('span',row.name,row.name.length>5?'long':''));
    b.onclick=()=>show(row);
    return b;
  }));
  if(!results.length){
    const msg=el('div','没有匹配的条目','empty');
    const reset=el('button','清空筛选');reset.onclick=clearFilters;
    msg.append(reset);list.append(msg);
  }
  if(reset) list.scrollTop=0;
  else reveal();
  for(const id of ['next','prev']) $(id).disabled=!results.length||(results.length===1&&results[0]===current);
}
function clearFilters(){$('query').value='';activeFilter=0;refresh(true);}
$('query').oninput=()=>refresh(true);
$('query').onkeydown=e=>{if(e.key==='Enter'&&results[0])show(results[0]);};
function move(dir){
  const i=results.indexOf(current);
  if(results.length)show(results[(i<0?(dir<0?results.length-1:0):(i+dir+results.length)%results.length)]);
}
$('prev').onclick=()=>move(-1);
$('next').onclick=()=>move(1);
document.querySelectorAll('nav button').forEach(b=>b.onclick=()=>{
  if(tab!==b.dataset.tab)show(last[b.dataset.tab]);
  if(mobile.matches)drawer(true);
  else {clearFilters();reveal();}
});
function stat(type,title,value){
  const slot=el('div');slot.innerHTML=icon(type);
  slot.append(el('span',title),el('strong',value.toLocaleString('en-US')));
  return slot;
}
function fillInfo(row){
  const weapon=tab==='w';
  $('name').textContent=row.name;
  $('kind').textContent=weapon?kindOf(row):row.takes?'重制':kindOf(row)+' Boss';
  $('number').textContent='#'+pad(row.id);
  $('english').textContent=row.en;
  $('portrait').replaceChildren(picture(row));
  $('stats').replaceChildren(...(weapon?
    [stat('blade','伤害',row.damage),stat('clock','使用时间',row.time+' 帧'),stat('mana','魔力',row.mana)]:
    [stat('health','生命',row.life),stat('shield','防御',row.defense),stat('blade','接触伤害',row.attack)]));
  $('tips').replaceChildren(...row.tips.map(line=>el('p',line)));
  if(row.lore)$('tips').append(el('p','「'+row.lore+'」','lore'));
  $('linkTitle').textContent=weapon?'关联 Boss':'关联武器';
  const linked=weapon?[sets.b[row.group-1]]:sets.w.filter(w=>w.group===row.id);
  $('links').replaceChildren(...linked.map(one=>{
    const b=el('button');b.append(picture(one),one.name);
    b.title=kindOf(one)+' · '+one.en;
    b.onclick=()=>{show(one);window.scrollTo({top:0});};
    return b;
  }));
  const [label,group]=editions.find(([,clips])=>clips.includes(row.clip))||
    (row===sets.w[0]?editions[0]:['',[]]);
  $('reworks').hidden=!group.length;
  $('reworks').querySelector('span').textContent=label;
  for(const b of $('reworks').querySelectorAll('button')){
    b.hidden=!group.includes(b.dataset.key);
    b.setAttribute('aria-pressed',String(b.dataset.key===row.clip));
  }
  $('effects').hidden=!row.effect;
  document.title=row.name+' · 回潮纪图鉴';
}
function asset(id,path,mime){
  const tag=$('raw-'+id);
  if(!tag)return path;
  const bytes=Uint8Array.fromBase64?Uint8Array.fromBase64(tag.textContent):Uint8Array.from(atob(tag.textContent),c=>c.charCodeAt(0));
  return URL.createObjectURL(new Blob([bytes],{type:mime}));
}
function battleControls(row){
  $('battle').hidden=!row.takes;
  activeCue=-1;
  if(!row.takes)return;
  $('takes').hidden=row.takes.length<2;
  $('takes').replaceChildren(...row.takes.map(shot=>{
    const b=el('button',shot.label);
    b.setAttribute('aria-pressed',String(shot===take));
    b.onclick=()=>{if(shot!==take)show(row,false,shot.clip);};
    return b;
  }));
  const attacks=$('attacks');
  const phases=take.label==='阶段实战';
  attacks.classList.toggle('phases',phases);
  attacks.replaceChildren();
  let group=attacks, previous;
  for(const [name,tick,phase] of take.cues){
    if(phases&&previous!==phase){
      const title=phase===1?'二阶段':'三阶段';
      group=el('div');
      group.setAttribute('role','group');
      group.setAttribute('aria-label',title);
      group.append(el('span',title));
      attacks.append(group);
      previous=phase;
    }
    const b=el('button',name);
    b.append(el('small',fmt(tick/row.fps)));
    b.setAttribute('aria-current','false');
    b.onclick=()=>{video.currentTime=(tick+.01)/row.fps;play();};
    group.append(b);
  }
}
function show(row,collection=false,clip=row.clip){
  const change=tab!==row.clip[0];
  tab=row.clip[0];
  if(change||!matches(row)){$('query').value='';activeFilter=0;}
  if(collection)activeFilter=filters.w.indexOf('本次');
  current=last[tab]=row;
  take=row.takes?.find(one=>one.clip===clip)||row.takes?.[0]||row;
  document.querySelectorAll('nav button').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.tab===tab)));
  drawer(false);
  if(change)$('list').scrollTop=0;
  fillInfo(row);battleControls(row);refresh();
  video.pause();
  if(url?.startsWith('blob:'))URL.revokeObjectURL(url);
  url=asset(take.clip,'media/'+take.clip+'.mp4?v='+take.version,'video/mp4');
  $('save').href=url;$('save').download=pad(row.id)+'-'+row.name+(take.label?'-'+take.label:'')+'.mp4';
  $('error').hidden=true;
  if(!suspended)loadVideo(!reduced);
  if(location.hash!=='#'+take.clip) history.replaceState(null,'','#'+take.clip);
}
let audioOn=false;
function syncAudio(){
  const button=$('sound');
  const audible=!!current.sound&&audioOn;
  video.muted=!audible;
  button.hidden=!current.sound;
  button.innerHTML=icon(audible?'loud':'silent');
  button.setAttribute('aria-pressed',String(audible));
  button.title=audible?'关闭音效':'开启音效';
  button.setAttribute('aria-label',button.title);
}
$('sound').onclick=()=>{audioOn=!audioOn;syncAudio();};
function loadVideo(resume,time=0){
  syncAudio();
  video.src=url;
  video.defaultPlaybackRate=video.playbackRate=Number($('speed').value);
  if(time>0)video.currentTime=time;
  if(resume)play();
  else sync();
}
// Some Android browsers place native video in an overlay above any dialog.
// Release the source and detach the element before opening another surface.
function suspendFilm(){
  if(suspended)return;
  suspended={url,time:video.currentTime,duration:video.duration,playing:!video.paused&&!video.ended};
  cancelAnimationFrame(animation);
  video.pause();
  video.removeAttribute('src');
  video.load();
  video.remove();
}
function resumeFilm(){
  if(!suspended||document.querySelector('dialog[open]'))return;
  const saved=suspended;
  suspended=null;
  $('film').prepend(video);
  if(url===saved.url)loadVideo(saved.playing,saved.time);
  else loadVideo(!reduced);
}
function play(){
  video.play().catch(error=>{
    if(error.name==='NotAllowedError'&&!video.muted&&!suspended){
      audioOn=false;
      syncAudio();
      video.play().catch(sync);
    }else sync();
  });
}
function toggle(){if(video.paused) play();else video.pause();}
function sync(){
  $('play').innerHTML=icon(video.paused?'play':'pause');
  $('play').setAttribute('aria-label',video.paused?'播放':'暂停');
  $('centerPlay').hidden=!video.paused||!$('error').hidden||video.currentTime>0;
  updateTime();
}
function fmt(t){return Math.floor(t/60)+':'+pad(Math.floor(t%60))+'.'+Math.floor(t*10)%10;}
function updateTime(){
  const total=video.duration||0, now=video.currentTime||0;
  $('seek').value=total?now/total:0;
  $('seek').style.setProperty('--value',Number($('seek').value)*100+'%');
  $('time').textContent=fmt(now);
  $('duration').textContent=fmt(total);
  const fps=current?.fps||30, count=take?.frames||Math.round(total*fps), tick=Math.floor(now*fps+.001);
  $('frameCount').textContent=Math.min(count,tick+1)+' / '+count+' 帧';
  if(take?.turns){
    let cue=-1;
    for(const [start,key] of take.turns){
      if(start>tick)break;
      cue=key;
    }
    if(cue!==activeCue){
      const buttons=$('attacks').querySelectorAll('button');
      buttons[activeCue]?.setAttribute('aria-current','false');
      buttons[cue]?.setAttribute('aria-current','true');
      activeCue=cue;
    }
  }
  if(now>0)$('centerPlay').hidden=true;
}
function progress(){
  if(!video.paused&&!video.ended){updateTime();animation=requestAnimationFrame(progress);}
}
let animation=0;
video.onplay=()=>{sync();cancelAnimationFrame(animation);animation=requestAnimationFrame(progress);};
video.onpause=video.onended=video.onloadedmetadata=sync;
video.onseeked=updateTime;
video.onerror=()=>{if(!suspended){$('error').hidden=false;sync();}};
$('retry').onclick=()=>show(current,false,take.clip);
$('play').onclick=$('centerPlay').onclick=video.onclick=toggle;
$('restart').onclick=()=>{video.currentTime=0;play();};
$('seek').oninput=e=>{if(video.duration)video.currentTime=video.duration*Number(e.target.value);};
$('speed').onchange=e=>{
  video.playbackRate=Number(e.target.value);
  $('rate').textContent=video.playbackRate+'×';
};
$('loop').onclick=()=>{video.loop=!video.loop;$('loop').setAttribute('aria-pressed',String(video.loop));};
function step(dir){
  if(!video.duration)return;
  video.pause();
  const fps=current.fps||30;
  const n=Math.max(0,Math.min(Math.round(video.duration*fps)-1,Math.floor(video.currentTime*fps+.001)+dir));
  video.currentTime=(n+.01)/fps;
}
$('back').onclick=()=>step(-1);
$('forward').onclick=()=>step(1);
$('full').onclick=()=>{
  if(document.fullscreenElement)document.exitFullscreen();
  else if(player.requestFullscreen)player.requestFullscreen();
  else if(video.webkitEnterFullscreen)video.webkitEnterFullscreen();
};
$('help').onclick=()=>{suspendFilm();$('guide').showModal();};
$('guide').onclose=resumeFilm;
document.querySelectorAll('dialog').forEach(d=>{
  d.querySelector('.dismiss').onclick=()=>d.close();
  d.onclick=e=>{if(e.target===d) {
    const r=d.getBoundingClientRect();
    if(e.clientX<r.left||e.clientX>r.right||e.clientY<r.top||e.clientY>r.bottom)d.close();
  }};
});
$('effects').onclick=()=>{
  suspendFilm();
  const frame=el('iframe');frame.name=current.sequence||current.effect;frame.title='Effekseer 特效播放器';
  const view=(current.takes||location.protocol!=='file:')&&current.player||'effects.html';
  const version=current.playerVersion||catalog.fxVersion;
  fxURL=asset(current.takes?'stormtide':'effects',view+'?v='+version,'text/html;charset=utf-8');
  let anchor=frame.name;
  // A fragment works for both Pages and the offline Blob URL. Never put
  // the frame number in the asset URL or fetch the bundle per seek.
  if(current.sequence){
    const state=new URLSearchParams({rate:Number($('speed').value)});
    if(!suspended.playing)state.set('tick',Math.floor(suspended.time*current.fps+.001));
    anchor+='?'+state;
  }
  frame.src=fxURL+'#'+anchor;$('frame').replaceChildren(frame);$('laboratory').showModal();
};
// Explicit comparison is different from dismissing, which always restores
// the original film position. The parent never accepts a URL from the child.
window.addEventListener('message',event=>{
  const pane=$('frame').querySelector('iframe'), jump=event.data;
  if(!pane || !suspended || event.source!==pane.contentWindow || event.origin!==location.origin ||
      !$('laboratory').open || !current.sequence || url!==suspended.url ||
      jump?.type!=='aftertides-frame' || jump.shot!==current.sequence)return;
  if(!Number.isInteger(jump.tick) || jump.tick<0 || !Number.isFinite(suspended.duration) ||
      jump.tick>=Math.round(suspended.duration*current.fps))return;
  const rate=Array.from($('speed').options).find(o=>Number(o.value)===jump.rate);
  if(rate){$('speed').value=rate.value;$('rate').textContent=jump.rate+'×';}
  suspended.playing=false;
  suspended.time=(jump.tick+.01)/current.fps;
  $('laboratory').close();
});
$('laboratory').onclose=()=>{
  $('frame').replaceChildren();
  if(fxURL?.startsWith('blob:'))URL.revokeObjectURL(fxURL);
  resumeFilm();
};
document.addEventListener('keydown',e=>{
  if(e.altKey||e.ctrlKey||e.metaKey||document.querySelector('dialog[open]'))return;
  if(e.key==='Escape'){drawer(false);$('query').blur();return;}
  if(e.target.matches('input,select'))return;
  if(e.key===' '&&e.target.matches('button:focus-visible'))return;
  const action={' ':toggle,ArrowLeft:()=>step(-1),ArrowRight:()=>step(1),ArrowUp:()=>move(-1),
    ArrowDown:()=>move(1),r:$('restart').onclick,f:$('full').onclick,'/':()=>{drawer(true);$('query').focus();}}[e.key];
  if(action){e.preventDefault();action();}
});
function route(){
  const clip=location.hash.slice(1);
  const collection=new URLSearchParams(location.search).get('set')==='crest';
  const row=entries.get(clip)||sets.b.find(b=>b.takes?.some(t=>t.clip===clip))||
    (collection?crestRows[0]:entries.get('b14'));
  show(row,collection&&row.sequence,clip);
}
window.addEventListener('hashchange',route);
route();
