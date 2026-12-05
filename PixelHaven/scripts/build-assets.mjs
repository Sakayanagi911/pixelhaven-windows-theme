#!/usr/bin/env node
/**
 * PixelHaven V3.1 — Retro Anime Arcade Asset Builder
 * Generates:
 *  - 15 Retro Pixel Windows Cursors (.cur + animated .ani)
 *  - 18 Multi-Resolution Pixel-Art Windows Icons (.ico: 16/32/48 DIB + 256 PNG)
 *    including signature PixelHaven handheld logo, 3-preset global folder shapes (closed/open),
 *    and everyday special folders (Documents, Downloads, Pictures, Music, Videos, Games, Code)
 *  - High-res PixelHaven Logo PNG (512x512)
 *  - 3 Browser Header Theme Frame & Toolbar PNG textures
 *  - 9 Cozy 16-bit SNES/GBA Lo-Fi System Sounds (.wav)
 */

import fs from 'fs';
import path from 'path';
import zlib from 'zlib';
import { fileURLToPath } from 'url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const CURSORS_DIR = path.join(ROOT, 'cursors');
const ICONS_DIR = path.join(ROOT, 'icons');
const SOUNDS_DIR = path.join(ROOT, 'sounds');
const ARTWORK_DIR = path.join(ROOT, 'artwork');
const BROWSER_DIR = path.join(ROOT, 'apps', 'browser');

for (const dir of [
  CURSORS_DIR, ICONS_DIR, SOUNDS_DIR, ARTWORK_DIR,
  path.join(BROWSER_DIR, 'HeaderTheme-TwilightArcade', 'images'),
  path.join(BROWSER_DIR, 'HeaderTheme-SakuraJRPG', 'images'),
  path.join(BROWSER_DIR, 'HeaderTheme-CozyNeon', 'images'),
]) {
  fs.mkdirSync(dir, { recursive: true });
}

// ============================================================================
// 1. PURE JS PIXEL CANVAS + PNG + DIB + CUR + ANI + MULTI-SIZE ICO ENCODERS
// ============================================================================

function hexToRgba(hex, alpha = 255) {
  const clean = hex.replace('#', '');
  const r = parseInt(clean.slice(0, 2), 16);
  const g = parseInt(clean.slice(2, 4), 16);
  const b = parseInt(clean.slice(4, 6), 16);
  const a = clean.length === 8 ? parseInt(clean.slice(6, 8), 16) : alpha;
  return [r, g, b, a];
}

class PixelCanvas {
  constructor(width, height) {
    this.width = width;
    this.height = height;
    this.data = new Uint8Array(width * height * 4);
  }

  set(x, y, rgba) {
    x = Math.floor(x);
    y = Math.floor(y);
    if (x < 0 || y < 0 || x >= this.width || y >= this.height) return;
    const idx = (y * this.width + x) * 4;
    const [r, g, b, a] = rgba;
    if (a === 255 || this.data[idx + 3] === 0) {
      this.data[idx] = r;
      this.data[idx + 1] = g;
      this.data[idx + 2] = b;
      this.data[idx + 3] = a;
    } else if (a > 0) {
      const sa = a / 255;
      const da = this.data[idx + 3] / 255;
      const outA = sa + da * (1 - sa);
      this.data[idx] = Math.round((r * sa + this.data[idx] * da * (1 - sa)) / outA);
      this.data[idx + 1] = Math.round((g * sa + this.data[idx + 1] * da * (1 - sa)) / outA);
      this.data[idx + 2] = Math.round((b * sa + this.data[idx + 2] * da * (1 - sa)) / outA);
      this.data[idx + 3] = Math.round(outA * 255);
    }
  }

  clearPx(x, y) {
    if (x < 0 || y < 0 || x >= this.width || y >= this.height) return;
    this.data[(y * this.width + x) * 4 + 3] = 0;
  }

  get(x, y) {
    if (x < 0 || y < 0 || x >= this.width || y >= this.height) return [0, 0, 0, 0];
    const idx = (y * this.width + x) * 4;
    return [this.data[idx], this.data[idx + 1], this.data[idx + 2], this.data[idx + 3]];
  }

  rect(x, y, w, h, color) {
    const rgba = Array.isArray(color) ? color : hexToRgba(color);
    for (let dy = 0; dy < h; dy++) {
      for (let dx = 0; dx < w; dx++) this.set(x + dx, y + dy, rgba);
    }
  }

  drawGrid(rows, palette, ox = 0, oy = 0, scale = 1) {
    for (let y = 0; y < rows.length; y++) {
      const row = rows[y];
      for (let x = 0; x < row.length; x++) {
        const ch = row[x];
        if (ch === '.' || ch === ' ') continue;
        const color = palette[ch];
        if (!color) continue;
        const rgba = Array.isArray(color) ? color : hexToRgba(color);
        for (let sy = 0; sy < scale; sy++) {
          for (let sx = 0; sx < scale; sx++) this.set(ox + x * scale + sx, oy + y * scale + sy, rgba);
        }
      }
    }
  }

  scaleNearest(targetW, targetH) {
    const out = new PixelCanvas(targetW, targetH);
    for (let y = 0; y < targetH; y++) {
      const sy = Math.floor((y * this.height) / targetH);
      for (let x = 0; x < targetW; x++) {
        const sx = Math.floor((x * this.width) / targetW);
        out.set(x, y, this.get(sx, sy));
      }
    }
    return out;
  }

  downsampleBox(targetW, targetH) {
    const out = new PixelCanvas(targetW, targetH);
    const scaleX = this.width / targetW;
    const scaleY = this.height / targetH;
    for (let y = 0; y < targetH; y++) {
      for (let x = 0; x < targetW; x++) {
        let r = 0, g = 0, b = 0, a = 0, count = 0, aWeight = 0;
        const y0 = Math.floor(y * scaleY);
        const y1 = Math.max(y0 + 1, Math.floor((y + 1) * scaleY));
        const x0 = Math.floor(x * scaleX);
        const x1 = Math.max(x0 + 1, Math.floor((x + 1) * scaleX));
        for (let py = y0; py < y1; py++) {
          for (let px = x0; px < x1; px++) {
            const [pr, pg, pb, pa] = this.get(px, py);
            r += pr * pa; g += pg * pa; b += pb * pa;
            a += pa; aWeight += pa; count++;
          }
        }
        const avgA = Math.round(a / count);
        if (aWeight > 0) {
          out.set(x, y, [Math.round(r / aWeight), Math.round(g / aWeight), Math.round(b / aWeight), avgA]);
        }
      }
    }
    return out;
  }

  addSoftShadow(dx = 1, dy = 1, alpha = 75) {
    const copy = new PixelCanvas(this.width, this.height);
    for (let y = 0; y < this.height; y++) {
      for (let x = 0; x < this.width; x++) {
        const [, , , a] = this.get(x, y);
        if (a > 128) copy.set(x + dx, y + dy, [16, 14, 30, alpha]);
      }
    }
    for (let y = 0; y < this.height; y++) {
      for (let x = 0; x < this.width; x++) {
        const px = this.get(x, y);
        if (px[3] > 0) copy.set(x, y, px);
      }
    }
    return copy;
  }
}

// 5x7 Pixel Bitmap Font helper
const PIXEL_FONT = {
  'I': ['111','010','010','010','010','010','111'],
  'L': ['1000','1000','1000','1000','1000','1000','1111'],
  'H': ['1001','1001','1001','1111','1001','1001','1001'],
  'A': ['0110','1001','1001','1111','1001','1001','1001'],
  'M': ['10001','11011','10101','10001','10001','10001','10001'],
  'P': ['1110','1001','1001','1110','1000','1000','1000'],
  '1': ['010','110','010','010','010','010','111'],
  'R': ['1110','1001','1001','1110','1010','1001','1001'],
  'E': ['1111','1000','1000','1110','1000','1000','1111'],
  'T': ['11111','00100','00100','00100','00100','00100','00100'],
  'O': ['0110','1001','1001','1001','1001','1001','0110'],
  'S': ['0111','1000','1000','0110','0001','0001','1110'],
  'K': ['1001','1010','1100','1010','1001','1001','1001'],
  'U': ['1001','1001','1001','1001','1001','1001','0110'],
  'N': ['1001','1101','1011','1001','1001','1001','1001'],
  'C': ['0111','1000','1000','1000','1000','1000','0111'],
  'D': ['1110','1001','1001','1001','1001','1001','1110'],
  'G': ['0111','1000','1000','1011','1001','1001','0111'],
  'J': ['0011','0001','0001','0001','1001','1001','0110'],
  ' ': ['00','00','00','00','00','00','00'],
  '/': ['0001','0001','0010','0010','0100','1000','1000'],
  ':': ['0','0','1','0','1','0','0'],
  '-': ['000','000','000','111','000','000','000'],
  '*': ['000','101','010','111','010','101','000'],
};

function drawPixelText(canvas, text, x, y, color, scale = 1, shadowColor = null) {
  let cx = x;
  for (const ch of text.toUpperCase()) {
    const g = PIXEL_FONT[ch] || PIXEL_FONT[' '];
    for (let r = 0; r < g.length; r++) {
      for (let c = 0; c < g[r].length; c++) {
        if (g[r][c] === '1') {
          if (shadowColor) canvas.rect(cx + c * scale + scale, y + r * scale + scale, scale, scale, shadowColor);
          canvas.rect(cx + c * scale, y + r * scale, scale, scale, color);
        }
      }
    }
    cx += (g[0].length + 1) * scale;
  }
  return cx - x;
}

const CRC_TABLE = new Uint32Array(256);
for (let i = 0; i < 256; i++) {
  let c = i;
  for (let k = 0; k < 8; k++) c = (c & 1) ? (0xedb88320 ^ (c >>> 1)) : (c >>> 1);
  CRC_TABLE[i] = c >>> 0;
}
function crc32(buf) {
  let c = 0xffffffff;
  for (let i = 0; i < buf.length; i++) c = CRC_TABLE[(c ^ buf[i]) & 0xff] ^ (c >>> 8);
  return (c ^ 0xffffffff) >>> 0;
}
function pngChunk(type, data) {
  const len = Buffer.alloc(4);
  len.writeUInt32BE(data.length, 0);
  const typeBuf = Buffer.from(type, 'ascii');
  const crcBuf = Buffer.alloc(4);
  crcBuf.writeUInt32BE(crc32(Buffer.concat([typeBuf, data])), 0);
  return Buffer.concat([len, typeBuf, data, crcBuf]);
}
function encodePNG(canvas) {
  const sig = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]);
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(canvas.width, 0);
  ihdr.writeUInt32BE(canvas.height, 4);
  ihdr[8] = 8; ihdr[9] = 6;
  const stride = canvas.width * 4;
  const raw = Buffer.alloc((stride + 1) * canvas.height);
  for (let y = 0; y < canvas.height; y++) {
    raw[y * (stride + 1)] = 0;
    raw.set(canvas.data.subarray(y * stride, (y + 1) * stride), y * (stride + 1) + 1);
  }
  return Buffer.concat([sig, pngChunk('IHDR', ihdr), pngChunk('IDAT', zlib.deflateSync(raw, { level: 8 })), pngChunk('IEND', Buffer.alloc(0))]);
}

function encodeDibPayload(canvas) {
  const w = canvas.width, h = canvas.height;
  const dibHeader = Buffer.alloc(40);
  dibHeader.writeUInt32LE(40, 0);
  dibHeader.writeInt32LE(w, 4);
  dibHeader.writeInt32LE(h * 2, 8);
  dibHeader.writeUInt16LE(1, 12);
  dibHeader.writeUInt16LE(32, 14);
  dibHeader.writeUInt32LE(0, 16);
  dibHeader.writeUInt32LE(w * h * 4, 20);
  const xorMask = Buffer.alloc(w * h * 4);
  const andRowBytes = Math.ceil(w / 32) * 4;
  const andMask = Buffer.alloc(andRowBytes * h);
  for (let y = 0; y < h; y++) {
    const dstY = h - 1 - y;
    for (let x = 0; x < w; x++) {
      const [r, g, b, a] = canvas.get(x, y);
      const di = (dstY * w + x) * 4;
      xorMask[di] = b; xorMask[di + 1] = g; xorMask[di + 2] = r; xorMask[di + 3] = a;
      if (a < 16) andMask[dstY * andRowBytes + (x >> 3)] |= 1 << (7 - (x & 7));
    }
  }
  return Buffer.concat([dibHeader, xorMask, andMask]);
}

function encodeCurBuffer(canvas, hotX = 0, hotY = 0) {
  const payload = encodeDibPayload(canvas);
  const header = Buffer.alloc(6);
  header.writeUInt16LE(0, 0); header.writeUInt16LE(2, 2); header.writeUInt16LE(1, 4);
  const entry = Buffer.alloc(16);
  entry[0] = canvas.width >= 256 ? 0 : canvas.width;
  entry[1] = canvas.height >= 256 ? 0 : canvas.height;
  entry.writeUInt16LE(hotX, 4); entry.writeUInt16LE(hotY, 6);
  entry.writeUInt32LE(payload.length, 8); entry.writeUInt32LE(22, 12);
  return Buffer.concat([header, entry, payload]);
}

function encodeAniBuffer(frames, jiffies = 7) {
  const anih = Buffer.alloc(36);
  anih.writeUInt32LE(36, 0); anih.writeUInt32LE(frames.length, 4); anih.writeUInt32LE(frames.length, 8);
  anih.writeUInt32LE(jiffies, 28); anih.writeUInt32LE(1, 32);
  const riff = (id, data) => {
    const h = Buffer.alloc(8); h.write(id, 0, 4, 'ascii'); h.writeUInt32LE(data.length, 4);
    return Buffer.concat([h, data, data.length % 2 ? Buffer.alloc(1) : Buffer.alloc(0)]);
  };
  const fram = Buffer.concat([Buffer.from('fram', 'ascii'), ...frames.map((f) => riff('icon', f))]);
  return riff('RIFF', Buffer.concat([Buffer.from('ACON', 'ascii'), riff('anih', anih), riff('LIST', fram)]));
}

function encodeMultiIco(base32) {
  const sizes = [16, 32, 48, 256];
  const frames = sizes.map((sz) => {
    const c = sz === 16 ? base32.downsampleBox(16, 16) : sz === 32 ? base32 : base32.scaleNearest(sz, sz);
    return { sz, buf: sz === 256 ? encodePNG(c) : encodeDibPayload(c) };
  });
  const header = Buffer.alloc(6);
  header.writeUInt16LE(0, 0); header.writeUInt16LE(1, 2); header.writeUInt16LE(frames.length, 4);
  let off = 6 + frames.length * 16;
  const entries = frames.map(({ sz, buf }) => {
    const e = Buffer.alloc(16);
    e[0] = sz >= 256 ? 0 : sz; e[1] = sz >= 256 ? 0 : sz;
    e.writeUInt16LE(1, 4); e.writeUInt16LE(32, 6);
    e.writeUInt32LE(buf.length, 8); e.writeUInt32LE(off, 12);
    off += buf.length;
    return e;
  });
  return Buffer.concat([header, ...entries, ...frames.map((f) => f.buf)]);
}

// ============================================================================
// 2. RETRO PIXEL CURSORS (15 Cursors: 13 .cur + 2 animated .ani)
// ============================================================================
const CP = {
  O: '#161626', W: '#FAF7FF', S: '#D9D3F5', C: '#FF7A90', D: '#D95370',
  M: '#64E2C6', T: '#35B29A', G: '#FFD166', A: '#E09F3E', B: '#82B1FF', P: '#B388FF', H: '#FFF2C6',
};
const CUR_GRIDS = {
  'Arrow.cur': [['O...............','OO..............','OWO.............','OWWO............','OWCWO...........','OWCCWO..........','OWCMMWO.........','OWCMMMWO........','OWCCMMMWO.......','OWWCCSWWOO......','OWWSSOOOOO......','OWO.OWO.........','OO..OWWO........','O....OWO........','.....OWWO.......','......OO........'], 1, 1],
  'Hand.cur': [['.....OO.........','....OWWO........','....OWWO........','....OWWO........','....OWWOOO......','....OWWOWWOO....','..OOOWWOWWOWOO..','.OWWOCWWOWWOWO..','.OWWCCWWSSWWWO..','..OWWCWWWWWWWO..','...OWWWWWWWWWO..','...OWWMMMMWWWO..','....OWWMMWWWO...','....OCCCCCCOO...','.....OOOOOOO....','................'], 10, 1],
  'Help.cur': [['O...............','OO..............','OWO.............','OWWO............','OWCWO...........','OWCCWO...OOOOO..','OWCMMWO.OGGGGGO.','OWCMMMWOGGWWGGO.','OWWCSOOOGAGGWGO.','OWO.OWO.OAGGAGO.','OO...OO.OAGWAGO.','........OAAAGGO.','........OGGWAGO.','........OAAAAAO.','.........OOOOO..','................'], 1, 1],
  'Cross.cur': [['.......OO.......','......OMMO......','......OMMO......','......OMMO......','......OSSO......','.......OO.......','.OOOO......OOOO.','OMMMS..OO..SMMMO','OMMMS.OCCO.SMMMO','.OOOO..OO..OOOO.','.......OO.......','......OSSO......','......OMMO......','......OMMO......','......OMMO......','.......OO.......'], 15, 15],
  'IBeam.cur': [['....OOO..OOO....','...OWWWOOWWWO...','....OOOWWOOO....','......OWWO......','......OMMO......','......OMMO......','......OWWO......','......OWWO......','......OWWO......','......OWWO......','......OMMO......','......OMMO......','......OWWO......','....OOOWWOOO....','...OWWWOOWWWO...','....OOO..OOO....'], 15, 15],
  'NWPen.cur': [['...........OO...','..........OGGO..','.........OGCCGO.','........OCCCCO..','.......OCCDWCO..','......OWWWCDO...','.....OWWMWWO....','....OWWMMWO.....','...OWWMMWO......','..OWWSSWO.......','..OWWSWO........','.OGWWWO.........','.OGGWO..........','OAGGO...........','OOAO............','OO..............'], 1, 30],
  'No.cur': [['....OOOOOOOO....','..OOCCCCCCCCOO..','.OCCCCWWWWCCCCO.','.OCCWOOOOOOWCCO.','OCCOO......OOCCO','OCWOO.......OWCO','OCWO.OO......OCO','OCWO..OO.....OCO','OCWO...OO....OCO','OCWO....OO...OCO','OCWO.....OO.OWCO','OCCOO.....OOOCCO','.OCCWOOOOOOWCCO.','.OCCCCDDDDCCCCO.','..OODDDDDDDDOO..','....OOOOOOOO....'], 15, 15],
  'SizeNS.cur': [['.......OO.......','......OWWO......','.....OWMMWO.....','....OWMMMMWO....','...OOWMMMMWOO...','.....OOWWOO.....','......OWWO......','......OCCO......','......OCCO......','......OWWO......','.....OOWWOO.....','...OOWMMMMWOO...','....OWMMMMWO....','.....OWMMWO.....','......OWWO......','.......OO.......'], 15, 15],
  'SizeWE.cur': [['................','................','................','....O......O....','...OWO....OWO...','..OWMOO..OOMWO..','.OWMMOOOOOOMMWO.','OWMMMWWCCWWMMMWO','OWMMMWWCCWWMMMWO','.OWMMOOOOOOMMWO.','..OWMOO..OOMWO..','...OWO....OWO...','....O......O....','................','................','................'], 15, 15],
  'SizeNWSE.cur': [['.OOOOOO.........','.OWMMWOO........','.OMMMWO.........','.OMMWWO.........','.OWWOCWO........','.OO..OCWO.......','......OCWO......','.......OCWO.....','........OCWO....','.........OCWO...','..........OWWOO.','.........OWMMWO.','.........OWMMMO.','........OOWMMWO.','.........OOOOOO.','................'], 15, 15],
  'SizeAll.cur': [['.......OO.......','......OWWO......','.....OWMMWO.....','....OOWMMWOO....','......OWWO......','..OO..OWWO..OO..','.OWWOOOWWOOOWWO.','OWMMWWWCCWWWMMWO','OWMMWWWCCWWWMMWO','.OWWOOOWWOOOWWO.','..OO..OWWO..OO..','......OWWO......','....OOWMMWOO....','.....OWMMWO.....','......OWWO......','.......OO.......'], 15, 15],
  'UpArrow.cur': [['.......OO.......','......OWWO......','.....OWCCWO.....','....OWCCCCWO....','...OWCCMMCCWO...','..OWCCMMMMCCWO..','.OOWWMMMMMMWWOO.','....OOOWWOOO....','......OWWO......','......OWWO......','......OMMO......','......OMMO......','......OWWO......','......OWWO......','......OOOO......','................'], 15, 1],
};
CUR_GRIDS['SizeNESW.cur'] = [CUR_GRIDS['SizeNWSE.cur'][0].map((r) => r.split('').reverse().join('')), 15, 15];

function buildCursors() {
  for (const [name, [grid, hx, hy]] of Object.entries(CUR_GRIDS)) {
    const c = new PixelCanvas(32, 32);
    c.drawGrid(grid, CP, 0, 0, 2);
    fs.writeFileSync(path.join(CURSORS_DIR, name), encodeCurBuffer(c.addSoftShadow(), hx, hy));
  }
  const smallArrow = ['O.........','OO........','OWO.......','OWWO......','OWCWO.....','OWCMWO....','OWCMMWO...','OWCCSOOO..','OWO.OWO...','OO...OO...'];
  const coinFrames = [
    ['..OOOO..','.OGHHGO.','OGHGGAGO','OGGWGAGO','OGGWGAGO','OGAGGAGO','.OAAAOO.','..OOOO..'],
    ['..OOOO..','.OGGGGO.','OGHGGAGO','OGGWGAGO','OGGWGAGO','OGAGGAGO','.OAAAOO.','..OOOO..'],
    ['...OO...','..OGGO..','.OGHAGO.','.OGWAGO.','.OGWAGO.','.OAAGGO.','..OAAO..','...OO...'],
    ['...OO...','...OO...','..OGAO..','..OHAO..','..OGAO..','..OAAO..','...OO...','...OO...'],
    ['...OO...','..OGGO..','.OAGHGO.','.OAGWGO.','.OAGWGO.','.OGGAAO.','..OAAO..','...OO...'],
    ['..OOOO..','.OGGGGO.','OGAGGHGO','OGAGWGGO','OGAGWGGO','OGAGGAGO','.OAAAOO.','..OOOO..'],
    ['..OOOO..','.OGHHGO.','OGHGGAGO','OGGHHAGO','OGGWGAGO','OGAGGAGO','.OAAAOO.','..OOOO..'],
    ['..OOOO..','.OGHHGO.','OGHHGAGO','OGGWGAGO','OGGWGAGO','OGAGGAGO','.OAAAOO.','..OOOO..'],
  ];
  fs.writeFileSync(path.join(CURSORS_DIR, 'AppStarting.ani'), encodeAniBuffer(coinFrames.map((coin, i) => {
    const c = new PixelCanvas(32, 32);
    c.drawGrid(smallArrow, CP, 0, 0, 2);
    c.drawGrid(coin, CP, 15, 14 + (i % 4 < 2 ? 0 : 1), 2);
    if (i === 0 || i === 6) c.rect(28, 12, 2, 2, CP.H);
    return encodeCurBuffer(c.addSoftShadow(1, 1, 70), 1, 1);
  }), 7));

  const waitFrames = [];
  for (let f = 0; f < 8; f++) {
    const c = new PixelCanvas(32, 32);
    const pal = { ...CP, X: f % 2 === 0 ? CP.M : CP.B, W: f % 4 < 2 ? CP.W : CP.H };
    c.drawGrid(['...OO...','..OXXO..','.OXWWXO.','OXWCCWXO','OXCCCCXO','.OXCCXO.','..OXXO..','...OO...'], pal, 8, 8 + Math.round(Math.sin((f / 8) * Math.PI * 2)), 2);
    const cols = [CP.C, CP.G, CP.M, CP.P];
    for (let k = 0; k < 4; k++) {
      const ang = ((f / 8) + k / 4) * Math.PI * 2;
      const sx = Math.round(15 + Math.cos(ang) * 11), sy = Math.round(15 + Math.sin(ang) * 11);
      c.rect(sx - 1, sy - 1, 4, 4, CP.O); c.rect(sx, sy, 2, 2, cols[k]);
    }
    waitFrames.push(encodeCurBuffer(c.addSoftShadow(1, 1, 70), 15, 15));
  }
  fs.writeFileSync(path.join(CURSORS_DIR, 'Wait.ani'), encodeAniBuffer(waitFrames, 7));
  console.log('✓ Generated 15 retro pixel cursors (.cur + .ani)');
}

// ============================================================================
// 3. PIXELHAVEN LOGO + 18 PIXEL-ART FOLDER & SYSTEM ICONS (.ico)
// ============================================================================
const IP = {
  O: '#161626', D: '#242442', S: '#3A3A66', L: '#595994', W: '#FAF7FF',
  C: '#FF7A90', R: '#D44D6E', M: '#64E2C6', T: '#2FA68F', G: '#FFD166',
  A: '#D99330', B: '#82B1FF', N: '#4E7AD1', P: '#F79AC0', V: '#B388FF',
  K: '#7B4F3A', E: '#A66E4E', H: '#FFF4CC', Y: '#5CE1E6', Z: '#FF6EC7',
};

// Stylized Retro-Anime Game Cartridge Folder shape (distinctive stepped pixel silhouette!)
function makeRetroFolder(tabCol, bodyTop, bodyMain, bodyShade, accentCol, isOpen = false) {
  const c = new PixelCanvas(32, 32);
  // Stepped RPG cartridge folder tab on top-left
  c.rect(4, 4, 10, 2, IP.O);
  c.rect(2, 6, 14, 4, IP.O);
  c.rect(4, 6, 10, 3, tabCol);
  c.rect(5, 6, 8, 1, IP.W);
  // Tiny retro status LED on tab
  c.rect(12, 7, 1, 1, accentCol);

  // Back flap
  c.rect(2, 9, 28, 19, IP.O);
  c.rect(3, 10, 26, 17, bodyTop);
  // Glowing retro game cartridge / anime sheet peeking out!
  const peekY = isOpen ? 7 : 9;
  c.rect(6, peekY, 20, isOpen ? 6 : 3, IP.O);
  c.rect(7, peekY + 1, 18, isOpen ? 4 : 2, IP.W);
  c.rect(8, peekY + 1, 16, 1, accentCol);

  // Front pocket (tilted slightly forward when open)
  const frontY = isOpen ? 14 : 12;
  const frontH = isOpen ? 14 : 16;
  c.rect(1, frontY, 30, frontH, IP.O);
  c.rect(2, frontY + 1, 28, frontH - 2, bodyMain);
  c.rect(2, frontY + 1, 28, 2, bodyTop);
  c.rect(2, 26, 28, 1, bodyShade);
  // Stylish retro notch grooves on left & right sides (arcade cartridge grip!)
  c.rect(2, frontY + 4, 2, 1, bodyShade);
  c.rect(2, frontY + 6, 2, 1, bodyShade);
  c.rect(28, frontY + 4, 2, 1, bodyShade);
  c.rect(28, frontY + 6, 2, 1, bodyShade);
  // Glowing bottom accent stripe
  c.rect(5, 25, 22, 1, accentCol);

  // Round corners cleanly
  for (const [px, py] of [[1, frontY], [30, frontY], [1, 27], [30, 27], [2, 9], [29, 9]]) c.clearPx(px, py);
  return c;
}

function buildPixelHavenLogoAndIcons() {
  // 1. SIGNATURE PIXELHAVEN CROWNED ARCADE CREST LOGO (pixelhaven-hub.ico + 512x512 pixelhaven-logo.png)
  {
    const c = new PixelCanvas(32, 32);
    const crestPalette = {
      O: '#161626', G: '#FFD166', H: '#FFF4CC', C: '#FF7A90',
      S: '#2F2C57', M: '#64E2C6', D: '#1B1A33', W: '#FAF7FF',
    };
    c.drawGrid([
      '................................',
      '................................',
      '..........OOOOOGGOOOOO..........',
      '..........OGGOOGGOOGGO..........',
      '..........OGGOOGGOOGGO..........',
      '..........OHHHHHHHHHHO..........',
      '......OOOOOOOOOOOOOOOOOOOO......',
      '.....OOOOOOOOOOOOOOOOOOOOOO.G...',
      '....OCCCCCCCCCCCCCCCCCCCCCCGG...',
      '....OCSSSSSSSSSSSSSSSSSSSSCO....',
      '..HHOCSMSSSSSSSSSSSSSSSSMSCO....',
      '..HHOCDDDDDDDDDDDDDDDDDDDDCO....',
      '....OCDDDDDDDDDDDDDDDDDDDDCO....',
      '....OCDDDDDDDDDDDDDDDDDDDDCO....',
      '....OCDDDDDDDDDDDDDDDDDDDDCO....',
      '....OCDDDDDDDDDDDDDDDDDDDDCO....',
      '....OCDDDDDDDDDDDDDDDDDDDDCO....',
      '....OCDDDDDDDDDDDDDDDDDDDDCO....',
      '....OCDDDDDDDDDDDDDDDDDDDDCOMM..',
      '....OCDDDDDDDDDDDDDDDDDDDDCOMM..',
      '....OCDDDDDDDDDDDDDDDDDDDDCO....',
      '....OCDDDDDDDDDDDDDDDDDDDDCO....',
      '....OCDDDDDDDDDDDDDDDDDDDDCO....',
      '....OCDDDDDDDDDDDDDDDDDDDDCO....',
      '....OCDGDDDDDDDDDDDDDDDDGDCO....',
      '....OCDDDDDDDDDDDDDDDDDDDDCO....',
      '....OCCCCCCCCCCCCCCCCCCCCCCO....',
      '.....OOOOOOOOOOOOOOOOOOOOOO.....',
      '......OOOOOOOOOOOOOOOOOOOO......',
      '................................',
      '................................',
      '................................',
    ], crestPalette, 0, 0, 1);
    // Bold PixelHaven 'P' monogram (same 3-tone W/M/H/G shading as dynamic per-player crests!)
    c.drawGrid([
      'WWWWWWWW..',
      'MMMMMMMMM.',
      'WWMM...MMM',
      'WWMM...MMM',
      'WWMM...MMM',
      'WWMM...MMM',
      'WWMMMMMMM.',
      'WWMMMMMM..',
      'WWMM......',
      'WWMM......',
      'HHHHHH....',
      'GGGGGG....',
      'GGGGGG....',
    ], crestPalette, 11, 11, 1);
    fs.writeFileSync(path.join(ICONS_DIR, 'pixelhaven-hub.ico'), encodeMultiIco(c));
    const logoPng = encodePNG(c.scaleNearest(512, 512));
    fs.writeFileSync(path.join(ARTWORK_DIR, 'pixelhaven-logo.png'), logoPng);
    for (const mirror of [
      path.join(ROOT, 'startpage', 'assets', 'pixelhaven-logo.png'),
      path.join(BROWSER_DIR, 'PixelHaven-StartPage-Extension', 'assets', 'pixelhaven-logo.png'),
      path.join(ROOT, 'apps', 'rainmeter', 'PixelHaven', '@Resources', 'pixelhaven-logo.png'),
    ]) {
      if (fs.existsSync(path.dirname(mirror))) fs.writeFileSync(mirror, logoPng);
    }
  }

  // 3. this-pc.ico — Kawaii Retro CRT Gaming PC + golden 'I' badge on console
  {
    const c = new PixelCanvas(32, 32);
    c.rect(3, 3, 26, 20, IP.O);
    c.rect(4, 4, 24, 18, IP.W);
    c.rect(4, 4, 24, 2, '#FFFFFF');
    c.rect(4, 20, 24, 2, '#C8C2E6');
    c.rect(26, 4, 2, 18, '#C8C2E6');
    c.rect(6, 6, 20, 13, IP.O);
    c.rect(7, 7, 18, 11, IP.D);
    c.rect(7, 7, 18, 4, '#2A2756');
    c.rect(7, 15, 18, 3, '#3F2D63');
    c.rect(9, 8, 1, 1, IP.G); c.rect(22, 8, 1, 1, IP.H);
    c.rect(11, 11, 2, 3, IP.M); c.rect(11, 11, 1, 1, IP.W);
    c.rect(19, 11, 2, 3, IP.M); c.rect(19, 11, 1, 1, IP.W);
    c.rect(14, 14, 4, 1, IP.M);
    c.rect(9, 13, 2, 1, IP.C); c.rect(21, 13, 2, 1, IP.C);
    c.rect(23, 20, 2, 1, IP.M); c.rect(7, 20, 3, 1, IP.C);
    c.rect(11, 23, 10, 2, IP.O); c.rect(12, 23, 8, 2, IP.S);
    c.rect(4, 25, 24, 5, IP.O); c.rect(5, 26, 22, 3, IP.S); c.rect(5, 26, 22, 1, IP.L);
    c.rect(7, 27, 8, 1, IP.O); c.rect(17, 27, 2, 1, IP.G); c.rect(21, 27, 4, 1, IP.M);
    fs.writeFileSync(path.join(ICONS_DIR, 'this-pc.ico'), encodeMultiIco(c));
  }

  // 4 & 5. Recycle Bin Empty / Full (16-bit JRPG Treasure Chest!)
  {
    const c = new PixelCanvas(32, 32);
    c.rect(4, 8, 24, 19, IP.O); c.rect(6, 6, 20, 3, IP.O);
    c.rect(6, 7, 20, 7, IP.E); c.rect(5, 9, 22, 5, IP.E); c.rect(6, 7, 20, 2, '#C78A62');
    c.rect(5, 13, 22, 2, IP.G); c.rect(8, 7, 3, 19, IP.G); c.rect(21, 7, 3, 19, IP.G);
    c.rect(5, 15, 22, 11, IP.K); c.rect(8, 15, 3, 11, IP.G); c.rect(21, 15, 3, 11, IP.G);
    c.rect(5, 19, 22, 1, IP.O); c.rect(5, 23, 22, 1, IP.O);
    c.rect(13, 12, 6, 7, IP.O); c.rect(14, 13, 4, 5, IP.G); c.rect(14, 13, 4, 1, IP.H); c.rect(15, 15, 2, 2, IP.O);
    c.rect(25, 4, 2, 2, IP.H);
    fs.writeFileSync(path.join(ICONS_DIR, 'recycle-empty.ico'), encodeMultiIco(c));
  }
  {
    const c = new PixelCanvas(32, 32);
    c.rect(5, 3, 22, 9, IP.O); c.rect(6, 4, 20, 7, IP.K); c.rect(6, 4, 20, 2, IP.E);
    c.rect(9, 4, 3, 7, IP.G); c.rect(20, 4, 3, 7, IP.G);
    c.rect(4, 11, 24, 17, IP.O); c.rect(5, 11, 22, 5, IP.D);
    c.rect(7, 10, 4, 4, IP.G); c.rect(8, 10, 2, 2, IP.H);
    c.rect(12, 9, 5, 5, IP.C); c.rect(13, 10, 2, 2, IP.W);
    c.rect(18, 10, 4, 4, IP.M); c.rect(19, 10, 2, 2, IP.W);
    c.rect(22, 11, 3, 3, IP.B);
    c.rect(9, 6, 2, 2, IP.H); c.rect(15, 5, 2, 2, IP.M); c.rect(23, 6, 2, 2, IP.C);
    c.rect(5, 15, 22, 12, IP.K); c.rect(5, 15, 22, 2, IP.G);
    c.rect(8, 15, 3, 12, IP.G); c.rect(21, 15, 3, 12, IP.G);
    c.rect(5, 20, 22, 1, IP.O); c.rect(5, 24, 22, 1, IP.O);
    c.rect(13, 14, 6, 6, IP.O); c.rect(14, 15, 4, 4, IP.G); c.rect(15, 16, 2, 2, IP.O);
    fs.writeFileSync(path.join(ICONS_DIR, 'recycle-full.ico'), encodeMultiIco(c));
  }

  // 6..11. PRESET-SPECIFIC GLOBAL FOLDER SHAPES (Closed & Open for Twilight, Sakura, Neon!)
  const presetFolders = [
    ['twilight', IP.C, '#544D91', '#383469', '#221F45', IP.M, IP.G],
    ['sakura',   IP.P, '#704B85', '#4E3363', '#311E40', IP.M, IP.H],
    ['neon',     IP.Y, '#334C82', '#1F3159', '#121E3B', IP.Z, IP.G],
  ];
  for (const [name, tab, top, main, shade, acc, star] of presetFolders) {
    // Closed global folder with cute mini pixel sparkle/cartridge emblem
    const cf = makeRetroFolder(tab, top, main, shade, acc, false);
    cf.drawGrid(['..G..','.GHG.','GHHHG','.GHG.','..G..'], { G: star, H: IP.W }, 13, 16, 1);
    cf.rect(23, 16, 3, 1, acc);
    cf.rect(23, 18, 2, 1, tab);
    fs.writeFileSync(path.join(ICONS_DIR, `folder-default-${name}.ico`), encodeMultiIco(cf));

    // Open global folder
    const of = makeRetroFolder(tab, top, main, shade, acc, true);
    of.drawGrid(['..G..','.GHG.','..G..'], { G: star, H: IP.W }, 13, 18, 1);
    fs.writeFileSync(path.join(ICONS_DIR, `folder-open-${name}.ico`), encodeMultiIco(of));
  }

  // 11. user-folder.ico — Universal Retro Golden Pixel Heart Folder!
  {
    const c = makeRetroFolder(IP.G, '#574B94', '#38326B', '#231E47', IP.C, false);
    c.drawGrid([
      '.OO..OO.',
      'OGGOOGGO',
      'OGHGGGGO',
      'OGGGGGGO',
      '.OGGGGO.',
      '..OGGO..',
      '...OO...',
    ], IP, 12, 16, 1);
    fs.writeFileSync(path.join(ICONS_DIR, 'user-folder.ico'), encodeMultiIco(c));
  }

  // 13..19. Everyday Special Folders (Documents, Downloads, Pictures, Music, Videos, Games, Code)
  {
    // Documents — Pixel RPG Quest Scroll
    const c = makeRetroFolder(IP.G, '#52498C', '#342F63', '#201C42', IP.H, false);
    c.drawGrid(['.OOOOOOOO.','OGWWWWWWGO','OWWCCCCWWO','OWWWWWWWWO','OWWMMMMWWO','OWWWWWWWWO','OGWWWWWWGO','.OOOOOOOO.'], IP, 11, 15, 1);
    fs.writeFileSync(path.join(ICONS_DIR, 'folder-documents.ico'), encodeMultiIco(c));
  }
  {
    // Downloads — Pixel Mint Down Arrow
    const c = makeRetroFolder(IP.M, '#3B5C78', '#253D59', '#16273B', IP.Y, false);
    c.drawGrid(['...OOOO...','...OMMO...','...OMMO...','OOOMMMMOOO','OMMMMMMMMO','.OMMMMMMO.','..OMMMMO..','...OOOO...'], IP, 11, 15, 1);
    fs.writeFileSync(path.join(ICONS_DIR, 'folder-downloads.ico'), encodeMultiIco(c));
  }
  {
    // Pictures — Pixel Anime Star Frame
    const c = makeRetroFolder(IP.P, '#6A4780', '#482F5E', '#2D1B3D', IP.H, false);
    c.drawGrid(['OOOOOOOOOO','OBBBGGBBBO','OBBBBBBBBO','OBBMMMBBBO','OBMMMMMMBO','OMMMMMMMMO','OOOOOOOOOO'], IP, 11, 16, 1);
    fs.writeFileSync(path.join(ICONS_DIR, 'folder-pictures.ico'), encodeMultiIco(c));
  }
  {
    // Music — Pixel Retro Music Note
    const c = makeRetroFolder(IP.C, '#5B427D', '#3D2B59', '#25193B', IP.G, false);
    c.drawGrid(['....OOOOOOO.','....OCMCCCCO','....OCWOOO.O','....OCO..OCO','..OOOCO.OOCO','.OCCCCO.OCCO','..OOOO...OO.'], IP, 10, 16, 1);
    fs.writeFileSync(path.join(ICONS_DIR, 'folder-music.ico'), encodeMultiIco(c));
  }
  {
    // Videos — Pixel Arcade Play Triangle
    const c = makeRetroFolder(IP.V, '#4B3E7D', '#31275C', '#1D163D', IP.C, false);
    c.drawGrid(['OOOOOOOOOO','ODWDDDDDDO','ODWWDDDDDO','ODWWCWDDDO','ODWWDDDDDO','ODWDDDDDDO','OOOOOOOOOO'], IP, 11, 16, 1);
    fs.writeFileSync(path.join(ICONS_DIR, 'folder-videos.ico'), encodeMultiIco(c));
  }
  {
    // Games — Pixel Retro Gamepad
    const c = makeRetroFolder(IP.C, '#4E468A', '#322D61', '#1F1B40', IP.M, false);
    c.drawGrid(['...OOOOOOOOOO...','..OWWWWWWWWWWO..','OWWWOOOWWWWCCWWO','OWWOOOOOWWCMCWWO','OWWWOOOWWWMMWWWO','OWWWWWWWWWWWWWWO','.OWWWOOOOOOWWWO.'], IP, 8, 16, 1);
    fs.writeFileSync(path.join(ICONS_DIR, 'folder-games.ico'), encodeMultiIco(c));
  }
  {
    // Code — Pixel </> Terminal
    const c = makeRetroFolder(IP.B, '#324473', '#212E54', '#141D38', IP.M, false);
    c.drawGrid(['..OO..OM..OO..','.OMMO.OM.OMMO.','OMMO..OM..OMMO','.OMMO.OM.OMMO.','..OO..OM..OO..'], IP, 9, 17, 1);
    fs.writeFileSync(path.join(ICONS_DIR, 'folder-code.ico'), encodeMultiIco(c));
  }

  console.log('✓ Generated PixelHaven logo + 18 multi-res Windows pixel icons (.ico)');
}

// ============================================================================
// 4. BROWSER HEADER FRAME/TOOLBAR TEXTURES FOR ALL 3 PRESETS
// ============================================================================
function buildBadgesAndBrowserHeaders() {
  const presets = [
    { id: 'twilight', dir: 'HeaderTheme-TwilightArcade', bg: '#2B2254', bg2: '#3D2F73', tbBg: '#231D45', border: '#FF7A90', acc2: '#64E2C6', gold: '#FFD166' },
    { id: 'sakura',   dir: 'HeaderTheme-SakuraJRPG',     bg: '#4A2557', bg2: '#693475', tbBg: '#3A1E47', border: '#F79AC0', acc2: '#8BE0B8', gold: '#FFE099' },
    { id: 'neon',     dir: 'HeaderTheme-CozyNeon',       bg: '#132452', bg2: '#1E3A7A', tbBg: '#101E42', border: '#5CE1E6', acc2: '#FF6EC7', gold: '#FFCB57' },
  ];

  for (const p of presets) {
    // A. Vibrant Unmistakable Browser Header Frame Texture (1600x120) for Brave/Chrome/Edge!
    const frame = new PixelCanvas(1600, 120);
    const c1 = hexToRgba(p.bg), c2 = hexToRgba(p.bg2);
    for (let y = 0; y < 120; y++) {
      const t = y / 119;
      const r = Math.round(c1[0] * (1 - t) + c2[0] * t);
      const g = Math.round(c1[1] * (1 - t) + c2[1] * t);
      const b = Math.round(c1[2] * (1 - t) + c2[2] * t);
      for (let x = 0; x < 1600; x++) {
        const gridBoost = (x % 16 === 0 && y % 16 === 0) ? 24 : 0;
        const scan = (y % 4 === 0) ? -4 : 0;
        frame.set(x, y, [Math.max(0, Math.min(255, r + gridBoost + scan)), Math.max(0, Math.min(255, g + gridBoost + scan)), Math.max(0, Math.min(255, b + gridBoost + 8 + scan)), 255]);
      }
    }
    // Luminous 4px retro pixel gradient accent bar across the very top edge of the browser header!
    const colA = hexToRgba(p.border), colB = hexToRgba(p.gold), colC = hexToRgba(p.acc2);
    for (let x = 0; x < 1600; x++) {
      const u = x / 1599;
      const col = u < 0.5
        ? [0, 1, 2].map((i) => Math.round(colA[i] * (1 - u * 2) + colB[i] * (u * 2)))
        : [0, 1, 2].map((i) => Math.round(colB[i] * (1 - (u - 0.5) * 2) + colC[i] * ((u - 0.5) * 2)));
      frame.rect(x, 0, 1, 4, [...col, 255]);
    }
    // Crisp twinkling pixel stars / sakura blossoms across the browser tab strip
    for (let i = 0; i < 64; i++) {
      const sx = (i * 197 + 41) % 1560 + 20;
      const sy = (i * 29 + 9) % 44 + 7;
      const sc = i % 3 === 0 ? p.gold : i % 3 === 1 ? p.border : p.acc2;
      frame.rect(sx, sy, 3, 3, hexToRgba(sc, 210));
      if (i % 4 === 0) {
        frame.rect(sx - 2, sy + 1, 7, 1, hexToRgba(sc, 140));
        frame.rect(sx + 1, sy - 2, 1, 7, hexToRgba(sc, 140));
      }
    }
    fs.writeFileSync(path.join(BROWSER_DIR, p.dir, 'images', 'theme_frame.png'), encodePNG(frame));

    // C. Vibrant Matching Browser Toolbar Texture (256x120)
    const tb = new PixelCanvas(256, 120);
    tb.rect(0, 0, 256, 120, p.tbBg);
    tb.rect(0, 0, 256, 2, hexToRgba(p.border, 190));
    fs.writeFileSync(path.join(BROWSER_DIR, p.dir, 'images', 'theme_toolbar.png'), encodePNG(tb));
  }
  console.log('✓ Generated 3 Browser Header & Toolbar textures');
}

// ============================================================================
// 5. COZY 16-BIT SNES/GBA LO-FI SOUND SCHEME (.wav)
// ============================================================================
const SAMPLE_RATE = 44100;
const midiToFreq = (m) => 440 * Math.pow(2, (m - 69) / 12);

function synthNote(L, R, startSec, durSec, freq, amp = 0.26, voice = 'bell', pan = 0) {
  const s0 = Math.floor(startSec * SAMPLE_RATE);
  const n = Math.floor(durSec * SAMPLE_RATE);
  const gL = Math.cos(((pan + 1) * Math.PI) / 4);
  const gR = Math.sin(((pan + 1) * Math.PI) / 4);
  let phase = 0, lp = 0;
  for (let i = 0; i < n; i++) {
    const idx = s0 + i;
    if (idx < 0 || idx >= L.length) continue;
    const t = i / SAMPLE_RATE, nt = i / n;
    const attack = Math.min(1, t / 0.008);
    const decay = voice === 'blip' ? Math.exp(-t * 36) : voice === 'pad' ? Math.sin(Math.PI * nt) * Math.exp(-t * 1.4) : Math.exp(-t * (voice === 'bonk' ? 14 : 6.2));
    const env = attack * decay * (nt > 0.85 ? (1 - nt) / 0.15 : 1);
    const vib = voice === 'bell' && t > 0.12 ? 1 + 0.003 * Math.sin(2 * Math.PI * 5.2 * t) : 1;
    phase += (2 * Math.PI * freq * vib) / SAMPLE_RATE;
    let s = 0;
    if (voice === 'bell') {
      const tri = (2 / Math.PI) * Math.asin(Math.sin(phase));
      s = 0.58 * Math.sin(phase) + 0.26 * tri + 0.12 * Math.sin(phase * 2) * Math.exp(-t * 10);
    } else if (voice === 'chip') {
      const pMod = ((phase / (2 * Math.PI)) % 1 + 1) % 1;
      lp += 0.14 * ((0.5 * Math.sin(phase) + 0.5 * (pMod < 0.25 ? 1 : -0.35)) - lp);
      s = lp;
    } else if (voice === 'pad') {
      s = 0.65 * Math.sin(phase) + 0.12 * Math.sin(phase * 2) + 0.1 * Math.sin(phase * 1.003);
    } else if (voice === 'bonk') {
      const p = phase * (1 - 0.05 * Math.min(1, t * 12));
      s = 0.78 * Math.sin(p) + 0.22 * Math.sin(p * 2.75) * Math.exp(-t * 25);
    } else {
      s = 0.6 * (2 / Math.PI) * Math.asin(Math.sin(phase)) + 0.4 * Math.sin(phase * 2);
    }
    const v = s * env * amp;
    L[idx] += v * gL; R[idx] += v * gR;
  }
}

function writeWav(filePath, dur, fn, wet = 0.2) {
  const len = Math.floor(dur * SAMPLE_RATE);
  let L = new Float32Array(len), R = new Float32Array(len);
  fn(L, R);
  if (wet > 0) {
    const dL = Math.floor(0.105 * SAMPLE_RATE), dR = Math.floor(0.133 * SAMPLE_RATE);
    const oL = new Float32Array(len), oR = new Float32Array(len);
    for (let i = 0; i < len; i++) {
      oL[i] = L[i] + (i >= dL ? R[i - dL] * wet : 0);
      oR[i] = R[i] + (i >= dR ? L[i - dR] * wet : 0);
    }
    L = oL; R = oR;
  }
  let peak = 0;
  for (let i = 0; i < len; i++) peak = Math.max(peak, Math.abs(L[i]), Math.abs(R[i]));
  const norm = peak > 0.58 ? 0.58 / peak : 1;
  const wav = Buffer.alloc(44 + len * 4);
  wav.write('RIFF', 0); wav.writeUInt32LE(36 + len * 4, 4); wav.write('WAVE', 8);
  wav.write('fmt ', 12); wav.writeUInt32LE(16, 16); wav.writeUInt16LE(1, 20); wav.writeUInt16LE(2, 22);
  wav.writeUInt32LE(SAMPLE_RATE, 24); wav.writeUInt32LE(SAMPLE_RATE * 4, 28); wav.writeUInt16LE(4, 32); wav.writeUInt16LE(16, 34);
  wav.write('data', 36); wav.writeUInt32LE(len * 4, 40);
  for (let i = 0; i < len; i++) {
    wav.writeInt16LE(Math.round(Math.max(-1, Math.min(1, L[i] * norm)) * 32767), 44 + i * 4);
    wav.writeInt16LE(Math.round(Math.max(-1, Math.min(1, R[i] * norm)) * 32767), 44 + i * 4 + 2);
  }
  fs.writeFileSync(filePath, wav);
}

function buildSounds() {
  writeWav(path.join(SOUNDS_DIR, 'startup.wav'), 1.75, (L, R) => {
    for (const m of [60, 64, 67, 71]) synthNote(L, R, 0.02, 1.5, midiToFreq(m), 0.11, 'pad', 0);
    for (const [t, m, p] of [[0.04,72,-0.35],[0.14,76,-0.15],[0.24,79,0.1],[0.34,83,0.25],[0.45,86,0.35],[0.58,84,0]])
      synthNote(L, R, t, 0.85, midiToFreq(m), 0.22, 'bell', p);
  }, 0.25);
  writeWav(path.join(SOUNDS_DIR, 'notify.wav'), 0.60, (L, R) => {
    synthNote(L, R, 0.01, 0.35, midiToFreq(79), 0.26, 'bell', -0.2);
    synthNote(L, R, 0.10, 0.45, midiToFreq(84), 0.30, 'bell', 0.2);
  }, 0.20);
  writeWav(path.join(SOUNDS_DIR, 'device-connect.wav'), 0.55, (L, R) => {
    synthNote(L, R, 0.01, 0.22, midiToFreq(76), 0.22, 'chip', -0.25);
    synthNote(L, R, 0.08, 0.24, midiToFreq(79), 0.24, 'chip', 0);
    synthNote(L, R, 0.15, 0.35, midiToFreq(84), 0.28, 'bell', 0.25);
  }, 0.18);
  writeWav(path.join(SOUNDS_DIR, 'device-disconnect.wav'), 0.52, (L, R) => {
    synthNote(L, R, 0.01, 0.20, midiToFreq(84), 0.22, 'bell', 0.2);
    synthNote(L, R, 0.08, 0.22, midiToFreq(79), 0.22, 'chip', 0);
    synthNote(L, R, 0.15, 0.30, midiToFreq(76), 0.24, 'chip', -0.2);
  }, 0.15);
  writeWav(path.join(SOUNDS_DIR, 'exclamation.wav'), 0.58, (L, R) => {
    synthNote(L, R, 0.01, 0.20, midiToFreq(81), 0.24, 'bell', -0.15);
    synthNote(L, R, 0.08, 0.42, midiToFreq(88), 0.30, 'bell', 0.15);
  }, 0.22);
  writeWav(path.join(SOUNDS_DIR, 'critical.wav'), 0.42, (L, R) => {
    synthNote(L, R, 0.01, 0.18, midiToFreq(64), 0.30, 'bonk', -0.1);
    synthNote(L, R, 0.12, 0.25, midiToFreq(59), 0.30, 'bonk', 0.1);
  }, 0.10);
  writeWav(path.join(SOUNDS_DIR, 'recycle.wav'), 0.50, (L, R) => {
    [84, 81, 77, 74, 79].forEach((m, i) => synthNote(L, R, 0.01 + i * 0.048, 0.20, midiToFreq(m), 0.20, 'bell', (i - 2) * 0.15));
  }, 0.16);
  writeWav(path.join(SOUNDS_DIR, 'menu-blip.wav'), 0.11, (L, R) => {
    synthNote(L, R, 0.005, 0.08, midiToFreq(81), 0.24, 'blip', 0);
  }, 0);
  writeWav(path.join(SOUNDS_DIR, 'pomodoro-done.wav'), 2.0, (L, R) => {
    for (const m of [60, 67, 72]) synthNote(L, R, 0.65, 1.25, midiToFreq(m), 0.12, 'pad', 0);
    for (const [t, m, d, p] of [[0.02,72,0.22,-0.25],[0.14,76,0.22,-0.1],[0.26,79,0.22,0.1],[0.38,84,0.32,0.25],[0.54,83,0.18,0.1],[0.66,84,1.15,0]])
      synthNote(L, R, t, d, midiToFreq(m), 0.26, 'bell', p);
  }, 0.25);
  console.log('✓ Generated 9 cozy 16-bit SNES/GBA lo-fi system sounds (.wav)');
}

console.log('Building PixelHaven V3.1 Retro Anime Arcade assets...');
buildCursors();
buildPixelHavenLogoAndIcons();
buildBadgesAndBrowserHeaders();
buildSounds();
console.log('Done!');
