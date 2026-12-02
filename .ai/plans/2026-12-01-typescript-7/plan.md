# Passaggio del frontend a TypeScript 7

Data: 2026-12-01
Stato: BLOCCATO — in attesa di TypeScript 7.1 stabile e di un vue-tsc stabile che lo supporti
Branch: da decidere (proposto: plan/typescript-7)

## Obiettivo

Portare `src/Dr.NutrizioNino.WebVue` da `typescript ~5.9.3` a TypeScript 7 mantenendo `vue-tsc` (type-check dentro `npm run build`).

## Esito della Fase 1 (verifica supporto, 2026-12-01)

- `vue-tsc` 3.3.14 dichiara peer `typescript >=5.0.0`, ma `@volar/typescript` resta `<7`; segnalato crash con TypeScript 7.0.2 (errore di package export).
- Il supporto reale a tsgo è bloccato sull'API prevista per TypeScript 7.1 (microsoft/TypeScript#63800); arriverà con Vue Language Tools v4 (vuejs/language-tools#6170, alpha, solo TS 7.1).
- Fonti: vuejs/language-tools#5381, #6170 (issue e roundup della community, non annunci ufficiali).

Conclusione: la prova su branch (Fase 2) oggi fallirebbe. Piano sospeso.

## Condizione di ripresa

Riprendere quando **entrambe** sono vere:
- TypeScript 7.1 stabile pubblicato
- release stabile di `vue-tsc` (v4) che dichiara il supporto a TS 7

Controllo rapido: `npm view vue-tsc version peerDependencies` e `npm view @volar/typescript peerDependencies`.

## Scope (quando ripreso)

### File da modificare
- `src/Dr.NutrizioNino.WebVue/package.json` (`typescript`, `vue-tsc`, eventuali `@vue/tsconfig`)
- `src/Dr.NutrizioNino.WebVue/package-lock.json`
- `tsconfig*.json` solo se TS 7 rimuove opzioni usate

### Perimetro negativo
- Sorgenti `.vue`/`.ts` salvo errori di tipo nuovi (da elencare, non correggere in blocco)
- Backend .NET
- Nessun commit automatico

## Fasi

### Fase 1: verifica supporto
- **Stato**: [x] (esito negativo, vedi sopra)

### Fase 2: prova su branch
- **Stato**: [ ]
- **Dipende da**: 1 + condizione di ripresa
- **Modello**: sessione
- **Precondizione**: condizione di ripresa soddisfatta
- **File**: `package.json`, `package-lock.json`, `tsconfig*.json`
- **Operazione**: EDIT (npm install)
- **Azione**: `npm install -D typescript@7 vue-tsc@<versione con supporto>`
- **Tool ammessi**: npm
- **Verifica passo**: `npm run build` exit 0, `npx eslint .` (senza `--fix`) exit 0, `npm audit --omit=dev` 0
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 2: <cosa>` in plan.md, non procedere

## Criteri di verifica finale
- [ ] `npm outdated` senza typescript
- [ ] build e lint con esito riportato
- [ ] Nessun commit automatico
