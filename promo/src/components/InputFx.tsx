import React from 'react';
import {useCurrentFrame} from 'remotion';
import {C, MONO} from '../theme';

export const Cursor: React.FC<{
  x: number;
  y: number;
  scale?: number;
  opacity?: number;
  pressed?: number;
}> = ({x, y, scale = 1.6, opacity = 1, pressed = 0}) => (
  <div
    style={{
      position: 'absolute',
      left: x,
      top: y,
      transform: `translate(-50%, -50%) scale(${scale * (1 - pressed * 0.08)})`,
      opacity,
      zIndex: 30,
      filter: 'drop-shadow(0 12px 18px rgba(0,0,0,0.65))',
    }}
  >
    <svg width={26} height={32} viewBox="0 0 26 32">
      <path
        d="M3 1.5 L3 26 L9 20.6 L13.2 30.4 L17.6 28.5 L13.6 19 L21.6 18.2 Z"
        fill="#F2F6FF"
        stroke="#05070B"
        strokeWidth={2.2}
        strokeLinejoin="round"
      />
    </svg>
  </div>
);

export const ScrollAnchor: React.FC<{
  x: number;
  y: number;
  radius: number;
  opacity?: number;
  pressed?: number;
  label?: boolean;
}> = ({x, y, radius, opacity = 1, pressed = 1, label}) => {
  const frame = useCurrentFrame();
  const rot = frame * 0.5;
  const glow = pressed;
  return (
    <div
      style={{
        position: 'absolute',
        left: x,
        top: y,
        width: 0,
        height: 0,
        opacity,
        zIndex: 20,
      }}
    >
      <svg
        width={420}
        height={420}
        viewBox="0 0 420 420"
        style={{
          position: 'absolute',
          left: -210,
          top: -210,
          overflow: 'visible',
          filter: `drop-shadow(0 0 ${26 * glow}px ${C.accent}66)`,
        }}
      >
        <circle
          cx={210}
          cy={210}
          r={Math.max(18, radius)}
          fill="none"
          stroke={C.accent}
          strokeWidth={2}
          opacity={0.55}
        />
        <circle
          cx={210}
          cy={210}
          r={Math.max(18, radius) * 0.62}
          fill="none"
          stroke={C.accent}
          strokeWidth={1}
          opacity={0.3}
        />
        <g transform={`rotate(${rot} 210 210)`}>
          <circle
            cx={210}
            cy={210}
            r={Math.max(18, radius) + 14}
            fill="none"
            stroke={C.accent}
            strokeWidth={1.5}
            strokeDasharray="6 12"
            opacity={0.7}
          />
        </g>
        {[0, 90, 180, 270].map((deg) => (
          <g key={deg} transform={`rotate(${deg} 210 210)`}>
            <line
              x1={210}
              y1={210 - Math.max(18, radius) - 6}
              x2={210}
              y2={210 - Math.max(18, radius) - 18}
              stroke={C.accent}
              strokeWidth={2}
              opacity={0.55}
            />
          </g>
        ))}
        <circle cx={210} cy={210} r={7} fill={C.accent} />
        <circle cx={210} cy={210} r={13} fill="none" stroke={C.accentSoft} strokeWidth={1} opacity={0.5} />
      </svg>
      {label ? (
        <div
          style={{
            position: 'absolute',
            left: 34,
            top: -10,
            fontFamily: MONO,
            fontSize: 13,
            color: C.accentSoft,
            letterSpacing: 2,
            whiteSpace: 'nowrap',
            opacity: 0.8,
          }}
        >
          ANCHOR
        </div>
      ) : null}
    </div>
  );
};

export const Ripple: React.FC<{
  x: number;
  y: number;
  progress: number;
  color?: string;
}> = ({x, y, progress, color = C.accent}) => {
  const rings = [0, 0.18];
  return (
    <div style={{position: 'absolute', left: x, top: y, width: 0, height: 0, zIndex: 25}}>
      {rings.map((offset, i) => {
        const p = Math.max(0, Math.min(1, (progress - offset) / (1 - offset)));
        if (p <= 0 || p >= 1) return null;
        const size = 40 + p * 220;
        return (
          <div
            key={i}
            style={{
              position: 'absolute',
              left: -size / 2,
              top: -size / 2,
              width: size,
              height: size,
              borderRadius: '50%',
              border: `2px solid ${color}`,
              opacity: (1 - p) * 0.8,
              boxShadow: `0 0 26px ${color}55`,
            }}
          />
        );
      })}
    </div>
  );
};

export const SpeedLines: React.FC<{
  intensity: number;
  width: number;
  height: number;
  opacity?: number;
}> = ({intensity, width, height, opacity = 1}) => {
  const frame = useCurrentFrame();
  if (intensity <= 0.02) return null;
  return (
    <div
      style={{
        position: 'absolute',
        inset: 0,
        overflow: 'hidden',
        pointerEvents: 'none',
        opacity: opacity * Math.min(1, intensity),
        mixBlendMode: 'screen',
        zIndex: 15,
      }}
    >
      {Array.from({length: 14}).map((_, i) => {
        const seed = (i * 137) % 100;
        const y = ((seed / 100) * height + frame * (18 + (i % 5) * 7)) % height;
        const len = 90 + (i % 4) * 70;
        const x = width - ((frame * (120 + (i % 6) * 40) + i * 90) % (width + 300));
        return (
          <div
            key={i}
            style={{
              position: 'absolute',
              top: y,
              left: x,
              width: len * intensity,
              height: i % 3 === 0 ? 2 : 1,
              background: `linear-gradient(90deg, transparent, ${i % 4 === 0 ? C.accentSoft : '#ffffff'}${i % 4 === 0 ? '88' : '44'}, transparent)`,
              borderRadius: 2,
            }}
          />
        );
      })}
    </div>
  );
};

export const MouseWheel: React.FC<{
  spin: number;
  width?: number;
  accent?: string;
}> = ({spin, width = 190, accent = C.accent}) => {
  const wheelOffset = (spin * 26) % 26;
  return (
    <div
      style={{
        width,
        height: width * 1.78,
        borderRadius: width * 0.5,
        border: '1.5px solid #48566E',
        background: 'linear-gradient(160deg, #1B2434, #0A0E15)',
        boxShadow: `0 40px 120px rgba(0,0,0,0.6), 0 0 100px ${accent}33, inset 0 1px 0 rgba(255,255,255,0.1)`,
        position: 'relative',
      }}
    >
      <div
        style={{
          position: 'absolute',
          left: '50%',
          top: width * 0.13,
          width: width * 0.26,
          height: width * 0.46,
          borderRadius: width * 0.16,
          border: `1px solid ${accent}66`,
          background: 'linear-gradient(180deg, #0B111B, #151F2E)',
          transform: 'translateX(-50%)',
          overflow: 'hidden',
          boxShadow: `inset 0 0 24px ${accent}22, 0 0 26px ${accent}22`,
        }}
      >
        {Array.from({length: 7}).map((_, i) => {
          const y = i * 26 + wheelOffset - 26;
          return (
            <div
              key={i}
              style={{
                position: 'absolute',
                left: 6,
                right: 6,
                top: y,
                height: 2,
                background: accent,
                opacity: y > 0 && y < width * 0.46 ? 0.7 : 0,
                borderRadius: 1,
              }}
            />
          );
        })}
      </div>
      <div
        style={{
          position: 'absolute',
          left: 0,
          right: 0,
          top: width * 0.5,
          height: 1,
          background: '#2A3446',
        }}
      />
      <div
        style={{
          position: 'absolute',
          left: '50%',
          bottom: width * 0.18,
          width: width * 0.3,
          height: width * 0.06,
          borderRadius: 99,
          border: '1px solid #2C374B',
          transform: 'translateX(-50%)',
        }}
      />
    </div>
  );
};
