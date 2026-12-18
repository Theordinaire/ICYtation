// Petits utilitaires partagés par les pages (en-tête, notifications, éléments DOM).
import { api, session } from './api.js';

/** Crée un élément : el('div', { class: 'x', text: '...' }, enfants...). */
export function el(tag, attrs = {}, ...children) {
  const node = document.createElement(tag);
  for (const [key, value] of Object.entries(attrs)) {
    if (value === undefined || value === null || value === false) continue;
    if (key === 'text') node.textContent = value;
    else if (key === 'class') node.className = value;
    else if (key === 'style' && typeof value === 'object') {
      // setProperty est obligatoire pour les variables CSS (--rarity).
      for (const [prop, v] of Object.entries(value)) {
        if (prop.startsWith('--')) node.style.setProperty(prop, v);
        else node.style[prop] = v;
      }
    }
    else if (key.startsWith('on')) node.addEventListener(key.slice(2), value);
    else node.setAttribute(key, value === true ? '' : value);
  }
  for (const child of children.flat()) {
    if (child !== null && child !== undefined && child !== false) {
      node.append(child instanceof Node ? child : document.createTextNode(String(child)));
    }
  }
  return node;
}

export function toast(message, kind = 'info') {
  let host = document.querySelector('.toasts');
  if (!host) document.body.append(host = el('div', { class: 'toasts', 'aria-live': 'polite' }));
  const item = el('div', { class: `toast toast--${kind}`, text: message });
  host.append(item);
  setTimeout(() => item.classList.add('toast--out'), 3500);
  setTimeout(() => item.remove(), 4000);
}

export const formatCoins = (n) => `${n.toLocaleString('fr-FR')} 🪙`;

/** Redirige vers la connexion si l'utilisateur n'a pas de jeton. */
export function requireLogin() {
  if (!session.isLoggedIn) {
    window.location.replace('/index.html');
    return false;
  }
  return true;
}

/** Remplit l'en-tête commun : pseudo, solde, déconnexion. */
export function initHeader() {
  const name = document.querySelector('[data-username]');
  if (name) name.textContent = session.username ?? '';
  document.querySelector('[data-logout]')?.addEventListener('click', () => {
    session.clear();
    window.location.href = '/index.html';
  });
}

export function setBalance(coins) {
  document.querySelectorAll('[data-balance]').forEach((n) => {
    n.textContent = formatCoins(coins);
    n.classList.remove('bump');
    void n.offsetWidth; // relance l'animation
    n.classList.add('bump');
  });
}

export async function refreshMe() {
  const me = await api.me();
  setBalance(me.coins);
  return me;
}
