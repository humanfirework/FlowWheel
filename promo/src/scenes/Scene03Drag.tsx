import React from 'react';
import {AbsoluteFill, interpolate, useCurrentFrame, useVideoConfig} from 'remotion';
import {Background, SceneTag} from '../components/Background';
import {Headline, Kicker, Rise, Subline} from '../components/Type';
import {WinFrame} from '../components/Chrome';
import {Article, StatusPill, Chip} from '../components/MockContent';
import {Cursor, ScrollAnchor, SpeedLines} from '../components/InputFx';
import {C, MONO} from '../theme';
import {easeInOut, easeOut, springIn} from '../lib/anim';

export const DragScene: React.FC = () => {
  const frame = useCurrentFrame();
  const {fps} = useVideoConfig();

  const p1 = interpolate(frame, [22, 92], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
    easing: easeInOut,
  });
  const p2 = interpolate(frame, [108, 192], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
    easing: easeOut,
  });

  const anchor = {x: 500, y: 292};
  const dx = 210 * p1 + 330 * p2;
  const dy = 150 * p1 + 260 * p2;
  const dist = Math.hypot(dx, dy);
  const maxDist = Math.hypot(540, 410);
  const effective = Math.max(0, dist - 24);
  const speedNorm = Math.pow(effective / maxDist, 1.5);
  const scrollY = speedNorm * 1500;
  const speed = speedNorm * 3.4;
  const press = interpolate(frame, [10, 18], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });
  const panel = springIn(frame, fps, 26);
  const deadHint = interpolate(frame, [18, 34, 64, 78], [0, 1, 1, 0], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

  const cursorX = anchor.x + dx;
  const cursorY = anchor.y + dy;

  return (
    <AbsoluteFill>
      <Background tint={C.accent} />
      <SceneTag index="03" label="拖拽滚动" />

      <div style={{position: 'absolute', left: 110, top: 250, width: 520}}>
        <Kicker>DRAG TO SCROLL</Kicker>
        <Rise delay={10}>
          <Headline size={94} style={{marginTop: 26}}>
            拖得越远
            <br />
            滚得越快
          </Headline>
        </Rise>
        <Rise delay={24}>
          <Subline style={{marginTop: 30}}>
            按住中键，从锚点拖出去。
            <br />
            距离，就是油门。
          </Subline>
        </Rise>
      </div>

      <div
        style={{
          position: 'absolute',
          left: 110,
          top: 690,
          width: 470,
          opacity: panel,
          transform: `translateY(${(1 - panel) * 20}px)`,
        }}
      >
        <div
          style={{
            border: '1px solid #263146',
            background: 'linear-gradient(160deg, #101620, #0A0E15)',
            borderRadius: 16,
            padding: '22px 24px',
            boxShadow: '0 30px 70px rgba(0,0,0,0.45)',
          }}
        >
          <div style={{display: 'flex', justifyContent: 'space-between', alignItems: 'baseline'}}>
            <span style={{fontFamily: MONO, fontSize: 14, letterSpacing: 3, color: '#6E7B93'}}>SPEED</span>
            <span style={{fontFamily: MONO, fontSize: 40, color: C.accent, fontWeight: 700, textShadow: `0 0 30px ${C.accent}55`}}>
              ×{speed.toFixed(1)}
            </span>
          </div>
          <div
            style={{
              marginTop: 16,
              height: 10,
              borderRadius: 5,
              background: '#1A2231',
              overflow: 'hidden',
            }}
          >
            <div
              style={{
                width: `${Math.min(100, speedNorm * 100)}%`,
                height: '100%',
                background: `linear-gradient(90deg, #2E7CC4, ${C.accent}, ${C.accentSoft})`,
                boxShadow: `0 0 20px ${C.accent}`,
              }}
            />
          </div>
          <div style={{display: 'flex', justifyContent: 'space-between', marginTop: 14, fontFamily: MONO, fontSize: 13, color: '#67738A'}}>
            <span>距离 {Math.round(dist)} px</span>
            <span>死区 24 px</span>
          </div>
        </div>
      </div>

      <div
        style={{
          position: 'absolute',
          left: 110,
          top: 870,
          opacity: interpolate(frame, [176, 206], [0, 1], {
            extrapolateLeft: 'clamp',
            extrapolateRight: 'clamp',
          }),
          transform: `translateY(${interpolate(frame, [176, 206], [10, 0], {
            extrapolateLeft: 'clamp',
            extrapolateRight: 'clamp',
          })}px)`,
        }}
      >
        <div style={{fontFamily: MONO, fontSize: 12, letterSpacing: 4, color: '#5D6A83'}}>RELEASE</div>
        <div style={{display: 'flex', alignItems: 'center', gap: 10, marginTop: 8}}>
          <span style={{fontFamily: 'Microsoft YaHei, sans-serif', fontSize: 21, color: '#C3CEE2'}}>松开中键，交给惯性</span>
          <span style={{fontSize: 20, color: C.accent}}>→</span>
        </div>
      </div>

      <WinFrame
        title="长文档 · 阅读"
        width={1180}
        height={760}
        style={{position: 'absolute', left: 690, top: 170}}
        badge={<StatusPill text="中键拖拽" color={C.accent} />}
      >
        <Article scrollY={scrollY} blur={Math.min(1.2, speedNorm * 1.6)} />
        <SpeedLines intensity={speedNorm * 0.75} width={1180} height={712} />

        <svg width={1180} height={712} style={{position: 'absolute', inset: 0, zIndex: 18, pointerEvents: 'none'}}>
          <line
            x1={anchor.x}
            y1={anchor.y}
            x2={cursorX}
            y2={cursorY}
            stroke={C.accentSoft}
            strokeWidth={1.5}
            strokeDasharray="5 7"
            opacity={0.55}
          />
        </svg>

        <ScrollAnchor x={anchor.x} y={anchor.y} radius={22 + dist * 0.16} opacity={press} pressed={press} label />
        <Cursor x={cursorX} y={cursorY} pressed={press} opacity={interpolate(frame, [0, 10], [0, 1], {extrapolateRight: 'clamp'})} />

        {deadHint > 0.01 ? (
          <div
            style={{
              position: 'absolute',
              left: anchor.x + 34,
              top: anchor.y + 44,
              opacity: deadHint,
              fontFamily: MONO,
              fontSize: 12,
              letterSpacing: 2,
              color: '#7D8AA2',
              border: '1px dashed #3A4559',
              borderRadius: 20,
              padding: '4px 10px',
              zIndex: 22,
            }}
          >
            死区 · 防误触
          </div>
        ) : null}

        <div
          style={{
            position: 'absolute',
            right: 26,
            top: 22,
            opacity: interpolate(frame, [70, 90], [0, 1], {extrapolateLeft: 'clamp', extrapolateRight: 'clamp'}),
            zIndex: 24,
          }}
        >
          <Chip color={C.accentSoft}>距离 = 速度</Chip>
        </div>
      </WinFrame>
    </AbsoluteFill>
  );
};
