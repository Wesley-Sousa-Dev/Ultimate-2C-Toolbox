# "How to install" video

A 3D animation made entirely with code: three.js draws every frame in headless Microsoft Edge and ffmpeg joins them with the soundtrack. One code base makes the English and the Portuguese versions.

Names and comments inside `src/` are in Portuguese, the author's language.

## Set up

You need Windows with Microsoft Edge, and Node.js 22 or newer. In this folder:

```
npm install
```

- **ffmpeg**: the scripts use the `FFMPEG` environment variable (full path), then `ffmpeg` on the `PATH`, then the copy that `npm install` downloads (`ffmpeg-static`).
- **Edge**: found in Program Files. Set `EDGE` to the full path of `msedge.exe` if yours is elsewhere.

## Commands

Without `--lang`, every command makes both languages. To make one, add `-- --lang=en` or `-- --lang=pt`.

| Command | Result |
|---|---|
| `npm run frames -- --lang=en 12 33.5` | Pictures of those seconds, in `temp/quadros/`. Look at them before rendering. |
| `npm run video` | `saida/how-to-install.<lang>.mp4`, full quality. Takes several minutes per language. |
| `npm run video:repo` | `../docs/media/how-to-install.<lang>.mp4`, under 10 MB. Run it after `npm run video`. |
| `npm run page` | `saida/how-to-install.<lang>.html`, the interactive version in one offline file. |
| `npm run images` | The README images in `../docs/media/`. |
| `npm run music` | Rebuilds `assets/trilha.flac`. Needs Python with numpy and scipy. |

The pages also accept `?lang=en`, `?lang=pt` and `?t=<seconds>` in the address.

## Where to change things

| What | Where |
|---|---|
| Any text, in both languages | `src/textos.js` |
| Timing and movement | `src/cena.js` |
| Installer screens, notifications, tray menu, game | `src/telas.js` |
| Themes chapter: looks, layers, color picker, import window | `src/temas.js` |
| Controller, dongle, laptop, monitor | `src/objetos.js`. The controller color is in `controle(cor)`. |
| Controller body shape | `src/modelo.py`, which writes `assets/corpo.js` |
| Music and sound effects | `src/trilha.py`. The effect times are typed by hand to match `src/cena.js`. |

`node_modules/`, `temp/` and `saida/` are not committed.
