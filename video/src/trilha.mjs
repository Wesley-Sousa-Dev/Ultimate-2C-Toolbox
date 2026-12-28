// Refaz assets/trilha.flac com src/trilha.py (precisa de Python com numpy e scipy).
import { achaFfmpeg, roda, mb, TEMP } from './ferramentas.mjs';
await roda('python', ['src/trilha.py', TEMP + '/trilha.wav']);
await roda(achaFfmpeg(), ['-y', '-v', 'error', '-i', TEMP + '/trilha.wav', '-map_metadata', '-1', '-c:a', 'flac', '-compression_level', '12', 'assets/trilha.flac']); console.log('assets/trilha.flac', mb('assets/trilha.flac'));
