import { api } from './api.js';
import { el } from './ui.js';

let cache;

/** Taux de drop (mis en cache pour la page). */
export async function loadDropRates() {
  cache ??= api.dropRates();
  return cache;
}

export async function renderDropRates(container) {
  const rates = await loadDropRates();
  container.replaceChildren(
    ...rates.map((r) => el('li', { class: `rate ${r.isDrawable ? '' : 'rate--off'}`, style: { '--rarity': r.colorHex } },
      el('span', { class: 'rate__dot' }),
      el('span', { class: 'rate__name', text: r.name }),
      el('span', { class: 'rate__bar' }, el('span', { style: { width: `${r.percentage}%` } })),
      el('span', { class: 'rate__pct', text: r.isDrawable ? `${r.percentage.toLocaleString('fr-FR')} %` : 'aucune citation' }),
    )),
  );
}
