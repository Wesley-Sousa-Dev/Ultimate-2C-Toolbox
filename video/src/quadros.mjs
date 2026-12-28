// npm run frames -- --lang=en 12 33.5 …   -> temp/quadros/<idioma>/<t>.png
import { abre } from './navegador.mjs'; import { args, linguas, monta, TEMP } from './ferramentas.mjs'; import fs from 'node:fs'; import { pathToFileURL } from 'node:url';
monta();
for (const l of linguas) {
  const pasta = `${TEMP}/quadros/${l}`; fs.mkdirSync(pasta, { recursive: true });
  const n = await abre(pathToFileURL(TEMP + '/previa.html').href + '?lang=' + l, 1080, 1920, 9410);
  for (const t of args.map(Number)) { await n.ev(`desenha(${t})`); fs.writeFileSync(`${pasta}/${t.toFixed(2).padStart(6, '0')}.png`, await n.foto()); }
  console.log(pasta, args.length, 'frames'); await n.fechar();
}
process.exit();
