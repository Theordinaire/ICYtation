import { api } from './api.js';
import { el, toast, initHeader, requireLogin, setBalance, refreshMe, formatCoins } from './ui.js';
import { renderDropRates } from './dropRates.js';

let data;
let filter = 'all';
let ownedOnly = false;

if (requireLogin()) {
  initHeader();
  document.querySelector('#owned-only').addEventListener('change', (e) => { ownedOnly = e.target.checked; renderGrid(); });
  Promise.all([refreshMe(), load(), renderDropRates(document.querySelector('#drop-rates'))])
    .catch((err) => toast(err.message, 'error'));
}

async function load() {
  data = await api.collection();
  renderProgress();
  renderFilters();
  renderGrid();
}

function renderProgress() {
  const pct = data.totalCount ? Math.round((data.ownedCount / data.totalCount) * 100) : 0;
  document.querySelector('#progress-total').textContent = `${data.ownedCount} / ${data.totalCount} citations (${pct} %)`;
  document.querySelector('#progress').replaceChildren(...data.rarities.map((r) =>
    el('li', { class: 'progress', style: { '--rarity': r.colorHex } },
      el('span', { class: 'progress__name', text: r.name }),
      el('span', { class: 'progress__bar' }, el('span', { style: { width: r.total ? `${(r.owned / r.total) * 100}%` : '0' } })),
      el('span', { class: 'progress__count', text: `${r.owned} / ${r.total}` }),
    )));
}

function renderFilters() {
  const make = (value, label, color) => el('button', {
    type: 'button',
    class: `filter ${filter === value ? 'active' : ''}`,
    style: color ? { '--rarity': color } : undefined,
    text: label,
    onclick: () => { filter = value; renderFilters(); renderGrid(); },
  });
  document.querySelector('#filters').replaceChildren(
    make('all', 'Toutes'),
    ...data.rarities.map((r) => make(String(r.id), r.name, r.colorHex)),
  );
}

function renderGrid() {
  const rarityById = Object.fromEntries(data.rarities.map((r) => [r.id, r]));
  const quotes = data.quotes
    .filter((q) => filter === 'all' || String(q.rarityId) === filter)
    .filter((q) => !ownedOnly || q.owned);

  const grid = document.querySelector('#grid');
  if (quotes.length === 0) {
    grid.replaceChildren(el('p', { class: 'muted', text: 'Aucune citation à afficher.' }));
    return;
  }
  grid.replaceChildren(...quotes.map((q) => buildCard(q, rarityById[q.rarityId])));
}

function buildCard(q, rarity) {
  return el('article', {
    class: `card card--static ${q.owned ? '' : 'card--missing'}`,
    style: { '--rarity': rarity.colorHex },
  },
    el('div', { class: 'card__front' },
      el('span', { class: 'card__rarity', text: rarity.name }),
      el('blockquote', { class: 'card__text', text: q.text }),
      el('cite', { class: 'card__author', text: q.author }),
      q.owned ? el('span', { class: 'card__qty', text: `×${q.quantity}` }) : el('span', { class: 'card__qty', text: 'Non possédée' }),
      !q.isActive ? el('span', { class: 'card__retired', text: 'Retirée' }) : null,
      q.duplicates > 0 ? buildSell(q, rarity) : null,
    ),
  );
}

function buildSell(q, rarity) {
  const input = el('input', { type: 'number', min: 1, max: q.duplicates, value: q.duplicates, 'aria-label': 'Quantité à revendre' });
  const btn = el('button', { type: 'button', class: 'btn btn--small' });
  const label = () => { btn.textContent = `Revendre (+${(Number(input.value) || 0) * rarity.sellValue})`; };
  input.addEventListener('input', label);
  label();

  btn.addEventListener('click', async () => {
    const quantity = Number(input.value);
    if (!Number.isInteger(quantity) || quantity < 1 || quantity > q.duplicates) {
      toast(`Choisissez entre 1 et ${q.duplicates} doublon(s).`, 'error');
      return;
    }
    if (!confirm(`Revendre ${quantity} doublon(s) pour ${formatCoins(quantity * rarity.sellValue)} ?`)) return;
    btn.disabled = true;
    try {
      const r = await api.sell(q.quoteId, quantity);
      setBalance(r.coins);
      toast(`+${r.coinsEarned} pièces`, 'success');
      await load();
    } catch (err) {
      toast(err.message, 'error');
      btn.disabled = false;
    }
  });

  return el('div', { class: 'sell' },
    el('span', { class: 'muted', text: `${q.duplicates} doublon(s)` }), input, btn);
}
