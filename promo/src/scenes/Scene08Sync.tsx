import React from 'react';
import {AbsoluteFill, interpolate, useCurrentFrame, useVideoConfig} from 'remotion';
import {Background, SceneTag} from '../components/Background';
import {Headline, Kicker, Rise, Subline} from '../components/Type';
import {WinFrame} from '../components/Chrome';
import {Article, CodePane, Chip, StatusPill} from '../components/MockContent';
import {C, MONO} from '../theme';
import {beatPulse, easeInOut} from '../lib/anim';

export const SyncScene: React.FC = () => {
  const frame = useCurrentFrame();
  const {fps} = useVideoConfig();
  const scrollY = interpolate(
    frame,
    [36, 140, 220, 320],
    [0, 900, 900, 380],
    {
      extrapolateLeft: 'clamp',
      extrapolateRight: 'clamp',
      easing: easeInOut,
    },
  );

  return (
    <AbsoluteFill>
      <Background tint={C.accent} />
      <SceneTag index="08" label="同步滚动" />

      <div style={{position: 'absolute', left: 110, top: 110, width: 900}}>
        <Kicker>SYNC SCROLL</Kicker>
        <Rise delay={8}>
          <Headline size={90} style={{marginTop: 18}}>
            一个滚动
            <br />
            另一个跟上
          </Headline>
        </Rise>
        <Rise delay={20}>
          <Subline style={{marginTop: 16, fontSize: 26}}>
            多屏、分屏、双文档——眼睛不用重新找位置。
          </Subline>
        </Rise>
      </div>

      <div style={{position: 'absolute', right: 110, top: 186, display: 'flex', gap: 10}}>
        <Chip color={C.accent}>SCROLL LINK</Chip>
      </div>

      <WinFrame
        title="长文档 · 阅读"
        width={800}
        height={560}
        style={{position: 'absolute', left: 110, top: 430}}
        badge={<StatusPill text="同步中" color={C.lime} glow={0.4 + beatPulse(frame, fps) * 0.6} />}
      >
        <Article scrollY={scrollY} />
      </WinFrame>

      <WinFrame
        title="AutoScrollManager.cs"
        width={800}
        height={560}
        style={{position: 'absolute', left: 1010, top: 430}}
        badge={<StatusPill text="同步中" color={C.lime} glow={0.4 + beatPulse(frame + 5, fps) * 0.6} />}
      >
        <CodePane scrollY={scrollY * 0.92} />
      </WinFrame>

      <div
        style={{
          position: 'absolute',
          left: 910,
          top: 680,
          width: 100,
          height: 2,
          backgroundImage: `linear-gradient(90deg, ${C.accent}00, ${C.accent}, ${C.accent}00)`,
          backgroundSize: '10px 2px',
          opacity: 0.85,
        }}
      />

      <div
        style={{
          position: 'absolute',
          left: 938,
          top: 654,
          width: 44,
          height: 44,
          borderRadius: 12,
          background: '#0B1017',
          border: `1px solid ${C.accent}66`,
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          fontFamily: MONO,
          fontSize: 11,
          letterSpacing: 1,
          color: C.accent,
          boxShadow: `0 0 ${16 + beatPulse(frame, fps) * 30}px ${C.accent}55`,
        }}
      >
        SYNC
      </div>

      <div
        style={{
          position: 'absolute',
          left: 910,
          top: 740,
          width: 100,
          textAlign: 'center',
          fontFamily: MONO,
          fontSize: 12,
          letterSpacing: 1,
          color: '#5E6B84',
        }}
      >
        −{Math.round(scrollY)} px
      </div>

      <div
        style={{
          position: 'absolute',
          left: 110,
          bottom: 46,
          fontFamily: MONO,
          fontSize: 13,
          letterSpacing: 3,
          color: '#4C586F',
        }}
      >
        SAME OFFSET · TWO WINDOWS
      </div>
    </AbsoluteFill>
  );
};
