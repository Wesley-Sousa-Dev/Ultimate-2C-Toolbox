// Gera saida/how-to-install.<idioma>.html: a mesma animação, ao vivo, com botões. Um arquivo só, sem internet.
import fs from 'node:fs'; import { linguas, arquivo, monta, mb, SAIDA } from './ferramentas.mjs'; import { TEXTOS } from './textos.js';
const { js, html } = monta(), css = `
#palco{left:50%;top:0}#barra{position:fixed;left:0;right:0;bottom:0;background:#0b1420;color:#fff;padding:10px max(12px,env(safe-area-inset-left)) 12px;font:500 16px/1.2 Figtree,"Segoe UI",sans-serif}
#barra>div{max-width:1040px;margin:auto;display:flex;gap:8px;align-items:center}#barra button{font:inherit;font-weight:600;color:#fff;background:#17304a;border:0;border-radius:10px;min-height:44px;padding:0 14px;cursor:pointer;white-space:nowrap}#barra button:hover,#barra button[aria-current=true]{background:#1477cc}#barra :focus-visible{outline:3px solid #7fd0ff;outline-offset:2px}
#play{min-width:96px}#linha{flex:1;min-width:0;height:44px;accent-color:#4db8ff}#caps{overflow-x:auto;margin-top:8px!important;scrollbar-width:thin}#caps button{flex:none}
#erro{position:fixed;inset:0;display:none;place-content:center;text-align:center;color:#fff;font:500 20px/1.4 "Segoe UI",sans-serif;padding:24px}`;
const barra = p => `<div id="barra"><div><button id="play">${p.pausar}</button><input id="linha" type="range" min="0" step="0.05" value="0" aria-label="${p.posicao}"><button id="cheia">${p.cheia}</button></div><div id="caps"></div></div><p id="erro">${p.erro}</p>`;
const ctl = p => `
const PG=${JSON.stringify(p)};
window.aoCarregar=()=>{clearTimeout(window.vigia);const $=s=>document.querySelector(s),P=$('#palco'),B=$('#barra'),L=$('#linha');let t=+(new URLSearchParams(location.search).get('t')??0),anda=!matchMedia('(prefers-reduced-motion:reduce)').matches&&!/[?&]t=/.test(location.search),ult=0;L.max=DUR;
const caps=[[0,PG.inicio],...CAPITULOS.map(c=>[c[0]+.4,c[2]+'. '+c[3]]),[153.4,PG.fim]];$('#caps').innerHTML=caps.map((c,i)=>'<button data-i="'+i+'">'+c[1]+'</button>').join('');
const ajusta=()=>{const h=innerHeight-B.offsetHeight,k=Math.min(innerWidth/1080,h/1920);P.style.transform='translateX(-50%) scale('+k+')';P.style.transformOrigin='50% 0';P.style.top=Math.max(0,(h-1920*k)/2)+'px'};addEventListener('resize',ajusta);ajusta();
const pinta=()=>{desenha(t);L.value=t;L.setAttribute('aria-valuetext',Math.floor(t)+' '+PG.segundos);$('#play').textContent=anda?PG.pausar:t>=DUR-.1?PG.rever:PG.reproduzir;let a=0;caps.forEach((c,i)=>{if(t>=c[0]-.41)a=i});[...$('#caps').children].forEach((b,i)=>b.setAttribute('aria-current',i===a))};
const roda=n=>{if(anda){t+=Math.min(.1,(n-ult)/1000);if(t>=DUR-.05){t=DUR-.05;anda=false}pinta()}ult=n;requestAnimationFrame(roda)};
const alterna=()=>{if(!anda&&t>=DUR-.1)t=0;anda=!anda;pinta()};$('#play').onclick=alterna;P.onclick=alterna;L.oninput=()=>{t=+L.value;pinta()};$('#caps').onclick=e=>{const b=e.target.closest('button');if(b){t=caps[b.dataset.i][0];anda=true;pinta()}};$('#cheia').onclick=()=>document.fullscreenElement?document.exitFullscreen():document.documentElement.requestFullscreen().catch(()=>{});
addEventListener('keydown',e=>{if(/INPUT|BUTTON/.test(e.target.tagName))return;if(e.key===' '){e.preventDefault();alterna()}if(e.key==='ArrowRight'||e.key==='ArrowLeft'){t=Math.min(DUR-.05,Math.max(0,t+(e.key==='ArrowRight'?5:-5)));pinta()}});pinta();requestAnimationFrame(roda)};
window.vigia=setTimeout(()=>document.querySelector('#erro').style.display='grid',20000);addEventListener('unhandledrejection',()=>document.querySelector('#erro').style.display='grid');`;
for (const l of linguas) {
  const { tag, pagina: p } = TEXTOS[l], destino = `${SAIDA}/${arquivo(l)}.html`;
  fs.writeFileSync(destino, html.replace('<html lang="en">', `<html lang="${tag}">`).replace(/<title>.*?<\/title>/, `<title>${p.titulo}</title>`).replace('</style>', () => css + '</style>').replace('<!--CONTROLES-->', () => barra(p) + '<script>' + ctl(p) + '</script>').replace('<script type="module" src="cena.js"></script>', () => '<script type="module">' + js + '</script>'));
  console.log(destino, mb(destino));
}
