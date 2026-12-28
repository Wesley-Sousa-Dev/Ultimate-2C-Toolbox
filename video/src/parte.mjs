// node src/parte.mjs <idioma> <porta> <de> <até> <saída.mp4>: desenha uma parte do vídeo, quadro a quadro
import { abre } from './navegador.mjs'; import { achaFfmpeg, QPS, TEMP } from './ferramentas.mjs'; import { spawn } from 'node:child_process'; import { pathToFileURL } from 'node:url';
const [lingua, porta, de, ate, saida] = process.argv.slice(2);
const n = await abre(pathToFileURL(TEMP + '/previa.html').href + `?lang=${lingua}&t=${de / QPS}`, 1080, 1920, porta), t0 = Date.now();
const ff = spawn(achaFfmpeg(), ['-y', '-loglevel', 'error', '-f', 'image2pipe', '-framerate', String(QPS), '-c:v', 'mjpeg', '-i', '-', '-vf', 'scale=out_color_matrix=bt709:out_range=tv,format=yuv420p', '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '12', '-threads', '1', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-colorspace', 'bt709', '-video_track_timescale', '30000', saida], { stdio: ['pipe', 'inherit', 'inherit'] });
for (let f = +de; f < +ate; f++) { await n.ev(`desenha(${f / QPS})`); const b = await n.foto({ format: 'jpeg', quality: 97, optimizeForSpeed: true }); if (!ff.stdin.write(b)) await new Promise(r => ff.stdin.once('drain', r)); }
ff.stdin.end(); const c = await new Promise(r => ff.on('close', r)); console.log(saida, ate - de, 'frames', Math.round((Date.now() - t0) / 1000), 's'); await n.fechar(); process.exit(c || (n.erros.length ? 1 : 0));
