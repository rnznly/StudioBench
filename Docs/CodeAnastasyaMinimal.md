# CodeAnastasya Minimal — Design System & UI Specification for StudioBench

> **Product:** StudioBench (Offline Freelancer & Creative Studio Workspace)  
> **Runtime:** .NET 8 (`net8.0-windows`) Windows Forms (C# 12) + Embedded SQLite + QuestPDF  
> **Team:** Reenznly (Project Lead, Frontend & Backend) · Sam (Backend) · Efren (Backend, QA & Documentation)  
> **Upstream Inspiration & Attribution:** Faithfully adapted from [`bryllim/bryl-minimal-design`](https://github.com/bryllim/bryl-minimal-design) (`main` branch, `SKILL.md` & `README.md`) by **Bryl Lim** ([bryllim.com](https://bryllim.com)), licensed under the **MIT License** (Copyright © 2026 Bryl Lim).

---

## 1. Branding & Design Philosophy

**CodeAnastasya Minimal** is StudioBench's official visual identity and interface specification. It translates the monochrome, typography-driven aesthetic of `bryl-minimal-design`—described by its author as *"a well-set technical zine — quiet, precise, slightly playful"*—into an offline-first Windows desktop workspace and print-ready A4 PDF invoicing engine.

Three non-negotiable decisions from `bryllim/bryl-minimal-design` govern every screen, dialog, table, and exported invoice:

1. **No Accent Color.** Emphasis never comes from arbitrary blues, greens, or decorative brand hues. Emphasis comes strictly from **inversion** (true-black chip on a white surface, off-white chip on a near-black surface), from **typography** (switching to the pixel display or uppercase mono register), and from **texture** (restrained monochrome halftone dots). *Rule of thumb: whenever you feel the urge to reach for blue or green, invert instead.*
2. **Type Does the Talking.** Four openly licensed font families with distinct personalities carry the entire visual hierarchy. Type sizes stay compact and disciplined; contrast is created through **font role, casing, and tracking** rather than extreme size jumps.
3. **Whitespace Is Structure.** Content breathes inside restrained measures with generous vertical rhythm. Sections are separated by `1px` hairline rules and numbered em-dashed labels (`01 — overview`) instead of heavy nested boxes or tinted panels.

### Monochrome Discipline vs. Critical Desktop Alerts (StudioBench Adaptation)
Because StudioBench is an operational business application (`ErrorProvider` form validation, `Overdue` invoices, and `RevisionsUsed > MaxRevisions` warnings), critical alerts must be unmistakable without violating the zero-accent philosophy:

- **Primary Alert Mechanism (Pure Monochrome):** Use the single allowed **"loud" inverted element** per view (`Ink` background fill, `Background`-colored text, uppercase `Geist Mono`), paired with a pulsing status dot (`1.0 → 0.25 → 1.0`, `1.8s` loop) and explicit text/symbol markers (`! OVERDUE`, `! LIMIT EXCEEDED`).
- **Validation Feedback:** Pair inline `Geist Mono` micro-error captions and `1px` `Ink`-colored input borders with a custom monochrome `ErrorProvider` glyph icon so validation never injects jarring default Windows chrome or color noise.
- **Zero Arbitrary Hues:** Never introduce pastel status pills (yellow/green/blue/purple) in `ClientsView`, `ProjectsView`, `InvoicesView`, or QuestPDF exports.

---

## 2. Color Palette & Dual-Theme Token Architecture

The palette is strictly monochrome: a **Background**, an **Ink** foreground, and a nine-step **Gray Ramp** (`Gray 50` through `Gray 950`). Both themes share identical semantic token roles—**dark mode is a wholesale token re-mapping, not a separate layout redesign**.

### 2.1 Observed Token Table (Verbatim from `bryllim/bryl-minimal-design`)

| Semantic Token | Light Theme (Hex) | Light RGB | Dark Theme (Hex) | Dark RGB | Role & Usage |
| :--- | :---: | :---: | :---: | :---: | :--- |
| `Background` | `#ffffff` | `255, 255, 255` | `#0c0c0f` | `12, 12, 15` | Pure white canvas / near-black with subtle blue cast |
| `Ink` | `#0a0a0a` | `10, 10, 10` | `#f4f4f5` | `244, 244, 245` | Primary foreground, body text, active nav, inverted chip fill |
| `Gray 50` | `#fafafa` | `250, 250, 250` | `#18181b` | `24, 24, 27` | Faintest surface fill (cards, minimal inputs, subtle hover) |
| `Gray 100` | `#f5f5f5` | `245, 245, 245` | `#1e1e22` | `30, 30, 34` | Subtle fill (secondary surfaces, hovered table rows) |
| `Gray 200` | `#e9e9e9` | `233, 233, 233` | `#2a2a30` | `42, 42, 48` | `1px` hairlines, borders, section & grid dividers |
| `Gray 300` | `#d4d4d4` | `212, 212, 212` | `#3a3a42` | `58, 58, 66` | Strong borders, pill outlines, slim scrollbar thumbs |
| `Gray 400` | `#a3a3a3` | `163, 163, 163` | `#8a8a92` | `138, 138, 146` | Faint text, numbered section headers, micro-labels (**readability floor**) |
| `Gray 500` | `#737373` | `115, 115, 115` | `#a0a0a8` | `160, 160, 168` | Muted/secondary text, inactive nav items, pill text |
| `Gray 600–950` | Progressive step toward `#0a0a0a` | — | Progressive step toward `#f4f4f5` | — | Deeper/stronger contrast steps toward `Ink` *(no fixed hexes prescribed upstream; prefer the explicit tokens above in WinForms)* |

### 2.2 Color Usage Rules
- **Text Hierarchy & Contrast Floor:** Primary body text uses `Ink`; secondary copy uses `Gray 500`; tertiary/metadata/micro-labels use `Gray 400`. **Never use a tone lighter than `Gray 400` (in light mode) or darker than `Gray 400` (in dark mode) for readable text.**
- **Hairline Dividers:** Borders and dividers are always `1px` `Gray 200`, applied generously to separate sidebar groups, sections, stat cells, and table rows.
- **Rare Filled Surfaces:** Default surfaces stay `Background`. When a card or input requires gentle separation, use `Gray 50` or a barely-there vertical gradient from `Gray 50` down to `Background`.
- **Single Inverted Focal Point:** Allow at most **one** "loud" inverted element per view (`Ink` fill, `Background`-colored text)—reserved for the primary CTA button or highest-priority alert/featured badge.
- **Text Selection:** Inverts cleanly (`Ink` background with `Background`-colored text).

### 2.3 WinForms Dual-Theme Mechanics (`Light`, `Dark`, `System`)
- **Supported Modes:** `System` (default, following Windows `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme`), `Light`, and `Dark`.
- **Persistence:** Persist the user's selected `ThemeMode` in local configuration (`%LocalAppData%\StudioBench\ui-prefs.json` or a dedicated `StudioProfile` / settings column when schema evolves).
- **C# Token Architecture:** Store tokens in a centralized `CodeAnastasyaPalette` record/class exposing raw `(R, G, B)` tuples and helper methods like `WithAlpha(Color baseColor, float alpha)` so overlay backdrops (`Ink` at `30%` alpha), link underlines (`25%` alpha), and halftone dots (`90%` light / `42%` dark) derive cleanly from the active theme.
- **Wholesale Swap:** Changing theme swaps the active `CodeAnastasyaPalette` instance and invokes an `IThemeableView.ApplyTheme(CodeAnastasyaPalette palette)` pass across `MainShellForm` and active child views (with optional `500ms` interpolated fade when OS animations are enabled).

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
| `PageTitle` | Geist Pixel (Square) | `~3rem` / `48px` / `36pt` *(desktop views may step to `32–40px` where vertical space is tight on `720p`)* | Regular | `1.0` | **lowercase**, single word (`dashboard`, `clients`, `projects`, `invoices`, `settings`), `Ink` |
| `SectionHeader` | Geist Pixel (Square) | `12–13px` / `9–9.75pt` | Regular | `1.2` | **lowercase**, numbered em-dash format (`01 — metrics`, `02 — deadlines`), `Gray 400` |
| `Heading1` | Geist (or Source Serif 4) | `~1.6rem` / `25.6px` / `19.2pt` | `600` (SemiBold), `-0.02em` | `1.25` | Sentence/lowercase, `Ink` |
| `Heading2` | Geist (or Source Serif 4) | `~1.3rem` / `20.8px` / `15.6pt` | `600` (SemiBold), `-0.02em` | `1.3` | Sentence/lowercase, `Ink` |
| `Heading3` | Geist (or Source Serif 4) | `~1.1rem` / `17.6px` / `13.2pt` | `600` (SemiBold), `-0.02em` | `1.35` | Sentence/lowercase, `Ink` |
| `BodyUI` | Geist | `15px` / `11.25pt` | `400` (Regular) | `1.5` | Normal sentence case, `Ink` (secondary `Gray 500`) |
| `BodyLongForm` | Source Serif 4 | `1.0625rem` / `17px` / `12.75pt` | `400` (Regular) | `1.75` | Normal prose, `Ink` |
| `SmallUI` | Geist | `13px` / `9.75pt` | `400` (Regular) | `1.4` | Normal case, `Gray 500` |
| `InputMono` | Geist Mono | `13px` / `9.75pt` | `400` (Regular) | `1.4` | Normal case, `Ink` (placeholder `Gray 400`) |
| `ButtonText` | Geist / Geist Mono | `12px` / `9pt` | `500` (Medium) | `1.2` | Lowercase or sentence case for primary buttons; mono + arrow for inline actions |
| `MicroLabel` | Geist Mono | `9–11px` / `6.75–8.25pt` | `400–500`, **`+1px` tracking** | `1.2` | **UPPERCASE**, `Gray 400` or `Gray 500` (signature register for timestamps, column headers, tags, KPI captions) |

### 3.3 Casing, Numbered Headers & Link Rules
- **Casing Discipline:** Page titles and most standalone labels are **lowercase** (`dashboard`, `new client`, `01 — active projects`). **Only** `Geist Mono` micro-labels and pills are **UPPERCASE** (`ACTIVE PROJECTS`, `UNPAID`, `INV-2026-001`).
- **Numbered Section Headers:** Every primary view organizes its vertical sections with `01 — ...`, `02 — ...`, `03 — ...` set in `Geist Pixel` at small size in `Gray 400`, paired with a `1px` `Gray 200` hairline rule.
- **Links & Inline Actions:** Underlined at `25%` opacity of the text color, offset `~2px` below baseline, rising to `100%` opacity on hover. External links or export actions append a trailing `↗` glyph (e.g., `export pdf ↗`, `open folder ↗`).

### 3.4 Offline Font Bundling (WinForms & QuestPDF)
Because StudioBench runs 100% offline with zero network font requests:
1. Bundle the open-licensed `.ttf` font files (`Geist-Regular.ttf`, `Geist-Medium.ttf`, `Geist-SemiBold.ttf`, `GeistMono-Regular.ttf`, `GeistMono-Medium.ttf`, `GeistPixel-Square.ttf`, `SourceSerif4-Regular.ttf`) under `Assets/Fonts/` with `CopyToOutputDirectory = PreserveNewest` in `StudioBench.csproj`.
2. **WinForms Loading:** Load bundled `.ttf` files once at startup in a singleton `TypographyRegistry` backed by `System.Drawing.Text.PrivateFontCollection` (kept alive for the app lifetime). If `Geist Pixel` fails to load on any machine, strictly fall back to `Geist Mono` in uppercase—never substitute a decorative font.
3. **QuestPDF Loading:** Register the identical `.ttf` streams via `QuestPDF.Drawing.FontManager.RegisterFont(File.OpenRead(...))` during `Program.cs` initialization so exported A4 PDFs render identically on every Windows PC without requiring system font installation.
4. **High-DPI Awareness:** Preserve `ApplicationHighDpiMode.SystemAware` (per [[Docs/trd|trd.md]]) and instantiate WinForms `Font` objects in points (`GraphicsUnit.Point`) so text scales cleanly at 100%, 125%, and 150% Windows scaling.

---

## 4. Layout, Grid & Spacing Scale

### 4.1 Core Spatial Tokens (Verbatim from `bryllim/bryl-minimal-design`)

| Token | Upstream Value | Desktop Pixel Equivalent | StudioBench Application |
| :--- | :--- | :---: | :--- |
| `SidebarWidth` | `14rem` | `224px` | Fixed left navigation sidebar in `MainShellForm` (always visible at `≥ 1024px`; StudioBench minimum is `1280 × 720`) |
| `MeasureReading` | `42rem` | `672px` | Max content width for narrow editorial screens (`SettingsView`, single-column forms) |
| `MeasureWide` | `56rem` | `896px` | Max content width for multi-column dashboard/card grids (tabular `DataGridView` views may expand smoothly up to container width minus desktop padding when displaying wide record tables) |
| `PagePaddingDesktop` | `1.5rem` | `24px` | Horizontal outer content padding inside views (`1rem` / `16px` on compact panels) |
| `CardPadding` | `1.25rem` | `20px` | Internal padding inside KPI cards, detail cards, and grouped panels |
| `ModalPadding` | `1.75rem` | `28px` | Internal padding inside modal dialog panels |
| `SectionRhythm` | `3.5rem` | `56px` | Generous vertical gap between numbered sections (`01 — ...`, `02 — ...`) *(may compact to `32–40px` on `720px`-tall viewports only when preventing unnecessary scrollbars)* |
| `InnerGap` | `0.75rem` | `12px` | Small spacing between controls inside a component or form field stack |
| `GridGap` | `0.75rem–1.5rem` | `12px–24px` | Spacing between discrete grid cards |

### 4.2 Grid & Hairline Stat Row Rules
- **Modest Grids:** Favor 2-column layouts on narrow panels and 3-column layouts at `≥ 1024px`.
- **Hairline-Divided Stat Rows:** Stat/KPI strips divide adjacent cells using **`1px` `Gray 200` hairline rules on both horizontal and vertical axes** instead of card gaps—*the dividers themselves are the design*.
- **Sidebar Dividers:** Separate navigation groups (`WORKSPACE`, `FINANCE`, `STUDIO`) with `1px` `Gray 200` horizontal rules.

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
- **Hairline Borders:** `1px` `Gray 200` on cards, inputs, tables, and dividers; `1px` `Gray 300` on strong outlines, tags/pills, and scrollbar thumbs. Cards may optionally include a subtle **inset hairline border `5px` inside the outer edge** as a print-like framing accent.
- **Soft Ground-Contact Shadows (Light Theme Only):** Shadows are always pure black at low alpha with large blur and strong negative spread—reading as soft ground contact rather than Material elevation:
  - **Resting card:** `0 8px 22px -14px rgba(0, 0, 0, 0.25)` (`8px` Y, `22px` blur, `-14px` spread, `25%` black)
  - **Hover card:** `0 18px 36px -20px rgba(0, 0, 0, 0.40)` (`18px` Y, `36px` blur, `-20px` spread, `40%` black) + `2px` upward lift
  - **Modal panel:** `0 40px 90px -20px rgba(0, 0, 0, 0.35)` (`40px` Y, `90px` blur, `-20px` spread, `35%` black)
- **Dark Theme Shadow Rule:** In dark mode, drop shadows nearly disappear—rely cleanly on `1px` `Gray 200` / `Gray 300` borders.
- **WinForms GDI+ Implementation Note:** Because standard WinForms controls clip outside their `Bounds`, render resting card surfaces using `DoubleBuffered = true` custom-painted panels with crisp anti-aliased (`SmoothingMode.AntiAlias`) `1px` `Gray 200` rounded borders and optional pre-baked 9-slice soft shadow margins inside a padded host container; never use legacy 3D `BorderStyle.Fixed3D` bevels.

### 5.3 Texture — The Halftone Motif
The signature visual flourish of `bryl-minimal-design` is a monochrome print-style field of tiny round dots:
- **Dot Geometry:** Repeating grid of `1px`-radius circles (`2px` diameter) on a `~9px` cell (denser variants at `6px` and `5px` cells).
- **Theme Opacity:**
  - Light theme: near-black (`#0a0a0a`) dots at **`90%` alpha**.
  - Dark theme: off-white (`#f4f4f5`) dots at **`~42%` alpha**.
- **Mandatory Soft Fade Mask:** Always fade the dot grid smoothly using a radial or linear alpha falloff so it dissolves cleanly into the background (e.g., tucking into a top-right header corner, fading beneath a page title, or dissolving along the bottom edge of a studio image). Never render a hard-clipped rectangle of dots.
- **Restraint Rule:** Use at most **1–2 halftone accents per view** (*"seasoning, not wallpaper"*). In StudioBench, apply a single soft radial-faded halftone backdrop in the top-right corner of the `DashboardView` header and an optional subtle corner/header flourish on the QuestPDF invoice.

### 5.4 Motion & Reduced-Motion Discipline
Motion is brief, eased, and one-directional (settling upward into place; **never bouncing**), using a fast-start, long-gentle-landing ease-out curve (`cubic-bezier(0.16, 1, 0.3, 1)`):

| Interaction | Upstream Timing | StudioBench WinForms Adaptation |
| :--- | :--- | :--- |
| Micro-interactions (hover color, opacity, arrow nudge) | `200ms` | Smooth color/offset transition or crisp instant state swap when WinForms timers are undesired |
| Card hover shadow / lift | `~350ms` shadow · `~420ms` transform (`-2px` Y) | Subtle border contrast (`Gray 200 → Gray 300`) + optional smooth `2px` paint offset |
| Modal entrance | `200ms` fade + scale `95% → 100%` | Lightweight `200ms` opacity fade-in (`0.0 → 1.0`) on modal show; `Escape` closes immediately |
| Page/view entrance stagger | `700ms` fade-up from `12px` below, staggered `~70ms` (`50ms` start, capped `~330ms`) | Keep WinForms view switching crisp and responsive (`< 500ms` NFR); optional subtle entrance animation only when non-blocking |
| Status dot pulse | `1.8s` opacity loop (`1.0 → 0.25 → 1.0`) | `System.Windows.Forms.Timer` driving low-CPU opacity pulse on active `Overdue` / `Limit Exceeded` indicator dots |
| Theme crossfade | `500ms` (`~540ms` circular reveal where supported) | Token swap with optional `500ms` redraw interpolation |
| **Reduced Motion** | Disable all motion under `prefers-reduced-motion` | Check `SystemInformation.UIEffectsEnabled` / Windows `SPI_GETCLIENTAREAANIMATION`; when disabled, disable all timers/fades/pulses. **Every screen must feel complete when perfectly still.** |

---

## 6. StudioBench `.NET 8` Windows Forms UI Mapping

### 6.1 `MainShellForm` (Application Frame & Navigation)
- **Window Baseline:** Minimum `1280 × 720`, `BackColor = Background`, flat modern window chrome, `DoubleBuffered = true`.
- **Fixed Left Sidebar (`224px` / `14rem` wide):**
  - Docked left, filled with `Background` (or `Gray 50` hairline-separated), bordered on the right by a `1px` `Gray 200` hairline rule.
  - **Studio Identity Header (Top):** Displays Studio Logo thumbnail (`~10px` radius, `1px` `Gray 200` border, graceful monochrome monogram fallback if logo path is missing/empty), lowercase Studio Name (`Geist` `15px` `600`, `Ink`), and `STUDIO WORKSPACE` micro-label (`9px` uppercase `Geist Mono`, `Gray 400`). Automatically refreshes on `studio.profile.updated`.
  - **Navigation Groups:** Separated by `1px` `Gray 200` horizontal hairlines with `9–10px` uppercase `Geist Mono` group headers (`01 WORKSPACE`, `02 SYSTEM`):
    - `dashboard` (`DashboardView`)
    - `clients` (`ClientsView`)
    - `projects` (`ProjectsView`)
    - `invoices` (`InvoicesView`)
    - *(1px hairline divider)*
    - `settings` (`SettingsView`)
  - **Nav Item States:** Active item uses `Ink` text with a leading arrow glyph (`→ dashboard`); inactive items use `Gray 500` and darken smoothly to `Ink` on hover. No chunky filled sidebar pills.
  - **Sidebar Footer:** Compact `Theme` toggle cycling `SYSTEM` / `LIGHT` / `DARK` in `10px` uppercase `Geist Mono`, plus offline indicator (`● OFFLINE LOCAL DB` in `9px` `Geist Mono`, `Gray 400`).
- **Content Host Panel:** Docked `Fill`, `Padding(24, 24, 24, 24)` (`1.5rem`), hosting the active `UserControl` view without nested box borders.

### 6.2 Five Primary Views Mapping

| View | Page Title (`Geist Pixel`, lowercase) | Numbered Sections (`01 — ...` in `Gray 400`) | Layout & Signature Details |
| :--- | :--- | :--- | :--- |
| **`DashboardView`** | `dashboard` | `01 — overview` · `02 — upcoming deadlines` · `03 — overdue invoices` | Top-right soft radial-faded halftone dot accent (`9px` grid, 1 per view). `01 — overview` renders a **4-cell hairline-divided stat row** (Active Projects, Pending Deliverables, Total Unpaid Balance, Overdue Invoices) separated by `1px` `Gray 200` vertical/horizontal rules. Top-right quick-add inline mono actions (`+ client →`, `+ project →`, `+ invoice →`). Clicking any KPI cell drills down directly into the filtered target view. |
| **`ClientsView`** | `clients` | `01 — directory` · `02 — client detail` *(optional drawer)* | Minimal `6px`-radius `Geist Mono` (`13px`) live-search input (`Gray 50` fill, `Gray 200` border) + `show archived` toggle + single inverted `new client` primary button (`Ink` fill, `Background` text). Full-width hairline `DataGridView` listing client name, company, email, active projects, and status pill (`ACTIVE` / `ARCHIVED`). |
| **`ProjectsView`** | `projects` | `01 — active work` · `02 — deliverables` · `03 — revision log` | Status filter pills (`ALL`, `LEAD`, `IN PROGRESS`, `FOR REVIEW`, `COMPLETED`, `ARCHIVED`). Split workspace or master-detail layout separated by a `1px` `Gray 200` hairline. Deliverables render as crisp hairline checklist rows (`Geist` `15px`, strike-through + `Gray 400` when completed). Revision tracker shows `RevisionsUsed / MaxRevisions` in `Geist Pixel` / `Geist Mono` beside `+1 revision` button; exceeding `MaxRevisions` flips the badge to an **inverted `Ink` pill** (`! LIMIT EXCEEDED`) with a pulsing `1.8s` status dot. |
| **`InvoicesView`** | `invoices` | `01 — ledger` · `02 — payments & export` | Status filter pills (`ALL`, `DRAFT`, `UNPAID`, `PARTIAL`, `PAID`, `OVERDUE`, `VOID`). Hairline `DataGridView` with `INV-YYYY-NNN` and monetary columns right-aligned in `Geist Mono`. Row actions include `log payment →` and `export pdf ↗`. Single inverted primary CTA (`new invoice`). |
| **`SettingsView`** | `settings` | `01 — studio profile` · `02 — appearance` · `03 — local database` | Constrained to the narrow **`42rem` (`672px`)** editorial measure for calm readability. Studio Logo thumbnail (`~10px` radius, `Gray 200` border) with `choose logo →` action; minimal `6px` mono inputs for Studio Name, Owner Name, Contact Info, Currency Symbol, and Payment Instructions; Theme selector (`SYSTEM` / `LIGHT` / `DARK`); Local DB path readout in `Geist Mono` (`%LocalAppData%\StudioBench\studio.db`) + `backup database ↗` / `restore database →` actions. |

### 6.3 Reusable WinForms Component Specifications

#### A. KPI Cards & Hairline Stat Row (`DashboardView`)
- **Structure:** Four equal-width cells arranged inside a `TableLayoutPanel` bounded by top and bottom `1px` `Gray 200` hairlines, with `1px` `Gray 200` vertical dividers between cells (`Padding = 20px` per cell, zero exterior gap).
- **Cell Anatomy:**
  1. Top micro-label: `9–10px` uppercase `Geist Mono`, `+1px` tracking, `Gray 400` (e.g., `ACTIVE PROJECTS`, `UNPAID BALANCE`).
  2. Center hero stat: `28–36px` `Geist Pixel (Square)` (falling back to `Geist Mono`), `Ink`, tabular alignment (e.g., `07`, `₱48,500.00`).
  3. Bottom meta caption: `11px` `Geist Mono`, `Gray 500` with hover arrow (`view all →`), or a pulsing status dot + inverted micro-badge on `OVERDUE INVOICES` when count `> 0`.
- **Standalone Cards (when used outside the stat row):** `12px` or `16px` rounded border (`1px` `Gray 200`), `Background` or `Gray 50` fill, `20px` padding, optional `5px` inset hairline border, soft ground-contact shadow in light mode.

#### B. `DataGridView` Styling Spec
Standard WinForms `DataGridView` defaults look dated unless explicitly stripped to hairline minimalism:
- `BorderStyle = BorderStyle.None`
- `BackgroundColor = palette.Background`
- `CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal`
- `ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single` *(or custom-painted bottom `1px` `Gray 200` rule only)*
- `GridColor = palette.Gray200`
- `EnableHeadersVisualStyles = false`
- `RowHeadersVisible = false`
- `SelectionMode = DataGridViewSelectionMode.FullRowSelect`
- **Header Cells:** `BackColor = palette.Background`, `ForeColor = palette.Gray400`, font `10px` uppercase `Geist Mono`, `Height = 36px`, bottom `1px` `Gray 200` hairline.
- **Data Rows:** `Height = 44px`, `BackColor = palette.Background`, `ForeColor = palette.Ink`, font `15px` `Geist` (`13px` `Geist Mono` for IDs, dates, revision ratios, and right-aligned currency columns). Subtle `Gray 50` fill on row hover; `Gray 100` fill with `Ink` text on selected row (keeping row data readable without heavy Windows blue highlights).
- **Scrollbars:** Where custom-scrolled containers are used, target the `6px` slim trackless scrollbar with a rounded `Gray 300` thumb; where native WinForms scrollbars are retained inside `DataGridView`, enable dark-mode Win32 scrollbars (`SetWindowTheme` / `DwmSetWindowAttribute`) so dark theme scrollbars match the monochrome palette.

#### C. Forms, Inputs & Modals
- **Minimal Text Inputs:** `Gray 50` fill, `1px` `Gray 200` border (`Gray 300` or `Ink` on focus), `6px` corner radius (via host panel wrapping a borderless `TextBox` with `8px` internal padding), `13px` `Geist Mono` text, `Gray 400` placeholder text.
- **Invisible / Composed Inputs:** Transparent borderless `Geist Mono` input inside composed toolbars (e.g., quick deliverable inline entry or live search strip) with only a bottom `1px` `Gray 200` hairline.
- **Modals (Add/Edit Client, New Project, Invoice Builder, Log Payment):**
  - Host a translucent full-window owner dim layer (`Ink` at `30%` alpha) behind the centered modal `Form` (`FormBorderStyle.None`, `StartPosition.CenterParent`).
  - Centered modal panel: `16px` rounded border (`1px` `Gray 200`), `28px` (`1.75rem`) padding, `~384px` (`24rem`) width for compact forms (e.g., Log Payment, Add Client) and `560–680px` for multi-line-item Invoice Builder.
  - Header: lowercase `Geist Pixel` or `Geist` `Heading2` title + `×` close trigger in `Gray 500 → Ink`.
  - Keyboard Accessibility: Bind `CancelButton` to close on `Escape` and `AcceptButton` to submit on `Enter` (except inside multiline `Notes` / `PaymentInstructions` fields).

#### D. `ErrorProvider` & Inline Validation
- Never display raw exception messages or technical stack traces to the user (per [[Docs/prd|prd.md]] & [[Docs/backend_architecture|backend_architecture.md]]).
- **Inline Validation Recipe:**
  1. Highlight the offending input wrapper border from `Gray 200` to `Ink` (`1px`).
  2. Display a compact inline validation message immediately below the field in `10px` uppercase `Geist Mono` (`Ink` or `Gray 500` prefixed with `! `, e.g., `! AMOUNT EXCEEDS REMAINING BALANCE`).
  3. Configure WinForms `ErrorProvider` with a custom crisp `16 × 16` monochrome `!` badge icon (`Ink` circle with `Background` exclamation mark, `BlinkStyle = ErrorBlinkStyle.NeverBlink`) so existing `ErrorProvider` bindings stay 100% intact and accessible via tooltips without breaking monochrome aesthetics.

#### E. Status Badges & Pills
All pills share the upstream geometry: **fully rounded capsule (`Height / 2`), `9px` uppercase `Geist Mono`, `+1px` tracking, tight padding (`2px` vertical, `8px` horizontal)**.

| Domain | Status / State | Visual Variant | Fill | Border | Text | Accent Detail |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- |
| **Clients** | `Active` | Standard Pill | `Background` | `1px Gray 300` | `Ink` | Leading `●` dot (`Ink`) |
| **Clients** | `Archived` | Muted Pill | `Gray 50` | `1px Gray 200` | `Gray 400` | — |
| **Projects** | `Lead` | Subtle Pill | `Background` | `1px Gray 200` | `Gray 500` | — |
| **Projects** | `InProgress` | Active Pill | `Gray 50` | `1px Gray 300` | `Ink` | Leading `●` dot (`Ink`) |
| **Projects** | `ForReview` | Hairline Pill | `Background` | `1px Ink` | `Ink` | Leading `◐` marker |
| **Projects** | `Completed` | Muted Pill | `Gray 100` | `1px Gray 200` | `Gray 500` | Leading `✓` marker |
| **Projects** | `Archived` | Faint Pill | `Background` | `1px Gray 200` | `Gray 400` | — |
| **Revisions** | `Used <= Max` | Mono Counter | `Gray 50` | `1px Gray 200` | `Gray 500` | `2 / 3 REV` |
| **Revisions** | `Used > Max` | **Inverted Loud Pill** | `Ink` | None | `Background` | Pulsing `1.8s` dot + `! 4 / 3 LIMIT` |
| **Invoices** | `Draft` | Faint Pill | `Background` | `1px Gray 200` | `Gray 400` | — |
| **Invoices** | `Unpaid` | Standard Pill | `Background` | `1px Gray 300` | `Ink` | — |
| **Invoices** | `Partial` | Hairline Pill | `Gray 50` | `1px Ink` | `Ink` | `PARTIAL` |
| **Invoices** | `Paid` | Settled Pill | `Gray 100` | `1px Gray 200` | `Gray 500` | `✓ PAID` |
| **Invoices** | `Overdue` | **Inverted Loud Pill** | `Ink` | None | `Background` | Pulsing `1.8s` dot + `! OVERDUE` |
| **Invoices** | `Void` | Struck Muted Pill | `Background` | `1px Gray 200` | `Gray 400` | Struck-through mono label |

---

## 7. QuestPDF A4 Branded Invoice Template Specification

StudioBench exports invoices as **A4 (`210 × 297 mm`)** documents via `QuestPDF` (`StudioBench.Services.Pdf`). Exported PDFs always render in the **Light Theme** palette for crisp screen reading and economical, high-contrast black-and-white printing.

### 7.1 Print Color Tokens
- **Paper Background:** `#ffffff`
- **Primary Ink:** `#0a0a0a` (totals, invoice title, line item descriptions, inverted status badge)
- **Secondary Text:** `#737373` (`Gray 500` — contact details, payment notes, secondary metadata)
- **Micro-Labels & Section Markers:** `#a3a3a3` (`Gray 400` — `01 — bill to`, table headers)
- **Hairline Rules:** `0.75pt–1pt` `#e9e9e9` (`Gray 200`), with `1pt` `#d4d4d4` (`Gray 300`) for outer pill strokes
- **Subtle Summary Fill:** `#fafafa` (`Gray 50`) for the bottom totals panel

### 7.2 Page Geometry & Font Mapping
- **Page Size & Margins:** `PageSizes.A4`, outer margins `18mm` (`~51pt`) left/right and `16mm` (`~45pt`) top/bottom.
- **Registered Offline Fonts:** `Geist` (UI/body `9.5–10pt`), `Geist Mono` (micro-labels `7.5–8pt` uppercase `+0.75pt` tracking; tabular numbers & invoice number `9–10pt`), `Geist Pixel` (Square) (optional lowercase `"invoice"` masthead `24–28pt` & numbered section labels `01 —`, `02 —`, `03 —`; falls back to `Geist Mono` uppercase if unavailable), `Source Serif 4` (optional for long narrative payment terms).

### 7.3 A4 Invoice Structural Blueprint

```text
┌─────────────────────────────────────────────────────────────────────────┐
│ [Logo 10px r]  studio name (lowercase Geist 600)    [░░░ halftone ░░░] │
│                owner · email · phone (Gray 500)      invoice (Pixel)    │
│                                                      INV-2026-001       │
│                                                      [ UNPAID ]         │
├────────────────────────────────────┬────────────────────────────────────┤  1px Gray 200
│ 01 — bill to                       │ 02 — details                       │
│ Client Full Name (Ink)             │ ISSUE DATE      2026-12-02         │
│ Company Name (Gray 500)            │ DUE DATE        2026-12-16         │
│ client@email.com · phone           │ PROJECT         Brand Refresh      │
├────────────────────────────────────┴────────────────────────────────────┤  1px Gray 200
│ 03 — line items                                                         │
│ DESCRIPTION                          QTY     UNIT PRICE      LINE TOTAL │  8pt UPPER MONO
├─────────────────────────────────────────────────────────────────────────┤  1px Gray 200
│ Brand Identity System                 1       25,000.00       25,000.00 │  Geist + Mono
├─────────────────────────────────────────────────────────────────────────┤  1px Gray 200
│ Print Collateral Pack                 2        5,000.00       10,000.00 │
├─────────────────────────────────────────────────────────────────────────┤  1px Gray 200
│                                            ┌───────────────────────────┐│
│ 04 — payment instructions                  │ SUBTOTAL        35,000.00 ││  Gray 50 fill
│ Bank / GCash / Wise details                │ PAID            10,000.00 ││  1px Gray 200
│ rendered cleanly in Geist / Mono           ├───────────────────────────┤│
│                                            │ BALANCE DUE     25,000.00 ││  Ink bold Mono
│                                            └───────────────────────────┘│
├─────────────────────────────────────────────────────────────────────────┤  1px Gray 200
│ GENERATED OFFLINE BY STUDIOBENCH · CODEANASTASYA MINIMAL     PAGE 1 / 1 │  7.5pt Gray 400
└─────────────────────────────────────────────────────────────────────────┘
```

### 7.4 QuestPDF Implementation Guardrails
- **Missing Logo Resilience:** If `StudioProfile.LogoPath` is empty or the file does not exist on disk, omit the image container cleanly and align the studio wordmark flush-left (zero exceptions, per [[Docs/trd|trd.md]]).
- **Halftone Header Accent:** Optional subtle SVG/Canvas `9px`-cell dot matrix in the top-right corner faded linearly to `#ffffff` — strictly monochrome and restrained.
- **Exact Financial Precision:** Format every monetary value from C# `decimal` (`MidpointRounding.AwayFromZero`, 2 decimal places) with `StudioProfile.CurrencySymbol` prefix and right-aligned `Geist Mono` digits so decimal points stack vertically.
- **Multi-Page Pagination:** Repeat the `03 — line items` table header automatically across pages and keep the `04 — payment instructions` + totals block together via `ShowEntire()` where possible.

---

## 8. Implementation Order & Quality Bar

### 8.1 7-Step Styling Sequence (Adapted from `SKILL.md`)
When implementing or refining any StudioBench view, execute in this exact order:
1. **Collapse the palette** to `CodeAnastasyaPalette` (zero accent hues, zero default Windows blue highlights).
2. **Load and bind the four font roles** (`Geist`, `Geist Mono`, `Geist Pixel`, `Source Serif 4`) and convert metadata/headers into the `9–11px` uppercase `Geist Mono` micro-label register.
3. **Thin every border** to `1px` `Gray 200` hairlines and snap all radii to the `16 / 12 / 8 / 6 / pill` ladder.
4. **Apply soft low-alpha shadows** in light mode (border-first separation in dark mode).
5. **Verify Light, Dark, and System theme swapping** across every form, grid, and modal without restarting the app.
6. **Add restrained status motion** (`1.8s` pulsing dots on alerts, crisp `200ms` transitions) gated behind Windows reduced-motion settings.
7. **Finish with at most one halftone accent** (`DashboardView` header and/or QuestPDF invoice header). Stop before it gets busy: *if a screen feels calm and spacious, that is correct.*

### 8.2 Accessibility & Quality Verification Checklist
- [ ] **Contrast Floor:** No readable text uses a shade fainter than `Gray 400` (`#a3a3a3` light / `#8a8a92` dark).
- [ ] **Keyboard Escape Routes:** Every modal dialog closes on `Escape` and maintains logical `TabIndex` order.
- [ ] **DPI & Resolution:** All 5 views render without clipping or overlapping controls at `1280 × 720` (100%, 125%, and 150% DPI scaling).
- [ ] **Offline Font Fallback:** Removing/renaming bundled `.ttf` files degrades cleanly to `Segoe UI` / `Cascadia Mono` / `Consolas` / `Georgia` (and `Geist Pixel` degrades strictly to uppercase `Geist Mono`).
- [ ] **Reduced Motion:** Disabling Windows UI animations disables pulsing dots and fades while keeping all alert states (`! OVERDUE`, `! LIMIT EXCEEDED`) immediately legible.
- [ ] **Single Focal Emphasis:** No view contains more than one inverted `Ink` primary action / loud badge competing for attention.

---

## Related Documents

- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Product & Architecture:** [[offline_freelancer_workspace_proposal|Project Proposal]] · [[Docs/prd|PRD]] · [[Docs/trd|TRD]] · [[Docs/app_flow|Application Flow]] · [[Docs/backend_architecture|Backend Architecture]] · [[Docs/mvp_delivery_scope|MVP Delivery Scope]] · [[Docs/mvp_implementation_plan|MVP Implementation Plan]]
- **Contract Packs:** [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]] · [[Contracts/Stage 2/contracts_stage_2|Stage 2 Contracts]] · [[Contracts/Stage 3/contracts_stage_3|Stage 3 Contracts]] · [[Contracts/Stage 4/contracts_stage_4|Stage 4 Contracts]]
