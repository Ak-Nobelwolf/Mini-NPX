# 🧬 Mini NPX – Assay Data Analytics Desktop App

![.NET](https://img.shields.io/badge/.NET-10-blueviolet?logo=dotnet&logoColor=white)
![Avalonia](https://img.shields.io/badge/Avalonia-UI%2012-9B4FBE?logo=avaloniaui&logoColor=white)
![EF Core](https://img.shields.io/badge/EF%20Core-10-512BD4?logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC2927?logo=microsoftsqlserver&logoColor=white)
![xUnit](https://img.shields.io/badge/tests-xUnit%2044%2F44-brightgreen?logo=xunit&logoColor=white)
![License](https://img.shields.io/badge/license-MIT-blue)

<p align="center">
<b>From raw CSV to decision-ready assay data — imported, validated, normalized and QC-scored.</b><br/>
<i>A cross-platform desktop analytics application built with C#/.NET and Avalonia UI.</i>
</p>

---

## 📖 About the Project

Laboratory scientists reviewing immunoassay run data currently juggle spreadsheets,
ad-hoc scripts and disconnected tools to answer one question:

> **"Can this run be trusted?"**

Mini NPX combines the whole pipeline into **one desktop application**: it imports raw
assay CSV data, applies row-level validation rules, performs educational log-scale
normalization, evaluates a Westgard-style QC ruleset, stores everything in SQL Server
and exports analysis-ready results.

---

## 🎯 Problem Statement

Manual assay review is fragmented and error-prone. Reviewers must separately check:

* Missing or malformed fields
* Non-numeric and out-of-range control values
* Duplicate sample/protein combinations
* Control drift against reference values
* Abnormal NPX-like values per measurement
* Warning clustering within a sample

Mini NPX automates all of these checks into a single, explainable workflow with a
clear run lifecycle: `Imported → Validated → Processed → Completed / QcFailed`.

---

## 🌍 Real-world Impact

Mini NPX is useful for:

* 🔬 Lab scientists reviewing assay runs
* ✅ QA reviewers auditing validation and QC evidence
* 👩‍🏫 Trainers and students learning proteomics data workflows
* 🧪 Teams prototyping data pipelines before production LIMS integration

Instead of juggling spreadsheets and scripts, users get one auditable workflow
within seconds.

---

## 📸 Application Screenshots

### Dashboard & Import

<table>
<tr>
<td><img src="screenshots/dashboard.png" alt="Dashboard" width="420"/><br/><sub><b>Dashboard</b> — recent runs and status counts</sub></td>
<td><img src="screenshots/import.png" alt="Import Run" width="420"/><br/><sub><b>Import Run</b> — file picker or drag &amp; drop</sub></td>
</tr>
</table>

### Validation & Processing

<table>
<tr>
<td><img src="screenshots/processing.png" alt="Validation results" width="420"/><br/><sub><b>Validation results</b> — row-level checks before import</sub></td>
<td><img src="screenshots/run-summary.png" alt="Run summary" width="420"/><br/><sub><b>Run summary</b> — samples, proteins, PASS/WARN/FAIL</sub></td>
</tr>
</table>

### Analysis & Settings

<table>
<tr>
<td><img src="screenshots/results-explorer.png" alt="Results Explorer" width="420"/><br/><sub><b>Results Explorer</b> — measurements with filters</sub></td>
<td><img src="screenshots/qc-review.png" alt="QC Review" width="420"/><br/><sub><b>QC Review</b> — Westgard findings (empty = run passed all rules)</sub></td>
</tr>
<tr>
<td><img src="screenshots/settings.png" alt="Settings" width="420"/><br/><sub><b>Settings</b> — QC ruleset and export folder</sub></td>
</tr>
</table>

---

# ✨ Key Features

* 📄 CSV import with row-level validation (`VAL-001..003`, `QC-005` duplicate detection)
* 🔄 Run lifecycle: `Imported → Validated → Processed → QcFailed / Completed`
* 🧮 Educational normalization to a log2-scale NPX-like value
* 🧪 Configurable QC ruleset (`QC-001..004`) loaded from `data/config/qc-rules.json`
* 🗄 SQL Server persistence via EF Core (runs, samples, assays, measurements, QC results, events)
* 🔍 Results Explorer and QC Review screens with sample/protein/status filters
* 📤 CSV export of processed measurements and QC findings
* 🗑 Delete a run (with confirmation) from the Dashboard — cascades to all child rows in one transaction
* 🖱 Drag & drop a CSV onto the Import screen as an alternative to the file picker
* ☀️ Light theme UI with accessible contrast (WCAG AA) across all screens
* 📋 Structured JSONL logging with RunId/Step/Status/DurationMs
* ✅ 44 automated tests across domain, application and SQL Server integration suites

---

# 🔄 How It Works

1. User picks (or drags) a run CSV onto the **Import** screen.
2. The parser reads rows and validates structure, types and duplicates.
3. Accepted rows are stored; the run enters the **Validated** state.
4. Processing normalizes every measurement:
   `NPX = log2(RawValue / mean control)` *(educational formula)*.
5. The QC engine evaluates the configured ruleset against normalized values.
6. Findings are persisted; the run ends as **Completed** or **QcFailed**.
7. Results can be explored, filtered, reviewed and exported to CSV.

---

# 📊 Validation & QC Rules

| Code    | Stage      | Severity | Check                                                        |
| ------- | ---------- | -------- | ------------------------------------------------------------ |
| VAL-001 | Import     | Error    | Required field missing / malformed CSV header or row          |
| VAL-002 | Import     | Error    | Numeric field contains a non-numeric value                    |
| VAL-003 | Import     | Error    | Control value is not greater than zero                        |
| QC-005  | Import     | Error    | Duplicate sample + protein combination within the run         |
| QC-001  | Processing | Warning  | Extension control deviates from reference (\|log2 ratio\| > T) |
| QC-002  | Processing | Warning  | Plate control deviates from reference (\|log2 ratio\| > T)     |
| QC-003  | Processing | Warning  | Educational NPX outside acceptable range (\|value\| > T)       |
| QC-004  | Processing | Warning  | Warned-measurement share of a sample exceeds threshold        |

Rule thresholds and enable flags live in [`data/config/qc-rules.json`](data/config/qc-rules.json).

---

## 🏗️ Solution Architecture

```mermaid
flowchart TD
    U[User] --> W[MiniNpx.App<br/>Avalonia Views + MVVM]
    F[Run CSV] --> P[CSV Importer]
    P --> A[MiniNpx.Application<br/>Use Cases · Validators · QC Engine]
    W --> A
    A --> I[MiniNpx.Infrastructure<br/>Repositories · EF Core]
    I --> DB[(SQL Server)]
    D[MiniNpx.Domain<br/>Entities · Status Rules] -.-> A
    D -.-> I
```

Dependency flow: `App → Application ← Infrastructure`. The UI talks only to
application-layer interfaces; MVVM keeps business logic out of code-behind.

| Layer         | Component              | Technology                  | Purpose                                      |
| ------------- | ---------------------- | --------------------------- | -------------------------------------------- |
| **Domain**    | Entities & enums       | Plain C#                    | Runs, samples, measurements, QC results       |
|               | Status machine         | Pure rules                  | Legal lifecycle transitions                   |
| **App layer** | Use cases              | C# services                 | Import, validate, process orchestration       |
|               | Validators             | Pure functions              | VAL/QC-005 rule checks                        |
|               | Normalization + QC     | Pure services               | Log2 NPX + Westgard-style evaluation          |
| **Infra**     | Repositories           | EF Core                     | Persistence with explicit transactions        |
|               | CSV import/export      | Custom parser               | Streaming-friendly, culture-invariant         |
|               | Migrations             | EF Core                     | Schema creation and updates                   |
| **UI**        | Views + ViewModels     | Avalonia 12 + CommunityToolkit.Mvvm | Light-theme desktop UX, drag & drop   |
|               | Logging                | JSONL file sink             | Structured audit trail                        |

---

# ⚙️ Technology Stack

## 🖥 Desktop UI

* Avalonia UI 12
* CommunityToolkit.Mvvm
* Fluent theme, light variant

## 🌐 Backend / Data

* .NET 10 / C#
* EF Core 10
* SQL Server 2022 (works with LocalDB)

## 🧪 Quality

* xUnit
* SQL Server integration tests

---

## 🔄 End-to-End Pipeline

```mermaid
flowchart LR
    A["Run CSV"] --> B["Parse"]
    B --> C{"Validate<br/>VAL-001..003 · QC-005"}
    C -- errors --> X["Rejected rows<br/>+ issue list"]
    C -- ok --> D["Validated"]
    D --> E["Normalize<br/>log2 NPX"]
    E --> F["QC Evaluate<br/>QC-001..004"]
    F --> G{"Findings?"}
    G -- fail --> H["QcFailed"]
    G -- pass/warn --> I["Completed"]
    I --> J["Results Explorer<br/>QC Review · CSV Export"]
```

---

## 📂 Project Structure

```text
MiniNpx/
│
├── src/
│   ├── MiniNpx.Domain            # entities, enums, status transition rules (no dependencies)
│   ├── MiniNpx.Application       # DTOs, interfaces, pure services, use cases
│   ├── MiniNpx.Infrastructure    # EF Core migrations, repositories, CSV import/export
│   └── MiniNpx.App               # Avalonia UI: views, view-models, DI composition root
├── tests/
│   ├── MiniNpx.Domain.Tests
│   ├── MiniNpx.Application.Tests
│   └── MiniNpx.Infrastructure.Tests   # includes live SQL Server integration tests
├── data/
│   ├── config/qc-rules.json           # configurable QC thresholds
│   ├── sample/sample_run.csv          # demo input
│   └── test-fixtures/                 # invalid CSVs used by tests
├── screenshots/                       # README screenshots
├── .config/                           # dotnet local tool manifest (EF CLI)
└── MiniNpx.sln / LICENSE / README.md
```

---

# 💻 Local Setup

1. Install the .NET 10 SDK.
2. Install SQL Server 2022 (any edition) locally with Windows Authentication.
3. Create the database (migrations apply automatically on first integration test run;
   or run `dotnet ef database update --project src/MiniNpx.Infrastructure`).
4. Connection string used by the app:
   `Server=localhost;Database=MiniNpx;Trusted_Connection=True;TrustServerCertificate=True`.
5. Build and run:

```
dotnet build MiniNpx.sln
dotnet run --project src/MiniNpx.App
```

### Demo walkthrough (5 minutes)

1. Open **Dashboard** — recent runs and status counts.
2. Click **Import Run**, select `data/sample/sample_run.csv`, review the preview.
3. Click **Validate & Import** → validation results → **Continue Processing**.
4. Watch the progress screen, then the **Run Summary** counts.
5. Open **Results Explorer** / **QC Review**, try the filters.
6. Export a processed run to a folder — two CSVs are written.

---

# 🧪 Testing

```
dotnet test MiniNpx.sln
```

Current result: **44/44 passing**
(Domain 8, Application 24, Infrastructure 12 — including live SQL Server
integration tests that require a reachable local instance.)

---

# 📋 Logging

Structured entries land next to the executable in `logs/mininpx-YYYYMMDD.log.jsonl`.
Each line is one JSON object: timestamp, level, category, message plus template
properties (RunId, Step, Status, RowCount, DurationMs, ...). Unexpected UI exceptions
are logged and surfaced in a friendly dialog; no credentials or personal data are logged.

---

# 🚀 Future Enhancements

* Multi-run trend analytics across historical imports
* PDF report export alongside CSV
* In-app QC ruleset editor
* Dark theme option
* MSIX installer / self-contained publish
* Localization

---

# 📄 License

This project is an independent educational project inspired by publicly described
scientific-data-processing workflows. It does not use proprietary Olink code, data,
schemas, branding or production algorithms. Released under the [MIT License](LICENSE).
