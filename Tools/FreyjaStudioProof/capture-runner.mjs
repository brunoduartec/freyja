import { chromium } from "playwright-core";

export async function renderAttachment(origin, manifest, document, parameters) {
  const browser = await chromium.launch({
    ...(process.env.STUDIO_CHROME_PATH ? { executablePath: process.env.STUDIO_CHROME_PATH } : { channel: "chrome" }),
    headless: process.env.STUDIO_CAPTURE_VISIBLE !== "1",
    timeout: 10_000,
  });
  try {
    const page = await browser.newPage({ viewport: { width: 640, height: 480 } });
    await page.route("**/*", route =>
      new URL(route.request().url()).origin === origin ? route.continue() : route.abort());
    await page.goto(origin + "/capture-preview.html", { timeout: 10_000 });
    await page.waitForFunction(() => typeof window.renderAttachment === "function", { timeout: 10_000 });
    return await page.evaluate(async request => {
      let timer;
      try {
        return await Promise.race([
          window.renderAttachment(request),
          new Promise((_, reject) => {
            timer = setTimeout(() => reject(new Error("Tempo limite da captura.")), 12_000);
          }),
        ]);
      } finally {
        clearTimeout(timer);
      }
    }, { manifest, document, parameters });
  } finally {
    await browser.close();
  }
}
