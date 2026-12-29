// Real k6 load test script targeting actual MyApi NRP v5.0 endpoints.
// Usage (after installing k6):
//   k6 run -e BASE_URL=http://localhost:5120 database/v5/scripts/api_load_test.js

import http from 'k6/http';
import { check, sleep } from 'k6';

const BASE_URL = __ENV.BASE_URL || 'http://localhost:5120';

export const options = {
  stages: [
    { duration: '15s', target: 25 },
    { duration: '45s', target: 100 },
    { duration: '15s', target: 0 },
  ],
  thresholds: {
    http_req_duration: ['p(95)<500'],
    http_req_failed: ['rate<0.01'],
  },
};

export default function () {
  const govId = Math.floor(Math.random() * 27) + 1;

  const responses = http.batch([
    ['GET', `${BASE_URL}/api/books?page=1&pageSize=20&sortBy=priority`],
    ['GET', `${BASE_URL}/api/categories/tree`],
    ['GET', `${BASE_URL}/api/governorates/${govId}/stats`],
    ['GET', `${BASE_URL}/api/competitions/seasons/current`],
    ['GET', `${BASE_URL}/api/faqs`],
  ]);

  responses.forEach((res) => {
    check(res, {
      'status is 200': (r) => r.status === 200,
    });
  });

  sleep(0.5);
}
