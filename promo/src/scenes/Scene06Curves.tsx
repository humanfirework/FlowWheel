import React from 'react';
import {AbsoluteFill, useCurrentFrame, useVideoConfig, spring, interpolate} from 'remotion';
import {Background, SceneTag} from '../components/Background';
import {Headline, Kicker, Rise, Subline} from '../components/Type';
import {Card, Row, Segmented, SettingsWindow, Toggle} from '../components/Chrome';
import {CurveChart} from '../components/MockContent';
import {C, MONO} from '../theme';

const PRESETS = ['线性', '指数', '对数', 'S 形', '自定义'];
const LOWER = ['LINEAR', 'EXPONENTIAL', 'LOGARITHMIC', 'S-CURVE', 'CUSTOM'];
const DESCS = [
  '速度随距离匀速增加，最可预测。',
  '起步快，越拖越激进，适合长文快速掠过。',
  '起步克制，后段加速明显，容易精准控制。',
  '两端平缓，中段灵敏，手感最自然。',
  '拖两个控制点，画出只属于你的曲线。',
];

export const CurvesScene: React.FC = () => {
  const frame = useCurrentFrame();
  const {fps} = useVideoConfig();

  const start = 28;
  const cycle = 46;
  const cycleIndex = frame < start ? -1 : Math.floor((frame - start) / cycle);
  const active = cycleIndex <= 0 ? 0 : cycleIndex % 5;
  const prev = cycleIndex <= 0 ? 0 : active === 0 ? 4 : active - 1;
  const local = frame < start ? 0 : (frame - start) % cycle;
  const morph = spring({
    frame: local,
    fps,
    config: {stiffness: 130, damping: 22, mass: 0.7},
  });

  const opacityOn = interpolate(frame, [196, 214], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });
  const limitOn = interpolate(frame, [240, 258], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

  const chipSpring = spring({frame: frame - 198, fps, config: {damping: 16}});

  return (
    <AbsoluteFill>
      <Background tint={C.accent} />
      <SceneTag index="06" label="加速度曲线" />

      <div style={{position: 'absolute', left: 110, top: 240, width: 460}}>
        <Kicker>ACCELERATION CURVE</Kicker>
        <Rise delay={8}>
          <Headline size={108} style={{marginTop: 26}}>
            手感
            <br />
            自己调
          </Headline>
        </Rise>
        <Rise delay={22}>
          <Subline style={{marginTop: 30}}>
            五种曲线随你选，
            <br />
            也能拖控制点自己画。
          </Subline>
        </Rise>
      </div>

      <div style={{position: 'absolute', left: 110, top: 690, width: 460}}>
        <div style={{fontFamily: MONO, fontSize: 12, letterSpacing: 4, color: '#5F6C84'}}>CURRENT PRESET</div>
        <div style={{display: 'flex', alignItems: 'baseline', gap: 12, marginTop: 8}}>
          <span style={{fontFamily: 'Microsoft YaHei, sans-serif', fontSize: 42, fontWeight: 800, color: '#EEF3FC'}}>
            {PRESETS[active]}
          </span>
          <span style={{fontFamily: MONO, fontSize: 15, letterSpacing: 2, color: C.accent}}>{LOWER[active]}</span>
        </div>
        <div style={{fontFamily: 'Microsoft YaHei, sans-serif', fontSize: 17, color: '#7C89A1', marginTop: 10, lineHeight: 1.6, maxWidth: 420}}>
          {DESCS[active]}
        </div>
      </div>

      <SettingsWindow
        width={1200}
        height={810}
        page="BEHAVIOR / CURVE"
        title="加速度曲线"
        activeIndex={1}
        style={{position: 'absolute', left: 620, top: 140}}
      >
        <Segmented items={PRESETS} active={active} width={828} />
        <div style={{height: 14}} />
        <Card style={{height: 372, padding: 18, display: 'flex', alignItems: 'center', justifyContent: 'center'}}>
          <CurveChart
            active={active}
            prev={prev}
            morph={morph}
            width={828}
            height={336}
            showControls={active === 4 ? Math.min(1, morph) : 0}
          />
        </Card>
        <div style={{height: 12}} />
        <Card style={{padding: '6px 20px', display: 'flex', gap: 26, alignItems: 'center'}}>
          <div style={{flex: 1}}>
            <Row
              title="智能透明度"
              desc="快速滚动或鼠标靠近时，锚点自动淡出"
              right={
                <div style={{position: 'relative'}}>
                  <div
                    style={{
                      position: 'absolute',
                      inset: -6,
                      borderRadius: 20,
                      border: `1px solid ${C.accent}`,
                      opacity: chipSpring > 0 && chipSpring < 1 ? 0.6 : 0,
                    }}
                  />
                  <Toggle on={opacityOn} />
                </div>
              }
            />
          </div>
          <div style={{width: 1, height: 46, background: '#2C3346'}} />
          <div style={{flex: 1}}>
            <Row
              title="突破速度上限"
              desc="移除最大滚动速度，想多快就多快"
              right={<Toggle on={limitOn} />}
            />
          </div>
        </Card>
      </SettingsWindow>
    </AbsoluteFill>
  );
};
