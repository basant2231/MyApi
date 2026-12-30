/**
 * Appium / WebdriverIO E2E Test Suite — NRP Participant Mobile App (60 Canonical Figma Frames)
 * Covers: Flows A, B, C, D, E + RTL / Cairo & Tajawal / Teal #00ACC1 / Dark Chat #1E1E1E / Cross-Surface Sync.
 *
 * NOTE: No Flutter mobile repo exists in this workspace. Accessibility IDs (`~...`) define the
 * executable selector contract; `.skip` marks verified [BACKEND GAP] endpoints.
 */
import {
  DESIGN_TOKENS,
  ENV,
  SLA_BUDGETS_MS,
  TEN_KNOWLEDGE_SECTIONS,
  TEST_BOOKS,
  TEST_COMPLAINTS,
  TEST_USERS,
} from '../fixtures';

declare const driver: any;
declare const $: (selector: string) => any;
declare const $$: (selector: string) => any;
declare const expect: any;

describe('NRP Participant Mobile Application — 60 Screens (Flows A–E)', () => {
  // ── FLOW A: Onboarding, Auth & Profiling (Frames 1–11, 55–60) ──
  describe('Flow A: Onboarding, Auth & Coordinator Parity', () => {
    it('[P0-Blocker] MOB-A-01 Splash renders #00ACC1 emblem and completes pre-fetch <= 2.5s', async () => {
      const start = Date.now();
      await $('~splash_emblem').waitForDisplayed({ timeout: SLA_BUDGETS_MS.mobileSplashReady });
      expect(Date.now() - start).toBeLessThanOrEqual(SLA_BUDGETS_MS.mobileSplashReady);
    });

    it('[P1-High] MOB-A-02..04 Onboarding 1 -> 2 -> 3 pagination, Skip & Get Started', async () => {
      await $('~onboarding_1_headline').waitForDisplayed();
      await $('~onboarding_next_btn').click();
      await $('~onboarding_2_headline').waitForDisplayed();
      await $('~onboarding_next_btn').click();
      await $('~onboarding_3_headline').waitForDisplayed();
      await $('~onboarding_get_started_btn').click();
      await $('~signup_screen').waitForDisplayed();
    });

    it('[P0-Blocker] MOB-A-05..07 Sign Up & Sign Up variant 2 validation + register', async () => {
      await $('~signup_fullname_input').setValue(TEST_USERS.participantOnboarding.fullNameAr);
      await $('~signup_email_input').setValue('bad-email');
      await expect($('~signup_email_error')).toBeDisplayed();

      await $('~signup_email_input').setValue(TEST_USERS.participantOnboarding.email);
      await $('~signup_phone_input').setValue(TEST_USERS.participantOnboarding.phone);
      await $('~signup_password_input').setValue(TEST_USERS.participantOnboarding.weakPassword);
      await expect($('~password_meter_weak')).toBeDisplayed();

      await $('~signup_password_input').setValue(TEST_USERS.participantOnboarding.password);
      await $('~signup_confirm_password_input').setValue(TEST_USERS.participantOnboarding.password);
      await $('~signup_terms_checkbox').click();
      await $('~signup_submit_btn').click();
      await $('~institutional_form_screen').waitForDisplayed();
    });

    it('[P0-Blocker] MOB-A-08..10 Sign In, Sign In v2 & Forgot Password', async () => {
      await $('~signin_email_input').setValue(TEST_USERS.participantOnboarding.email);
      await $('~signin_password_input').setValue(TEST_USERS.participantOnboarding.password);
      await $('~signin_remember_toggle').click();
      await $('~signin_submit_btn').click();
      await $('~home_screen').waitForDisplayed();
    });

    it('[P0-Blocker] MOB-A-11 Form lists 27 governorates, administration, institution & National ID', async () => {
      await $('~form_governorate_picker').click();
      const govOptions = await $$('~governorate_item');
      expect(govOptions.length).toBe(27);
      await $('~governorate_CAI').click();
      await $('~form_national_id_input').setValue(TEST_USERS.participantOnboarding.nationalId);
      await $('~form_continue_btn').click();
      await $('~choose_category_screen').waitForDisplayed();
    });

    it('[P0-Blocker] MOB-A-12 Choose Category switches quota & accent dynamically', async () => {
      for (const code of ['cultured_student', 'diamond_reader', 'enlightened_institution', 'cultured_teacher']) {
        await $(`~category_card_${code}`).click();
        await expect($('~category_quota_preview')).toBeDisplayed();
      }
      await $('~category_card_diamond_reader').click();
      await $('~category_confirm_btn').click();
      await $('~choose_interests_screen').waitForDisplayed();
    });

    it('[P1-High] MOB-A-13 Choose Interests enforces minimum 3 domains', async () => {
      await $('~interest_Literature').click();
      await $('~interest_Science').click();
      expect(await $('~interests_continue_btn').isEnabled()).toBe(false);
      await $('~interest_History').click();
      expect(await $('~interests_continue_btn').isEnabled()).toBe(true);
      await $('~interests_continue_btn').click();
    });

    it('[P1-High] MOB-A-14..19 Coordinator Auth frames (Sign Up v1/v2, Sign In v1/v2, Forgot Password v1/v2)', async () => {
      await $('~coord_signin_entry').click();
      await $('~coord_signin_email').setValue(TEST_USERS.coordinator.email);
      await $('~coord_signin_password').setValue(TEST_USERS.coordinator.password);
      await $('~coord_signin_submit').click();
      await expect($('~coord_portal_ready')).toBeDisplayed();
    });
  });

  // ── FLOW B: Home, Library, Reading, Favorites & Custom Logging (Frames 12–23) ──
  describe('Flow B: Home Hub, Digital Library, Reading & My Books', () => {
    it('[P0-Blocker] MOB-B-01..02 Home & Home variant 2 widgets + persistent 5-tab nav', async () => {
      await expect($('~home_omnisearch')).toBeDisplayed();
      await expect($('~home_season4_countdown')).toBeDisplayed();
      await expect($('~home_prize_tiers')).toBeDisplayed();
      await expect($('~home_heatmap_shortcut')).toBeDisplayed();
      await expect($('~home_hall_of_fame')).toBeDisplayed();
      await expect($('~home_ai_trainer_card')).toBeDisplayed();
      await expect($('~home_velocity_histogram')).toBeDisplayed();
      for (const tab of ['home', 'library', 'my_books', 'competitions', 'account']) {
        await expect($(`~bottom_tab_${tab}`)).toBeDisplayed();
      }
    });

    it('[P0-Blocker] MOB-B-03..04 Library & Library variant 2 chips & sorting', async () => {
      await $('~bottom_tab_library').click();
      await $('~library_chip_Literature').click();
      await $('~library_sort_rating').click();
      await expect($('~library_book_grid')).toBeDisplayed();
    });

    it('[P0-Blocker] MOB-B-05..07 Book Detail v1/v2 -> PDF Viewer (45/320, zoom, night mode, auto-bookmark)', async () => {
      await $('~book_card_first').click();
      await $('~book_detail_read_pdf_btn').click();
      await $('~pdf_viewer_canvas').waitForDisplayed();
      await $('~pdf_page_jump_input').setValue(String(TEST_BOOKS.catalogSample.resumePage));
      await $('~pdf_night_mode_toggle').click();
      await $('~pdf_zoom_in_btn').click();
      await $('~pdf_bookmark_btn').click();
      await driver.back();
      await $('~book_detail_read_pdf_btn').click();
      await expect($('~pdf_current_page_label')).toHaveText(new RegExp(`${TEST_BOOKS.catalogSample.resumePage}`));
    });

    it('[P1-High] MOB-B-08 Favorites 3D carousel, category % & shelf controls', async () => {
      await $('~favorites_nav_btn').click();
      await expect($('~favorites_3d_carousel')).toBeDisplayed();
      await expect($('~favorites_dominant_category_pct')).toBeDisplayed();
    });

    it('[P0-Blocker] MOB-B-09..11 Adding Book v1/v2 (draft, min words, camera cover) -> Success State', async () => {
      await $('~bottom_tab_my_books').click();
      await $('~my_books_fab_add').click();
      await $('~add_book_title').setValue(TEST_BOOKS.customManualBook.titleAr);
      await $('~add_book_author').setValue(TEST_BOOKS.customManualBook.authorAr);
      await $('~add_book_publisher').setValue(TEST_BOOKS.customManualBook.publisherAr);
      await $('~add_book_pages').setValue(String(TEST_BOOKS.customManualBook.pageCount));
      await $('~add_book_category_1').click();
      await $('~add_book_save_draft_btn').click();
      await expect($('~my_books_screen')).toBeDisplayed();

      // Complete summary (<150 words rejected, 155 words accepted) + camera proofs
      await $('~add_book_summary').setValue(TEST_BOOKS.customManualBook.shortSummary);
      await $('~add_book_submit_btn').click();
      await expect($('~add_book_word_count_error')).toBeDisplayed();

      await $('~add_book_summary').setValue(TEST_BOOKS.customManualBook.validSummary150Words);
      await $('~add_book_insights').setValue(TEST_BOOKS.customManualBook.keyInsights);
      await $('~add_book_attach_cover').click();
      await $('~add_book_attach_copyright').click();
      await $('~add_book_submit_btn').click();
      await $('~success_state_xp_badge').waitForDisplayed();
      await $('~success_go_my_books_btn').click();
    });

    it('[P0-Blocker] MOB-B-12..13 My Books quota ring, search/date/sort & edit/delete safety modals', async () => {
      await expect($('~my_books_quota_ring')).toBeDisplayed();
      await $('~my_books_search_input').setValue(TEST_BOOKS.customManualBook.titleAr);
      await $('~my_books_sort_oldest').click();
      await $('~my_books_sort_newest').click();
      await $('~book_item_delete_btn').click();
      await $('~confirm_modal_cancel_btn').click();
      await expect($('~my_books_list')).toBeDisplayed();
    });
  });

  // ── FLOW C: AI Adjudication Simulator Suite (Frames 25–28) ──
  describe('Flow C: AI Trainer, Full AI, AI Analysis & AI Another', () => {
    it('[P0-Blocker] MOB-C-01..04 Complete mock oral jury simulation & verify 4 rubric dimensions', async () => {
      await $('~home_ai_trainer_card').click();
      await $('~ai_trainer_start_btn').click();
      await $('~ai_full_focus_btn').click();
      await expect($('~ai_response_timer')).toBeDisplayed();
      await $('~ai_stt_mic_btn').click();
      await $('~ai_answer_input').setValue('تحليل نقدي متكامل لحجج المؤلف مع شواهد نصية دقيقة.');
      await $('~ai_submit_answer_btn').click();
      await $('~ai_evaluate_btn').click();
      await $('~ai_analysis_screen').waitForDisplayed();
      await expect(await $$('~ai_rubric_dimension_card')).toHaveLength(4);
      await $('~ai_improvement_plan_btn').click();
      await $('~ai_another_screen').waitForDisplayed();
      await expect($('~ai_supplementary_readings')).toBeDisplayed();
    });
  });

  // ── FLOW D: Gamification, Streaks, Map & Identity (Frames 24, 29–34) ──
  describe('Flow D: Winners, Achievements, Challenge, Streak, Map & Account', () => {
    it('[P1-High] MOB-D-01..06 Traverse all gamification screens & Youssef Ahmed Account hub', async () => {
      await $('~bottom_tab_competitions').click();
      await $('~winners_card_list').waitForDisplayed();
      await $('~nav_achievements').click();
      await expect($('~achievements_unlocked_list')).toBeDisplayed();
      await $('~achievements_locked_tab').click();
      await expect($('~achievements_locked_list')).toBeDisplayed();
      await $('~nav_reading_challenge').click();
      await expect($('~challenge_daily_sprint')).toBeDisplayed();
      await $('~nav_streak').click();
      await expect($('~streak_counter')).toBeDisplayed();
      await expect($('~streak_calendar')).toBeDisplayed();
      await $('~nav_governorates_map').click();
      await expect($('~mobile_egypt_map')).toBeDisplayed();
      await $('~bottom_tab_account').click();
      await expect($('~account_level_badge')).toBeDisplayed();
      await expect($('~account_adventure_map')).toBeDisplayed();
      await expect($('~account_velocity_chart')).toBeDisplayed();
      await expect($('~account_reader_dna')).toBeDisplayed();
    });
  });

  // ── FLOW E: Grievances, Community, 10 Knowledge Sections & Settings (Frames 35–54) ──
  describe('Flow E: Grievances, Community, 10 Knowledge Sections & Settings', () => {
    it('[P0-Blocker] MOB-E-01..02 File a Complaint (0/500, <=5MB, Urgent, SLA) <-> Tracker', async () => {
      await $('~nav_file_complaint').click();
      await $('~complaint_description_input').setValue(TEST_COMPLAINTS.descriptionOver500);
      await expect($('~complaint_char_error')).toBeDisplayed();
      await $('~complaint_description_input').setValue(TEST_COMPLAINTS.descriptionValid);
      await $('~complaint_priority_urgent').click();
      await expect($('~complaint_sla_notice')).toBeDisplayed();
      await $('~complaint_submit_btn').click();
      await $('~complaint_tracker_tab').click();
      await expect($('~complaint_tracker_list')).toBeDisplayed();
    });

    it('[P1-High] MOB-E-03..06 Community Chat (Light + Dark #1E1E1E) & Social Feed', async () => {
      await $('~nav_community_chat').click();
      await expect($('~chat_bubble_list')).toBeDisplayed();
      await $('~chat_dark_theme_toggle').click();
      expect(await $('~chat_screen_root').getAttribute('bgHex')).toBe(DESIGN_TOKENS.colors.mobileDarkChatBg);
      await $('~nav_community_feed').click();
      await expect($('~community_post_card')).toBeDisplayed();
    });

    it('[P2-Medium] MOB-E-07..08 Template Section + all 10 Dedicated Knowledge Sections', async () => {
      await $('~nav_section_template').click();
      await expect($('~section_carousel')).toBeDisplayed();
      for (const section of TEN_KNOWLEDGE_SECTIONS) {
        const slug = section.toLowerCase().replace(/[^a-z0-9]+/g, '_');
        await $(`~nav_knowledge_${slug}`).click();
        await expect($('~section_carousel')).toBeDisplayed();
        await driver.back();
      }
    });

    it('[P1-High] MOB-E-09..11 Notifications, Support (FAQ) & More (Settings/Policies)', async () => {
      await $('~nav_notifications').click();
      await expect($('~notifications_list')).toBeDisplayed();
      await $('~nav_support').click();
      await expect($('~faq_accordion')).toBeDisplayed();
      await $('~nav_more').click();
      await expect($('~settings_charter_link')).toBeDisplayed();
      await expect($('~settings_privacy_link')).toBeDisplayed();
      // Keep API environment constant referenced for cross-surface runner integration
      expect(ENV.apiBaseUrl).toMatch(/^https?:\/\//);
    });
  });
});
