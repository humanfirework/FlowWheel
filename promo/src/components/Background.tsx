import React from 'react';
import {AbsoluteFill, interpolate, useCurrentFrame} from 'remotion';
import {C} from '../theme';

export const Background: React.FC<{tint?: string; grid?: number}> = ({
  tint = C.accent,
  grid = 0.26,
}) => {
  const frame = useCurrentFrame();
  const drift = Math.sin(frame / 150) * 26;
  const drift2 = Math.cos(frame / 190) * 30;

  return (
    <AbsoluteFill style={{backgroundColor: C.bg}}>
      <AbsoluteFill
        style={{
          background: `radial-gradient(1150px 720px at ${24 + drift * 0.3}% ${16 + drift * 0.2}%, ${tint}2E, transparent 64%),
                       radial-gradient(900px 640px at ${80 + drift2 * 0.2}% 92%, #1B477A4D, transparent 62%)`,
        }}
      />
      <AbsoluteFill
        style={{
          backgroundImage: 'radial-gradient(rgba(255,255,255,0.13) 1px, transparent 1px)',
          backgroundSize: '32px 32px',
          backgroundPosition: `${drift}px ${drift2}px`,
          maskImage:
            'radial-gradient(1250px 900px at 50% 42%, rgba(0,0,0,0.9) 0%, transparent 76%)',
          WebkitMaskImage:
            'radial-gradient(1250px 900px at 50% 42%, rgba(0,0,0,0.9) 0%, transparent 76%)',
          opacity: grid,
        }}
      />
      <AbsoluteFill
        style={{
          background:
            'radial-gradient(ellipse at 50% 44%, transparent 32%, rgba(0,0,0,0.62) 100%)',
        }}
      />
    </AbsoluteFill>
  );
};

export const SceneTag: React.FC<{index: string; label: string}> = ({index, label}) => {
  const frame = useCurrentFrame();
  const p = interpolate(frame, [0, 18], [0, 1], {extrapolateRight: 'clamp'});
  return (
    <div
      style={{
        position: 'absolute',
        left: 110,
        top: 58,
        display: 'flex',
        alignItems: 'center',
        gap: 18,
        opacity: p,
        transform: `translateX(${(1 - p) * -18}px)`,
        zIndex: 6,
      }}
    >
      <span
        style={{
          fontFamily: 'Cascadia Mono, Consolas, monospace',
          fontSize: 19,
          letterSpacing: 3,
          color: C.accent,
          fontWeight: 600,
        }}
      >
        {index} / 10
      </span>
      <span style={{width: 44, height: 1, background: C.border}} />
      <span
        style={{
          fontSize: 19,
          letterSpacing: 4,
          color: C.muted,
          fontFamily: '"Microsoft YaHei", sans-serif',
        }}
      >
        {label}
      </span>
    </div>
  );
};
