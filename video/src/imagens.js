// Página das imagens do README: faixa com 4 quadros do vídeo (#previa) e os avisos (#avisos).
import { aviso } from './telas.js'; import { T } from './textos.js';
document.querySelector('#legenda').textContent = T.imagem.legenda;
for (const id of ['ligou', 'b25', 'b10', 'carga']) { const c = document.createElement('canvas'); c.width = 700; c.height = 116; aviso(c.getContext('2d'), 700, 116, id); document.querySelector('#avisos').append(c); }
await Promise.all([document.fonts.ready, ...['700 34px Montserrat'].map(f => document.fonts.load(f)), ...[...document.images].map(i => i.decode())]); window.pronto = 1;
