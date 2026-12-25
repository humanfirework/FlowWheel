import React from 'react';
import {AbsoluteFill, Audio, Sequence, interpolate, staticFile, useCurrentFrame} from 'remotion';
import {C, SCENES} from './theme';
import {HookA} from './scenes/Scene01Hook';
import {HookB} from './scenes/Scene02HookB';
import {DragScene} from './scenes/Scene03Drag';
import {InertiaScene} from './scenes/Scene04Inertia';
import {ReadingScene} from './scenes/Scene05Reading';
import {CurvesScene} from './scenes/Scene06Curves';
import {FilterScene} from './scenes/Scene07Filter';
import {SyncScene} from './scenes/Scene08Sync';
import {TechScene} from './scenes/Scene09Tech';
import {CtaScene} from './scenes/Scene10Cta';

const order = [
  SCENES.hookA,
  SCENES.hookB,
  SCENES.drag,
  SCENES.inertia,
  SCENES.reading,
  SCENES.curves,
  SCENES.filter,
  SCENES.sync,
  SCENES.tech,
  SCENES.cta,
];

const TopRail: React.FC = () => {
  const frame = useCurrentFrame();
  return (
    <div
      style={{
        position: 'absolute',
        left: 96,
        right: 96,
        top: 0,
        height: 4,
        display: 'flex',
        gap: 8,
        zIndex: 80,
      }}
    >
      {order.map((s, i) => {
        const value = interpolate(frame, [s.start, s.start + s.len], [0, 1], {
          extrapolateLeft: 'clamp',
          extrapolateRight: 'clamp',
        });
        return (
          <div
            key={i}
            style={{
              flex: s.len,
              height: 4,
              background: 'rgba(255,255,255,0.07)',
              position: 'relative',
              overflow: 'hidden',
            }}
          >
            <div
              style={{
                position: 'absolute',
                inset: 0,
                width: `${value * 100}%`,
                background: value >= 1 ? C.accent : C.accent,
                boxShadow: value > 0 && value < 1 ? `0 0 14px ${C.accent}` : undefined,
                opacity: value === 0 ? 0 : 1,
              }}
            />
          </div>
        );
      })}
    </div>
  );
};

export const Promo: React.FC = () => {
  return (
    <AbsoluteFill style={{backgroundColor: C.bg}}>
      <Audio src={staticFile('audio/beat.wav')} volume={0.92} />

      <Sequence from={SCENES.hookA.start} durationInFrames={SCENES.hookA.len}>
        <HookA />
      </Sequence>
      <Sequence from={SCENES.hookB.start} durationInFrames={SCENES.hookB.len}>
        <HookB />
      </Sequence>
      <Sequence from={SCENES.drag.start} durationInFrames={SCENES.drag.len}>
        <DragScene />
      </Sequence>
      <Sequence from={SCENES.inertia.start} durationInFrames={SCENES.inertia.len}>
        <InertiaScene />
      </Sequence>
      <Sequence from={SCENES.reading.start} durationInFrames={SCENES.reading.len}>
        <ReadingScene />
      </Sequence>
      <Sequence from={SCENES.curves.start} durationInFrames={SCENES.curves.len}>
        <CurvesScene />
      </Sequence>
      <Sequence from={SCENES.filter.start} durationInFrames={SCENES.filter.len}>
        <FilterScene />
      </Sequence>
      <Sequence from={SCENES.sync.start} durationInFrames={SCENES.sync.len}>
        <SyncScene />
      </Sequence>
      <Sequence from={SCENES.tech.start} durationInFrames={SCENES.tech.len}>
        <TechScene />
      </Sequence>
      <Sequence from={SCENES.cta.start} durationInFrames={SCENES.cta.len}>
        <CtaScene />
      </Sequence>

      <TopRail />
    </AbsoluteFill>
  );
};
