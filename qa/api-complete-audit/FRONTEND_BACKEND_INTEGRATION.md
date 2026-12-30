# Frontend & Backend Integration Audit

## Repository Availability
- **Frontend source code:** **NOT PRESENT** in `c:\Users\basan\Desktop\New folder\MyApi` (no `.dart`, `.tsx`, `.jsx`, `.vue`, `.svelte`, `pubspec.yaml`, or `package.json` files found outside `bin`/`obj`).
- **Status:** Client-side request/response parsing checks are **NOT EXECUTED** because the mobile/dashboard frontend repository is unavailable.

## NRP Specification Screen-to-API Mapping (Reference)
Mapped against the uploaded National Reading Project specification (`60` participant mobile screens + `28` coordinator dashboard screens):

| Feature Group | App Surface | Backend Endpoints | Status |
| :--- | :--- | :--- | :--- |
| Auth, Registration, Reset, MFA, Terms | Mobile + Dashboard | `/api/auth/*` (18 ops) | **Mapped** (live email/SMS OTP provider pending) |
| Institutional Profile & Lookup | Mobile + Dashboard | `/api/governorates`, `/api/administrations`, `/api/institutions/*`, `/api/profile/institutional` | **Mapped** |
| Catalog, Search, Genres, Authors | Mobile + Dashboard | `/api/books/*`, `/api/books/catalog`, `/api/authors/*`, `/api/categories/*` | **Mapped** (fix `BUG-008` ISBN contract & `BUG-012` username leak) |
| Personal Library, Shelves, Progress | Mobile | `/api/books/my/*`, `/api/books/{id}/progress`, `/api/shelves/*`, `/api/books/{id}/shelf` | **Mapped** (fix `BUG-011` `currentPage > pageCount`) |
| Bookmarks, Highlights, Notes | Mobile | `/api/annotations/*` (+ 3 views) | **Mapped** |
| Book Comments & Reviews | Mobile + Dashboard | `/api/books/{id}/comments`, `/api/comments/{id}`, `/api/books/{id}/reviews`, `/api/reviews/{id}` | **Partial** (no edit comment endpoint; `BUG-012` username masking) |
| Book Submissions (Add New Book) | Mobile + Dashboard | `/api/book-submissions/*` | **Mapped** |
| Competition Lifecycle & Portfolio | Mobile + Dashboard | `/api/competitions/*` (21 ops) | **Mapped** |
| Official Judging Committees & Scores | Dashboard | `/api/evaluations/*` (15 ops) | **Mapped — Fix `BUG-005` & `BUG-010` before integration** |
| Achievements, Challenges, Streaks, XP | Mobile | `/api/achievements`, `/api/challenges/*`, `/api/activity/*` | **Mapped** |
| Communities, Clubs, Polls, Tags, Quotes | Mobile + Dashboard | `/api/communities/*`, `/api/posts/*`, `/api/threads/*`, `/api/quotes/*`, `/api/social/*` | **Mapped — Fix `BUG-006` & `BUG-007`** |
| Notifications, DMs & Broadcasts | Mobile + Dashboard | `/api/notifications/*`, `/api/conversations/*`, `/api/broadcasts/*` | **Mapped — Fix `BUG-009`** |
| AI Interview Simulator | Mobile | `/api/ai/sessions/*`, `/api/ai/recommendations/logs` | **Mapped** (`local_rubric` fallback until LLM/STT keys set) |
| Complaints & Appeals | Mobile + Dashboard | `/api/complaints/*` | **Mapped** |
| File Uploads | Mobile + Dashboard | `/api/files/upload`, `/api/files/{id}/content`, `/api/files/large/*` | **Mapped — CRITICAL: Fix `BUG-001`, `BUG-002`, `BUG-004` first** |
| Coordinator Ops & Reports | Dashboard | `/api/coordinator/*` | **Mapped — Fix `BUG-003` first** |
| Offline Sync & Moderation | Mobile + Dashboard | `/api/sync/*`, `/api/reports/*` | **Mapped** |
| Admin Ops & Monitoring | Dashboard | `/api/admin/*`, `/api/analytics/*`, `/api/api-keys/*` | **Mapped** |
| Real-time WebSockets / Push | Mobile + Dashboard | *(none — REST polling only)* | **Not Implemented** |
| Arabic RTL PDF Export | Dashboard | `GET /api/coordinator/reports/{id}/download` | **Partial** (ASCII-only PDF 1.4) |
