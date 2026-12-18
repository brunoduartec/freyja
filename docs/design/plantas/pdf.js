// Junta todos os SVG num PDF vetorial, uma construção por página, na ordem de dados.py.
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
(async () => {
  const dir = process.argv[2] || '.';
  const ordem = JSON.parse(fs.readFileSync(path.join(dir, 'plantas.json'), 'utf8')).construcoes.map(c => c.id);
  let html = '<html><head><style>@page{margin:8mm} body{margin:0} .pg{page-break-after:always;display:flex;align-items:center;justify-content:center;height:190mm} svg{max-width:100%;max-height:100%;height:auto;width:auto}</style></head><body>';
  for (const id of ordem) {
    let svg = fs.readFileSync(path.join(dir, 'svg', id + '.svg'), 'utf8');
    const w = svg.match(/width="(\d+)"/)[1], h = svg.match(/height="(\d+)"/)[1];
    svg = svg.replace(`width="${w}" height="${h}"`, `width="100%" height="100%" preserveAspectRatio="xMidYMid meet"`);
    html += `<div class="pg">${svg}</div>`;
  }
  html += '</body></html>';
  const browser = await chromium.launch();
  const page = await browser.newPage();
  await page.setContent(html);
  await page.pdf({ path: path.join(dir, 'plantas-freyja.pdf'), format: 'A4', landscape: true, printBackground: true });
  await browser.close();
})();
