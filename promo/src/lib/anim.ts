import {Easing, interpolate, spring} from 'remotion';

export const easeOut = Easing.bezier(0.16, 1, 0.3, 1);
export const easeInOut = Easing.bezier(0.65, 0, 0.35, 1);

export const springIn = (
  frame: number,
  fps: number,
  delay = 0,
  stiffness = 140,
  damping = 200,
) =>
  spring({
    frame: frame - delay,
    fps,
    config: {stiffness, damping, mass: 0.8},
  });

export const punch = (frame: number, fps: number, delay = 0, stiffness = 210) =>
  spring({
    frame: frame - delay,
    fps,
    config: {stiffness, damping: 14, mass: 0.55},
  });

export const rise = (frame: number, fps: number, delay = 0) => {
  const p = springIn(frame, fps, delay);
  return {
    opacity: p,
    transform: `translateY(${(1 - p) * 36}px)`,
    filter: `blur(${(1 - p) * 8}px)`,
  };
};

export const fade = (frame: number, start: number, dur: number) =>
  interpolate(frame, [start, start + dur], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
    easing: easeOut,
  });

export const typed = (text: string, frame: number, start: number, cpf = 1.2) => {
  const n = Math.max(0, Math.floor((frame - start) * cpf));
  return text.slice(0, Math.min(text.length, n));
};

export const beatPulse = (frame: number, fps = 30, bpm = 120) => {
  const framesPerBeat = (60 / bpm) * fps;
  const phase = (frame % framesPerBeat) / framesPerBeat;
  return Math.pow(1 - phase, 6);
};

export const chapterProgress = (frame: number, start: number, len: number) =>
  interpolate(frame, [start, start + len], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

export const cameraIn = (frame: number, dur = 120) => {
  const p = interpolate(frame, [0, dur], [0, 1], {
    extrapolateRight: 'clamp',
    easing: easeOut,
  });
  return 1.045 - 0.045 * p;
};
