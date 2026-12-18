/**
 * Exports curated MIT-licensed animations from a local patch-gg/pixelfx checkout
 * into Assets/Resources/PixelFX/<cat>/<name>.png + .json (<= 2048x2048, transparent background).
 *
 * Usage: node tools/export_pixelfx.mjs <path-to-pixelfx-repo>
 */
import { mkdirSync, writeFileSync, copyFileSync, existsSync } from "node:fs";
import { join, dirname, resolve } from "node:path";
import { pathToFileURL } from "node:url";

const repoDir = resolve(process.argv[2] || "");
if (!repoDir || !existsSync(join(repoDir, "tools", "lib", "fxlib.mjs"))) {
  console.error("Usage: node tools/export_pixelfx.mjs <path-to-pixelfx-repo>");
  process.exit(1);
}

const fxlib = await import(pathToFileURL(join(repoDir, "tools", "lib", "fxlib.mjs")).href);
const core = await import(pathToFileURL(join(repoDir, "src", "core", "index.js")).href);

const outRoot = resolve("Assets", "Resources", "PixelFX");
mkdirSync(outRoot, { recursive: true });
for (const doc of ["LICENSE", "NOTICE.md"]) {
  const src = join(repoDir, doc);
  if (existsSync(src)) copyFileSync(src, join(outRoot, doc + ".txt"));
}

// Curated effects & target FPS keeping every sheet <= 2048px wide/tall
const EXPORTS = [
  { id: "fire/campfire", fps: 10, cols: 6, frontOnly: false },
  { id: "melee/sword-slash", fps: 22, cols: 5, frontOnly: false },
  { id: "melee/heavy-cleave", fps: 12, cols: 5, frontOnly: false },
  { id: "nature/spore-burst", fps: 10, cols: 6, frontOnly: false },
  { id: "nature/healing-bloom", fps: 10, cols: 6, frontOnly: false },
  { id: "water/ripples", fps: 12, cols: 5, frontOnly: true },
  { id: "water/rain-splash", fps: 12, cols: 5, frontOnly: true },
  { id: "critters/butterfly", fps: 10, cols: 6, frontOnly: false },
  { id: "weather/rain", fps: 6, cols: 6, frontOnly: true },
  { id: "weather/falling-leaves", fps: 5, cols: 6, frontOnly: true },
  { id: "weather/fireflies", fps: 5, cols: 6, frontOnly: true },
  { id: "weather/storm", fps: 6, cols: 6, frontOnly: true },
];

for (const cfg of EXPORTS) {
  const fx = await fxlib.loadEffect(cfg.id);
  const { meta } = fx;
  const [W, H] = meta.size;
  const [OX, OY] = meta.origin;
  const fps = cfg.fps;
  const n = Math.max(1, Math.round(meta.duration * fps) + (meta.loop ? 0 : 1));
  const inst = core.createFx(fx.mod, { x: OX, y: OY });
  const frameBuf = core.createFrame(W, H, 0, 0);
  const renderedFrames = [];

  for (let i = 0; i < n; i++) {
    if (i > 0) inst.update(1 / fps);
    core.clearFrame(frameBuf);
    if (cfg.frontOnly) {
      // Skip dark sky/haze backdrop in drawBack; render crisp transparent foreground elements
      inst.draw(frameBuf, "front");
    } else {
      inst.draw(frameBuf);
    }
    const rgba = core.composite(frameBuf, new Uint8ClampedArray(W * H * 4), null);
    renderedFrames.push({ t: i / fps, clear: rgba });
  }

  const cols = cfg.cols;
  const sheet = fxlib.spriteSheet(fx, { w: W, h: H, fps, n, frames: renderedFrames, margin: 0 }, cfg.id.split("/")[1], cols);
  const sheetCols = sheet.json.meta.pixelfx.columns;
  const sheetRows = Math.ceil(n / sheetCols);
  const outPng = join(outRoot, cfg.id + ".png");
  const outJson = join(outRoot, cfg.id + ".json");
  mkdirSync(dirname(outPng), { recursive: true });
  fxlib.save(outPng, sheet.png);
  // Rename .json -> .json (Unity loads TextAsset cleanly)
  writeFileSync(outJson, JSON.stringify({
    id: cfg.id,
    fps,
    loop: !!meta.loop,
    frames: n,
    columns: sheetCols,
    rows: sheetRows,
    frameW: W,
    frameH: H,
    pivotX: OX,
    pivotY: OY,
  }, null, 1));
  console.log(`${cfg.id}: ${n} frames (${W}x${H}), grid ${sheetCols}x${sheetRows}, sheet ${sheetCols * W}x${sheetRows * H}`);
}
