// Objetos 3D: controle, dongle, cabo, notebook, monitor e placas (telas com espessura). 1 unidade = 100 px do quadro.
import * as THREE from 'three';
import { RoundedBoxGeometry } from 'three/examples/jsm/geometries/RoundedBoxGeometry.js';
import { toCreasedNormals } from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import DADOS from '../assets/corpo.js';

const bytes = s => Uint8Array.from(atob(s), c => c.charCodeAt(0)).buffer;
function malha(d) {
  const g = new THREE.BufferGeometry(), p = new Int16Array(bytes(d.p)), n = new Int8Array(bytes(d.n)), s = new Int16Array(bytes(d.s));
  g.setAttribute('position', new THREE.BufferAttribute(Float32Array.from(p, v => v / 4000), 3));
  g.setAttribute('normal', new THREE.BufferAttribute(Float32Array.from(n, v => v / 127), 3));
  g.setAttribute('emenda', new THREE.BufferAttribute(Float32Array.from(s, v => v / 8000), 1));
  g.setIndex(new THREE.BufferAttribute(new Uint32Array(bytes(d.i)), 1)); return g;
}
export const mat = (cor, o = {}) => new THREE.MeshPhysicalMaterial({ color: cor, roughness: .45, metalness: 0, clearcoat: .25, clearcoatRoughness: .35, ...o });
const caixa = (w, h, d, r, m) => new THREE.Mesh(new RoundedBoxGeometry(w, h, d, 5, r), m);
export function tela2d(w, h) { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; }
export function textura(c) { const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 16; return t; }
const sombras = m => (m.traverse(o => { if (o.isMesh && !o.userData.liso) o.castShadow = o.receiveShadow = true; }), m);

/* sombra macia já borrada, atrás do objeto */
export function sombra(w, h, r, borrao, desenho) {
  const e = 40, W = Math.round((w + borrao * 7) * e), H = Math.round((h + borrao * 7) * e), c = tela2d(W, H), x = c.getContext('2d');
  x.filter = `blur(${borrao * e}px)`; x.fillStyle = '#0a1c33'; x.translate(W / 2, H / 2); x.scale(e, e); x.beginPath(); if (desenho) desenho(x); else x.roundRect(-w / 2, -h / 2, w, h, r); x.fill();
  const m = new THREE.Mesh(new THREE.PlaneGeometry(W / e, H / e), new THREE.MeshBasicMaterial({ map: textura(c), transparent: true, opacity: .34, depthWrite: false, toneMapped: false }));
  m.renderOrder = -5; m.userData.liso = true; return m;
}

const NEUTRO = '#22272f';
function letra(txt, cor, tam = 150) { const c = tela2d(256, 256), x = c.getContext('2d'); x.fillStyle = cor; x.textAlign = 'center'; x.textBaseline = 'middle';
  if (typeof txt === 'function') txt(x); else { x.font = `700 ${tam}px Montserrat`; x.fillText(txt, 128, 138); } return textura(c); }
const estrela = x => { x.beginPath(); for (let i = 0; i < 10; i++) { const a = -Math.PI / 2 + i * Math.PI / 5, r = i % 2 ? 40 : 88; x.lineTo(128 + Math.cos(a) * r, 134 + Math.sin(a) * r); } x.lineJoin = 'round'; x.lineWidth = 14; x.strokeStyle = x.fillStyle; x.fill(); x.stroke(); };
const quad = x => { x.beginPath(); x.roundRect(68, 68, 120, 120, 22); x.fill(); };
const mais = x => { x.fillRect(56, 112, 144, 32); x.fillRect(112, 56, 32, 144); }, menos = x => x.fillRect(56, 112, 144, 32);
const casa = x => { x.beginPath(); x.moveTo(128, 48); x.lineTo(214, 126); x.lineTo(186, 126); x.lineTo(186, 200); x.lineTo(148, 200); x.lineTo(148, 150); x.lineTo(108, 150); x.lineTo(108, 200); x.lineTo(70, 200); x.lineTo(70, 126); x.lineTo(42, 126); x.closePath(); x.lineJoin = 'round'; x.lineWidth = 8; x.strokeStyle = x.fillStyle; x.fill(); x.stroke(); };

export function controle(cor = '#5a86c0') {
  const g = new THREE.Group(), teclas = {}, P = DADOS.pos;
  const corpo = mat(cor, { roughness: .5, clearcoat: .18 });
  corpo.onBeforeCompile = s => { // risco da emenda entre as duas metades
    s.vertexShader = 'attribute float emenda; varying float vE;\n' + s.vertexShader.replace('#include <begin_vertex>', '#include <begin_vertex>\nvE = emenda;');
    s.fragmentShader = 'varying float vE;\n' + s.fragmentShader.replace('#include <color_fragment>', '#include <color_fragment>\nfloat e = abs(vE + .12); diffuseColor.rgb *= mix(.35, 1., smoothstep(.012, .034, e));'); };
  const casca = new THREE.Mesh(malha(DADOS.corpo), corpo); casca.frustumCulled = false; g.add(casca);
  const escuro = () => mat(NEUTRO, { roughness: .4 }), claro = () => mat('#eef2f7', { roughness: .32, clearcoat: .5 });
  const nova = (nome, m, obj, eixo = [0, 0, -.11]) => { obj.userData = { base: obj.position.clone(), eixo: new THREE.Vector3(...eixo) }; g.add(obj); teclas[nome] = { obj, m, cor0: m.color.clone(), k: 0, p: 0 }; return obj; };
  const torno = (pts, m, n = 56) => { const o = new THREE.Mesh(new THREE.LatheGeometry([...pts].reverse().map(p => new THREE.Vector2(...p)), n), m); o.rotation.x = Math.PI / 2; return o; };
  const decalque = (t, tam, z) => { const o = new THREE.Mesh(new THREE.PlaneGeometry(tam, tam), new THREE.MeshStandardMaterial({ map: t, transparent: true, roughness: .5, polygonOffset: true, polygonOffsetFactor: -2 })); o.position.z = z; o.userData.liso = true; return o; };
  const botao = (nome, r, alt, m, dec, corDec, tam) => { const b = new THREE.Group(), [x, y, z] = P[nome]; b.position.set(x, y, z);
    const poco = torno([[0, .004], [r + .045, .004], [r + .06, -.05]], mat('#1a2536', { roughness: .8, clearcoat: 0 })); poco.position.set(x, y, z); g.add(poco);
    b.add(torno([[0, alt], [r * .72, alt - .006], [r * .9, alt - .035], [r, alt - .11], [r, -.2]], m)); if (dec) b.add(decalque(letra(dec, corDec), tam, alt + .003)); nova(nome, m, b); };
  for (const n of ['A', 'B', 'X', 'Y']) botao(n, .43, .3, claro(), n, '#26303c', .74);
  botao('VIEW', .28, .12, claro(), menos, '#26303c', .34); botao('MENU', .28, .12, claro(), mais, '#26303c', .34);
  botao('MAP', .28, .12, claro(), quad, '#26303c', .34); botao('STAR', .28, .12, claro(), estrela, '#26303c', .36);
  botao('HOME', .34, .14, escuro(), casa, '#eef2f7', .42);
  { const [x, y, z] = P.HOME, m = new THREE.MeshStandardMaterial({ color: '#b9c8da', emissive: '#4db4ff', emissiveIntensity: 0, roughness: .35 }), a = new THREE.Mesh(new THREE.TorusGeometry(.41, .036, 14, 60), m); a.position.set(x, y, z + .02); g.add(a); g.userData.anel = m; }
  { const [x, y, z] = P.LED, m = new THREE.MeshStandardMaterial({ color: '#dfe7f0', emissive: '#ffb020', emissiveIntensity: 0 }), l = new THREE.Mesh(new THREE.SphereGeometry(.07, 20, 14), m); l.scale.z = .4; l.position.set(x, y, z); g.add(l); g.userData.luz = m; }
  // analógicos
  for (const n of ['LS', 'RS']) { const [x, y, z] = P[n], b = new THREE.Group(), m = escuro();
    g.add(Object.assign(torno([[0, -.1], [.62, -.1], [.74, .01], [.79, .055], [.84, .05], [.87, -.05]], mat('#2f3a4b', { roughness: .35, clearcoat: .6 })), {}).translateY(0)); g.children.at(-1).position.set(x, y, z);
    b.position.set(x, y, z); b.add(torno([[.24, -.1], [.22, .42]], m), torno([[0, .5], [.3, .505], [.42, .54], [.5, .6], [.55, .59], [.575, .53], [.56, .45], [.4, .4], [.2, .39]], m));
    const serr = new THREE.Mesh(new THREE.CylinderGeometry(.578, .578, .09, 72, 1, true), mat('#161a20', { roughness: .8, clearcoat: 0 })); serr.rotation.x = Math.PI / 2; serr.position.z = .53; b.add(serr); nova(n, m, b); }
  // direcional
  { const [x, y, z] = P.DP, s = new THREE.Shape(), a = .33, L = 1.0, r = .1; const q = [[-a, L], [a, L], [a, a], [L, a], [L, -a], [a, -a], [a, -L], [-a, -L], [-a, -a], [-L, -a], [-L, a], [-a, a]];
    q.forEach(([px, py], i) => { const A = q[(i + 11) % 12], B = q[(i + 1) % 12], u = (p, o) => { const l = Math.hypot(o[0] - p[0], o[1] - p[1]); return [p[0] + (o[0] - p[0]) / l * r, p[1] + (o[1] - p[1]) / l * r]; }, e = u([px, py], A), f = u([px, py], B); i ? s.lineTo(...e) : s.moveTo(...e); s.quadraticCurveTo(px, py, ...f); }); s.closePath();
    const m = escuro(), o = new THREE.Mesh(new THREE.ExtrudeGeometry(s, { depth: .22, bevelEnabled: true, bevelSize: .06, bevelThickness: .08, bevelSegments: 5, curveSegments: 8 }), m), b = new THREE.Group(); b.position.set(x, y, z - .05); b.add(o);
    const cv = torno([[0, .245], [.2, .262], [.29, .305]], mat('#171b21')); b.add(cv); nova('DP', m, b); }
  // ombros, gatilhos, L4 e R4
  const om = malha(DADOS.ombro);
  for (const [lado, L1, LT, L4] of [[1, 'L1', 'L2', 'L4'], [-1, 'R1', 'R2', 'R4']]) {
    const m = mat('#2b323d', { roughness: .3, clearcoat: .7 }), a = new THREE.Mesh(om, m), b = new THREE.Group(); a.frustumCulled = false; b.add(a); b.scale.x = lado; if (lado < 0) a.material.side = THREE.DoubleSide; nova(L1, m, b, [0, -.09, -.03]);
    const s = new THREE.Shape(); s.moveTo(-5.2, 2.75); s.bezierCurveTo(-5.25, 3.45, -4.75, 4.0, -4.1, 4.02); s.quadraticCurveTo(-3.75, 4.02, -3.62, 3.85); s.lineTo(-3.6, 3.05); s.bezierCurveTo(-3.62, 2.75, -4.1, 2.6, -4.75, 2.5); s.quadraticCurveTo(-5.15, 2.45, -5.2, 2.75);
    const mt = mat('#2b323d', { roughness: .32, clearcoat: .6, side: THREE.DoubleSide }), t = new THREE.Mesh(toCreasedNormals(new THREE.ExtrudeGeometry(s, { depth: 1.15, bevelEnabled: true, bevelSize: .16, bevelThickness: .34, bevelSegments: 8, curveSegments: 20 }), 1), mt), tb = new THREE.Group(); t.position.set(.12, -.12, -2.95); tb.add(t); tb.scale.x = lado; nova(LT, mt, tb, [0, -.1, .1]);
    const m4 = mat('#eef2f7', { roughness: .32, clearcoat: .5 }), q = caixa(1.16, .62, .86, .16, m4), qb = new THREE.Group(); q.position.set(0, 0, 0); qb.position.set(-2.98 * lado, 3.93, -2.02); qb.add(q); nova(L4, m4, qb, [0, -.1, 0]);
  }
  // topo: USB-C, luz e botão de parear
  const pto = caixa(.92, .16, .34, .07, mat('#0c0f13', { roughness: .7, clearcoat: 0 })); pto.position.set(0, 4.17, -.72); g.add(pto);
  const aro = caixa(1.06, .12, .46, .055, mat('#9fb0c4', { metalness: .7, roughness: .3 })); aro.position.set(0, 4.17, -.72); g.add(aro);
  for (const x of [-.82, .82]) { const o = new THREE.Mesh(new THREE.CylinderGeometry(x > 0 ? .12 : .06, x > 0 ? .12 : .06, .1, 24), x > 0 ? mat('#e6ebf2') : mat('#7a1c1c')); o.position.set(x, 4.16, -.72); g.add(o); }
  // costas: chave BT / 2.4G. O texto olha para trás.
  { const zb = -2.62, c = new THREE.Group(); c.rotation.y = Math.PI; c.position.set(0, -.08, zb); const fundo = caixa(1.5, .66, .12, .055, mat('#141a22', { roughness: .7 })); c.add(fundo);
    const m = mat('#eef2f7', { roughness: .3 }), pino = caixa(.62, .46, .26, .1, m); pino.position.set(-.36, 0, .1); c.add(pino); g.userData.chave = pino; g.userData.chaveM = m;
    const t = tela2d(1024, 256), x = t.getContext('2d'); x.fillStyle = '#f4f8fc'; x.textBaseline = 'middle'; x.font = '700 118px Montserrat'; x.textAlign = 'right'; x.fillText('BT', 262, 132); x.textAlign = 'left'; x.fillText('2.4G', 762, 132);
    const p = new THREE.Mesh(new THREE.PlaneGeometry(6, 1.5), new THREE.MeshStandardMaterial({ map: textura(t), transparent: true, roughness: .6, polygonOffset: true, polygonOffsetFactor: -4 })); p.position.z = .05; p.userData.liso = true; c.add(p); g.add(c); g.userData.costas = c; }
  sombras(g);
  const corLuz = new THREE.Color('#1fe07a'), ambar = new THREE.Color('#ffab10');
  /** acende e aperta: { L4: 1, B: [.5, 0] } = [luz, pressão] */
  g.userData.usa = (est = {}, { home = 0, led = 0, chave = 0 } = {}) => {
    for (const n in teclas) { const T = teclas[n], v = est[n] ?? 0, [luz, pr] = Array.isArray(v) ? v : [v, v], c = n === 'MAP' || n === 'STAR' ? ambar : corLuz; T.m.color.copy(T.cor0).lerp(c, luz); T.m.emissive.copy(c); T.m.emissiveIntensity = luz * .5; T.obj.position.copy(T.obj.userData.base).addScaledVector(T.obj.userData.eixo, pr); }
    g.userData.anel.emissiveIntensity = home * 2.4; g.userData.luz.emissiveIntensity = led * 2.6; g.userData.chave.position.x = -.36 + .72 * chave; };
  g.userData.ponto = n => n === 'USB' ? new THREE.Vector3(0, 4.2, -.72) : teclas[n].obj.position.clone().add(n === 'L1' ? new THREE.Vector3(-4.3, 4.05, -.9) : n === 'R1' ? new THREE.Vector3(4.3, 4.05, -.9) : new THREE.Vector3());
  return g;
}
export const contornoControle = x => { x.scale(1, -1); x.moveTo(-2.4, 4.15); x.bezierCurveTo(-4.5, 4.4, -5.6, 3.6, -6.1, 1.5); x.bezierCurveTo(-6.5, -.8, -6.9, -4.2, -5, -4.9); x.bezierCurveTo(-4.4, -4.6, -3.7, -2.1, -2.4, -2.05); x.lineTo(2.4, -2.05); x.bezierCurveTo(3.7, -2.1, 4.4, -4.6, 5, -4.9); x.bezierCurveTo(6.9, -4.2, 6.5, -.8, 6.1, 1.5); x.bezierCurveTo(5.6, 3.6, 4.5, 4.4, 2.4, 4.15); };

export function dongle() { // conector USB-A para -x
  const g = new THREE.Group(), corpo = caixa(1.5, .56, 1.05, .16, mat('#262d38', { roughness: .35, clearcoat: .7 })); corpo.position.x = .75; g.add(corpo);
  const metal = mat('#c9d2dc', { metalness: .95, roughness: .25, clearcoat: 0 }), c = caixa(.85, .3, .8, .03, metal); c.position.x = -.4; g.add(c);
  for (const z of [-.2, .2]) { const f = caixa(.2, .02, .16, .008, mat('#1a1f26')); f.position.set(-.5, .15, z); g.add(f); }
  const m = new THREE.MeshStandardMaterial({ color: '#dfe7f0', emissive: '#59e07a', emissiveIntensity: 0 }), l = new THREE.Mesh(new THREE.SphereGeometry(.09, 20, 14), m); l.scale.y = .35; l.position.set(1.15, .285, 0); g.add(l); g.userData.luz = m; return sombras(g);
}
export function plugue(tipoC = true) { // aponta para +z local
  const g = new THREE.Group(), b = caixa(tipoC ? .95 : 1, tipoC ? .5 : .5, 1.15, .18, mat('#2a313c', { roughness: .4 })); b.position.z = -.55; g.add(b);
  const p = caixa(tipoC ? .72 : .78, tipoC ? .22 : .3, .5, tipoC ? .1 : .03, mat('#c9d2dc', { metalness: .95, roughness: .25 })); p.position.z = .2; g.add(p); return sombras(g);
}
export function cabo(pontos, r = .13) { const c = new THREE.CatmullRomCurve3(pontos.map(p => new THREE.Vector3(...p)), false, 'centripetal'), n = 160, g = new THREE.TubeGeometry(c, n, r, 14), m = new THREE.Mesh(g, mat('#e9eef4', { roughness: .5, side: THREE.DoubleSide })); m.castShadow = m.receiveShadow = true; m.frustumCulled = false; m.userData = { curva: c, ate: k => { m.visible = k > .002; g.setDrawRange(0, Math.floor(n * k) * 14 * 6); } }; return m; }

/* placa: uma tela com espessura. O canto fica redondo e a imagem é nítida de frente */
export function placa(w, h, { r = .24, esp = .22, cor = '#2A3646', escala = 200, borda = 0, brilho = 1 } = {}) {
  const g = new THREE.Group(), forma = (W, H, R) => { const s = new THREE.Shape(), a = W / 2, b = H / 2; s.moveTo(-a + R, -b); s.lineTo(a - R, -b); s.absarc(a - R, -b + R, R, -Math.PI / 2, 0); s.lineTo(a, b - R); s.absarc(a - R, b - R, R, 0, Math.PI / 2); s.lineTo(-a + R, b); s.absarc(-a + R, b - R, R, Math.PI / 2, Math.PI); s.lineTo(-a, -b + R); s.absarc(-a + R, -b + R, R, Math.PI, 1.5 * Math.PI); return s; };
  const bv = Math.min(.05, esp / 3), cg = new THREE.ExtrudeGeometry(forma(w + borda * 2 - bv * 2, h + borda * 2 - bv * 2, r + borda - bv), { depth: esp - bv * 2, bevelEnabled: true, bevelSize: bv, bevelThickness: bv, bevelSegments: 4, curveSegments: 20 }); cg.translate(0, 0, -esp + bv);
  const cx = new THREE.Mesh(cg, mat(cor, { roughness: .3, clearcoat: .8, metalness: .2 })); cx.castShadow = true; g.add(cx);
  const c = tela2d(w * escala, h * escala), t = textura(c), fg = new THREE.ShapeGeometry(forma(w, h, r), 20), uv = fg.attributes.uv, ps = fg.attributes.position; for (let i = 0; i < uv.count; i++) uv.setXY(i, ps.getX(i) / w + .5, ps.getY(i) / h + .5);
  const face = new THREE.Mesh(fg, new THREE.MeshBasicMaterial({ map: t, toneMapped: false })); face.position.z = .004; g.add(face);
  if (brilho) { const v = new THREE.Mesh(fg, new THREE.MeshPhysicalMaterial({ color: 0, roughness: .12, blending: THREE.AdditiveBlending, transparent: true, depthWrite: false, envMapIntensity: .8 * brilho })); v.position.z = .008; g.add(v); }
  g.userData = { w, h, canvas: c, chave: null, pinta(chave, f) { if (this.chave === chave) return; this.chave = chave; const x = c.getContext('2d'); x.setTransform(escala / 100, 0, 0, escala / 100, 0, 0); x.clearRect(0, 0, w * 100, h * 100); this.info = f(x, w * 100, h * 100) || {}; t.needsUpdate = true; } };
  return g;
}
export function monitor(w = 9.6, h = 5.4) { const g = new THREE.Group(), p = placa(w, h, { r: .1, esp: .34, borda: .14, cor: '#1b2028', escala: 130 }); g.add(p); const met = mat('#aeb9c6', { metalness: .7, roughness: .32 }), h1 = caixa(1.3, 2, .3, .1, met), b = caixa(3.6, .2, 2.1, .09, met); h1.position.set(0, -h / 2 - .75, -.55); b.position.set(0, -h / 2 - 1.7, -.4); g.add(h1, b); sombras(h1); sombras(b); g.userData = p.userData; return g; }

export function notebook() { // base no plano y=0, tela para +z
  const g = new THREE.Group(), met = () => mat('#c3ccd7', { metalness: .55, roughness: .34, clearcoat: .2 }), base = caixa(7.6, .42, 5.2, .16, met()); base.position.y = .21; g.add(base);
  const cama = caixa(6.7, .04, 2.35, .018, mat('#39434f', { roughness: .7 })); cama.position.set(0, .425, -.75); g.add(cama);
  const n = 14 * 5, tec = new THREE.InstancedMesh(new RoundedBoxGeometry(.4, .07, .37, 2, .03), mat('#1b2129', { roughness: .6 }), n), M = new THREE.Matrix4(); for (let i = 0; i < n; i++) tec.setMatrixAt(i, M.makeTranslation(-3.04 + (i % 14) * .468, .47, -1.65 + Math.floor(i / 14) * .45)); tec.castShadow = tec.receiveShadow = true; g.add(tec);
  const tp = caixa(2.4, .02, 1.35, .008, mat('#b3bdc9', { metalness: .4, roughness: .3 })); tp.position.set(0, .425, 1.5); g.add(tp);
  for (const z of [-1.15, .55]) { const p = caixa(.06, .24, .82, .02, mat('#0b0e12', { roughness: .8, clearcoat: 0 })); p.position.set(3.785, .22, z); g.add(p); }
  const tampa = new THREE.Group(), tela = placa(7.0, 4.35, { r: .1, esp: .06, borda: 0, escala: 150 }), costas = caixa(7.6, 4.95, .16, .075, met()), aro = caixa(7.44, 4.8, .04, .018, mat('#11151b', { roughness: .5 })); costas.position.set(0, 2.47, -.09); aro.position.set(0, 2.47, .0); tela.position.set(0, 2.52, .04); tampa.add(costas, aro, tela); tampa.position.set(0, .42, -2.55); tampa.rotation.x = -.26; g.add(tampa); sombras(g); g.userData = { tela: tela.userData, tampa }; return g;
}
export function cursor() { const g = new THREE.Group(), c = tela2d(256, 256), x = c.getContext('2d'); x.shadowColor = 'rgba(0,10,25,.5)'; x.shadowBlur = 16; x.shadowOffsetY = 7; x.scale(8, 8); x.translate(3, 2); const p = new Path2D('M4 2v17l4.6-4 3 7 3.2-1.4-3-6.8H18z'); x.fillStyle = '#fff'; x.fill(p); x.shadowColor = 'transparent'; x.strokeStyle = '#10141b'; x.lineWidth = 1.4; x.lineJoin = 'round'; x.stroke(p);
  const s = new THREE.Mesh(new THREE.PlaneGeometry(1.5, 1.5), new THREE.MeshBasicMaterial({ map: textura(c), transparent: true, depthWrite: false, toneMapped: false })); s.geometry.translate(.75 - 7 / 32 * 1.5, -.75 + 4 / 32 * 1.5, 0); s.renderOrder = 6; const a = new THREE.Mesh(new THREE.RingGeometry(.36, .43, 60), new THREE.MeshBasicMaterial({ color: '#4db8ff', transparent: true, depthWrite: false, toneMapped: false })); a.renderOrder = 5; g.add(a, s); g.userData = { s, a }; return g; }
export function estudio(renderer) { // caixas de luz para os reflexos
  const s = new THREE.Scene(), painel = (w, h, p, i) => { const m = new THREE.Mesh(new THREE.PlaneGeometry(w, h), new THREE.MeshBasicMaterial({ color: new THREE.Color(i, i, i * 1.03), side: THREE.DoubleSide })); m.position.set(...p); m.lookAt(0, 0, 0); s.add(m); };
  s.add(new THREE.Mesh(new THREE.SphereGeometry(40, 32, 16), new THREE.MeshBasicMaterial({ color: new THREE.Color(.62, .67, .74), side: THREE.BackSide }))); painel(18, 12, [-4, 16, 9], 5.5); painel(6, 20, [-18, 3, 6], 3.4); painel(4, 20, [18, 2, 4], 2.6); painel(20, 5, [0, 6, -20], 2.5); painel(24, 14, [0, -18, 2], .35);
  const p = new THREE.PMREMGenerator(renderer), t = p.fromScene(s, .02).texture; return t;
}
