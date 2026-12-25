import React from 'react';
import {AbsoluteFill, interpolate, useCurrentFrame, useVideoConfig} from 'remotion';
import {Background, SceneTag} from '../components/Background';
import {Headline, Kicker, Rise, Subline} from '../components/Type';
import {WinFrame} from '../components/Chrome';
import {Article, Chip, StatusPill} from '../components/MockContent';
import {Cursor, Ripple, SpeedLines} from '../components/InputFx';
import {C, MONO} from '../theme';
import {easeOut, springIn} from '../lib/anim';

export const InertiaScene: React.FC = () => {
  const frame = useCurrentFrame();
  const {fps} = useVideoConfig();

  const velocity = 34 * Math.exp(-0.026 * frame);
  const scrollY = (34 / 0.026) * (1 - Math.exp(-0.026 * frame));
  const intensity = velocity / 34;
  const release = interpolate(frame, [12, 20], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });
  const fling = interpolate(frame, [18, 62], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
    easing: easeOut,
  });

  const start = {x: 640, y: 420};
  const cursorAt = (t: number) => {
    const q = interpolate(t, [18, 62], [0, 1], {
      extrapolateLeft: 'clamp',
      extrapolateRight: 'clamp',
      easing: easeOut,
    });
    return {x: start.x + 520 * q, y: start.y - 360 * q};
  };
  const cursor = cursorAt(frame);
  const ghost1 = cursorAt(frame - 5);
  const ghost2 = cursorAt(frame - 10);

  const line = springIn(frame, fps, 140);

  return (
    <AbsoluteFill>
      <Background tint={C.accent} />
      <SceneTag index="04" label="惯性抛掷" />

      <div style={{position: 'absolute', left: 110, top: 250, width: 470}}>
        <Kicker>PHYSICS, NOT CSS</Kicker>
        <Rise delay={8}>
          <Headline size={112} style={{marginTop: 26}}>
            松手
            <br />
            让它滑
          </Headline>
        </Rise>
        <Rise delay={22}>
          <Subline style={{marginTop: 30}}>
            速度会保留，然后自然衰减。
            <br />
            像把内容轻轻抛出去。
          </Subline>
        </Rise>
      </div>

      <div
        style={{
          position: 'absolute',
          left: 110,
          top: 700,
          opacity: line,
          transform: `translateY(${(1 - line) * 22}px)`,
          borderLeft: `3px solid ${C.accent}`,
          paddingLeft: 18,
          maxWidth: 420,
        }}
      >
        <div style={{fontFamily: MONO, fontSize: 13, letterSpacing: 3, color: '#68748B'}}>SETTLE</div>
        <div style={{fontFamily: 'Microsoft YaHei, sans-serif', fontSize: 25, color: '#D9E2F1', marginTop: 8, fontWeight: 600}}>
          停在你想到的位置
        </div>
      </div>

      <WinFrame
        title="长文档 · 阅读"
        width={1240}
        height={760}
        style={{position: 'absolute', left: 600, top: 185}}
        badge={<StatusPill text="惯性滑行" color={C.lime} />}
      >
        <Article scrollY={scrollY} blur={Math.min(4, velocity / 34 * 4)} />
        <SpeedLines intensity={intensity} width={1240} height={712} />

        <div style={{position: 'absolute', right: 30, bottom: 26, zIndex: 26}}>
          <div
            style={{
              width: 280,
              padding: '14px 18px',
              borderRadius: 12,
              background: 'rgba(8,12,18,0.86)',
              border: '1px solid #2A3549',
              backdropFilter: 'blur(8px)',
            }}
          >
            <div style={{display: 'flex', justifyContent: 'space-between', fontFamily: MONO, fontSize: 12, letterSpacing: 2, color: '#72809A'}}>
              <span>VELOCITY</span>
              <span style={{color: C.accentSoft}}>{velocity.toFixed(1)} px/f</span>
            </div>
            <div style={{height: 6, background: '#1A2434', borderRadius: 3, marginTop: 10, overflow: 'hidden'}}>
              <div style={{width: `${intensity * 100}%`, height: '100%', background: C.accent, boxShadow: `0 0 16px ${C.accent}`}} />
            </div>
          </div>
        </div>

        <div
          style={{
            position: 'absolute',
            right: 30,
            top: 22,
            zIndex: 24,
            opacity: interpolate(frame, [50, 72], [0, 1], {extrapolateLeft: 'clamp', extrapolateRight: 'clamp'}),
          }}
        >
          <Chip color={C.accentSoft}>抛掷 · FLING</Chip>
        </div>

        <Ripple x={start.x} y={start.y} progress={interpolate(frame, [8, 70], [0, 1], {extrapolateLeft: 'clamp', extrapolateRight: 'clamp'})} />

        <Cursor x={ghost2.x} y={ghost2.y} opacity={frame > 20 ? 0.18 : 0} />
        <Cursor x={ghost1.x} y={ghost1.y} opacity={frame > 20 ? 0.35 : 0} />
        <Cursor
          x={cursor.x}
          y={cursor.y}
          opacity={interpolate(frame, [0, 10, 70, 90], [0, 0.9, 0.9, 0], {extrapolateLeft: 'clamp', extrapolateRight: 'clamp'})}
          pressed={release * (1 - fling)}
        />
      </WinFrame>
    </AbsoluteFill>
  );
};
