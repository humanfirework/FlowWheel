// Procedural 120 BPM electronic bed for the FlowWheel promo (90s).
import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

const SR = 44100;
const DUR = 90;
const N = SR * DUR;
const L = new Float32Array(N);
const R = new Float32Array(N);
const PI2 = Math.PI * 2;

function add(t, dur, fn, pan = 0) {
  const start = Math.round(t * SR);
  const len = Math.round(dur * SR);
  for (let i = 0; i < len; i++) {
    const idx = start + i;
    if (idx >= N) break;
    const v = fn(i / SR, i);
    const gl = pan > 0 ? 1 - pan : 1;
    const gr = pan < 0 ? 1 + pan : 1;
    L[idx] += v * gl;
    R[idx] += v * gr;
  }
}

const rnd = () => Math.random() * 2 - 1;

function kick(t, gain = 1) {
  add(t, 0.3, (x) => {
    const f = 44 + 110 * Math.exp(-x * 22);
    const phase = PI2 * (44 * x + (110 / 22) * (1 - Math.exp(-22 * x)));
    return Math.sin(phase) * Math.exp(-x * 15) * 0.95 * gain;
  });
}

function snare(t, gain = 0.6) {
  add(t, 0.16, (x) => {
    const n = rnd();
    return (n * Math.exp(-x * 30) * 0.5 + Math.sin(PI2 * 190 * x) * Math.exp(-x * 26) * 0.25) * gain;
  });
}

function hat(t, gain = 0.22) {
  let prev = 0;
  add(t, 0.05, (x) => {
    const n = rnd();
    const hp = n - prev;
    prev = n;
    return hp * Math.exp(-x * 90) * gain;
  });
}

function bass(t, freq, dur = 0.24, gain = 0.36) {
  add(t, dur, (x) => {
    let s = 0;
    for (let k = 1; k <= 6; k++) s += Math.sin(PI2 * freq * k * x) / k;
    const env = Math.min(1, x / 0.012) * Math.exp(-x * 13);
    return s * env * gain;
  });
}

function pluck(t, freq, gain = 0.16) {
  add(t, 0.4, (x) => {
    const env = Math.exp(-x * 11) * Math.min(1, x / 0.006);
    return (Math.sin(PI2 * freq * x) + 0.5 * Math.sin(PI2 * freq * 2 * x)) * env * gain;
  });
}

function pad(t, freqs, dur = 2.1, gain = 0.1) {
  add(t, dur, (x) => {
    const env = Math.min(1, x / 0.35) * Math.min(1, Math.max(0, (dur - x) / 0.4));
    let s = 0;
    for (const f of freqs) {
      s += Math.sin(PI2 * f * x + 0.1) + 0.6 * Math.sin(PI2 * f * 1.006 * x + 0.4) + 0.4 * Math.sin(PI2 * f * 0.994 * x);
    }
    return s * env * gain;
  });
}

function riser(endT, dur = 1.1, gain = 0.3) {
  add(endT - dur, dur, (x) => {
    const p = x / dur;
    const env = Math.pow(p, 2.2);
    return (rnd() * 0.5 + Math.sin(PI2 * (300 + 900 * p) * x) * 0.3) * env * gain;
  });
}

function impact(t, gain = 0.85) {
  add(t, 0.7, (x) => {
    const env = Math.exp(-x * 7);
    return (Math.sin(PI2 * 52 * x) * 0.7 + rnd() * Math.exp(-x * 24) * 0.25) * env * gain;
  });
}

function whoosh(t, gain = 0.25) {
  add(t, 0.6, (x) => {
    const p = x / 0.6;
    const env = Math.sin(p * Math.PI);
    return rnd() * env * gain;
  }, -0.6);
}

const CHORDS = [
  [220, 261.63, 329.63], // Am
  [174.61, 220, 261.63], // F
  [130.81, 164.81, 196], // C
  [196, 246.94, 293.66], // G
];
const ROOTS = [110, 87.31, 130.81, 98];
const ARP = [
  [440, 523.25, 659.25, 523.25],
  [349.23, 440, 523.25, 440],
  [523.25, 659.25, 783.99, 659.25],
  [392, 493.88, 587.33, 493.88],
];

const BPM = 120;
const BEAT = 60 / BPM;
const BAR = BEAT * 4;
const bars = Math.floor(DUR / BAR);

const BREAKDOWN_START = 72;
const BREAKDOWN_END = 80;

for (let b = 0; b < bars; b++) {
  const t0 = b * BAR;
  const chord = CHORDS[b % 4];
  const root = ROOTS[b % 4];
  const arp = ARP[b % 4];
  const inBreakdown = t0 >= BREAKDOWN_START && t0 < BREAKDOWN_END;

  pad(t0, chord, BAR + 0.1, inBreakdown ? 0.14 : 0.09);

  for (let k = 0; k < 16; k++) {
    const t = t0 + k * (BEAT / 4);
    const idx = k % 4;
    pluck(t, arp[idx] * (inBreakdown ? 1 : 1), inBreakdown ? 0.12 : 0.15);
  }

  for (let k = 0; k < 8; k++) {
    const t = t0 + k * (BEAT / 2);
    bass(t, k % 4 === 2 ? root * 1.5 : root, BEAT / 2 - 0.02, inBreakdown ? 0.22 : 0.34);
  }

  if (!inBreakdown) {
    for (let k = 0; k < 4; k++) {
      kick(t0 + k * BEAT, 1);
      hat(t0 + k * BEAT + BEAT / 2 + 0.02, 0.18);
      hat(t0 + k * BEAT + BEAT / 4, 0.1);
    }
    snare(t0 + BEAT, 0.5);
    snare(t0 + BEAT * 3, 0.5);
  } else {
    hat(t0 + BEAT * 2, 0.14);
    kick(t0, 0.55);
  }
}

for (const t of [0.05, 8, 24, 36, 48, 60, 72, 80]) {
  impact(t, t === 72 || t === 80 ? 0.95 : 0.6);
  if (t > 0) whoosh(t);
}
for (const t of [8, 16, 24, 36, 48, 60, 72, 80]) riser(t, 1.0, 0.26);

// Gentle glue: peak-normalize.
let peak = 0;
for (let i = 0; i < N; i++) peak = Math.max(peak, Math.abs(L[i]), Math.abs(R[i]));
const norm = peak > 0 ? 0.88 / peak : 1;
for (let i = 0; i < N; i++) {
  L[i] *= norm;
  R[i] *= norm;
}

const bytes = 44 + N * 4;
const buf = Buffer.alloc(bytes);
buf.write('RIFF', 0);
buf.writeUInt32LE(bytes - 8, 4);
buf.write('WAVE', 8);
buf.write('fmt ', 12);
buf.writeUInt32LE(16, 16);
buf.writeUInt16LE(1, 20);
buf.writeUInt16LE(2, 22);
buf.writeUInt32LE(SR, 24);
buf.writeUInt32LE(SR * 4, 28);
buf.writeUInt16LE(4, 32);
buf.writeUInt16LE(16, 34);
buf.write('data', 36);
buf.writeUInt32LE(N * 4, 40);
let off = 44;
for (let i = 0; i < N; i++) {
  buf.writeInt16LE(Math.max(-1, Math.min(1, L[i])) * 32767, off);
  buf.writeInt16LE(Math.max(-1, Math.min(1, R[i])) * 32767, off + 2);
  off += 4;
}

const outDir = path.join(path.dirname(fileURLToPath(import.meta.url)), '..', 'public', 'audio');
fs.mkdirSync(outDir, {recursive: true});
fs.writeFileSync(path.join(outDir, 'beat.wav'), buf);
console.log('beat.wav written:', (bytes / 1024 / 1024).toFixed(1) + ' MB');
