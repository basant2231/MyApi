-- ============================================================================
-- National Reading Project (NRP) — Authentic Starter Seed Data (Egypt)
-- File: database/v5/005_seed_authentic_starter.sql
--
-- Scope & Data Honesty:
--   - Adapted strictly to Egypt's NRP Season 4 (`nrp-s4`, 27 governorates).
--   - Contains real, well-known Egyptian administrations, universities/institutions,
--     classic/cultural books matching the NRP PDF knowledge sections, 10 onboarding
--     achievements, and 12 Season 4 reading challenges.
--   - Edition-specific ISBNs are intentionally left NULL until verified against an
--     official publisher / ISBN registry API (never fabricated).
--   - Safe to re-run (100% idempotent via ON CONFLICT / NOT EXISTS guards).
-- ============================================================================

-- ── 1. EDUCATIONAL ADMINISTRATIONS (35 real districts across all 27 governorates) ─
INSERT INTO educational_administrations (governorate_id, code, name)
SELECT g.id, v.code, v.name
FROM (VALUES
    ('CAI', 'ADM-CAI-NASC', 'Nasr City Educational Administration'),
    ('CAI', 'ADM-CAI-HELP', 'Heliopolis Educational Administration'),
    ('CAI', 'ADM-CAI-MAAD', 'Maadi Educational Administration'),
    ('CAI', 'ADM-CAI-SHUB', 'Shubra Educational Administration'),
    ('GIZ', 'ADM-GIZ-DOKK', 'Dokki Educational Administration'),
    ('GIZ', 'ADM-GIZ-OCT6', '6th of October Educational Administration'),
    ('GIZ', 'ADM-GIZ-AGOU', 'Agouza Educational Administration'),
    ('QAL', 'ADM-QAL-BANH', 'Banha Educational Administration'),
    ('QAL', 'ADM-QAL-SHBK', 'Shubra El Kheima Educational Administration'),
    ('ALX', 'ADM-ALX-EASA', 'East Alexandria Educational Administration'),
    ('ALX', 'ADM-ALX-MUNT', 'Montaza Educational Administration'),
    ('ALX', 'ADM-ALX-WESA', 'West Alexandria Educational Administration'),
    ('BEH', 'ADM-BEH-DAMN', 'Damanhour Educational Administration'),
    ('MAT', 'ADM-MAT-MARS', 'Marsa Matrouh Educational Administration'),
    ('DKH', 'ADM-DKH-MANS', 'Mansoura Educational Administration'),
    ('SHR', 'ADM-SHR-ZAGZ', 'Zagazig Educational Administration'),
    ('GHB', 'ADM-GHB-TANT', 'Tanta Educational Administration'),
    ('MNF', 'ADM-MNF-SHBN', 'Shibin El Kom Educational Administration'),
    ('KFS', 'ADM-KFS-MAIN', 'Kafr El Sheikh Educational Administration'),
    ('DMT', 'ADM-DMT-MAIN', 'Damietta Educational Administration'),
    ('PTS', 'ADM-PTS-SHRQ', 'Al-Sharq Educational Administration'),
    ('ISM', 'ADM-ISM-MAIN', 'Ismailia Educational Administration'),
    ('SUZ', 'ADM-SUZ-MAIN', 'Suez Educational Administration'),
    ('NSI', 'ADM-NSI-ARIS', 'Al-Arish Educational Administration'),
    ('SSI', 'ADM-SSI-TOR',  'El-Tor Educational Administration'),
    ('FYM', 'ADM-FYM-MAIN', 'Fayoum Educational Administration'),
    ('BNS', 'ADM-BNS-MAIN', 'Beni Suef Educational Administration'),
    ('MNY', 'ADM-MNY-MAIN', 'Minya Educational Administration'),
    ('AST', 'ADM-AST-MAIN', 'Asyut Educational Administration'),
    ('WAD', 'ADM-WAD-KHAR', 'Kharga Educational Administration'),
    ('SOH', 'ADM-SOH-MAIN', 'Sohag Educational Administration'),
    ('QNA', 'ADM-QNA-MAIN', 'Qena Educational Administration'),
    ('LXR', 'ADM-LXR-MAIN', 'Luxor Educational Administration'),
    ('ASW', 'ADM-ASW-MAIN', 'Aswan Educational Administration'),
    ('RDS', 'ADM-RDS-HUR',  'Hurghada Educational Administration')
) AS v(gov_code, code, name)
JOIN governorates_regions g ON g.code = v.gov_code
ON CONFLICT (code) DO NOTHING;

-- ── 2. EDUCATIONAL & CIVIC INSTITUTIONS (31 authentic Egyptian institutions) ──
INSERT INTO educational_institutions (
    governorate_id, administration_id, institution_type_id, code, name, faculty_name, address, is_verified
)
SELECT g.id, a.id, t.id, v.code, v.name, v.faculty_name, v.address, TRUE
FROM (VALUES
    ('CAI', 'ADM-CAI-NASC', 'university',        'INST-UNIV-AINSHAMS',  'Ain Shams University',                    NULL, 'Abbassia, Cairo',                  TRUE),
    ('CAI', 'ADM-CAI-NASC', 'university',        'INST-UNIV-ALAZHAR',   'Al-Azhar University',                     NULL, 'Nasr City, Cairo',                 TRUE),
    ('CAI', 'ADM-CAI-HELP', 'university',        'INST-UNIV-HELWAN',    'Helwan University',                       NULL, 'Ain Helwan, Cairo',                TRUE),
    ('GIZ', 'ADM-GIZ-DOKK', 'secondary_school',  'INST-SCH-SAIDEYA',    'Al-Saideya Secondary School',             NULL, 'Giza Square, Giza',                TRUE),
    ('CAI', 'ADM-CAI-SHUB', 'azhar_institute',   'INST-AZH-CAIRO',      'Cairo Al-Azhar Institutes Zone',          NULL, 'Al-Azhar, Cairo',                  TRUE),
    ('CAI', 'ADM-CAI-HELP', 'civic_institution', 'INST-CIV-DARKUTUB',   'Egyptian National Library and Archives (Dar al-Kutub)', NULL, 'Corniche El Nil, Cairo', TRUE),
    ('GIZ', 'ADM-GIZ-DOKK', 'university',        'INST-UNIV-CAIRO',     'Cairo University',                        NULL, 'Giza Square, Giza',                TRUE),
    ('GIZ', 'ADM-GIZ-DOKK', 'faculty',           'INST-FAC-CU-ARTS',    'Cairo University — Faculty of Arts',      'Faculty of Arts', 'Giza Square, Giza',   TRUE),
    ('GIZ', 'ADM-GIZ-OCT6', 'university',        'INST-UNIV-MSA',       'October University for Modern Sciences and Arts', NULL, '6th of October City, Giza', TRUE),
    ('GIZ', 'ADM-GIZ-AGOU', 'civic_institution', 'INST-CIV-GEBO',       'General Egyptian Book Organization (GEBO)', NULL, 'Corniche El Nil, Boulak',       TRUE),
    ('QAL', 'ADM-QAL-BANH', 'university',        'INST-UNIV-BANHA',     'Benha University',                        NULL, 'Benha, Qalyubia',                  TRUE),
    ('ALX', 'ADM-ALX-EASA', 'university',        'INST-UNIV-ALEX',      'Alexandria University',                   NULL, 'Shatby, Alexandria',               TRUE),
    ('ALX', 'ADM-ALX-EASA', 'civic_institution', 'INST-CIV-BIBALEX',    'Bibliotheca Alexandrina',                 NULL, 'Al-Shatby, Alexandria',            TRUE),
    ('BEH', 'ADM-BEH-DAMN', 'university',        'INST-UNIV-DAMANHOUR', 'Damanhour University',                    NULL, 'Damanhour, Beheira',               TRUE),
    ('DKH', 'ADM-DKH-MANS', 'university',        'INST-UNIV-MANSOURA',  'Mansoura University',                     NULL, 'Mansoura, Dakahlia',               TRUE),
    ('SHR', 'ADM-SHR-ZAGZ', 'university',        'INST-UNIV-ZAGAZIG',   'Zagazig University',                      NULL, 'Zagazig, Sharqia',                 TRUE),
    ('GHB', 'ADM-GHB-TANT', 'university',        'INST-UNIV-TANTA',     'Tanta University',                        NULL, 'Tanta, Gharbia',                   TRUE),
    ('MNF', 'ADM-MNF-SHBN', 'university',        'INST-UNIV-MENOUFIA',  'Menoufia University',                     NULL, 'Shibin El Kom, Monufia',           TRUE),
    ('KFS', 'ADM-KFS-MAIN', 'university',        'INST-UNIV-KFS',       'Kafrelsheikh University',                 NULL, 'Kafr El Sheikh',                   TRUE),
    ('DMT', 'ADM-DMT-MAIN', 'university',        'INST-UNIV-DAMIETTA',  'Damietta University',                     NULL, 'New Damietta',                     TRUE),
    ('PTS', 'ADM-PTS-SHRQ', 'university',        'INST-UNIV-PORTSAID',  'Port Said University',                    NULL, 'Port Said',                        TRUE),
    ('ISM', 'ADM-ISM-MAIN', 'university',        'INST-UNIV-SCU',       'Suez Canal University',                   NULL, 'Ismailia',                         TRUE),
    ('SUZ', 'ADM-SUZ-MAIN', 'university',        'INST-UNIV-SUEZ',      'Suez University',                         NULL, 'Suez',                             TRUE),
    ('FYM', 'ADM-FYM-MAIN', 'university',        'INST-UNIV-FAYOUM',    'Fayoum University',                       NULL, 'Fayoum',                           TRUE),
    ('BNS', 'ADM-BNS-MAIN', 'university',        'INST-UNIV-BENISUEF',  'Beni-Suef University',                    NULL, 'Beni Suef',                        TRUE),
    ('MNY', 'ADM-MNY-MAIN', 'university',        'INST-UNIV-MINIA',     'Minia University',                        NULL, 'Minya',                            TRUE),
    ('AST', 'ADM-AST-MAIN', 'university',        'INST-UNIV-ASSIUT',    'Assiut University',                       NULL, 'Asyut',                            TRUE),
    ('SOH', 'ADM-SOH-MAIN', 'university',        'INST-UNIV-SOHAG',     'Sohag University',                        NULL, 'Sohag',                            TRUE),
    ('QNA', 'ADM-QNA-MAIN', 'university',        'INST-UNIV-SVU',       'South Valley University',                 NULL, 'Qena',                             TRUE),
    ('LXR', 'ADM-LXR-MAIN', 'university',        'INST-UNIV-LUXOR',     'Luxor University',                        NULL, 'Luxor',                            TRUE),
    ('ASW', 'ADM-ASW-MAIN', 'university',        'INST-UNIV-ASWAN',     'Aswan University',                        NULL, 'Aswan',                            TRUE)
) AS v(gov_code, adm_code, type_code, code, name, faculty_name, address, verified)
JOIN governorates_regions g ON g.code = v.gov_code
LEFT JOIN educational_administrations a ON a.code = v.adm_code
JOIN institution_types t ON t.code = v.type_code
ON CONFLICT (code) DO NOTHING;

-- ── 3. AUTHORS (16 iconic Arabic & world authors aligned with NRP PDF) ────────
INSERT INTO authors (name, bio, nationality) VALUES
    ('Taha Hussein',            'Egyptian writer and intellectual, known as the Dean of Arabic Literature.', 'Egyptian'),
    ('Naguib Mahfouz',          'Nobel Prize-winning Egyptian novelist celebrated for Cairo social realism.', 'Egyptian'),
    ('Tawfiq al-Hakim',         'Pioneer of modern Arabic drama and theatrical literature.', 'Egyptian'),
    ('Abbas Mahmoud al-Aqqad',  'Egyptian thinker, biographer, poet, and literary critic.', 'Egyptian'),
    ('Ibn Khaldun',             '14th-century scholar and pioneer of historiography and sociology.', 'North African / Arab'),
    ('Ibn Rushd (Averroes)',    'Andalusian philosopher and jurist famed for commentaries on Aristotle.', 'Andalusian'),
    ('Ahmed Zewail',            'Egyptian-American Nobel laureate in Chemistry and science educator.', 'Egyptian'),
    ('Mustafa Mahmoud',         'Egyptian physician, philosopher, and popular science writer.', 'Egyptian'),
    ('Al-Mutanabbi',            'Classical Abbasid poet regarded as one of the greatest in Arabic poetry.', 'Arab'),
    ('Ahmed Shawqi',            'Modern Egyptian poet honored as the Prince of Poets.', 'Egyptian'),
    ('Al-Jahiz',                'Classical Abbasid prose master and encyclopedic author.', 'Arab'),
    ('Ibn Battuta',             'Medieval traveler and chronicler of world civilizations.', 'Moroccan'),
    ('Plato',                   'Classical Greek philosopher, founder of the Academy in Athens.', 'Greek'),
    ('Bertrand Russell',        'British philosopher, logician, and Nobel laureate in Literature.', 'British'),
    ('Zaki Naguib Mahmoud',     'Egyptian philosopher and pioneer of modern Arabic critical thought.', 'Egyptian'),
    ('Stephen Hawking',         'Theoretical physicist and popular science author.', 'British')
ON CONFLICT (name) DO NOTHING;

-- ── 4. ACCREDITED STARTER BOOKS (19 canonical works; edition ISBN/pre-1000 yr NULL) ─
INSERT INTO books (
    title, author_id, isbn, publisher, published_year, language, is_rtl,
    page_count, estimated_hours, difficulty_level, description,
    priority, approval_status, is_trending
)
SELECT
    v.title, a.id, NULL, v.publisher, v.published_year, v.language, v.is_rtl,
    v.page_count, v.estimated_hours, v.difficulty_level, v.description,
    v.priority, 'approved', v.is_trending
FROM (VALUES
    ('The Days (Al-Ayyam)',                  'Taha Hussein',           'Dar El Maaref',            1929, 'ar', TRUE,  432, 10.0, 'intermediate', 'Landmark Arabic autobiography recounting perseverance, education, and cultural awakening.', 100, TRUE),
    ('Palace Walk (Bayn al-Qasrayn)',        'Naguib Mahfouz',         'Dar El Shorouk',           1956, 'ar', TRUE,  512, 12.5, 'intermediate', 'Opening novel of the Cairo Trilogy portraying Egyptian society in the early 20th century.', 98,  TRUE),
    ('The Cairo Trilogy: Sugar Street',      'Naguib Mahfouz',         'Dar El Shorouk',           1957, 'ar', TRUE,  328, 8.0,  'intermediate', 'Concluding volume tracing generational change across modern Cairo.', 80,  FALSE),
    ('People of the Cave (Ahl al-Kahf)',     'Tawfiq al-Hakim',        'Dar Misr',                 1933, 'ar', TRUE,  196, 4.5,  'intermediate', 'Foundational philosophical play exploring time, memory, and belief in modern Arabic theatre.', 92,  TRUE),
    ('Diary of a Country Prosecutor',        'Tawfiq al-Hakim',        'Dar El Shorouk',           1937, 'ar', TRUE,  212, 5.0,  'beginner',     'Sharp literary chronicle of justice and rural life in early 20th-century Egypt.', 78,  FALSE),
    ('The Genius of Omar (Abqariyyat Umar)', 'Abbas Mahmoud al-Aqqad', 'Hindawi / Nahdet Misr',    1942, 'ar', TRUE,  296, 7.0,  'intermediate', 'Psychological and historical biography examining leadership, justice, and character.', 90,  TRUE),
    ('Muqaddimah (Prolegomena)',             'Ibn Khaldun',            'Dar El Maaref',            1377, 'ar', TRUE,  688, 18.0, 'advanced',     'Pioneering treatise on history, economics, urbanism, and the rise and fall of civilizations.', 96,  TRUE),
    ('The Decisive Treatise (Fasl al-Maqal)','Ibn Rushd (Averroes)',   'Dar El Maaref',            1179, 'ar', TRUE,  112, 3.5,  'advanced',     'Classic argument harmonizing rational philosophy with religious ethics and inquiry.', 88,  FALSE),
    ('Voyage Through Time: Walks of Life to the Nobel Prize', 'Ahmed Zewail', 'American University in Cairo Press', 2002, 'en', FALSE, 288, 7.0, 'intermediate', 'Memoir of Egypt''s Nobel laureate connecting scientific curiosity, heritage, and discovery.', 95, TRUE),
    ('Age of Science (Asr al-Ilm)',          'Ahmed Zewail',           'Dar El Shorouk',           2005, 'ar', TRUE,  256, 6.5,  'intermediate', 'Reflections on scientific research, education reform, and future technological leadership.', 84,  FALSE),
    ('Dialogue with My Atheist Friend',      'Mustafa Mahmoud',        'Dar Akhbar El Yom',        1974, 'ar', TRUE,  160, 4.0,  'beginner',     'Accessible philosophical dialogue on reason, faith, and human purpose.', 82,  FALSE),
    ('Diwan Al-Mutanabbi (Selected Poems)',  'Al-Mutanabbi',           'Dar Sader',                NULL, 'ar', TRUE,  480, 11.0, 'advanced',     'Cornerstone anthology of classical Arabic poetry on ambition, wisdom, and eloquence.', 91,  TRUE),
    ('Al-Shawqiyyat (Selected Works)',       'Ahmed Shawqi',           'Hindawi / Dar Al-Kitab',   1927, 'ar', TRUE,  390, 9.0,  'intermediate', 'Masterworks of neoclassical Arabic verse celebrating history, ethics, and homeland.', 85,  FALSE),
    ('The Book of Misers (Al-Bukhala)',      'Al-Jahiz',               'Dar El Maaref',            NULL, 'ar', TRUE,  340, 8.0,  'intermediate', 'Witty Abbasid prose classic observing social behavior, rhetoric, and everyday culture.', 79,  FALSE),
    ('Rihla (The Travels of Ibn Battuta)',   'Ibn Battuta',            'Dar Sader',                1355, 'ar', TRUE,  640, 15.0, 'intermediate', 'Extraordinary travel memoir documenting Africa, the Middle East, India, and China.', 89,  TRUE),
    ('The Republic',                         'Plato',                  'Classic Editions',         NULL, 'en', FALSE, 416, 11.5, 'advanced',     'Foundational philosophical dialogue on justice, education, and civic virtue.', 86,  FALSE),
    ('The Problems of Philosophy',           'Bertrand Russell',       'Oxford University Press',  1912, 'en', FALSE, 168, 4.5,  'intermediate', 'Concise introduction to epistemology, perception, and logical reasoning.', 83,  FALSE),
    ('Renewal of Arab Thought',              'Zaki Naguib Mahmoud',    'Dar El Shorouk',           1971, 'ar', TRUE,  280, 7.5,  'advanced',     'Influential inquiry bridging scientific rationalism with Arabic cultural heritage.', 87,  FALSE),
    ('A Brief History of Time',              'Stephen Hawking',        'Bantam Books',             1988, 'en', FALSE, 256, 6.5,  'intermediate', 'Global popular-science classic explaining cosmology, relativity, and black holes.', 93,  TRUE)
) AS v(title, author_name, publisher, published_year, language, is_rtl, page_count, estimated_hours, difficulty_level, description, priority, is_trending)
JOIN authors a ON a.name = v.author_name
WHERE NOT EXISTS (
    SELECT 1 FROM books b WHERE b.title = v.title AND b.author_id = a.id
);

-- Link starter books to NRP knowledge categories (preserving sort_order per category)
INSERT INTO book_categories (book_id, category_id, sort_order)
SELECT b.id, c.id, v.sort_order
FROM (VALUES
    ('The Days (Al-Ayyam)',                  'Literature',              1),
    ('The Days (Al-Ayyam)',                  'Historical Memoirs',      1),
    ('Palace Walk (Bayn al-Qasrayn)',        'Literature',              2),
    ('The Cairo Trilogy: Sugar Street',      'Literature',              3),
    ('People of the Cave (Ahl al-Kahf)',     'Theatre and Art',         1),
    ('People of the Cave (Ahl al-Kahf)',     'Philosophy',              3),
    ('Diary of a Country Prosecutor',        'Literature',              4),
    ('The Genius of Omar (Abqariyyat Umar)', 'Biographies',             1),
    ('The Genius of Omar (Abqariyyat Umar)', 'Islamic Heritage',        1),
    ('Muqaddimah (Prolegomena)',             'History',                 1),
    ('Muqaddimah (Prolegomena)',             'Civilizational Heritage', 1),
    ('The Decisive Treatise (Fasl al-Maqal)','Philosophy',              1),
    ('The Decisive Treatise (Fasl al-Maqal)','Islamic Heritage',        2),
    ('Voyage Through Time: Walks of Life to the Nobel Prize', 'Historical Memoirs', 2),
    ('Voyage Through Time: Walks of Life to the Nobel Prize', 'Science',            2),
    ('Age of Science (Asr al-Ilm)',          'Science',                 3),
    ('Age of Science (Asr al-Ilm)',          'Personal Development',    1),
    ('Dialogue with My Atheist Friend',      'Islamic Heritage',        3),
    ('Dialogue with My Atheist Friend',      'Philosophy',              4),
    ('Diwan Al-Mutanabbi (Selected Poems)',  'Poetry',                  1),
    ('Al-Shawqiyyat (Selected Works)',       'Poetry',                  2),
    ('The Book of Misers (Al-Bukhala)',      'Civilizational Heritage', 2),
    ('The Book of Misers (Al-Bukhala)',      'General Knowledge',       1),
    ('Rihla (The Travels of Ibn Battuta)',   'History',                 2),
    ('Rihla (The Travels of Ibn Battuta)',   'Biographies',             2),
    ('The Republic',                         'Philosophy',              2),
    ('The Problems of Philosophy',           'Philosophy',              5),
    ('The Problems of Philosophy',           'General Knowledge',       2),
    ('Renewal of Arab Thought',              'Personal Development',    2),
    ('Renewal of Arab Thought',              'Civilizational Heritage', 3),
    ('A Brief History of Time',              'Science',                 1)
) AS v(book_title, cat_name, sort_order)
JOIN books b ON b.title = v.book_title
JOIN categories c ON c.name = v.cat_name
ON CONFLICT (book_id, category_id) DO NOTHING;

-- ── 5. STARTER ACHIEVEMENTS (10 badges aligned with NRP PDF p. 13) ───────────
INSERT INTO achievements (code, name, description, category, xp_reward, is_active) VALUES
    ('first_book',           'First Chapter',         'Finish and log your very first accredited book.',                 'volume',      100,  TRUE),
    ('five_books',           'Rising Reader',         'Complete 5 accredited books in your personal archive.',           'volume',      250,  TRUE),
    ('ten_books',            'Committed Scholar',     'Complete 10 books and stay ahead of your season milestone.',      'volume',      500,  TRUE),
    ('century_milestone',    'Century Milestone',     'Reach 100 completed books — an extraordinary reading legacy.',    'volume',      2500, TRUE),
    ('streak_7',             'Weekly Spark',          'Maintain a 7-day continuous reading streak.',                     'consistency', 200,  TRUE),
    ('consistency_master',   'Consistency Master',    'Maintain a 30-day continuous reading streak without breaking.',   'consistency', 800,  TRUE),
    ('intellectual_polymath','Intellectual Polymath', 'Read across 6 or more distinct knowledge categories.',            'diversity',   600,  TRUE),
    ('weekly_sprint',        'Weekly Sprint Medal',   'Complete a weekly reading challenge before the deadline.',        'speed',       300,  TRUE),
    ('first_review',         'Thoughtful Critic',     'Publish your first rated review to help fellow readers.',         'community',   150,  TRUE),
    ('season_finisher',      'Season Contender',      'Submit a complete competition portfolio meeting track quota.',    'competition', 1500, TRUE)
ON CONFLICT (code) DO NOTHING;

INSERT INTO achievement_requirements (achievement_id, metric_type, comparison_operator, target_value, sort_order)
SELECT a.id, r.metric_type, r.op, r.target_val, 1
FROM (VALUES
    ('first_book',            'books_finished',       '>=', 1),
    ('five_books',            'books_finished',       '>=', 5),
    ('ten_books',             'books_finished',       '>=', 10),
    ('century_milestone',     'books_finished',       '>=', 100),
    ('streak_7',              'streak_days',          '>=', 7),
    ('consistency_master',    'streak_days',          '>=', 30),
    ('intellectual_polymath', 'distinct_categories',  '>=', 6),
    ('weekly_sprint',         'challenges_completed', '>=', 1),
    ('first_review',          'reviews_written',      '>=', 1),
    ('season_finisher',       'portfolio_submitted',  '>=', 1)
) AS r(code, metric_type, op, target_val)
JOIN achievements a ON a.code = r.code
WHERE NOT EXISTS (
    SELECT 1 FROM achievement_requirements ar
    WHERE ar.achievement_id = a.id AND ar.metric_type = r.metric_type
);

-- ── 6. READING CHALLENGES (12 Season 4 challenges — no invalid date ranges) ──
INSERT INTO reading_challenges (
    name, description, challenge_cadence, start_date, end_date, goal, target_books, target_pages, bonus_xp
) VALUES
    ('Daily Reading Sprint',         'Complete at least 35 focused pages today to protect your reading streak.', 'daily',    '2026-09-01', '2027-08-31', 'Read 35 pages in a single day',                 NULL, 35,   50),
    ('Weekly Genre Leap',            'Step outside your comfort zone by reading a title in a new discipline.',   'weekly',   '2026-09-01', '2027-08-31', 'Finish 1 book from a new knowledge category',   1,    NULL, 150),
    ('September Kickoff',            'Start Season 4 strong with two accredited reads in your first month.',     'monthly',  '2026-09-01', '2026-09-30', 'Finish 2 books during September',               2,    NULL, 250),
    ('October Heritage Month',       'Explore Egyptian and civilizational history archives this October.',       'monthly',  '2026-10-01', '2026-10-31', 'Read 2 history or heritage books',              2,    NULL, 300),
    ('November Philosophy Deep Dive','Sharpen critical reasoning with classical or contemporary philosophy.',    'monthly',  '2026-11-01', '2026-11-30', 'Read 300 pages of philosophy',                  NULL, 300,  350),
    ('December Year-End Sprint',     'Close the calendar year with a memorable literary anthology.',             'monthly',  '2026-12-01', '2026-12-31', 'Finish 3 books before December 31',             3,    NULL, 400),
    ('January Poetry Showcase',      'Discover Arabic poetic mastery from the Mu''allaqat to neoclassical verse.','monthly', '2027-01-01', '2027-01-31', 'Finish 1 poetry volume and log a quote',        1,    NULL, 250),
    ('February Science & Innovation','Fuel curiosity with popular science, physics, or technology works.',       'monthly',  '2027-02-01', '2027-02-28', 'Read 250 pages in Science & Tech',              NULL, 250,  300),
    ('March Biographies Month',      'Study the lives of scholars, reformers, and cultural pioneers.',           'monthly',  '2027-03-01', '2027-03-31', 'Finish 2 biographies or memoirs',               2,    NULL, 300),
    ('April Dramatic Arts Focus',    'Experience classic plays, theatre criticism, and artistic theory.',        'monthly',  '2027-04-01', '2027-04-30', 'Finish 2 theatre or arts titles',               2,    NULL, 300),
    ('May Portfolio Final Push',     'Complete remaining summaries and prepare for governorate semi-finals.',    'monthly',  '2027-05-01', '2027-05-31', 'Finish 4 books before logging deadline',        4,    NULL, 600),
    ('Season 4 Summer Champion',     'Read 10 accredited books across at least 4 disciplines before finals.',    'seasonal', '2027-06-01', '2027-08-31', 'Finish 10 books across the summer stage',       10,   NULL, 1200)
ON CONFLICT (name) DO NOTHING;
