'use strict';
// The captions are part of the approved video itself: nothing is drawn over it.
const strings={greek:{skip:'Παράλειψη',mute:'Σίγαση',unmute:'Ενεργοποίηση ήχου'},english:{skip:'Skip',mute:'Mute',unmute:'Unmute'}};
const query=new URLSearchParams(location.search),requested=query.get('lang');const text=strings[Object.hasOwn(strings,requested)?requested:'english'];
const video=document.getElementById('intro'),skip=document.getElementById('skip'),sound=document.getElementById('sound');
function updateSound(){const label=video.muted?text.unmute:text.mute;sound.textContent=video.muted?'🔇':'🔊';sound.title=label;sound.setAttribute('aria-label',label);sound.setAttribute('aria-pressed',String(video.muted));}
video.volume=.72;video.muted=query.get("muted")==="1";updateSound();sound.addEventListener('click',()=>{video.muted=!video.muted;updateSound();});
document.documentElement.lang=requested==='greek'?'el':'en';
skip.textContent=text.skip+' ⏵';
let finished=false;
function done(reason){if(finished)return;finished=true;video.pause();window.chrome?.webview?.postMessage(reason);}
skip.addEventListener('click',()=>done('skip'));document.addEventListener('keydown',e=>{if(e.key==='Escape')done('skip');});video.addEventListener('ended',()=>done('ended'));video.addEventListener('error',()=>done('error'));
const motion=matchMedia('(prefers-reduced-motion: reduce)');
let still=false;
function reduce(){if(finished||still)return;still=true;video.muted=true;sound.hidden=true;video.pause();document.getElementById('stage').classList.add('still');setTimeout(()=>done('ended'),3000);}
if(query.get('motion')!=='full')motion.addEventListener('change',e=>{if(e.matches)reduce();});
if(query.get('motion')==='reduce'||(query.get('motion')!=='full'&&motion.matches))reduce();
else{video.play().catch(()=>{if(finished||still)return;video.muted=true;updateSound();video.play().catch(()=>{if(!still)done('error');});});}
