import { api } from './api.js';
import { el, toast, initHeader, requireLogin, setBalance, refreshMe, formatCoins } from './ui.js';
import { renderDropRates } from './dropRates.js';
import { showOpening } from './opening.js';

const dailyBtn = document.querySelector('#daily-btn');
const dailyInfo = document.querySelector('#daily-info');
let me;
let countdown;

async function init() {
  try {
    await Promise.all([loadMe(), loadBoosters(), renderDropRates(document.querySelector('#drop-rates')), loadHistory(1)]);
  } catch (err) {
    toast(err.message, 'error');
  }
}

async function loadMe() {
  me = await refreshMe();
  renderDaily();
}

function renderDaily() {
  clearInterval(countdown);
  dailyBtn.textContent = `Récompense quotidienne (+${me.dailyRewardAmount})`;
  const next = me.nextDailyRewardAt ? new Date(me.nextDailyRewardAt) : null;
  const tick = () => {
    const ms = next ? next - Date.now() : 0;
    if (ms <= 0) {
      dailyBtn.disabled = false;
      dailyInfo.textContent = 'Disponible !';
      clearInterval(countdown);
      return;
    }
    dailyBtn.disabled = true;
    const h = Math.floor(ms / 3.6e6), m = Math.floor((ms % 3.6e6) / 6e4), s = Math.floor((ms % 6e4) / 1000);
    dailyInfo.textContent = `Prochaine dans ${h} h ${String(m).padStart(2, '0')} min ${String(s).padStart(2, '0')} s`;
  };
  tick();
  countdown = setInterval(tick, 1000);
}

dailyBtn.addEventListener('click', async () => {
  dailyBtn.disabled = true;
  try {
    const r = await api.claimDailyReward();
    setBalance(r.coins);
    me = { ...me, coins: r.coins, nextDailyRewardAt: r.nextDailyRewardAt };
    toast(`+${r.reward} pièces !`, 'success');
    renderDaily();
  } catch (err) {
    toast(err.message, 'error');
    await loadMe();
  }
});

async function loadBoosters() {
  const boosters = await api.boosters();
  const list = document.querySelector('#boosters');
  if (boosters.length === 0) {
    list.replaceChildren(el('p', { class: 'muted', text: 'Aucun booster disponible pour le moment.' }));
    return;
  }
  list.replaceChildren(...boosters.map((b) => {
    const btn = el('button', { class: 'btn btn--primary', type: 'button', text: 'Ouvrir' });
    btn.addEventListener('click', () => openBooster(b, btn));
    return el('article', { class: 'booster' },
      el('div', { class: 'booster__pack' }, el('span', { text: '❝' }), el('strong', { text: b.cardCount }), el('small', { text: 'cartes' })),
      el('h3', { text: b.name }),
      el('p', { class: 'booster__price', text: formatCoins(b.price) }),
      btn,
    );
  }));
}

async function openBooster(booster, button) {
  if (me && me.coins < booster.price) {
    toast(`Solde insuffisant : il vous faut ${booster.price} pièces.`, 'error');
    return;
  }
  document.querySelectorAll('#boosters button').forEach((b) => (b.disabled = true));
  try {
    const result = await api.openBooster(booster.id);
    me = { ...me, coins: result.coins };
    setBalance(result.coins);
    await showOpening(result);
    loadHistory(1);
  } catch (err) {
    toast(err.message, 'error');
  } finally {
    document.querySelectorAll('#boosters button').forEach((b) => (b.disabled = false));
    button.focus();
  }
}

async function loadHistory(page) {
  const container = document.querySelector('#history');
  const data = await api.history(page, 5);
  if (data.totalCount === 0) {
    container.replaceChildren(el('p', { class: 'muted', text: 'Aucune ouverture pour le moment.' }));
    return;
  }
  const items = data.items.map((o) => el('li', { class: 'history__item' },
    el('div', { class: 'history__head' },
      el('strong', { text: o.boosterName }),
      el('span', { class: 'muted', text: `${new Date(o.openedAt).toLocaleString('fr-FR')} · ${formatCoins(o.pricePaid)}` }),
    ),
    el('div', { class: 'history__cards' }, o.cards.map((c) => el('span', {
      class: 'chip', style: { '--rarity': c.rarity.colorHex }, title: `${c.text} — ${c.author}`,
    }, c.wasNew ? '★ ' : '', c.rarity.name))),
  ));
  const pager = el('div', { class: 'pager' },
    el('button', { class: 'btn btn--ghost', type: 'button', text: '‹ Précédent', disabled: page <= 1, onclick: () => loadHistory(page - 1) }),
    el('span', { class: 'muted', text: `Page ${data.page} / ${data.totalPages}` }),
    el('button', { class: 'btn btn--ghost', type: 'button', text: 'Suivant ›', disabled: page >= data.totalPages, onclick: () => loadHistory(page + 1) }),
  );
  container.replaceChildren(el('ul', { class: 'history' }, items), pager);
}

// Démarrage (après la déclaration de toutes les constantes du module).
if (requireLogin()) {
  initHeader();
  init();
}
