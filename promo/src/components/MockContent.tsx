import React from 'react';
import {interpolateColors} from 'remotion';
import {C, FONT, MONO} from '../theme';

export const Article: React.FC<{scrollY: number; blur?: number}> = ({scrollY, blur = 0}) => {
  const paras = [
    '鼠标滚轮诞生于 1995 年。它让页面第一次动了起来，却几乎没有改变我们阅读的方式：一格，一格，再一格。',
    '一屏长文，往往要滚上几十次。手腕开始发酸，注意力被切成碎片，读到一半就忘了前面说过什么。',
    '问题不在内容太长，而在滚屏这件事本身太笨。它要求你反复做一个微小、机械、又必须精确的动作。',
    '我们习惯了这种笨拙，甚至以为这就是阅读的代价。但浏览器早就给出了另一种答案：按住，拖动，让惯性带着走。',
  ];
  const paras2 = [
    '把鼠标中键按下去，屏幕上会出现一个锚点。从这个点向外拖动，拖得越远，滚得越快——距离就是油门。',
    '这比滚轮自然得多。你的手不需要重复抬起、落下，只需要保持一个方向，速度就会持续累积。',
    '松开手的一瞬间，内容不会立刻停住。它带着速度继续滑行，慢慢减速，像在冰面上推了一只箱子。',
    '这种手感来自物理，而不是动画曲线。你能预判它停在哪里，也能在它滑行时轻轻补一下力。',
  ];
  const paras3 = [
    '再往下读，你会发现真正消耗注意力的，是窗口之间的来回切换。左边是文档，右边是代码，滚一个，另一个就错位。',
    '同步滚动解决的正是这件事：一个窗口动，另一个跟上。眼睛不需要重新寻找位置，思路也不会被打断。',
    '当工具开始隐形，阅读就回到了内容本身。这大概是一个滚屏工具能给出的最好体验。',
  ];

  return (
    <div style={{position: 'absolute', inset: 0, overflow: 'hidden', background: '#0E1118'}}>
      <div
        style={{
          position: 'absolute',
          top: 0,
          left: 0,
          right: 0,
          height: 90,
          background: 'linear-gradient(#0E1118, transparent)',
          zIndex: 2,
          pointerEvents: 'none',
        }}
      />
      <div
        style={{
          padding: '52px 78px 140px',
          transform: `translateY(${-scrollY}px)`,
          filter: blur > 0.05 ? `blur(${blur}px)` : undefined,
          willChange: 'transform',
        }}
      >
        <div style={{fontFamily: MONO, fontSize: 15, letterSpacing: 3, color: C.accent}}>
          FLOWWHEEL · READING NOTES
        </div>
        <div
          style={{
            fontFamily: FONT,
            fontSize: 52,
            fontWeight: 800,
            color: '#EFF3FB',
            lineHeight: 1.28,
            marginTop: 18,
          }}
        >
          滚屏，本应是一种直觉
        </div>
        <div
          style={{
            display: 'flex',
            alignItems: 'center',
            gap: 14,
            marginTop: 18,
            fontFamily: MONO,
            fontSize: 15,
            color: '#657089',
          }}
        >
          <span>2026 · 阅读笔记</span>
          <span style={{width: 32, height: 1, background: '#2A3346'}} />
          <span>12 MIN READ</span>
        </div>
        <div style={{height: 2, background: '#222B3D', margin: '38px 0 4px'}} />

        {paras.map((p, i) => (
          <div
            key={p}
            style={{
              fontFamily: FONT,
              fontSize: 19,
              lineHeight: 2.05,
              color: i === 0 ? '#C3CCDE' : '#9DA8BE',
              marginTop: 26,
              letterSpacing: 0.3,
            }}
          >
            {p}
          </div>
        ))}

        <div
          style={{
            margin: '46px 0',
            padding: '26px 30px',
            borderLeft: `3px solid ${C.accent}`,
            background: 'linear-gradient(90deg, rgba(77,166,255,0.10), transparent)',
            fontFamily: FONT,
            fontSize: 26,
            lineHeight: 1.7,
            color: '#DCE6F5',
            fontWeight: 600,
          }}
        >
          真正顺手的交互，应该让你忘记自己正在操作。
        </div>

        <div style={{fontFamily: FONT, fontSize: 32, fontWeight: 700, color: '#E7ECF7', marginTop: 8}}>
          把滚轮变成方向盘
        </div>
        {paras2.map((p) => (
          <div
            key={p}
            style={{
              fontFamily: FONT,
              fontSize: 19,
              lineHeight: 2.05,
              color: '#9DA8BE',
              marginTop: 24,
              letterSpacing: 0.3,
            }}
          >
            {p}
          </div>
        ))}

        <div
          style={{
            marginTop: 34,
            borderRadius: 12,
            border: '1px solid #263042',
            background: '#121722',
            padding: '20px 24px',
            fontFamily: MONO,
            fontSize: 16,
            lineHeight: 1.9,
            color: '#7FD1A2',
          }}
        >
          <span style={{color: '#5D6B84'}}>// 速度 = 曲线(距离) × 灵敏度</span>
          <br />
          velocity = curve.Evaluate(distance) * sensitivity;
        </div>

        <div style={{fontFamily: FONT, fontSize: 32, fontWeight: 700, color: '#E7ECF7', marginTop: 52}}>
          让窗口跟着注意力走
        </div>
        {paras3.map((p) => (
          <div
            key={p}
            style={{
              fontFamily: FONT,
              fontSize: 19,
              lineHeight: 2.05,
              color: '#9DA8BE',
              marginTop: 24,
              letterSpacing: 0.3,
            }}
          >
            {p}
          </div>
        ))}

        <div style={{fontFamily: FONT, fontSize: 32, fontWeight: 700, color: '#E7ECF7', marginTop: 52}}>
          同步，不只是对齐
        </div>
        {[
          '同一份内容，常常同时出现在两块屏幕上。左边是文档，右边是代码；左边是原文，右边是译文。滚一个，另一个不动，视线就得重新校准。',
          '同步滚动不要求窗口一样大，也不要求内容一样长。它只要求两个窗口共享同一个位移量，让眼睛始终落在同一行。',
        ].map((p) => (
          <div
            key={p}
            style={{
              fontFamily: FONT,
              fontSize: 19,
              lineHeight: 2.05,
              color: '#9DA8BE',
              marginTop: 24,
              letterSpacing: 0.3,
            }}
          >
            {p}
          </div>
        ))}

        <div style={{fontFamily: FONT, fontSize: 32, fontWeight: 700, color: '#E7ECF7', marginTop: 52}}>
          隐私，是设计的一部分
        </div>
        {[
          'FlowWheel 不向任何服务器发送数据。没有账号，没有遥测，也没有需要联网才能使用的功能。',
          '设置、曲线、过滤规则，全部保存在本机。关掉网络，它依然完整工作。',
        ].map((p) => (
          <div
            key={p}
            style={{
              fontFamily: FONT,
              fontSize: 19,
              lineHeight: 2.05,
              color: '#9DA8BE',
              marginTop: 24,
              letterSpacing: 0.3,
            }}
          >
            {p}
          </div>
        ))}

        <div style={{fontFamily: FONT, fontSize: 32, fontWeight: 700, color: '#E7ECF7', marginTop: 52}}>
          为什么不用平滑动画
        </div>
        {[
          '很多工具用缓动动画模拟滚动。看起来顺，但你无法预测它会在哪里停下，也无法在中途改变主意。',
          'FlowWheel 用速度、摩擦和距离计算位移。推得多用力，它就滑多远；想停，随时可以再按一下。',
        ].map((p) => (
          <div
            key={p}
            style={{
              fontFamily: FONT,
              fontSize: 19,
              lineHeight: 2.05,
              color: '#9DA8BE',
              marginTop: 24,
              letterSpacing: 0.3,
            }}
          >
            {p}
          </div>
        ))}

        <div style={{fontFamily: FONT, fontSize: 32, fontWeight: 700, color: '#E7ECF7', marginTop: 52}}>
          一个中键，三种姿势
        </div>
        {[
          '按住拖拽、松手抛掷、双击阅读。三个动作，覆盖了大多数滚动场景。',
          '不需要记住新的快捷键，也不需要改变已经形成的肌肉记忆。中键就在那里。',
        ].map((p) => (
          <div
            key={p}
            style={{
              fontFamily: FONT,
              fontSize: 19,
              lineHeight: 2.05,
              color: '#9DA8BE',
              marginTop: 24,
              letterSpacing: 0.3,
            }}
          >
            {p}
          </div>
        ))}

        <div
          style={{
            marginTop: 56,
            fontFamily: MONO,
            fontSize: 15,
            color: '#4E5A72',
            letterSpacing: 2,
          }}
        >
          — 完 —
        </div>
      </div>

      <div
        style={{
          position: 'absolute',
          right: 0,
          top: 0,
          bottom: 0,
          width: 10,
          background: '#0A0D14',
          borderLeft: '1px solid #1E2637',
        }}
      >
        <div
          style={{
            position: 'absolute',
            left: 2,
            width: 6,
            borderRadius: 3,
            background: '#3C4A66',
            top: `${Math.min(66, 4 + scrollY * 0.045)}%`,
            height: '28%',
          }}
        />
      </div>
    </div>
  );
};

const codeLines: Array<Array<[string, string]>> = [
  [['using', '#C792EA'], [' System.Windows.Interop;', '#D6DEEB']],
  [['using', '#C792EA'], [' FlowWheel.Core;', '#D6DEEB']],
  [['', '']],
  [['namespace', '#C792EA'], [' FlowWheel.Core', '#D6DEEB']],
  [['{', '#A6ACCD']],
  [['    public sealed class', '#C792EA'], [' AutoScrollManager', '#FFCB6B'], [' : IDisposable', '#A6ACCD']],
  [['    {', '#A6ACCD']],
  [['        private readonly', '#C792EA'], [' IInputHook _hook;', '#D6DEEB']],
  [['        private readonly', '#C792EA'], [' AccelerationCurve _curve;', '#D6DEEB']],
  [['        private Point _anchor;', '#D6DEEB']],
  [['        private double _velocity;', '#D6DEEB']],
  [['', '']],
  [['        public void', '#82AAFF'], [' BeginDrag', '#82AAFF'], ['(Point origin)', '#D6DEEB']],
  [['        {', '#A6ACCD']],
  [['            _anchor = origin;', '#D6DEEB']],
  [['            _velocity = 0;', '#D6DEEB']],
  [['            _hook.PointerMove += OnPointerMove;', '#D6DEEB']],
  [['        }', '#A6ACCD']],
  [['', '']],
  [['        private void', '#82AAFF'], [' OnPointerMove', '#82AAFF'], ['(Point p)', '#D6DEEB']],
  [['        {', '#A6ACCD']],
  [['            var', '#C792EA'], [' delta = p - _anchor;', '#D6DEEB']],
  [['            var', '#C792EA'], [' distance = delta.Length;', '#D6DEEB']],
  [['', '']],
  [['            if', '#C792EA'], [' (distance < DeadZone) ', '#D6DEEB'], ['return', '#C792EA'], [';', '#A6ACCD']],
  [['', '']],
  [['            _velocity = _curve.Evaluate(distance)', '#D6DEEB']],
  [['                * Settings.Sensitivity;', '#D6DEEB']],
  [['            _scroller.ScrollBy(_velocity);', '#D6DEEB']],
  [['        }', '#A6ACCD']],
  [['', '']],
  [['        public void', '#82AAFF'], [' EndDrag', '#82AAFF'], ['()', '#D6DEEB']],
  [['        {', '#A6ACCD']],
  [['            // 松手后交给惯性，自然减速', '#5C6773']],
  [['            _inertia.Throw(_velocity);', '#D6DEEB']],
  [['        }', '#A6ACCD']],
  [['    }', '#A6ACCD']],
  [['}', '#A6ACCD']],
  [['', '']],
  [['// 距离越远，速度越快；死区内不触发', '#5C6773']],
  [['// 5 种曲线 · 完全自定义 · 突破速度上限', '#5C6773']],
];

export const CodePane: React.FC<{scrollY: number; blur?: number}> = ({scrollY, blur = 0}) => (
  <div style={{position: 'absolute', inset: 0, overflow: 'hidden', background: '#0D1117'}}>
    <div
      style={{
        height: 40,
        display: 'flex',
        alignItems: 'center',
        gap: 10,
        padding: '0 18px',
        background: '#11161F',
        borderBottom: '1px solid #1D2532',
      }}
    >
      <div style={{width: 8, height: 8, borderRadius: 4, background: C.accent}} />
      <span style={{fontFamily: MONO, fontSize: 13, color: '#B7C3D9'}}>AutoScrollManager.cs</span>
      <span style={{fontFamily: MONO, fontSize: 13, color: '#4A566D', marginLeft: 6}}>FlowWheel.Core</span>
    </div>
    <div
      style={{
        padding: '22px 0 80px',
        transform: `translateY(${-scrollY}px)`,
        filter: blur > 0.05 ? `blur(${blur}px)` : undefined,
        willChange: 'transform',
      }}
    >
      {codeLines.map((line, i) => (
        <div
          key={i}
          style={{
            display: 'flex',
            alignItems: 'flex-start',
            fontFamily: MONO,
            fontSize: 17,
            lineHeight: 1.78,
            whiteSpace: 'pre',
          }}
        >
          <span
            style={{
              width: 58,
              flex: '0 0 58px',
              textAlign: 'right',
              paddingRight: 22,
              color: '#3B4559',
              fontSize: 14,
              lineHeight: 2.16,
              userSelect: 'none',
            }}
          >
            {i + 1}
          </span>
          <span>
            {line.map(([text, color], j) => (
              <span key={j} style={{color}}>
                {text}
              </span>
            ))}
          </span>
        </div>
      ))}
    </div>
  </div>
);

export type CurveKind = 'linear' | 'exponential' | 'logarithmic' | 's' | 'custom';

export const curveValue = (kind: CurveKind, t: number) => {
  const x = Math.max(0, Math.min(1, t));
  switch (kind) {
    case 'linear':
      return x;
    case 'exponential':
      return 1 - Math.pow(1 - x, 2.1);
    case 'logarithmic':
      return Math.pow(x, 2.1);
    case 's':
      return x * x * (3 - 2 * x);
    case 'custom': {
      const p1 = 0.18;
      const p2 = 0.72;
      const y1 = 0.86;
      const y2 = 0.16;
      const u = 1 - x;
      return (
        3 * u * u * x * y1 + 3 * u * x * x * y2 + x * x * x
      );
    }
    default:
      return x;
  }
};

const pathFor = (kind: CurveKind, w: number, h: number, pad: number) => {
  const pts = 72;
  let d = '';
  for (let i = 0; i <= pts; i++) {
    const t = i / pts;
    const x = pad + t * w;
    const y = pad + h - curveValue(kind, t) * h;
    d += `${i === 0 ? 'M' : 'L'}${x.toFixed(2)} ${y.toFixed(2)} `;
  }
  return d;
};

export const CurveChart: React.FC<{
  active: number;
  prev: number;
  morph: number;
  width: number;
  height: number;
  showControls?: number;
}> = ({active, prev, morph, width, height, showControls = 0}) => {
  const kinds: CurveKind[] = ['linear', 'exponential', 'logarithmic', 's', 'custom'];
  const pad = 46;
  const w = width - pad * 2;
  const h = height - pad * 2;
  const activeKind = kinds[active];
  const prevKind = kinds[prev];

  const point = (kind: CurveKind, t: number) => ({
    x: pad + t * w,
    y: pad + h - curveValue(kind, t) * h,
  });
  const dot = point(activeKind, 0.78);

  return (
    <div style={{position: 'relative', width, height}}>
      <svg width={width} height={height} style={{position: 'absolute', inset: 0}}>
        <defs>
          <linearGradient id="curveFill" x1="0" y1="0" x2="0" y2="1">
            <stop offset="0%" stopColor={C.accent} stopOpacity={0.28} />
            <stop offset="100%" stopColor={C.accent} stopOpacity={0.02} />
          </linearGradient>
          <filter id="curveGlow" x="-30%" y="-30%" width="160%" height="160%">
            <feGaussianBlur stdDeviation="7" result="b" />
            <feMerge>
              <feMergeNode in="b" />
              <feMergeNode in="SourceGraphic" />
            </feMerge>
          </filter>
        </defs>

        {[0, 1, 2, 3, 4].map((i) => (
          <g key={i}>
            <line
              x1={pad}
              x2={pad + w}
              y1={pad + (h / 4) * i}
              y2={pad + (h / 4) * i}
              stroke="#2A3345"
              strokeWidth={1}
              strokeDasharray="3 6"
            />
            <line
              x1={pad + (w / 4) * i}
              x2={pad + (w / 4) * i}
              y1={pad}
              y2={pad + h}
              stroke="#2A3345"
              strokeWidth={1}
              strokeDasharray="3 6"
            />
          </g>
        ))}

        <line x1={pad} x2={pad + w} y1={pad + h} y2={pad + h} stroke="#4B5872" strokeWidth={1.5} />
        <line x1={pad} x2={pad} y1={pad} y2={pad + h} stroke="#4B5872" strokeWidth={1.5} />

        <path
          d={`${pathFor(activeKind, w, h, pad)} L${pad + w} ${pad + h} L${pad} ${pad + h} Z`}
          fill="url(#curveFill)"
          opacity={morph}
        />
        <path d={pathFor(prevKind, w, h, pad)} fill="none" stroke={C.accentSoft} strokeWidth={2.5} opacity={1 - morph} />
        <path
          d={pathFor(activeKind, w, h, pad)}
          fill="none"
          stroke={C.accent}
          strokeWidth={4}
          strokeLinecap="round"
          filter="url(#curveGlow)"
          opacity={morph}
        />

        <circle cx={dot.x} cy={dot.y} r={8} fill={C.accent} stroke="#0C1018" strokeWidth={3} opacity={morph} />
        <circle cx={dot.x} cy={dot.y} r={18} fill="none" stroke={C.accent} strokeWidth={1.5} opacity={0.4 * morph} />
      </svg>

      <div
        style={{
          position: 'absolute',
          left: 8,
          bottom: pad - 10,
          fontFamily: FONT,
          fontSize: 13,
          color: '#6B7893',
          writingMode: 'vertical-rl',
          transform: 'rotate(180deg)',
        }}
      >
        速度
      </div>
      <div
        style={{
          position: 'absolute',
          right: pad,
          bottom: 8,
          fontFamily: FONT,
          fontSize: 13,
          color: '#6B7893',
        }}
      >
        拖拽距离
      </div>

      {showControls > 0 && activeKind === 'custom' ? (
        <>
          <div
            style={{
              position: 'absolute',
              left: pad + w * 0.18,
              top: pad + h - h * 0.86,
              width: 16,
              height: 16,
              marginLeft: -8,
              marginTop: -8,
              borderRadius: 8,
              background: '#0C1018',
              border: `2px solid ${C.amber}`,
              boxShadow: `0 0 14px ${C.amber}88`,
              opacity: showControls,
            }}
          />
          <div
            style={{
              position: 'absolute',
              left: pad + w * 0.72,
              top: pad + h - h * 0.16,
              width: 16,
              height: 16,
              marginLeft: -8,
              marginTop: -8,
              borderRadius: 8,
              background: '#0C1018',
              border: `2px solid ${C.amber}`,
              boxShadow: `0 0 14px ${C.amber}88`,
              opacity: showControls,
            }}
          />
        </>
      ) : null}
    </div>
  );
};

export const AppRow: React.FC<{
  name: string;
  dim: number;
  style?: React.CSSProperties;
}> = ({name, dim, style}) => (
  <div
    style={{
      display: 'flex',
      alignItems: 'center',
      gap: 12,
      padding: '10px 16px',
      borderBottom: '1px solid #262D3D',
      opacity: 1 - dim * 0.5,
      ...style,
    }}
  >
    <div style={{width: 26, height: 26, borderRadius: 6, background: '#2A3142', display: 'flex', alignItems: 'center', justifyContent: 'center'}}>
      <div style={{width: 10, height: 10, border: '2px solid #8C96AC', borderRadius: 2}} />
    </div>
    <span style={{fontFamily: FONT, fontSize: 17, color: '#DCE3F0', flex: 1}}>{name}</span>
    {dim > 0.55 ? (
      <span style={{fontFamily: FONT, fontSize: 12, color: C.red, border: `1px solid ${C.red}55`, background: `${C.red}18`, borderRadius: 5, padding: '2px 7px'}}>
        已屏蔽
      </span>
    ) : null}
    <span style={{fontFamily: FONT, fontSize: 18, color: '#7B849B'}}>×</span>
  </div>
);

export const HotkeyCard: React.FC<{
  press: [number, number, number];
  width?: number;
}> = ({press, width = 470}) => {
  const keys = ['Ctrl', 'Alt', 'S'];
  return (
    <div
      style={{
        width,
        borderRadius: 18,
        border: '1px solid #2C3548',
        background: 'linear-gradient(160deg, #141B28, #0D1119)',
        boxShadow: '0 30px 90px rgba(0,0,0,0.55), 0 0 60px rgba(77,166,255,0.08)',
        padding: '26px 28px',
      }}
    >
      <div style={{display: 'flex', alignItems: 'center', gap: 10}}>
        <div style={{width: 8, height: 8, borderRadius: 4, background: C.accent, boxShadow: `0 0 12px ${C.accent}`}} />
        <span style={{fontFamily: MONO, fontSize: 15, letterSpacing: 3, color: '#8C99B3'}}>GLOBAL HOTKEY</span>
      </div>
      <div style={{display: 'flex', gap: 12, marginTop: 26}}>
        {keys.map((k, i) => {
          const p = press[i];
          return (
            <div
              key={k}
              style={{
                flex: k === 'S' ? 0.7 : 1,
                height: 84,
                borderRadius: 12,
                background: p > 0.4 ? `linear-gradient(180deg, #2D4B6E, #1B2E45)` : 'linear-gradient(180deg, #232B3A, #161C28)',
                border: `1px solid ${p > 0.4 ? C.accent : '#343E52'}`,
                boxShadow: p > 0.4 ? `0 0 34px ${C.accent}66, inset 0 1px 0 #ffffff22` : 'inset 0 1px 0 #ffffff14, 0 6px 0 #0A0D13',
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
                fontFamily: MONO,
                fontSize: 24,
                color: p > 0.4 ? '#EAF6FF' : '#AEB9CE',
                transform: `translateY(${p * 6}px)`,
                borderBottomWidth: p > 0.4 ? 3 : 6,
              }}
            >
              {k}
            </div>
          );
        })}
      </div>
      <div
        style={{
          marginTop: 22,
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
          fontFamily: FONT,
          fontSize: 15,
          color: '#7E8AA3',
        }}
      >
        <span>随时暂停 / 恢复滚动</span>
        <span style={{color: C.accent, opacity: Math.max(...press)}}>已触发</span>
      </div>
    </div>
  );
};

export const TechCard: React.FC<{
  value: string;
  label: string;
  desc: string;
  accent?: string;
  width?: number;
  style?: React.CSSProperties;
}> = ({value, label, desc, accent = C.accent, width = 396, style}) => (
  <div
    style={{
      width,
      height: 232,
      borderRadius: 18,
      border: '1px solid #2A3345',
      background: 'linear-gradient(160deg, #121926, #0B0F16)',
      padding: '30px 32px',
      display: 'flex',
      flexDirection: 'column',
      justifyContent: 'space-between',
      boxShadow: '0 26px 70px rgba(0,0,0,0.45)',
      ...style,
    }}
  >
    <div
      style={{
        fontFamily: FONT,
        fontSize: 64,
        fontWeight: 800,
        color: accent,
        letterSpacing: -1,
        lineHeight: 1,
        textShadow: `0 0 40px ${accent}44`,
      }}
    >
      {value}
    </div>
    <div>
      <div style={{fontFamily: FONT, fontSize: 24, fontWeight: 700, color: '#EDF2FB'}}>{label}</div>
      <div style={{fontFamily: FONT, fontSize: 15, color: '#7C879E', marginTop: 8, lineHeight: 1.5}}>{desc}</div>
    </div>
  </div>
);

export const Chip: React.FC<{
  children: React.ReactNode;
  color?: string;
  style?: React.CSSProperties;
}> = ({children, color = C.accent, style}) => (
  <div
    style={{
      display: 'inline-flex',
      alignItems: 'center',
      gap: 8,
      padding: '8px 14px',
      borderRadius: 8,
      border: `1px solid ${color}44`,
      background: `${color}14`,
      color,
      fontFamily: MONO,
      fontSize: 15,
      letterSpacing: 1,
      ...style,
    }}
  >
    {children}
  </div>
);

export const StatusPill: React.FC<{text: string; color?: string; glow?: number}> = ({
  text,
  color = C.lime,
  glow = 1,
}) => (
  <div
    style={{
      display: 'inline-flex',
      alignItems: 'center',
      gap: 8,
      padding: '5px 12px',
      borderRadius: 999,
      border: `1px solid ${color}55`,
      background: `${color}14`,
      color,
      fontFamily: FONT,
      fontSize: 13,
      boxShadow: `0 0 ${18 * glow}px ${color}44`,
    }}
  >
    <span style={{width: 6, height: 6, borderRadius: 3, background: color, boxShadow: `0 0 8px ${color}`}} />
    {text}
  </div>
);

export const accentMix = (p: number, a = C.accent, b = C.accentSoft) =>
  interpolateColors(p, [0, 1], [a, b]);
