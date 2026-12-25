import React from 'react';
import {AbsoluteFill, interpolate, useCurrentFrame, useVideoConfig} from 'remotion';
import {Background, SceneTag} from '../components/Background';
import {Pop} from '../components/Type';
import {C, FONT, MONO} from '../theme';
import {easeOut, springIn} from '../lib/anim';

export const HookB: React.FC = () => {
  const frame = useCurrentFrame();
  const {fps} = useVideoConfig();
  const chars = ['换', '一', '种', '滚', '法'];
  const line = springIn(frame, fps, 44);

  return (
    <AbsoluteFill>
      <Background tint={C.accent} />

      <div
        style={{
          position: 'absolute',
          right: 60,
          top: -60,
          fontFamily: MONO,
          fontSize: 460,
          fontWeight: 700,
          color: '#FFFFFF',
          opacity: 0.035,
          lineHeight: 1,
        }}
      >
        02
      </div>

      {[0, 1, 2, 3].map((i) => {
        const p = ((frame / 90 + i * 0.22) % 1);
        const size = 240 + p * 900;
        return (
          <div
            key={i}
            style={{
              position: 'absolute',
              left: 960 - size / 2,
              top: 480 - size / 2,
              width: size,
              height: size,
              borderRadius: '50%',
              border: `1px solid ${C.accent}`,
              opacity: (1 - p) * 0.28,
              boxShadow: `0 0 40px ${C.accent}11`,
            }}
          />
        );
      })}

      <div
        style={{
          position: 'absolute',
          left: 0,
          right: 0,
          top: 300,
          display: 'flex',
          justifyContent: 'center',
          alignItems: 'center',
          gap: 14,
        }}
      >
        {chars.map((ch, i) => (
          <Pop key={ch} delay={10 + i * 5}>
            <div
              style={{
                fontFamily: FONT,
                fontSize: 208,
                fontWeight: 800,
                lineHeight: 1,
                color: i === 2 ? C.accent : C.text,
                textShadow:
                  i === 2
                    ? `0 0 70px ${C.accent}88, 0 20px 60px rgba(0,0,0,0.6)`
                    : '0 20px 60px rgba(0,0,0,0.6)',
                transform: `rotate(${(i % 2 === 0 ? -1 : 1) * 1.6}deg)`,
                letterSpacing: 4,
              }}
            >
              {ch}
            </div>
          </Pop>
        ))}
      </div>

      <div
        style={{
          position: 'absolute',
          left: 960 - 420,
          top: 640,
          width: 840,
          height: 4,
          background: C.accent,
          transform: `scaleX(${line})`,
          transformOrigin: 'center',
          boxShadow: `0 0 30px ${C.accent}`,
          borderRadius: 2,
        }}
      />

      <div
        style={{
          position: 'absolute',
          left: 0,
          right: 0,
          top: 700,
          textAlign: 'center',
          opacity: interpolate(frame, [56, 76], [0, 1], {
            extrapolateLeft: 'clamp',
            extrapolateRight: 'clamp',
            easing: easeOut,
          }),
          fontFamily: MONO,
          fontSize: 24,
          letterSpacing: 8,
          color: '#9AA7BF',
        }}
      >
        MIDDLE BUTTON · DRAG · INERTIA
      </div>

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
        FLOWWHEEL · WINDOWS SCROLL EXPERIENCE
      </div>

      <SceneTag index="02" label="换一种滚法" />
    </AbsoluteFill>
  );
};
