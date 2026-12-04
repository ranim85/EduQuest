<div align="center">

# 🏝️ EduQuest Island

### Learn by exploring. A 3D educational adventure for children, with a real learning engine underneath.

**Maths · Reading · Logic · Science** · for children aged **6 to 10** (adjustable from 4 to 12) · **French · English · العربية**

[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![C# 14](https://img.shields.io/badge/C%23-14-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![Blazor WebAssembly](https://img.shields.io/badge/Blazor-WebAssembly-512BD4?logo=blazor&logoColor=white)](https://dotnet.microsoft.com/apps/aspnet/web-apps/blazor)
[![EF Core 10](https://img.shields.io/badge/EF%20Core-10-6DB33F)](https://learn.microsoft.com/ef/core/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-4169E1?logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![SignalR](https://img.shields.io/badge/SignalR-real--time-0078D4)](https://learn.microsoft.com/aspnet/core/signalr/)
[![OpenTelemetry](https://img.shields.io/badge/OpenTelemetry-Aspire-F5A800?logo=opentelemetry&logoColor=white)](https://opentelemetry.io/)
[![Three.js](https://img.shields.io/badge/Three.js-r170-000000?logo=threedotjs&logoColor=white)](https://threejs.org/)
[![Tests](https://img.shields.io/badge/tests-181%20passing-2EA44F)](#-quality--testing)
[![PWA](https://img.shields.io/badge/PWA-installable-5A0FC8?logo=pwa&logoColor=white)](#-install-as-an-app-pwa)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

<img src="docs/screenshots/island-plaza.png" alt="EduQuest Island: the central plaza of the 3D island" width="900" />

**[Quick start](#-quick-start)** · **[Screenshots](#-screenshots)** · **[Architecture](#%EF%B8%8F-architecture)** · **[Learning engine](#-the-learning-engine)** · **[API](#-rest-api)** · **[Authors](#-authors)**

</div>

---

## 📖 Table of contents

1. [About the project](#-about-the-project)
2. [Key figures](#-key-figures)
3. [Screenshots](#-screenshots)
4. [Features](#-features)
5. [Quick start](#-quick-start)
6. [Tech stack](#-tech-stack)
7. [Architecture](#%EF%B8%8F-architecture)
8. [The learning engine](#-the-learning-engine)
9. [Game design](#-game-design)
10. [Quality & testing](#-quality--testing)
11. [Observability](#-observability)
12. [Security & privacy](#-security--privacy)
13. [REST API](#-rest-api)
14. [Configuration](#%EF%B8%8F-configuration)
15. [Extending the game](#-extending-the-game)
16. [Solution structure](#-solution-structure)
17. [Troubleshooting](#%EF%B8%8F-troubleshooting)
18. [Roadmap](#%EF%B8%8F-roadmap)
19. [Authors](#-authors)
20. [License & credits](#-license--credits)

---

## 🎯 About the project

**EduQuest Island** is a full-stack .NET 10 application built for the validation of our **.NET module**. Children explore a 3D island, walk up to glowing crystals and solve short challenges. Every answer feeds a **learning engine** that tracks 33 skills, schedules reviews and adapts the difficulty to each child.

Most educational games stop at "points and badges". We wanted to show that a student project can be built like a real product:

- **For children:** a free-roaming 3D world, rewards that show up on their avatar, a friendly parrot that gives hints, and nothing that can frustrate them (adaptive difficulty, no public ranking).
- **For parents:** a protected dashboard that says *which skill* needs work, a live activity feed, screen-time limits, accessibility options and full control over their data.
- **For teachers:** classes, homework that appears inside the game, and a class report sorted by need.
- **For administrators:** a question bank with a form editor and CSV import, in three languages.
- **For engineers:** Clean Architecture, a rich domain model, executable architecture rules, mutation testing, OpenTelemetry, PostgreSQL, Docker and 11 Architecture Decision Records.

> 🎓 Academic project: .NET module validation. Authors: **Ranim Rtimi** and **Nour El Houda Louhichi**, Software Engineering students.

---

## 📊 Key figures

| | | | |
|:-:|:-:|:-:|:-:|
| 🗺️ **5** themed zones · **25** stations | 🧠 **33** tracked skills | 🌍 **3** languages (with right-to-left Arabic) | 👥 **3** roles (parent, teacher, admin) |
| 🎁 **21** accessories · **19** trophies | ✅ **181** automated tests | 📐 **6** projects in Clean Architecture | 📝 **11** Architecture Decision Records |

---

## 📸 Screenshots

### The game

| Sign in | Who is playing today? |
|:-:|:-:|
| <img src="docs/screenshots/sign-in.png" alt="Sign-in page" width="440" /> | <img src="docs/screenshots/profiles.png" alt="Child profiles" width="440" /> |
| **Number Beach (maths)** | **Word Forest (reading)** |
| <img src="docs/screenshots/number-beach.png" alt="Number Beach" width="440" /> | <img src="docs/screenshots/word-forest.png" alt="Word Forest" width="440" /> |
| **Crystal Caves (logic)** | **Discovery Volcano (science)** |
| <img src="docs/screenshots/crystal-caves.png" alt="Crystal Caves" width="440" /> | <img src="docs/screenshots/discovery-volcano.png" alt="Discovery Volcano" width="440" /> |
| **A challenge (keyboard keys 1–4, read-aloud)** | **The parrot companion gives a guarded hint 🦜** |
| <img src="docs/screenshots/challenge.png" alt="A challenge question" width="440" /> | <img src="docs/screenshots/ai-hint.png" alt="A hint shown during a challenge" width="440" /> |
| **Island map with progress per zone** | **Duo mode: two children, one screen, each at their own level** |
| <img src="docs/screenshots/island-map.png" alt="Island map" width="440" /> | <img src="docs/screenshots/duo-mode.png" alt="Duo mode" width="440" /> |

### Families

| Add a child (age 4–12, language, colour) | Parental gate in front of every adult area |
|:-:|:-:|
| <img src="docs/screenshots/add-child.png" alt="Add a child" width="440" /> | <img src="docs/screenshots/parental-gate.png" alt="Parental gate" width="440" /> |

| Parent dashboard: skills, spaced reviews, live feed, settings | Account & personal data (GDPR export and erasure) |
|:-:|:-:|
| <img src="docs/screenshots/parent-dashboard.png" alt="Parent dashboard" height="520" /> | <img src="docs/screenshots/account-privacy.png" alt="Account and personal data" height="520" /> |

### Classroom

| Teacher area: class report, students, homework | A student's HUD: tips, keys, reviews and homework |
|:-:|:-:|
| <img src="docs/screenshots/teacher-area.png" alt="Teacher area" height="520" /> | <img src="docs/screenshots/student-homework-hud.png" alt="Student HUD with homework" width="520" /> |

### Administration

| Question bank (FR / EN / AR) | Question editor | CSV import with per-line report |
|:-:|:-:|:-:|
| <img src="docs/screenshots/question-bank.png" alt="Question bank" width="290" /> | <img src="docs/screenshots/question-editor.png" alt="Question editor" width="290" /> | <img src="docs/screenshots/csv-import.png" alt="CSV import" width="290" /> |

### Observability & quality

| Distributed traces (Aspire) | Business metrics (`eduquest.answers`, hints, coins…) | Structured logs |
|:-:|:-:|:-:|
| <img src="docs/screenshots/aspire-traces.png" alt="Aspire traces" width="290" /> | <img src="docs/screenshots/aspire-metrics.png" alt="Aspire metrics" width="290" /> | <img src="docs/screenshots/aspire-logs.png" alt="Aspire structured logs" width="290" /> |

<div align="center">
<img src="docs/screenshots/tests.png" alt="dotnet test: 181 passed, 0 failed" width="700" />
<br/><em><code>dotnet test</code>: 181 tests, 0 failures</em>
</div>

---

## ✨ Features

### 🧒 For children
- **Free-roaming 3D island** (third-person camera, walk, run, jump, minimap). Everything is procedural: terrain, palm trees, a talking tree, crystal caves, an erupting volcano, a castle, clouds and waves. There are no external 3D assets.
- **5 themed zones × 5 stations**: Number Beach (maths), Word Forest (reading & spelling), Crystal Caves (logic), Discovery Volcano (science) and Champions' Castle (mixed final, opened by the 4 crystal keys).
- **Server-generated challenges**: questions are always new and graded on the server.
- **A parrot companion 🦜**: one hint per question, from an AI model when configured, otherwise from vetted templates.
- **Read-aloud mode** (Web Speech API in French, English and Arabic) for pre-readers.
- **Gamification**: stars, coins, XP and levels, trophies, a daily chest with a streak bonus, hidden coins, a daily island tour and crystal keys.
- **Shop & wardrobe**: hats, back items, pets that follow you, outfits and particle trails, all visible on the 3D avatar.
- **Duo mode**: two children take turns on one device, each at their own level, with a shared team score.
- **Every device**: keyboard (WASD / ZQSD / arrows), mouse, touch joystick, and keyboard answers (1–4, H for a hint, Enter).

### 🧠 Learning engine
- **33 skills** (14 maths, 6 reading, 8 logic, 5 science). Every question is tagged with its skill.
- **Elo mastery per skill**, **Leitner spaced repetition** (1, 3, 7, 14, 30 days) and **interleaved practice**: details in [The learning engine](#-the-learning-engine).
- **Adaptive difficulty** on a 1–10 scale per subject: age baseline + parent adjustment + automatic offset.

### 👨‍👩‍👧 For parents
- A **parent account** (JWT) protecting up to 6 child profiles, and a **parental gate** in front of every adult area.
- **Dashboard**: level, stars, accuracy per subject, **skill map** (mastered / in progress / needs practice), **spaced-review queue**, hints used, recent challenges, streak and playtime.
- **Live feed** (SignalR): challenges, keys, trophies and limits appear as they happen.
- **Settings per child**: age, language, difficulty, **daily time limit**, avatar colour and **accessibility** (dyslexia-friendly font, high contrast, reduced motion, larger text).
- **Your data**: one-click JSON export and account deletion.

### 🍎 For teachers
- Up to **6 classes of 35 students**; students are created in batch from **first names only**.
- **Homework** (subject, number of challenges, due date) shown in the child's in-game HUD with live progress.
- **Class report** sorted by need: accuracy, skills to work on, homework progress, last activity.
- One-tap ▶ play for class tablets, and a live class feed.

### 🗂️ For administrators
- **Question bank** with search, filters, paging and a form editor.
- **CSV import** (UTF-8, `;` or `,`, up to 1000 rows) validated line by line; curated questions are mixed into about 20 % of challenge slots.

### 🌍 Languages & accessibility
- Full **French / English / Arabic** interface and content. Arabic switches the whole document to **right-to-left**, while maths visuals stay left-to-right.
- Dyslexia-friendly font (Lexend), high contrast, reduced motion (also in the 3D world), larger text, focus rings and ARIA live regions.

---

## 🚀 Quick start

### Prerequisites

| Tool | Version | Needed for |
|---|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | **10.0 or later** (`global.json` rolls forward to newer SDKs) | Running and testing |
| A browser with WebGL | Chrome, Edge, Firefox or Safari | The 3D island |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | *optional* | PostgreSQL + Aspire dashboard |
| [Git](https://git-scm.com/) | any | Cloning |

Check your SDK with `dotnet --list-sdks`.

### Option 1: run locally (SQLite, zero setup)

```bash
git clone <repository-url> EduQuest
cd EduQuest
dotnet restore
dotnet run --project src/EduQuest.Api --launch-profile http
```

Open **http://localhost:5180**. The API also serves the Blazor client, so there is only one process. On first start the SQLite database `eduquest.db` is created and demo data is seeded.

| URL | What |
|---|---|
| http://localhost:5180 | The game |
| http://localhost:5180/swagger | Swagger UI (OpenAPI at `/openapi/v1.json`) |
| http://localhost:5180/health | Readiness (database reachable) |
| `src/EduQuest.Api/EduQuest.Api.http` | Ready-made HTTP requests (Visual Studio, Rider, VS Code) |

> You can also open `EduQuest.sln` in Visual Studio 2026 or JetBrains Rider, set **EduQuest.Api** as the startup project and press **F5**.

### Demo accounts

| Role | E-mail | Password | What you get |
|---|---|---|---|
| 👨‍👩‍👧 Parent | `demo@eduquest.local` | `Demo1234!` | **Lina** (6, French, beginner) and **Adam** (9, English, advanced, with skills and reviews) |
| 🍎 Teacher | `prof@eduquest.local` | `Prof1234!` | Class "CE2 — Les Explorateurs", 6 students, 2 homework assignments |
| 🗂️ Admin | `admin@eduquest.local` | `Admin1234!` | Question bank with FR / EN / AR samples |

The home page has **"Try the demo family"** and **"Try the teacher account"** buttons. The parental gate asks for a multiplication such as `13 × 6`: type the result.

### Option 2: full stack with Docker (PostgreSQL + Aspire dashboard)

```bash
docker compose up --build
```

| URL | Service |
|---|---|
| http://localhost:8080 | EduQuest on **PostgreSQL** |
| http://localhost:18888 | **.NET Aspire dashboard**: traces, metrics and logs |
| `localhost:5432` | PostgreSQL (`eduquest` / `eduquest`) |

Stop with `docker compose down` (add `-v` to delete the database). **Change `Jwt__Key`** in `docker-compose.yml` before any real deployment.

### Run the tests

```bash
dotnet test                                     # unit, integration and architecture tests (181)
dotnet test tests/EduQuest.ArchitectureTests    # only the architecture rules
dotnet test --collect:"XPlat Code Coverage"     # with coverage
dotnet tool restore && dotnet stryker           # mutation testing (HTML report in StrykerOutput/)
```

### Optional: enable the AI companion

Hints work offline out of the box. To use a language model (OpenAI, Azure OpenAI, Mistral, or a local Ollama with an OpenAI-compatible endpoint):

```bash
dotnet user-secrets --project src/EduQuest.Api set "Ai:Enabled" "true"
dotnet user-secrets --project src/EduQuest.Api set "Ai:ApiKey" "<your-key>"
# optional: Ai:Endpoint and Ai:Model
```

### 📱 Install as an app (PWA)

Publish the app (`dotnet publish src/EduQuest.Api -c Release`) and open it in Chrome or Edge (install icon in the address bar) or Safari on iPad (Share → *Add to Home Screen*). The service worker is only active in published builds, so development always loads fresh code.

### Reset the data

Stop the app and delete `src/EduQuest.Api/eduquest.db` (or run `docker compose down -v`). It is recreated with the demo data on the next start.

---

## 🧰 Tech stack

| Layer | Technology |
|---|---|
| Runtime | .NET 10, C# 14 |
| Backend | ASP.NET Core Web API (controllers), OpenAPI + Swagger UI, ProblemDetails (RFC 7807), rate limiting, health checks |
| Persistence | Entity Framework Core 10 with **SQLite or PostgreSQL** (owned collections, JSON value converters, split queries) |
| Real time | ASP.NET Core **SignalR** (strongly typed hub, per-account groups) |
| Auth | JWT bearer with roles (Parent, Teacher, Admin) and policies, PBKDF2-SHA256 password hashing |
| Frontend | **Blazor WebAssembly** hosted by the API, PWA, FR / EN / AR with right-to-left |
| 3D | **Three.js** r170 (vendored, MIT), procedural low-poly world, JS interop |
| Audio | Web Audio API (synthesised sound effects), Web Speech API (read-aloud) |
| AI | Any OpenAI-compatible chat endpoint (optional), behind a port, a safety policy and an offline fallback |
| Observability | **OpenTelemetry** (traces, metrics, logs over OTLP) + **.NET Aspire dashboard** |
| Tests | xUnit, in-memory fakes, `WebApplicationFactory`, **architecture tests**, **Stryker.NET** mutation testing |
| DevOps | Central Package Management, local tool manifest, multi-stage non-root Dockerfile, docker-compose, GitHub Actions |

---

## 🏛️ Architecture

The backend follows **Clean Architecture**: dependencies point inwards, and the domain has **zero dependencies**, not even NuGet packages. These rules are not just conventions: they are **checked by tests** ([ADR 0011](docs/adr/0011-executable-architecture-rules.md)).

```mermaid
flowchart LR
    subgraph Client["Browser (PWA)"]
        Blazor["EduQuest.Web<br/>Blazor WebAssembly<br/>pages · HUD · challenge UI"]
        Three["world.js<br/>Three.js 3D island"]
        Blazor <-- "JS interop" --> Three
    end

    subgraph Server["ASP.NET Core host"]
        Api["EduQuest.Api<br/>controllers · JWT + roles · ProblemDetails<br/>rate limiting · OpenAPI · CSP"]
        Hub["LiveHub<br/>(SignalR)"]
        App["EduQuest.Application<br/>use cases · learning engine<br/>question generators · ports"]
        Domain["EduQuest.Domain<br/>aggregates · rules · catalogs<br/>(no dependencies)"]
        Infra["EduQuest.Infrastructure<br/>EF Core · SQLite/PostgreSQL<br/>PBKDF2 · AI hint adapter"]
    end

    Contracts["EduQuest.Contracts<br/>DTOs shared client/server"]

    Blazor -- "HTTPS + JSON" --> Api
    Hub -. "live events" .-> Blazor
    Api --> App --> Domain
    Api --> Hub
    Infra --> App
    Api --> Infra
    Blazor -.-> Contracts
    App -.-> Contracts
    Infra --> DB[(SQLite / PostgreSQL)]
    Infra -.-> AI[[OpenAI-compatible API]]
    Api -. "OTLP" .-> Aspire[[Aspire dashboard]]
```

### Key design decisions

| Decision | Why |
|---|---|
| **Rich domain model** (`Player`, `ChallengeSession`, `Classroom`, `CustomQuestion` protect their invariants) | Business rules live in one testable place, not in controllers. No public setters, read-only collections. |
| **Server-authoritative game** | Questions are generated and graded on the server and rewards are computed there, so the browser cannot cheat. |
| **Ports for every side effect** (repositories, `IHintProvider`, `IAccountNotifier`, `IClock`, `IRandomSource`) | Use cases are tested with fakes and stay framework-free; AI, SignalR and the database are swappable adapters. |
| **Chain of hint providers + safety policy** | The AI improves hints but can never block the game or reveal an answer. |
| **Strategy pattern** for question generators (one per subject, built on skill rules) | Adding a subject or a skill is local and safe. |
| **Shared `Contracts` project** | One source of truth for the wire format; the client never sees the domain. |
| **Authorization in two places** | Role policies on controllers (coarse) plus ownership checks in use cases (fine): a role alone grants nothing. |
| **Telemetry through `System.Diagnostics`** | Inner layers emit traces and metrics without any OpenTelemetry dependency. |
| **Hosted Blazor WASM + PWA** | One deployable unit, one origin (no CORS), installable on tablets without app stores. |
| **Procedural 3D** | No asset pipeline or licensing issues, a small download, everything customisable from code. |

Every important choice is documented with its context and alternatives in the **[Architecture Decision Records](docs/adr/README.md)**:

| ADR | Decision |
|---|---|
| [0001](docs/adr/0001-clean-architecture.md) | Clean Architecture with a rich domain model |
| [0002](docs/adr/0002-server-authoritative-game.md) | Server-authoritative challenges and economy |
| [0003](docs/adr/0003-interleaved-world.md) | Open, interleaved world instead of sequential themes |
| [0004](docs/adr/0004-elo-mastery-and-leitner.md) | Elo skill mastery + Leitner spaced repetition |
| [0005](docs/adr/0005-guarded-ai-companion.md) | AI hint companion behind a port, a safety policy and a fallback |
| [0006](docs/adr/0006-dual-database-provider.md) | SQLite for development, PostgreSQL for production |
| [0007](docs/adr/0007-real-time-signalr.md) | SignalR for live parent/teacher notifications |
| [0008](docs/adr/0008-pwa-instead-of-maui.md) | Installable PWA instead of a .NET MAUI app |
| [0009](docs/adr/0009-privacy-by-design.md) | Privacy by design (GDPR / children's data) |
| [0010](docs/adr/0010-observability-opentelemetry.md) | OpenTelemetry with the Aspire dashboard |
| [0011](docs/adr/0011-executable-architecture-rules.md) | Executable architecture rules and mutation testing |

### Request flow: playing a station

```mermaid
sequenceDiagram
    participant W as world.js (3D)
    participant P as Play.razor
    participant A as API
    participant S as ChallengeService
    participant D as Player (domain)
    participant H as LiveHub

    W->>P: OnStationActivated("beach", 2)
    P->>A: POST /players/{id}/challenges
    A->>S: StartAsync
    S->>D: EnsureCanPlay · weakest skill · due reviews
    S-->>P: questions (no answers)
    loop each question
        opt child asks for help
            P->>A: POST .../hint
            A-->>P: guarded hint (AI or template)
        end
        P->>A: POST .../answers {index, answer}
        A->>D: RecordAnswer → Elo + Leitner
        A-->>P: {isCorrect, correctIndex, explanation}
    end
    P->>A: POST .../complete
    A->>D: CompleteChallenge → stars, coins, XP, keys, trophies
    A-)H: live event → parent / teacher dashboards
    A-->>P: ChallengeResultDto
    P->>W: updateState() + celebrate(stars)
```

---

## 🧠 The learning engine

Points and badges keep children playing; the learning engine makes sure they actually **learn**. It relies on three well-studied techniques ([ADR 0004](docs/adr/0004-elo-mastery-and-leitner.md)).

### 1. Skill mastery with an Elo rating
Each of the 33 skills has its own rating, updated after every answer, like a chess player against a puzzle:

```
item rating      = 700 + 100 × difficulty
expected success = 1 / (1 + 10^((item − player) / 400))
new rating       = rating + K × (result − expected)        K = 64 for the first 10 attempts, then 32
mastery (%)      = expected success at the child's current difficulty
```

≥ 80 % is **mastered**, < 50 % **needs practice**. Parents and teachers see the result per skill, so they can tell *"times tables"* from *"subtraction within 20"* instead of a single "maths: 75 %".

### 2. Spaced repetition with Leitner boxes
A wrong answer puts the skill in **box 1** (review tomorrow). Each later success moves it up one box, with reviews after **1, 3, 7, 14 and 30 days**; passing box 5 retires it. Due reviews are slipped into the next challenge automatically, with a 🔁 badge.

### 3. Interleaved practice
Subjects keep their own zone (a clear mental map for young children), but they are **mixed**, not played one after another ([ADR 0003](docs/adr/0003-interleaved-world.md)):
- every subject zone is open from day one, and the **guide beam** recommends homework first, then a subject not played today, then the weakest one;
- the **island tour** rewards 3 different subjects per day;
- from station 3 on, a challenge includes a **review question from another subject**;
- the **castle** opens only with a crystal key from every subject.

### 4. Targeted practice and adaptive difficulty
About a third of the question slots target the child's **weakest skill**. Difficulty adapts per subject: two excellent sessions in a row (≥ 90 %) raise it, one struggling session (< 50 %) lowers it immediately.

---

## 🎮 Game design

### Difficulty scale (1–10)

| Age | Baseline | Maths | Reading | Logic | Science |
|---|---|---|---|---|---|
| 4 | 1 | counting ≤ 5, emoji sums | picture ↔ word, first letter | AB patterns, odd one out | animals, colours |
| 6 | 3 | + / − within 20 | missing letter, spelling | ABC patterns, +n sequences | seasons, insects |
| 8 | 5 | ≤ 100, ×2 ×5 ×10 tables | spelling traps, anagrams | sequences with bigger steps | planets, states of water |
| 10 | 7 | tables, exact division | anagrams, alphabetical order | ×2/×3 sequences, growing steps | body, Solar System |
| 12 | 9 | missing factor, fractions, word problems (percentages at 10) | anagrams, alphabetical order | squares, alternating sequences | Earth's orbit, day & night (gravity, magnetism at 10) |

`effective difficulty = clamp(age − 3 + 2 × parentAdjustment + adaptiveOffset, 1, 10)`, and stations 3–5 of each zone add +1 / +2.

### Progression design: themed zones, interleaved practice

Each subject keeps its own zone, because a place-subject link gives children a mental map ("numbers are on the beach") and lets parents read progress per subject. But subjects are **not** played one after another:

- every subject zone is open from day one, so the child chooses;
- the **guide beam** and the **💡 tip** button recommend the next station so that subjects alternate;
- the **island tour** rewards playing 3 different subjects in a day;
- **review questions** mix an earlier subject into later stations (interleaved practice: alternating topics helps long-term retention more than practising one topic in a block);
- the **castle** is the mixed final, opened only when the child has earned a key in every subject.

### Progression & rewards

| Rule | Value |
|---|---|
| Stars | 100 % → ★★★, ≥ 80 % → ★★, ≥ 50 % → ★ |
| Coins | `3 × correct + 3 × stars`, **+10** for the first perfect run, **÷2** when replaying a mastered station |
| XP | `10 × correct + 2 × difficulty` (÷2 on mastered stations) |
| Levels | total XP for level *n* = `50 × n × (n − 1)` (L2 = 100, L5 = 1 000, L10 = 4 500) |
| Level-up bonus | `25 × new level` coins |
| Zone unlocks | Beach, Forest, Caves and Volcano are **open from the start**; the Castle opens with the **4 crystal keys** |
| Crystal keys | one per subject zone, earned when its 3rd station has at least one star |
| Island tour (daily quest) | play **3 different subjects** in one day → +30 coins (once per day) |
| Guide beam | points to the recommended station: subjects not yet played today first, then the least advanced zone |
| Review question | from station 3 on, the last question of a challenge reviews **another subject** (the weakest one) |
| Station unlocks | the next station opens once the previous one has at least one star |
| Daily chest | `20 + 10 × min(streak, 7)` coins |
| Island coins | 2 coins each, max 15 per day (checked by the server) |

All values live in `ProgressionRules` and `AgePolicy` and are covered by unit tests.

---

## ✅ Quality & testing

**181 automated tests**, 0 failures, in four suites, plus mutation testing:

| Suite | What it checks |
|---|---|
| **Domain** | XP curve, stars and coins, age → difficulty, adaptive difficulty, unlocks, keys and castle, daily quest, recommendations, shop, daily chest, screen-time limit, session lifecycle, **Elo and Leitner**, one hint per question, classroom and homework rules, question validation, catalogue integrity |
| **Application** | Fuzz tests of every generator at every difficulty in **3 languages** (well-formed, 4 unique options, answers recomputed independently), challenge composition (weakest skill, reviews, bank questions), hint chain and **safety policy**, templates for all 33 skills × 3 languages, teacher workflows and ownership, CSV parser, GDPR export and erasure, retention purge, live events |
| **API (integration)** | The real HTTP pipeline with JWT and EF Core: full game loop, family isolation, ProblemDetails codes, **role policies (403)**, teacher report flow, admin CSV import, hint conflict (409), GDPR, SignalR authentication, security headers |
| **Architecture** | Domain and Contracts depend only on the BCL, Application only on Domain and Contracts, an allow-listed project graph, central package versions, no public setters or mutable collections on entities, sealed use cases behind interfaces, every controller authenticated, role areas behind policies |
| **Mutation** (Stryker.NET) | Mutates the domain rules and entities; the build fails under a 60 % mutation score |

> 💡 The architecture tests found a real defect on their first run: a challenge question exposed a mutable `List<string>` of options. It is now an `IReadOnlyList<string>`.

**Continuous integration** (`.github/workflows/ci.yml`): build → architecture rules → all tests with coverage → mutation testing → Docker image and smoke test against PostgreSQL.

---

## 📈 Observability

The application layer emits vendor-neutral signals with `System.Diagnostics` only. The API exports them with **OpenTelemetry** over OTLP, and `docker compose` ships the **.NET Aspire dashboard** to read them ([ADR 0010](docs/adr/0010-observability-opentelemetry.md)).

| Signal | Examples |
|---|---|
| Traces | Every HTTP request, SQL query, outgoing AI call and SignalR negotiation, with business tags (subject, zone, hint source) |
| Metrics | `eduquest.answers` (tagged by subject, correctness and review), `eduquest.challenges.started/completed`, `eduquest.hints` (and `.rejected`), `eduquest.coins.earned`, `eduquest.challenge.accuracy`, plus ASP.NET Core, HTTP client and runtime metrics |
| Logs | Structured logs correlated with their traces |
| Health | `/health/live` (process) and `/health` (database reachable) |

---

## 🔐 Security & privacy

**Security**
- Passwords hashed with **PBKDF2-HMAC-SHA256** (random salt, 100 000 iterations, constant-time comparison).
- **JWT** with issuer, audience, lifetime and key validation; the app refuses to start outside Development without a real key.
- **Roles** (Parent, Teacher, Admin) enforced by policies; the admin role comes only from configuration and cannot be self-assigned.
- **Ownership checks** in every use case: another family's data answers **404**, so its existence is never revealed.
- **Rate limiting** on sign-in and sign-up; **security headers** and a strict **Content-Security-Policy** in production.
- **Server-side grading and economy**: correct answers are never sent before the child answers.

**Children's privacy (GDPR by design, [ADR 0009](docs/adr/0009-privacy-by-design.md))**
- **Data minimisation**: children have no e-mail or password, only a first name, an age and their progress.
- **Right of access and portability**: JSON export. **Right to erasure**: account deletion with password confirmation.
- **Storage limitation**: completed challenge history is purged after 12 months, abandoned sessions after 2 days.
- **The AI companion never receives personal data**: only the question and the age. Its answers are length-limited, link-free, filtered and checked for answer leaks ([ADR 0005](docs/adr/0005-guarded-ai-companion.md)).
- **Child-safe by design**: no chat, no public leaderboard, no external links in the game, no advertising or third-party trackers, a parental gate and screen-time limits.

---

## 🔌 REST API

All endpoints except sign-in/sign-up require `Authorization: Bearer <token>`. Errors are RFC 7807 problem details with a stable `code` (for example `shop.not_enough_coins`), which the client maps to child-friendly messages.

| Method | Route | Description |
|---|---|---|
| POST | `/api/auth/register` | Create a parent account (rate-limited) |
| POST | `/api/auth/login` | Get a JWT (rate-limited) |
| GET | `/api/players` | List the family's child profiles |
| POST | `/api/players` | Create a child profile |
| DELETE | `/api/players/{id}` | Delete a profile and its progress |
| GET / PUT | `/api/players/{id}/settings` | Parental settings (age, language, difficulty, time limit, colour) |
| GET | `/api/players/{id}/state` | Full game state (zones, stations, wallet, equipment, limits) |
| POST | `/api/players/{id}/playtime` | Screen-time heartbeat (every 60 s) |
| POST | `/api/players/{id}/daily-chest` | Open the daily chest |
| POST | `/api/players/{id}/world-coins` | Collect a coin found on the island |
| GET | `/api/players/{id}/achievements` | Trophies |
| GET | `/api/players/{id}/stats` | Learning analytics for parents |
| POST | `/api/players/{id}/challenges` | Start a challenge `{ zoneCode, stationIndex }` |
| POST | `/api/players/{id}/challenges/{sid}/answers` | Answer `{ questionIndex, answerIndex }` |
| POST | `/api/players/{id}/challenges/{sid}/complete` | Finish and receive rewards |
| GET | `/api/players/{id}/shop` | Catalogue with owned / affordable / locked flags |
| POST | `/api/players/{id}/shop/purchase` · `equip` · `unequip` | Wardrobe actions |
| POST | `/api/players/{id}/challenges/{sid}/hint` | One guarded hint `{ questionIndex }` → `{ text, source }` (409 if already used) |
| GET | `/api/account/export` · POST `/api/account/delete` | GDPR export (JSON) and erasure (password required) |
| GET · POST · DELETE | `/api/classrooms[/{cid}]` | **Teacher**: list / create / delete classes |
| GET · POST · DELETE | `/api/classrooms/{cid}/students[/{pid}]` | **Teacher**: students (batch creation by first names) |
| POST · DELETE | `/api/classrooms/{cid}/assignments[/{aid}]` | **Teacher**: homework |
| GET | `/api/classrooms/{cid}/report` | **Teacher**: class report (accuracy, skills to work on, homework progress) |
| GET · POST · PUT · DELETE | `/api/admin/questions[/{id}]` | **Admin**: question bank (search, paging, filters) |
| POST | `/api/admin/questions/import` · GET `/template` | **Admin**: CSV import with per-line report, CSV template |
| GET | `/api/skills?language=Fr` | Skill catalogue |
| WS | `/hubs/live` | SignalR live events (JWT via `access_token` query string) |
| GET | `/health` · `/health/live` | Readiness (database reachable) · liveness |

| Status | Meaning |
|---|---|
| 400 | Validation error or business rule (`code` explains which) |
| 401 | Missing or invalid token (or wrong password for account deletion) |
| 403 | Role not allowed (teacher/admin areas, admin self-registration) |
| 404 | Unknown resource **or a resource owned by another family** (existence is never leaked) |
| 409 | E-mail already registered · hint already used |
| 423 | Daily playtime limit reached |
| 429 | Too many login attempts |

---

## ⚙️ Configuration

`src/EduQuest.Api/appsettings.json` (override with environment variables, for example `Jwt__Key`):

| Key | Default | Description |
|---|---|---|
| `ConnectionStrings:Default` | `Data Source=eduquest.db` | Connection string for the selected provider |
| `Database:Provider` | `Sqlite` | `Sqlite` or `Postgres` |
| `Database:SeedDemoData` | `true` | Seeds the demo family, teacher, admin and sample questions on an empty database |
| `Admin:Emails` | `["admin@eduquest.local"]` | Accounts that receive the administrator role (it cannot be self-assigned) |
| `Ai:Enabled` / `Ai:Endpoint` / `Ai:Model` / `Ai:ApiKey` | `false` / OpenAI / `gpt-4o-mini` / – | Optional AI companion (any OpenAI-compatible endpoint, 5 s timeout) |
| `Retention:CompletedSessionDays` / `AbandonedSessionDays` | `365` / `2` | GDPR storage limitation (daily purge) |
| `RateLimiting:AuthPermitPerMinute` | `10` | Login/registration attempts per IP per minute |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | – | Enables OpenTelemetry export (e.g. the Aspire dashboard) |
| `Jwt:Key` | *(dev key in `appsettings.Development.json`)* | **Required outside Development**, ≥ 32 characters |
| `Jwt:Issuer` / `Jwt:Audience` | `EduQuest` / `EduQuest.Client` | Token validation |
| `Jwt:ExpiryMinutes` | `10080` (7 days) | Token lifetime |

### Database migrations (optional)

The app creates the schema automatically (`EnsureCreated`). Migrations are provider-specific, so a script generates them per provider through a design-time factory:

```bash
./scripts/add-migration.sh InitialCreate            # PostgreSQL  (Windows: ./scripts/add-migration.ps1 InitialCreate)
./scripts/add-migration.sh InitialCreate Sqlite     # SQLite
```

`DatabaseInitializer` detects migrations and applies them with `Migrate()` on the next start.

### CSV format of the question bank

UTF-8, header required, separator `;` or `,`, quotes allowed (RFC 4180), at most 1000 rows:

```csv
subject;skill;language;min;max;prompt;visual;answer;wrong1;wrong2;wrong3;explanation
Science;sci.space;En;2;6;Which planet do we live on?;🌍;Earth;Mars;Venus;Jupiter;Earth is the third planet from the Sun.
Math;math.add_small;Ar;1;3;كم يساوي ٣ + ٤ ؟;🍎🍎🍎 + 🍎🍎🍎🍎;7;6;8;5;نعدّ كل التفاحات.
```

`subject` = Math · Language · Logic · Science; `language` = Fr · En · Ar; `min`/`max` = difficulty 1–10; `skill` is optional (codes listed by `GET /api/skills`). Valid rows are imported, invalid rows are reported with their line number.

---

## 🧩 Extending the game

| You want to… | Do this |
|---|---|
| Add a **science question** | Append a `ScienceFact` to `Application/Challenges/Content/ScienceBank.cs` (first option = correct answer). |
| Add **words** | Append a `WordEntry(emoji, fr, en)` to `WordBank.cs`. |
| Add a **subject** | Add an enum value, implement `IQuestionGenerator`, register it in `ServiceCollectionExtensions`, add a zone in `WorldCatalog` and its layout in `world.js` (`ZONE_LAYOUT`). |
| Add an **accessory** | Add it to `AccessoryCatalog`, then draw it in `world.js` (`buildHeadAccessory`, `buildBackAccessory`, `buildPet`, `OUTFITS`). |
| Add a **trophy** | Add an `AchievementDefinition` with its condition to `AchievementCatalog`. It is unlocked automatically. |
| Add a **language** | Add a `GameLanguage`/`Lang` value, a column in `Localizer.cs`, and translations in the catalogs, content banks and `TemplateHintProvider`. |
| Add **questions without code** | Sign in as administrator → *Question bank* → form or CSV import. |
| Plug **another AI** | Set `Ai:Endpoint` / `Ai:Model` / `Ai:ApiKey` (OpenAI, Azure OpenAI, Mistral, local Ollama…), or implement `IHintProvider`. |
| **Re-balance** the economy | Edit `ProgressionRules` and run the tests. |

---

## 📁 Solution structure

```
EduQuest/
├── EduQuest.sln
├── Directory.Build.props          # shared build settings (net10.0, nullable, …)
├── Directory.Packages.props       # Central Package Management (all NuGet versions)
├── Dockerfile · docker-compose.yml (API + PostgreSQL + Aspire) · global.json · NuGet.config
├── .config/dotnet-tools.json      # dotnet-ef, dotnet-stryker
├── stryker-config.json            # mutation testing
├── scripts/                       # add-migration.sh / .ps1 (per provider)
├── .github/workflows/ci.yml       # build → architecture → tests → mutation → Docker smoke test
├── docs/adr/                      # 11 Architecture Decision Records
├── docs/screenshots/
├── src/
│   ├── EduQuest.Domain/           # ❤️ business core, no dependencies
│   │   ├── Common/                # Entity, DomainException (+ error codes), LocalizedText (FR/EN/AR)
│   │   ├── Enums/                 # Subject, AgeBand, AccountRole, ReviewBox, …
│   │   ├── Entities/              # Player, Account, ChallengeSession, Classroom, CustomQuestion, owned parts
│   │   ├── Rules/                 # AgePolicy, ProgressionRules, MasteryRules (Elo + Leitner)
│   │   └── Catalog/               # World, Skill (33 skills), Accessory, Achievement catalogs
│   ├── EduQuest.Contracts/        # DTOs + wire enums shared with the Blazor client
│   ├── EduQuest.Application/      # use cases
│   │   ├── Abstractions/          # ports: repositories, hint providers, notifier, admin directory, clock, …
│   │   ├── Challenges/            # ChallengeFactory (skills, reviews, bank), SkillBasedGenerator, Generators/, Content/
│   │   ├── Hints/                 # HintService, HintSafetyPolicy, TemplateHintProvider
│   │   ├── QuestionBank/          # QuestionBankService, RFC 4180 CsvReader
│   │   ├── Services/              # Auth, Player, Challenge, Shop, Stats, Classroom, Privacy, DataRetention
│   │   ├── Telemetry/             # ActivitySource + Meter "EduQuest"
│   │   └── Mapping/               # Domain → Contracts mapping
│   ├── EduQuest.Infrastructure/   # adapters
│   │   ├── Persistence/           # DbContext, configurations, repositories, provider switch, design-time factory, seed
│   │   ├── Ai/                    # OpenAI-compatible hint provider
│   │   └── Security/              # PBKDF2 password hasher
│   ├── EduQuest.Api/              # composition root + HTTP
│   │   ├── Controllers/           # Auth, Players, Challenges (+hint), Shop, Classrooms, QuestionBank, Skills, Account
│   │   ├── Hubs/                  # LiveHub + SignalRAccountNotifier
│   │   ├── Background/            # RetentionWorker (GDPR purge)
│   │   ├── Observability/         # OpenTelemetry, database health check
│   │   ├── Middleware/            # ProblemDetails, security headers + CSP
│   │   ├── Security/              # JWT, roles & policies, admin directory
│   │   └── Extensions/            # DI registration, JWT, rate limiting
│   └── EduQuest.Web/              # Blazor WebAssembly client (PWA)
│       ├── Pages/                 # Home, Profiles, Play, ParentDashboard, Teacher, AdminQuestions, Account, Duo
│       ├── Components/            # ChallengeModal (hints, keyboard), Shop, Achievements, Map, ParentalGate, …
│       ├── Services/              # ApiClient, AuthSession, LiveFeed (SignalR), UiPreferences (RTL, a11y), Localizer (FR/EN/AR), …
│       └── wwwroot/
│           ├── js/world.js        # the 3D island (Three.js), reduced-motion aware
│           ├── js/ui.js           # direction, accessibility classes, file import/export
│           ├── manifest.webmanifest · service-worker*.js · icons/
│           └── lib/three/         # vendored three.module.min.js (MIT)
└── tests/
    ├── EduQuest.Domain.Tests/        # rules, aggregates, learning model
    ├── EduQuest.Application.Tests/   # generators (fuzzed, 3 languages), services, hints, CSV, GDPR
    ├── EduQuest.Api.Tests/           # HTTP integration tests (WebApplicationFactory + SQLite)
    └── EduQuest.ArchitectureTests/   # dependency rule, conventions, API security
```

---

## 🛠️ Troubleshooting

| Problem | Solution |
|---|---|
| `The current .NET SDK does not support targeting .NET 10.0` | Install the .NET 10 SDK or newer (`dotnet --list-sdks`); `global.json` rolls forward to newer SDKs. |
| Black screen instead of the island | WebGL is disabled: enable hardware acceleration in the browser, or try another browser. |
| No voice in read-aloud mode | Check the 🔊 button, and install a French/English voice in the OS (speech voices come from the system). |
| `Jwt:Key must be configured` on start | You are running outside Development: set `Jwt__Key` (≥ 32 characters). |
| Port already in use | `dotnet run --project src/EduQuest.Api --urls http://localhost:5299` |
| Reset all data | Stop the app and delete `src/EduQuest.Api/eduquest.db`. |
| `SQLite Error 1: no such column` after an update | The schema changed: delete `src/EduQuest.Api/eduquest.db` (it is recreated with the demo family), or switch to EF migrations. |
| Fonts look different offline | The UI loads “Baloo 2”, “Lexend” (dyslexia option) and “Noto Sans Arabic” from Google Fonts and falls back to system fonts offline. |
| `SQLite Error 1: no such table: Classrooms` after upgrading to v2 | The v2 schema is new: delete `src/EduQuest.Api/eduquest.db` once. |
| No live events on the dashboard | The 📡 dot must be green; behind a reverse proxy, enable WebSockets. With several API instances, add a SignalR Redis backplane. |
| Nothing in the Aspire dashboard | Use `docker compose up` (it sets `OTEL_EXPORTER_OTLP_ENDPOINT`), or set the variable yourself. |
| `NU1101` package not found | Add nuget.org: `dotnet nuget add source https://api.nuget.org/v3/index.json -n nuget.org` (the repo ships a `NuGet.config`). |
| Port 5432 or 8080 already in use (Docker) | Stop the other service, or change the left-hand port in `docker-compose.yml` (for example `"8081:8080"`). |

---


## 🗺️ Roadmap

- Real-time **cooperative multiplayer** on two devices (the SignalR hub is already in place)
- **Speech recognition** for reading-aloud exercises
- Teacher-authored question sets per class, and integration with school platforms (LTI / ENT)
- Seasonal events and island decorations
- SignalR Redis backplane and Kubernetes manifests for multi-instance hosting

---

## 👩‍💻 Authors

<table>
  <tr>
    <td align="center" width="260">
      <h3>Ranim Rtimi</h3>
      <sub>Software Engineering Student</sub>
    </td>
    <td align="center" width="260">
      <h3>Nour El Houda Louhichi</h3>
      <sub>Software Engineering Student</sub>
    </td>
  </tr>
</table>

Designed and built together for the validation of the **.NET module**: domain modelling, learning engine, 3D world, web client, teacher and admin areas, infrastructure, tests and documentation.

---

## 📄 License & credits

- Source code: **MIT License**, see [LICENSE](LICENSE). © 2026 Ranim Rtimi & Nour El Houda Louhichi.
- [three.js](https://threejs.org) r170, MIT License (`src/EduQuest.Web/wwwroot/lib/three/LICENSE`).
- Fonts: Baloo 2, Lexend and Noto Sans Arabic from Google Fonts (SIL Open Font License).
- All 3D models, sounds and game content are original and generated procedurally.

<div align="center">
<br/>
<strong>🏝️ EduQuest Island</strong>: learning is an adventure.
</div>
