// Эксперимент B — Stress Testing: 50 -> 100 -> 200 -> 400 пайдаланушы,
// әр кезеңде p95 өлшенеді және өнімділік төмендейтін шек анықталады.
import http from 'k6/http';
import { check, sleep } from 'k6';

const BASE = __ENV.BASE_URL || 'http://localhost:5000';
const STEP = __ENV.STEP || '30s';
const stepSec = parseInt(STEP, 10);

function stage(vus, index) {
  return { executor: 'constant-vus', vus, duration: STEP, startTime: `${index * stepSec}s`, gracefulStop: '5s' };
}

export const options = {
  scenarios: { u050: stage(50, 0), u100: stage(100, 1), u200: stage(200, 2), u400: stage(400, 3) },
  thresholds: {
    // әр кезеңнің p95 және қате үлесі есепте бөлек көрсетіледі
    'http_req_duration{scenario:u050}': ['p(95)<500'],
    'http_req_duration{scenario:u100}': ['p(95)<500'],
    'http_req_duration{scenario:u200}': ['p(95)<500'],
    'http_req_duration{scenario:u400}': ['p(95)<500'],
    'http_req_failed{scenario:u050}': ['rate<0.01'],
    'http_req_failed{scenario:u100}': ['rate<0.01'],
    'http_req_failed{scenario:u200}': ['rate<0.01'],
    'http_req_failed{scenario:u400}': ['rate<0.01'],
  },
};

export default function () {
  const id = 1 + Math.floor(Math.random() * 200);
  const r = http.get(`${BASE}/api/products/${id}`);
  check(r, { 'status 200': (res) => res.status === 200 });
  sleep(0.5);
}
