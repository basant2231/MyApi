-- ============================================================================
-- National Reading Project (NRP) — Reference Seed Data (Idempotent)
-- Seeds:
--   1. 27 Egyptian governorates (governorates_regions)
--   2. Institution types (institution_types)
--   3. 4 official NRP competition categories (competition_categories)
--   4. Root knowledge categories matching NRP PDF (categories)
--   5. Season 4 (competition_seasons, competition_stages, competition_quotas)
--   6. Starter FAQs (faqs)
-- ============================================================================

INSERT INTO governorates_regions (code, svg_region_id, name, economic_zone) VALUES
    ('CAI', 'EG-C',   'Cairo',              'Greater Cairo'),
    ('GIZ', 'EG-GZ',  'Giza',               'Greater Cairo'),
    ('QAL', 'EG-KB',  'Qalyubia',           'Greater Cairo'),
    ('ALX', 'EG-ALX', 'Alexandria',         'Alexandria'),
    ('BEH', 'EG-BH',  'Beheira',            'Alexandria'),
    ('MAT', 'EG-MT',  'Matrouh',            'Alexandria'),
    ('DKH', 'EG-DK',  'Dakahlia',           'Delta'),
    ('SHR', 'EG-SHR', 'Sharqia',            'Delta'),
    ('GHB', 'EG-GH',  'Gharbia',            'Delta'),
    ('MNF', 'EG-MNF', 'Monufia',            'Delta'),
    ('KFS', 'EG-KFS', 'Kafr El Sheikh',     'Delta'),
    ('DMT', 'EG-DT',  'Damietta',           'Delta'),
    ('PTS', 'EG-PTS', 'Port Said',          'Suez Canal'),
    ('ISM', 'EG-IS',  'Ismailia',           'Suez Canal'),
    ('SUZ', 'EG-SUZ', 'Suez',               'Suez Canal'),
    ('NSI', 'EG-SIN', 'North Sinai',        'Suez Canal'),
    ('SSI', 'EG-JS',  'South Sinai',        'Suez Canal'),
    ('FYM', 'EG-FYM', 'Fayoum',             'North Upper Egypt'),
    ('BNS', 'EG-BNS', 'Beni Suef',          'North Upper Egypt'),
    ('MNY', 'EG-MN',  'Minya',              'North Upper Egypt'),
    ('AST', 'EG-AST', 'Asyut',              'Central Upper Egypt'),
    ('WAD', 'EG-WAD', 'New Valley',         'Central Upper Egypt'),
    ('SOH', 'EG-SHG', 'Sohag',              'South Upper Egypt'),
    ('QNA', 'EG-KN',  'Qena',               'South Upper Egypt'),
    ('LXR', 'EG-LX',  'Luxor',              'South Upper Egypt'),
    ('ASW', 'EG-ASN', 'Aswan',              'South Upper Egypt'),
    ('RDS', 'EG-BA',  'Red Sea',            'South Upper Egypt')
ON CONFLICT (code) DO NOTHING;

INSERT INTO institution_types (code, name_ar, name_en, education_level) VALUES
    ('primary_school',     'مدرسة ابتدائية',      'Primary School',          'k12_primary'),
    ('preparatory_school', 'مدرسة إعدادية',       'Preparatory School',      'k12_preparatory'),
    ('secondary_school',   'مدرسة ثانوية',        'Secondary School',        'k12_secondary'),
    ('technical_school',   'مدرسة فنية',          'Technical School',        'k12_secondary'),
    ('azhar_institute',    'معهد أزهري',          'Al-Azhar Institute',      'azhar'),
    ('university',         'جامعة',               'University',              'higher_education'),
    ('faculty',            'كلية',                'Faculty',                 'higher_education'),
    ('civic_institution',  'مؤسسة مجتمعية/حكومية', 'Civic/Gov Institution',   'institution')
ON CONFLICT (code) DO NOTHING;

INSERT INTO competition_categories (code, name_ar, name_en, description, eligibility_rules, min_age, max_age) VALUES
    (
        'cultured_student',
        'الطالب المثقف',
        'The Cultured Student',
        'General education students across Primary, Preparatory, and Secondary tiers.',
        'Enrolled in an accredited K-12 school (public, private, or Al-Azhar).',
        6, 19
    ),
    (
        'diamond_reader',
        'القارئ الماسي',
        'The Diamond Reader',
        'Undergraduate and higher education university students across public and private institutions.',
        'Enrolled in an accredited university, institute, or faculty.',
        17, 30
    ),
    (
        'enlightened_institution',
        'المؤسسة التنويرية',
        'The Enlightened Institution',
        'Educational, civic, and governmental organizations fostering reading culture.',
        'Registered organization or educational institution operating in Egypt.',
        NULL, NULL
    ),
    (
        'cultured_teacher',
        'المعلم المثقف',
        'The Cultured Teacher',
        'K-12 and Al-Azhar educators competing in the professional pedagogical track.',
        'Active teacher or educator in a K-12 school or Al-Azhar institute.',
        21, NULL
    )
ON CONFLICT (code) DO NOTHING;

INSERT INTO categories (parent_category_id, name, description, is_visible, priority, sort_order) VALUES
    (NULL, 'Literature',             'Novels, short stories, and literary criticism.',                     TRUE, 100, 1),
    (NULL, 'Philosophy',             'Classical, Islamic, and contemporary philosophy and logic.',         TRUE, 90,  2),
    (NULL, 'History',                'Egyptian, regional, and modern world history.',                      TRUE, 85,  3),
    (NULL, 'Science',                'Popular science, physics, biology, computing, and innovation.',      TRUE, 80,  4),
    (NULL, 'Poetry',                 'Classical and modern Arabic poetry from Mu''allaqat to free verse.', TRUE, 75,  5),
    (NULL, 'Theatre and Art',        'Dramatic literature, stage history, and fine arts.',                 TRUE, 70,  6),
    (NULL, 'Biographies',            'Encyclopedic biographies and scholarly profiles.',                   TRUE, 65,  7),
    (NULL, 'Historical Memoirs',     'Autobiographies of cultural, scientific, and civic reformers.',      TRUE, 60,  8),
    (NULL, 'Civilizational Heritage','Ancient civilizations, comparative religions, and heritage studies.',TRUE, 55,  9),
    (NULL, 'General Knowledge',      'Cross-disciplinary encyclopedias, dictionaries, and reference works.',TRUE,50,  10),
    (NULL, 'Personal Development',   'Productivity, critical thinking, and lifelong learning.',            TRUE, 45,  11),
    (NULL, 'Islamic Heritage',       'Foundational texts of Islamic thought, ethics, and civilization.',   TRUE, 40,  12)
ON CONFLICT (name) DO NOTHING;

INSERT INTO competition_seasons (
    code, name, description,
    start_date, end_date,
    registration_opens_at, registration_closes_at,
    logging_deadline_at, semi_finals_deadline_at, finals_deadline_at,
    target_total_participants, target_total_books,
    status, created_by_user_id
) VALUES (
    'nrp-s4',
    'National Reading Project — Season 4',
    'Fourth national season across all 27 Egyptian governorates.',
    '2026-09-01', '2027-08-31',
    '2026-09-01T00:00:00Z', '2027-03-31T23:59:59Z',
    '2027-05-31T23:59:59Z', '2027-07-15T23:59:59Z', '2027-08-31T23:59:59Z',
    250000, 5000000,
    'open', NULL
)
ON CONFLICT (code) DO NOTHING;

INSERT INTO competition_stages (season_id, stage_order, stage_code, name, starts_at, ends_at, is_locked)
SELECT s.id, st.stage_order, st.stage_code, st.name, st.starts_at, st.ends_at, FALSE
FROM competition_seasons s
CROSS JOIN (VALUES
    (1, 'registration', 'Registration & Verification', '2026-09-01T00:00:00Z'::timestamptz, '2027-03-31T23:59:59Z'::timestamptz),
    (2, 'reading_log',  'Book Logging & Portfolio',    '2026-09-01T00:00:00Z'::timestamptz, '2027-05-31T23:59:59Z'::timestamptz),
    (3, 'semi_finals',  'Governorate Semi-Finals',     '2027-06-01T00:00:00Z'::timestamptz, '2027-07-15T23:59:59Z'::timestamptz),
    (4, 'finals',       'National Finals',             '2027-07-16T00:00:00Z'::timestamptz, '2027-08-31T23:59:59Z'::timestamptz)
) AS st(stage_order, stage_code, name, starts_at, ends_at)
WHERE s.code = 'nrp-s4'
ON CONFLICT (season_id, stage_code) DO NOTHING;

INSERT INTO competition_quotas (
    season_id, category_id, required_books_count, required_pages_count,
    min_summary_word_count, prize_diamond_egp, prize_gold_egp, prize_silver_egp
)
SELECT s.id, c.id, q.req_books, q.req_pages, q.min_words, 1000000, 500000, 250000
FROM competition_seasons s
CROSS JOIN competition_categories c
JOIN (VALUES
    ('cultured_student',        30, NULL,  100),
    ('diamond_reader',          50, 10000, 150),
    ('enlightened_institution', 50, NULL,  150),
    ('cultured_teacher',        30, NULL,  150)
) AS q(code, req_books, req_pages, min_words) ON q.code = c.code
WHERE s.code = 'nrp-s4'
ON CONFLICT (season_id, category_id) DO NOTHING;

INSERT INTO faqs (category, question, answer, sort_order)
SELECT v.category, v.question, v.answer, v.sort_order
FROM (VALUES
    ('competition', 'How many books must I read for The Diamond Reader track?', 'The Season 4 target is 50 accredited books with structured summaries.', 1),
    ('reading',     'Can I log a physical book that is not in the digital library?', 'Yes. Use Manual Book Logging and attach clear photos of the front cover and copyright page.', 2),
    ('ai_trainer',  'Do AI Trainer scores affect my official competition rank?', 'No. AI Trainer scores are strictly practice diagnostics isolated from official jury evaluations.', 3),
    ('complaints',  'How long does it take to review a formal complaint?', 'Every ticket receives an official response within 3 to 5 business days.', 4)
) AS v(category, question, answer, sort_order)
WHERE NOT EXISTS (
    SELECT 1 FROM faqs f WHERE f.question = v.question
);
