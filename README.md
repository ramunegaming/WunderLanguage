# WunderLanguage

Live Japanese game-text capture and translation overlay — built for learners playing Japanese games in English.

Attach it to an emulator window, set a game region, and WunderLanguage captures Japanese text as it appears in-game, publishing faithful Japanese alongside an English translation in a live side panel. Japanese first, always: the published source must match what's on screen before anything gets translated.

- Website: https://www.ramunesoft.com
- WunderLanguage page: https://www.ramunesoft.com/software/wunderlanguage

## What it does

- **Window capture loop** (~1s): focus-gated capture with static-frame skip, so it only works while you play.
- **OCR sidecar (Python):** EasyOCR detection + manga-ocr recognition with beam candidates, served locally.
- **Stability machine (C#):** candidate formation, growth/typewriter tracking, pageturn and scroll roads, duplicate suppression — decides what is genuine, complete, and worth publishing.
- **Per-game packs:** signatures, title handling, vocabularies, glossaries, and calibration scoped per title — on top of shared, game-blind systems that improve with every onboarded game.
- **Translation downstream:** DeepL primary with an offline fallback, translation cache, and name masking.

## What makes it interesting

- **Compounding loops:** banked correction pairs, confusion re-mining, battle-name memory, vocabulary self-proposal, per-game stability profiles — symbolic learning (no model training) where each onboarded game strengthens the shared system for all games.
- **Evidence discipline:** append-only capture corpora, replay parity checks, simulated replays with fire-overlap metrics, and a hand-read truth eval set. Behavior changes are measured before they ship.
- **Two runtimes, one budget:** a C# host plus a Python OCR sidecar cooperating under a 6GB VRAM budget with process survival (job ownership, auto-restart, death forensics).

## Architecture

```
game window
   │  WGC / PrintWindow capture (~1s focus-gated loop)
   ▼
C# host  (WunderLanguage.Host)
   ├─ capture + stability machine     what is real, complete, worth publishing
   ├─ pack registry                   window-title routing → per-game declared content
   ├─ publish UI                      side panel: JA source + EN translation, pop-out feed
   └─ sidecar supervisor              spawn, health, VRAM/commit budget, death forensics
          │  local HTTP
          ▼
Python OCR sidecar  (ocr-service)          translation downstream
   ├─ EasyOCR detection                    ├─ DeepL primary
   ├─ manga-ocr recognition + beams        ├─ offline fallback (local CAT model)
   └─ per-game fixups/patches              └─ cache + name masking
```

## By the numbers

| Metric | Value |
|---|---|
| C# host | ~27,000 lines across 48 files |
| Capture subsystem alone | 16,200 lines / 13 files |
| Python OCR sidecar | ~1,600 lines (main pipeline: 1,386) |
| Engineering ledgers | `ROADMAP.md` 112 KB + `BOOKS.md` 229 KB (~4,700 lines) |
| Offline gate suite | 10 gates (G1–G10), ALL PASS required on every batch |
| Games onboarded | Okami (4 legs), Catherine, Kingdom Hearts 3D (5 legs) — Persona 4 Golden next |
| Evaluation | 17 hand-read batches + verified truth set (`eval/`) |
| Instrumented sessions | 600+ logged session starts in the current log window, each with full forensics (hitch probes, death forensics, spend counters) |

## Repository contents

This repository is the **review layer**: the extent of the work is visible here, the product is not cloneable from here.

- [`ROADMAP.md`](ROADMAP.md) — milestone tracker and outstanding-gates board
- [`BOOKS.md`](BOOKS.md) — the engineering log: every batch, root cause, proof, revert phrase
- [`PERFORMANCE.md`](PERFORMANCE.md) — measured session numbers (SLOs, latencies, budgets)
- [`SYNTHETIC.md`](SYNTHETIC.md) — synthetic regression frame spec (evaluation data only)
- [`WunderLanguage-Design-Handover.pdf`](WunderLanguage-Design-Handover.pdf) — design handover document
- [`eval/`](eval/) — hand-verified truth set used for evaluation
- [`samples/`](samples/) — a taste of the source: pack contract, registry, structure-only pack skeleton
- [`collect_logs.ps1`](collect_logs.ps1) — one-command log collection bundle used for support/triage

**The engine source — capture, OCR, and translation pipeline — is private** and ships with the product. It is not in this repository or its history.

## Status

Active development. See [`ROADMAP.md`](ROADMAP.md) for the milestone tracker and [`BOOKS.md`](BOOKS.md) for the engineering log.

## Source & license

The engine source is closed; this repository intentionally carries the docs, ledgers, eval set, and representative samples only.

Published materials are licensed under the [WunderLanguage Materials License v1.0](LICENSE): you may study them and build **simple live-translation tools** on them — capture → OCR → translate → display, in categories like menus, decisions, titles, without the full feature set — with attribution. Reserved solely for us: **communal language-learning features** (present or future), our **CAT Translate refinements**, the full WunderLanguage software, and the WunderLanguage / RamuneSoft names and marks. Copyright © 2026 John Frederick Crean, published by RamuneSoft.
