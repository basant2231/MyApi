# Authorization Test Matrix — Live 5-Role Verification

- **Matrix Cells Executed:** `60` · **`60` passed (`100%`)**
- **Roles Tested:** `Guest` (no token), `Participant` (`qa_part1`), `Coordinator` (`qa_coord`), `Evaluator` (`qa_eval`), `Admin` (`qa_admin`).

| Method & Endpoint | Guest | Participant | Coordinator | Evaluator | Admin |
| :--- | :---: | :---: | :---: | :---: | :---: |
| `GET /api/books` | PASS (`200`/200) | PASS (`200`/200) | PASS (`200`/200) | PASS (`200`/200) | PASS (`200`/200) |
| `GET /api/governorates` | PASS (`200`/200) | PASS (`200`/200) | PASS (`200`/200) | PASS (`200`/200) | PASS (`200`/200) |
| `GET /api/admin/counters/check` | PASS (`401`/401) | PASS (`403`/403) | PASS (`200`/200) | PASS (`403`/403) | PASS (`200`/200) |
| `GET /api/admin/audit-logs` | PASS (`401`/401) | PASS (`403`/403) | PASS (`403`/403) | PASS (`403`/403) | PASS (`200`/200) |
| `GET /api/complaints` | PASS (`401`/401) | PASS (`403`/403) | PASS (`200`/200) | PASS (`403`/403) | PASS (`200`/200) |
| `GET /api/book-submissions` | PASS (`401`/401) | PASS (`403`/403) | PASS (`200`/200) | PASS (`403`/403) | PASS (`200`/200) |
| `GET /api/coordinator/verifications` | PASS (`401`/401) | PASS (`403`/403) | PASS (`403`/403) | PASS (`403`/403) | PASS (`200`/200) |
| `GET /api/coordinator/assignments` | PASS (`401`/401) | PASS (`403`/403) | PASS (`200`/200) | PASS (`403`/403) | PASS (`200`/200) |
| `GET /api/evaluations/assignments` | PASS (`401`/401) | PASS (`403`/403) | PASS (`200`/200) | PASS (`403`/403) | PASS (`200`/200) |
| `GET /api/reports` | PASS (`401`/401) | PASS (`403`/403) | PASS (`200`/200) | PASS (`403`/403) | PASS (`200`/200) |
| `GET /api/analytics/events` | PASS (`401`/401) | PASS (`403`/403) | PASS (`403`/403) | PASS (`403`/403) | PASS (`200`/200) |
| `GET /api/admin/ai-request-logs` | PASS (`401`/401) | PASS (`403`/403) | PASS (`403`/403) | PASS (`403`/403) | PASS (`200`/200) |

## Additional Targeted AuthZ & IDOR Probes Executed

| Probe | Actual Status | Verdict | Note |
| :--- | :---: | :---: | :--- |
| `PUT /api/coordinator/profile` as `participant` | `403` | **PASS** | Fixed by `RequireCoordinatorOrAdmin` policy (`BUG-003`) |
| `GET /api/files/{id}/content` (private) as unauthenticated | `401` | **PASS** | Fixed by removing `[Produces("application/octet-stream")]` (`BUG-002`) |
| `GET /api/files/{id}/content` (private `complaint_attachment`) as other `participant` | `403` | **PASS** | Fixed via `assets.owner_user_id` + owner/staff check (`BUG-001`) |
| `GET /api/files/large` as other `participant` | `200` (0 leaked) | **PASS** | Fixed via `FORCE RLS` + owner/staff filter (`BUG-004`) |
| `GET /api/broadcasts` as `participant` | `200` (0 leaked) | **PASS** | Fixed via `broadcast_recipients` scoping (`BUG-009`) |
| `POST /api/communities/{id}/posts` (moderated) as non-member | `403` | **PASS** | Fixed via active membership guard (`BUG-006`) |
| `POST /api/social/posts/{id}/tags` as non-owner | `403` | **PASS** | Fixed via post ownership/staff guard (`BUG-007`) |
| `PUT /api/reviews/{id}` as other `participant` | `403` | **PASS** | Fixed via `nrp_get_public_usernames(...)` (`BUG-012`) |
| `DELETE /api/reviews/{id}` as other `participant` | `403` | **PASS** | Ownership enforced |
| `DELETE /api/comments/{id}` as other `participant` | `403` | **PASS** | Ownership enforced |
| `PUT /api/annotations/{id}` as other `participant` | `404` | **PASS** | Blocked by owner scope + RLS |
| `GET /api/complaints/{id}` as other `participant` | `404` | **PASS** | Blocked by owner scope + RLS |
| `GET /api/conversations/{id}/messages` as other `participant` | `404` | **PASS** | Blocked by RLS |
| `GET /api/ai/sessions/{id}` as other `participant` | `404` | **PASS** | Blocked by RLS |
| `GET /api/competitions/registrations/{id}/stage-history` as other `participant` | `200` (`[]`) | **PASS** | Filtered empty by RLS |
| `POST /api/evaluations` as `participant` | `403` | **PASS** | Blocked by `RequireEvaluatorOrAdmin` |
| `GET /api/admin/audit-logs` as `coordinator` / `evaluator` | `403` / `403` | **PASS** | Admin-only policy enforced |
| `POST /api/admin/views/refresh` as `coordinator` | `403` | **PASS** | Admin-only policy + DB guard enforced |
| `DELETE /api/categories/1` as `coordinator` | `403` | **PASS** | Admin-only policy enforced |
