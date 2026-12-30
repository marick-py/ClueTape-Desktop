'use strict';
const byId=id=>document.getElementById(id);
const clips=JSON.parse(byId('data').textContent);
const player=byId('player'),play=byId('play');
const clock=value=>Math.floor(value/60)+':'+String(Math.floor(value%60)).padStart(2,'0');
const node=(tag,text,kind)=>{const el=document.createElement(tag);el.textContent=text;if(kind)el.className=kind;return el};
const list=byId('playlist');
let current=0,group='';
for(const [i,c] of clips.entries()){
  if(c.group!==group){group=c.group;list.append(node('h3',group))}
  const link=node('a','','clip');
  link.href='#'+c.slug;
  link.onclick=e=>{if(i===current&&!e.ctrlKey&&!e.metaKey&&!e.shiftKey){e.preventDefault();focusPlayer();}};
  link.append(node('span',String(i+1).padStart(2,'0'),'num'),node('span',c.title),node('small',clock(Math.round(c.duration))));
  list.append(link);
}
const links=Array.from(list.querySelectorAll('a'));
byId('length').textContent=clips.length+' clips · '+clock(Math.round(clips.reduce((v,c)=>v+c.duration,0)));
function focusPlayer(){
  document.querySelector('.feature').scrollIntoView({block:'start'});
  (play.hidden?player:play).focus({preventScroll:true});
}
document.querySelector('.skip').onclick=e=>{e.preventDefault();focusPlayer();};
byId('browse').onclick=()=>{
  const nav=document.querySelector('nav');
  nav.scrollIntoView({block:'start'});
  nav.focus({preventScroll:true});
};
function selectClip(scroll){
  const found=clips.findIndex(c=>c.slug===location.hash.slice(1));
  current=found>=0?found:clips.findIndex(clip=>clip.slug==='source');
  const c=clips[current],source='media/'+c.base;
  document.title=c.title+' · ClueTape Desktop';
  for(const [key,value] of Object.entries({title:c.title,subtitle:c.subtitle,chapter:c.group,count:String(current+1).padStart(2,'0')+' / '+clips.length,duration:clock(Math.round(c.duration))}))byId(key).textContent=value;
  links.forEach((a,i)=>i===current?a.setAttribute('aria-current','page'):a.removeAttribute('aria-current'));
  player.pause();
  play.hidden=false;
  byId('fallback').hidden=true;
  player.poster=source+'.cover.png';
  player.src=source+'.mp4';
  const track=node('track','');
  Object.assign(track,{kind:'captions',srclang:'en',label:'English',src:source+'.vtt'});
  player.replaceChildren(track);
  byId('download').href=source+'.mp4';
  byId('image').href=source+'.png';
  byId('captions').href=source+'.vtt';
  byId('steps').replaceChildren(...c.steps.map(s=>{
    const row=node('li',''),btn=node('button','');
    btn.append(node('time',clock(s.start)),node('span',s.caption));
    btn.onclick=()=>{player.currentTime=s.start+.03;start();};
    row.append(btn);return row;
  }));
  byId('next').textContent=current===clips.length-1?'First demo ↺':'Next →';
  if(scroll)focusPlayer();
}
function start(){player.play().catch(()=>{play.hidden=false;});}
play.onclick=start;
player.onplay=()=>{play.hidden=true};
player.onended=()=>{play.hidden=false};
player.onerror=()=>{byId('fallback').hidden=false};
player.ontimeupdate=()=>document.querySelectorAll('#steps button').forEach((b,i)=>{
  const s=clips[current].steps[i];if(s)b.classList.toggle('now',player.currentTime>=s.start&&player.currentTime<s.end);
});
byId('prev').onclick=()=>{location.hash=clips[(current+clips.length-1)%clips.length].slug};
byId('next').onclick=()=>{location.hash=clips[(current+1)%clips.length].slug};
window.addEventListener('hashchange',()=>selectClip(true));
selectClip(false);
