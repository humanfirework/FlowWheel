import React from 'react';
import {AbsoluteFill, interpolate, useCurrentFrame, useVideoConfig} from 'remotion';
import {Background, SceneTag} from '../components/Background';
import {Headline, Kicker, Rise, Subline} from '../components/Type';
import {Card, Row, SettingsWindow} from '../components/Chrome';
import {AppRow, Chip, HotkeyCard} from '../components/MockContent';
import {C, MONO} from '../theme';
import {easeOut} from '../lib/anim';

const Radio: React.FC<{on: boolean}> = ({on}) => (
  <div
    style={{
      width: 22,
      height: 22,
      borderRadius: 11,
      border: `2px solid ${on ? C.accent : '#3B4458'}`,
      boxShadow: on ? `0 0 16px ${C.accent}66` : 'none',
      display: 'flex',
      alignItems: 'center',
      justifyContent: 'center',
    }}
  >
    {on ? <div style={{width: 9, height: 9, borderRadius: 5, background: C.accent}} /> : null}
  </div>
);

export const FilterScene: React.FC = () => {
  const frame = useCurrentFrame();
  const {fps} = useVideoConfig();
  const apps = ['flowwheel', 'csgo', 'valorant', 'dota2', 'league of legends'];

  const pressAt = (t: number) =>
    interpolate(frame, [t, t + 5, t + 20], [0, 1, 0], {
      extrapolateLeft: 'clamp',
      extrapolateRight: 'clamp',
    });
  const press: [number, number, number] = [
    Math.max(pressAt(196), pressAt(288)),
    Math.max(pressAt(210), pressAt(302)),
    Math.max(pressAt(224), pressAt(316)),
  ];

  const cardIn = interpolate(frame, [110, 150], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
    easing: easeOut,
  });

  const flash = interpolate(frame, [116, 124, 150, 170], [0, 0.55, 0.55, 0], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

  return (
    <AbsoluteFill>
      <Background tint={C.accent} />
      <SceneTag index="07" label="应用过滤" />

      <div style={{position: 'absolute', left: 110, top: 136, width: 700}}>
        <Kicker>APP FILTER</Kicker>
        <Rise delay={8}>
          <Headline size={86} style={{marginTop: 22}}>
            游戏里，不误触
          </Headline>
        </Rise>
        <Rise delay={22}>
          <Subline style={{marginTop: 20, fontSize: 26}}>
            黑名单 / 白名单，按应用决定是否启用。
          </Subline>
        </Rise>
      </div>

      <SettingsWindow
        width={1140}
        height={670}
        page="FILTER"
        title="应用过滤"
        activeIndex={2}
        style={{position: 'absolute', left: 110, top: 390}}
      >
        <Card style={{padding: '4px 20px'}}>
          <Row title="黑名单（屏蔽以下）" desc="列表内的应用不启用自动滚屏" right={<Radio on />} />
          <div style={{height: 1, background: '#2A3144'}} />
          <Row title="白名单（仅允许以下）" desc="只在列表内的应用启用" right={<Radio on={false} />} />
        </Card>

        <div style={{height: 12}} />

        <Card style={{padding: '12px 0 0'}}>
          <div style={{display: 'flex', alignItems: 'center', gap: 12, padding: '0 20px 10px'}}>
            <span style={{fontFamily: 'Microsoft YaHei, sans-serif', fontSize: 17, color: '#E5EBF6', flex: 1}}>应用列表</span>
            <Chip color={C.red}>5 个应用</Chip>
            <div style={{width: 34, height: 30, borderRadius: 7, border: `1px solid ${C.accent}66`, background: `${C.accent}18`, display: 'flex', alignItems: 'center', justifyContent: 'center', color: C.accent, fontSize: 20}}>
              +
            </div>
          </div>
          {apps.map((app, i) => {
            const dim = interpolate(frame, [100 + i * 10, 116 + i * 10], [0, 1], {
              extrapolateLeft: 'clamp',
              extrapolateRight: 'clamp',
            });
            return <AppRow key={app} name={app} dim={dim} />;
          })}
          <div style={{padding: '9px 20px', fontFamily: 'Microsoft YaHei, sans-serif', fontSize: 13, color: '#5E6A80'}}>
            Tip: 把 .exe 拖到这里即可添加
          </div>
        </Card>
      </SettingsWindow>

      <div
        style={{
          position: 'absolute',
          left: 110,
          top: 386,
          width: 1140,
          height: 46,
          borderRadius: 10,
          background: `${C.red}${Math.round(flash * 70).toString(16).padStart(2, '0')}`,
          opacity: flash,
          pointerEvents: 'none',
        }}
      />

      <div
        style={{
          position: 'absolute',
          left: 1330,
          top: 300,
          width: 470,
          opacity: cardIn,
          transform: `translateY(${(1 - cardIn) * 30}px)`,
        }}
      >
        <HotkeyCard press={press} width={470} />
        <div
          style={{
            marginTop: 14,
            width: 470,
            borderRadius: 14,
            border: '1px solid #243146',
            background: 'linear-gradient(160deg, #101620, #0A0E15)',
            padding: '17px 20px',
          }}
        >
          <div style={{display: 'flex', alignItems: 'center', gap: 8}}>
            <span style={{width: 6, height: 6, borderRadius: 3, background: C.lime, boxShadow: `0 0 10px ${C.lime}`}} />
            <span style={{fontFamily: MONO, fontSize: 12, letterSpacing: 3, color: '#7C89A2'}}>APP DETECTION</span>
          </div>
          <div style={{fontFamily: 'Microsoft YaHei, sans-serif', fontSize: 18, color: '#DCE5F3', marginTop: 9}}>
            FlowWheel 窗口激活时自动暂停
          </div>
          <div style={{fontFamily: 'Microsoft YaHei, sans-serif', fontSize: 14, color: '#71809A', marginTop: 6}}>
            不在自己的设置窗口里误触发
          </div>
        </div>
      </div>

      <div
        style={{
          position: 'absolute',
          right: 110,
          top: 140,
          opacity: interpolate(frame, [110, 140], [0, 1], {extrapolateLeft: 'clamp', extrapolateRight: 'clamp'}),
          display: 'flex',
          gap: 10,
        }}
      >
        <Chip color={C.red}>GAME / FULLSCREEN</Chip>
        <Chip color={C.lime}>已自动屏蔽</Chip>
      </div>
    </AbsoluteFill>
  );
};
