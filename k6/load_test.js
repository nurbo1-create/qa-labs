// Эксперимент A — Load Testing: 50 пайдаланушы, 2 минут (Дәріс 11, 15.4-тапсырма)
import http from 'k6/http';
import { check, sleep } from 'k6';

const BASE = __ENV.BASE_URL || 'http://localhost:5000';
const VUS = Number(__ENV.VUS || 50);
const DURATION = __ENV.DURATION || '2m';

export const options = {
  scenarios: {
    load: { executor: 'constant-vus', vus: VUS, duration: DURATION },
  },
  thresholds: {
    http_req_duration: ['p(95)<500'],   // 95% сұраныс 500 мс-тан жылдам
    http_req_failed: ['rate<0.01'],     // қате үлесі 1%-дан аз
    checks: ['rate>0.99'],
  },
};

export default function () {
  const categories = ['Электроника', 'Книги', 'Одежда', 'Дом', 'Спорт'];
  const cat = categories[Math.floor(Math.random() * categories.length)];
  const list = http.get(`${BASE}/api/products?category=${encodeURIComponent(cat)}&page=1`, { tags: { name: 'catalog' } });
  check(list, { 'каталог: 200': (r) => r.status === 200 });
  sleep(1);
  const id = 1 + Math.floor(Math.random() * 200);
  const card = http.get(`${BASE}/api/products/${id}`, { tags: { name: 'product' } });
  check(card, { 'карточка: 200': (r) => r.status === 200 });
  sleep(1);
}
