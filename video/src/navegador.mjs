// Abre o Edge sem janela e devolve ev (executar), foto e fechar.
import { spawn } from 'node:child_process'; import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path';
import { achaEdge } from './ferramentas.mjs';
export async function abre(url, w, h, porta) {
  const perfil = fs.mkdtempSync(path.join(os.tmpdir(), 'u2c-'));
  const b = spawn(achaEdge(), ['--headless=new', '--hide-scrollbars', '--no-first-run', '--allow-file-access-from-files', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--force_high_performance_gpu', '--remote-debugging-port=' + porta, '--user-data-dir=' + perfil, `--window-size=${w},${h}`, 'about:blank'], { stdio: 'ignore' });
  let tab; for (let i = 0; i < 150 && !tab; i++) { await new Promise(r => setTimeout(r, 150)); try { tab = (await (await fetch(`http://127.0.0.1:${porta}/json`)).json()).find(x => x.type === 'page'); } catch {} }
  if (!tab) throw new Error('Edge did not start on port ' + porta);
  const ws = new WebSocket(tab.webSocketDebuggerUrl); await new Promise(r => ws.onopen = r); let id = 0; const espera = {}, erros = [];
  ws.onmessage = m => { const d = JSON.parse(m.data); if (d.id) { espera[d.id](d); delete espera[d.id]; } else if (d.method === 'Runtime.exceptionThrown') (erros.push(1), console.log)('ERRO', d.params.exceptionDetails.exception?.description ?? d.params.exceptionDetails.text); else if (d.method === 'Runtime.consoleAPICalled' && d.params.type !== 'log') console.log(d.params.type, d.params.args.map(a => a.value ?? a.description).join(' ').slice(0, 600)); };
  const cmd = (method, params = {}) => new Promise(r => { espera[++id] = r; ws.send(JSON.stringify({ id, method, params })); });
  const ev = async e => { const r = (await cmd('Runtime.evaluate', { expression: e, returnByValue: true, awaitPromise: true })).result; if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description); return r.result.value; };
  await cmd('Runtime.enable'); await cmd('Page.enable'); await cmd('Emulation.setDeviceMetricsOverride', { width: w, height: h, deviceScaleFactor: 1, mobile: false }); await cmd('Page.navigate', { url });
  for (let i = 0; i < 130; i++) { await new Promise(r => setTimeout(r, 150)); if (await ev('window.pronto===1').catch(() => 0)) break; if (i === 129) throw new Error('the page did not get ready'); }
  return { ev, cmd, erros, foto: async (o = { format: 'png' }) => Buffer.from((await cmd('Page.captureScreenshot', o)).result.data, 'base64'),
    fechar: async () => { await Promise.race([cmd('Browser.close'), new Promise(r => setTimeout(r, 1500))]); await new Promise(r => setTimeout(r, 500)); b.kill(); try { fs.rmSync(perfil, { recursive: true, force: true, maxRetries: 5 }); } catch {} } };
}
