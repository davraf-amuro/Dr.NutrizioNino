# Aggiornamento minor dei pacchetti npm del frontend

Data: 2026-12-01
Stato: COMPLETATO
Branch: plan/alimenti-foto-diario (proposto: branch corrente, come il piano NuGet) (scelta utente)

## Obiettivo

Aggiornare i 4 pacchetti npm con salto minor in `src/Dr.NutrizioNino.WebVue`, dentro i range `^` già dichiarati. TypeScript resta su 5.9.x.

| Pacchetto | Da → a |
|---|---|
| vue-router | 5.5.3 → 5.6.0 |
| @vitejs/plugin-vue | 6.0.11 → 6.1.0 |
| eslint | 10.15.0 → 10.16.0 |
| eslint-plugin-vue | 10.12.1 → 10.13.0 |

## Scope

### File da modificare
- `src/Dr.NutrizioNino.WebVue/package-lock.json` (e `package.json` solo se npm riscrive i range)

### Perimetro negativo
- typescript (MAJOR 7 → piano dedicato)
- Script `lint` (`--ext`, `@rushstack/eslint-patch`): solo segnalati, non toccati
- Sorgenti `.vue`/`.ts`: la verifica lint gira **senza `--fix`** (lo script `lint` ha `--fix` e riscriverebbe file fuori scope)
- Backend .NET

## Fasi

### Fase 1: npm update dei 4 pacchetti
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione
- **Precondizione**: `npm outdated` mostra le 4 voci minor
- **File**: `src/Dr.NutrizioNino.WebVue/package-lock.json`
- **Operazione**: EDIT (comando npm)
- **Azione**: `npm update vue-router @vitejs/plugin-vue eslint eslint-plugin-vue`
- **Tool ammessi**: npm
- **Verifica passo**: `npm outdated` mostra solo typescript
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 1: <cosa>` in plan.md, non procedere

### Fase 2: Build e lint
- **Stato**: [x]
- **Dipende da**: 1
- **Modello**: sessione
- **Precondizione**: Fase 1 [x]
- **File**: —
- **Operazione**: comando (verifica)
- **Azione**: `npm run build` (include il type-check), `npx eslint .` senza `--fix`, `npm audit --omit=dev`
- **Tool ammessi**: npm
- **Verifica passo**: build exit 0; eslint senza nuovi errori rispetto a prima; audit 0 vulnerabilità
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 2: <cosa>` in plan.md, non procedere

## Criteri di verifica finale
- [x] `npm outdated` mostra solo typescript
- [x] Build e lint con l'esito riportato
- [x] `git status`: in WebVue cambiano solo package-lock.json / package.json
- [x] Nessun commit automatico

## Note di esecuzione
- ESLint prima/dopo: 0 errori, 0 warning (senza `--fix`). Build exit 0 (solo warning chunk > 500 kB, preesistente).
- `npm audit --omit=dev`: 0. `npm audit` completo: 1 critical su `cross-spawn 7.0.6` (dev, via eslint e npm-run-all2), fuori scope: proposto `npm audit fix` a parte.
