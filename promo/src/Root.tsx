import React from 'react';
import {Composition} from 'remotion';
import {Promo} from './Promo';
import {FPS, H, W} from './theme';

export const RemotionRoot: React.FC = () => (
  <Composition
    id="FlowWheelPromo"
    component={Promo}
    durationInFrames={2700}
    fps={FPS}
    width={W}
    height={H}
  />
);
