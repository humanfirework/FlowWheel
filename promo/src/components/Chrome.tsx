import React from 'react';
import {interpolateColors} from 'remotion';
import {C, FONT, MONO} from '../theme';

const WinControls: React.FC = () => (
  <div style={{display: 'flex', alignItems: 'center', gap: 22, opacity: 0.55}}>
    <div style={{width: 13, height: 1.5, background: '#C7D2E5'}} />
    <div style={{width: 12, height: 10, border: '1.5px solid #C7D2E5'}} />
    <div style={{position: 'relative', width: 12, height: 12}}>
      <div
        style={{
          position: 'absolute',
          top: 5.5,
          left: -1,
          width: 14,
          height: 1.5,
          background: '#C7D2E5',
          transform: 'rotate(45deg)',
        }}
      />
      <div
        style={{
          position: 'absolute',
          top: 5.5,
          left: -1,
          width: 14,
          height: 1.5,
          background: '#C7D2E5',
          transform: 'rotate(-45deg)',
        }}
      />
    </div>
  </div>
);

export const WinFrame: React.FC<{
  title: string;
  width: number;
  height: number;
  children: React.ReactNode;
  style?: React.CSSProperties;
  badge?: React.ReactNode;
  iconColor?: string;
  noPadding?: boolean;
}> = ({title, width, height, children, style, badge, iconColor = C.accent, noPadding}) => (
  <div
    style={{
      width,
      height,
      borderRadius: 18,
      overflow: 'hidden',
      background: '#10141D',
      border: '1px solid #2B3447',
      boxShadow:
        '0 50px 130px rgba(0,0,0,0.72), 0 0 0 1px rgba(255,255,255,0.04) inset, 0 0 90px rgba(77,166,255,0.10)',
      display: 'flex',
      flexDirection: 'column',
      ...style,
    }}
  >
    <div
      style={{
        height: 48,
        flex: '0 0 48px',
        display: 'flex',
        alignItems: 'center',
        gap: 12,
        padding: '0 18px',
        background: 'linear-gradient(180deg, #1C2333 0%, #151B29 100%)',
        borderBottom: '1px solid #232B3D',
      }}
    >
      <div
        style={{
          width: 22,
          height: 22,
          borderRadius: 6,
          background: `linear-gradient(135deg, ${iconColor}, #1B5F9E)`,
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          boxShadow: `0 0 18px ${iconColor}55`,
        }}
      >
        <div style={{position: 'relative', width: 12, height: 12}}>
          <div style={{position: 'absolute', left: 5, top: 0, width: 2, height: 12, background: '#fff', borderRadius: 1}} />
          <div style={{position: 'absolute', top: 5, left: 0, width: 12, height: 2, background: '#fff', borderRadius: 1}} />
        </div>
      </div>
      <span
        style={{
          fontFamily: FONT,
          fontSize: 17,
          color: '#C9D4E8',
          letterSpacing: 0.5,
        }}
      >
        {title}
      </span>
      {badge ? <div style={{marginLeft: 6}}>{badge}</div> : null}
      <div style={{flex: 1}} />
      <WinControls />
    </div>
    <div
      style={{
        position: 'relative',
        flex: 1,
        overflow: 'hidden',
        padding: noPadding ? 0 : undefined,
      }}
    >
      {children}
    </div>
  </div>
);

const NavIcon: React.FC<{name: string; color: string}> = ({name, color}) => {
  const common = {
    stroke: color,
    strokeWidth: 1.6,
    fill: 'none',
    strokeLinecap: 'round' as const,
    strokeLinejoin: 'round' as const,
  };
  return (
    <svg width={22} height={22} viewBox="0 0 20 20">
      {name === 'general' ? (
        <>
          <circle cx={10} cy={10} r={3.2} {...common} />
          <path
            d="M10 1.5v2.6M10 15.9v2.6M1.5 10h2.6M15.9 10h2.6M4 4l1.9 1.9M14.1 14.1L16 16M16 4l-1.9 1.9M5.9 14.1L4 16"
            {...common}
          />
        </>
      ) : null}
      {name === 'behavior' ? (
        <>
          <rect x={2.5} y={6} width={15} height={8} rx={4} {...common} />
          <circle cx={13} cy={10} r={2.3} {...common} />
        </>
      ) : null}
      {name === 'filter' ? (
        <path d="M2 3.5h16l-6.2 7v5.2l-3.6 2.3v-7.5z" {...common} />
      ) : null}
      {name === 'hotkey' ? (
        <>
          <rect x={1.8} y={5} width={16.4} height={10} rx={2.4} {...common} />
          <path d="M4.6 8h.6M8 8h.6M11.4 8h.6M14.8 8h.6M6 12h8" {...common} />
        </>
      ) : null}
      {name === 'about' ? (
        <>
          <circle cx={10} cy={10} r={7.8} {...common} />
          <path d="M10 9.2v4.6M10 6.2v.6" {...common} />
        </>
      ) : null}
    </svg>
  );
};

export const SettingsWindow: React.FC<{
  width: number;
  height: number;
  page: string;
  title: string;
  activeIndex: number;
  children: React.ReactNode;
  style?: React.CSSProperties;
}> = ({width, height, page, title, activeIndex, children, style}) => {
  const nav = [
    {key: 'general', label: '常规'},
    {key: 'behavior', label: '行为'},
    {key: 'filter', label: '应用过滤'},
    {key: 'hotkey', label: '快捷键'},
    {key: 'about', label: '关于'},
  ];
  return (
    <WinFrame title="FlowWheel 设置" width={width} height={height} style={style} noPadding>
      <div style={{display: 'flex', height: '100%', background: '#16161E'}}>
        <div
          style={{
            width: 252,
            flex: '0 0 252px',
            background: 'linear-gradient(170deg, #1E1E30 0%, #161622 100%)',
            borderRight: '1px solid #232B3D',
            padding: '26px 20px',
            display: 'flex',
            flexDirection: 'column',
          }}
        >
          <div style={{display: 'flex', alignItems: 'center', gap: 12, padding: '0 8px'}}>
            <div style={{position: 'relative', width: 26, height: 26}}>
              <div style={{position: 'absolute', left: 11.5, top: 0, width: 3, height: 26, background: C.accent, borderRadius: 2, boxShadow: `0 0 12px ${C.accent}88`}} />
              <div style={{position: 'absolute', top: 11.5, left: 0, width: 26, height: 3, background: C.accent, borderRadius: 2, boxShadow: `0 0 12px ${C.accent}88`}} />
            </div>
            <div>
              <div style={{fontFamily: FONT, fontSize: 25, fontWeight: 700, color: '#F2F5FB', letterSpacing: 0.2}}>
                FlowWheel
              </div>
              <div style={{fontFamily: MONO, fontSize: 13, color: '#7B849B', marginTop: 2}}>v1.8.0</div>
            </div>
          </div>

          <div style={{height: 34}} />
          {nav.map((item, i) => {
            const active = i === activeIndex;
            return (
              <div
                key={item.key}
                style={{
                  position: 'relative',
                  display: 'flex',
                  alignItems: 'center',
                  gap: 14,
                  padding: '14px 16px',
                  borderRadius: 10,
                  marginBottom: 6,
                  background: active ? '#353555' : 'transparent',
                  color: active ? '#FFFFFF' : '#8A93AB',
                }}
              >
                {active ? (
                  <div
                    style={{
                      position: 'absolute',
                      left: -20,
                      top: 12,
                      bottom: 12,
                      width: 3,
                      background: C.accent,
                      boxShadow: `0 0 14px ${C.accent}`,
                      borderRadius: 2,
                    }}
                  />
                ) : null}
                <NavIcon name={item.key} color={active ? C.accent : '#8A93AB'} />
                <span style={{fontFamily: FONT, fontSize: 19}}>{item.label}</span>
              </div>
            );
          })}

          <div style={{flex: 1}} />
          <div
            style={{
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'space-between',
              padding: '13px 16px',
              background: '#1B1B2A',
              borderRadius: 12,
            }}
          >
            <span style={{fontFamily: FONT, fontSize: 17, color: '#B9C2D6'}}>暗夜模式</span>
            <div style={{width: 52, height: 26, borderRadius: 13, background: C.accent, position: 'relative', boxShadow: `0 0 18px ${C.accent}66`}}>
              <div style={{position: 'absolute', right: 3, top: 3, width: 20, height: 20, borderRadius: 10, background: '#fff'}} />
            </div>
          </div>
        </div>

        <div style={{flex: 1, background: '#12131C', padding: '30px 36px', display: 'flex', flexDirection: 'column'}}>
          <div style={{display: 'flex', alignItems: 'baseline', gap: 14}}>
            <span style={{fontFamily: FONT, fontSize: 28, fontWeight: 700, color: '#F4F6FC'}}>{title}</span>
            <span style={{fontFamily: MONO, fontSize: 14, color: '#59637A'}}>{page}</span>
          </div>
          <div style={{height: 22}} />
          {children}
        </div>
      </div>
    </WinFrame>
  );
};

export const Card: React.FC<{
  children: React.ReactNode;
  style?: React.CSSProperties;
}> = ({children, style}) => (
  <div
    style={{
      background: '#1E1E2E',
      border: '1px solid #2C3346',
      borderRadius: 14,
      padding: '20px 24px',
      ...style,
    }}
  >
    {children}
  </div>
);

export const Toggle: React.FC<{on: number; scale?: number}> = ({on, scale = 1}) => {
  const bg = interpolateColors(on, [0, 1], ['#3A4257', C.accent]);
  return (
    <div
      style={{
        width: 58 * scale,
        height: 30 * scale,
        borderRadius: 15 * scale,
        background: bg,
        position: 'relative',
        boxShadow: on > 0.5 ? `0 0 20px ${C.accent}55` : 'none',
        transform: `scale(${1})`,
        transformOrigin: 'center',
        flex: '0 0 auto',
      }}
    >
      <div
        style={{
          position: 'absolute',
          top: 4 * scale,
          left: 4 * scale + on * 28 * scale,
          width: 22 * scale,
          height: 22 * scale,
          borderRadius: 11 * scale,
          background: '#FFFFFF',
          boxShadow: '0 2px 6px rgba(0,0,0,0.35)',
        }}
      />
    </div>
  );
};

export const Row: React.FC<{
  title: string;
  desc?: string;
  right?: React.ReactNode;
  style?: React.CSSProperties;
}> = ({title, desc, right, style}) => (
  <div
    style={{
      display: 'flex',
      alignItems: 'center',
      justifyContent: 'space-between',
      gap: 20,
      padding: '13px 0',
      ...style,
    }}
  >
    <div>
      <div style={{fontFamily: FONT, fontSize: 18, color: '#E7ECF6'}}>{title}</div>
      {desc ? (
        <div style={{fontFamily: FONT, fontSize: 14, color: '#6F7A90', marginTop: 5}}>{desc}</div>
      ) : null}
    </div>
    {right}
  </div>
);

export const Segmented: React.FC<{
  items: string[];
  active: number;
  width?: number;
}> = ({items, active, width}) => (
  <div
    style={{
      display: 'inline-flex',
      padding: 4,
      background: '#161B28',
      border: '1px solid #2B3346',
      borderRadius: 12,
      gap: 4,
      width,
    }}
  >
    {items.map((item, i) => (
      <div
        key={item}
        style={{
          flex: 1,
          textAlign: 'center',
          padding: '9px 18px',
          borderRadius: 9,
          fontFamily: FONT,
          fontSize: 16,
          color: i === active ? '#081018' : '#8C96AC',
          background: i === active ? C.accent : 'transparent',
          fontWeight: i === active ? 700 : 400,
          boxShadow: i === active ? `0 0 24px ${C.accent}55` : 'none',
          transition: 'none',
        }}
      >
        {item}
      </div>
    ))}
  </div>
);
