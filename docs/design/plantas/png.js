// Converte cada SVG da pasta svg/ em PNG (escala 2) usando o Chromium do Playwright.
// Uso: node png.js <pasta de saída>
const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');
(async () => {
  const dir = process.argv[2] || '.';
  const svgDir = path.join(dir, 'svg');
  const pngDir = path.join(dir, 'png');
  fs.mkdirSync(pngDir, { recursive: true });
  const browser = await chromium.launch();
  const page = await browser.newPage({ deviceScaleFactor: 2 });
  for (const f of fs.readdirSync(svgDir).filter(f => f.endsWith('.svg'))) {
    const svg = fs.readFileSync(path.join(svgDir, f), 'utf8');
    const w = +svg.match(/width="(\d+)"/)[1], h = +svg.match(/height="(\d+)"/)[1];
    await page.setViewportSize({ width: w, height: h });
    await page.setContent(`<html><body style="margin:0">${svg}</body></html>`);
    await page.screenshot({ path: path.join(pngDir, f.replace('.svg', '.png')), clip: { x: 0, y: 0, width: w, height: h } });
  }
  await browser.close();
})();
