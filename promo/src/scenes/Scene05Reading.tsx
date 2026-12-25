import React from 'react';
import {AbsoluteFill, interpolate, useCurrentFrame, useVideoConfig} from 'remotion';
import {Background, SceneTag} from '../components/Background';
import {Headline, Kicker, Rise, Subline} from '../components/Type';
import {WinFrame} from '../components/Chrome';
import {Article, StatusPill} from '../components/MockContent';
import {Cursor, Ripple} from '../components/InputFx';
import {C, MONO} from '../theme';
import {easeInOut, easeOut, springIn} from '../lib/anim';

export const ReadingScene: React.FC = () => {
  const frame = useCurrentFrame();
  const {fps} = useVideoConfig();

  const scrollY = Math.min(
    1460,
    Math.max(0, frame - 66) * 2.15 + Math.pow(Math.max(0, frame - 180), 2) * 0.004,
  );

  const moveOut = interpolate(frame, [78, 164], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
    easing: easeInOut,
  });
  const cursor = {
    x: 570 - 505 * moveOut,
    y: 346 - 80 * moveOut,
  };
  const cursorOpacity = interpolate(frame, [0, 8, 168, 190], [0, 1, 1, 0.18], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

  const ui = springIn(frame, fps, 74);
  const speedVal = 1.0 + interpolate(frame, [180, 300], [0, 0.8], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });
  const ticks = [190, 220, 250, 280].map((t) =>
    Math.max(0, 1 - Math.abs(frame - t) / 16),
  );
  const tickPulse = Math.max(...ticks);

  const doubleClick = interpolate(frame, [30, 72], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

  return (
    <AbsoluteFill>
      <Background tint={C.accent} />
      <SceneTag index="05" label="阅读模式" />

      <div style={{position: 'absolute', left: 110, top: 250, width: 520}}>
        <Kicker>READING MODE</Kicker>
        <Rise delay={8}>
          <Headline size={106} style={{marginTop: 26}}>
            一个热键
            <br />
            解放双手
          </Headline>
        </Rise>
        <Rise delay={22}>
          <Subline style={{marginTop: 30}}>
            内容自己往下走。
            <br />
            滚轮，只负责调速。
          </Subline>
        </Rise>
      </div>

      <Rise delay={40} style={{position: 'absolute', left: 110, top: 700}}>
        <div style={{display: 'flex', flexDirection: 'column', gap: 12}}>
          {[
            {n: '①', t: 'Ctrl + Alt + R 进入阅读模式'},
            {n: '②', t: '滚轮上下，调整滚动速度'},
          ].map((s) => (
            <div key={s.n} style={{display: 'flex', alignItems: 'center', gap: 12}}>
              <span style={{fontFamily: MONO, fontSize: 15, color: C.accent, border: `1px solid ${C.accent}44`, background: `${C.accent}12`, width: 26, height: 26, borderRadius: 6, display: 'flex', alignItems: 'center', justifyContent: 'center'}}>
                {s.n}
              </span>
              <span style={{fontFamily: 'Microsoft YaHei, sans-serif', fontSize: 21, color: '#A7B3C8'}}>{s.t}</span>
            </div>
          ))}
        </div>
      </Rise>

      <WinFrame
        title="长文档 · 阅读"
        width={1140}
        height={760}
        style={{position: 'absolute', left: 700, top: 180}}
        badge={<StatusPill text="自动滚屏" color={C.lime} glow={0.6 + tickPulse} />}
      >
        <Article scrollY={scrollY} />

        <div
          style={{
            position: 'absolute',
            left: 0,
            right: 0,
            top: 80 + (scrollY % 420),
            height: 90,
            background: `linear-gradient(180deg, transparent, ${C.accent}14, transparent)`,
            opacity: 0.8,
            zIndex: 3,
            pointerEvents: 'none',
          }}
        />

        <div
          style={{
            position: 'absolute',
            right: 28,
            top: 24,
            opacity: ui,
            transform: `translateY(${(1 - ui) * -16}px)`,
            zIndex: 28,
          }}
        >
          <div
            style={{
              width: 230,
              padding: '16px 18px',
              borderRadius: 13,
              background: 'rgba(8,12,18,0.9)',
              border: `1px solid ${C.accent}44`,
              boxShadow: `0 0 ${20 + tickPulse * 30}px ${C.accent}33`,
              backdropFilter: 'blur(8px)',
            }}
          >
            <div style={{display: 'flex', alignItems: 'center', justifyContent: 'space-between'}}>
              <span style={{fontFamily: MONO, fontSize: 11, letterSpacing: 3, color: '#6F7D96'}}>AUTO SCROLL</span>
              <div
                style={{
                  width: 20,
                  height: 24,
                  borderRadius: 10,
                  border: `1px solid ${C.accent}`,
                  position: 'relative',
                  boxShadow: `0 0 ${10 + tickPulse * 12}px ${C.accent}66`,
                }}
              >
                <div
                  style={{
                    position: 'absolute',
                    left: 4,
                    right: 4,
                    top: 6,
                    height: 5,
                    borderRadius: 3,
                    background: C.accent,
                    transform: `translateY(${(frame % 8) - 3}px)`,
                  }}
                />
              </div>
            </div>
            <div style={{display: 'flex', alignItems: 'baseline', gap: 8, marginTop: 10}}>
              <span style={{fontFamily: MONO, fontSize: 38, fontWeight: 700, color: C.accent, textShadow: `0 0 26px ${C.accent}66`}}>
                {speedVal.toFixed(1)}×
              </span>
              <span style={{fontFamily: 'Microsoft YaHei, sans-serif', fontSize: 14, color: '#7D8AA2'}}>滚动速度</span>
            </div>
          </div>
        </div>

        <Ripple x={570} y={346} progress={interpolate(frame, [26, 82], [0, 1], {extrapolateLeft: 'clamp', extrapolateRight: 'clamp'})} />
        <Cursor x={cursor.x} y={cursor.y} opacity={cursorOpacity} />

        <div
          style={{
            position: 'absolute',
            left: 606,
            top: 368,
            display: 'flex',
            gap: 6,
            opacity: interpolate(frame, [22, 34, 112, 134], [0, 1, 1, 0], {extrapolateLeft: 'clamp', extrapolateRight: 'clamp'}),
            zIndex: 26,
          }}
        >
          {['Ctrl', 'Alt', 'R'].map((k, i) => {
            const pressP = interpolate(
              frame,
              [28 + i * 4, 34 + i * 4, 50 + i * 4, 58 + i * 4],
              [0, 1, 1, 0],
              {extrapolateLeft: 'clamp', extrapolateRight: 'clamp'},
            );
            return (
              <div
                key={k}
                style={{
                  padding: '7px 11px',
                  borderRadius: 7,
                  border: `1px solid ${pressP > 0.4 ? C.accent : '#39445A'}`,
                  background: pressP > 0.4 ? `${C.accent}22` : '#0B1018',
                  color: pressP > 0.4 ? '#EAF6FF' : '#9BA8BE',
                  fontFamily: MONO,
                  fontSize: 14,
                  letterSpacing: 1,
                  boxShadow: pressP > 0.4 ? `0 0 20px ${C.accent}66` : 'none',
                  transform: `translateY(${pressP * 2}px)`,
                }}
              >
                {k}
              </div>
            );
          })}
        </div>

        <div
          style={{
            position: 'absolute',
            left: 610,
            top: 420,
            opacity: interpolate(frame, [24, 40, 76, 92], [0, 1, 1, 0], {extrapolateLeft: 'clamp', extrapolateRight: 'clamp'}),
            zIndex: 26,
          }}
        >
          <div style={{fontFamily: MONO, fontSize: 11, letterSpacing: 3, color: C.accentSoft}}>
            READING HOTKEY
          </div>
        </div>
      </WinFrame>

      <div
        style={{
          position: 'absolute',
          left: 700,
          top: 90,
          fontFamily: MONO,
          fontSize: 14,
          letterSpacing: 3,
          color: '#4F5B71',
          opacity: 0.65,
        }}
      >
        {Math.round(scrollY)} px / 1460 px
      </div>
    </AbsoluteFill>
  );
};
