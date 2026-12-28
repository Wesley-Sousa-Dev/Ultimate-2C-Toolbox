// Gera ../docs/media/preview.<idioma>.png e notifications.<idioma>.png, as imagens do README.
import { abre } from './navegador.mjs'; import { linguas, monta, fontes, achaFfmpeg, roda, mb, TEMP, MIDIA } from './ferramentas.mjs'; import { TEXTOS } from './textos.js';
import fs from 'node:fs'; import { pathToFileURL } from 'node:url'; import { buildSync } from 'esbuild';
const QUADROS = [4, 32.5, 71, 123.4], FF = achaFfmpeg(), url = f => pathToFileURL(`${TEMP}/${f}`).href; monta();
buildSync({ entryPoints: ['src/imagens.js'], bundle: true, format: 'esm', outfile: TEMP + '/imagens.js', logLevel: 'warning' });
fs.writeFileSync(TEMP + '/imagens.html', `<!DOCTYPE html><html lang="en"><meta charset="utf-8"><style>${fontes()}
body{margin:0}section{position:relative;width:1600px;box-sizing:border-box;background:radial-gradient(900px 620px at 50% 45%,#1f5a8f 0,#113658 50%,#0a1f38 100%)}
#previa{height:840px;padding:48px 44px;display:flex;justify-content:space-between}#previa img{width:363px;height:645px;border-radius:26px;outline:2px solid rgba(160,205,240,.28);box-shadow:0 18px 44px rgba(0,8,20,.5)}
#play{position:absolute;left:732px;top:500px;width:136px;height:136px;filter:drop-shadow(0 10px 24px rgba(0,8,20,.55))}#legenda{position:absolute;left:0;right:0;top:738px;text-align:center;color:#fff;font:700 42px/1.2 Montserrat;letter-spacing:-.5px}
#avisos{height:380px;padding:56px 80px;display:grid;grid-template-columns:700px 700px;gap:36px 40px}#avisos canvas{border-radius:12px;box-shadow:0 12px 30px rgba(0,8,20,.45)}
</style><section id="previa">${QUADROS.map((_, i) => `<img src="q${i}.png">`).join('')}<svg id="play" viewBox="0 0 140 140"><circle cx="70" cy="70" r="66" fill="#1477cc" stroke="#fff" stroke-width="7"/><path d="M56 42 L100 70 L56 98 Z" fill="#fff" stroke="#fff" stroke-width="8" stroke-linejoin="round"/></svg><div id="legenda"></div></section><section id="avisos"></section><script type="module" src="imagens.js"></script></html>`);
for (const l of linguas) {
  const v = await abre(url('previa.html') + '?lang=' + l, 1080, 1920, 9410); await v.ev(`document.querySelectorAll('.nota').forEach(e => e.style.display = 'none')`);
  for (const [i, t] of QUADROS.entries()) { await v.ev(`desenha(${t})`); fs.writeFileSync(`${TEMP}/q${i}.png`, await v.foto()); } await v.fechar();
  const p = await abre(url('imagens.html') + '?lang=' + l, 1600, 1220, 9410);
  for (const [nome, y, h] of [['preview', 0, 840], ['notifications', 840, 380]]) { // paleta de 256 cores: arquivo pequeno, texto nítido
    const destino = `${MIDIA}/${nome}.${TEXTOS[l].tag}.png`; fs.writeFileSync(TEMP + '/imagem.png', await p.foto({ format: 'png', clip: { x: 0, y, width: 1600, height: h, scale: 1 } }));
    await roda(FF, ['-y', '-v', 'error', '-i', TEMP + '/imagem.png', '-vf', 'split[a][b];[a]palettegen=stats_mode=full[p];[b][p]paletteuse=dither=sierra2_4a', '-map_metadata', '-1', '-frames:v', '1', destino]); console.log(destino, mb(destino));
  }
  await p.fechar();
}
process.exit();
