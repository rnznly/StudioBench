# Third-Party Notices & Attributions

**StudioBench** incorporates or draws inspiration from the following open-source projects, libraries, typefaces, and tooling:

## 1. Design System Inspiration
- **`bryllim/bryl-minimal-design`**
  - Source: <https://github.com/bryllim/bryl-minimal-design>
  - License: MIT License (Copyright © 2026 Bryl Lim)
  - Usage: Monochrome palette tokens, hairline framing discipline, four-font typography hierarchy, and minimal layout principles adapted into [`Docs/CodeAnastasyaMinimal.md`](Docs/CodeAnastasyaMinimal.md).

## 2. Active .NET Application Dependencies (`src/StudioBench/StudioBench.csproj` — `P2A` / `v1.0.0`)
- **`Microsoft.Data.Sqlite`** (`8.0.11`)
  - Source: <https://github.com/dotnet/efcore>
  - License: MIT License (<https://licenses.nuget.org/MIT>)
  - Usage: Embedded SQLite database access (`Data/schema.sql`, parameterized SQL, and online database backup).
- **`QuestPDF`** (`2024.10.4`)
  - Source: <https://github.com/QuestPDF/QuestPDF>
  - License: QuestPDF Community License (<https://www.questpdf.com/license/>)
  - Usage: Code-first generation of Light-theme A4 monochrome studio-branded PDF invoices.

## 3. Active .NET Test Dependencies (`tests/StudioBench.Tests/StudioBench.Tests.csproj` — `P2A` / `v1.0.0`)
- **`Microsoft.NET.Test.Sdk`** (`17.12.0`)
  - Source: <https://github.com/microsoft/vstest>
  - License: MIT License (<https://licenses.nuget.org/MIT>)
  - Usage: MSBuild test host and runner integration for `StudioBench.Tests`.
- **`xunit`** (`2.9.3`) & **`xunit.runner.visualstudio`** (`2.8.2`)
  - Source: <https://github.com/xunit/xunit>
  - License: Apache License 2.0 (<https://www.apache.org/licenses/LICENSE-2.0>)
  - Usage: Unit, integration, contract, and boundary-value test execution via `dotnet test`.

## 4. Openly Licensed Typefaces (Offline Bundled in `Assets/Fonts/`)
- **`Geist`**, **`Geist Mono`**, and **`Geist Pixel`** (Vercel)
  - Source: <https://github.com/vercel/geist-font>
  - License: SIL Open Font License 1.1 (OFL-1.1)
  - Usage: Primary UI body, technical/monospace metadata, and pixel-display section headers.
- **`Source Serif 4`** (Adobe)
  - Source: <https://github.com/adobe-fonts/source-serif>
  - License: SIL Open Font License 1.1 (OFL-1.1)
  - Usage: Long-form editorial and proposal/invoice prose where specified in [`Docs/CodeAnastasyaMinimal.md`](Docs/CodeAnastasyaMinimal.md).

## 5. Planned Packaging Tooling (`Phase 4`)
- **`Inno Setup 6.x`**
  - Source: <https://jrsoftware.org/isinfo.php>
  - License: Inno Setup License (<https://jrsoftware.org/files/is/license.txt>)
  - Usage: Single-click Windows installer packaging (`StudioBench-Setup-v1.0.0.exe`).
