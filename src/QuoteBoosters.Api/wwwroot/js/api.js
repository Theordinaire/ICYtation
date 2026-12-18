// Module unique qui centralise les appels à l'API et la gestion du jeton JWT.

const TOKEN_KEY = 'quoteboosters.token';
const USERNAME_KEY = 'quoteboosters.username';

export const session = {
  get token() { return localStorage.getItem(TOKEN_KEY); },
  get username() { return localStorage.getItem(USERNAME_KEY); },
  get isLoggedIn() { return !!localStorage.getItem(TOKEN_KEY); },
  save({ token, username }) {
    localStorage.setItem(TOKEN_KEY, token);
    localStorage.setItem(USERNAME_KEY, username);
  },
  clear() {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USERNAME_KEY);
  },
};

/** Erreur portant le ProblemDetails renvoyé par l'API. */
export class ApiError extends Error {
  constructor(status, problem) {
    super(problem?.detail || problem?.title || `Erreur HTTP ${status}`);
    this.status = status;
    this.problem = problem ?? {};
    this.code = problem?.code;
  }
}

async function request(method, path, { body, query } = {}) {
  const url = new URL(`/api/${path}`, window.location.origin);
  for (const [k, v] of Object.entries(query ?? {})) {
    if (v !== undefined && v !== null) url.searchParams.set(k, v);
  }

  const headers = { Accept: 'application/json' };
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  if (session.token) headers.Authorization = `Bearer ${session.token}`;

  let response;
  try {
    response = await fetch(url, { method, headers, body: body !== undefined ? JSON.stringify(body) : undefined });
  } catch {
    throw new ApiError(0, { title: 'Serveur injoignable', detail: "Impossible de contacter l'API." });
  }

  const isJson = (response.headers.get('Content-Type') ?? '').includes('json');
  const data = isJson ? await response.json() : null;

  if (response.status === 401 && session.token && !path.startsWith('auth/')) {
    // Jeton expiré ou invalide : retour à la connexion.
    session.clear();
    window.location.href = '/index.html';
  }
  if (!response.ok) {
    // Erreurs de validation ASP.NET : on aplatit le dictionnaire "errors".
    if (data?.errors && !data.detail) {
      data.detail = Object.values(data.errors).flat().join(' ');
    }
    throw new ApiError(response.status, data);
  }
  return data;
}

export const api = {
  register: (username, password) => request('POST', 'auth/register', { body: { username, password } }),
  login: (username, password) => request('POST', 'auth/login', { body: { username, password } }),

  me: () => request('GET', 'me'),
  claimDailyReward: () => request('POST', 'me/daily-reward'),

  boosters: () => request('GET', 'boosters'),
  openBooster: (id) => request('POST', `boosters/${id}/open`),

  collection: () => request('GET', 'collection'),
  sell: (quoteId, quantity) => request('POST', `collection/${quoteId}/sell`, { query: { quantity } }),

  dropRates: () => request('GET', 'rarities/drop-rates'),
  history: (page = 1, pageSize = 5) => request('GET', 'history', { query: { page, pageSize } }),
};
