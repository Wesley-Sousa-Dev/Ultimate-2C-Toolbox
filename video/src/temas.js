// Capítulo dos temas: avisos com outras cores, as três camadas, o seletor de cores, o arquivo e a janela de importar.
import { T } from './textos.js';
import { K, AVISOS, txt, quebra, icone, rr, certo, bateria } from './telas.js';
const S = Math.sin, PI = Math.PI;
export const TEMAS = {
  steam: { a: K.panel, b: K.dark, t: K.text, l: K.line, r: 10, c: [K.blue, K.yellow, K.red, K.green] },
  oceano: { a: '#0B6E99', b: '#05324A', t: '#FFFFFF', l: '#3FB8DE', r: 12, c: ['#7DE2FF', '#FFD166', '#FF6B6B', '#7CFFCB'], mar: 1 },
  noite: { a: '#2B0D12', b: '#0D0607', t: '#F8ECEC', l: '#641220', r: 6, c: ['#E5383B', '#FF8C42', '#FF1F3D', '#FF6B6B'] },
  rosa: { a: '#FFF0F7', b: '#FFC2DD', t: '#5C1138', l: '#FF7AB6', r: 18, c: ['#E0116F', '#C2570A', '#C1121F', '#8E2DE2'] },
};
const papel = { ligou: 0, b25: 1, b10: 2, carga: 3 };

/* as três imagens do tema Oceano, em qualquer tamanho; o peixe pula a cada 2,4 s, como no programa */
export function mar(x, w, h) { const g = x.createLinearGradient(0, 0, 0, h); g.addColorStop(0, '#1593bf'); g.addColorStop(.55, '#0b6e99'); g.addColorStop(1, '#05324a'); x.fillStyle = g; x.fillRect(0, 0, w, h);
  x.save(); x.beginPath(); x.rect(0, 0, w, h); x.clip(); for (const [p, l, d, o] of [[.1, .07, .14, .3], [.27, .12, .1, .24], [.52, .06, -.05, .3], [.66, .13, -.12, .2], [.88, .07, -.16, .28]]) { const q = x.createLinearGradient(0, 0, 0, h); q.addColorStop(0, `rgba(150,235,255,${o})`); q.addColorStop(1, 'rgba(150,235,255,0)'); x.fillStyle = q; x.beginPath(); x.moveTo(w * p, 0); x.lineTo(w * (p + l), 0); x.lineTo(w * (p + l * 1.5 + d), h); x.lineTo(w * (p + d - l * .5), h); x.fill(); } x.restore(); }
export function ondas(x, w, h, t = 0) { for (const [b, a, f, v, o] of [[.62, .07, 7, 0, .16], [.74, .06, 9, 2, .2], [.86, .05, 11, 4, .26]]) { const y = i => h * (b + a * S(i * f + v + t * .5)); x.beginPath(); x.moveTo(0, h); for (let i = 0; i <= 80; i++) x.lineTo(w * i / 80, y(i / 80)); x.lineTo(w, h); x.fillStyle = `rgba(190,240,255,${o * .55})`; x.fill(); x.beginPath(); for (let i = 0; i <= 80; i++) x.lineTo(w * i / 80, y(i / 80)); x.strokeStyle = `rgba(225,250,255,${o * 2.2})`; x.lineWidth = h * .016; x.stroke(); } }
const nada = (x, cx, cy, s, a, cor, nad, k) => { x.save(); x.translate(cx, cy); x.rotate(a); x.scale(s, s); const d = k * .25; x.fillStyle = nad; x.beginPath(); x.moveTo(-.75, 0); x.lineTo(-1.45, -.6 + d); x.lineTo(-1.2, d); x.lineTo(-1.45, .6 + d); x.fill(); x.beginPath(); x.moveTo(-.2, -.4); x.lineTo(.1, -.85); x.lineTo(.4, -.35); x.fill();
  x.fillStyle = cor; x.beginPath(); x.ellipse(0, 0, 1, .5, 0, 0, 7); x.fill(); x.fillStyle = nad; x.beginPath(); x.ellipse(-.1, .12, .24, .14, .5, 0, 7); x.fill(); x.fillStyle = '#fff'; x.beginPath(); x.arc(.62, -.1, .12, 0, 7); x.fill(); x.fillStyle = '#141e28'; x.beginPath(); x.arc(.65, -.09, .06, 0, 7); x.fill(); x.restore(); };
export function peixes(x, w, h, t) { const e = Math.max(w / 600, h / 150), p = (t / 2.4 % 1 + 1) % 1, k = S(p * 8 * PI); x.save(); x.beginPath(); x.rect(0, 0, w, h); x.clip(); x.translate((w - 600 * e) / 2, (h - 150 * e) / 2); x.scale(e, e); x.lineWidth = 1.2;
  for (let i = 0; i < 16; i++) { const f = i * .618 % 1, q = (p + f) % 1, r = 1.6 + i * .7 % 3; x.beginPath(); x.arc(300 + i * 97 % 290 + 3 * S(q * 4 * PI), (1 - q) * 162 - 6, r, 0, 7); x.fillStyle = 'rgba(255,255,255,.14)'; x.fill(); x.strokeStyle = 'rgba(235,252,255,.75)'; x.stroke(); }
  nada(x, 560 - 8 * S(p * 2 * PI), 104 + 4 * S(p * 4 * PI), 13, .1, '#ffcd5a', '#faa032', k); if (p < .62) { const q = p / .62; nada(x, 330 + 170 * q, 175 - 155 * S(q * PI), 22, -Math.atan2(155 * PI * Math.cos(q * PI), 170), '#ff963c', '#ff6e28', k); } x.restore(); }

export const peixao = (x, cx, cy, s) => nada(x, cx, cy, s, -.15, '#ff8b3d', '#f26a1b', .3);

/** aviso com um tema: m é um nome de TEMAS ou um objeto igual aos de lá */
export function avisoTema(x, w, h, tema, id, t = 0) { const m = TEMAS[tema] ?? tema, u = h / 100, [pc, , raio] = AVISOS[id], cor = m.c[papel[id] ?? 0], g = x.createLinearGradient(0, 0, 0, h); g.addColorStop(0, m.a); g.addColorStop(1, m.b); x.fillStyle = g; x.fillRect(0, 0, w, h);
  if (m.mar) { mar(x, w, h); x.globalAlpha = .8; ondas(x, w, h, t); x.globalAlpha = .75; peixes(x, w, h, t); x.globalAlpha = 1; } x.fillStyle = cor; x.fillRect(0, 0, 8 * u, h); rr(x, u, u, w - 2 * u, h - 2 * u, m.r * u, null, m.l, 2 * u);
  if (m.mar) { x.shadowColor = 'rgba(0,30,50,.7)'; x.shadowBlur = 10 * u; } icone(x, 30 * u, 26 * u, 50 * u, cor); txt(x, T.avisos[id][0], 98 * u, 63 * u, 38 * u, m.t, 600); x.shadowColor = 'transparent'; bateria(x, w - 112 * u, 31 * u, 76 * u, 38 * u, pc, cor, raio, m.t, m.b); }

/* cores */
export const hsv = (h, s, v) => { const f = n => { const k = (n + h / 60) % 6; return Math.round(255 * (v - v * s * Math.max(0, Math.min(k, 4 - k, 1)))); }; return '#' + [5, 3, 1].map(n => f(n).toString(16).padStart(2, '0')).join('').toUpperCase(); };
export const temaDaCor = (h, s) => ({ a: hsv(h, s * .75, .3), b: hsv(h, s * .8, .11), t: '#F6F7FA', l: hsv(h, s * .8, .5), r: 14, c: [hsv(h, s, 1)] });
export const FOTO = [24, .76, 1]; // laranja do peixe
/** seletor de cores: matiz, saturação e brilho; devolve onde ficam as coisas, em px da placa */
export function seletor(x, w, h, [m, s, v], gotas) { x.fillStyle = K.dark; x.fillRect(0, 0, w, h); const q = { x: 48, y: 48, w: w - 96, h: 380 }, info = { q, faixa: 478, gotas: [w - 230, 570] }, cor = hsv(m, s, v); txt(x, '', 0, 0, 10);
  let g = x.createLinearGradient(q.x, 0, q.x + q.w, 0); g.addColorStop(0, '#fff'); g.addColorStop(1, hsv(m, 1, 1)); x.fillStyle = g; x.fillRect(q.x, q.y, q.w, q.h); g = x.createLinearGradient(0, q.y, 0, q.y + q.h); g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(1, '#000'); x.fillStyle = g; x.fillRect(q.x, q.y, q.w, q.h);
  info.ponto = [q.x + q.w * s, q.y + q.h * (1 - v)]; x.beginPath(); x.arc(...info.ponto, 16, 0, 7); x.strokeStyle = 'rgba(0,0,0,.5)'; x.lineWidth = 9; x.stroke(); x.strokeStyle = '#fff'; x.lineWidth = 5; x.stroke();
  g = x.createLinearGradient(q.x, 0, q.x + q.w, 0); for (let i = 0; i <= 6; i++) g.addColorStop(i / 6, hsv(i * 60 % 360, 1, 1)); rr(x, q.x, 460, q.w, 36, 10, g); info.matiz = [q.x + q.w * m / 360, 478]; rr(x, info.matiz[0] - 8, 450, 16, 56, 8, null, '#fff', 5);
  rr(x, 48, 530, 270, 80, 8, '#23262e', K.line, 2); txt(x, cor, 78, 583, 38, K.text, 500); rr(x, 342, 530, 170, 80, 8, cor); rr(x, w - 412, 530, 364, 80, 8, gotas ? K.blue : K.panel, gotas ? K.blue : K.line, 3); txt(x, T.temas.gotas, w - 230, 582, 32, gotas ? K.dark : K.text, 600, 'center'); return info; }

/* arquivo .zip e arquivo .exe */
export function ficheiro(x, w, h, tipo) { const zip = tipo === 'zip', g = x.createLinearGradient(0, 0, 0, h); g.addColorStop(0, zip ? '#ffe08a' : '#4a5563'); g.addColorStop(1, zip ? '#f5b942' : '#232a33'); x.fillStyle = g; x.fillRect(0, 0, w, h);
  if (zip) { for (let i = 0; i < 9; i++) rr(x, w / 2 - (i % 2 ? 0 : 26), 14 + i * 24, 26, 18, 4, '#8a5a10'); rr(x, w / 2 - 30, 226, 60, 60, 12, '#fff3cf', '#8a5a10', 6); } else { rr(x, w / 2 - 92, 70, 184, 140, 14, '#e8eef5'); rr(x, w / 2 - 92, 70, 184, 36, [14, 14, 0, 0], '#8fa3b8'); txt(x, '?', w / 2, 188, 78, '#c62f27', 800, 'center'); }
  txt(x, zip ? '.zip' : '.exe', w / 2, h - 46, 84, zip ? '#5b3a06' : '#fff', 800, 'center'); }

/** janela de importar, igual à do programa */
export function importar(x, w, h, t, press) { const I = T.temas.importar; x.fillStyle = K.dark; x.fillRect(0, 0, w, h); const lw = T.avisos.ligou[1] * 1.12; x.save(); x.translate((w - lw) / 2, 42); x.beginPath(); x.roundRect(0, 0, lw, 112, 14); x.clip(); avisoTema(x, lw, 112, 'oceano', 'ligou', t); x.restore();
  txt(x, I.nome, 48, 214, 38, K.text, 700); certo(x, 50, 252, 24, K.green); txt(x, I.confere, 90, 262, 27, K.muted); const y0 = 294; rr(x, 48, y0, w - 96, h - y0 - 134, 4, K.panel); x.fillStyle = K.yellow; x.fillRect(48, y0, 7, h - y0 - 134); let y = y0 + 54; txt(x, I.titulo, 82, y, 32, K.yellow, 700); y += 50; for (const d of I.dicas) y += quebra(x, '•  ' + d, 82, y, w - 168, 28.5, K.text) + 11;
  x.font = '600 29px "Segoe UI"'; const a = x.measureText(I.ok).width + 60, b = x.measureText(I.nao).width + 60; rr(x, w - 48 - a, h - 106, a, 70, 6, press ? '#a9dcfb' : K.blue); txt(x, I.ok, w - 48 - a / 2, h - 61, 29, K.dark, 700, 'center'); rr(x, w - 68 - a - b, h - 106, b, 70, 6, K.panel, K.line, 3); txt(x, I.nao, w - 68 - a - b / 2, h - 61, 29, K.text, 600, 'center'); return { ok: [w - 48 - a / 2, h - 71] }; }
