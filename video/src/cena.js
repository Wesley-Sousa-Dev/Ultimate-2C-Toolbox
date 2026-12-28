// Linha do tempo do vídeo. desenha(t) é determinístico: o mesmo t dá sempre o mesmo quadro.
import * as THREE from 'three';
import * as O from './objetos.js';
import { K, AVISOS, aviso, larguraAviso, janela, telaAzul, area, bandeja, jogo, iconeApp } from './telas.js';
import { TEMAS, avisoTema, mar, ondas as marola, peixes, peixao, hsv, temaDaCor, FOTO, seletor, ficheiro, importar } from './temas.js';
import { T } from './textos.js';
export const DUR = 160, FI = 32; // FI: o final começa em 121 + FI
const $ = s => document.querySelector(s), cl = (x, a = 0, b = 1) => Math.min(b, Math.max(a, x)), PI = Math.PI, S = Math.sin;
const suave = x => { x = cl(x); return x * x * x * (x * (6 * x - 15) + 10); }, sai = x => 1 - (1 - cl(x)) ** 4, entra = x => cl(x) ** 3, mola = x => { x = cl(x); return x === 0 ? 0 : x === 1 ? 1 : 1 + 2.2 * (x - 1) ** 3 + 1.2 * (x - 1) ** 2; };
const r = (t, a, d = .5, e = suave) => e((t - a) / d), entre = (t, a, b, d = .35) => Math.min(r(t, a, d), 1 - r(t, b - d, d));
/** pose: começa em base; cada passo [início, duração, destino, curva] leva os campos citados ao destino */
const pose = (t, base, passos) => { const p = { ...base }; for (const [a, d, q, e = suave] of passos) { if (t < a) continue; const k = e((t - a) / d); for (const c in q) { p[c] ??= c === 'e' ? 1 : 0; p[c] += (q[c] - p[c]) * k; } } return p; };

await Promise.all(['600 20px Montserrat', '700 20px Montserrat', '500 20px Figtree', '600 20px Figtree', '700 20px Figtree'].map(f => document.fonts.load(f)));
const rend = new THREE.WebGLRenderer({ antialias: true, alpha: true, preserveDrawingBuffer: true, powerPreference: 'high-performance' }); rend.setPixelRatio(window.QUALIDADE ?? 1); rend.setSize(1080, 1920); $('#tela').append(rend.domElement);
rend.toneMapping = THREE.NeutralToneMapping; rend.shadowMap.enabled = true; rend.shadowMap.type = THREE.PCFShadowMap;
const cena = new THREE.Scene(), FOV = 26, Z = 9.6 / Math.tan(FOV / 2 * PI / 180), cam = new THREE.PerspectiveCamera(FOV, 1080 / 1920, 4, 120); cam.position.z = Z; // em z = 0, 1 unidade = 100 px
cena.environment = O.estudio(rend); cena.environmentIntensity = .72;
const luz = new THREE.DirectionalLight('#ffffff', 2.1); luz.position.set(-9, 20, 18); luz.castShadow = true; luz.shadow.mapSize.set(2048, 2048); Object.assign(luz.shadow.camera, { left: -13, right: 13, top: 13, bottom: -13, near: 1, far: 70 }); luz.shadow.bias = -.0008; luz.shadow.normalBias = .035; luz.shadow.radius = 5; cena.add(luz);

/** nó: suporte em px do quadro + giro + sombra que não gira */
function no(obj, somb, prof = -2.6) { const s = new THREE.Group(), g = new THREE.Group(); g.add(obj); s.add(g); if (somb) { somb.position.set(.25, -.75, prof); s.add(somb); } cena.add(s); s.visible = false;
  return { s, g, obj, poe({ x = 540, y = 960, z = 0, e = 1, rx = 0, ry = 0, rz = 0 }, vis = true) { s.visible = vis && e > .002; s.position.set((x - 540) / 100, (960 - y) / 100, z); s.scale.setScalar(Math.max(e, .001)); g.rotation.set(rx, ry, rz); if (somb) { somb.scale.set(Math.max(.3, Math.abs(Math.cos(ry))), Math.max(.3, Math.abs(Math.cos(rx))), 1); somb.rotation.z = rz; } }, some() { s.visible = false; } }; }
const v3 = new THREE.Vector3(), ponto = (g, p) => { v3.copy(p); g.updateWorldMatrix(true, false); g.localToWorld(v3); v3.project(cam); return [(v3.x + 1) * 540, (1 - v3.y) * 960]; };

/* ---- objetos ---- */
const pad = O.controle(), nPad = no(pad, O.sombra(12, 7, 1, .9, O.contornoControle), -4.2);
const fio = new THREE.Group(), fioC = O.cabo([[0, 5.2, -.72], [0, 5.9, -1], [0, 6.9, -2.6], [.4, 9, -4.4], [.8, 14, -5], [.8, 34, -5]], .15), pgC = O.plugue(); pgC.rotation.x = PI / 2; pgC.position.set(0, 4.75, -.72); fio.add(fioC, pgC); pad.add(fio);
const gotas = Array.from({ length: 9 }, () => { const m = new THREE.Mesh(new THREE.SphereGeometry(.2, 16, 12), new THREE.MeshBasicMaterial({ color: '#45c4ff', toneMapped: false })); fio.add(m); return m; });
const dgl = O.dongle(), nDgl = no(dgl, O.sombra(2.2, .8, .2, .4), -1.4);
const placa = (w, h, o) => { const p = O.placa(w, h, o); return no(p, O.sombra(w, h, .4, .75), -1.6); };
const jan = placa(9.7, 7.3), cur = O.cursor(); jan.obj.add(cur); cur.position.z = .35;
const janB = placa(9.7, 5.5), janC = placa(9.7, 9.2);
const mon = no(O.monitor(), O.sombra(9.8, 5.6, .3, .8), -2.4);
const icn = placa(4.2, 4.2, { r: .9, esp: .5, cor: '#1b2b3d' }); icn.obj.userData.pinta('i', (x, w, h) => { const g = x.createLinearGradient(0, 0, 0, h); g.addColorStop(0, '#2b4d6c'); g.addColorStop(1, '#141a22'); x.fillStyle = g; x.fillRect(0, 0, w, h); iconeApp(x, 0, 0, w); });
const av = {}; for (const id in AVISOS) { const w = larguraAviso(id) / 100 * 1.6; av[id] = placa(w, 1.6, { r: .14, esp: .26, cor: '#24384c' }); av[id].obj.userData.pinta('a', (x, W, H) => aviso(x, W, H, id)); }
const tecla = (s, w) => { const g = new THREE.Group(), p = O.placa(w, 1.5, { r: .28, esp: .7, cor: '#dfe7f0', brilho: .5 }); p.userData.pinta('t', (x, W, H) => { const q = x.createLinearGradient(0, 0, 0, H); q.addColorStop(0, '#fff'); q.addColorStop(1, '#eaf0f6'); x.fillStyle = q; x.fillRect(0, 0, W, H); x.font = '700 50px Figtree'; x.fillStyle = '#0f2b49'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(s, W / 2, H / 2 + 3); }); g.add(p); return no(g, O.sombra(w, 1.5, .28, .4), -1); };
const kShift = tecla('Shift', 2.7), kTab = tecla('Tab', 2.2);

/* mesa: notebook, dongle e controle ligados de verdade */
const mesa = new THREE.Group(); cena.add(mesa); const note = O.notebook(), pad2 = O.controle(), dgl2 = O.dongle(); mesa.add(note, pad2, dgl2);
const PZ = 7.7, PX = 2.7, PE = .56; pad2.scale.setScalar(PE); pad2.rotation.x = -PI / 2 + .08; const USBz = PZ - 4.2 * PE;
for (const [w, h, x, z, f] of [[8, 5.6, 0, .1], [7.2, 5.2, PX, PZ, 1]]) { const s = f ? O.sombra(12 * PE, 7 * PE, 1, .5, x => { x.scale(PE, PE); O.contornoControle(x); }) : O.sombra(w, h, .3, .5); s.rotation.x = -PI / 2; s.position.set(x, .01, z); s.material.opacity = .5; mesa.add(s); s.userData.f = f; if (f) mesa.userData.sp = s; }
const fio2 = O.cabo([[4.75, .22, .55], [6, .3, .6], [7, .4, 1.5], [6.6, .4, 2.9], [4.4, .3, 3.05], [3, .7, 3.6], [PX, 1.42, USBz - .95]], .1), pA = O.plugue(false), pC = O.plugue(); pA.rotation.y = -PI / 2; pA.scale.setScalar(.85); pC.scale.setScalar(.62); mesa.add(fio2, pA, pC);

/* temas: um aviso de cada, as três camadas soltas, seletor de cores, foto, arquivos e janela de importar */
const LA = larguraAviso('ligou') / 100 * 1.6, tm = {}; for (const id of ['steam', 'oceano', 'noite', 'rosa', 'meu']) tm[id] = placa(LA, 1.6, { r: (TEMAS[id]?.r ?? 14) / 100 * 1.6, esp: .26, cor: TEMAS[id]?.b ?? '#24384c', brilho: .6 });
const jCor = placa(9.7, 6.6), foto = placa(4.4, 2.5, { r: .16, cor: '#ffffff', brilho: .5 }), zip = placa(3.6, 4.4, { r: .3, esp: .4, cor: '#c98d1f' }), exe = placa(3.6, 4.4, { r: .3, esp: .4, cor: '#2a323c' }), jImp = placa(9.7, 6.7);
const camadas = new THREE.Group(); cena.add(camadas); const CW = 8.8, CH = 2.2, folhas = [mar, marola, peixes].map((f, i) => { const c = O.tela2d(1320, 330), x = c.getContext('2d'), tx = O.textura(c), m = new THREE.Mesh(new THREE.PlaneGeometry(CW, CH), new THREE.MeshBasicMaterial({ map: tx, transparent: true, depthWrite: false, toneMapped: false })); m.renderOrder = i; camadas.add(m); return { m, pinta(t, vidro) { x.setTransform(1, 0, 0, 1, 0, 0); x.clearRect(0, 0, 1320, 330); x.save(); x.beginPath(); x.roundRect(4, 4, 1312, 322, 26); x.clip(); if (i) { x.fillStyle = `rgba(14,86,124,${.62 * vidro})`; x.fillRect(0, 0, 1320, 330); } f(x, 1320, 330, t); x.restore(); x.beginPath(); x.roundRect(4, 4, 1312, 322, 26); x.strokeStyle = i ? 'rgba(40,140,190,.9)' : 'rgba(255,255,255,.7)'; x.lineWidth = 6; x.stroke(); tx.needsUpdate = true; } }; });
const pintaTema = (no, tema, id, t) => no.obj.userData.pinta(id + t, (x, w, h) => avisoTema(x, w, h, tema, id, t));

function temas(t, rot, bal) {
  if (t < 126) ['steam', 'oceano', 'noite', 'rosa'].forEach((id, i) => { const a = 121 + i * .22, l = i % 2 ? 1 : -1, p = pose(t, { x: 540 + l * 1300, y: 690 + i * 285, ry: l * 2.6, rx: .2, e: 1.02 }, [[a, 1.2, { x: 540, ry: l * -.16, rx: .06 }, sai], [a + 1.2, 3.2, { ry: l * .12 }], [125 + i * .07, .7, id === 'steam' ? { y: 640, ry: 0, e: 1 } : { x: 540 - l * 1300, ry: l * 1.6 }, entra]]); p.y += S(t * 1.6 + i) * 9; if (id === 'steam' && t > 125.7) return; tm[id].poe(p); pintaTema(tm[id], id, 'ligou', id === 'oceano' ? t : 0); });
  if (t > 125.6 && t < 131.6) { // cor: arrasta no quadro, muda o matiz e depois pega o laranja do peixe
    const pega = t > 129.75, c = pega ? FOTO : [204 + 126 * r(t, 127.9, .8), .57 + .36 * r(t, 126.9, .7), .96 + .04 * r(t, 126.9, .7)], some = [130.95, .6];
    tm.meu.poe(pose(t, { x: 540, y: 640, e: 1, ry: 0, z: .4 }, [[pega ? 129.75 : 999, .5, { ry: 0 }], [...some, { y: -400, rx: -1 }, entra]])); const m = temaDaCor(c[0], c[1]); m.c = [hsv(...c)]; pintaTema(tm.meu, m, 'ligou', m.c[0]);
    jCor.poe(pose(t, { x: 1700, y: 1120, ry: 1.3, e: 1 }, [[125.7, .9, { x: 540, ry: 0 }, sai], [...some, { x: -800, ry: -1.3 }, entra]])); jCor.obj.userData.pinta('c' + c + (t > 129), (x, w, h) => seletor(x, w, h, c, t > 129)); const f = jCor.obj.userData.info;
    foto.poe(pose(t, { x: 760, y: 2300, rz: .3, e: 1 }, [[128.3, .8, { y: 1640, rz: -.05 }, sai], [...some, { y: 2300 }, entra]])); foto.obj.userData.pinta('f', (x, w, h) => { x.fillStyle = '#fff'; x.fillRect(0, 0, w, h); x.save(); x.beginPath(); x.rect(12, 12, w - 24, h - 24); x.clip(); x.translate(12, 12); mar(x, w - 24, h - 24); marola(x, w - 24, h - 24); peixao(x, 200, 118, 88); x.restore(); });
    const arr = t < 127.8 ? f.ponto : f.matiz; if (t < 128.8) { aponta(t, jCor, t < 126.7 ? [700, 560] : arr, t < 126.8 ? [[126.75, f.ponto]] : [], r(t, 126.2, .3)); if (t > 127.6 && t < 127.95) { const k = r(t, 127.6, .3), a = f.ponto, b = f.matiz; aponta(t, jCor, [a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k], []); } }
    else aponta(t, jCor, f.matiz, [[129, f.gotas], [129.75, [742, 772]]], 1 - r(t, 130.5, .3));
  }
  if (t > 130.9 && t < 138.2) { // três camadas que viram um aviso
    const junta = r(t, 135.2, .9), vira = r(t, 135.9, .35); camadas.visible = vira < 1; if (camadas.visible) { const g = pose(t, { x: 0, y: -14, rx: -.3, ry: .8, e: 1 }, [[131, 1.2, { y: -1.75, x: .1, ry: .5, rx: -.3 }, sai], [132.2, 3, { ry: .34 }], [135.1, .9, { ry: 0, rx: 0, y: -.6, e: LA / CW }]]); camadas.position.set(g.x, g.y, 0); camadas.rotation.set(g.rx * -1, g.ry * -1, 0); camadas.scale.setScalar(g.e);
      folhas.forEach((q, i) => { const e = r(t, 131.2 + i * .5, .8, sai) * (1 - junta), k = r(t, 131.1 + i * .5, .5); q.pinta(t, 1 - junta); q.m.position.set(0, (i - 1) * 3 * e, (i - 1) * 1.6 * e + i * .02); q.m.material.opacity = k * (1 - vira) * (i ? 1 - .2 * junta : 1); const [x, y] = ponto(q.m, new THREE.Vector3(-CW / 2 + 1.2, CH / 2, 0)); rot('c' + i, x, y - 8, Math.min(r(t, 131.6 + i * .5, .4, mola), 1 - r(t, 134.9, .3))); }); }
    if (vira > 0) { const p = pose(t, { x: 540, y: 1020, e: 1, z: .1, ry: 0 }, [[135.9, .2, { e: 1.1 }], [136.1, .5, { e: 1.04 }], [136.4, 1, { ry: .16 }], [137.6, .6, { y: 2300, rx: .8 }, entra]]); tm.oceano.poe(p); tm.oceano.s.scale.multiplyScalar(.001 + .999 * Math.min(1, vira * 1.6)); pintaTema(tm.oceano, 'oceano', 'ligou', t); }
  }
  if (t > 137.8 && t < 142.9) { // no jogo, um visual para cada aviso
    mon.poe(pose(t, { x: 540, y: 2600, ry: -1.4, e: 1 }, [[137.9, 1.1, { y: 870, ry: -.16 }, sai], [139, 3.2, { ry: .14 }], [142.1, .7, { x: -900, ry: -1.4 }, entra]])); const L = [['oceano', 'ligou', 138.8], ['rosa', 'carga', 140], ['noite', 'b10', 141.1]], i = L.findLastIndex(q => t > q[2]), a = L[Math.max(i, 0)], fim = L[i + 1]?.[2] ?? 142.3;
    mon.obj.userData.pinta('t' + t, (x, w, h) => jogo(x, w, h, t - 63, { av: i < 0 ? null : a[1], avK: i < 0 ? 0 : entre(t, a[2], fim, .2), pinta: (x, W, H, id) => avisoTema(x, W, H, a[0], id, t) }));
    if (i >= 0) { const n = tm[a[0]]; n.poe(pose(t, { x: 880, y: 640, z: .3, e: .3, ry: .9 }, [[a[2], .65, { x: 540, y: 1430, z: .6, e: 1.06, ry: 0 }, sai], [fim - .3, .3, { y: 1700, rx: 1.2, e: .25 }, entra]])); pintaTema(n, a[0], a[1], t); }
  }
  if (t > 142.2 && t < 153.2) { // o tema vira um .zip; depois, a janela de importar e o arquivo errado
    zip.poe(pose(t, { x: 540, y: 2400, e: 1.35, ry: -2.4, rx: .1 }, [[142.4, 1, { y: 1240, ry: -.25 }, sai], [143.9, .15, { e: 1.45 }], [144.05, .3, { e: 1.35 }], [144.4, 1.4, { ry: .3 }], [145.6, .7, { x: 290, y: 1590, e: .74, ry: -.1 }], [152.5, .6, { y: 2400 }, entra]])); zip.obj.userData.pinta('z', (x, w, h) => ficheiro(x, w, h, 'zip'));
    if (t < 144.1) ['oceano', 'noite', 'rosa'].forEach((id, i) => { const a = 142.5 + i * .22; tm[id].poe(pose(t, { x: 540 + (i - 1) * 700, y: 560, e: .5, ry: (i - 1) * .8, z: 1.5 }, [[a, .6, { x: 540 + (i - 1) * 260, y: 700, ry: 0 }, sai], [a + .62, .5, { x: 540, y: 1180, e: .02, rx: 1.2 }, entra]]), t > a); pintaTema(tm[id], id, 'ligou', id === 'oceano' ? t : 0); });
    if (t > 145.9) { const ok = t > 151.1; jImp.poe(pose(t, { x: 1700, y: 860, ry: 1.3, e: .98 }, [[146, .9, { x: 540, ry: 0 }, sai], [152.4, .7, { x: -800, ry: -1.3 }, entra]])); jImp.obj.userData.pinta('i' + t, (x, w, h) => importar(x, w, h, t, t > 151.1 && t < 151.35)); aponta(t, jImp, [700, 690], [[151.1, jImp.obj.userData.info.ok]], Math.min(r(t, 150, .3), 1 - r(t, 151.6, .3)));
      const nega = r(t, 148.4, .3), treme = nega * (1 - r(t, 148.5, .7)) * S(t * 60) * 14; exe.poe(pose(t, { x: 1500, y: 1590, e: .74, ry: 1.6 }, [[147.4, .9, { x: 790, ry: .1 }, sai], [152.5, .6, { y: 2400 }, entra]])); exe.s.position.x += treme / 100; exe.obj.userData.pinta('e' + nega.toFixed(2), (x, w, h) => { ficheiro(x, w, h, 'exe'); x.fillStyle = `rgba(216,53,42,${.34 * nega})`; x.fillRect(0, 0, w, h); if (nega > 0) { x.strokeStyle = '#ff4a3d'; x.lineCap = 'round'; x.lineWidth = 34; x.beginPath(); x.moveTo(60, 70); x.lineTo(60 + (w - 120) * nega, 70 + (h - 140) * nega); x.moveTo(w - 60, 70); x.lineTo(w - 60 - (w - 120) * nega, 70 + (h - 140) * nega); x.stroke(); } });
      const s = 1 - r(t, 152.4, .3); rot('sim', 290, 1812, Math.min(r(t, 146.8, .4, mola), s)); rot('nao', 790, 1812, Math.min(r(t, 148.4, .4, mola), s)); }
  }
}

/* ---- textos ---- */
const CAP = [[6, 18], [18, 26], [26, 54], [54, 64], [64, 87], [87, 120.9], [120.9, 153]].map(([a, b], i) => [a, b, i + 1, T.capitulos[i]]);
/* [início, fim, frase em textos.js, 'e' = fundo escuro] */
const TT = [
  [.4, 5.6, 'abertura', 'e'],
  [6.3, 10.6, 'dongle'],
  [10.8, 14.9, 'cabo'],
  [15.1, 17.8, 'osDois'],
  [18.2, 20.4, 'abrir'],
  [20.6, 25.8, 'telaAzul'],
  [26.2, 29.4, 'avancar'],
  [29.6, 33.4, 'confere'],
  [33.6, 37.8, 'backup'],
  [38, 41.3, 'permitir'],
  [41.5, 44.8, 'gravando'],
  [45, 47.3, 'permitirDongle'],
  [47.5, 49.8, 'gravandoDongle'],
  [50, 53.8, 'tudoPronto'],
  [54.2, 57, 'tirarCabo'],
  [57.2, 60.6, 'chave'],
  [60.8, 63.8, 'home'],
  [64.2, 66.8, 'ligou'],
  [67, 69.3, 'b50'],
  [69.5, 71.8, 'b25'],
  [72, 74.3, 'b10'],
  [74.5, 76.8, 'carga'],
  [77, 79.8, 'saiu'],
  [80.2, 86.8, 'steam'],
  [87.2, 90.6, 'icone'],
  [90.8, 94.8, 'posicao'],
  [95.2, 98.8, 'l4r4'],
  [99, 102.8, 'escolher'],
  [103, 105.6, 'segurar'],
  [105.8, 108.3, 'quadrado'],
  [108.5, 112.8, 'testar'],
  [113, 116.8, 'turbo'],
  [117, 120.7, 'turboAuto'],
  [121.2, 125.4, 'temas'],
  [125.6, 130.8, 'cores'],
  [131, 137.8, 'camadas'],
  [138, 142.2, 'testeTela'],
  [142.4, 146, 'compartilhar'],
  [146.2, 152.6, 'cuidado'],
  [121.5 + FI, 128.5 + FI, 'fim', 'e'],
].map(([a, b, frase, c]) => { const [l, s] = T.frases[frase]; const e = document.createElement('div'); e.className = 'tt ' + (c || ''); e.innerHTML = l.map(x => `<div class="l"><span>${x}</span></div>`).join('') + (s ? `<p>${s}</p>` : ''); $('#textos').append(e); return { a, b, e, l: [...e.querySelectorAll('.l>span')], p: e.querySelector('p') }; });
const chapa = document.createElement('div'); chapa.id = 'chapa'; chapa.innerHTML = '<svg viewBox="0 0 96 96"><circle cx="48" cy="48" r="41" fill="none" stroke="#cfdeec" stroke-width="9"/><circle class="arco" cx="48" cy="48" r="41" fill="none" stroke="#1477cc" stroke-width="9" stroke-linecap="round" transform="rotate(-90 48 48)" stroke-dasharray="257.6"/><text x="48" y="60" text-anchor="middle" font-family="Montserrat" font-weight="700" font-size="35" fill="#0f2b49"></text></svg><div><b></b><i></i></div>'; $('#textos').append(chapa);
const pil = {}; const pilula = (id, s, c = '') => { const e = document.createElement('div'); e.className = 'pil ' + c; e.textContent = s; $('#textos').append(e); pil[id] = { e, w: 0 }; }; const rotulo = (id, x, y, k) => { const p = pil[id]; if (k <= .01) { p.e.style.visibility = 'hidden'; return; } p.w ||= p.e.offsetWidth; p.e.style.visibility = 'visible'; p.e.style.opacity = cl(k); const lx = cl(x - p.w / 2, 24, 1056 - p.w); p.e.style.transform = `translate(${lx}px,${y - 30}px) scale(${.8 + .2 * k})`; };
[['dg', T.dongle], ['cb', T.cabo], ['L1', 'L1', 'br'], ['R1', 'R1', 'br'], ['L4', 'L4', 'vd'], ['R4', 'R4', 'vd'], ['pc', ''], ['pd', ''], ['ou', T.ouHome], ['rp', ''], ['cv', ''], ['c0', T.temas.camadas[0], 'az'], ['c1', T.temas.camadas[1], 'az'], ['c2', T.temas.camadas[2], 'az'], ['sim', T.temas.sim, 'vd'], ['nao', T.temas.nao, 'vm']].forEach(a => pilula(...a));
const escreve = (id, s, c = '') => { const p = pil[id]; if (p.s === s + c) return; p.s = s + c; p.e.textContent = s; p.e.className = 'pil ' + c; p.w = 0; };
const FIM = [['#7fd13b', 'M8 26 L20 38 L42 13', T.fim[0]], ['#7fd13b', 'M8 26 L20 38 L42 13', T.fim[1]], ['#7fd0ff', 'M40 25 A15 15 0 1 1 33 12 M33 4 V13 H24', T.fim[2]], ['#f5c542', 'M25 8 V30 M25 40 V41', T.fim[3]]].map(([c, d, s], i) => { const e = document.createElement('div'); e.className = 'fim'; e.innerHTML = `<svg viewBox="0 0 50 50"><path d="${d}" fill="none" stroke="${c}" stroke-width="7" stroke-linecap="round" stroke-linejoin="round"/></svg><span>${s}</span>`; e.style.top = [1300, 1390, 1480, 1616][i] + 'px'; $('#textos').append(e); return e; });
const nota = (html, y) => { const e = document.createElement('div'); e.className = 'nota'; e.innerHTML = html; e.style.top = y + 'px'; $('#textos').append(e); return e; }, notaInicio = nota(T.semVinculo, 1800), notaFim = nota(T.credito + '<br>' + T.semVinculo, 1768);
const ondas = Array.from({ length: 4 }, () => { const c = document.createElementNS('http://www.w3.org/2000/svg', 'circle'); c.setAttribute('fill', 'none'); $('#ondas').append(c); return c; });

/* ---- cursor dentro da janela: cliques = [[tempo, [x, y]], …] em px da tela da placa ---- */
function aponta(t, no, ini, cliques, vis = 1) { const { w, h } = no.obj.userData; if (cur.parent !== no.obj) no.obj.add(cur); let [x, y] = ini, hit = 9; for (const [q, p] of cliques) { if (!p) continue; const k = r(t, q - .8, .7); x += (p[0] - x) * k; y += (p[1] - y) * k; if (t >= q) hit = t - q; } cur.visible = vis > .01; cur.position.set(x / 100 - w / 2, h / 2 - y / 100, .35 - (hit < .16 ? .2 : 0)); const { s, a } = cur.userData; s.scale.setScalar((hit < .16 ? .86 : 1) * vis); a.visible = hit < .5; a.scale.setScalar(.4 + 1.5 * sai(hit / .5)); a.material.opacity = 1 - cl(hit / .5); }
const mostraAviso = (id, t, a, b, alvo, de = { x: 880, y: 640, e: .3, z: .3, ry: 0 }) => { const n = av[id]; if (t < a || t > b) return n.some(); n.poe(pose(t, { rx: 0, rz: 0, ry: 0, z: 0, ...de }, [[a, .75, { ry: .9, rx: -.25 }, x => Math.sin(cl(x) * PI) * .5], [a, .75, { ...alvo, ry: alvo.ry ?? 0, rx: 0 }, sai], [b - .45, .45, { y: alvo.y + 260, rx: 1.2, e: .25 }, entra]])); };

/* páginas do instalador: [início, conteúdo(t), clique] */
const OK = (t, a) => t >= a, I = T.inst, cab = ([etapa, nome]) => ({ etapa, nome });
const PG = [
  [26, t => ({ ...cab(I.inicio), itens: I.lista.map((s, i) => ({ t: s, tam: 30, esp: 6 })), botoes: [[I.avancar, 1]] }), 29.1],
  [29.4, t => ({ ...cab(I.conectar), itens: [{ t: I.passos[0], esp: 4 }, { t: I.passos[1], esp: 4 }, { t: I.passos[2], esp: 26 }, OK(t, 30.7) ? { t: I.achouC, cor: K.green, ok: 1 } : { t: I.procuraC, cor: K.muted }, OK(t, 31.4) ? { t: I.achouD, cor: K.green, ok: 1 } : { t: I.procuraD, cor: K.muted }], botoes: [[I.voltar], [I.avancar, OK(t, 31.4)]] }), 33.1],
  [33.4, t => ({ ...cab(I.backup), itens: [{ t: I.simula, esp: 30 }, { t: t < 35.6 ? I.leitura1 : I.leitura2, cor: K.blue, esp: 18 }], barra: cl((t - 33.8) / 3.7), pe: 1 })],
  [37.8, t => ({ ...cab(I.pedeC), itens: [{ t: I.feito, cor: K.green, ok: 1 }, { t: I.mudaC }, { t: I.garantia, tam: 32, peso: 600, cor: K.yellow }, { t: I.falha, tam: 26, cor: K.muted }], botoes: [[I.cancelar], [I.permiteC, 1]] }), 41],
  [41.3, t => ({ ...cab(I.gravaC), itens: [{ t: I.gravando, cor: K.blue, esp: 18 }], barra: cl((t - 41.6) / 3), pe: 1 })],
  [44.8, t => ({ ...cab(I.pedeD), itens: [{ t: I.feito, cor: K.green, ok: 1 }, { t: I.mudaD }], botoes: [[I.cancelar], [I.permiteD, 1]] }), 47],
  [47.3, t => ({ ...cab(I.gravaD), itens: [{ t: I.gravando, cor: K.blue, esp: 18 }], barra: cl((t - 47.5) / 2), pe: 1 })],
  [49.8, t => ({ ...cab(I.pronto), itens: [{ t: I.instalado, cor: K.green, ok: 1 }, { t: I.ambos, cor: K.green, ok: 1 }, { t: I.agora, op: r(t, 51, .4) }], botoes: [[I.concluir, 1]] }), 53.2]];
const L4P = [
  [98.8, t => ({ livre: 1, nome: T.l4.qual, itens: [{ botao: 'L4', on: t > 99.9 }, { botao: 'R4' }] }), 100],
  [100.2, t => ({ livre: 1, nome: T.l4.oQue, itens: T.l4.opcoes.map((s, i) => ({ botao: s, on: !i && t > 101.1 })) }), 101.2],
  [101.4, t => ({ livre: 1, nome: T.l4.escolha, itens: [{ grade: ['A', 'B', 'X', 'Y', 'LB', 'RB', 'LT', 'RT'], on: t > 102.3 ? 1 : -1 }] }), 102.4],
  [102.8, t => ({ livre: 1, nome: T.l4.teste, itens: [{ t: t < 110.6 ? T.l4.segure : T.l4.solte, cor: K.blue, tam: 58, peso: 700, esp: 40 }, { t: T.l4.recebido, op: t > 110.1 ? 1 : 0, tam: 44 }] })],
  [111.4, t => ({ livre: 1, nome: T.l4.confirmado, itens: [{ t: 'L4: B', cor: K.green, ok: 1, tam: 58, peso: 700, esp: 40 }, { t: T.l4.igual, tam: 42 }] })]];
function paginas(lista, t, no, ini, vis) { let i = lista.length - 1; while (i && lista[i][0] > t) i--; const [a, f, clique] = lista[i], d = f(t); d.press = clique && t > clique && t < clique + .25 ? 1 : 0; no.obj.userData.pinta(i + JSON.stringify(d), (x, w, h) => { const q = janela(x, w, h, d); if (d.pe) { x.fillStyle = '#2b2a1c'; x.beginPath(); x.roundRect(48, h - 136, w - 96, 92, 8); x.fill(); x.font = '600 29px "Segoe UI"'; x.fillStyle = K.yellow; x.textAlign = 'left'; x.fillText(I.naoTire, 76, h - 80); } return q; });
  const inf = no.obj.userData.info, alvo = lista === PG ? inf.botoes?.at(-1) : inf.itens?.[i === 2 ? 1 : 0]; aponta(t, no, ini, clique ? [[clique, alvo]] : [], clique ? Math.min(vis, r(t, clique - 1.3, .3), 1 - r(t, clique + .35, .2)) : 0); }

/* ---- quadro ---- */
const TODOS = [...Object.values(tm), jCor, foto, zip, exe, jImp, nPad, nDgl, jan, janB, janC, mon, icn, kShift, kTab, ...Object.values(av)];
export function desenha(t) {
  TODOS.forEach(n => n.some()); mesa.visible = false; camadas.visible = false; cur.visible = false; for (const k in pil) pil[k].k = 0; fio.visible = false; gotas.forEach(g => g.visible = false); ondas.forEach(o => o.setAttribute('opacity', 0));
  const rot = (id, x, y, k) => { pil[id].k = 1; rotulo(id, x, y, k); }, bal = Math.sin(t * 1.3), teclas = {}, luzes = {};
  // fundo escuro na abertura e no fim, com cortina
  const c1 = r(t, 5.45, .8), c2 = r(t, 120.55 + FI, .8), esc = $('#escuro'), ris = $('#risco'); const corta = t < 60 ? (1 - c1) * 1920 : c2 * 1920; esc.style.clipPath = t < 60 ? `inset(0 0 ${1920 - corta}px 0)` : `inset(${1920 - corta}px 0 0 0)`; const meio = t < 60 ? c1 : c2; ris.style.opacity = meio > 0 && meio < 1 ? 1 : 0; ris.style.transform = `translateY(${t < 60 ? corta : 1920 - corta}px)`;
  const aneis = (x, y, k, cor, f = 1) => ondas.forEach((o, i) => { const q = ((t * .35 * f + i / 4) % 1); o.setAttribute('cx', x); o.setAttribute('cy', y); o.setAttribute('r', 180 + q * 380); o.setAttribute('stroke', cor); o.setAttribute('stroke-width', 5 * (1 - q) + 1); o.setAttribute('opacity', k * Math.sin(q * PI) * .5); });

  if (t < 6.4) { // abertura
    aneis(540, 1090, r(t, 1.8, .8) * (1 - c1), '#8fd2ff');
    nPad.poe(pose(t, { x: 540, y: 2300, e: .5, rx: -.5, ry: -PI * 1.5, rz: .1 }, [[.1, 2.3, { y: 1100, e: .74, rx: .12, ry: -.3, rz: -.03 }, sai], [2.2, 3.4, { ry: .34, rx: .2, rz: .03 }], [5.3, .9, { y: -900, rx: -.8 }, entra]])); luzes.home = r(t, 2.1, .3) * (.75 + .25 * bal);
    mostraAviso('ligou', t, 2.7, 6.3, { x: 540, y: 1560, e: 1, ry: -.1 }, { x: 540, y: 1100, z: 2, e: .1 });
  }
  if (t > 5.7 && t < 18.7) { // mesa
    mesa.visible = true; const p = pose(t, { x: 0, y: -16, rx: .75, ry: -1.5, e: .66 }, [[5.9, 1.7, { y: .5, x: -1.05, ry: -.62, rx: .5, e: .98 }, sai], [7.2, 1.6, { ry: -.8, x: -2.2, e: 1.16, rx: .62, y: -1.1 }], [10.5, 1.5, { ry: -.4, x: -.85, e: .84, rx: .74, y: .7 }], [14.7, 3.4, { ry: -.2, rx: .68, x: -.75, e: .85, y: .55 }], [17.7, .9, { x: -16, ry: -1.4 }, entra]]);
    mesa.position.set(p.x, p.y - 2.2, 0); mesa.rotation.set(p.rx, p.ry, 0, 'XYZ'); mesa.scale.setScalar(p.e); note.userData.tampa.rotation.x = -.26 + 1.75 * (1 - r(t, 6.3, 1.5)); note.userData.tela.pinta('d', (x, w, h) => area(x, w, h));
    const d = pose(t, { x: 8.6, y: 2.6, z: -1.15, rz: .5, ry: 1.2 }, [[7.3, 1.2, { x: 5.6, y: .24, rz: 0, ry: 0 }], [8.6, .5, { x: 4.2 }]]); dgl2.position.set(d.x, d.y, d.z); dgl2.rotation.set(0, d.ry, d.rz); dgl2.userData.luz.emissiveIntensity = t > 9.1 ? (t < 11 ? 1.6 + Math.sin(t * 14) : 2) : 0;
    const q = pose(t, { x: PX + 3, y: 5, z: 17, a: .5 }, [[10.4, 1.4, { x: PX, y: 1.72, z: PZ, a: 0 }, sai]]); pad2.position.set(q.x, q.y, q.z); pad2.rotation.set(-PI / 2 + .08 + q.a, 0, q.a * .6); pad2.visible = t > 10.4; mesa.userData.sp.visible = t > 10.4; mesa.userData.sp.position.z = q.z; mesa.userData.sp.material.opacity = .5 * r(t, 10.8, .9);
    const kA = r(t, 11.7, .6), kF = r(t, 12.2, 1.5); pA.visible = t > 11.7; pA.position.set(7 - 2.9 * kA, .22, .55); fio2.userData.ate(t > 12.1 ? kF : 0); const c = fio2.userData.curva, u = Math.max(.02, kF), pt = c.getPointAt(u), tg = c.getTangentAt(u); pC.visible = t > 12.2; const enc = r(t, 13.7, .35); pC.position.copy(pt).addScaledVector(tg, .4 + .5 * enc); pC.lookAt(mesa.localToWorld(v3.copy(pC.position).add(tg)));
    pad2.userData.usa({}, { home: r(t, 14.05, .3) * (.8 + .2 * bal), led: 0 });
    { const [x, y] = ponto(dgl2, new THREE.Vector3(.9, 1.1, 0)); rot('dg', x, y - 34, Math.min(r(t, 9.1, .4, mola), 1 - r(t, 17.5, .3))); } { const [x, y] = ponto(mesa, new THREE.Vector3(6.6, 1, 2.6)); rot('cb', x, y - 40, Math.min(r(t, 13, .4, mola), 1 - r(t, 17.5, .3))); }
    escreve('rp', T.osDois, 'vd'); rot('rp', 540, 1800, Math.min(r(t, 15.2, .5, mola), 1 - r(t, 17.5, .3)));
  }
  if (t > 17.9 && t < 21.2) { icn.poe(pose(t, { x: 1500, y: 1080, ry: 2.6, rx: .2, e: 1.25 }, [[18, 1.2, { x: 540, ry: -.22, rx: .1 }, sai], [19.2, 1, { ry: .05 }], [19.9, .12, { e: 1.12 }], [20.02, .14, { e: 1.25 }], [20.2, .12, { e: 1.12 }], [20.32, .6, { e: .02, ry: .6 }, entra]])); aponta(t, icn, [420, 640], [[19.92, [240, 270]], [20.2, [240, 270]]], t < 20.4 ? r(t, 18.8, .3) : 0); }
  if (t > 20.3 && t < 54.6) { // janela
    const bx = t < 26 ? 1130 : 900; jan.poe(pose(t, { x: 540, y: 1080, e: .05, ry: .9, rx: -.2 }, [[20.4, .9, { e: 1, ry: 0, rx: 0 }, sai], [25.15, .85, { ry: PI / 2, e: .9 }, entra], [26, .01, { ry: -PI / 2, y: 940 }], [26.01, .8, { ry: 0, e: 1 }, sai], [53.35, .7, { ry: -1.3, x: -900 }, entra]])); 
    if (t < 26) { const ab = r(t, 23.1, .35); jan.obj.userData.pinta('az' + ab.toFixed(2) + (t > 25), (x, w, h) => telaAzul(x, w, h, ab, t > 25)); const f = jan.obj.userData.info; aponta(t, jan, [860, 660], [[23, f.mais], [25, f.exec]], r(t, 21.6, .3)); }
    else paginas(PG, t, jan, [860, 690], 1);
  }
  if (t > 26 && t < 64.6) { // controle no cabo e depois sem fio
    const p = pose(t, { x: 380, y: 2500, e: .47, ry: -.7, rx: .1, rz: 0 }, [[26.4, 1.2, { y: 1575, ry: -.16, rx: .14 }, sai], [41.3, .8, { x: 400, e: .5, ry: .06 }], [44.7, .8, { x: 370, e: .45, ry: -.2 }], [53.9, 1.1, { x: 540, y: 1130, e: .74, ry: 0, rx: .1 }], [56.8, 1.3, { ry: PI, rx: .05 }], [60.3, 1.2, { ry: PI * 2 - .12, rx: .14, y: 1050, e: .72 }], [63.6, .9, { y: 2600, rx: .9 }, entra]]); p.y += bal * 5; if (t > 57) p.ry += Math.sin(t * .9) * .03 * r(t, 58, 1); nPad.poe(p);
    fio.visible = t < 56.6; fioC.userData.ate(.34 + .66 * r(t, 53.5, .5)); fio.position.y = 14 * r(t, 55, 1.1, x => cl(x) ** 2 * (cl(x) * .6 + .4)); const wp = t > 41.5 && t < 44.7, bp = t > 33.8 && t < 35.8; if (wp || bp) gotas.forEach((g, i) => { const q = (i / 9 + (wp ? -1 : 1) * t * .5) % 1; g.visible = true; g.position.copy(fioC.userData.curva.getPointAt((q + 1) % 1 * .3)); g.scale.setScalar(.8 + .5 * Math.sin(q * 20)); });
    luzes.home = t < 55.2 ? (wp ? .5 + .5 * Math.sin(t * 12) : .8 * r(t, 27, .4)) : r(t, 61.4, .2); luzes.led = wp ? .5 + .5 * Math.sin(t * 9) : 0; luzes.chave = r(t, 58.9, .5); if (t > 61 && t < 62) teclas.HOME = entre(t, 61.1, 61.7, .15);
    if (t < 54.2) { const d = pose(t, { x: 1300, y: 1560, e: 1.05, rx: .55, ry: -2, rz: 0 }, [[26.7, 1.2, { x: 868, ry: -.5 }, sai], [47.2, .7, { e: 1.3, ry: -.35, x: 836 }], [49.8, .6, { e: 1.05, ry: -.5, x: 868 }], [53.6, .6, { x: 1400 }, entra]]); d.y += Math.sin(t * 1.3 + 1) * 6; nDgl.poe(d); const wd = (t > 47.4 && t < 49.6) || (t > 35.8 && t < 37.5); dgl.userData.luz.emissiveIntensity = wd ? 1.5 + 1.5 * Math.sin(t * 18) : 1.6; if (t > 47.4 && t < 49.7) aneis(868, 1560, entre(t, 47.4, 49.7), '#1477cc', 2.4);
      const s = 1 - r(t, 53.5, .3); const lc = t > 44.6 ? [T.comPatch, 'vd'] : wp ? [T.gravando, 'az'] : t > 35.8 ? [T.temBackup, 'vd'] : bp ? [T.fazBackup, 'az'] : t > 30.7 ? [T.firmware('1.06'), ''] : [T.controle, '']; const ld = t > 49.6 ? [T.comPatch, 'vd'] : t > 47.4 ? [T.gravando, 'az'] : t > 37.5 ? [T.temBackup, 'vd'] : wd ? [T.fazBackup, 'az'] : t > 31.4 ? [T.firmware('1.00'), ''] : [T.dongle, '']; escreve('pc', ...lc); escreve('pd', ...ld); rot('pc', p.x, 1850, Math.min(r(t, 27.4, .4, mola), s)); rot('pd', 884, 1730, Math.min(r(t, 27.7, .4, mola), s)); }
    if (t > 57.6 && t < 60.8) { escreve('cv', t > 59.1 ? '✓  2.4G' : 'BT  →  2.4G', t > 59.1 ? 'vd' : 'az'); const [x, y] = ponto(pad.userData.costas, new THREE.Vector3(0, 0, 0)); rot('cv', x, y - 130, entre(t, 58.1, 60.6)); }
    if (t > 61.3) { aneis(540, 1050, entre(t, 61.4, 64, .5), '#1477cc', 1.6); mostraAviso('ligou91', t, 61.7, 64.1, { x: 540, y: 1580, e: 1.05 }, { x: 540, y: 1050, e: .1, z: 1.5 }); }
  }
  if (t > 63.8 && t < 87.6) { // monitor: avisos e menu da Steam
    const m = pose(t, { x: 540, y: 2600, ry: 1.6, rx: 0, e: 1 }, [[63.9, 1.3, { y: 860, ry: -.2, rx: .03 }, sai], [65.4, 7, { ry: .16 }], [72.4, 7, { ry: -.12 }], [80, 1, { ry: 0 }], [86.8, .8, { x: -900, ry: -1.4 }, entra]]); mon.poe(m); const L = [['ligou', 64.9, 66.9], ['b50', 67.1, 69.4], ['b25', 69.6, 71.9], ['b10', 72.1, 74.4], ['carga', 74.6, 76.9], ['saiu', 77.1, 79.7]], a = L.find(q => t > q[1] && t < q[2]), mk = Math.min(r(t, 82, .5), 1 - r(t, 85.9, .5));
    mon.obj.userData.pinta('j' + t, (x, w, h) => jogo(x, w, h, t - 63, { menu: mk, av: a ? a[0] : mk > 0 ? 'menu' : null, avK: a ? entre(t, a[1], a[2], .25) : mk }));
    for (const [id, i, f] of L) if (t > i && t < f) mostraAviso(id, t, i, f, { x: 540, y: 1410, z: .6, e: id === 'saiu' ? .98 : 1.08 }); if (t > 82.2 && t < 86.6) mostraAviso('menu', t, 82.3, 86.5, { x: 540, y: 1690, e: 1 });
    if (t < 80.4) { const cabo = Math.min(r(t, 74.6, .5), 1 - r(t, 76.6, .4)); const p = pose(t, { x: 540, y: 2600, e: .56, rx: -.45, ry: .5 }, [[64.3, 1.2, { y: 1750, ry: 0 }, sai], [79.8, .7, { y: 2700 }, entra]]); p.y += bal * 6; p.ry += Math.sin(t * .8) * .1; nPad.poe(p); fio.visible = cabo > .01; fioC.userData.ate(.26); fio.position.y = 11 * (1 - cabo); luzes.home = t > 77 ? 0 : 1; const ap = Math.floor(t * 2.2) % 3; if (t < 77) teclas[['A', 'X', 'A'][ap]] = [0, .7 * Math.max(0, Math.sin(t * 2.2 * 2 * PI))]; }
    else { const e = pose(t, { y: 2200 }, [[80.5, .9, { y: 1440 }, sai], [86.7, .7, { y: 2300 }, entra]]), ap = Math.max(entre(t, 81.6, 82.15, .12), entre(t, 85.6, 86.1, .12)); kShift.poe({ x: 330, y: e.y, rx: .32 - .1 * ap, ry: .14, e: 1 - .07 * ap, z: -.3 * ap }); kTab.poe({ x: 640, y: e.y, rx: .32 - .1 * ap, ry: .02, e: 1 - .07 * ap, z: -.3 * ap }); const s = Math.min(r(t, 81, .4), 1 - r(t, 86.5, .3)); escreve('ou', T.ouHome); rot('ou', 895, e.y, s); }
  }
  if (t > 86.9 && t < 95.4) { // ícone
    janC.poe(pose(t, { x: 1700, y: 1150, ry: 1.4, e: 1 }, [[87, 1.1, { x: 540, ry: -.12 }, sai], [88.4, 5, { ry: .1 }], [94.5, .8, { x: -800, ry: -1.4 }, entra]])); const ab = r(t, 89.5, .3), sel = t > 93.6 ? 3 : t > 92.9 ? -1 : t > 91 ? 2 : -1, k = entre(t, 91.7, 94.4, .35); janC.obj.userData.pinta('b' + ab.toFixed(2) + sel + k.toFixed(2), (x, w, h) => { const e = 1.06; x.save(); x.scale(e, e); const q = bandeja(x, w / e, h / e, ab, sel, k); x.restore(); return { icone: q.icone.map(v => v * e), itens: q.itens.map(i => i.map(v => v * e)) }; }); const f = janC.obj.userData.info; aponta(t, janC, [300, 420], [[89.4, f.icone], [91.6, f.itens[2]], [94.2, f.itens[3]]], r(t, 88, .3));
  }
  if (t > 94.6 && t < 121.4) { // L4 e R4
    const p = pose(t, { x: 540, y: 2500, e: .72, ry: 0, rx: .1 }, [[94.7, 1.1, { y: 1150, rx: .12 }, sai], [95.9, 1.2, { rx: .98, y: 1200, e: .74 }], [98.6, .8, { y: 1540, e: .62, rx: .5 }], [102.6, .9, { y: 1160, e: .76, rx: .66 }], [108.3, .8, { y: 1540, e: .62, rx: .6 }], [112.7, .9, { y: 1120, e: .76, rx: .66 }], [120.4, .8, { y: -900, rx: -.6 }, entra]]); p.y += bal * 4; p.ry += Math.sin(t * .7) * .07; nPad.poe(p); luzes.home = .8;
    const kR = entre(t, 96.8, 98.7, .3); if (kR > 0) { for (const id of ['L1', 'R1', 'L4', 'R4']) { const [x, y] = ponto(pad, pad.userData.ponto(id)); rot(id, x + ({ L1: 0, R1: 0, L4: 60, R4: -60 })[id], y + ({ L1: 4, R1: 4 }[id] ?? -120), kR); } teclas.L4 = [kR * (.75 + .25 * Math.sin(t * 6)), 0]; teclas.R4 = teclas.L4; }
    if (t > 98.5 && t < 102.9) { janB.poe(pose(t, { x: 1600, y: 860, ry: 1.3, e: .98 }, [[98.6, .8, { x: 540, ry: 0 }, sai], [102.4, .6, { x: -700, ry: -1.3 }, entra]])); paginas(L4P, Math.min(t, 102.79), janB, [840, 500], r(t, 99.1, .3)); teclas.L4 = r(t, 100, .3); if (t > 102.4) teclas.B = [1, 0]; }
    if (t > 108.1 && t < 113.2) { janB.poe(pose(t, { x: 1600, y: 860, ry: 1.3, e: .98 }, [[109.1, .7, { x: 540, ry: 0 }, sai], [112.5, .7, { x: -700, ry: -1.3 }, entra]])); paginas(L4P, Math.max(102.8, t), janB, [840, 500], 0); }
    const segura = (n, a, b) => { const k = entre(t, a, b, .18); if (k > 0) teclas[n] = Math.max(k, Array.isArray(teclas[n]) ? teclas[n][0] : teclas[n] ?? 0); };
    segura('L4', 103.4, 107.9); segura('B', 103.7, 107.8); segura('MAP', 106.3, 106.95); luzes.led = Math.max(entre(t, 106.5, 107.6, .1) * (.5 + .5 * Math.sin(t * 20)), 0); segura('MENU', 108.6, 109.2); segura('VIEW', 108.6, 109.2); segura('L4', 109.8, 110.9); if (t > 110 && t < 110.9) teclas.B = [1, 0]; 
    segura('L4', 113.4, 116.6); segura('STAR', 114, 114.4); segura('L4', 117.2, 118.5); segura('STAR', 117.5, 117.8); segura('STAR', 118, 118.3);
    const rep = (t > 114.7 && t < 116.5) || (t > 118.7 && t < 120.5); if (rep) { const f = Math.max(0, Math.sin(t * 5 * 2 * PI)); teclas.B = [f, f]; luzes.led = f; }
    if (t > 103 && t < 108.4) { const n = t < 106 ? [T.segurando, 'vd'] : t < 107.8 ? [T.aperte, ''] : [T.gravado, 'vd']; escreve('rp', ...n); rot('rp', 540, 1720, entre(t, 103.4, 108.3)); }
    if (t > 113 && t < 120.6) { const b = t < 117 ? 114.7 : 118.7, n = cl(Math.floor((t - b) * 5) + 1, 0, 9); escreve('rp', n > 0 ? 'B '.repeat(n).trim() : t < 117 ? 'L4 + ★' : 'L4 + ★ ★', n > 0 ? 'gr vd' : 'gr'); rot('rp', 540, 1720, Math.min(r(t, 113.4, .3), 1 - r(t, 120.2, .3), t > 116.7 && t < 117.2 ? 0 : 1)); }
  }
  if (t > 120.9 && t < 153.2) temas(t, rot, bal);
  if (t > 120.8 + FI) { const f = t - FI; aneis(540, 860, r(f, 121.8, .8), '#8fd2ff'); nPad.poe(pose(f, { x: 540, y: 2500, e: .66, ry: -PI * 1.2, rx: -.3 }, [[121, 2, { y: 860, ry: -.3, rx: .14 }, sai], [123, 5, { ry: .3 }]])); luzes.home = r(f, 122.4, .3) * (.8 + .2 * bal); }
  FIM.forEach((e, i) => { const k = r(t, 122.4 + FI + i * .75, .5, sai); e.style.visibility = k > .01 ? 'visible' : 'hidden'; e.style.opacity = k; e.style.transform = `translateY(${(1 - k) * 40}px)`; });

  notaInicio.style.opacity = entre(t, 1.2, 5.4); notaFim.style.opacity = r(t, 122.8 + FI, .6);

  pad.userData.usa(teclas, luzes); for (const k in pil) if (!pil[k].k) pil[k].e.style.visibility = 'hidden';
  for (const q of TT) { const on = t > q.a - .05 && t < q.b + .05; q.e.style.visibility = on ? 'visible' : 'hidden'; if (!on) continue; q.l.forEach((l, i) => l.style.transform = `translateY(${(1 - r(t, q.a + i * .09, .55, sai)) * 112 - r(t, q.b - .3 + i * .03, .3, entra) * 112}%)`); if (q.p) q.p.style.opacity = Math.min(r(t, q.a + .3, .4), 1 - r(t, q.b - .3, .25)); }
  const c = CAP.find(c => t >= c[0] && t < c[1]), kc = Math.min(r(t, 6.2, .5), 1 - r(t, 120.4 + FI, .4)); chapa.style.opacity = c ? kc : 0; if (c) { chapa.querySelector('text').textContent = c[2]; chapa.querySelector('b').textContent = c[3]; chapa.querySelector('i').textContent = T.etapa(c[2]); chapa.querySelector('.arco').style.strokeDashoffset = 257.6 * (1 - cl((t - c[0]) / (c[1] - c[0]))); }
  rend.render(cena, cam);
}
window.desenha = desenha; window.DUR = DUR; window.CAPITULOS = CAP; desenha(+(new URLSearchParams(location.search).get('t') ?? 0)); window.pronto = 1; window.aoCarregar?.();
