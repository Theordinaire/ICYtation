-- =============================================================================
-- QuoteBoosters : données d'exemple
-- À exécuter dans pgAdmin (Query Tool) sur la base "quoteboosters",
-- APRÈS `dotnet ef database update` (les tables doivent exister).
--
-- Le script est ré-exécutable : il n'insère pas deux fois la même rareté,
-- le même booster ou la même citation.
-- Les identifiants (id) sont générés automatiquement : ne les précisez pas.
-- =============================================================================

-- Ce fichier est en UTF-8 : sans cette ligne, psql sous Windows lit le fichier
-- avec l'encodage de la console et enregistre « Ã‰pique » au lieu de « Épique ».
SET client_encoding = 'UTF8';

BEGIN;

-- -----------------------------------------------------------------------------
-- Raretés
--   drop_weight : poids relatif (60 + 25 + 10 + 4 + 1 = 100 => 60 %, 25 %...)
--   sell_value  : pièces gagnées par doublon revendu
--   sort_order  : ordre d'affichage (de la plus commune à la plus rare)
-- -----------------------------------------------------------------------------
INSERT INTO rarities (name, color_hex, drop_weight, sort_order, sell_value) VALUES
    ('Commune',     '#B0B3C0', 60, 1,   5),
    ('Peu commune', '#4FD18B', 25, 2,  10),
    ('Rare',        '#4A9DFF', 10, 3,  25),
    ('Épique',      '#B26BFF',  4, 4,  60),
    ('Légendaire',  '#FFB940',  1, 5, 150)
ON CONFLICT (name) DO NOTHING;

-- -----------------------------------------------------------------------------
-- Types de boosters (prix en pièces)
-- -----------------------------------------------------------------------------
INSERT INTO booster_types (name, price, card_count, is_active)
SELECT v.name, v.price, v.card_count, TRUE
FROM (VALUES
    ('Classique', 100,  5),
    ('Grand',     180, 10)
) AS v(name, price, card_count)
WHERE NOT EXISTS (SELECT 1 FROM booster_types b WHERE b.name = v.name);

-- -----------------------------------------------------------------------------
-- Citations d'exemple (à remplacer par les vôtres)
-- Dans une chaîne SQL, une apostrophe s'écrit en la doublant : 'l''habit'.
-- La rareté est retrouvée par son nom.
-- -----------------------------------------------------------------------------
INSERT INTO quotes (text, author, rarity_id, is_active)
SELECT v.text, v.author, r.id, TRUE
FROM (VALUES
    -- Commune
    ('Rien ne sert de courir ; il faut partir à point.',               'Jean de La Fontaine', 'Commune'),
    ('Il faut cultiver notre jardin.',                                 'Voltaire',            'Commune'),
    ('Le doute est le commencement de la sagesse.',                    'Aristote',            'Commune'),
    ('La patience est amère, mais son fruit est doux.',                'Jean-Jacques Rousseau','Commune'),
    ('Qui ne risque rien n''a rien.',                                  'Proverbe',            'Commune'),
    ('Petit à petit, l''oiseau fait son nid.',                         'Proverbe',            'Commune'),
    ('L''habit ne fait pas le moine.',                                 'Proverbe',            'Commune'),
    ('Rome ne s''est pas faite en un jour.',                           'Proverbe',            'Commune'),
    -- Peu commune
    ('Je pense, donc je suis.',                                        'René Descartes',      'Peu commune'),
    ('L''enfer, c''est les autres.',                                   'Jean-Paul Sartre',    'Peu commune'),
    ('Le cœur a ses raisons que la raison ne connaît point.',          'Blaise Pascal',       'Peu commune'),
    ('On ne voit bien qu''avec le cœur. L''essentiel est invisible pour les yeux.', 'Antoine de Saint-Exupéry', 'Peu commune'),
    ('Connais-toi toi-même.',                                          'Socrate',             'Peu commune'),
    -- Rare
    ('Ce qui ne me tue pas me rend plus fort.',                        'Friedrich Nietzsche', 'Rare'),
    ('Le génie est fait d''un pour cent d''inspiration et de quatre-vingt-dix-neuf pour cent de transpiration.', 'Thomas Edison', 'Rare'),
    ('Impossible n''est pas français.',                                'Napoléon Ier',        'Rare'),
    ('Rien n''est permanent, sauf le changement.',                     'Héraclite',           'Rare'),
    -- Épique
    ('Deviens ce que tu es.',                                          'Pindare',             'Épique'),
    ('L''imagination est plus importante que le savoir.',              'Albert Einstein',     'Épique'),
    -- Légendaire
    ('Je ne sais qu''une chose, c''est que je ne sais rien.',          'Socrate',             'Légendaire'),
    ('Être ou ne pas être, telle est la question.',                    'William Shakespeare', 'Légendaire')
) AS v(text, author, rarity_name)
JOIN rarities r ON r.name = v.rarity_name
WHERE NOT EXISTS (SELECT 1 FROM quotes q WHERE q.text = v.text);

COMMIT;

-- Vérification : nombre de citations actives par rareté
SELECT r.name, r.drop_weight, r.sell_value, COUNT(q.id) FILTER (WHERE q.is_active) AS citations_actives
FROM rarities r
LEFT JOIN quotes q ON q.rarity_id = r.id
GROUP BY r.id
ORDER BY r.sort_order;
