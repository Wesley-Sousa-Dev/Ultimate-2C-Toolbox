// O que os scripts têm em comum: idioma, montagem da página, ffmpeg e Edge.
import { spawn, spawnSync } from 'node:child_process'; import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
import { buildSync } from 'esbuild'; import { TEXTOS } from './textos.js';
process.chdir(path.join(path.dirname(fileURLToPath(import.meta.url)), '..')); // sempre a pasta video/
export const DUR = 128, QPS = 30, TEMP = 'temp', SAIDA = 'saida', MIDIA = '../docs/media';
for (const p of [TEMP, SAIDA, MIDIA]) fs.mkdirSync(p, { recursive: true });

/** Argumentos sem as opções, e os idiomas pedidos: --lang=en, --lang=pt ou, sem nada, os dois. */
export const args = process.argv.slice(2).filter(a => !a.startsWith('--')), opcao = n => process.argv.includes('--' + n);
const pedido = process.argv.find(a => a.startsWith('--lang='))?.slice(7);
if (pedido !== undefined && !TEXTOS[pedido]) { console.error(`Unknown language "${pedido}". Use --lang=en or --lang=pt.`); process.exit(1); }
export const linguas = pedido ? [pedido] : Object.keys(TEXTOS), arquivo = l => 'how-to-install.' + TEXTOS[l].tag;

export function achaFfmpeg() { // variável FFMPEG, depois o PATH, depois o pacote ffmpeg-static
  const serve = c => spawnSync(c, ['-version'], { stdio: 'ignore' }).status === 0;
  if (process.env.FFMPEG) { if (serve(process.env.FFMPEG)) return process.env.FFMPEG; console.error('The FFMPEG environment variable does not point to a working ffmpeg: ' + process.env.FFMPEG); process.exit(1); }
  const pacote = path.resolve('node_modules/ffmpeg-static/ffmpeg' + (process.platform === 'win32' ? '.exe' : ''));
  for (const c of ['ffmpeg', pacote]) if (serve(c)) return c;
  console.error('ffmpeg was not found. Install it (winget install ffmpeg), set FFMPEG to its full path, or run "npm rebuild ffmpeg-static" to download the npm copy.'); process.exit(1);
}
export function achaEdge() {
  const pastas = [process.env['ProgramFiles(x86)'], process.env.ProgramFiles].filter(Boolean).map(p => path.join(p, 'Microsoft/Edge/Application/msedge.exe'));
  const c = (process.env.EDGE ? [process.env.EDGE] : pastas).find(p => fs.existsSync(p)); if (c) return c;
  console.error('Microsoft Edge was not found. Set EDGE to the full path of msedge.exe.'); process.exit(1);
}
export const roda = (c, a) => new Promise((ok, ruim) => spawn(c, a, { stdio: 'inherit' }).on('error', ruim).on('close', k => k ? ruim(new Error(path.basename(c) + ' exited with ' + k)) : ok()));
export const mb = f => (fs.statSync(f).size / 1e6).toFixed(2) + ' MB';

/** Junta código e fontes: devolve { js, html } e deixa temp/previa.html, que serve à prévia e ao vídeo (?lang=en&t=12). */
export function monta() {
  const js = buildSync({ entryPoints: ['src/cena.js'], bundle: true, format: 'esm', minify: true, write: false, logLevel: 'warning' }).outputFiles[0].text.replaceAll('</script', '<\\/script');
  const html = fs.readFileSync('src/index.html', 'utf8').replace('/*FONTES*/', fontes);
  fs.writeFileSync(TEMP + '/cena.js', js); fs.writeFileSync(TEMP + '/previa.html', html); return { js, html };
}
export const fontes = () => [['montserrat', 600], ['montserrat', 700], ['figtree', 500], ['figtree', 600], ['figtree', 700]].map(([f, p]) => `@font-face{font-family:${f[0].toUpperCase() + f.slice(1)};font-weight:${p};src:url(data:font/woff2;base64,${fs.readFileSync(`node_modules/@fontsource/${f}/files/${f}-latin-${p}-normal.woff2`).toString('base64')}) format("woff2")}`).join('\n');
