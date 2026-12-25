# FlowWheel visual direction

## The idea

FlowWheel is a quiet reading tool, not a control panel. Its new look is warm paper with dark teal ink: the app icon is a **rolled sheet with flow strokes**, the settings use a calm paper-and-rail layout, and the on-screen anchor is an original **paper-wing sprite** (纸翼小精灵) that responds to the pointer.

The character is an original design. 《崩坏：星穹铁道》的流萤 is only a reference for the *kind* of charm we want: specific reactions to motion, readable intent, small timing details. No game artwork, character design, sound, code or extracted UI asset is used.

## Tokens

| Role | Light | Dark |
| --- | --- | --- |
| Ground | `#F6F4ED` | `#121C19` |
| Rail | `#E9EEE7` | `#192823` |
| Card | `#FFFEFA` | `#1B2B25` |
| Ink | `#152522` | `#F2F5EC` |
| Action teal | `#006B62` | `#77CEBC` |
| Ember / action | `#B84729` | `#DA6543` |

- The settings window and update dialog use the MIT-licensed WPF-UI `FluentWindow` and `TitleBar` for native Mica/rounded-window chrome and caption buttons. Their light/dark resources are synchronised by `ThemeManager` with the paper palette. See [BETTERGI-REFERENCE.md](BETTERGI-REFERENCE.md) and the repository `THIRD-PARTY-NOTICES.md`.
- Type: Bahnschrift for display, Microsoft YaHei UI for Chinese body text, Cascadia Mono for numeric readouts. They are installed Windows fonts, so the UI adds no font download.
- Settings cards use 6px corners and 1px outlines. Sidebar rows are 44px tall. Primary actions use a flat teal fill; the only warm accent marks a direction or an important action.
- The palette lives in `Themes/Light.xaml` and `Themes/Dark.xaml`; shared control templates live in `Themes/Generic.xaml`.

## Icon system

- **App/brand mark:** folded paper top, printed page, rolled foot and three short flow trails. It is own vector geometry built from the old artwork's "moving paper" idea, not a generated illustration. One source is exported at 16/32/48/64/128/256 px into `app.ico`; small sizes are inspected separately.
- **Overlay default:** paper disc with two darker mint paper wings, dark eyes with small highlights, warm blush, two direction marks. At rest it looks like a tiny paper moth resting on the page.
- **Custom image setting remains supported.** When a custom image is selected it replaces the default sprite without overlay layers; it is loaded once with `OnLoad`, frozen and its previous stream released, so moving/renaming the file no longer affects the active anchor.

## What moves, and why

| Moment | Action | Reason |
| --- | --- | --- |
| Rest | Slow ring breath, tiny wing flutter, a blink about every 3.6 seconds | Feels alive without pulsing or bouncing at every frame. |
| Pull outside deadzone | Guide layer leans toward the pointer (up to 14% of icon size), body tilts up to ±11° from horizontal pull, eyes look ahead by 5% × icon size | Makes the intended scroll direction apparent before speed builds. The left/right/up/down arrow marks illuminate by vector component; diagonals combine neighbouring marks. |
| Change direction | Current displayed position/scale/tilt/eye offset flows to the new target with a 130ms cubic ease-out | Pointer samples are 20 Hz; the transitions bridge them instead of snapping. `DirectionVector` normalizes the pull first so angle and offsets remain bounded. |
| Release with inertia | Short directional ripple and a 300ms closed-eye smile | Gives release a clear, warm punctuation without blocking the scroll. |
| Sleep / hide | Breaths, blink and rendering subscription stop; motion state resets before the next show | Idle work should not continue while hidden. |

`SystemParameters.ClientAreaAnimation == false` disables the decorative motion and applies target state directly. The overlay window remains click-through and `IsHitTestVisible=False`; the sprites are drawn in its existing composition surface and do not add a global hook or change the scroll engine's speed curve.

## Motion references (for learning, not copied code)

- [Motion — inertia generator](https://github.com/motiondivision/motion/blob/v15.0.3/packages/motion-dom/src/animation/generators/inertia.ts) and [drag release](https://github.com/motiondivision/motion/blob/v15.0.3/packages/motion-dom/src/gestures/drag/release.ts), MIT: separates velocity-driven inertia from release; useful when adding an overshoot-and-settle animation later. Our current release is a timed ease-out, not an inertial spring.
- [React Native Reanimated — spring configs](https://github.com/software-mansion/react-native-reanimated/blob/main/packages/react-native-reanimated/src/animation/spring/springConfigs.ts), MIT: stiffness/damping language and critical damping; useful if a future sprite uses springs. It is not WPF code.

## Previews

- [Live motion sample](previews/flowwheel-motion.gif) — 30 fps frames rendered from the product's WPF overlay window during a simulated pull → sweep → release → blink path. Input was scripted for the preview; it is not a recording of OS-level middle-button input or a CPU/GPU benchmark.
- [Direction sheet](previews/flowwheel-overlay-states.png) — stills of actual overlay output for rest, four cardinals, diagonal, release and blink.
- [Light settings](previews/settings-light.png), [dark settings](previews/settings-dark.png) — points that informed the layout review.
