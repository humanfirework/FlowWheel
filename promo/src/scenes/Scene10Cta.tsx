import React from 'react';
import {AbsoluteFill, Img, interpolate, staticFile, useCurrentFrame, useVideoConfig} from 'remotion';
import {Background} from '../components/Background';
import {Pop, Rise} from '../components/Type';
import {Chip} from '../components/MockContent';
import {C, FONT, MONO} from '../theme';
import {easeOut} from '../lib/anim';

export const CtaScene: React.FC = () => {
  const frame = useCurrentFrame();
  const {fps} = useVideoConfig();
  const ringRotate = frame * 0.35;
  const logoIn = interpolate(frame, [8, 34], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
    easing: easeOut,
  });
  const starIn = interpolate(frame, [100, 130], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

  return (
    <AbsoluteFill>
      <Background tint={C.accent} grid={0.3} />

      <div
        style={{
          position: 'absolute',
          left: 960 - 230,
          top: 70,
          width: 460,
          height: 460,
          opacity: logoIn,
        }}
      >
        <svg width={460} height={460} style={{position: 'absolute', inset: 0}}>
          <g transform={`rotate(${ringRotate} 230 230)`}>
            <circle cx={230} cy={230} r={190} fill="none" stroke={C.accent} strokeWidth={1} strokeDasharray="4 14" opacity={0.5} />
          </g>
          <circle cx={230} cy={230} r={150} fill="none" stroke={C.accent} strokeWidth={1} opacity={0.18} />
          {[0, 90, 180, 270].map((deg) => (
            <line
              key={deg}
              x1={230}
              y1={42}
              x2={230}
              y2={62}
              stroke={C.accent}
              strokeWidth={2}
              opacity={0.5}
              transform={`rotate(${deg} 230 230)`}
            />
          ))}
        </svg>
        <div
          style={{
            position: 'absolute',
            inset: 0,
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
          }}
        >
          <Img
            src={staticFile('logo.png')}
            style={{
              width: 180,
              filter: 'brightness(1.4) saturate(1.5) drop-shadow(0 0 46px rgba(77,166,255,0.45))',
            }}
          />
        </div>
      </div>

      <div
        style={{
          position: 'absolute',
          left: 0,
          right: 0,
          top: 545,
          display: 'flex',
          justifyContent: 'center',
          alignItems: 'center',
          gap: 20,
        }}
      >
        <Pop delay={34}>
          <div style={{fontFamily: FONT, fontSize: 92, fontWeight: 800, color: '#FFFFFF', letterSpacing: -1, textShadow: '0 18px 60px rgba(0,0,0,0.6)'}}>
            FlowWheel
          </div>
        </Pop>
        <Rise delay={48}>
          <div
            style={{
              fontFamily: MONO,
              fontSize: 16,
              letterSpacing: 2,
              color: C.accent,
              border: `1px solid ${C.accent}55`,
              background: `${C.accent}12`,
              borderRadius: 999,
              padding: '7px 14px',
            }}
          >
            v1.8.0
          </div>
        </Rise>
      </div>

      <Rise delay={58}>
        <div
          style={{
            position: 'absolute',
            left: 0,
            right: 0,
            top: 660,
            textAlign: 'center',
            fontFamily: FONT,
            fontSize: 31,
            color: '#9AA7BE',
            letterSpacing: 1,
          }}
        >
          把浏览器级滚屏，带到 Windows 的每一个角落。
        </div>
      </Rise>

      <Rise delay={76} style={{position: 'absolute', left: 960 - 480, top: 724, width: 960}}>
        <div
          style={{
            height: 96,
            borderRadius: 16,
            border: `1px solid ${C.accent}55`,
            background: 'linear-gradient(120deg, rgba(77,166,255,0.13), rgba(10,14,21,0.6))',
            boxShadow: `0 30px 90px rgba(0,0,0,0.55), 0 0 60px ${C.accent}22`,
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            gap: 16,
          }}
        >
          <svg width={26} height={26} viewBox="0 0 24 24" fill="none">
            <path
              d="M12 2C6.48 2 2 6.58 2 12.26c0 4.53 2.87 8.37 6.86 9.73.5.1.68-.22.68-.49 0-.24-.01-1.05-.01-1.9-2.79.62-3.38-1.21-3.38-1.21-.46-1.19-1.12-1.51-1.12-1.51-.91-.64.07-.62.07-.62 1.01.07 1.54 1.06 1.54 1.06.9 1.56 2.36 1.11 2.93.85.09-.66.35-1.11.63-1.37-2.22-.26-4.56-1.14-4.56-5.06 0-1.12.39-2.03 1.03-2.75-.1-.26-.45-1.3.1-2.71 0 0 .84-.27 2.75 1.05A9.3 9.3 0 0 1 12 6.83c.85 0 1.71.12 2.51.34 1.91-1.32 2.75-1.05 2.75-1.05.55 1.41.2 2.45.1 2.71.64.72 1.03 1.63 1.03 2.75 0 3.93-2.35 4.79-4.58 5.05.36.32.68.95.68 1.92 0 1.39-.01 2.51-.01 2.85 0 .27.18.6.69.49A10.03 10.03 0 0 0 22 12.26C22 6.58 17.52 2 12 2Z"
              fill={C.accent}
            />
          </svg>
          <span style={{fontFamily: MONO, fontSize: 30, letterSpacing: 0.5, color: '#EAF4FF'}}>
            github.com/humanfirework/FlowWheel
          </span>
        </div>
      </Rise>

      <div
        style={{
          position: 'absolute',
          left: 0,
          right: 0,
          top: 840,
          display: 'flex',
          justifyContent: 'center',
          gap: 12,
        }}
      >
        {['Releases 下载', 'Scoop 安装', 'MIT 开源', '免费使用'].map((t, i) => (
          <Rise key={t} delay={96 + i * 6}>
            <Chip color={i === 1 ? C.accentSoft : C.accent}>{t}</Chip>
          </Rise>
        ))}
      </div>

      <div
        style={{
          position: 'absolute',
          left: 0,
          right: 0,
          top: 906,
          textAlign: 'center',
          opacity: starIn,
          fontFamily: FONT,
          fontSize: 23,
          color: C.accentSoft,
          letterSpacing: 1,
        }}
      >
        点个 Star，就是最好的支持
      </div>

      <div
        style={{
          position: 'absolute',
          left: 110,
          bottom: 44,
          fontFamily: MONO,
          fontSize: 13,
          letterSpacing: 3,
          color: '#465168',
        }}
      >
        WINDOWS 10 / 11 · .NET 10 · v1.8.0
      </div>
      <div
        style={{
          position: 'absolute',
          right: 110,
          bottom: 44,
          fontFamily: MONO,
          fontSize: 13,
          letterSpacing: 3,
          color: '#465168',
        }}
      >
        FLOWWHEEL
      </div>
    </AbsoluteFill>
  );
};
