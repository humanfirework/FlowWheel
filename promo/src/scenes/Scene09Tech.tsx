import React from 'react';
import {AbsoluteFill, useCurrentFrame, useVideoConfig} from 'remotion';
import {Background, SceneTag} from '../components/Background';
import {Headline, Kicker, Pop, Rise, Subline} from '../components/Type';
import {Chip, TechCard} from '../components/MockContent';
import {C, MONO} from '../theme';

export const TechScene: React.FC = () => {
  const frame = useCurrentFrame();
  const {fps} = useVideoConfig();

  return (
    <AbsoluteFill>
      <Background tint={C.accent} grid={0.34} />
      <SceneTag index="09" label="轻且干净" />

      <div style={{position: 'absolute', left: 0, right: 0, top: 150, display: 'flex', flexDirection: 'column', alignItems: 'center'}}>
        <Kicker>UNDER THE HOOD</Kicker>
        <Rise delay={8}>
          <Headline size={120} style={{marginTop: 22}}>
            轻，且干净
          </Headline>
        </Rise>
        <Rise delay={20}>
          <Subline style={{marginTop: 16, fontSize: 28}}>
            没有遥测，没有云，没有多余的东西。
          </Subline>
        </Rise>
      </div>

      <div
        style={{
          position: 'absolute',
          left: 126,
          top: 470,
          display: 'flex',
          gap: 28,
        }}
      >
        {[
          {v: '0', l: '遥测', d: '不向任何服务器发送数据', c: C.lime},
          {v: '100%', l: '本地存储', d: '设置只留在你的机器上', c: C.accent},
          {v: 'MIT', l: '开源', d: '完整源码，随时可审查', c: C.accentSoft},
          {v: '.NET 10', l: '原生', d: 'WPF 构建，自包含运行', c: C.amber},
        ].map((card, i) => {
          const delay = 18 + i * 8;
          return (
            <Pop key={card.l} delay={delay}>
              <TechCard value={card.v} label={card.l} desc={card.d} accent={card.c} width={396} />
            </Pop>
          );
        })}
      </div>

      <div
        style={{
          position: 'absolute',
          left: 0,
          right: 0,
          top: 770,
          display: 'flex',
          justifyContent: 'center',
          gap: 14,
        }}
      >
        {['DPI 感知', '托盘常驻', '深色 / 浅色主题', '最小权限'].map((t, i) => (
          <Rise key={t} delay={60 + i * 7}>
            <Chip color={i % 2 === 0 ? C.accent : C.accentSoft}>{t}</Chip>
          </Rise>
        ))}
      </div>

      <div
        style={{
          position: 'absolute',
          left: 110,
          bottom: 48,
          fontFamily: MONO,
          fontSize: 13,
          letterSpacing: 3,
          color: '#4C586F',
        }}
      >
        NO TELEMETRY · LOCAL ONLY · OPEN SOURCE
      </div>

      <div
        style={{
          position: 'absolute',
          right: 110,
          bottom: 48,
          fontFamily: MONO,
          fontSize: 13,
          letterSpacing: 2,
          color: '#3F4A5E',
        }}
      >
        FLOWWHEEL / {frame.toString().padStart(3, '0')}
      </div>
    </AbsoluteFill>
  );
};
