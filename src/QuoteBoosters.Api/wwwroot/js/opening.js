// Animation d'ouverture : cartes face cachée, retournées au clic ou automatiquement.
import { el } from './ui.js';
import { loadDropRates } from './dropRates.js';

const AUTO_DELAY_MS = 650;

export async function showOpening(result) {
  const rates = await loadDropRates().catch(() => []);
  const pctById = Object.fromEntries(rates.map((r) => [r.id, r.percentage]));

  return new Promise((resolve) => {
    let autoTimer = null;
    const cards = result.cards.map((card, i) => buildCard(card, i, pctById[card.rarity.id]));
    const remaining = () => cards.filter((c) => !c.classList.contains('flipped'));

    const flip = (card) => {
      if (card.classList.contains('flipped')) return;
      card.classList.add('flipped');
      card.setAttribute('aria-pressed', 'true');
      if (remaining().length === 0) finish();
    };

    const autoBtn = el('button', { class: 'btn', type: 'button', text: 'Retourner automatiquement' });
    const allBtn = el('button', { class: 'btn btn--ghost', type: 'button', text: 'Tout révéler' });
    const closeBtn = el('button', { class: 'btn btn--primary', type: 'button', text: 'Continuer', hidden: true });

    const overlay = el('div', { class: 'overlay', role: 'dialog', 'aria-modal': 'true', 'aria-label': `Ouverture : ${result.booster.name}` },
      el('div', { class: 'opening' },
        el('h2', { text: result.booster.name }),
        el('p', { class: 'muted', text: 'Cliquez sur les cartes pour les retourner.' }),
        el('div', { class: `opening__cards ${cards.length > 5 ? 'opening__cards--many' : ''}` }, cards),
        el('div', { class: 'opening__actions' }, autoBtn, allBtn, closeBtn),
      ),
    );

    cards.forEach((card) => {
      card.addEventListener('click', () => flip(card));
      card.addEventListener('keydown', (e) => {
        if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); flip(card); }
      });
    });

    autoBtn.addEventListener('click', () => {
      autoBtn.disabled = true;
      const step = () => {
        const next = remaining()[0];
        if (!next) return;
        flip(next);
        autoTimer = setTimeout(step, AUTO_DELAY_MS);
      };
      step();
    });
    allBtn.addEventListener('click', () => remaining().forEach((c, i) => setTimeout(() => flip(c), i * 90)));

    function finish() {
      clearTimeout(autoTimer);
      autoBtn.hidden = true;
      allBtn.hidden = true;
      closeBtn.hidden = false;
      closeBtn.focus();
    }

    closeBtn.addEventListener('click', () => {
      overlay.classList.add('overlay--out');
      setTimeout(() => { overlay.remove(); resolve(); }, 200);
    });

    document.body.append(overlay);
    requestAnimationFrame(() => overlay.classList.add('overlay--in'));
    cards[0]?.focus();
  });
}

function buildCard(card, index, percentage) {
  const shine = percentage !== undefined && percentage < 15; // raretés rares : éclat animé
  return el('div', {
    class: `card card--flippable ${shine ? 'card--shine' : ''}`,
    style: { '--rarity': card.rarity.colorHex, '--delay': `${index * 70}ms` },
    tabindex: '0',
    role: 'button',
    'aria-pressed': 'false',
    'aria-label': `Carte ${index + 1}`,
  },
    el('div', { class: 'card__inner' },
      el('div', { class: 'card__back' }, el('span', { text: '❝' })),
      el('div', { class: 'card__front' },
        card.isNew ? el('span', { class: 'badge-new', text: 'NOUVEAU' }) : null,
        el('span', { class: 'card__rarity', text: card.rarity.name }),
        el('blockquote', { class: 'card__text', text: card.text }),
        el('cite', { class: 'card__author', text: card.author }),
        card.isNew ? null : el('span', { class: 'card__qty', text: `×${card.quantity}` }),
      ),
    ),
  );
}
