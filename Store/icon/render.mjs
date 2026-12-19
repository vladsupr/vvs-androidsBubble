// Draws the app icon layers as SVG and renders them to PNG with headless Google Chrome.
// Usage (from the repository root, Windows): node Store/icon/render.mjs
import { execFileSync } from 'node:child_process';
import { existsSync, mkdtempSync, writeFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const chrome = process.env.CHROME_PATH ?? 'C:/Program Files/Google/Chrome/Application/chrome.exe';

const defs = `<defs>
  <linearGradient id="sky" x1="0" y1="0" x2="0" y2="1">
    <stop offset="0" stop-color="#3d8bea"/><stop offset="1" stop-color="#b5e0fb"/></linearGradient>
  <radialGradient id="body" cx="0.36" cy="0.28" r="0.8">
    <stop offset="0" stop-color="#ffd98a"/><stop offset="0.38" stop-color="#ff9d3c"/>
    <stop offset="0.8" stop-color="#f2602a"/><stop offset="1" stop-color="#cf3f24"/></radialGradient>
  <radialGradient id="eye" cx="0.42" cy="0.35" r="0.75">
    <stop offset="0.6" stop-color="#fff"/><stop offset="1" stop-color="#cfd9ea"/></radialGradient>
  <filter id="soft" x="-30%" y="-30%" width="160%" height="160%"><feGaussianBlur stdDeviation="9"/></filter>
</defs>`;

const background = `<rect width="1024" height="1024" fill="url(#sky)"/>
  <g fill="#fff" opacity="0.55">
    <circle cx="120" cy="850" r="120"/><circle cx="270" cy="900" r="150"/><circle cx="440" cy="970" r="130"/>
    <circle cx="920" cy="870" r="140"/><circle cx="760" cy="950" r="130"/><circle cx="600" cy="1000" r="110"/></g>
  <g fill="#fff" opacity="0.28">
    <circle cx="190" cy="200" r="46"/><circle cx="845" cy="175" r="62"/><circle cx="880" cy="560" r="34"/></g>`;

// The bubble, centred on (0, 0) with radius 300, and three "pop" strokes at its top right.
const bubble = `<ellipse cx="0" cy="26" rx="296" ry="292" fill="#123c78" opacity="0.35" filter="url(#soft)"/>
  <circle r="300" fill="url(#body)"/>
  <ellipse cx="-112" cy="-206" rx="92" ry="42" transform="rotate(-28 -112 -206)" fill="#fff" opacity="0.65"/>
  <circle cx="-102" cy="-40" r="98" fill="url(#eye)"/><circle cx="102" cy="-40" r="98" fill="url(#eye)"/>
  <circle cx="-74" cy="-58" r="49" fill="#14141f"/><circle cx="130" cy="-58" r="49" fill="#14141f"/>
  <circle cx="-57" cy="-76" r="16" fill="#fff"/><circle cx="147" cy="-76" r="16" fill="#fff"/>
  <path d="M -98 112 Q 0 150 98 112 Q 78 222 0 222 Q -78 222 -98 112 Z" fill="#7c1c1c"/>
  <path d="M -56 194 Q 0 150 56 194 Q 32 222 0 222 Q -32 222 -56 194 Z" fill="#ff7c7c"/>
  <g stroke="#fff" stroke-width="32" stroke-linecap="round">
    <path d="M 170 -302 L 196 -352"/><path d="M 247 -247 L 292 -290"/><path d="M 302 -170 L 352 -196"/></g>`;

// One-colour version for Android's themed icons: the launcher uses only its shape, so the face is cut out.
const monochrome = `<mask id="face"><rect x="-512" y="-512" width="1024" height="1024" fill="#fff"/>
    <circle cx="-102" cy="-40" r="88" fill="#000"/><circle cx="102" cy="-40" r="88" fill="#000"/>
    <circle cx="-74" cy="-58" r="46" fill="#fff"/><circle cx="130" cy="-58" r="46" fill="#fff"/>
    <path d="M -98 112 Q 0 150 98 112 Q 78 222 0 222 Q -78 222 -98 112 Z" fill="#000"/></mask>
  <circle r="300" fill="#fff" mask="url(#face)"/>
  <g stroke="#fff" stroke-width="32" stroke-linecap="round">
    <path d="M 170 -302 L 196 -352"/><path d="M 247 -247 L 292 -290"/><path d="M 302 -170 L 352 -196"/></g>`;

const svg = body => `<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024">${defs}${body}</svg>`;
const at = (scale, art = bubble) => `<g transform="translate(512 520) scale(${scale})">${art}</g>`;

const outputs = [
  // Android adaptive layers: launchers mask them, and only a centred circle of 66/108 is always visible.
  ['Assets/_Game/Editor/AppIcon/icon-background.png', 1024, background],
  ['Assets/_Game/Editor/AppIcon/icon-foreground.png', 1024, at(0.8)],
  ['Assets/_Game/Editor/AppIcon/icon-monochrome.png', 1024, at(0.8, monochrome)],
  // Full square: iOS and old Android icon slots, and the Google Play listing. Google asks for a PNG with an alpha
  // channel, and Chrome only writes one when something is not fully opaque, hence the invisible 0.997 there.
  ['Assets/_Game/Editor/AppIcon/icon-full.png', 1024, background + at(1.2)],
  ['Store/icon/play-store-icon-512.png', 512, `<g opacity="0.997">${background}${at(1.2)}</g>`],
];

const temp = mkdtempSync(join(tmpdir(), 'vstap-icon-'));
try {
  for (const [file, size, body] of outputs) {
    const page = join(temp, 'icon.html');
    writeFileSync(page, `<style>*{margin:0}svg{display:block;width:${size}px;height:${size}px}</style>${svg(body)}`);
    execFileSync(chrome, ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--force-device-scale-factor=1',
      `--user-data-dir=${join(temp, 'profile')}`, '--default-background-color=00000000', `--window-size=${size},${size}`,
      `--screenshot=${resolve(file)}`, pathToFileURL(page).href], { stdio: 'ignore' });
    if (!existsSync(file)) throw new Error(`Chrome did not write ${file}`);
    console.log(file);
  }
} finally {
  rmSync(temp, { recursive: true, force: true, maxRetries: 5, retryDelay: 300 });
}
