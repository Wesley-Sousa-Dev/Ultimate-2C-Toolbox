// Gera ../docs/media/how-to-install.<idioma>.mp4 a partir do vídeo de saida/: menos de 10 MB, o limite para o GitHub tocar no navegador.
import { linguas, arquivo, achaFfmpeg, roda, mb, DUR, TEMP, SAIDA, MIDIA } from './ferramentas.mjs'; import fs from 'node:fs';
const FF = achaFfmpeg(), ALVO = 9.6e6, SOM = 128, video = Math.floor(ALVO * 8 / DUR / 1000 - SOM - 8); // kbit/s
for (const l of linguas) {
  const origem = `${SAIDA}/${arquivo(l)}.mp4`, destino = `${MIDIA}/${arquivo(l)}.mp4`, base = ['-y', '-v', 'error', '-i', origem, '-map_metadata', '-1', '-c:v', 'libx264', '-preset', 'slow', '-b:v', video + 'k', '-profile:v', 'high', '-pix_fmt', 'yuv420p', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-passlogfile', `${TEMP}/passe-${l}`];
  await roda(FF, [...base, '-pass', '1', '-an', '-f', 'null', '-']);
  await roda(FF, [...base, '-pass', '2', '-c:a', 'aac', '-b:a', SOM + 'k', '-movflags', '+faststart', destino]);
  console.log(destino, mb(destino)); if (fs.statSync(destino).size >= 1e7) throw new Error('over 10 MB');
}
