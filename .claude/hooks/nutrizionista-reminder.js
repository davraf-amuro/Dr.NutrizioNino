// Hook UserPromptSubmit: se la richiesta tocca il dominio nutrizionale,
// ricorda a Claude di invocare la skill `nutrizionista` prima di decidere.
// Input: JSON su stdin con il campo `prompt`. Output: additionalContext o niente.
// Su Copilot/Codex: non disponibile (gli hook sono di Claude Code); vale la regola scritta in CLAUDE.md.

const NUTRITION_PATTERN = new RegExp(
  [
    'aliment', 'cibo', 'cibi', 'ricett', 'ingredient',
    'macro', 'calori', '\\bkcal\\b', '\\bkj\\b', 'protein', 'carboidr', 'grassi', 'zuccher', 'fibr[ae]', '\\bsale\\b', 'sodio',
    'nutri', 'vitamin', 'minerali', 'integrator',
    'porzion', 'grammatur', 'peso cotto', 'peso crudo', '\\bresa\\b', 'cottura', '\\bcrud[oa]\\b', '\\bcott[oa]\\b',
    'impasto', 'pizz', 'farina',
    'diario', '\\bpast[oi]\\b', 'colazione', 'pranzo', '\\bcena\\b', 'spuntino',
    'etichett', 'tabella nutrizional',
    'dieta', 'fabbisogn', '\\btdee\\b', '\\bbmr\\b', 'massa magra', 'definizione', 'ricomposizione',
  ].join('|'),
  'i',
);

const CONTEXT = [
  'DOMINIO NUTRIZIONALE RILEVATO nella richiesta.',
  'Se la richiesta comporta una decisione nutrizionale (formule, macro, calorie, rese in cottura, pesi crudo/cotto,',
  'porzioni, lettura di etichette, categorie di alimenti, ricette, seed data, testi UI sul cibo, casi limite alimentari)',
  'e non è puramente tecnica (refactoring, build, git, infrastruttura), INVOCA la skill `nutrizionista` prima di decidere',
  'o proporre, e riporta il suo parere nella risposta o nel piano. Se è puramente tecnica, ignora questo promemoria.',
].join(' ');

let raw = '';
process.stdin.setEncoding('utf8');
process.stdin.on('data', (chunk) => { raw += chunk; });
process.stdin.on('end', () => {
  let prompt = '';
  try {
    prompt = JSON.parse(raw).prompt ?? '';
  } catch {
    return; // input non valido: nessun contesto, il prompt prosegue
  }
  if (!NUTRITION_PATTERN.test(prompt)) return;
  process.stdout.write(JSON.stringify({
    hookSpecificOutput: { hookEventName: 'UserPromptSubmit', additionalContext: CONTEXT },
  }));
});
