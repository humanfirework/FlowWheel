import React from 'react';
import {AbsoluteFill, interpolate, useCurrentFrame, useVideoConfig} from 'remotion';
import {Background, SceneTag} from '../components/Background';
import {Headline, Kicker, Pop, Subline} from '../components/Type';
import {MouseWheel} from '../components/InputFx';
import {C, MONO} from '../theme';
import {easeOut, springIn} from '../lib/anim';

export const HookA: React.FC = () => {
  const frame = useCurrentFrame();
  const {fps} = useVideoConfig();
  const strike = springIn(frame, fps, 56);
  const count = Math.floor(
    interpolate(frame, [34, 96], [0, 42], {
      extrapolateLeft: 'clamp',
      extrapolateRight: 'clamp',
      easing: easeOut,
    }),
  );
  const counterIn = springIn(frame, fps, 74);

  return (
    <AbsoluteFill>
      <Background tint={C.red} />
      <SceneTag index="01" label="滚轮时代" />

      <div style={{position: 'absolute', left: 110, top: 250, width: 1050}}>
        <Kicker color={C.red}>WINDOWS · 滚屏增强</Kicker>
        <Headline size={122} style={{marginTop: 30}}>
          一格一格地翻？
        </Headline>
        <div
          style={{
            marginTop: 34,
            transform: `scaleX(${strike})`,
            transformOrigin: 'left center',
            width: 980,
            height: 8,
            background: C.red,
            boxShadow: `0 0 28px ${C.red}88`,
            borderRadius: 4,
          }}
        />
        <div style={{marginTop: 40, width: 880}}>
          <Subline>
            长文、代码、文档——滚轮从没让你快过。
            <br />
            一屏长文，滚上几十次是常态。
          </Subline>
        </div>
      </div>

      <div
        style={{
          position: 'absolute',
          left: 110,
          top: 760,
          display: 'flex',
          alignItems: 'flex-end',
          gap: 18,
          opacity: counterIn,
          transform: `translateY(${(1 - counterIn) * 24}px)`,
        }}
      >
        <span
          style={{
            fontFamily: MONO,
            fontSize: 96,
            lineHeight: 1,
            color: '#FFFFFF',
            fontWeight: 700,
            textShadow: `0 0 50px ${C.red}55`,
          }}
        >
          ×{count.toString().padStart(2, '0')}
        </span>
        <span style={{fontFamily: MONO, fontSize: 18, color: '#7F8AA0', letterSpacing: 2, paddingBottom: 10}}>
          SCROLLS / ARTICLE
        </span>
      </div>

      <div
        style={{
          position: 'absolute',
          left: 1420,
          top: 246,
          width: 340,
          height: 430,
          background: 'radial-gradient(closest-side, rgba(255,92,110,0.16), transparent 72%)',
          filter: 'blur(4px)',
        }}
      />

      <Pop delay={6} style={{position: 'absolute', left: 1490, top: 230}}>
        <MouseWheel spin={frame * 2.6} width={190} accent={C.red} />
      </Pop>

      {[
        {d: 18, y: 300, x: 1330},
        {d: 40, y: 420, x: 1382},
        {d: 62, y: 540, x: 1430},
      ].map((b, i) => {
        const p = springIn(frame, fps, b.d);
        return (
          <div
            key={i}
            style={{
              position: 'absolute',
              left: b.x,
              top: b.y,
              opacity: p * 0.9,
              transform: `translateY(${(1 - p) * 18}px)`,
              fontFamily: MONO,
              fontSize: 16,
              letterSpacing: 2,
              color: '#B9C6D8',
              border: '1px solid #2E3A4E',
              background: '#0C1119',
              padding: '8px 12px',
              borderRadius: 7,
              boxShadow: '0 10px 30px rgba(0,0,0,0.45)',
            }}
          >
            1 格
          </div>
        );
      })}

      <div
        style={{
          position: 'absolute',
          left: 110,
          bottom: 56,
          fontFamily: MONO,
          fontSize: 15,
          letterSpacing: 3,
          color: '#4E5A70',
        }}
      >
        1995 — 2026 · 滚轮没有变
      </div>
    </AbsoluteFill>
  );
};
