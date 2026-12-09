# CodeAnastasya Minimal — Design System & UI Specification for StudioBench

> **Product:** StudioBench (Offline Freelancer & Creative Studio Workspace)  
> **Runtime:** .NET 8 (`net8.0-windows`) Windows Forms (C# 12) + Embedded SQLite + QuestPDF  
> **Team:** Reenznly (`@rnznly` — Project Lead, Frontend & Backend) · Sam Hambunan (`@SamHambunan` — Backend) · Efren Pongase (`@tuboa2` — Backend, QA & Documentation)  
> **Upstream Inspiration & Attribution:** Faithfully adapted from [`bryllim/bryl-minimal-design`](https://github.com/bryllim/bryl-minimal-design) (`main` branch, `SKILL.md` & `README.md`) by **Bryl Lim** ([bryllim.com](https://bryllim.com)), licensed under the **MIT License** (Copyright © 2026 Bryl Lim).

---

## 1. Branding & Design Philosophy

**CodeAnastasya Minimal** is StudioBench's official visual identity and interface specification. It translates the monochrome, typography-driven aesthetic of `bryl-minimal-design`—described by its author as *"a well-set technical zine — quiet, precise, slightly playful"*—into an accessible, offline-first Windows desktop workspace and print-ready A4 PDF invoicing engine.

Three non-negotiable decisions from `bryllim/bryl-minimal-design` govern every screen, dialog, table, and exported invoice:

1. **No Accent Color.** Emphasis never comes from arbitrary blues, greens, or decorative brand hues. Emphasis comes strictly from **inversion** (reserved for the single primary CTA button per view), **high-contrast `2px` `Ink` framing** (for inline and multi-row critical alerts), **typography** (switching to the pixel display or uppercase mono register), and **texture** (restrained monochrome halftone dots). *Rule of thumb: whenever you feel the urge to reach for blue or green, use contrast, weight, or framing instead.*
2. **Type Does the Talking.** Four openly licensed font families with distinct personalities carry the entire visual hierarchy. Type sizes stay compact and disciplined; contrast is created through **font role, casing, and tracking** rather than extreme size jumps.
3. **Whitespace Is Structure.** Content breathes inside restrained measures with generous vertical rhythm. Sections are separated by `1px` hairline rules and numbered em-dashed labels (`01 — overview`) instead of heavy nested boxes or tinted panels.

### Monochrome Discipline vs. Critical Desktop Alerts (StudioBench Adaptation)
Because StudioBench is an operational business application (`ErrorProvider` form validation, `Overdue` invoices, and `RevisionsUsed > MaxRevisions` warnings), critical alerts must be unmistakable without violating zero-accent or single-focal-emphasis discipline:

- **Single Primary CTA vs. High-Contrast Alert Framing:** Reserve the **solid inverted `Ink` surface** (`Ink` background fill, `Background`-colored text) strictly for the **single primary CTA button per view** (`new client`, `new project`, `new invoice`, `save settings`). Render all table-row and inline critical alert badges (`! OVERDUE`, `! LIMIT EXCEEDED`) using a **`Background` surface + `2px` solid `Ink` border + bold `Ink` uppercase `Geist Mono` text + pulsing `1.8s` `Ink` dot**. This keeps multiple overdue rows or revision alerts unmistakably urgent without competing solid black blocks.
- **Validation Feedback:** Pair inline `Geist Mono` micro-error captions and `1px` `Ink`-colored input borders with a custom monochrome `ErrorProvider` glyph icon so validation never injects jarring default Windows chrome or color noise.
- **Zero Arbitrary Hues:** Never introduce pastel status pills (yellow/green/blue/purple) in `ClientsView`, `ProjectsView`, `InvoicesView`, or QuestPDF exports.

---

## 2. Color Palette & Dual-Theme Token Architecture

The palette is strictly monochrome: a **Background**, an **Ink** foreground, and a nine-step **Gray Ramp** (`Gray 50` through `Gray 950`), augmented with **WCAG 2.1 AA / SC 1.4.11 accessible desktop tokens** so every readable label and interactive control passes contrast requirements in both Light and Dark themes. Both themes share identical semantic token roles—**dark mode is a wholesale token re-mapping, not a separate layout redesign**.

### 2.1 Upstream Base Ramp & StudioBench Accessible Semantic Tokens

| Semantic Token | Light Theme (Hex) | Light RGB | Dark Theme (Hex) | Dark RGB | WCAG Contrast & Role |
| :--- | :---: | :---: | :---: | :---: | :--- |
| `Background` | `#ffffff` | `255, 255, 255` | `#0c0c0f` | `12, 12, 15` | Pure white canvas / near-black with subtle blue cast |
| `Ink` | `#0a0a0a` | `10, 10, 10` | `#f4f4f5` | `244, 244, 245` | `19.80:1` Light · `17.77:1` Dark — Primary foreground, body text, active nav, single primary CTA fill, `2px` alert frames |
| `Gray 50` | `#fafafa` | `250, 250, 250` | `#18181b` | `24, 24, 27` | Faintest surface fill (cards, minimal inputs, subtle hover) |
| `Gray 100` | `#f5f5f5` | `245, 245, 245` | `#1e1e22` | `30, 30, 34` | Subtle fill (secondary surfaces, hovered/selected table rows) |
| `Gray 200` | `#e9e9e9` | `233, 233, 233` | `#2a2a30` | `42, 42, 48` | Non-interactive `1px` structural hairlines, section & grid dividers |
| `Gray 300` | `#d4d4d4` | `212, 212, 212` | `#3a3a42` | `58, 58, 66` | Decorative card outlines, slim scrollbar thumbs |
| `Gray 400` *(Decorative Only in Light)* | `#a3a3a3` | `163, 163, 163` | `#8a8a92` | `138, 138, 146` | Light `#a3a3a3` (`2.52:1` on `#ffffff`) is **decorative only** (rules & non-text dots `>= 3px` or paired with readable text). Dark `#8a8a92` (`5.70:1` on `#0c0c0f`, `5.17:1` on `#18181b`, `4.85:1` on `#1e1e22`) passes AA. |
| `TextMuted` *(AA Readable Floor)* | **`#6e6e6e`** | `110, 110, 110` | **`#8a8a92`** | `138, 138, 146` | **Light:** `5.10:1` on `#ffffff`, `4.89:1` on `#fafafa`, `4.68:1` on `#f5f5f5`. **Dark:** `5.70:1` / `5.17:1` / `4.85:1`. Required for ALL `DataGridView` headers, `01 —` section markers, placeholders, micro-labels, muted status pills, and QuestPDF labels/footer. |
| `Gray 500` *(Secondary Text)* | `#737373` *(use `#666666` on `Gray 100`)* | `115, 115, 115` | `#a0a0a8` | `160, 160, 168` | **Light:** `4.74:1` on `#ffffff`, `4.54:1` on `#fafafa` (`#666666` = `5.27:1` on `#f5f5f5`). **Dark:** `7.52:1` / `6.82:1` / `6.40:1`. Secondary body text, inactive nav items. |
| `ControlBorder` *(SC 1.4.11 Interactive)* | **`#8c8c8c`** | `140, 140, 140` | **`#64646e`** | `100, 100, 110` | **Light:** `3.36:1` on `#ffffff`, `3.22:1` on `#fafafa`. **Dark:** `3.34:1` on `#0c0c0f`, `3.03:1` on `#18181b`. Resting `1px` border on interactive inputs, checkboxes, buttons, toggles, and focusable pills (`>= 3.0:1` WCAG SC 1.4.11). |
| `Gray 600–950` | Progressive step toward `#0a0a0a` | — | Progressive step toward `#f4f4f5` | — | Deeper/stronger contrast steps toward `Ink` *(upstream qualitative progression; prefer explicit semantic tokens above in WinForms)* |

### 2.2 Color Usage & Accessibility Rules
- **WCAG 2.1 AA Readability Floor (`>= 4.5:1`):** Primary body text uses `Ink`; secondary copy uses `Gray 500` (on `Background`/`Gray 50`) or `#666666` (on `Gray 100`); tertiary/metadata/micro-labels/table headers/placeholders use **`TextMuted` (`#6e6e6e` Light / `#8a8a92` Dark)**. **Never use Light `Gray 400` (`#a3a3a3`) for any readable text, header, placeholder, pill, or QuestPDF label.** Restrict `#a3a3a3` strictly to decorative horizontal rules and non-text dots (`>= 3px` or accompanied by readable text).
- **Non-Text Contrast (`>= 3.0:1`, WCAG SC 1.4.11):** Structural dividers remain `1px Gray 200`, whereas resting borders on interactive controls (inputs, checkboxes, secondary buttons, toggles) use **`ControlBorder` (`#8c8c8c` Light / `#64646e` Dark)** and strengthen to `1px Ink` on focus or validation error.
- **Rare Filled Surfaces:** Default surfaces stay `Background`. When a card or input requires gentle separation, use `Gray 50` or a barely-there vertical gradient from `Gray 50` down to `Background`.
- **Single Inverted Focal Point:** Allow **at most one** solid inverted element per view (`Ink` fill, `Background`-colored text) — strictly reserved for the single primary CTA button (`new client`, `new project`, `new invoice`, `save settings`). Never place solid inverted fills on repeated table rows or secondary badges.
- **Text Selection:** Inverts cleanly (`Ink` background with `Background`-colored text).

### 2.3 WinForms Dual-Theme & High Contrast Mechanics (`System`, `Light`, `Dark`, `HighContrast`)
- **Supported Modes:** `System` (default, following Windows `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme`), `Light`, and `Dark`.
- **Windows High Contrast Override (Mandatory):** Whenever `SystemInformation.HighContrast == true`, `ThemeManager` **automatically overrides** `CodeAnastasyaPalette` with OS `SystemColors` (`Background = SystemColors.Window`, `Ink = SystemColors.WindowText`, `Gray50/100 = SystemColors.Window`, `Gray200/ControlBorder = SystemColors.WindowText`, `TextMuted/Gray500 = SystemColors.GrayText`, primary CTA / selection = `SystemColors.Highlight` + `SystemColors.HighlightText`). Subscribe to `Microsoft.Win32.SystemEvents.UserPreferenceChanged` (and unsubscribe on `Dispose`) so High Contrast or OS theme switches apply live without restarting StudioBench.
- **Persistence:** Persist the user's selected `ThemeMode` in `%LocalAppData%\StudioBench\ui-prefs.json` (kept separate from `.db`-only backups).
- **C# Token Architecture:** Store tokens in a centralized `CodeAnastasyaPalette` record/class exposing raw `(R, G, B)` tuples and helper methods like `WithAlpha(Color baseColor, float alpha)` so overlay backdrops (`Ink` at `30%` alpha), link underlines (`25%` alpha), and halftone dots (`90%` light / `42%` dark) derive cleanly from the active theme.
- **Wholesale Swap:** Changing theme swaps the active `CodeAnastasyaPalette` instance and invokes `IThemeableView.ApplyTheme(CodeAnastasyaPalette palette)` across `MainShellForm` and active child views (with optional `500ms` interpolated fade when `SystemInformation.UIEffectsEnabled` is true).

---

## 3. Typography System & Offline Font Bundling

Four openly licensed fonts fulfill four strictly separated roles.

### 3.1 Four Font Roles (Verbatim from `bryllim/bryl-minimal-design`)

| Role | Font Family | Web / Upstream Fallbacks | StudioBench WinForms Offline Fallbacks | Assigned UI & PDF Jobs |
| :--- | :--- | :--- | :--- | :--- |
| **Body / UI** | **Geist** | `system-ui, sans-serif` | `Segoe UI` | Body copy, navigation labels, card titles, primary buttons, table text |
| **Technical** | **Geist Mono** | `ui-monospace, monospace` | `Cascadia Mono`, `Consolas` | Micro-labels, timestamps, tags/pills, invoice numbers, monetary figures, inputs, nav metadata |
| **Display** | **Geist Pixel** (Square) | `Geist Mono, monospace` | `Geist Mono` *(UPPERCASE — never a decorative font)* | View titles (`dashboard`, `clients`), numbered section markers (`01 — overview`), KPI hero numbers |
| **Long-form** | **Source Serif 4** | `Georgia, serif` | `Georgia` | Long-form prose only (optional for extended studio terms/notes in PDF or help docs; avoid in general UI controls) |

### 3.2 Compact Type Scale & Conventions
The base UI scale is intentionally compact—**`15px` (`11.25pt` at 96 DPI)**, not `16px`:

| Style Token | Font Role | Size (`rem` / `px` / `pt@96dpi`) | Weight & Tracking | Line Height | Casing & Color |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `PageTitle` | Geist Pixel (Square) | `~3rem` / `48px` / `36pt` *(desktop views may step to `32–40px` where vertical space is tight on compact logical heights)* | Regular | `1.0` | **lowercase**, single word (`dashboard`, `clients`, `projects`, `invoices`, `settings`), `Ink` |
| `SectionHeader` | Geist Pixel (Square) | `12–13px` / `9–9.75pt` | Regular | `1.2` | **lowercase**, numbered em-dash format (`01 — overview`, `02 — deadlines`), **`TextMuted` (`#6e6e6e` Light / `#8a8a92` Dark)** |
| `Heading1` | Geist (or Source Serif 4) | `~1.6rem` / `25.6px` / `19.2pt` | `600` (SemiBold), `-0.02em` | `1.25` | Sentence/lowercase, `Ink` |
| `Heading2` | Geist (or Source Serif 4) | `~1.3rem` / `20.8px` / `15.6pt` | `600` (SemiBold), `-0.02em` | `1.3` | Sentence/lowercase, `Ink` |
| `Heading3` | Geist (or Source Serif 4) | `~1.1rem` / `17.6px` / `13.2pt` | `600` (SemiBold), `-0.02em` | `1.35` | Sentence/lowercase, `Ink` |
| `BodyUI` | Geist | `15px` / `11.25pt` | `400` (Regular) | `1.5` | Normal sentence case, `Ink` (secondary `Gray 500`) |
| `BodyLongForm` | Source Serif 4 | `1.0625rem` / `17px` / `12.75pt` | `400` (Regular) | `1.75` | Normal prose, `Ink` |
| `SmallUI` | Geist | `13px` / `9.75pt` | `400` (Regular) | `1.4` | Normal case, `Gray 500` |
| `InputMono` | Geist Mono | `13px` / `9.75pt` | `400` (Regular) | `1.4` | Normal case, `Ink` (placeholder **`TextMuted`**) |
| `ButtonText` | Geist / Geist Mono | `12px` / `9pt` | `500` (Medium) | `1.2` | Lowercase or sentence case for primary buttons; mono + arrow for inline actions |
| `MicroLabel` | Geist Mono | `9–11px` / `6.75–8.25pt` | `400–500`, **`+1px` tracking** | `1.2` | **UPPERCASE**, **`TextMuted` (`#6e6e6e` Light / `#8a8a92` Dark)** or `Gray 500` (signature register for timestamps, column headers, tags, KPI captions) |

### 3.3 Casing, Numbered Headers & Link Rules
- **Casing Discipline:** Page titles and most standalone labels are **lowercase** (`dashboard`, `new client`, `01 — active projects`). **Only** `Geist Mono` micro-labels and pills are **UPPERCASE** (`ACTIVE PROJECTS`, `UNPAID`, `INV-2026-001`).
- **Numbered Section Headers:** Every primary view organizes its vertical sections with `01 — ...`, `02 — ...`, `03 — ...` set in `Geist Pixel` at small size in **`TextMuted` (`#6e6e6e` Light / `#8a8a92` Dark)**, paired with a `1px` `Gray 200` hairline rule.
- **Links & Inline Actions:** Underlined at `25%` opacity of the text color, offset `~2px` below baseline, rising to `100%` opacity on hover. External links or export actions append a trailing `↗` glyph (e.g., `export pdf ↗`, `open folder ↗`).

### 3.4 Offline Font Bundling (WinForms & QuestPDF)
Because StudioBench runs 100% offline with zero network font requests:
1. Bundle the open-licensed `.ttf` font files (`Geist-Regular.ttf`, `Geist-Medium.ttf`, `Geist-SemiBold.ttf`, `GeistMono-Regular.ttf`, `GeistMono-Medium.ttf`, `GeistPixel-Square.ttf`, `SourceSerif4-Regular.ttf`) under `Assets/Fonts/` (alongside `Assets/Fonts/.gitkeep`) with `CopyToOutputDirectory = PreserveNewest` in `StudioBench.csproj`.
2. **WinForms Loading:** Load bundled `.ttf` files once at startup in a singleton `TypographyRegistry` backed by `System.Drawing.Text.PrivateFontCollection` (kept alive for the app lifetime). If `Geist Pixel` fails to load on any machine, strictly fall back to `Geist Mono` in uppercase—never substitute a decorative font.
3. **QuestPDF Loading:** Register the identical `.ttf` streams via `QuestPDF.Drawing.FontManager.RegisterFont(File.OpenRead(...))` during `Program.cs` initialization so exported A4 PDFs render identically on every Windows PC without requiring system font installation.
4. **High-DPI Awareness:** Preserve `ApplicationHighDpiMode.SystemAware` (per [[Docs/trd|trd.md]]) and instantiate WinForms `Font` objects in points (`GraphicsUnit.Point`) so text scales cleanly at `100%`, `125%`, and `150%` Windows scaling.

---

## 4. Layout, Grid, High-DPI & Spacing Scale

### 4.1 Logical vs. Physical High-DPI Viewport Rules (`SystemAware`)
Under `ApplicationHighDpiMode.SystemAware`, WinForms coordinates are specified in **96-DPI logical pixels** and scaled by the OS DPI factor (`1.0×` at `100%`, `1.25×` at `125%`, `1.5×` at `150%`):
- A physical `1280 × 720` screen provides `1280 × 720` logical px at `100%` (`~1280 × 672` minus taskbar), `1024 × 576` logical px at `125%`, and **`853 × 480` logical px at `150%`** (`~853 × 448` minus taskbar).
- **Mandatory Startup & Minimum Sizing:**
  - Never hardcode an unclamped `1280 × 720` `MinimumSize` or startup `ClientSize`.
  - Set `MainShellForm.MinimumSize = new Size(800, 440)` (96-DPI logical units) and clamp initial startup `Size` to `Screen.FromControl(this).WorkingArea` (targeting `Math.Min(1280, workingArea.Width)` × `Math.Min(720, workingArea.Height)` centered inside `WorkingArea`).
  - Enable `AutoScroll = true` on `MainShellForm`'s content host, scrollable views (`DashboardView`, `SettingsView`), and modal bodies so controls never clip at `150%` DPI.
  - **Responsive Sidebar Breakpoint (`< 1024px` logical width):** At `>= 1024px` logical width, render the full `224px` (`14rem`) left sidebar; below `1024px` logical width (e.g., `1280 × 720` at `150%` DPI), automatically collapse the sidebar into a **`56–64px` icon rail with accessible tooltips** (plus an expand/collapse toggle) so primary content retains `>= 740px` logical width.
  - **Dynamic Modal Width Clamping:** Clamp every modal dialog width to `Math.Min(targetWidth, Screen.FromControl(owner).WorkingArea.Width - 64)` (with max `680px` for multi-line-item Invoice Builder) and height to `WorkingArea.Height - 64` with `AutoScroll = true`.

### 4.2 Core Spatial Tokens (Verbatim from `bryllim/bryl-minimal-design`)

| Token | Upstream Value | Desktop Logical Equivalent | StudioBench Application |
| :--- | :--- | :---: | :--- |
| `SidebarWidthExpanded` | `14rem` | `224px` | Fixed left navigation sidebar at `>= 1024px` logical width |
| `SidebarWidthCompact` | — | `56–64px` | Auto-collapsed icon rail with tooltips when logical width `< 1024px` |
| `MeasureReading` | `42rem` | `672px` | Max content width for narrow editorial screens (`SettingsView`, single-column forms) |
| `MeasureWide` | `56rem` | `896px` | Max content width for multi-column dashboard/card grids (tabular `DataGridView` views expand smoothly up to container width minus desktop padding) |
| `PagePaddingDesktop` | `1.5rem` | `24px` | Horizontal outer content padding inside views (`1rem` / `16px` on compact viewports `< 1024px`) |
| `CardPadding` | `1.25rem` | `20px` | Internal padding inside KPI cards, detail cards, and grouped panels |
| `ModalPadding` | `1.75rem` | `28px` | Internal padding inside modal dialog panels |
| `SectionRhythm` | `3.5rem` | `56px` | Generous vertical gap between numbered sections (`01 — ...`, `02 — ...`) *(compacts to `28–36px` on `< 600px` logical heights)* |
| `InnerGap` | `0.75rem` | `12px` | Small spacing between controls inside a component or form field stack |
| `GridGap` | `0.75rem–1.5rem` | `12px–24px` | Spacing between discrete grid cards |

### 4.3 Grid & Hairline Stat Row Rules
- **Modest Grids:** Favor 2-column layouts on narrow panels (`< 1024px` logical) and 3–4 column layouts at `>= 1024px` logical.
- **Hairline-Divided Stat Rows:** Stat/KPI strips divide adjacent cells using **`1px` `Gray 200` hairline rules on both horizontal and vertical axes** instead of card gaps—*the dividers themselves are the design*. (On `< 960px` logical width, wrap the 4-cell KPI row into a `2 × 2` hairline-divided matrix.)
- **Sidebar Dividers (2 Canonical Groups):** Separate the **2** navigation groups (`01 — WORKSPACE` and `02 — STUDIO`) with a `1px` `Gray 200` horizontal rule.

---

## 5. Radii, Borders, Shadows, Halftone Texture & Motion

### 5.1 Border Radius Ladder (`16 / 12 / 8 / 6 / Pill`)
Every corner radius in StudioBench snaps strictly to the upstream ladder:

| Surface / Control | Exact Radius | Notes |
| :--- | :---: | :--- |
| Large cards & modal panels | `16px` | Primary containers, modal dialogs |
| Medium cards | `12px` | Secondary panels, project detail cards |
| Thumbnails / Logo previews | `~10px` | Studio logo box in `SettingsView` & PDF header frame |
| Small elements & primary buttons | `8px` (`6–8px` buttons) | Action buttons, icon chips, filter containers |
| Minimal inputs | `6px` | Textboxes, dropdowns, date pickers |
| Tags, pills & status badges | `Full` (`Height / 2`) | Fully rounded capsule geometry |

### 5.2 Borders & Shadows
- **Hairline vs. Interactive Borders:** Non-interactive layout dividers and table gridlines use `1px` `Gray 200`; decorative card outlines and scrollbar thumbs use `1px` `Gray 300`; **interactive controls (inputs, checkboxes, secondary buttons, toggles)** use `1px` **`ControlBorder` (`#8c8c8c` Light / `#64646e` Dark)** at rest (`>= 3.0:1` WCAG SC 1.4.11) and `1px` `Ink` on focus or validation error. Cards may optionally include a subtle **inset hairline border `5px` inside the outer edge** as a print-like framing accent.
- **Soft Ground-Contact Shadows (Light Theme Only):** Shadows are always pure black at low alpha with large blur and strong negative spread—reading as soft ground contact rather than Material elevation:
  - **Resting card:** `0 8px 22px -14px rgba(0, 0, 0, 0.25)` (`8px` Y, `22px` blur, `-14px` spread, `25%` black)
  - **Hover card:** `0 18px 36px -20px rgba(0, 0, 0, 0.40)` (`18px` Y, `36px` blur, `-20px` spread, `40%` black) + `2px` upward lift
  - **Modal panel:** `0 40px 90px -20px rgba(0, 0, 0, 0.35)` (`40px` Y, `90px` blur, `-20px` spread, `35%` black)
- **Dark Theme Shadow Rule:** In dark mode, drop shadows nearly disappear—rely cleanly on `1px` `Gray 200` / `Gray 300` / `ControlBorder` lines.
- **WinForms GDI+ Implementation Note:** Because standard WinForms controls clip outside their `Bounds`, render resting card surfaces using `DoubleBuffered = true` custom-painted panels with crisp anti-aliased (`SmoothingMode.AntiAlias`) `1px` rounded borders and optional pre-baked 9-slice soft shadow margins inside a padded host container; never use legacy 3D `BorderStyle.Fixed3D` bevels.

### 5.3 Texture — The Halftone Motif
The signature visual flourish of `bryl-minimal-design` is a monochrome print-style field of tiny round dots:
- **Dot Geometry:** Repeating grid of `1px`-radius circles (`2px` diameter) on a `~9px` cell (denser variants at `6px` and `5px` cells). Decorative dots using Light `Gray 400` (`#a3a3a3`) are strictly non-text ornaments (never conveying standalone status without accompanying readable text).
- **Theme Opacity:**
  - Light theme: near-black (`#0a0a0a`) dots at **`90%` alpha** (or muted decorative dots strictly behind non-text chrome).
  - Dark theme: off-white (`#f4f4f5`) dots at **`~42%` alpha**.
- **Mandatory Soft Fade Mask:** Always fade the dot grid smoothly using a radial or linear alpha falloff so it dissolves cleanly into the background (e.g., tucking into a top-right header corner, fading beneath a page title, or dissolving along the bottom edge of a studio image). Never render a hard-clipped rectangle of dots.
- **Restraint Rule:** Use at most **1–2 halftone accents per view** (*"seasoning, not wallpaper"*). In StudioBench, apply a single soft radial-faded halftone backdrop in the top-right corner of the `DashboardView` header and an optional subtle corner/header flourish on the QuestPDF invoice.

### 5.4 Motion & Reduced-Motion Discipline
Motion is brief, eased, and one-directional (settling upward into place; **never bouncing**), using a fast-start, long-gentle-landing ease-out curve (`cubic-bezier(0.16, 1, 0.3, 1)`):

| Interaction | Upstream Timing | StudioBench WinForms Adaptation |
| :--- | :--- | :--- |
| Micro-interactions (hover color, opacity, arrow nudge) | `200ms` | Smooth color/offset transition or crisp instant state swap when WinForms timers are undesired |
| Card hover shadow / lift | `~350ms` shadow · `~420ms` transform (`-2px` Y) | Subtle border contrast (`Gray 200 → ControlBorder`) + optional smooth `2px` paint offset |
| Modal entrance | `200ms` fade + scale `95% → 100%` | Lightweight `200ms` opacity fade-in (`0.0 → 1.0`) on modal show; `Escape` closes (with dirty-form confirmation if modified) |
| Page/view entrance stagger | `700ms` fade-up from `12px` below, staggered `~70ms` (`50ms` start, capped `~330ms`) | Keep WinForms view switching crisp and responsive (`< 500ms` warm NFR); optional subtle entrance animation only when non-blocking |
| Status dot pulse | `1.8s` opacity loop (`1.0 → 0.25 → 1.0`) | `System.Windows.Forms.Timer` driving low-CPU opacity pulse on active `Overdue` / `Limit Exceeded` indicator dots (`>= 3px` diameter accompanied by readable text) |
| Theme crossfade | `500ms` (`~540ms` circular reveal where supported) | Token swap with optional `500ms` redraw interpolation |
| **Reduced Motion** | Disable all motion under `prefers-reduced-motion` | Check `SystemInformation.UIEffectsEnabled` / Windows `SPI_GETCLIENTAREAANIMATION`; when disabled, disable all timers/fades/pulses. **Every screen must feel complete when perfectly still.** |

---

## 6. StudioBench `.NET 8` Windows Forms UI Mapping

### 6.1 `MainShellForm` (Application Frame, Shortcuts & Navigation)
- **Window Baseline:** `MinimumSize = new Size(800, 440)` (96-DPI logical), initial `Size` clamped cleanly to `Screen.FromControl(this).WorkingArea` (up to `1280 × 720`), `BackColor = Background`, `AutoScroll = true`, `DoubleBuffered = true`.
- **Keyboard Shortcuts & Unsaved-Changes Guard:**
  - Global view-switching shortcuts: **`Ctrl+1`** (`DashboardView`), **`Ctrl+2`** (`ClientsView`), **`Ctrl+3`** (`ProjectsView`), **`Ctrl+4`** (`InvoicesView`), **`Ctrl+5`** (`SettingsView`).
  - Before switching away from a view or closing a modal with unsaved form edits (e.g., `SettingsView` profile changes or modal builders), show a compact monochrome **dirty-form confirmation dialog** (`Save`, `Discard`, `Cancel`).
- **Fixed Left Sidebar (`224px` expanded at `>= 1024px` logical; auto-collapses to `56–64px` icon rail with tooltips below `1024px` logical):**
  - Docked left, filled with `Background` (or `Gray 50` hairline-separated), bordered on the right by a `1px` `Gray 200` hairline rule.
  - **Studio Identity Header (Top):** Displays Studio Logo thumbnail (`~10px` radius, `1px` `Gray 200` border, exception-safe decode with graceful monochrome monogram fallback if logo path is null/missing/corrupt), lowercase Studio Name (`Geist` `15px` `600`, `Ink`), and `STUDIO WORKSPACE` micro-label (`9px` uppercase `Geist Mono`, **`TextMuted`**). Automatically refreshes on `studio.profile.updated`.
  - **2 Canonical Navigation Groups** separated by a `1px` `Gray 200` horizontal hairline with `9–10px` uppercase `Geist Mono` group headers (**`TextMuted`**):
    - **`01 — WORKSPACE`:**
      - `dashboard` (`DashboardView` · `Ctrl+1`)
      - `clients` (`ClientsView` · `Ctrl+2`)
      - `projects` (`ProjectsView` · `Ctrl+3`)
      - `invoices` (`InvoicesView` · `Ctrl+4`)
    - *(1px `Gray 200` hairline divider)*
    - **`02 — STUDIO`:**
      - `studio settings` (`SettingsView` · `Ctrl+5`)
  - **Nav Item States:** Active item uses `Ink` text with a leading arrow glyph (`→ dashboard`); inactive items use `Gray 500` and darken smoothly to `Ink` on hover. No chunky filled sidebar pills.
  - **Sidebar Footer:** Compact `Theme` toggle cycling `SYSTEM` / `LIGHT` / `DARK` (automatically labeled `HIGH CONTRAST` when `SystemInformation.HighContrast` is active) in `10px` uppercase `Geist Mono`, plus offline indicator (`● OFFLINE LOCAL DB` in `9px` `Geist Mono`, **`TextMuted`**).
- **Content Host Panel:** Docked `Fill`, `AutoScroll = true`, `Padding(24)` desktop (`Padding(16)` below `1024px` logical), hosting the active `UserControl` view without nested box borders; topped by a persistent inverted monochrome **`DEMO MODE`** banner (`exit demo mode →`) whenever browsing isolated `demo.db`.

### 6.2 Five Primary Views Mapping

| View | Page Title (`Geist Pixel`, lowercase) | Numbered Sections (`01 — ...` in `TextMuted`) | Layout, Data Bindings & Signature Details |
| :--- | :--- | :--- | :--- |
| **`DashboardView`** | `dashboard` | `01 — overview` · `02 — upcoming deadlines` · `03 — overdue invoices` | Top-right soft radial-faded halftone dot accent (`9px` grid, 1 per view). `01 — overview` renders a **4-cell hairline-divided stat row** (Active Projects, Pending Deliverables, Total Unpaid Balance, Overdue Invoices) separated by `1px` `Gray 200` rules (`2 × 2` grid below `960px` logical). Top-right quick-add inline mono actions (`+ client →`, `+ project →`, `+ invoice →`). Clicking any KPI cell navigates using multi-status drill-down presets (`ActiveOnly`, `HasPendingDeliverables`, `UnpaidOnly`, `OverdueOnly` — see §6.3.A). |
| **`ClientsView`** | `clients` | `01 — directory` · `02 — client detail` *(Stage 2 drawer)* | Minimal `6px`-radius `Geist Mono` (`13px`) live-search input (`Gray 50` fill, `1px ControlBorder`) + `show archived` toggle + **single inverted `new client` primary CTA** (`Ink` fill, `Background` text). Full-width hairline `DataGridView` binding client `FullName`, `CompanyName`, `Email`, **`Client.ActiveProjectsCount`** (`active projects` column), and status pill (`ACTIVE` / `ARCHIVED`), with inline `archive` / `unarchive` (`IClientService.UnarchiveClient`) actions. |
| **`ProjectsView`** | `projects` | `01 — active work` · `02 — deliverables` · **`03 — revisions`** | Status filter pills (`ALL`, `ACTIVE`, `LEAD`, `IN PROGRESS`, `FOR REVIEW`, `COMPLETED`, `ARCHIVED`) plus `HAS PENDING DELIVERABLES` toggle preset and **single inverted `new project` primary CTA**. Split master-detail layout separated by `1px` `Gray 200` hairline. Deliverables render as hairline checklist rows (`Geist` `15px`, strike-through + **`TextMuted`** when completed). **`03 — revisions` (counter-only in `v1.0`)** shows `RevisionsUsed / MaxRevisions` in `Geist Pixel` / `Geist Mono` beside `+1 revision`; when post-increment `RevisionsUsed > MaxRevisions`, renders a **`Background` + `2px` solid `Ink` border + bold `Ink` `! LIMIT EXCEEDED` badge with pulsing `Ink` dot**. |
| **`InvoicesView`** | `invoices` | `01 — ledger` · `02 — payments & export` | Status filter pills (`ALL`, `UNPAID/OPEN`, `OVERDUE`, `DRAFT`, `UNPAID`, `PARTIAL`, `PAID`, `VOID`) + **single inverted `new invoice` primary CTA**. Hairline `DataGridView` with `INV-YYYY-NNN` and `Invoice.CurrencySymbol`-prefixed monetary columns right-aligned in `Geist Mono`. Draft rows support `edit draft →` (`PUT /invoices/{id}`) & `issue →`; issued rows support `log payment →`, `void`, and `export pdf ↗`. Revenue export controls collect inclusive `fromDate` / `toDate`, `includeVoided`, inline date validation, and a `.csv` file picker. Past-due `Unpaid` (`Status = Overdue`) and past-due `Partial` (`Status = Partial`, `isOverdue = true`) rows display the **`2px` solid `Ink` bordered `! OVERDUE` pill**. |
| **`SettingsView`** | `settings` | `01 — studio profile` · `02 — appearance` · `03 — local database` | Constrained to `42rem` (`672px`) reading measure with `AutoScroll = true`. Studio Logo thumbnail (`~10px` radius, `1px ControlBorder`) with `choose logo →` (copies image into `%LocalAppData%\StudioBench\assets\`) and **`clear logo`** (`logoPath = null`) actions; minimal `6px` mono inputs for Studio Name, Owner Name, Contact Info, Currency Symbol, and Payment Instructions; **single inverted `save settings` primary CTA** with dirty-form guard; Theme selector (`SYSTEM` / `LIGHT` / `DARK`); `03 — local database` shows app version/runtime metadata, install-time release manifest status, schema migration status + `apply migrations →`, isolated demo mode (`demo.db`) toggle/seed/clear controls, redacted diagnostics export, first-launch self-check with inline readiness feedback, active DB path, `backup database ↗` (noting `.db`-only scope), and `restore database →`. |

### 6.3 Reusable WinForms Component Specifications

#### A. KPI Cards, Hairline Stat Row & Multi-Status Drill-Down Presets (`DashboardView`)
- **Structure:** Four equal-width cells arranged inside a `TableLayoutPanel` bounded by top and bottom `1px` `Gray 200` hairlines, with `1px` `Gray 200` vertical dividers (`Padding = 20px` per cell, wrapping to `2 × 2` below `960px` logical width).
- **Cell Anatomy:**
  1. Top micro-label: `9–10px` uppercase `Geist Mono`, `+1px` tracking, **`TextMuted`** (`#6e6e6e` Light / `#8a8a92` Dark) (e.g., `ACTIVE PROJECTS`, `UNPAID BALANCE`).
  2. Center hero stat: `28–36px` `Geist Pixel (Square)` (falling back to `Geist Mono`), `Ink`, tabular alignment (e.g., `07`, `₱48,500.00`).
  3. Bottom meta caption: `11px` `Geist Mono`, `Gray 500` with hover arrow (`view all →`), or a `2px` solid `Ink` bordered micro-badge + pulsing `Ink` dot on `OVERDUE INVOICES` when count `> 0`.
- **Multi-Status KPI Drill-Down Presets (UI Filter Binding):** Because Stage 1 `listProjects(status)` and `listInvoices(status)` accept a single optional status enum, `DashboardView` KPI clicks navigate to the target view with an explicit client-side preset applied over the fetched/cached `ListProjects(null, null)` or `ListInvoices(null, null)` list:
  - **`ActiveOnly` (`Active Projects` KPI → `ProjectsView`):** filters `Status IN (InProgress, ForReview)`.
  - **`HasPendingDeliverables` (`Pending Deliverables` KPI → `ProjectsView`):** filters active/open projects with `>= 1` incomplete deliverable (load the complete `ListDeliverables(projectId)` result for every active project, including undated items and dates outside the upcoming week; invalidate the cache after deliverable mutations).
  - **`UnpaidOnly` (`Total Unpaid Balance` KPI → `InvoicesView`):** filters `Status IN (Unpaid, Partial, Overdue)` (excluding `Draft`, `Paid`, `Void`).
  - **`OverdueOnly` (`Overdue Invoices` KPI → `InvoicesView`):** filters `Status == Overdue || isOverdue == true` (capturing both `Overdue` and past-due `Partial` invoices).
- **Standalone Cards:** `12px` or `16px` rounded border (`1px` `Gray 200` decorative / `ControlBorder` if interactive), `Background` or `Gray 50` fill, `20px` padding, optional `5px` inset hairline border, soft ground-contact shadow in light mode.

#### B. `DataGridView` Styling Spec
Standard WinForms `DataGridView` defaults must be stripped to accessible hairline minimalism:
- `BorderStyle = BorderStyle.None`
- `BackgroundColor = palette.Background`
- `CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal`
- `ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single` *(or custom-painted bottom `1px` `Gray 200` rule only)*
- `GridColor = palette.Gray200`
- `EnableHeadersVisualStyles = false`
- `RowHeadersVisible = false`
- `SelectionMode = DataGridViewSelectionMode.FullRowSelect`
- **Header Cells:** `BackColor = palette.Background`, **`ForeColor = palette.TextMuted` (`#6e6e6e` Light / `#8a8a92` Dark — `>= 5.10:1` AA)**, font `10px` uppercase `Geist Mono`, `Height = 36px`, bottom `1px` `Gray 200` hairline.
- **Data Rows:** `Height = 44px`, `BackColor = palette.Background`, `ForeColor = palette.Ink`, font `15px` `Geist` (`13px` `Geist Mono` for IDs, dates, revision ratios, and right-aligned currency columns). Subtle `Gray 50` fill on row hover; `Gray 100` fill with `Ink` text on selected row (`HighContrast`: `SystemColors.Highlight` + `HighlightText`).
- **Scrollbars:** Where custom-scrolled containers are used, target the `6px` slim trackless scrollbar with a rounded `Gray 300` thumb; where native WinForms scrollbars are retained inside `DataGridView`, enable dark-mode Win32 scrollbars (`SetWindowTheme` / `DwmSetWindowAttribute`) so dark theme scrollbars match the monochrome palette.

#### C. Forms, Inputs & Modals
- **Minimal Text Inputs:** `Gray 50` fill, **`1px` `ControlBorder` (`#8c8c8c` Light / `#64646e` Dark)** resting border strengthening to **`1px` `Ink`** on focus or error, `6px` corner radius (host panel wrapping a borderless `TextBox` with `8px` internal padding), `13px` `Geist Mono` text, **`TextMuted`** placeholder text (`4.89:1` on `Gray 50`).
- **Invisible / Composed Inputs:** Transparent borderless `Geist Mono` input inside composed toolbars (e.g., quick deliverable inline entry) with a bottom `1px` `ControlBorder` rule (`1px Ink` on focus).
- **Modals (Add/Edit Client, New/Edit Project, Invoice Builder, Log Payment, Void Invoice):**
  - Host a translucent full-window owner dim layer (`Ink` at `30%` alpha) behind the centered modal `Form` (`FormBorderStyle.None`, `StartPosition.CenterParent`).
  - Centered modal panel: `16px` rounded border (`1px` `ControlBorder`), `28px` (`1.75rem`) padding, `AutoScroll = true`, dynamic width clamped to `Math.Min(targetWidth, workingArea.Width - 64)` (`384px` compact forms; up to `680px` Invoice Builder).
  - Header: lowercase `Geist Pixel` or `Geist` `Heading2` title + `×` close trigger in `Gray 500 → Ink`.
  - Keyboard & Dirty-Form Safety: Bind `CancelButton` (`Escape`) and `AcceptButton` (`Enter`, except inside multiline `Notes` / `PaymentInstructions` fields); prompt `Save / Discard / Cancel` before discarding unsaved changes.

#### D. `ErrorProvider` & Inline Validation
- Never display raw exception messages or technical stack traces to the user (per [[Docs/prd|prd.md]] & [[Docs/backend_architecture|backend_architecture.md]]).
- **Inline Validation Recipe:**
  1. Highlight the offending input wrapper border from `ControlBorder` to **`1px` `Ink`**.
  2. Display a compact inline validation message immediately below the field in `10px` uppercase `Geist Mono` (`Ink` prefixed with `! `, e.g., `! AMOUNT EXCEEDS REMAINING BALANCE`).
  3. Configure WinForms `ErrorProvider` with a custom crisp `16 × 16` monochrome `!` badge icon (`Ink` circle with `Background` exclamation mark, `BlinkStyle = ErrorBlinkStyle.NeverBlink`) so existing `ErrorProvider` bindings stay 100% intact and accessible via tooltips without breaking monochrome aesthetics.

#### E. Status Badges & Pills (WCAG 2.1 AA Compliant)
All pills share the upstream geometry: **fully rounded capsule (`Height / 2`), `9–10px` uppercase `Geist Mono`, `+1px` tracking, tight padding (`2px` vertical, `8px` horizontal)**. Every text/fill combination meets `>= 4.5:1` WCAG 2.1 AA contrast, and **no pill uses solid inverted `Ink` fill** (preserving solid inversion strictly for the view's single primary CTA button):

| Domain | Status / State | Visual Variant | Fill | Border | Text | Accent Detail |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- |
| **Clients** | `Active` | Standard Pill | `Background` | `1px ControlBorder` | `Ink` | Leading `●` dot (`Ink`) |
| **Clients** | `Archived` | Muted Pill | `Gray 50` | `1px Gray 200` | `TextMuted` | `4.89:1` Light / `5.17:1` Dark |
| **Projects** | `Lead` | Subtle Pill | `Background` | `1px Gray 200` | `TextMuted` | `5.10:1` Light / `5.70:1` Dark |
| **Projects** | `InProgress` | Active Pill | `Gray 50` | `1px ControlBorder` | `Ink` | Leading `●` dot (`Ink`) |
| **Projects** | `ForReview` | Framed Pill | `Background` | `1px Ink` | `Ink` | Leading `◐` marker |
| **Projects** | `Completed` | Settled Pill | `Background` *(or `Gray 100`)* | `1px Gray 200` | `Gray 500` *(or `#666666` on `Gray 100`)* | Leading `✓` marker (`>= 4.74:1`) |
| **Projects** | `Archived` | Faint Pill | `Background` | `1px Gray 200` | `TextMuted` | `5.10:1` Light / `5.70:1` Dark |
| **Revisions** | `Used <= Max` | Mono Counter | `Gray 50` | `1px Gray 200` | `TextMuted` | `2 / 3 REV` (`4.89:1`) |
| **Revisions** | `Used > Max` | **Critical Framed Alert** | `Background` | **`2px solid Ink`** | **`Ink` (Bold)** | Pulsing `1.8s` `Ink` dot + `! 4 / 3 LIMIT` |
| **Invoices** | `Draft` | Faint Pill | `Background` | `1px Gray 200` | `TextMuted` | `5.10:1` Light / `5.70:1` Dark |
| **Invoices** | `Unpaid` | Standard Pill | `Background` | `1px ControlBorder` | `Ink` | — |
| **Invoices** | `Partial` | Framed Pill | `Gray 50` | `1px Ink` | `Ink` | `PARTIAL` *(adds `! OVERDUE` marker if `isOverdue == true`)* |
| **Invoices** | `Paid` | Settled Pill | `Background` *(or `Gray 100`)* | `1px Gray 200` | `Gray 500` *(or `#666666` on `Gray 100`)* | `✓ PAID` (`>= 4.74:1`) |
| **Invoices** | `Overdue` | **Critical Framed Alert** | `Background` | **`2px solid Ink`** | **`Ink` (Bold)** | Pulsing `1.8s` `Ink` dot + `! OVERDUE` |
| **Invoices** | `Void` | Struck Muted Pill | `Background` | `1px Gray 200` | `TextMuted` | Struck-through mono label (`5.10:1`) |

---

## 7. QuestPDF A4 Branded Invoice Template Specification

StudioBench exports invoices as **A4 (`210 × 297 mm`)** documents via `QuestPDF` (`StudioBench.Services.Pdf`), returning `ExportResult` (`outputPath`, `bytesWritten`, `rowCount`). Exported PDFs always render in the **Light Theme** palette for crisp screen reading and economical, high-contrast black-and-white printing.

Issued PDF headers, bill-to details, logo and payment footer come from `Invoices.IssuedPresentationJson` captured at issuance. Render current invoice payment status and balance alongside that historical presentation. Missing logos use the stored text fallback.

### 7.1 Print Color Tokens (WCAG 2.1 AA Compliant)
- **Paper Background:** `#ffffff`
- **Primary Ink:** `#0a0a0a` (`19.80:1` — totals, invoice title, line item descriptions, `2px` framed status badge)
- **Secondary Text:** `#737373` (`Gray 500`, `4.74:1` — contact details, payment notes, secondary metadata)
- **Micro-Labels, Section Markers, Table Headers & Footer:** **`#6e6e6e`** (`TextMuted`, `5.10:1` on `#ffffff` — `01 — bill to`, `02 — details`, `03 — line items`, `04 — payment instructions`, table headers, page footer; never `#a3a3a3`)
- **Hairline Rules:** `0.75pt–1pt` `#e9e9e9` (`Gray 200`), with `1pt` `#8c8c8c` (`ControlBorder`) or `1.5pt` `#0a0a0a` (`Ink`) for status pill strokes
- **Subtle Summary Fill:** `#fafafa` (`Gray 50`) for the bottom totals panel

### 7.2 Page Geometry & Font Mapping
- **Page Size & Margins:** `PageSizes.A4`, outer margins `18mm` (`~51pt`) left/right and `16mm` (`~45pt`) top/bottom.
- **Registered Offline Fonts:** `Geist` (UI/body `9.5–10pt`), `Geist Mono` (micro-labels `7.5–8pt` uppercase `+0.75pt` tracking; tabular numbers & invoice number `9–10pt`), `Geist Pixel` (Square) (optional lowercase `"invoice"` masthead `24–28pt` & numbered section labels `01 —`, `02 —`, `03 —`, `04 —`; falls back to `Geist Mono` uppercase if unavailable), `Source Serif 4` (optional for long narrative payment terms).

### 7.3 A4 Invoice Structural Blueprint

```text
┌─────────────────────────────────────────────────────────────────────────┐
│ [Logo 10px r]  studio name (lowercase Geist 600)    [░░░ halftone ░░░] │
│                owner · email · phone (Gray 500)      invoice (Pixel)    │
│                                                      INV-2026-001       │
│                                                      [ UNPAID ]         │
├────────────────────────────────────┬────────────────────────────────────┤  1px Gray 200
│ 01 — bill to (#6e6e6e)             │ 02 — details (#6e6e6e)             │
│ Client Full Name (Ink)             │ ISSUE DATE      2026-12-02         │
│ Company Name (Gray 500)            │ DUE DATE        2026-12-16         │
│ client@email.com · phone           │ PROJECT         Brand Refresh      │
├────────────────────────────────────┴────────────────────────────────────┤  1px Gray 200
│ 03 — line items (#6e6e6e)                                               │
│ DESCRIPTION                          QTY     UNIT PRICE      LINE TOTAL │  8pt UPPER #6e6e6e
├─────────────────────────────────────────────────────────────────────────┤  1px Gray 200
│ Brand Identity System                 1       25,000.00       25,000.00 │  Geist + Mono
├─────────────────────────────────────────────────────────────────────────┤  1px Gray 200
│ Print Collateral Pack                 2        5,000.00       10,000.00 │
├─────────────────────────────────────────────────────────────────────────┤  1px Gray 200
│                                            ┌───────────────────────────┐│
│ 04 — payment instructions (#6e6e6e)        │ SUBTOTAL        35,000.00 ││  Gray 50 fill
│ Bank / GCash / Wise details                │ PAID            10,000.00 ││  1px Gray 200
│ rendered cleanly in Geist / Mono           ├───────────────────────────┤│
│                                            │ BALANCE DUE     25,000.00 ││  Ink bold Mono
│                                            └───────────────────────────┘│
├─────────────────────────────────────────────────────────────────────────┤  1px Gray 200
│ GENERATED OFFLINE BY STUDIOBENCH · CODEANASTASYA MINIMAL     PAGE 1 / 1 │  7.5pt #6e6e6e
└─────────────────────────────────────────────────────────────────────────┘
```

### 7.4 QuestPDF Implementation Guardrails
- **Exception-Safe Logo Resilience:** Wrap logo loading/decoding in a `try/catch` guard: if `StudioProfile.LogoPath` is null/empty, missing on disk, or corrupt/unreadable, log a warning via `IAppLogger`, omit the image container cleanly, and align the studio wordmark flush-left (zero exceptions, per [[Docs/trd|trd.md]]).
- **Halftone Header Accent:** Optional subtle SVG/Canvas `9px`-cell dot matrix in the top-right corner faded linearly to `#ffffff` — strictly monochrome and restrained.
- **Exact Financial Precision & Currency Snapshot:** Format every monetary value from C# `decimal` (`MidpointRounding.AwayFromZero`, 2 decimal places) using the invoice's snapshotted `Invoice.CurrencySymbol`; use the locked workspace currency for aggregate KPIs and right-aligned `Geist Mono` digits so decimal points stack vertically.
- **Mandatory Multi-Page Pagination (`ShowEntire()`):** Repeat the `03 — line items` table header automatically across pages and keep the `04 — payment instructions` + totals summary block together via `ShowEntire()`.

---

## 8. Implementation Order & Quality Bar

### 8.1 7-Step Styling Sequence (Adapted from `SKILL.md`)
When implementing or refining any StudioBench view, execute in this exact order:
1. **Collapse the palette** to `CodeAnastasyaPalette` (zero accent hues, AA `#6e6e6e` Light text floor, SC 1.4.11 `ControlBorder` on interactive controls).
2. **Load and bind the four font roles** (`Geist`, `Geist Mono`, `Geist Pixel`, `Source Serif 4`) and convert metadata/headers into the `9–11px` uppercase `Geist Mono` micro-label register.
3. **Thin structural dividers** to `1px` `Gray 200` hairlines, apply `ControlBorder` to interactive edges, and snap all radii to the `16 / 12 / 8 / 6 / pill` ladder.
4. **Apply soft low-alpha shadows** in light mode (border-first separation in dark mode).
5. **Verify `System`, `Light`, `Dark`, and Windows `HighContrast` swapping** across every form, grid, and modal without restarting the app.
6. **Add restrained status motion** (`1.8s` pulsing dots on `2px` `Ink`-framed alerts, crisp `200ms` transitions) gated behind `SystemInformation.UIEffectsEnabled`.
7. **Finish with at most one halftone accent** (`DashboardView` header and/or QuestPDF invoice header). Stop before it gets busy: *if a screen feels calm and spacious, that is correct.*

### 8.2 Accessibility & Quality Verification Checklist
- [ ] **WCAG 2.1 AA Text Contrast (`>= 4.5:1`):** No readable UI or QuestPDF text uses Light `Gray 400` (`#a3a3a3`); all muted labels/headers/placeholders/pills use `TextMuted` (`#6e6e6e` Light / `#8a8a92` Dark) or darker/lighter compliant tones (`Completed`/`Paid` pills `>= 4.5:1`).
- [ ] **WCAG 2.1 SC 1.4.11 Control Contrast (`>= 3.0:1`):** Interactive inputs, checkboxes, buttons, and toggles use `>= #8c8c8c` (Light `3.36:1`) / `>= #64646e` (Dark `3.34:1` / `3.03:1`) resting borders and `1px Ink` focus/error rings.
- [ ] **Windows High Contrast Compliance:** Enabling Windows High Contrast switches every surface/text/selection cleanly to `SystemColors` via `SystemInformation.HighContrast` + `SystemEvents.UserPreferenceChanged`.
- [ ] **Keyboard Navigation & Dirty-Form Safety:** `Ctrl+1`..`Ctrl+5` switch views; every modal closes on `Escape`; unsaved changes trigger Save/Discard/Cancel confirmation; logical `TabIndex` order holds throughout.
- [ ] **High-DPI & `1280 × 720` Responsiveness:** `MinimumSize(800, 440)`, `WorkingArea` startup clamping, `< 1024px` logical compact sidebar rail (`56–64px` with tooltips), `AutoScroll = true`, and dynamic modal clamping (`Min(680, WorkingArea.Width - 64)`) render cleanly at `100%`, `125%`, and `150%` DPI.
- [ ] **Offline Font & Logo Fallbacks:** Missing/corrupt `.ttf` fonts or studio logo files degrade cleanly (`Segoe UI` / `Cascadia Mono` / `Consolas` / `Georgia`, `Geist Pixel → uppercase Geist Mono`, monogram/wordmark fallback) with zero crashes.
- [ ] **Reduced Motion:** Disabling Windows UI animations disables pulsing dots and fades while keeping `2px` `Ink`-framed alert states (`! OVERDUE`, `! LIMIT EXCEEDED`) immediately legible.
- [ ] **Single Inverted CTA & 2 Sidebar Groups:** At most one solid inverted `Ink` primary CTA per view; repeated row/inline alerts use `2px` `Ink` outline framing; sidebar uses `01 — WORKSPACE` and `02 — STUDIO`.

---

## Related Documents

- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Product & Architecture:** [[offline_freelancer_workspace_proposal|Project Proposal]] · [[Docs/prd|PRD]] · [[Docs/trd|TRD]] · [[Docs/app_flow|Application Flow]] · [[Docs/backend_architecture|Backend Architecture]] · [[Docs/mvp_delivery_scope|MVP Delivery Scope]] · [[Docs/mvp_implementation_plan|MVP Implementation Plan]]
- **Contract Packs:** [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]] · [[Contracts/Stage 2/contracts_stage_2|Stage 2 Contracts]] · [[Contracts/Stage 3/contracts_stage_3|Stage 3 Contracts]] · [[Contracts/Stage 4/contracts_stage_4|Stage 4 Contracts]]
