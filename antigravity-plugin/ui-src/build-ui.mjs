import * as esbuild from 'esbuild';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import { fileURLToPath } from 'node:url';

const root = path.dirname(fileURLToPath(import.meta.url));
const result = await esbuild.build({
  entryPoints: [path.join(root, 'app.js')],
  bundle: true,
  minify: true,
  format: 'iife',
  target: ['es2020'],
  write: false,
});

const js = result.outputFiles[0].text;
const template = fs.readFileSync(path.join(root, 'template.html'), 'utf8');
const html = template.replace('/*__BUNDLE__*/', () => js);

const targets = [
  path.join(root, '..', 'dist', 'ui', 'app.html'),
  path.join(os.homedir(), '.gemini', 'config', 'plugins', 'nvm-switcher', 'ui', 'app.html'),
];

for (const outPath of targets) {
  fs.mkdirSync(path.dirname(outPath), { recursive: true });
  fs.writeFileSync(outPath, html, 'utf8');
  console.log('Wrote:', outPath, `(${html.length} bytes)`);
}
