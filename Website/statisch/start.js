"use strict";
const ruhig=matchMedia("(prefers-reduced-motion:reduce)").matches;
// 1. Kopf: Bildfolge aus bilder.py, vom Scrollen geführt. Ohne Folge bleibt das Kopfbild stehen.
if(document.querySelector(".flutnacht canvas")){const f=document.querySelector(".flutnacht"),c=f.querySelector("canvas"),b=f.querySelector(".buehne"),x=c.getContext("2d"),verse=[...f.querySelectorAll(".vers")];
const hoch=()=>innerWidth/innerHeight<.95;let art=null,bilder=[],soll=0,ist=0,zuletzt=-1,laeuft=false;
const zeile=(n,h)=>`${h?c.dataset.hoch:c.dataset.breit}${String(n).padStart(3,"0")}.webp?${c.dataset.stempel}`;
function lade(){const h=hoch();if(art===h)return;art=h;zuletzt=-1;const n=+(h?c.dataset.hochZahl:c.dataset.breitZahl);bilder=Array.from({length:n},()=>null);
 // Erst grob, dann fein: Schon nach wenigen Bildern ist die ganze Fahrt da.
 const folge=[];for(const s of [16,8,4,2,1])for(let i=0;i<n;i+=s)if(!folge.includes(i))folge.push(i);let k=0;
 const naechstes=()=>{if(k>=folge.length||art!==h)return;const i=folge[k++],im=new Image();im.onload=()=>{if(art===h){bilder[i]=im;zuletzt=-1;an()}naechstes()};im.onerror=naechstes;im.src=zeile(i,h)};for(let i=0;i<5;i++)naechstes()}
function mal(p){let i=Math.round(p*(bilder.length-1)),d=0;while(d<bilder.length&&!bilder[i-d]&&!bilder[i+d])d++;const im=bilder[i-d]||bilder[i+d];if(!im||im===mal.letztes&&zuletzt>=0)return;mal.letztes=im;zuletzt=i;
 const w=c.width,h=c.height,s=Math.max(w/im.width,h/im.height);x.drawImage(im,(w-im.width*s)/2,(h-im.height*s)/2,im.width*s,im.height*s)}
function mass(){const d=Math.min(devicePixelRatio||1,1.75);c.width=b.clientWidth*d;c.height=b.clientHeight*d;zuletzt=-1;lade();an()}
const spannen=[[-1,-.5,.25,.45],[.5,.7,2,3]];
function schritt(){const r=f.getBoundingClientRect();soll=Math.min(1,Math.max(0,-r.top/(f.offsetHeight-b.clientHeight||1)));ist+=(soll-ist)*.16;if(Math.abs(soll-ist)<.0008)ist=soll;mal(ist);
 verse.forEach((v,i)=>{const [a,e,g,z]=spannen[i],o=ist<e?(ist-a)/(e-a):ist>g?1-(ist-g)/(z-g):1,k=Math.min(1,Math.max(0,o));v.style.opacity=k;v.style.visibility=k<.02?"hidden":"visible";v.style.transform=`translateY(${(ist-e)*-60*(ist>g?1:.4)}px)`});
 if(ist!==soll)requestAnimationFrame(schritt);else laeuft=false}
function an(){if(!laeuft){laeuft=true;requestAnimationFrame(schritt)}}
if(!ruhig){addEventListener("scroll",an,{passive:true});addEventListener("resize",mass);mass()}}
// 2. Schwarzes Wasser. Ein Glockenschlag läuft als Ring darüber.
const wasser=(()=>{const c=document.querySelector(".ruf canvas"),x=c.getContext("2d"),ringe=[];let sicht=false,w,h,d,rand=0;
const asche=Array.from({length:70},()=>({x:Math.random(),y:Math.random(),g:.6+Math.random()*1.8,v:.00003+Math.random()*.00008}));
const mass=()=>{const o=document.querySelector(".name"),k=c.parentElement.getBoundingClientRect();d=Math.min(devicePixelRatio||1,1.5);rand=(o.getBoundingClientRect().top-k.top+parseFloat(getComputedStyle(o.firstElementChild).lineHeight))*d;w=c.width=c.clientWidth*d;h=c.height=c.clientHeight*d;bild(performance.now())};
function bild(t){const g=x.createLinearGradient(0,0,0,h);g.addColorStop(0,"#07090C");g.addColorStop(.5,"#0B1115");g.addColorStop(1,"#07090C");x.fillStyle=g;x.fillRect(0,0,w,h);const ho=rand||h*.6;
 const sch=x.createLinearGradient(0,ho,0,h);sch.addColorStop(0,"#1A2830");sch.addColorStop(.18,"#0E171C");sch.addColorStop(1,"#07090C");x.fillStyle=sch;x.fillRect(0,ho,w,h-ho);
 const l=x.createRadialGradient(w/2,ho,0,w/2,ho,w*.3);l.addColorStop(0,"rgba(240,150,80,.2)");l.addColorStop(1,"rgba(240,150,80,0)");x.fillStyle=l;x.fillRect(0,ho,w,h-ho);
 for(let i=0;i<46;i++){const u=i/46,y=ho+u*u*(h-ho);let glut=0;for(const r of ringe){const a=(t-r)/1000,rad=a*(h-ho)*.55;glut+=Math.max(0,1-Math.abs(y-ho-rad*.8)/((h-ho)*.12))*Math.max(0,1-a/3.4)}
  x.fillStyle=glut>.02?`rgba(240,${140+glut*40|0},70,${Math.min(.7,.1+glut*.6)})`:`rgba(170,190,198,${.05+u*.08})`;
  for(let k=0;k<26;k++){const f=Math.sin(k*12.9898+i*78.233)*43758.5453%1,z=Math.sin(t*.0007+k*2.1+i*1.3),b=(20+Math.abs(f)*90)*(1+u*1.6)*d*(.55+.45*z),px=((k/26+f*.09+Math.sin(t*.00025+i)*.012)%1+1)%1*w;x.fillRect(px-b/2,y+z*(1+u*3+glut*7)*d,b,(1+u*1.6)*d)}}
 x.fillStyle="rgba(214,206,196,.5)";for(const a of asche){const px=(a.x+t*a.v)%1*w,py=ho+a.y*a.y*(h-ho);x.fillRect(px,py,a.g*d*2.4,a.g*d*.8)}
 while(ringe.length&&t-ringe[0]>3600)ringe.shift()}
const lauf=t=>{if(!sicht)return;bild(t);if(!ruhig)requestAnimationFrame(lauf)};
new IntersectionObserver(e=>{const n=e[0].isIntersecting;if(n&&!sicht){sicht=true;requestAnimationFrame(lauf)}sicht=n}).observe(c);addEventListener("resize",mass);mass();return{schlag(){if(!ruhig)ringe.push(performance.now())}}})();
// 3. Die Glocke. Der Ton entsteht im Browser aus den Teiltönen einer Glocke, es wird keine Datei geladen.
{const f=document.querySelector(".ruf form"),n=f.querySelector("input"),o=document.querySelector(".name .oben"),u=document.querySelector(".name .unten"),a=document.querySelector(".antwort"),fe=f.querySelector(".feldfehler");let ton;
function glocke(){try{ton??=new AudioContext();ton.resume();const t=ton.currentTime,m=ton.createGain();m.gain.value=.22;m.connect(ton.destination);
 for(const [v,l,d] of [[.5,.5,6.5],[1,.8,5],[1.19,.45,3.6],[1.5,.3,2.8],[2,.5,2.4],[2.74,.22,1.5],[3.01,.16,1.2],[4.1,.1,.7],[5.4,.07,.4]]){const s=ton.createOscillator(),g=ton.createGain();s.frequency.value=174*v;s.detune.value=(Math.random()-.5)*5;g.gain.setValueAtTime(0,t);g.gain.linearRampToValueAtTime(l,t+.006);g.gain.exponentialRampToValueAtTime(.0004,t+d);s.connect(g).connect(m);s.start(t);s.stop(t+d+.1)}}catch{}}
f.addEventListener("submit",e=>{e.preventDefault();const w=n.value.trim().replace(/\s+/g," ");if(!/^[\p{L}][\p{L}' -]{0,17}$/u.test(w)){fe.textContent="Ein Name aus Buchstaben, höchstens 18.";n.setAttribute("aria-invalid","true");n.focus();return}
 fe.textContent="";n.removeAttribute("aria-invalid");glocke();wasser.schlag();setTimeout(()=>wasser.schlag(),900);for(const s of [o,u]){s.classList.remove("steigt");s.textContent=w;s.style.fontSize=w.length>9?`clamp(1.4rem,${84/w.length}vw,${62/w.length}rem)`:"";void s.offsetWidth;s.classList.add("steigt")}
 a.textContent=`${w}. Kaltes Wasser, fremde Stimmen. Du lebst, aber du weißt nicht mehr, wer du warst.`})}
// 4. Dieselbe Stelle zu jeder Stunde.
{const s=document.querySelector(".orte"),bild=s.querySelectorAll("img");let vorn=0;s.addEventListener("change",()=>{const w=k=>s.querySelector(`input[name=${k}]:checked`),o=w("ort"),z=w("zeit"),n=bild[1-vorn],alt=bild[vorn];n.onload=()=>{n.classList.add("da");alt.classList.remove("da");n.alt=`${o.dataset.name}, ${z.dataset.name}`;alt.alt="";vorn=1-vorn;n.onload=null};n.src=s.dataset.muster.replace("{ort}",o.value).replace("{zeit}",z.value)})}
// 5. Pegel
{const p=document.querySelector(".pegel"),i=p.querySelector("i"),l=[...p.querySelectorAll("a")],z=l.map(a=>document.querySelector(a.hash));const stand=()=>{i.style.transform=`scaleY(${1-Math.min(1,scrollY/(document.documentElement.scrollHeight-innerHeight))})`;let k=0;z.forEach((e,n)=>{if(e.getBoundingClientRect().top<innerHeight*.5)k=n});l.forEach((a,n)=>n===k?a.setAttribute("aria-current","true"):a.removeAttribute("aria-current"))};addEventListener("scroll",stand,{passive:true});stand()}
// 6. Spielserver noch nicht da: Das Auktionshaus holt sich seine Angebote von selbst, sobald er antwortet.
{const m=document.querySelector("#marktlage[data-warte]");if(m){let pause=2000;const frag=async()=>{if(!document.hidden)try{const r=await fetch("/",{cache:"no-store"});if(r.ok){const n=new DOMParser().parseFromString(await r.text(),"text/html").querySelector("#marktlage");if(n&&!("warte" in n.dataset)){m.replaceChildren(...n.childNodes);delete m.dataset.warte;return}}}catch{}
 pause=Math.min(pause*1.5,15000);setTimeout(frag,pause)};setTimeout(frag,pause)}}
