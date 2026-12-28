// Gera saida/how-to-install.<idioma>.mp4: desenha 3 partes ao mesmo tempo (ou só junta as prontas, com --junta) e põe a trilha.
import { linguas, arquivo, monta, achaFfmpeg, roda, mb, opcao, DUR, QPS, TEMP, SAIDA } from './ferramentas.mjs'; import fs from 'node:fs';
const FF = achaFfmpeg(), N = DUR * QPS, P = 3; monta();
for (const l of linguas) {
  const parte = i => `${l}${i}.mp4`, lista = `${TEMP}/${l}.txt`, destino = `${SAIDA}/${arquivo(l)}.mp4`;
  if (!opcao('junta')) await Promise.all(Array.from({ length: P }, (_, i) => roda(process.execPath, ['src/parte.mjs', l, String(9431 + i), String(N / P * i), String(N / P * (i + 1)), `${TEMP}/${parte(i)}`])));
  fs.writeFileSync(lista, Array.from({ length: P }, (_, i) => `file '${parte(i)}'`).join('\n'));
  await roda(FF, ['-y', '-v', 'error', '-f', 'concat', '-safe', '0', '-i', lista, '-i', 'assets/trilha.flac', '-map', '0:v', '-map', '1:a', '-map_metadata', '-1', '-af', 'loudnorm=I=-18:TP=-2:LRA=9,aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo', '-c:v', 'libx264', '-preset', 'medium', '-crf', '17', '-maxrate', '10M', '-bufsize', '20M', '-profile:v', 'high', '-pix_fmt', 'yuv420p', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-c:a', 'aac', '-b:a', '192k', '-movflags', '+faststart', '-t', String(DUR), destino]);
  console.log(destino, mb(destino));
}
