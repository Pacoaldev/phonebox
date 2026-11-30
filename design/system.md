# PhoneBox design system

Captured from the project's own sources. Values are exact quotations; nothing here is invented.

Sources read:

- `agent/PhoneBox.Agent/settings.html` — inline `:root`, `@media (prefers-color-scheme: dark)`, and component CSS of the settings panel.
- `android/app/src/main/assets/www/style.css` — the on-phone app theme tokens.

The settings panel is light by default and follows the OS dark preference. The phone app is always dark.

## Surfaces and text — settings panel, light

| Token | Value | Usage |
| --- | --- | --- |
| `--bg` | `#f4f5f7` | page background |
| `--panel` | `#ffffff` | cards, nav active, buttons |
| `--panel-2` | `#f8f9fb` | inputs, pills, hover |
| `--line` | `#e3e6eb` | borders and separators |
| `--text` | `#14171c` | body text |
| `--muted` | `#6b7280` | leads, hints, labels |

## Surfaces and text — settings panel, dark (`prefers-color-scheme: dark`)

| Token | Value | Usage |
| --- | --- | --- |
| `--bg` | `#0c0e12` | page background |
| `--panel` | `#14171d` | cards |
| `--panel-2` | `#1a1e25` | inputs, pills |
| `--line` | `#262b34` | borders |
| `--text` | `#e8ecf1` | body text |
| `--muted` | `#8a94a3` | leads, hints, labels |

## Accent and status

| Token | Value | Usage |
| --- | --- | --- |
| `--accent` | `#0f9d8a` light / `#2dd4bf` dark | primary action, focus border, switch on |
| `--accent-ink` | `#ffffff` light / `#062b26` dark | text on accent |
| `--danger` | `#dc2626` | destructive action |
| `--ok` | `#16a34a` | connected / healthy |
| `--warn` | `#d97706` | needs attention |

## Elevation

| Token | Value | Usage |
| --- | --- | --- |
| `--shadow` | `0 1px 2px rgba(0,0,0,.05), 0 4px 16px rgba(0,0,0,.04)` | cards and the active nav item; `none` in dark mode |

## Phone app (always dark)

| Token | Value | Usage |
| --- | --- | --- |
| `--bg` | `#06080b` | phone canvas background |
| `--card` | `rgba(255, 255, 255, 0.045)` | widget surface |
| `--card-hi` | `rgba(255, 255, 255, 0.075)` | raised widget surface |
| `--line` | `rgba(255, 255, 255, 0.08)` | widget border |
| `--text` | `#eef2f6` | widget text |
| `--muted` | `#8a94a3` | widget secondary text |
| `--dim` | `#5b6472` | widget tertiary text |
| `--cpu` | `#2dd4bf` | CPU metric |
| `--gpu` | `#84cc16` | GPU metric |
| `--ram` | `#a78bfa` | RAM metric |
| `--net` | `#f59e0b` | network metric |
| `--up` | `#60a5fa` | upload metric |
| `--ok` | `#22c55e` | healthy |
| `--err` | `#ef4444` | error |

## Typography

| Role | Value | Source |
| --- | --- | --- |
| `body` | `14px/1.45 "Segoe UI", system-ui, sans-serif` | settings panel |
| `phone-body` | `Roboto, "Segoe UI", system-ui, sans-serif` with `tabular-nums` | phone app |
| `h1` | `17px`, weight `650` | settings header |
| `h2` | `20px`, margin `0 0 4px` | section title |
| `h3` | `15px`, margin `0 0 12px` | card title |
| `lead` | `--muted`, margin `0 0 18px`, clamped to 2 lines | section intro |
| `label` | `12.5px`, weight `600`, `--muted` | field label |
| `hint` | `12px`, `--muted` | field hint below the control |
| `caps` | `11px`, weight `700`, `letter-spacing: .06em`, uppercase | `.opt-section`, `.pal-cat` |
| `btn-sm` | `12.5px` | small button |

## Space, radius, size

| Property | Value | Source |
| --- | --- | --- |
| layout gap | `24px` | `.layout` grid |
| layout max width | `1400px` | `.layout` |
| layout padding | `24px` | `.layout` |
| nav column width | `170px` | `.layout` grid |
| card padding | `18px 20px` (`.card` base `16px 18px` in the section rule) | `.card` |
| card gap | `margin-bottom: 14px` | `.card` |
| card radius | `16px` | `.card` |
| button radius | `9px`, small `7px` | `.btn`, `.btn.sm` |
| input radius | `8px` | `input`, `select`, `textarea` |
| nav item radius | `8px` | `nav a` |
| seg radius | `9px` | `.seg` |
| pill radius | `99px` | `.pill`, `.switch span` |
| switch | `40px × 22px`, knob `16px` | `.switch` |
| header height context | nav sticky offset `76px` | `nav` |
| touch target, coarse pointer | buttons `min-height: 44px`, small `40px`, icon buttons `44px` | `@media (pointer: coarse)` |

## Component rules

| Component | Rule | Source |
| --- | --- | --- |
| `header` | sticky, `backdrop-filter: blur(8px)`, bottom border, holds version, phone pill, language, dirty state, Revert, Save | `header` |
| `nav a` | vertical list, `.on` gets panel background, border, weight `600` | `nav a`, `nav a.on` |
| `nav a.on` | accent tint mixed into the panel at `13%`, accent border at `38%` | `nav a.on` |
| `section` | hidden unless `.on`; one section visible at a time | `section`, `section.on` |
| `.card` | panel surface, 1px line border, `--shadow`, `16px` radius | `.card` |
| `.btn.primary` | accent background, `--accent-ink` text, weight `600`; `disabled` at `opacity: .45` | `.btn.primary` |
| `.btn.danger` | danger text only, tinted background on hover | `.btn.danger` |
| `input`, `select`, `textarea` | `--panel-2` background, 1px line border, accent border on `:focus` | `input…`, `*:focus` |
| `.switch` | pill track in `--line`, accent track when checked, white `16px` knob | `.switch` |
| `.seg` | segmented control, active segment in accent | `.seg` |
| `.field` | column with `5px` gap, `12px` bottom margin | `.field` |
| `.grid2` | two equal columns, `0 16px` gap, collapses to one column at `max-width: 800px` | `.grid2` |
| `.dirty` | the Save affordance pulses once when there are unsaved changes (`pb-ring`, `0.9s`, `1` iteration) | `.is-dirty #save::before` |
| focus | `border-color: var(--accent)` on focus for inputs; `prefers-reduced-motion` reduces all animation to `.001ms` | `*:focus`, `@media (prefers-reduced-motion: reduce)` |

## Notes

`design/system.html` renders these tokens as the first board of every design. The trace-viewer CSS under `ui-test-report/trace/` is generated test output, not a design source, and was deliberately excluded.
