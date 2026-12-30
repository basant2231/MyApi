/**
 * Shared E2E Test Fixtures & Design System Constants
 * National Reading Project (NRP) — 88-Screen Digital Ecosystem
 * Safe synthetic test data only — never use real National IDs or production credentials.
 */

export const ENV = {
  apiBaseUrl: process.env.NRP_API_BASE_URL ?? 'http://localhost:5120',
  webDashboardUrl: process.env.NRP_WEB_URL ?? 'http://localhost:3000',
  mobileAppPackage: process.env.NRP_ANDROID_PKG ?? 'eg.nrp.participant',
  mobileBundleId: process.env.NRP_IOS_BUNDLE ?? 'eg.nrp.participant',
  seasonCode: 'nrp-s4',
  seasonId: 1,
} as const;

export const DESIGN_TOKENS = {
  colors: {
    brandTeal: '#00ACC1',
    spectrumPink: '#E91E63',
    spectrumOrange: '#F57C00',
    spectrumAmber: '#FFC107',
    spectrumGreen: '#4CAF50',
    mobileDarkChatBg: '#1E1E1E',
  },
  fonts: {
    mobilePrimary: 'Cairo',
    mobileSecondary: 'Tajawal',
    dashboardPrimary: 'Cairo',
    dashboardSecondary: 'Readex Pro',
  },
  heatmapSixTiers: [
    'very_high_navy',
    'high_forest_green',
    'medium_high_lime',
    'medium_amber_orange',
    'low_soft_rose_pink',
    'very_low_deep_magenta',
  ] as const,
} as const;

export const TEST_USERS = {
  participantOnboarding: {
    fullNameAr: 'يوسف أحمد',
    fullNameEn: 'Youssef Ahmed',
    username: 'e2e_youssef_ahmed',
    email: 'e2e.youssef@nrp-qa.test',
    phone: '+201001234567',
    nationalId: '29901010101234', // Synthetic 14-digit mock
    password: 'Strong@NrpE2e2026!',
    weakPassword: '123',
    governorate: { id: 1, code: 'CAI', svgRegionId: 'EG-C', name: 'Cairo', nameAr: 'القاهرة' },
    category: { code: 'diamond_reader', nameEn: 'The Diamond Reader', nameAr: 'القارئ الماسي', requiredBooks: 50, requiredPages: 10000, minWords: 150 },
    interests: ['Literature', 'Science', 'History', 'Philosophy'],
    targetLevel: 45,
    targetBooksOnMap: 24,
  },
  participantDossier: {
    fullNameAr: 'أحمد محمد عبد الله',
    fullNameEn: 'Ahmed Mohamed Abdallah',
    nrpCode: 'NRP-2024-001234',
    category: 'diamond_reader',
    tier: 'Diamond',
    governorate: 'Cairo',
    loggedBooks: 45,
    readingHours: 120,
    nationalRank: 45,
  },
  coordinator: {
    fullNameAr: 'د. سارة محمود',
    fullNameEn: 'Dr. Sara Mahmoud',
    username: 'e2e_coord_asyut',
    email: 'e2e.coordinator@nrp-qa.test',
    phone: '+201221234567',
    password: 'Coord@NrpE2e2026!',
    assignedGovernorate: { code: 'AST', svgRegionId: 'EG-AST', name: 'Asyut', nameAr: 'أسيوط' },
  },
  admin: {
    email: process.env.NRP_ADMIN_EMAIL ?? 'e2e.admin@nrp-qa.test',
    password: process.env.NRP_ADMIN_PASSWORD ?? 'Admin@NrpE2e2026!',
  },
} as const;

export const TEST_BOOKS = {
  catalogSample: {
    titleAr: 'أسس النقد الأدبي',
    titleEn: 'Foundations of Literary Criticism',
    authorAr: 'د. إبراهيم خليل',
    publisherAr: 'دار المسيرة',
    isbn13: '978-977-09-1234-5',
    pageCount: 320,
    resumePage: 45,
    category: 'Literature',
  },
  customManualBook: {
    titleAr: 'وهم الديمقراطية',
    authorAr: 'مؤلف تجريبي',
    publisherAr: 'دار الفكر',
    publishedYear: 2024,
    pageCount: 240,
    categoryId: 1, // Literature
    readingCompletedAt: '2026-12-15',
    keyInsights: 'الأفكار الرئيسية تشمل نقد الأنظمة التمثيلية وتعزيز الوعي النقدي.',
    shortSummary: 'ملخص قصير أقل من الحد الأدنى المطلوب.',
    validSummary150Words: Array.from({ length: 155 }, (_, i) => `كلمة${i + 1}`).join(' '),
    validSummary100Words: Array.from({ length: 105 }, (_, i) => `فكرة${i + 1}`).join(' '),
  },
  invalidIsbn: 'ABC-123',
  centralPublishBook: {
    title: 'E2E Central Accredited Volume',
    author: 'Dr. Tarek Hassan',
    publisher: 'General Egyptian Book Organization',
    isbn: '978-977-01-9988-7',
    pageCount: 280,
    genre: 'Philosophy',
    language: 'ar',
  },
} as const;

export const TEST_COMPLAINTS = {
  sampleCaseId: 'NRP-0089',
  subject: 'مراجعة درجة التقييم في المرحلة الثانية',
  type: 'evaluation_appeal',
  priority: 'urgent' as const,
  descriptionValid: 'أرجو مراجعة تقييم ملف القراءة الخاص بي حيث تم استيفاء عدد الكتب المطلوب والملخصات المعتمدة.',
  descriptionOver500: 'أ'.repeat(501),
  slaText: '3–5 business days',
  files: {
    validPdfUnder5Mb: 'fixtures/appeal_evidence_2mb.pdf',
    validJpgUnder5Mb: 'fixtures/book_cover_1mb.jpg',
    oversized6Mb: 'fixtures/oversized_6mb.pdf',
    spoofedExeAsJpg: 'fixtures/spoofed_mz.jpg',
  },
} as const;

export const EGYPT_27_GOVERNORATE_SVG_IDS = [
  'EG-C', 'EG-GZ', 'EG-KB', 'EG-ALX', 'EG-BH', 'EG-MT', 'EG-DK', 'EG-SHR', 'EG-GH',
  'EG-MNF', 'EG-KFS', 'EG-DT', 'EG-PTS', 'EG-IS', 'EG-SUZ', 'EG-SIN', 'EG-JS', 'EG-FYM',
  'EG-BNS', 'EG-MN', 'EG-AST', 'EG-WAD', 'EG-SHG', 'EG-KN', 'EG-LX', 'EG-ASN', 'EG-BA',
] as const;

export const TEN_KNOWLEDGE_SECTIONS = [
  'Philosophy',
  'Theatre and Art Section',
  'Rain / Biography',
  'Biography',
  'Christianity / History',
  'History',
  'Library (section)',
  'Science',
  'Poetry',
  'Community (section)',
] as const;

export const SLA_BUDGETS_MS = {
  mobileSplashReady: 2500,
  mobileScreenTransition: 500,
  dashboardInitialLoad: 3000,
  apiListP95: 350,
  apiWriteP95: 500,
  crossSurfaceSyncMax: 5000,
} as const;
