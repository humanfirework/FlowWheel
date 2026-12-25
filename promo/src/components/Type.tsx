import React from 'react';
import {useCurrentFrame, useVideoConfig} from 'remotion';
import {C, FONT, MONO} from '../theme';
import {punch, springIn} from '../lib/anim';

export const Rise: React.FC<{
  delay?: number;
  distance?: number;
  style?: React.CSSProperties;
  children: React.ReactNode;
}> = ({delay = 0, distance = 34, style, children}) => {
  const frame = useCurrentFrame();
  const {fps} = useVideoConfig();
  const p = springIn(frame, fps, delay);
  return (
    <div
      style={{
        ...style,
        opacity: p,
        filter: `blur(${(1 - p) * 8}px)`,
        transform: `translateY(${(1 - p) * distance}px)`,
      }}
    >
      {children}
    </div>
  );
};

export const Pop: React.FC<{
  delay?: number;
  style?: React.CSSProperties;
  children: React.ReactNode;
}> = ({delay = 0, style, children}) => {
  const frame = useCurrentFrame();
  const {fps} = useVideoConfig();
  const s = punch(frame, fps, delay);
  return (
    <div
      style={{
        ...style,
        opacity: Math.min(1, s * 1.4),
        transform: `scale(${0.82 + 0.18 * s})`,
        filter: `blur(${Math.max(0, (1 - s) * 10)}px)`,
      }}
    >
      {children}
    </div>
  );
};

export const Kicker: React.FC<{children: React.ReactNode; color?: string; style?: React.CSSProperties}> = ({
  children,
  color = C.accent,
  style,
}) => (
  <div style={{display: 'flex', alignItems: 'center', gap: 14, ...style}}>
    <div
      style={{
        width: 10,
        height: 10,
        background: color,
        boxShadow: `0 0 16px ${color}`,
        borderRadius: 1,
      }}
    />
    <span
      style={{
        fontFamily: MONO,
        fontSize: 22,
        letterSpacing: 4,
        color,
        fontWeight: 600,
      }}
    >
      {children}
    </span>
  </div>
);

export const Headline: React.FC<{
  size?: number;
  color?: string;
  lineHeight?: number;
  letterSpacing?: number;
  style?: React.CSSProperties;
  children: React.ReactNode;
}> = ({
  size = 102,
  color = C.text,
  lineHeight = 1.08,
  letterSpacing = -1,
  style,
  children,
}) => (
  <div
    style={{
      fontFamily: FONT,
      fontSize: size,
      lineHeight,
      letterSpacing,
      fontWeight: 800,
      color,
      textShadow: '0 12px 40px rgba(0,0,0,0.55)',
      ...style,
    }}
  >
    {children}
  </div>
);

export const Subline: React.FC<{style?: React.CSSProperties; children: React.ReactNode}> = ({
  children,
  style,
}) => (
  <div
    style={{
      fontFamily: FONT,
      fontSize: 31,
      lineHeight: 1.55,
      color: C.muted,
      letterSpacing: 0.5,
      ...style,
    }}
  >
    {children}
  </div>
);

export const Mark: React.FC<{children: React.ReactNode}> = ({children}) => (
  <span
    style={{
      color: '#061018',
      background: C.accent,
      padding: '0 12px',
      borderRadius: 6,
      display: 'inline-block',
      boxShadow: '0 0 40px rgba(77,166,255,0.45)',
    }}
  >
    {children}
  </span>
);
