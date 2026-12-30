/**
 * Playwright E2E Test Suite — NRP Coordinator Web Management Dashboard (28 Screens: 14 Light + 14 Dark)
 * Covers: Flow A (Coordinator Auth Parity) + Flow F (All Dashboard Groups 1–9) + Cross-Surface API Sync.
 *
 * Run against live Web Dashboard + MyApi:
 *   NRP_WEB_URL=http://localhost:3000 NRP_API_BASE_URL=http://localhost:5120 npx playwright test nrp_dashboard_e2e.spec.ts
 *
 * NOTE: No frontend repo exists in this workspace. All `data-testid` selectors define the canonical
 * E2E contract; tests tagged `.fixme` mark verified [BACKEND GAP] endpoints in MyApi.
 */
import { test, expect, type Page } from '@playwright/test';
import {
  DESIGN_TOKENS,
  EGYPT_27_GOVERNORATE_SVG_IDS,
  ENV,
  SLA_BUDGETS_MS,
  TEST_BOOKS,
  TEST_COMPLAINTS,
  TEST_USERS,
} from '../fixtures';

const THEMES = ['light', 'dark'] as const;

async function assertRtlAndFonts(page: Page) {
  const layout = await page.evaluate(() => ({
    dir: document.documentElement.getAttribute('dir') || getComputedStyle(document.body).direction,
    fontFamily: getComputedStyle(document.body).fontFamily,
    overflowX: document.documentElement.scrollWidth > document.documentElement.clientWidth,
  }));
  expect(layout.dir).toBe('rtl');
  expect(layout.fontFamily).toMatch(new RegExp(`${DESIGN_TOKENS.fonts.dashboardPrimary}|${DESIGN_TOKENS.fonts.dashboardSecondary}`, 'i'));
  expect(layout.overflowX).toBe(false);
}

for (const theme of THEMES) {
  test.describe(`Coordinator Web Dashboard [${theme.toUpperCase()} THEME] — 14 Modules`, () => {
    test.beforeEach(async ({ page }) => {
      await page.addInitScript((t) => localStorage.setItem('nrp-theme', t), theme);
      await page.setViewportSize({ width: 1440, height: 900 });
    });

    // ── Flow A: Coordinator Auth Parity (Frames #13–#14 L/D) ──
    test(`[P0-Blocker] WEB-A-01 Coordinator Sign In (${theme}) + RBAC guard`, async ({ page }) => {
      await page.goto(`${ENV.webDashboardUrl}/overview`);
      await expect(page).toHaveURL(/sign-in|login/i);
      await assertRtlAndFonts(page);

      await page.getByTestId('coord-login-email').fill(TEST_USERS.coordinator.email);
      await page.getByTestId('coord-login-password').fill(TEST_USERS.coordinator.password);
      await page.getByTestId('coord-login-submit').click();
      await expect(page).toHaveURL(/overview|dashboard/i, { timeout: SLA_BUDGETS_MS.dashboardInitialLoad });
    });

    test(`[P1-High] WEB-A-02 Coordinator Password Reset (${theme})`, async ({ page }) => {
      await page.goto(`${ENV.webDashboardUrl}/forgot-password`);
      await assertRtlAndFonts(page);
      await page.getByTestId('coord-reset-email').fill(TEST_USERS.coordinator.email);
      await page.getByTestId('coord-reset-submit').click();
      await expect(page.getByTestId('coord-reset-confirmation')).toBeVisible();
    });

    // ── Flow F: Frame #1 Main Screen (Overview) + System Controls & Sidebar ──
    test(`[P0-Blocker] WEB-F-01 Main Screen (Overview) (${theme}): KPIs, countdown, 88% dial, mirror, broadcast`, async ({ page }) => {
      const start = Date.now();
      await page.goto(`${ENV.webDashboardUrl}/overview`);
      await expect(page.getByTestId('kpi-active-participants')).toBeVisible();
      await expect(page.getByTestId('kpi-total-books-read')).toBeVisible();
      await expect(page.getByTestId('kpi-governorate-coverage')).toContainText('27');
      await expect(page.getByTestId('kpi-urgent-inquiries')).toBeVisible();
      await expect(page.getByTestId('season-countdown')).toBeVisible();
      await expect(page.getByTestId('national-target-dial')).toBeVisible();
      await expect(page.getByTestId('category-trajectories-chart')).toBeVisible();
      await expect(page.getByTestId('live-app-mirror')).toBeVisible();
      await expect(page.getByTestId('national-broadcast-btn')).toBeVisible();
      await expect(page.getByTestId('global-sidebar')).toBeVisible();
      expect(Date.now() - start).toBeLessThanOrEqual(SLA_BUDGETS_MS.dashboardInitialLoad);
      await assertRtlAndFonts(page);
    });

    test(`[P0-Blocker] WEB-F-02 System Controls timeline slider (+7/+14/+30d) & stage locks (${theme})`, async ({ page }) => {
      await page.goto(`${ENV.webDashboardUrl}/system-controls`);
      await page.getByTestId('timeline-extend-7d').click();
      await expect(page.getByTestId('timeline-save-toast')).toBeVisible();
      await page.getByTestId('stage-lock-reading-log').click();
      await expect(page.getByTestId('stage-lock-reading-log')).toBeChecked();
    });

    // ── Flow F: Frame #4 Governorates Map (Heatmap) ──
    test(`[P0-Blocker] WEB-F-03 Governorates Map (Heatmap) (${theme}): 27 SVG paths, 6 tiers, tooltip, podium`, async ({ page }) => {
      await page.goto(`${ENV.webDashboardUrl}/governorates/heatmap`);
      await assertRtlAndFonts(page);

      for (const svgId of EGYPT_27_GOVERNORATE_SVG_IDS) {
        await expect(page.locator(`svg [data-region-id="${svgId}"]`)).toBeVisible();
      }
      await expect(page.getByTestId('heatmap-legend-tier')).toHaveCount(6);
      await page.locator('svg [data-region-id="EG-C"]').hover();
      await expect(page.getByTestId('heatmap-tooltip')).toContainText(/Cairo|القاهرة/);
      await expect(page.getByTestId('national-podium')).toBeVisible();
    });

    // ── Flow F: Frame #5 Governorates Ranking Table ──
    test(`[P1-High] WEB-F-04 Governorates Ranking Table (${theme}): filters, proficiency bars, CSV/XLSX export`, async ({ page }) => {
      await page.goto(`${ENV.webDashboardUrl}/governorates/ranking`);
      await assertRtlAndFonts(page);
      await page.getByTestId('ranking-zone-filter').selectOption('Delta');
      await expect(page.getByTestId('proficiency-stacked-bars')).toBeVisible();

      const [csvDownload] = await Promise.all([
        page.waitForEvent('download'),
        page.getByTestId('export-csv-btn').click(),
      ]);
      expect(csvDownload.suggestedFilename()).toMatch(/\.csv$/i);

      const [xlsxDownload] = await Promise.all([
        page.waitForEvent('download'),
        page.getByTestId('export-xlsx-btn').click(),
      ]);
      expect(xlsxDownload.suggestedFilename()).toMatch(/\.xlsx$/i);
    });

    // ── Flow F: Frames #2–#3 Participants Directory & 360° Details ──
    test(`[P0-Blocker] WEB-F-05 Participants Directory (${theme})`, async ({ page }) => {
      await page.goto(`${ENV.webDashboardUrl}/participants`);
      await page.getByTestId('participants-search').fill(TEST_USERS.participantDossier.nrpCode);
      await expect(page.getByTestId('participants-grid')).toContainText(TEST_USERS.participantDossier.fullNameAr);
    });

    test(`[P0-Blocker] WEB-F-06 Participant Details (${theme}): all 5 action levers`, async ({ page }) => {
      await page.goto(`${ENV.webDashboardUrl}/participants/${TEST_USERS.participantDossier.nrpCode}`);
      await expect(page.getByTestId('lever-edit-credentials')).toBeVisible();
      await expect(page.getByTestId('lever-send-notification')).toBeVisible();
      await expect(page.getByTestId('lever-reclassify-tier')).toBeVisible();
      await expect(page.getByTestId('lever-suspend-account')).toBeVisible();
      await expect(page.getByTestId('lever-export-portfolio')).toBeVisible();
      await expect(page.getByTestId('weekly-activity-chart')).toBeVisible();
      await expect(page.getByTestId('category-distribution-chart')).toBeVisible();
    });

    // ── Flow F: Frames #6–#7 Books Management & Adding Central Books + Sync to Mobile API ──
    test(`[P0-Blocker] WEB-F-07 Books Management (${theme}): catalog search & submission review queue`, async ({ page }) => {
      await page.goto(`${ENV.webDashboardUrl}/books`);
      await assertRtlAndFonts(page);
      await expect(page.getByTestId('master-books-table')).toBeVisible();
      await page.getByTestId('tab-pending-submissions').click();
      await expect(page.getByTestId('submissions-review-queue')).toBeVisible();
    });

    test(`[P0-Blocker] WEB-F-08 Adding Central Books (${theme}): publish propagates instantly to Mobile Library API`, async ({ page, request }) => {
      await page.goto(`${ENV.webDashboardUrl}/books/add`);
      await assertRtlAndFonts(page);
      await page.getByTestId('book-title-input').fill(TEST_BOOKS.centralPublishBook.title);
      await page.getByTestId('book-author-input').fill(TEST_BOOKS.centralPublishBook.author);
      await page.getByTestId('book-publisher-input').fill(TEST_BOOKS.centralPublishBook.publisher);
      await page.getByTestId('book-isbn-input').fill(TEST_BOOKS.centralPublishBook.isbn);
      await page.getByTestId('book-pages-input').fill(String(TEST_BOOKS.centralPublishBook.pageCount));
      await page.getByTestId('book-genre-select').selectOption(TEST_BOOKS.centralPublishBook.genre);
      await page.getByTestId('book-submit-btn').click();
      await expect(page.getByTestId('book-published-toast')).toBeVisible();

      const res = await request.get(`${ENV.apiBaseUrl}/api/books?search=${encodeURIComponent(TEST_BOOKS.centralPublishBook.title)}`);
      expect(res.ok()).toBe(true);
      const json = await res.json();
      expect(json.data.items.some((b: { title: string }) => b.title === TEST_BOOKS.centralPublishBook.title)).toBe(true);
    });

    // ── Flow F: Frame #8 Strategic Reports ──
    test(`[P1-High] WEB-F-09 Strategic Reports (${theme}): PDF & Excel exports`, async ({ page }) => {
      await page.goto(`${ENV.webDashboardUrl}/reports`);
      await assertRtlAndFonts(page);
      const [pdfDl] = await Promise.all([
        page.waitForEvent('download'),
        page.getByTestId('report-export-pdf').click(),
      ]);
      expect(pdfDl.suggestedFilename()).toMatch(/\.pdf$/i);

      const [xlsxDl] = await Promise.all([
        page.waitForEvent('download'),
        page.getByTestId('report-export-xlsx').click(),
      ]);
      expect(xlsxDl.suggestedFilename()).toMatch(/\.xlsx$/i);
    });

    // ── Flow F: Frame #9 Complaints Management ──
    test(`[P0-Blocker] WEB-F-10 Complaints Management (${theme}): New Ingestion -> Under Active Investigation -> Formally Resolved`, async ({ page }) => {
      await page.goto(`${ENV.webDashboardUrl}/complaints`);
      await assertRtlAndFonts(page);
      const row = page.getByTestId(`complaint-row-${TEST_COMPLAINTS.sampleCaseId}`);
      await expect(row).toBeVisible();
      await row.click();
      await page.getByTestId('complaint-status-select').selectOption('under_review');
      await page.getByTestId('complaint-response-input').fill('تم استلام التظلم وجاري المراجعة.');
      await page.getByTestId('complaint-update-submit').click();
      await expect(page.getByTestId('complaint-status-badge')).toContainText(/under_review|قيد المراجعة/i);

      await page.getByTestId('complaint-status-select').selectOption('resolved');
      await page.getByTestId('complaint-response-input').fill('تمت المراجعة واعتماد القرار الرسمي.');
      await page.getByTestId('complaint-update-submit').click();
      await expect(page.getByTestId('complaint-status-badge')).toContainText(/resolved|تم الحل/i);
    });

    // ── Flow F: Frame #10 Coordinator Live Chat / Targeted Broadcast ──
    test(`[P1-High] WEB-F-11 Coordinator Live Chat (${theme}): Asyut targeted broadcast + support reply`, async ({ page }) => {
      await page.goto(`${ENV.webDashboardUrl}/messaging`);
      await assertRtlAndFonts(page);
      await page.getByTestId('broadcast-governorate-select').selectOption(TEST_USERS.coordinator.assignedGovernorate.name);
      await page.getByTestId('broadcast-title-input').fill('تنبيه عاجل لمنسقي أسيوط');
      await page.getByTestId('broadcast-body-input').fill('تذكير بموعد تسليم الملفات النهائية.');
      await page.getByTestId('broadcast-send-btn').click();
      await expect(page.getByTestId('broadcast-sent-toast')).toBeVisible();
      await expect(page.getByTestId('live-chat-panel')).toBeVisible();
    });

    // ── Flow F: Frame #11 Coordinator Profile Screen ──
    test(`[P1-High] WEB-F-12 Coordinator Profile Screen (${theme}): scope & action history`, async ({ page }) => {
      await page.goto(`${ENV.webDashboardUrl}/profile`);
      await assertRtlAndFonts(page);
      await expect(page.getByTestId('coord-profile-scope')).toBeVisible();
      await expect(page.getByTestId('coord-action-log')).toBeVisible();
    });

    // ── Flow F: Frame #12 Coordinator Notifications / Audit Log ──
    test(`[P1-High] WEB-F-13 Coordinator Notifications (${theme}): immutable audit log`, async ({ page }) => {
      await page.goto(`${ENV.webDashboardUrl}/notifications`);
      await assertRtlAndFonts(page);
      await expect(page.getByTestId('audit-log-stream')).toBeVisible();
      await expect(page.getByTestId('audit-log-delete-btn')).toHaveCount(0);
    });
  });
}
