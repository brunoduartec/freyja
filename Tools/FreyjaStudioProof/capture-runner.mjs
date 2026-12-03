import { chromium } from "playwright-core";

// Captura de encaixe e de ação usam a mesma página headless; só muda a função chamada na página.
export function renderAttachment(origin, manifest, document, parameters) {
  return renderInPage(origin, "renderAttachment", { manifest, document, parameters });
}

// Captura de ação (spec 116): payload com ação, clips e prop publicados, instante e vista.
export function renderAction(origin, payload) {
  return renderInPage(origin, "renderAction", payload);
}

// Captura de perfil de interação (spec 134): objeto, marcadores e a ação no ponto de uso do slot.
export function renderInteraction(origin, payload) {
  return renderInPage(origin, "renderInteraction", payload);
}

async function renderInPage(origin, functionName, payload) {
  const containerChromium = Boolean(process.env.STUDIO_CHROME_PATH);
  const captureOrigin = process.env.STUDIO_CAPTURE_ORIGIN ?? origin;
  const browser = await chromium.launch({
    ...(process.env.STUDIO_CHROME_PATH ? { executablePath: process.env.STUDIO_CHROME_PATH } : { channel: "chrome" }),
    headless: process.env.STUDIO_CAPTURE_VISIBLE !== "1",
    timeout: 10_000,
    ...(containerChromium ? { args: [
      "--no-sandbox",
      "--disable-dev-shm-usage",
      "--enable-webgl",
      "--ignore-gpu-blocklist",
      "--use-gl=angle",
      "--use-angle=swiftshader",
      "--enable-unsafe-swiftshader",
    ] } : {}),
  });
  try {
    const page = await browser.newPage({ viewport: { width: 640, height: 480 } });
    await page.route("**/*", route =>
      new URL(route.request().url()).origin === captureOrigin ? route.continue() : route.abort());
    await page.goto(captureOrigin + "/capture-preview.html", { timeout: 10_000 });
    await page.waitForFunction((name) => typeof window[name] === "function", functionName, { timeout: 10_000 });
    if (containerChromium) {
      const webglAvailable = await page.evaluate(() => {
        const canvas = document.createElement("canvas");
        return Boolean(canvas.getContext("webgl2") || canvas.getContext("webgl"));
      });
      if (!webglAvailable) throw new Error("WebGL indisponível no Chromium ARM64; a captura requer WebGL ou SwiftShader funcional.");
    }
    return await page.evaluate(async ({ name, request }) => {
      let timer;
      try {
        return await Promise.race([
          window[name](request),
          new Promise((_, reject) => {
            timer = setTimeout(() => reject(new Error("Tempo limite da captura.")), 12_000);
          }),
        ]);
      } finally {
        clearTimeout(timer);
      }
    }, { name: functionName, request: payload });
  } finally {
    await browser.close();
  }
}
