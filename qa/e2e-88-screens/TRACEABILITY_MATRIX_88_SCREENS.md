# NRP 88-Screen Traceability Matrix

Maps **every canonical Figma frame** from [National_Reading_Project_NRP_—_Participant_Mobile_Application_&.pdf](file:///C:/Users/basan/.gemini/antigravity/brain/c6e030b1-ef30-42e1-a458-3e918e577845/.user_uploaded/media_1798474890972_dca7fc87.pdf) (pages 27–34) to Flows **A–F**, automation test IDs, priority tags, and verified `MyApi` backend readiness.

> **Backend Status Legend:**
> - **READY** — Live `MyApi` endpoint(s) exist and match core requirements.
> - **PARTIAL** — Endpoints exist, with documented gaps (e.g., polling instead of WebSocket, `local_rubric` AI fallback, ASCII PDF export, unaggregated KPIs).
> - **GAP** — No dedicated backend endpoint implemented yet (requires backend work before full E2E green).

---

## 1. Participant Mobile Application — 60 Canonical Figma Frames

| # | Exact Figma Frame Name | Group | Flow | Test ID(s) | Priority | Automation | Primary `MyApi` Binding | Backend Status |
| :-: | :--- | :---: | :-: | :--- | :---: | :--- | :--- | :---: |
| 1 | `Splash` | 1.1 | A | `MOB-A-01` | `P0-Blocker` | Appium | `GET /health`, `GET /api/competitions/seasons/current` | READY *(no runtime feature-flag/i18n bundle endpoint)* |
| 2 | `Onboarding 1` | 1.2 | A | `MOB-A-02` | `P1-High` | Appium | Client static | READY |
| 3 | `Onboarding 2` | 1.2 | A | `MOB-A-03` | `P1-High` | Appium | Client static | READY |
| 4 | `Onboarding 3` | 1.2 | A | `MOB-A-04` | `P1-High` | Appium | Client static | READY |
| 5 | `Sign Up` | 1.3 | A | `MOB-A-05`, `MOB-A-06` | `P0-Blocker` | Appium + API | `POST /api/auth/register`, `PUT /api/auth/terms` | READY |
| 6 | `Sign Up variant 2` | 1.3 | A | `MOB-A-07` | `P1-High` | Appium + API | `POST /api/auth/register` | READY |
| 7 | `Sign In` | 1.4 | A | `MOB-A-08` | `P0-Blocker` | Appium + API | `POST /api/auth/login`, `POST /api/auth/login/mfa` | READY *(email/username; National ID login uses blind-index gap)* |
| 8 | `Forgot Password` | 1.5 | A | `MOB-A-10` | `P0-Blocker` | Appium + API | `POST /api/auth/forgot-password`, `POST /api/auth/reset-password` | PARTIAL *(SMTP unconfigured in dev)* |
| 9 | `Form` | 1.6 | A | `MOB-A-11` | `P0-Blocker` | Appium + API | `GET /api/governorates`, `/api/administrations`, `/api/institutions`, `PUT /api/profile/institutional`, `PUT /api/auth/nrp-code` | READY |
| 10 | `Choose Category` | 1.7 | A | `MOB-A-12` | `P0-Blocker` | Appium + API | `GET /api/competitions/categories`, `POST /api/competitions/register` | READY *(age eligibility enforced)* |
| 11 | `Choose Interests` | 1.8 | A | `MOB-A-13` | `P1-High` | Appium + API | `GET /api/categories`, `GET/PUT /api/profile/interests` | READY *(min 3 via `user_favorite_categories`)* |
| 12 | `Home` | 2.1 | B | `MOB-B-01` | `P0-Blocker` | Appium + API | `GET /api/competitions/seasons/current`, `/api/books`, `/api/competitions/winners`, `/api/activity/stats` | PARTIAL *(no single aggregated home-feed endpoint)* |
| 13 | `Home variant 2` | 2.1 | B | `MOB-B-02` | `P1-High` | Appium + API | Same as `Home` + `GET /api/activity/stats` | PARTIAL |
| 14 | `Library` | 3.1 | B | `MOB-B-03` | `P0-Blocker` | Appium + API | `GET /api/books`, `GET /api/books/catalog`, `GET /api/categories` | READY |
| 15 | `Library variant 2` | 3.1 | B | `MOB-B-04` | `P1-High` | Appium + API | `GET /api/books?genre=&sortBy=&descending=` | READY |
| 16 | `Book Detail` | 3.2 | B | `MOB-B-05` | `P0-Blocker` | Appium + API | `GET /api/books/{id}`, `GET /api/books/{bookId}/reviews` | READY |
| 17 | `Book Detail variant 2` | 3.2 | B | `MOB-B-06` | `P1-High` | Appium + API | `GET /api/books/{id}`, `POST /api/books/{id}/favorite` | READY |
| 18 | `PDF Viewer` | 3.3 | B | `MOB-B-07` | `P0-Blocker` | Appium + API | `GET /api/files/{id}/content` (`206` range), `PUT /api/books/{id}/progress`, `POST /api/annotations` | READY *(HTTP byte-range enabled)* |
| 19 | `Adding Book` | 3.4 | B | `MOB-B-09` | `P0-Blocker` | Appium + API | `POST /api/book-submissions`, `POST /api/book-submissions/bulk`, `POST /api/files/upload` | READY *(upgraded in `010`)* |
| 20 | `Add Book variant 2` | 3.4 | B | `MOB-B-10` | `P0-Blocker` | Appium + API | `POST /api/files/upload` (`front_cover`, `copyright_page`) + `POST /api/book-submissions` | READY |
| 21 | `Success State` | 3.5 | B | `MOB-B-11` | `P1-High` | Appium | `GET /api/activity/points`, `GET /api/competitions/portfolio/summary` | READY |
| 22 | `My Books` | 4.1 | B | `MOB-B-12`, `MOB-B-13` | `P0-Blocker` | Appium + API | `GET /api/competitions/portfolio/summary`, `GET /api/competitions/portfolio/items`, `PUT/DELETE /api/competitions/portfolio/items/{id}`, `GET/PUT/DELETE /api/book-submissions/*` | READY *(upgraded in `010`)* |
| 23 | `Favorites` | 5.1 | B | `MOB-B-08` | `P1-High` | Appium + API | `GET /api/books/my/favorites`, `PUT /api/books/my/favorites/reorder`, `POST /api/books/{id}/favorite`, `GET/POST/PUT/DELETE /api/shelves` | READY *(reorder implemented; export optional)* |
| 24 | `Reading Challenge` | 7.3 | D | `MOB-D-03` | `P1-High` | Appium + API | `GET /api/challenges`, `POST /api/challenges/{id}/progress` | READY |
| 25 | `AI Trainer` | 6.1 | C | `MOB-C-01` | `P0-Blocker` | Appium + API | `POST /api/ai/sessions`, `POST /api/ai/sessions/{id}/messages` | PARTIAL *(`local_rubric` fallback without LLM secrets)* |
| 26 | `Full AI` | 6.2 | C | `MOB-C-02` | `P0-Blocker` | Appium + API | `POST /api/ai/sessions/{id}/answers` | PARTIAL *(no server-side STT audio upload endpoint)* |
| 27 | `AI Analysis` | 6.3 | C | `MOB-C-03` | `P0-Blocker` | Appium + API | `POST /api/ai/sessions/{id}/evaluate`, `GET /api/ai/sessions/{id}` | PARTIAL *(`local_rubric` deterministic scores)* |
| 28 | `AI Another` | 6.4 | C | `MOB-C-04` | `P1-High` | Appium + API | `GET /api/ai/sessions/{id}` (`improvementPlan` / `recommendations`), `GET /api/ai/recommendations/logs` | READY |
| 29 | `Winners` | 7.1 | D | `MOB-D-01` | `P1-High` | Appium + API | `GET /api/competitions/winners`, `GET /api/competitions/history` | READY |
| 30 | `Achievements` | 7.2 | D | `MOB-D-02` | `P1-High` | Appium + API | `GET /api/achievements` | READY |
| 31 | `Achievements variant 2` | 7.2 | D | `MOB-D-02b` | `P2-Medium` | Appium + API | `GET /api/achievements` | READY |
| 32 | `Governorates (App)` | 7.5 | D | `MOB-D-05` | `P2-Medium` | Appium + API | `GET /api/governorates`, `GET /api/governorates/stats`, `GET /api/governorates/{id}/stats` | READY |
| 33 | `Streak` | 7.4 | D | `MOB-D-04` | `P1-High` | Appium + API | `GET /api/activity/streak`, `POST /api/activity/log`, `POST /api/activity/streak/recover`, `GET /api/activity/streak/recoveries` | READY |
| 34 | `Account` | 8.1 | D | `MOB-D-06` | `P1-High` | Appium + API | `GET /api/auth/profile`, `GET /api/activity/reader-dna`, `GET /api/activity/stats`, `GET /api/activity/points`, `GET /api/competitions/results/my` | READY |
| 35 | `File a Complaint` | 9.1 | E | `MOB-E-01` | `P0-Blocker` | Appium + API | `POST /api/files/upload`, `POST /api/complaints` | READY |
| 36 | `File a Complaint variant 2` | 9.1 | E | `MOB-E-02` | `P0-Blocker` | Appium + API | `GET /api/complaints/my`, `GET /api/complaints/{id}` | READY |
| 37 | `Community Chat` | 10.1 | E | `MOB-E-03` | `P1-High` | Appium + API | `GET /api/communities`, `GET/POST /api/communities/{id}/posts`, `GET/POST /api/posts/{id}/threads`, `POST /api/threads/{id}/vote` | PARTIAL *(REST polling, no WebSocket)* |
| 38 | `Chat (Dark Theme)` | 10.2 | E | `MOB-E-04` | `P1-High` | Appium | Same as `Community Chat` (`#1E1E1E` surface) | PARTIAL |
| 39 | `Community` | 10.3 | E | `MOB-E-05` | `P1-High` | Appium + API | `GET /api/communities`, `POST /api/communities/{id}/join`, `GET/POST /api/quotes` | READY |
| 40 | `Community variant 2` | 10.3 | E | `MOB-E-06` | `P2-Medium` | Appium + API | `GET /api/quotes`, `POST /api/posts/{id}/reactions`, `POST /api/social/posts/{postId}/tags` | READY |
| 41 | `Notifications` | 12.1 | E | `MOB-E-09` | `P1-High` | Appium + API | `GET /api/notifications`, `PATCH /api/notifications/{id}/read`, `POST /api/notifications/read-all`, `GET /api/broadcasts` | PARTIAL *(no FCM/APNs push)* |
| 42 | `Support` | 12.2 | E | `MOB-E-10` | `P1-High` | Appium + API | `GET /api/faqs`, `POST /api/conversations`, `POST /api/complaints` | READY |
| 43 | `Section` | 11 | E | `MOB-E-07` | `P2-Medium` | Appium + API | `GET /api/categories/{id}/tree`, `GET /api/books?genre=` | READY |
| 44 | `More` | 12.3 | E | `MOB-E-11` | `P1-High` | Appium + API | `GET/PUT /api/settings`, `PUT /api/auth/terms`, `POST /api/auth/logout` | READY |
| 45 | `Philosophy` | 11 | E | `MOB-E-08-01` | `P2-Medium` | Appium + API | `GET /api/books?genre=Philosophy` | READY |
| 46 | `Theatre and Art Section` | 11 | E | `MOB-E-08-02` | `P2-Medium` | Appium + API | `GET /api/books?genre=Theatre+and+Art` | READY |
| 47 | `Rain / Biography` | 11 | E | `MOB-E-08-03` | `P2-Medium` | Appium + API | `GET /api/books?genre=Historical+Memoirs` | READY |
| 48 | `Biography` | 11 | E | `MOB-E-08-04` | `P2-Medium` | Appium + API | `GET /api/books?genre=Biographies` | READY |
| 49 | `Christianity / History` | 11 | E | `MOB-E-08-05` | `P2-Medium` | Appium + API | `GET /api/books?genre=Civilizational+Heritage` | READY |
| 50 | `History` | 11 | E | `MOB-E-08-06` | `P2-Medium` | Appium + API | `GET /api/books?genre=History` | READY |
| 51 | `Library (section)` | 11 | E | `MOB-E-08-07` | `P2-Medium` | Appium + API | `GET /api/books?genre=General+Knowledge` | READY |
| 52 | `Science` | 11 | E | `MOB-E-08-08` | `P2-Medium` | Appium + API | `GET /api/books?genre=Science` | READY |
| 53 | `Poetry` | 11 | E | `MOB-E-08-09` | `P2-Medium` | Appium + API | `GET /api/books?genre=Poetry` | READY |
| 54 | `Community (section)` | 11 | E | `MOB-E-08-10` | `P2-Medium` | Appium + API | `GET /api/communities?categoryId=` | READY |
| 55 | `Sign Up - coordinator` | 1.3 | A | `MOB-A-14` | `P1-High` | Appium + Playwright | `POST /api/auth/register` | PARTIAL *(creates `participant`; admin elevates role)* |
| 56 | `Sign Up - coordinator variant 2` | 1.3 | A | `MOB-A-15` | `P1-High` | Appium + Playwright | `POST /api/coordinator/verifications`, `PUT /api/coordinator/profile` | READY |
| 57 | `Sign In - coordinator` | 1.4 | A | `MOB-A-16` | `P0-Blocker` | Appium + Playwright | `POST /api/auth/login`, `POST /api/auth/login/mfa` | READY |
| 58 | `Sign In - coordinator variant 2` | 1.4 | A | `MOB-A-17` | `P1-High` | Appium + Playwright | `POST /api/auth/login` | READY |
| 59 | `Forgot Password (coordinator)` | 1.5 | A | `MOB-A-18` | `P1-High` | Appium + Playwright | `POST /api/auth/forgot-password` | PARTIAL *(SMTP unconfigured in dev)* |
| 60 | `Forgot Password (coordinator v2)` | 1.5 | A | `MOB-A-19` | `P1-High` | Appium + Playwright | `POST /api/auth/reset-password` | PARTIAL *(SMTP unconfigured in dev)* |

**Mobile Canonical Count Verified: `60 / 60` (`100%`).**

---

## 2. Coordinator Web Management Dashboard — 28 Canonical Figma Frames (`14 × 2 Themes`)

| # | Exact Figma Frame Name | Light Frame ID | Dark Frame ID | Group | Flow | Playwright Test IDs | Priority | Primary `MyApi` Binding | Backend Status |
| :-: | :--- | :---: | :---: | :---: | :-: | :--- | :---: | :--- | :---: |
| 1 | `Main Screen (Overview)` | `WEB-01-L` | `WEB-01-D` | 1 & 8 | F | `WEB-F-01`, `WEB-F-02` | `P0-Blocker` | `GET /api/coordinator/overview`, `PATCH /api/competitions/seasons/{id}/stages/{stageId}`, `PATCH /api/competitions/seasons/{id}/deadlines`, `POST /api/broadcasts`, `GET /api/admin/counters/check` | READY |
| 2 | `Participants Directory` | `WEB-02-L` | `WEB-02-D` | 3 | F | `WEB-F-05` | `P0-Blocker` | `GET /api/coordinator/participants` | READY |
| 3 | `Participant Details` | `WEB-03-L` | `WEB-03-D` | 3 | F | `WEB-F-06` | `P0-Blocker` | `GET /api/coordinator/participants/{userId}`, `PUT .../credentials`, `POST .../notify`, `PATCH .../reclassify`, `PATCH .../status`, `GET .../portfolio/export` | READY |
| 4 | `Governorates Map (Heatmap)` | `WEB-04-L` | `WEB-04-D` | 2 | F | `WEB-F-03` | `P0-Blocker` | `GET /api/governorates`, `GET /api/governorates/stats` (all 27 + 6-tier scale) | READY |
| 5 | `Governorates Ranking Table` | `WEB-05-L` | `WEB-05-D` | 2 | F | `WEB-F-04` | `P1-High` | `GET /api/governorates/stats`, `POST /api/coordinator/reports` (`csv`/`xlsx`) | READY |
| 6 | `Books Management` | `WEB-06-L` | `WEB-06-D` | 4 | F | `WEB-F-07` | `P0-Blocker` | `GET /api/books`, `GET /api/book-submissions`, `PATCH /api/book-submissions/{id}/review` | READY |
| 7 | `Adding Central Books` | `WEB-07-L` | `WEB-07-D` | 4 | F | `WEB-F-08` | `P0-Blocker` | `POST /api/books`, `PUT /api/books/{id}`, `DELETE /api/books/{id}` | READY |
| 8 | `Strategic Reports` | `WEB-08-L` | `WEB-08-D` | 5 | F | `WEB-F-09` | `P1-High` | `POST/GET /api/coordinator/reports`, `GET /api/coordinator/reports/{id}/download` | PARTIAL *(ASCII-only PDF, no Arabic RTL shaping)* |
| 9 | `Complaints Management` | `WEB-09-L` | `WEB-09-D` | 6 | F | `WEB-F-10` | `P0-Blocker` | `GET /api/complaints`, `PATCH /api/complaints/{id}/status` | READY |
| 10 | `Coordinator Live Chat` | `WEB-10-L` | `WEB-10-D` | 7 | F | `WEB-F-11` | `P1-High` | `GET/POST /api/conversations`, `GET/POST /api/conversations/{id}/messages`, `POST /api/broadcasts` | PARTIAL *(REST polling, no SignalR/WS)* |
| 11 | `Coordinator Profile Screen` | `WEB-11-L` | `WEB-11-D` | 8 | F | `WEB-F-12` | `P1-High` | `GET/PUT /api/coordinator/profile`, `GET /api/coordinator/assignments` | READY |
| 12 | `Coordinator Notifications` | `WEB-12-L` | `WEB-12-D` | 8 | F | `WEB-F-13` | `P1-High` | `GET /api/notifications`, `GET /api/admin/audit-logs`, `GET /api/admin/notification-audit` | READY |
| 13 | `Coordinator Sign In` | `WEB-13-L` | `WEB-13-D` | 9 | A | `WEB-A-01` | `P0-Blocker` | `POST /api/auth/login`, `POST /api/auth/login/mfa` | READY |
| 14 | `Coordinator Password Reset` | `WEB-14-L` | `WEB-14-D` | 9 | A | `WEB-A-02` | `P1-High` | `POST /api/auth/forgot-password`, `POST /api/auth/reset-password` | PARTIAL *(SMTP unconfigured in dev)* |

**Dashboard Canonical Count Verified: `14 × 2 (Light + Dark) = 28 / 28` (`100%`).**
**Ecosystem Total Verified: `60 + 28 = 88 / 88` (`100%`).**

---

## 3. Additional Prompt / Body-Text Variant Reconciliation

These names appear in the PDF body text or user prompt alongside the 88 canonical matrix rows and are explicitly covered inside the test plan:

| Narrative / Prompt Name | Mapped Canonical Row | Test ID |
| :--- | :--- | :--- |
| `Sign In variant 2` | Mobile #7 `Sign In` | `MOB-A-09` |
| `Forgot Password variant 2` | Mobile #8 `Forgot Password` | `MOB-A-10b` |
| `Community variant 3` | Mobile #39–40 `Community` / `variant 2` | `MOB-E-06b` |
| `Settings` & `Policies` | Mobile #44 `More` (Group 12.3) | `MOB-E-11b` |
| `System Controls` & `Sidebar` | Dashboard #1 `Main Screen (Overview)` (Group 8) | `WEB-F-01`, `WEB-F-14` |
| `Dashboard Notifications` | Dashboard #12 `Coordinator Notifications` | `WEB-F-13` |
| `Messaging` | Dashboard #10 `Coordinator Live Chat` | `WEB-F-11` |
