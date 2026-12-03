# WunderLanguage — What The Books Taught Us

> DEV-ONLY: exclude from the release/packaging manifest. Internal notes,
> not user documentation.

Reading log + applied lessons from every volume studied in this project,
kept so future sessions (or future contributors) don't re-derive them.
Rule governing all of it: books are read for applicable concepts only;
nothing is implemented without a cited failure or a measured win.

Project-wide disciplines that came out of the reading:
- Panel proof over compile proof; new drift needs cited truth (log/panel/screenshot).
- Corpora under `%AppData%\WunderLanguage\corpus\` are never rewritten.
- One thing at a time; every batch ships a revert phrase.
- Governing principles (gate every change):
  1. Scalability: untested future games playable with zero personal
     intervention. Pack-scoped or game-blind work only.
  2. Reliability: accurate reads, accurate translations, posts landing
     with the on-screen text (latency is correctness), every screen read
     as what it is (menus, battle UI, decisions, titles). Omission over
     misteaching, always.
  3. Adaptability: survives setup variance — machines, ROMs, games,
     programs. Degrades gracefully, never assumes the dev machine.
- No finetuning on live outputs ever (circularity + bias feedback);
  adaptation lives in the symbolic layer (packs, memos, caches, thresholds).

---

## 1. Systems Performance (Gregg) — 12 chapters

The observability book. Nearly everything in `PERFORMANCE.md` traces to it.

**Applied:**
- Baseline statistics + latency breakdown per stage: `[loop-cost]`
  (cap/det/rec/pub), `[startup]` staged markers, per-minute pressure line.
- Observer-effect audit: one `FileLogger.Log` costs ~0.2 ms here
  (`[log-cost]` probe at startup) — observability must not be the tax.
- Bottleneck-first discipline: Defender exclusions for venv + HF cache
  (45.8 s → ~14 s startup, the single biggest win ever), CAT concurrency
  cap 4 (cold-row publish p99 8 s → 1.2 s), VRAM pre-check with `nocatfb`
  fallback instead of the bitsandbytes 4-bit GPU segfault, BelowNormal
  sidecar (A/B: no harm), staged readiness (usable at OCR-ready, CAT warms
  behind with a log-only watcher).
- Caches made visible: translation cache + sticky/prefetch/sim hit lines,
  prefetch key alignment, mined corrections, corpus `.jsonl.gz` (15×
  smaller, never delete history), diagnostics mode gating dev artifacts.
- SLOs from measured instruments (capture p99 < 50 ms, OCR round-trip
  p99 < 2 s, publish p99 < 5 s, startup < 90 s, 100% crash-free launches).
- Refuted with data, not opinion: upscale (no win), Debug≈Release
  (1.1 vs 1.2 s, identical replay counts — Debug stays daily driver until
  packaging), FileLogger acquitted (0.188 ms), resolution both directions
  (0.43×–2.16× size-proof), PNG-split timing (25 ms), reboot-cold split
  (exclusions did ~everything), micro-hygiene (127.0.0.1, shared HTTP
  clients, TEMP-DIAG gating).

**Parked:** nothing — this book is fully spent. Revisit only if an SLO
breaches (a breach is a bug report with a number attached).

## 2. Vision volume — 16 chapters

The architecture book for the overlay pipeline.

**Applied:**
- Box confidence v0 (geometric prior + multiplicity plumbed, never read
  until distributions validate it).
- Classical box proposer as fallback, learning-mode union only (proven on
  synthetic + Zelda-live frames).
- Calibration fields on `IPack` + wired threshold gate (first nonzero
  `BoxScoreThreshold` proves the gate).
- Temporal diff signal on settled frames (classify-only; distributions
  print during gameplay, nothing reads them yet).
- Score-weighted NMS, highest-confidence wins overlaps (a refactor bug in
  it was caught by the synth test — the harness earning its keep).
- Augmentation spec for the synthetic regression frames
  (photometric-only, deterministic).

**Standing rule from this book:** ambiguous shapes stay blank; single
sightings held, never shipped. Covariate shift is the default suspicion
for every accuracy failure (see §4 collage verdict).

## 3. ML Systems (Huyen-style, 7 chapters)

The data-discipline book.

**Applied:**
- Session input fingerprint at Stop (shift-detection input across
  sessions/games) — saved by the teardown fix (Stop now runs on close;
  previously session `.gz` files were silently truncated).
- Per-game tags on loop-cost and cache-hit lines; fixup audit (4 duplicate
  rows pruned, replay parity held).
- Corpus discipline: compress, never delete; translation cache +
  mined corrections always on; adaptation in the symbolic layer.

## 4. PyTorch / CNN-in-practice volume — 8 chapters

Consumed via frameworks, not written by us — correctly so.

**Applied, once:** the crop-batching experiment (2.7× faster on paper,
accuracy pending real frames) → graduated into the collage test below.
Everything else (training loops, optimizers, architectures) is N/A:
we ship no trained weights, only quantized downloads.

## 5. PMPP (GPU parallel computing) — 8 chapters

The understand-the-GPU book. Usable content was small but load-bearing.

**Applied:**
- Heterogeneous host/device model → our host/sidecar split mirrors it.
- PCIe/transfer math → closed the transport question (0.2 ms measured,
  not our 50 ms).
- Scheduling/occupancy/bottleneck-first → motivated the collage test.
- Streams explain GPU time-slicing (affirms the CAT concurrency gate).
- Quantization discipline via degenerate guards (the `nocatfb` reflex).
- Device-name logging covers the device-query lesson.

**Rejected with data — crop collaging (`8cc79e5`):** batching N crops
into one recognition call is 2–7× faster (launch/transfer overhead
dominates small calls) but destroys accuracy on real frames — stacked
layout + gutter breaks the manga-page-trained model (merged lines,
altered dates, total collapse to `．．．` on one frame). Speed at the
cost of readings violates project rules. Closed unless a
layout-preserving batching design appears (none on the table).
No code changed anywhere in the experiment — pure measurement.

**Genuinely N/A:** kernel-authoring chapters (grids, convolution, stencil,
histogram, reduction, scan, sort, sparse — PyTorch + cuDNN own that
layer, we write no kernels), MPI/cluster chapters (single laptop),
unified memory (no play at our level), streams-as-API (no custom streams).

**Net of the book:** understand the GPU (ramp, gate, collage verdict all
rest on it), measure the bottleneck first (standing discipline), one
experiment (run, rejected).

## 6. Windows Internals Parts 1+2 — the survival program

Goal: survive the insane variety of Windows machines/users. Six items,
each implemented as one small batch, each live-proven, each with a
revert phrase. Commits `b29c393` through `2155ce0` (+`f872bea`).

| # | Item (source) | Shipped | Proof |
|---|---|---|---|
| 1 | Job-object sidecar group, kill-on-close (WI1 Ch3 Jobs) | `SidecarJob.cs` | Dirty-kill leaves zero pythons, repeatedly |
| 1b | Completion-port death notifications (WI1 Ch3, `TpAllocJobNotification` pattern) | Watcher thread, `[job] event=` lines | Force-kill → `ABNORMAL-exit pid=N`; full death → `active-process-zero` |
| 1c | Auto-restart on `active-process-zero` only | 3-attempt budget, log-only, no popups | Kill server → attempt=1 → healthy in 12 s → serving |
| 2 | CPU hard cap 50% (WI1 Ch3/Ch4 rate control) | `SetRateCap(50)` | `cpucap=50%`, warmup 13.2 s unclamped → 13.1 s clamped |
| 2b | Priority-class clamp BelowNormal ceiling (WI1 Ch3 limits) | Merged with kill-on-close | `limits ... ok=True`, no healthy-path change |
| 3 | Low-memory listener + tier-1 shed (WI1 Ch5) | `MemoryPressure.cs`, rides the 60 s pressure line | `watcher armed`, `mem=high` steady-state; trim/pri APIs probe-proven |
| 4 | Session-scoped System power request (WI1 Ch5 + WI2 Ch8) | `PowerAvailability.cs`, Hold on capture Start, Release on Stop, Saver opts out | User log: `held (ac=dc)` → `released` |
| 5 | WER LocalDumps keys (WI2 Ch10) | `CrashDumps.cs`, HKCU (no admin) + HKLM attempt | Registry verified, dumps dir created |
| 6 | FS/AV/security discipline (WI2 Ch11/Ch12, WI1 Ch1/Ch2) | Already practice, verified | Narrow exclusions, flush-on-teardown, per-user layout, no HKLM writes |

**Discoveries made during implementation (not in the plan):**
- venv `python.exe` is a launcher stub: it re-execs the base interpreter
  as a *child* (uvicorn "server process" PID ≠ spawned PID). The job —
  not the PID — is therefore the correct unit for cap/kill/notify;
  `HasExited` watches the stub (documented at the call site); server
  liveness is decided by `/health`. The stub supervises: killing it reaps
  the tree.
- `mem=high` is the healthy steady-state of the resource notification,
  not `ok` — the live log corrected the comment before commit.
- Healthy boxes sit under the clamp/cap with zero behavior change;
  ceilings only bite escape attempts.

**Deliberately parked (needs cited failure or measured win — the books
rule). Revisit only on evidence:**
- Tier-2 shed: restart sidecar `WUNDER_NO_CAT` on sustained Low (needs a
  real Low event; untestable on 32 GB).
- ETW TraceLogging provider (log cost is 0.2 ms — no problem to solve).
- WMI field-survey script, SCM failure actions (restart now covered by 1c).
- Timer-coalescing split for the poll loop (needs jitter evidence).
- Sequential-scan hints on corpus bulk load (needs I/O profile evidence).
- ARM64 wheels, MSIX/packaging questions (packaging time).

**Final-sweep finds (2026-10-06, not yet implemented, smallest next):**
- `RegisterApplicationRestart` + recovery callback (WI2 Ch10): survive
  Windows-Update kills mid-session. Tiny win, real.
- `ShutdownBlockReasonCreate` + shutdown level for corpus flush
  (WI2 Ch12): bounded, user-visible flush instead of silent truncation.
- Timer-resolution audit (WI1 Ch4): grep for `timeBeginPeriod(1)` in us
  and libs; never raise the system tick for OCR polling.
- Session disconnect handling (WI1): pause capture on
  fast-user-switch/RDP disconnect, resume on reconnect.
- UIPI note: overlay can't drive elevated windows — degrade to read-only
  with a hint, document it.
- OneDrive vs `%AppData%\corpus`: cloud sync can stomp `jsonl.gz` —
  verify exclusion, atomic tmp+rename already the pattern.
- Stay unpackaged (WI2 Ch8): MSIX/UWP would bring loopback exemption,
  freeze/throttle and 30 s background limits — architecture guardrail.
- Sysinternals runbook for field diagnosis (ProcExp handles/GDI columns,
  ProcMon filters, `procdump -mp` then `-ma`) — docs only.
- Parked: MMCSS expectations, processor-group pinning (>64-LP machines),
  MMF-vs-socket transport, USN journal, GFlags/shims (lab only),
  hardlink model dedup (multi-user installs).

## Rejections ledger (data, not taste)

- Upscale for OCR speed: refuted by measurement.
- Debug→Release switch for speed: parity proven, parked to ship day.
- Crop-collage batching: 2–7× faster, readings destroyed. Rejected.
- Pad-to-square vs stretch (paper #5 MSR audit): manga-ocr's preprocessor
  stretches every crop to 224×224, but the model is stretch-trained —
  bake-off on 19 hand-transcribed lines: stretch exact 9/19 CER 0.357,
  black-pad exact 5/19 CER 0.497, same speed. Hands off the preprocessor.
- `ホーション`→H-row mapping: reverted (inventory-ambiguous, proven).
- Single-sighting vocab rows (よJ, メダル…, glove variants, みざて,
  ひだソて): held, never shipped.
- Finetuning on live outputs: banned (circularity + feedback).
- CAT 4-bit on weak VRAM: pre-check + skip, never crash.
- ETW/WMI/tier-2/coalescing/sequential-scan: parked, not rejected -
  each names its unlocking evidence above.
- A1 settled-frame averaging PILOT (HDIP Ch 25): 6 same-text pairs from
  the live ring, 4 averaged (2 skipped on 1px box drift — production must
  align before mean). 1 real fix (single-read tail error corrected by the
  mean), 0 regressions on clean reads, identical ms. Positive-but-thin:
  justifies a production trial reusing dwell crops (no extra waits/calls).
- A1 production TRIAL (live, 2026-10-07): host means previous + current
  full capture and OCRs the mean in a single pass — no extra waits, no
  extra OCR calls (the pass it replaces). Gate frac<0.002 (static) keeps
  drifted pairs out; every activation logs [avg]. Replay parity
  structural (replay refeeds text, never bitmaps) + verified: 0 drift /
  263-identical-to-baseline. Live proof = [avg] lines + panel truth.
- A1 trial LIVE (Zelda 30-min session, 2026-10-07): 23 [avg] activations,
  0 errors. Attribution join lost (replay wiped app.log before backup —
  procedure fix: backup-before-replay unconditional). Fires: 54, of which
  ~40 score exact-or-trivially-off vs the script; systematic リンク→
  あいうく-class misreads noted, NO script-sourced string fixes (script is verification oracle only).
- Turned-page rescue PROVEN live: 23 flush-on-pageturn publishes, incl.
  Zelda's dungeon page and uncle page 1. Fragment-hold: 4 kills, no
  escapes. Title: 58 quiet watches, 0 publishes — still starving.
- Sentence-double collapse (live 4/54 doubled fires: uncle XYXY, Zelda
  demon XX, soldiers XX, sage XYXY + seen-never-fired candidates of the
  same shape): adjacent-identical + exact-half collapse at normalize,
  keeps last terminator, len>=2 guard. FFVI predicted drift 0, verified
  0 / 263-identical. Unblocks the noisy seen-never-fired pages.
- Sentence-double LIVE PROOF (Zelda session 2026-10-08, keeper-preserved):
  5/5 [sentdedup] collapses correct (demon XX→X keeping ！, uncle XYXY,
  old-woman XX), zero exact-double fires in 37. Residual: variance-doubles
  escape (loop-731 old-woman fire: halves differ by OCR variance) — queued
  as fuzzy-halves, needs more instances before scoping.
- Keeper system PROVEN: play survived a mid-session restart (2 banners,
  one continuous record), 5504 play lines, 37 fires, 0 errors.
- REJECTED guard (measured): pageturn-flush stableCount>=2 would kill 5/7
  legit count-1 flushes to stop 1 junk fire (「今日は日本人です。」,
  loop-458: 1-sample transition read evicted a count-6 held sign, then got
  flushed by the next change). Flush-hardening needs a tighter distinguisher
  (length/provenance, not age) + more instances. Queued, not scoped.
- Mistitle instance (queued): [menu] publish TITLE fired on scroll-mid
  fragment 「というのは、」 (loop 25, avg'd read — attribution unclear).
  Needs code-path read before scoping.
- A1 trial: 10 activations, all on boot/menu screens (copyright, PLAYER
  SELECT, scroll-mid); dialogue attribution still open. Trial stays in.
- B3 calibration CURVE (offline, 2026-10-08): feed confirmed live (1259/1259
  blocks carry numeric conf, src=detector/classical). 63 fires labeled vs
  the script oracle (fuzzy halves-aware match; unverifiable NOA-only lines
  excluded): 48 correct, 15 incorrect. 34 conf-joined pairs show NO
  separation — incorrects at 0.946/0.959/1.0, corrects spanning 0.692–1.0.
  Box-conf is a presence signal, not a correctness signal (detector is
  confidently wrong on transition misreads). Per the rule thresholds stay
  0: B3 CLOSED negative on box-conf; rescorer/combiner weights needing conf
  stay blocked. Recognition-level confidence (CTC probs via sidecar) is a
  new measurement, not assumed — queued.
- Mistitle repair (offline batch, 2026-10-08): loop-25 TITLE published
  mid-intro-scroll (copyright-year hint + 10 quiet loops; blocks were tall
  inset scroll text). Hinted non-FFVI publish now requires logo geometry
  (all JA blocks full-bleed short bands, same test as logo hold); FFVI
  byte-identical, bare-quiet/static paths unchanged. Replay 0 /
  263-identical. Geometry-block observability added ([menu] quiet-title
  blocked) after a no-publish session proved indistinguishable from an
  untested one. Live proof still pending.
- Village session verdicts (2026-10-08, keeper-preserved, 13 fires):
  sentdedup 7/7 correct incl. 2 new shapes (shop rupee, flute-father);
  new areas read clean (hideout man, fortune teller, Sahasrahla search,
  pub べっぴん改善); 4/13 junk fires (wanted-sign garble, サプリ garble,
  自分 fragment, アプリセンター) queued for next scoping; 2 more
  variance-double fires (thieves/かなぁ, fortune-teller/ない) — fuzzy-halves
  escapes now 3, still parked; avg 26 activations all menu/boot (A1 dialogue
  verdict still open); startup sidecar-refused ×10 loops (transient,
  self-recovered — startup guard queued); titlegeo untested (no hint at
  boot, bar never reached).
- Full-sweep verdicts (2026-10-08, 66 fires, 25 shot bundles + keeper):  TITLE logic VERIFIED working — loop-213 TITLE minted on the real title
  screen (attract-loop return, marker row 神々のトライフォース, purity
  stripped to marker); 4/4 geometry blocks correct (inset fragments).
  NO title regression: the missed first showing is the startup race (27
  errors, ALL loops 1–37, zero after) eating the boot window while the
  sidecar loads. Startup gate upgraded from queued to next-batch:
  gate the OCR loop on sidecar health.
  Intro scroll pages 1–2 outrun stability (page seen once at loop 55,
  never fires; shot confirms panel empty mid-scroll) — needs own scoping.
  A1: 3/43 avg reads on dialogue (uncle + sage, misreads intact) —
  engages safely, win unproven, stays in. sentdedup 12/12, 0 exact
  doubles escaped; fuzzy-halves escapes now ~7 (revisit threshold).
  KILL×10 + 1995×10 suppressions correct. longbox 0 (ceiling clear).
  rec-gen line live (4/2.0/3). New areas: big key, Kakariko signposts
  (SIGN DIALOGUE source confirmed), flute father, pub, yard man cleaner.
- Boot-window outage ROOT-CAUSED (2026-10-08, same session): NOT a title
  regression. The tree died 35s into warmup (ABNORMAL + active-process-zero
  20:29:42) during CAT 4-bit weight load; auto-restart correctly recovered
  (healthy 20:30:04, first OCR 20:30:05). Killer unconvicted — prime suspect
  is the combined load spike on 6GB VRAM; a process-memory-limit job event
  with no configured limit is on record but unexplained (possible PID-reuse
  artifact; observability retained, no fix built on it). The restart was
  correct (alternative was a dead engine); a warmup grace period was
  considered and REJECTED (would only delay recovery).
  Shipped startup-survival batch: (1) host quiet-hold on OCR transport
  failure (first + every 20th logged, state untouched); (2) /health
  defaults honest ("warming") — DOWNGRADED on re-verification 2026-10-08:
  READY initializes to warming and keys are never deleted, so the live
  path already reported correctly; the change is defense-in-depth only,
  no live behavior change; (3) 503 bodies attached to host errors;
  (4) CAT load deferred 120s post-OCR-ready (boot window serves on a
  quiet machine, translations fall back meanwhile); (5) CAT watcher cap
  90→150 polls so the deferred CAT-ready line can't expire unseen.
  Revert phrases: revert quiet-hold,
  revert health-defaults, revert ocr-503-detail, revert cat-defer,
  revert catwatch-cap.
- Veto first light (offline, 122 crops): mystery bright-box fires read
  bright=0.87/edge~4 vs dialogue boxes (bright 0.05–0.2, edge 1–4) and
  copyright (edge~14, bright 0.28). Signal-shaped but thin (2 instances).
  CORRECTION 2026-10-08: ZELDA's overworld map carries NO text (reported) -
  Zelda map negatives can only ever be image-level (frames of the map
  screen for a no-text-screen veto), never text. This is game-specific,
  not a general claim: other games' maps may carry text, and the veto
  framework stays game-blind. Veto text negatives re-targeted to
  text-bearing non-dialogue: item menu, PLAYER SELECT, logo/copyright.
  Vetoes stay queued.
- Zelda textbox sprite map (from chat images —
  sprites, NOT font glyphs; handling needs sprite detection, queued as
  sidecar+host feature, NOT implemented): heart pickup → emit "<3"
  inline; sign left-arrow → "<-"; sign down-arrow → "↓" (U+2193);
  Link-face sprite (wanted poster) → ignore, not text; big decision
  arrow → selection marker (left of chosen option in decision menus);
  「/」 brackets present, handling TBD on cited misread. WORKING
  HYPOTHESIS: unexplained leading-glyph junk (口力, ●, 、) may be
  sprite misreads — check future junk against this map before scoping.
- Fuzzy-halves PARKED with data: 14 near-doubles / 18,607 corpus texts,
  ~1 panel escape (loop-731 old woman). Prize too thin for new machinery;
  revisit on recurrences. Exact doubles stay owned by sentdedup (5/5 live).
- Manga-ocr doc batch verdicts (offline, 2026-10-08, all pages + installed
  source + local HF cache; zero implementation):
  - Generation config CORRECTED (2026-10-08, same day): the greedy verdict
    drafted below was wrong — it probed a reconstructed path
    (manual from_model_config on the wrapped object), not the deployed one.
    Loading via from_pretrained, exactly as the sidecar does, yields
    beams=4, lenpen=2.0, norepeat=3, maxlen=300. The raw-JSON keys DO
    transfer at load; only post-hoc introspection hides them. Lesson
    recorded: probe the deployed path, never a reconstruction. Glossary's
    "greedy" is wrong for our runtime. Reinstated: length-bonus
    hallucination pressure IS live; no-repeat-3 IS live, so a single read
    cannot repeat a 3-gram — exact doubles are box-gluing, certain. The
    shipped [rec-gen] line printed the truth on first contact (4/2.0/3,
    greedy=False); the offline probe was the liar, not the log line.
  - Superseded greedy draft (kept for the record, DO NOT USE): deployed
    config.json carries beams=4/lenpen=2.0/norepeat=3, but manual
    from_model_config on the wrapped object returned all-None, wrongly
    suggesting greedy/lenpen-1.0/norepeat-0. The error was the probe path,
    not the config.
  - Vocab verdict CLOSED (6144 chars): …/！/？/space/fullwidth-latin OOV,
    halfwidth ASCII + kana/kanji IN. Pipeline already routes around every
    OOV (post_process/jaconv/host-normalize); リンク IN → noise class kept.
    No structural gaps for our domain.
  - Package 0.1.16 installed (docs describe 0.1.14; claims re-verified
    against installed source — no drift found).
  - Crop margins: sidecar cuts EXACTLY at box bounds (main.py crop call,
    zero margin) vs 10px-margin training convention. Edge-cut misreads
    plausibly related. Offline shave test: 4/14 crops robust to 8px shave,
    rest degrade — but re-OCRed saved crops already differ from live reads,
    so this measures fragility generally, not our tightness specifically.
    METHODOLOGY NOTE: saved-crop re-OCR is not live-equivalent; the real
    margin experiment (expand live boxes into full frames) needs
    troubleshoot _all.png + corpus from one run — scoped, awaiting play.
    Back up _all.png before replay/wipe from now on.
  - Observability shipped: sidecar [rec-gen] startup line (effective
    beams/lenpen/norepeat/greedy — every future log self-identifies
    inference behavior), host [longbox] watch (>150 chars vs 300-token
    ceiling). Both observe-only. Next run troubleshoots gen-config,
    ceiling approach, and (with _all.png) margins independently.
- EasyOCR doc batch verdicts (offline bake-off, 2026-10-08, single saved
  app-window frame, production scaling replicated):
  - Detection params CLOSED negative: stock settings find most boxes (66
    vs 56–62 for mag2/lower-thresholds/combo); variants only merge.
    Nothing to tune; detector exonerated on this frame.
  - Margin bake-off CLOSED negative for blanket +10px, twice
    independently: (a) 16 same / 48 differ on 64 boxes (single frame);
    (b) 2026-10-08, 25 saved frames, same=62 diff=212 judged — fixes some
    edge glyphs (みっかり→みつかり, ささけ→ささげ, leading しかし
    recovered) but breaks more (賢者→貿者, 封印→射印 regressions on reads
    that were right; neighbor-line soup). Mechanism: dialogue line spacing
    ≈ margin size, so +10px eats the next line. Edge-cuts stand; next
    shape (if ever): background-only expansion, unscoped.
- Zelda inventory geometry (SVG 2026-10-08, zelda-inventory.svg;
  normalized to game frame): ITEM (0.037,0.070,0.573,0.485), item-name
  (0.666,0.070,0.295,0.187) — the ONLY changing text (カンテラ/
  ブーメラン/… by selected item), pendant (0.666,0.274,0.295,0.284),
  DO commands (0.037,0.612,0.576,0.284), EQUIPMENT
  (0.666,0.612,0.295,0.284). Everything else sprites. Unlocks (when
  cited, not before): item-name closed vocab, menu geometry gating.
  No inventory-screen failure cited to date — recorded, unimplemented.
- Confusion set v1 (2026-10-08, confusion-set.txt): 2741 mined [ocr-fixup]
  pairs from live keeper logs aligned to single-char substitutions, ranked.
  Top: 入→人 269, 賢→腎 269, む→も 206, 賢→貿 151; voicing cluster
  (ボ→ポ, ハ→バ, グ→ゲ, ブ→プ, ゾ→ジ, す→ず, ご→こ); 封 magnet (射/針/
  樹/掛/批); Latin-vs-kanji (Ｂ→日/ロ/目/自, Ａ→日/自). Our data, not
  script-sourced. STT weighted-CE discipline transfer: known pairs cost
  0.4 in fuzzy paths. Measured on 10 fire escapes: plain halves-ratios
  already 0.05–0.17 (weights change 2/10 mildly) — fuzzy-halves needs no
  weights, just a threshold from the full-distribution measurement;
  weights apply to C3 vocab matching. Implementation proposed, awaiting go.
- B5 positional-instability (HDIP): growth excluded, equal-length settled
  runs read near-perfect (max 2 disagreements at any position over 52
  runs) — no drift-shaped positional effect, no position-weighted trust
  needed. D1 consensus labels implied trivial by the same result.
- B4 combiner rank-fusion (HDIP Ch 11): closed UNIMPLEMENTED with data —
  3 real battle frames, 13 classical boxes, zero IoU>0.5 contests with
  detector boxes. The proposers cover different regions by design; there is
  no cross-proposer contest to fuse. Revisit only if the classical-vs-detector
  contest ever fires live (observable in [blocks] cls markers).
- Papers #13–16 (bottleneck-2 batch, quickest-change detection; concepts
  only, no models imported): #13 Xie et al survey (2104.04186) + #15
  Veeravalli & Banerjee chapter (1210.5552) — transient-change framing is
  the diagnosis (our 3-count assumes persistent pages; scroll pages are
  transient, gone before 3 reads); Shewhart (fire-now, detect-at-onset)
  vs CUSUM (accumulate, delay-averaged) mismatch named; thresholds come
  off a measured delay/false-alarm curve, not fixed counts. #14 Adams &
  MacKay BOCD — run-length posterior discipline (score over same-vs-new
  page, not a resetting count); their likelihoods NOT transferred (we
  have no text-read likelihood model). #16 Ren obs-scheduling PARKED
  (needs a cost model unmeasured). Nothing to copy; framing + method
  transferred, math left behind.
- Bottleneck-2 dwell + single-read measurements (offline, 2026-10-09, 16
  Zelda corpora + script oracle): 1672 sighting runs — span 1: 1250,
  span 2: 181, span ≥3: 241 (86% dwell ≤2 loops, unfireable by the
  3-count; loop-55 typical, not outlier). 759 substantial low-dwell
  runs: full-page match 133 correct (18%) vs fragment-aware match 434
  correct fragments (57%), 325 non-fragments (43%). Verdict: single
  sights are mostly truth-fragments (scroll windows), not pages and not
  junk — firing raw posts fragments (loop-25 mistitle precedent). Fix
  shape is assemble-then-fire, not lower-the-count. 43% non-fragment
  rate sets the false-alarm bar for any fast path.
- Scroll-window assembly SCOPED offline (awaiting measurement): stitch
  consecutive span-1 fragments in loop order, fire when the stitched
  page matches script shape; scored on the same 759 with zero junk-fire
  regression required. No production change until the offline number
  lands.
- Blind overlap tiling MEASURED (offline, 2026-10-09, same 659 pairs,
  exact suffix/prefix overlap ≥6 or containment — no oracle in the
  tiling, oracle only for scoring): 147 blind tiles → 129 script-shaped
  (88%), 18 junk-tiles (12%). Shaped tiles are full intro pages at
  0.00–0.16. Junk tiles are mostly already-owned shapes (exact-doubles
  = sentdedup territory, copyright/date fragments, dialogue repeats).
  Verdict: tiling signal is real and game-blind; the 12% needs a gate
  (length/provenance, dedup-first ordering) before any production fast
  path. Implementation proposed, awaiting go.
- Gate search CLOSED negative (offline, 2026-10-09, 147 tiles): length
  fails (shaped 16–57 vs junk 15–78, full overlap); dedup-first removes
  1/18; sentdedup-shaped internal-repeat catches 0/18 (stutter isn't
  clean XX/XYXY); B-novelty inverted (junk median 0.61 > shaped 0.33 —
  drifted restatements contribute long tails); symmetric-tiling weak and
  wrong-direction (shaped 50% vs junk 28%). No cheap textual separator
  exists. Rate context: 18 junk tiles / 16 corpora ≈ 1 per session —
  unshippable under omission-over-misteaching. Remaining shape (if
  ever): provenance gating (fast path engages only where stability
  starves), unmeasured. Assembly parked with data, same precedent as
  fuzzy-halves.
- Provenance gating MEASURED positive (offline, 2026-10-09): turnover
  as run-count fails (scroll chain-merges, everything reads 2), but
  neighbor-stability separates — junk lives in flicker (med 0.27),
  shaped tiles in smooth glide (med 0.54). Engage-only-if-stability≥0.4
  keeps 102/129 shaped (79%), suppresses 15/18 junk (83%); ≥0.3 keeps
  113/129 (88%) / suppresses 11/18 (61%). Coherent: stability machine
  owns stable-identical, flicker stays off, glide is the fast path's
  territory. Caveat: n=18 junk is thin. Metric is live-computable and
  game-blind (rolling adjacent-similarity). Scopes (not implements) the
  assembly fast path: tile + stability≥0.4 + fire mechanics TBD.
- Bottleneck-3 batch (recognition confidence; concepts only, no
  training): Paper A (Wang et al 2020 NMT inference calibration) —
  ECE + reliability diagrams with TER/oracle correctness labels is the
  validation method to steal; softmax miscalibration gap (train 1.39 vs
  inf 15.83) predicts our pixel-shifted OCR needs the same distrust;
  their fixes are training (banned). Paper B (Lu et al 2022 ConNet) —
  CLOSED (joint-trained confidence net = training, banned); survives
  only as caution (MSP fails silently on 35.8% of BAD outputs, same
  death as box-conf). Paper C (Flores et al 2025 beam-shape) — the
  transfer: ratio p1/pK + tail-thinness over live beams, no fine-tuning;
  maps to our confusion-mass-split pathology.
- rec-beam probe SHIPPED (sidecar, observe-only): scored generate
  (all 4 beam strings) replaces bare mocr() call; parity 39/39
  byte-identical on banked crops, rec cost neutral (4726 vs 4718ms);
  any mismatch parks the probe live; per-frame [rec-beam] line
  (divmax + suspect count at div>0.20), no host contract change.
  output_scores=False (strings only, no logits transient).
  Revert: revert rec-beam.
- Beam-SCORE metrics CLOSED negative (offline, 2026-10-09, 182
  dialogue-band crops, script oracle): tail 0.250–0.251 on ALL crops,
  ratio 0.04–0.09 (inverted) — sequences_scores equalize across beams,
  carry zero signal. Paper C's score-shape does not transfer as stated.
- Beam-STRING diversity MEASURED positive (same 182): all crops have
  diverse beams (0 all-agree), splitting exactly on confusion pairs
  (賢/貿/腎, ハ/バ/パ, みっかり/みつかり). Accuracy falls with
  diversity: 0.47/0.78/0.69/0.33/0.18 across quintiles; mean div
  correct 0.149 vs incorrect 0.235. Suspect-flag div>0.20: precision
  0.82, recall 0.49 for wrong reads. Game-blind, no training — the
  rec-confidence signal bottleneck 3 needed. Rescorer/combiner roadmap
  UNBLOCKED to scoping (lower beams sometimes right, e.g. みつかり).
  Proposed: log div + flag in [rec-beam] (observe-only), stability use
  after. Awaiting go.
- FFVI run verdicts (live, 2026-10-09, Narshe, loops 20–3296, 2127 ocr /
  238 bubbles, 15 shot bundles banked): rec-beam parity=ok live;
  suspect-hold 31 holds, 0 confirmed starvation — battle/UI junk held
  right (ウェッジビックス??? div 0.92–1.00), held fragments' pages
  posted complete (ここは→老人 line, お願いしませんよ×2). 3 opens
  need panel truth: いたぞ×6 holds/0 fires (stable-but-suspect, the
  exact trade — garbled echo or omitted truth, frames decide),
  気がついたのか×2 (garbled ログ/ロッフ variants, never 3× either
  way — hold changed nothing), Kefka帝国 line (garbled, clean form
  never read). TITLE live on logo (quiet-title publish). sentdedup 167,
  pageturn 21, publish-new 37. C3/confw ZERO live engagement
  ([fuzzy]/[fuzzy-w] absent) — vocab paths untested live; A3 stays
  offline (15 FFVI frames banked for beam-choice bake-off).
- A3 bake-off CLOSED on this material (offline, 2026-10-09, 15 FFVI
  frames, 654 boxes, full 34-word vocab): top exact=3, fuzzy=0,
  abstain=651; rescue opportunities 0, conflicts 0; even weakest
  oracle (any beam within d≤2 of vocab) finds 4. Vocab reads are
  exact or nowhere-near — no beam-choice prize exists outside
  shop/inventory screens, which this run never opened. A3 parks
  behind shop screens (deferred with shop UI work), not engineering.
- A1 coverage boundary PROVEN live (FFVI corpus div audit): garbles
  that stabilize read at div 0.07–0.14 (サコ×24 loops, 鹿野アニマー/
  サルシェ×3 — beams AGREE on the wrong reading). Suspect-hold is
  blind to confidently-wrong reads by construction (Paper C's own
  Table-6 failure class; Lu 35.8% silent failures). That class needs
  symbolic knowledge (fixup pairs), not confidence — queued.
- Shot triage (15 FFVI shots, panel truth): (a) CAT profanity
  hallucination — ウェッジビックス??? → "What is the Japanese word
  for 'wet dick'?" — NEW, SEVERE, translation-side, trust violation;
  (b) title quiet + intro crawl unposted (bottleneck-2 FFVI evidence,
  no action); (c) BATTLE wireframes empty while menus/names visible
  (FFVI battle-polish proof); (d) no-box dialogue fire
  (シルバリオカートリー on battle screen — junk-fire instance with
  frame+blocks); (e) translation glossary gaps (gilded, High Vor ion,
  Bicks — translation-quality queue). Proposed order: profanity guard
  (omit+log, game-blind) → A3 bake-off → battle polish scoping.
- Profanity-hallucination guard SHIPPED: EN-trigger list (6 unambiguous
  stems) + JA-alibi list (12 markers); withholds EN only (posts "------"
  like untranslatable, JA read kept, no silent vanish); provider-blind
  (fire + update paths). Predicate verified on 5 cases (cited hold,
  Yakuza passthrough, 2 clean passes, embroidery hold). Build +0 new
  warnings / 0 errors; replay 0 / 263-identical. Live proof (a
  [profanity-hold] line) needs real CAT output — pending play.
  Revert: revert profanity-guard.
- FFVI run fixups SHIPPED (7 pairs, shot-cited 2026-10-09): いて突っこむ/
  突っこむサコ/かまっな/鹿野アニマー/アニマー/サルシェ/どうとうこの.
  Both cited lines repair exactly to on-screen truth, idempotent, no
  cross-fire. Build +0/0; replay 0 / 263-identical. Revert: drop the 7
  pairs. Name pins (Biggs/Wedge/Terra…) NOT touched (Matthew precedent). Glossary gaps (gilded, High Vor ion)
  stay in translation-quality queue (exact-match-only policy intact).
- Title weak-hold guard SHIPPED: publish-weak-hold now requires
  !_frameIsTitle (pageturn-flush precedent; loop-64 title-screen publish
  of churn-held line is the cited instance). Replay 0 / 263-identical
  (no old-corpus weak-hold fired on title). Known limit: FFVI logo
  reads EMPTY (total=0) so the flag was false at the cited loops — the
  empty-logo-title gap stays queued (quiet-watch interaction unscoped).
  Revert: delete the conjunct.
- Manual name pins SHIPPED (12 entries, official manual
  literal EN): Tina/Lock/Mog/Edgar/Mash/Cayenne/Gau/Celes/Setzer/
  Shadow/Stragus/Relm. Mash REPLACES the earlier Matthew pin per the
  same. Mechanism confirmed (TryBattleGlossary exact
  match on menu/battle rows); merged rows stay live (known boundary).
  Wedge/Biggs NOT pinned (absent from manual pages — no source, no
  pin). Replay 0 / 263-identical. Revert: restore Matthew pin, drop
  the rest.
- Unknown-name mask SHIPPED (`9e9483b`): runs of [?？]{2,} masked
  with private-use tokens pre-translate, restored after (fire + update
  paths, provider-blind); single ? stays punctuation; CAT-eaten tokens
  keep EN as-is + [qmask-lost] log. Round-trip verified (multi-run,
  fullwidth, drop fallback). Build +0/0; replay 0 / 263-identical.
  Live proof (masked CAT output) pending play. Revert: revert qmask.
- Battle BATTLE-panel gaps CLOSED as designed (FFVI run corpus: 92
  battle-frame:fire, event rows post correctly; static menus don't
  repost by design — no spam). No action.
- No-box fire MECHANISM FOUND (shot-15 シルバリオカートリー):
  loop-3059 count-1 text flushed as "turned page" when loop-3060 read
  dissimilar (pageturn path has no stability minimum). 2nd instance
  for queued flush-hardening (loop-458 precedent); needs tighter
  distinguisher (length/provenance — bottleneck-2 window-stability
  metric is the candidate) + more instances. Still queued, not scoped.
- Suspect-hold A1 SHIPPED (pending replay parity): sidecar div rides
  per-block (d, default 0.0) → OcrBlock.Div (lenient parse) → corpus d
  (additive, replay-lenient) → stability match-branch holds count AND
  text on div≥0.20 ([suspect-hold] log), flush paths untouched.
  Old corpora lack d → Div 0 → never holds → parity by construction.
  Revert: revert suspect-hold.
- Combiner A2 CLOSED negative (offline bake-off, 2026-10-09, 182
  banked crops, script oracle): top 0.489, oracle ceiling 0.533 (+8
  crops — thin prize). Majority vote: 0 gain / 0 flips (beams never
  agree exactly). Confusion-medoid: net -1 (1 harm: イケニエ→イケ三エ
  — truth isn't the centroid when beams share error direction).
  Suspect-gated medoid: 0/0, identical to top. No blind rule reaches
  the ceiling; beams differ in punctuation/trivia, not rescue material.
  Parked with data. A3 dissolves: confw second pass already IS the
  shipped vocab-rescorer; beam-choice-for-vocab needs FFVI crops
  (unbanked) → parked behind material.
- Provenance observability SHIPPED (pending replay parity): trailing
  10-loop adjacent-similarity window + per-loop [prov-stab] line,
  observe-only (banks live distributions for flush-hardening, which
  owns the シルバリオカートリー instance). Revert: revert prov-stab.
- M7c slice v1 SHIPPED (parity proven): injectable clock (TimeProvider
  field, default System; loop pacing + cost-flush read it, perf
  Stopwatches stay real) + wall-ms `wt` banked per corpus ocr line
  (additive, replay ignores) + `--simcheck` PASS (clock-injection,
  cost-predicate, delay-overload). Step extraction (ticktape shape)
  stays next slice. Revert: revert m7c-slice1.
- M7c slice v2 SHIPPED (pending proof runs): decision seam —
  611-line stability machine moved verbatim into
  ProcessOcrObservationAsync (only exits adapted: chart-hold
  continue→false, scroll-composite loop-exit→true + caller re-exit;
  chart delay skipped in sim), all 11 fire + 3 update sites route via
  PublishDecision/UpdateAsync (live forwards identically, sim captures
  JA), `--simreplay` feeds corpus (loop, extracted) through the REAL
  step and reports fire overlap vs recorded decision bubbles. JA-side
  only: dwell/bitmap, TITLE/menu, suspect-div(0), density, vocab paths
  stay live-only by construction. Gap analysis (polish, proven):
  81/83 + 99/100 overlap; extras (24+32) = dwell-fired dialogue
  (live dwell fires carry no decision-bubble record — sim
  stability-fires the same JA, benign) + battle/menu rows (live
  FFVI-pack battle tracker owns them; sim runs replay-default pack —
  known caveat); misses (2+1) = cascade from extras shifting
  _lastTranslatedText + missing real-block context. Seam faithful;
  gaps are documented live-only contexts, not move corruption.
  Slice v3 scoped (needs go): feed recorded blocks (corpora carry
  c/n/s/d) + select FFVI pack in sim; dwell/bitmap stays live-only.
- M7c slice v4 SHIPPED (proof runs): frame-dims + det/rec banking
  live (fw/fh/det/rec on every corpus ocr line, additive, replay
  ignores) + SetFrameDimsForSim (banked-only). Estimator tried and
  CONVICTED: block coords live in detector space (~1522px vs
  SNES-size bitmap), max(x+w) ≈ 2x true crop, ratios halve, overlap
  regressed 82→74 / 97→95 — reverted same batch, back to 82/83 +
  97/100 with dims unset (v3 behavior measures best on old corpora;
  true dims arrive banked on future recordings). Extras hold at
  11/17. Replay parity 0/263 throughout. Bottleneck 5 closed:
  clock ✓ step ✓ block+pack feed ✓ context banking ✓; permanently
  live-only: bitmaps/OCR, dwell path, CAT, transport.
  Revert: revert m7c-slice4 (slice2/3 seam stays).

## Bottleneck 6 — papers graded + measured (no behavior change)
Sources (all read, none reupload): K8s probes (startup/liveness/
readiness) — HIGH confirmatory; re-translation paper (erasure/lag,
mask-k, bias) — MEDIUM metrics-only (mechanisms need model
internals/streaming CAT: banned/absent); Google blog — LOW
(same paper, product story); SimulST survey (110) — LOW-MEDIUM
(cascade+re-translation validates us 9/13; buffer-trim = our
candidate state; aware/unaware latency).
Shipped measurement: bubble loop stamps (additive; decision +
update sites pass iteration; menu/title omit) + [b6metrics]:
corpus1 simNE=0.35 simLag=30.6loops liveNE=0.39; corpus2
simNE=0.18 simLag=15.9loops liveNE=0.19 (overlap 82/97).
Sim reproduces live revision behavior quantitatively; lag scale
(6–12s) matches the paper's seconds-scale TL. Live lag n/a on
old corpora (no stamps — banked going forward).
Probe audit (verified in code): startup = warmup+min-spec+CAT
defer120s+catwatch (gates liveness/readiness ✓); liveness = job
TreeDied→restart budget 3/5s-then-down (bounded, no cascade;
no slow-kill probe — passes the K8s caution ✓); readiness =
honest health+503 detail+quiet hold+fallback chain+lowmem/CPU
(degrades, never kills ✓); consecutive thresholds where they
matter (window-death 5). Killer still unconvicted, no recurrence
→ NO behavior change. Revert: revert b6metrics.

## Bottleneck 7 — papers graded + recall proxies measured
Sources (all read, none reupload): TESTR — LOW (training-based,
curved-text machinery n/a to pixel fonts; ablations confirm our
detect→recognize shape + upscale/cap operating point); Union14M
revisit — MEDIUM (method + challenge taxonomy; artistic/
contextless/salient/multi-words/incomplete map to our logo-
fonts/item-numbers/neighbor-ingestion/merged-rows/fragments;
vocab-reliance supports vocab-guarded fuzzy); DSText V2 —
LOW-MEDIUM (small/dense is the hard regime — our regime;
no implementation on 6GB VRAM).
Shipped measurement (offline, both pinned FFVI corpora,
corpora untouched): zero-blocks == extracted-empty exactly
(52.6% / 31.0% — detector and extractor never disagree; empties
are scene-empty, not missed reads); blocks/line mean 1.5/1.9,
max 22/24 (dense battle screens box fine); fragments 6.6%/3.4%
(fragment-hold territory); merged-proxy (1 block ≥15ch) 187/324
(splitter territory, expected); contextless 109/70; blank-gaps
48/21 (bounded miss-window candidates). Caveats: these two
corpora predate c/n/s/d banking (conf=1.0 default, src/div
absent — per-block quality analysis needs newer corpora);
TRUE recall (text on screen, zero boxes) needs frames — queued
as the banked-frame audit protocol for next play (settle-eval
persists; sample offline).
Verdict: detection looks healthy on every text-present read;
no recall failure cited → NO behavior change. Bottleneck 7
closed pending the play-time frame audit. Revert: revert b7
(docs-only).

## Bottleneck 8 — cold-start priced + authoring checklist
Cold-start delta SHIPPED (proof runs): `--simreplay <corpus>
universal` forces UniversalPackInstance (ForcePackArg, restored
after). Result on both FFVI corpora: IDENTICAL numbers both
packs (93/33/82 + NE0.35/lag30.6; 114/20/97 + NE0.18/lag15.9;
same missed/extra sets). JA-fire cold-start price = ZERO.
Honest decomposition: the v3 extras win (24→11/32→17) came
from BLOCKS (geometry-aware menu tracking/div), not pack —
pack select isolated to nil on dialogue decisions. The real
cold-start price lives where sim can't score (no live CAT):
glossary instant-path dead (per-line CAT burn + JA flicker),
name masking dead (tina-foreigner class returns), fuzzy/confw
dead (misread fixups lost), splitters passthrough, weapon box
off. Pack-authoring checklist (fill order by value): 1.
Signatures (2–7 proper nouns, unlocks routing) 2. Title
triple 3. Ocr/DisplayFixups (miner-as-pack-data) 4. Battle/
monster/item vocabs (splitters + fuzzy) 5. BattleGlossary
(no-burn chrome) 6. NameGlossary (official EN)
7. WeaponLabels 8. Vision calibration last (learning estimates,
publish requires). Replay parity 0/263 (override is sim-only).
Revert: revert b8-coldstart.

## Hygiene logging (bottleneck-8 follow-up, SHIPPED)
DeepL spend counters (calls/chars on API attempts, interval
snapshot) + cache size (entries/bytes point-in-time) on the 60s
cost-flush as [spend]. Log-only, zero behavior. First [spend]
sighting waits for a live loop (sim/replay never run the flush).
Replay parity 0/263. Revert: revert spend-log.

## Bottleneck 9 — panel latency budgeted + measured (SHIPPED)
Sources (all read, none reupload): stream-latency paper —
MEDIUM-HIGH (AL/DAL pair, global-delay/stream-level; our
simLag already stream-fed ✓); re-translation paper (dup of B6 —
benchmark only: stabilized TL~4.1s/NE~0.1; ours NE already
there); interactive-latency paper — MEDIUM (throughput≠latency,
think-vs-wait, 0.1s/2–4s anchors, distributions); SRE
Monitoring — discipline (percentiles, golden signals,
test-your-monitoring).
Shipped: decision-kind capture (12 fire + 3 update kinds,
additive params) + [panellat] (lag p50/p95/max, DAL-like
catch-up debt in fire order, per-kind counts@means) + panel
budget (p50≤10, p95≤30, max≤60, NE≤0.5 — regression
tripwires w/ headroom, exit stays 0) + CAT-gate saturation
(waits/maxdepth into [spend]; live-visible later, sim always
0/0 — no CAT in sim).
Measured (both FFVI corpora): p50=2, p95=8–9, max=18–21,
NE 0.35/0.18, BUDGET-OK. Per-kind: publishnew @1, pageturn
@2–3, flushes @1–6; weak-hold NEVER fired in either corpus
(the feared 12–18 path didn't trigger once). CORRECTION to
the B6 entry: simLag means 30.6/15.9 were first-seen artifacts
(repeated JA across scenes, max=704); run-based definition
gives ~2 loops. B6 NE numbers stand.
Mash verdict: typical dialogue posts ~1s after
appearing (p50=2 loops); worst measured ~10s (max 21);
catch-up flushes (dwell/flash/pageturn) exist for exactly the
autoscroll case. New batches added ~zero (parity-proven).
Remaining latency work is live-only: wall-clock conversion
(stamped corpora banking), CAT-gate sighting, weak-machine
scaling (no hardware). Replay parity 0/263 throughout.
Revert: revert b9-panellat.

## keep-shots sentinel
`keep-shots.armed` next to `keep-log.armed`: present →
troubleshoot/ shots accumulate across launches (newest 200
kept, oldest pruned, one log line — bounded storage); absent
→ last-run-only wipe as before. Startup file handling only,
zero pipeline touch. Armed-path live proof waits for an armed
run (sentinel must be created in
%AppData%/WunderLanguage). Replay parity 0/263.
Revert: revert keep-shots.

## B1 suspect×weak-hold guard (SHIPPED, live-triage batch 1)
Cited: （１）カンテラ suspect-held 14× then weak-published
(loop 889, lag 26). Fix: lineage stain — suspect-hold sets
_suspectStainedText; cleared on all 11 adoption/clear points;
publish-weak-hold requires unstained; hold-stained observability
line. Principle preserved: suspicion closes the weak-hold
shortcut, never the breakthrough road (stable clean reads still
publish). Omission-only if wrong.
Proof: build +0/0; replay 0/263; old corpora numbers IDENTICAL
pre/post (div=0 → guard dormant — zero regression); new
stamped corpora WITH guard: Zelda 54/60 (hold-stained ×34,
カンテラ now held — the designed trade), FFVI 50/50 missed-0;
banked dims used live first time (896×788 / 897×788 — matches
live frames, re-convicts the ~1522 estimator); budget OK FFVI,
trip on Zelda via by-design weak-hold (documented, not loosened).
いたぞ ('「いたぞ」ということで、「いたぞ！' suspect-held 9×,
0 fires) recorded as flush-hardening-related instance #3
(mechanism differs: suspect-starved vs pageturn — noted).
Protocol note: rapid-sequential CLI launches lose some log
lines (3 done-lines vanished mid-chain, others survived); solo
runs are reliable — read simreplay results solo.
Revert: revert b1-stain.

## B2 まどう action-menu variance (SHIPPED, live-triage batch 2)
Cited (live 2026-10-10): slot 1 is not always たたかう —
Magitek intro rows show まどう; panel posted まどう as "Wow"
(CAT) and spell names as romaji garbage ("Kearu Faia").
Fix (pack-scoped): まどう appended to FFVI BattleCommands
(existing priority preserved); SplitActionRows indices floated
(fight first, magic/item last-two — identical for all existing
5-entry packs, new path only for FFVI's 6); glossary +Magitek/
Cure/Fire (official EN); ("まどう ?"→"まほう?")
fixup kept (doubt-suffixed only, clean rows unaffected);
substring ContainsBattleCommand keeps glued rows action-side
(remainder dropped once まどう matches). Magic menu verdict:
publishes already, names were the gap. Action-fuzzy live proof
recorded ("ただか"→"たたかう" d=2). Slot-vs-shot correctness
needs next play. Build +0/0; replay 0/263-identical.
Revert: revert b2-madou.

## B3 fuzzy-name handling (SHIPPED, live-triage batch 3)
Cited (live 2026-10-10, loops 2393/2151): ログ「×3 + ＤＶＤの「×1
in Locke speaker slots — ログ/ＤＶＤ never legit in FFVI
dialogue. Fix (FFVI OcrFixups, speaker-anchored, idempotent):
ログ「→ロック「, ＤＶＤの「→ロック「. MaskNames stays
exact-only (fuzzy-name masking deferred: short-name collision
risk unmeasured; cited instances covered by fixups).
qmask LIVE PROOF (first, from new FFVI corpus): Ｐ？？？２？？
がしベルアップ → "P???2?? Level Up" ([3,2]→[3,2]) and
うけ「？？？ → EN keeps ？？？ ([3]→[3], speaker+quotes
intact). Old corpora lack both targets → replay 0/263 holds.
Live Locke-slot proof needs next play. Build +0/0.
Revert: revert b3-lockefix.

## B4 scroll-glue guard (SHIPPED, live-triage batch 4)
Cited: coal line (loop 1161 read ITSELF doubled mid-autoscroll,
stabilized via prefix-match, fired). Mechanism redirect: NOT
update policy (flash-post total = 0 all sessions; update chains
are battle-list churn + benign near-variants) — read-level
self-duplication at the fire funnel.
Predicate (calibrated offline on 406 recorded fires with the REAL
ComputeSimilarity): halves-sim ≥0.65, min total 16 (halves ≥8).
True dups ≥0.67 (coal 0.80, sign-glue 0.67–0.78, stutter 0.69),
legit multi-utterance ≤0.60, normal ≤0.22. same-start-8 rule
tried and dropped (offset-brittle). Withhold + [selfdup-hold]
log in TranslateAndPublishAsync (all fire paths; short/menu rows
skip by length); clean full read supersedes next loop.
Sim teeth: [selfdup] would-block count — 23/85 on FFVI-new,
8/8 sampled all true dups (level-up/reward doubles incl.
counter-tick variants like ６０ギル→ギル; variant-chain coal
shape). Overlaps the sim-extra class live never posted —
convergent. Updates untouched (variant chains score low).
Build +0/0; replay 0/263-identical; live proof needs next play.
Revert: revert b4-selfdup.

## B5 wall-clock latency (SHIPPED, measurement-only — live-triage batch 5)
First wall-clock numbers (stamped corpora: wt + loop stamps;
loop budget ≈ seconds budget at ~1s/loop p50 here):
loop period 0.94/1.14s p50 (p95 4–7s tails); fire wall-lag FFVI
p50 2.4s/p95 9.4/max 17.3, Zelda p50 9.1/p95 23.4/max 35.1;
per-kind: publish-new 0.9–2.4s, pageturn 2.9–9.7s, weak-hold
16.1s p50 / 35.1 max (Zelda only); scroll ~1s. Translation per line (all sessions):
CAT p50 3.0s/p95 8.6s/max 46s; DeepL-fallback p50 5.2s/p95
28.5s/max 62s. End-to-end typical ≈ 5–12s (stability +
translation); worst stacks to ~35+46s rare. CAT p95 is the
biggest typical chunk (hardware/model-bound — noted, not
touched). Weak machines stretch loop period (unmeasured —
no hardware). TITLE-5-min stays game-context-open. No product
change (docs only). Revert: revert b5 (docs-only).

## Growth-fast typewriter path (SHIPPED 2026-10-10)
Directive: everything posts (intro pages stayed empty whole
sessions — fragments never reach count 3). Design from reads:
growth branch posts the prefix NOW (first growth step onward);
completion via update-in-place (existing road). Fires EXACTLY
when no other road would post (not update-owned, not
breakthrough-owned — same loop can't double-post).
Continuation allowed; junk/blend/ellipsis/title/sacrifice still
blocked (… runs silent); dupe/subpart vs shown blocked.
R2a fix inside: prefix fires set _lastTranslatedText ONLY
(_lastFireLoop/_prev untouched — measured 6 pageturn misses
from clock reset, fixed). Sim: intro session 0→4 fires (all
growth, lag 1); old-0917 93→115 fires, NE flat, budget OK.
Overlap 82→76 with missed 1→7: postmortemed — ≥5/7 post
content anyway (4 subpart-covered + 1 variant-posted via
growth+neardupe composing correctly at loops 1044/45); ≤2
unverified. Exact-match overlap understates under variant
churn (metric limitation, noted). Commission risk accepted
per directive (misread prefixes post then correct). Replay
0/263 (fixup path untouched — vacuous here, reported).
Build +0/0. Live proof needs play.
Revert: revert growth-fast.

## Tier 1 fuzzy-window commit (SHIPPED 2026-10-11, B10 Track A)
Hypothesis under test (not assumption): same-length OCR variants
with sim>=0.85 count as one lineage instead of stalling in
successor purgatory. First build FAILED honestly (FFVI overlap
76->73, missed 7->10: 45 keeps starved the exact-repeat rescue).
Fix: fuzzy counts toward stability but preserves successor rescue
(exact repeat still adopts). Re-measured per corpus vs baseline:
FFVI-old 115->117 fires, overlap 76=76, missed 7=7, extra 39->41,
NE 0.36 flat, budget OK; Zelda-long IDENTICAL every aggregate
(71/9/50/10/21, panellat EXCEEDED pre-existing both); intro
unchanged (4/0). JA evidence review: +1 genuine recovery
(オートボウガン……バイオブラスト… — clean form of a line the
live session only fired garbled; corpus loops 2647-2805 back it;
misscored as extra by exact-match) + 1 repeat-fire of an
evidence-backed variant (サグレム…, 6 consecutive reads 2733-44).
Zero lost lines, zero merged lines (verbatim-only by
construction; adopt 1x). Verdict: CONDITIONAL PASS on FFVI,
no-change elsewhere. B10 NOT resolved — singleton-complete
lines untouched (FFVI 7 + Zelda-long 10 + intro 3 residue).
Revert: revert fuzzy-window.

## Tier 2 anchored-singleton rescue (SHIPPED 2026-10-11, B10)
Fire-all-singletons priced ~40% garbage — not shippable. Ships
instead two shape-anchored families auditing ~100% genuine:
button prompts (ボタン) + speaker-start (NAME「 at pos 0),
terminal 。/！/？, no leading …/「, stripped 6–30, max one 「,
no ASCII runs, all existing blocks + dupe/subpart + R2a.
Precision fix mid-batch excluded 4 double-anchor blends.
Per corpus vs best baseline: FFVI-old 117=117 (0 fires);
FFVI-new 101->104, overlap 46=46, missed 4=4, extra 55->58,
JA diff +2 distinct genuine (ウェッジ「わかったぜ！,
ガード「いたぞ」！) -0 removed; Zelda-long 71->72, overlap
50=50 (+1 genuine カンテラ tutorial, +1 borderline scroll-shape
468 disclosed); intro 4=4 (0 fires, long-garbled pool excluded).
NE flat all corpora; budgets OK (Zelda-long EXCEEDED
pre-existing, identical baseline); replay drift 0; build +0/0.
9/11 FFVI-new singleton fires duplicate JA Tier1 fired anyway
(pool exact-match mislabeled fuzzy siblings — validates Tier 1).
Residue for LM-fluency stage: true no-support singles
(心配…, distress-call cleans), 4 excluded blends, intro 3.
B10 narrowed, not resolved.
Revert: revert tier2-anchored.

## Loop 1 global fixup tier (SHIPPED 2026-10-11, compounding)
Pairs mined IDENTICALLY (same raw->same fixed) in >=2 game
files promote to corrections/_global.json at startup; per-game
wins on lookup, conflicts (same raw/different fixed) never
promote, exact-match discipline throughout. Measured: 70 agreed
pairs qualify (Zelda x Snes9x-session files), 44 conflicts held
per-game, FFVI shares 0 with anyone. Simreplay delta ZERO all
corpora (FFVI-old 117/76/7/41 identical) — expected Day-1 nil:
every promotable pair already lives in its games' per-game
files. Promotion branch is live-path-only (sim/replay never call
Start); vote math verified by replica + inspection, first live
play must show `[miner] global promoted …` in app.log (confirm
then). Caveat: Snes9x_1.60 gameId may be Zelda-misidentified —
harmless either way (gate judges safety, not provenance).
Strengthening accrues when Paper Mario shares pairs.
Replay drift 0; build +0/0.
Revert: revert loop1-global.

## Loop 2 confusion re-mine (SHIPPED 2026-10-11, compounding)
tools/mine-confusion.py mines char-substitution candidates from
corrections/*.json per corpus (difflib alignment, counts+games;
rerun per new game, review, append). First re-mine: 91 candidates
at count>=3; 29 appended (games>=2 genuine visual confusions:
エ/工, ニ/三, 封-family x4, voicing て/で・せ/ぜ・ほ/ぼ,
ニ/二, シ/ン, ゾ/ツ, カ/力, テ/ラ, ダ/メ, 童/達, etc).
Excluded by rule: punct-normalizer pairs (pipeline territory),
single-line clusters (counts from one garbled line), garble-family
artifacts. Blast radius: weighted pass runs ONLY on integer-pass
abstentions. Measured: ZERO new [fuzzy-w] mappings on all 4
corpora, simreplay identical everywhere (117/104/72/4),
replay drift 0, build +0/0. Day-1 nil by design — pairs arm
future abstentions (Paper Mario item menus) instead of changing
today. Loop procedure = rerun script + review + gate.
Revert: revert loop2-remine.

## Loop 3 memo persist (SHIPPED 2026-10-11, compounding)
Battle-name memo (JA<=8 -> EN, guarded: no refusals/echoes/
unpublishable, no action rows, soup self-lock) now persists per
pack (memo/<pack>.json, capped 200) instead of dying on every
pack switch: save-before-clear under old pack, load-after-clear
for new. Universal pack never banks; provider-stamped (EN from
another provider never loads — no stale-teaching across
provider changes); loaded entries re-pass Memoize guards.
Deliberately NO seeded files (memo must only ever contain
provider-produced EN). Measured: replay drift 0, simreplay
identical (117/76/7/41 — sim never pack-switches, by
construction). Live-path-only like loop 1: first live play must
show `[memo] saved/loaded N names` (confirm in triage).
Strengthens with use: second session opens warm (fewer fresh
translations, consistent EN).
Revert: revert loop3-memo.

## Loop-3 closeout: save-on-Stop + sim hermeticity (2026-10-13)
Caught pre-closeout: memo saved ONLY on pack switch, so single-
game sessions never persisted (loop 3 dead in the common case).
SaveBattleMemo now also runs on Stop. Same change exposed the
reverse leak: sim Stop would write memo files from sim data, and
sim loads would poison measurements — both Save and Load now
hard-gated on !_simMode (sim hermeticity proven: no memo dir
created by sim/replay). Gates green (drift 0, sim identical).
Next single-game session must show `[memo] saved N names`.
Revert: revert memo-stop.

## Loop 4 vocab self-proposal (SHIPPED 2026-10-11, compounding)
Stable fired JA proposes itself to vocab-proposals/<pack>.json
(term -> count + kinds, whole short terms 2–12ch, junk/ellipsis
out, cap 500, universal skipped). Hooked on the live publish
path AFTER the sim early-return: write-only sidecar, never read
back except by reviewer promotion — zero behavior change by
construction. Promotion bar: count>=3 or demonstrated vocab gap
+ corpus evidence, then hand-add to pack source. Measured:
replay drift 0, sim identical (117/76/7/41), no proposal dir
created by sim (live-gating proven). First live play seeds the
queue; reviewer promotes per new game (same review discipline
as loop 2).
Revert: revert loop4-vocab.

## Loop 5 per-game profiles (SHIPPED 2026-10-11, compounding)
Stability-commit knobs (stableReadings 2..4, nearDupe 0.85..0.95,
lineageSim 0.55..0.75, fuzzyAdopt 0.80..0.90) read per-pack
overrides from profiles/<pack>.json (validated, defaults + warn
otherwise) instead of frozen consts — same names at call sites,
self-dup 0.65 and geometry correctly untouched. No profiles dir
today -> defaults, zero delta (sim 117/76/7/41, replay drift 0,
build +0/0). Mechanism PROVEN both directions with a throwaway
probe (stableReadings=2: fires 117->145 BUT overlap 76->71,
missed 7->12, extra 41->74 — lower bar fires more and teaches
worse; probe deleted, defaults restored exactly). That IS the
loop's premise priced: knobs matter per game, tuning happens at
review with all-corpora re-gate, never by feel. Procedure:
simreplay lag/NE per corpus -> write profile -> re-gate all.
Revert: revert loop5-profiles.

## Step 1 truth eval set v1 (SHIPPED 2026-10-11, milestone path)
eval/truth.jsonl: 40 rows from 36 banked shots, game pane read
directly (never OCR as ground truth). Dev 28 (17/18h, tuning
allowed) / heldout 12 (22/23h, verification only). Verdicts:
17 miss-complete, 6 false-pub, 4 fidelity-error, 5 withheld-
partial/TN (correct-silence controls), 2 hits, + stale/dup/menu
cases. Contexts: dialogue, typewriter partials, crawl pages,
signs, 2 decision-box misses, game-over/menu, JA+Latin titles,
prompt-leak garbage, ?-junk, blends, dups. Partials labeled by
visible text. Initial set only — no Paper Mario yet, not
cross-game proof. Data-only batch (no code).
Revert: revert truth-set.

## Step 2 beam banking (SHIPPED 2026-10-11, milestone path)
Top-4 beam strings now ride each OCR block (sidecar `beams`,
host parse + corpus `be` field) for the offline dictionary
experiment. Strictly additive: all readers lenient (unknown
fields ignored), old frames lack it (-> empty, never blocks).
Measured: replay drift 0, sim identical (117/76/7/41), build
+0/0, main.py syntax ok. Live proof owed (no live frames since
change; running sidecar unaffected — edit activates on its next
restart, host half compatible both ways). Enables Step 3.
Revert: revert beam-banking (remove beams line + be field +
parse block).

## Capture-settings policy (AGREED 2026-10-11)
Paper Mario baseline = Dolphin DEFAULT settings (most users never
touch graphics options). Resolution/AA variance testing deferred
until after onboarding — unpredictable customer setups are out of
scope for the baseline. Bank actual dims per session regardless.
Revert: n/a (policy note).

## Paper Mario pack v1 (SHIPPED 2026-10-13, Step 8)
Checklist order: signatures (5 evidenced proper nouns) → title
triple (marker ペーパーマリオ, FullTitle, EN map) → fixups EMPTY
(miner accrues; loop 1 promotes when shared) → vocabs (1 battle
command ジャンプ + 4 item tabs, all evidenced) → glossaries
EMPTY (EN unverified) → vision neutral.
Registry routes ROM id/title/content votes; ScoreContent 3-way
(ties keep current — strictly fewer switches, safe direction).
Measured: FFVI sim identical (117/76/7/41); PM same-corpus
universal≡papermario (28=28 JA-identical, 0/0) — zero delta,
mirroring B8 (JA-fire price lives in menu/CAT/glossary paths
sim can't score). Pack value is live-only: TITLE path (FullTitle
set — universal could never post TITLE), memo/vocab banking by
pack id, future fixups. Live proof owed: pack session line,
PM-logo TITLE, banking ids. Sim filename routing added.
Revert: revert pm-pack.

## Version-proof game identity (SHIPPED 2026-10-11)
ResolveGameId normalizes emulator titles carrying a ROM id:
Dolphin_2609a___...ペーパーマリオRPG_(G8MJ01 ->
ペーパーマリオRPG_G8MJ01 regardless of emulator version or
settings segments. No ROM id -> legacy full-title path, so all
existing per-game files keep working (verified: Zelda/FFVI/
Snes9x ids byte-identical; two Dolphin versions converge).
Replica-proven + replay drift 0 + sim identical (117/76/7/41) +
build +0/0. Live proof owed: `[pack] game id normalized` on next
Dolphin session. Known orphan: one PM session's miner file under
the old versioned id (negligible, left in place).
Revert: revert rom-id.

## Title hardening (SHIPPED 2026-10-11, Step 4)
Three parts: (1) gameplay veto — TITLE refused within 60 loops
of any stability fire (single choke in PublishDecisionAsync;
sword-scene class: quiet streak + hint right after gameplay);
session-start safe (clocks default ancient), FFVI path included
and re-gated. (2) TITLE-grace prompt — within 15 loops of TITLE,
a button/start prompt fires as in-game text without needing a
terminal (スタートボタンをおしてください ends い); same
guards otherwise, dupe-gated single-fire. (3) credits audit:
~1000+ dialogue bubbles across ~200 corpora, ZERO Latin-only
JA ever published — credits suppression verified empirically,
no code needed. Sim/replay never exercise the quiet path, so
gates identical by construction (117/76/7/41, drift 0, +0/0);
live proof owed on next title screens (veto silence mid-game,
TITLE-then-prompt on PM). One corrupt tail gzip noted (crash-
truncated session, not blocking).
Revert: revert title-harden.

## Engine-death panel notice (SHIPPED 2026-10-13)
PM clean run: sidecar died 4x, budget spent, 30 silent minutes
mistaken for policy. Now budget exhaustion raises EngineDown ->
in-panel system row (no popup/focus steal, one-shot, never in
_history, bypasses corpus entirely). Silent restarts unchanged.
Gates green (drift 0, sim identical); path itself needs a real
4-death session for live proof (owed). Does NOT diagnose the
deaths — instrumentation is the next batch.
Revert: revert engine-notice.

## Death-cause forensics (SHIPPED 2026-10-13)
PM clean run: 4 mid-session deaths, zero logged cause (keeper
showed only triton warnings — the log FILTER drops what the
ring keeps). OnTreeDied now dumps uptime + process exit code +
last 15 unfiltered ring lines BEFORE any restart clears them
(same shape as the existing startup early-exit dump). Silent
restarts unchanged; gates green (drift 0, sim identical, +0/0).
Live proof owed: next death must carry a `[job] death forensics`
line (uptime/exit/tail) — that line names the cause class
(OOM vs segfault vs clean-exit) and scopes the actual fix.
Revert: revert death-forensics.

## Paper Mario baseline triage (2026-10-12, first session)
Session: 1528 loops, ocr=343, skipped=128, holds=651, 26 decision
fires (ALL loops 55–467 = intro movie x2, growth-fast carried it).
Gameplay: 17 reads, 0 fires. Pack resolved universal (correct —
unknown game). Dims banked 792x586 (Dolphin defaults).
Sim reproduces 26/26 (missed 0, extra 5, NE 0.26, budget OK).
Gameplay-zero = focus holds (31 hold lines while screenshotting)
+ static-frame skips on menus + fragments + crash at first
battle — NOT a pipeline refusal. Loop1 LIVE: `[miner] global
promoted 70 agreed / 44 conflicts held` (matches offline count
exactly) + 18/70 deduped. memo/vocab dirs absent EXPECTED:
universal never banks by design — activates with a Paper Mario
pack. Beams banked 314/343 (Step 2 live end-to-end).
CONFIRMED BUG: gameId embeds emulator version (Dolphin_2609a…)
-> updating Dolphin orphans per-game files. Fix: normalize id
to ROM id (G8MJ01) at ResolveGameId. Scoped, awaiting go.
Title policy (AGREED 2026-10-12): logo -> TITLE (quiet path);
press-start prompt -> normal in-game text right after
(button-prompt family); English credits never post (Latin-only,
HasJapanese gate already blocks; verify in Step 4).
Decision-hand sprite (AGREED): pointing hand = same rule as
Zelda decision arrow — positioned box, hand never posted.
Banked for sprite build. Intro-as-latency-benchmark (AGREED):
auto-advance + fast text = panellat stress. Banked.
Revert: n/a (triage only).

## Bottleneck 10 — first-fire coverage (RECOGNIZED 2026-10-10)
cutscene/single-glimpse text never posts; errors in first
minutes; title must be recognized; vision ≤1 misteach/2hr.
Measured: 64–71% of distinct reads are single-glimpse;
complete+substantial unfired singletons 3/41/46 across 3
corpora. Conf-gate AUTOPSY (kills the obvious fix): min-c≥0.9
posts garbage ('１０００円程…' @0.96, confidently-wrong
maidens line @0.96) AND silences clean ('宝箱の前でＡボタン
を押す' @0.84, 'あっ魔法の力が足りない！' @0.84). Box-conf is
presence, not quality (B3 verdict, repriced). No cheap signal
separates post-worthy from garbage singletons in banked data.
Corrections banked: more games ≠ learning (only pack data
accrues — fixups/vocab/titles; policy is static); intro "worked
before" was recognition fixups, different layer. Options:
(a) post all complete singletons (commissions ~50% garbage —
rejected for educational tool); (b) keep omitting (current);
(c) fuzzy-window counting (similar reads within N loops count
together — next measurable step); (d) LM fluency scoring
(new sidecar work, queued). Title = separate vision problem.
Error-budget SLO proposed: ≤1 misteach/2hr play.
Revert: n/a (report only — no code).

## TITLE mistitle CONFIRMED (2026-10-10, game-context)
Zelda 17:27:35 TITLE fired mid-gameplay, right after receiving
the sword from the dying uncle — first-of-kind (never
seen before). Quiet-title logo detector mistook gameplay for
logo screen (10 quiet loops, hint=True). Instance queued for
title-path hardening (with loop-25 scroll-mid + 20:32 no-corpus
instances). Needs shot/log context before scoping.

## Strategic pivot (2026-10-10): game #3 = Paper Mario (480p)

## Zelda title+intro shot verdicts (2026-10-10, 6 bundles — keeper+corpus)
Session: 166 ocr / 4 bubbles (2 decisions + 2 fires) = ONE post
for ~6 pages. Shots 1–4 (intro movie + throne): panel EMPTY
("Waiting for dialogue...") — intro-scroll gap CONFIRMED live
(pages outrun stability). Shots 5–6: panel
shows the Agahnim page accurately but STALE across 2+ game
pages (same bubble, game moved on) — mash failure mode.
Mechanism (not translation backlog: [spend] FIRST SIGHTING —
deepl 0/0, tcache 40→5 pruned, catgate waits0/maxdepth0):
scrolling reads never yield 2 similar loops → no candidate →
all flush paths (need _candidateText) dead; the one post used
publish-new, then nothing dislodged it. No TITLE in window
(title skipped fast or quiet loops unmet — noted).
Policy question: mashed
content — (a) keep stale bubble (current), (b) fast-track
current page (misteaching risk), (c) expire to empty on
turn-evidence-without-fire (honest emptiness)? Recommending
(c) under omission-over-misteaching. Revert: n/a (docs).
Runs tapped dry on FFVI/Zelda data; new game for new data.
Zelda/FFVI screen fixes (signs, battle/shop UI) deferred to the
return — the point is a stronger core first. Governing trio
restated: scalability, reliability, adaptability.
Onboarding plan (checklist-driven, bottleneck-8 order):
pack detection (window title) → title triple → fixups (mined)
→ vocabs → glossaries → calibration last. Higher-res note:
480p frames vs SNES crops — detection width-cap 900 +
upscale behavior re-verified on first corpus, perf watched
(OCR tails already the open tail).

## Zelda live run notes (2026-10-10 — NO ACTION until FFVI run done)
Three big issues observed:
a) LATENCY — posts sometimes arrive ~5s+ late (open box, wait,
   shot, close, then it posts); one TITLE posted ~5 min late,
   minutes into gameplay.
b) BLOCK SPLITTING — blocks cut off first/last words, or post
   part then repeat it (copy). hypothesis: Japanese-language
   parameters so the pipeline better understands Japanese.
c) HALLUCINATIONS — random dates, "this is japanese how should
   I translate"-class meta text.
Zelda sprite/text spec (from chat screenshots):
- 「 left bracket and 」 right bracket must post 1:1.
- Decision arrow (white ▶): always marks a player-choice menu =
  a "decision" category box (alongside menu/title/in-game text);
  post question + options in EXACT in-game positions; do NOT
  post the arrow itself (doesn't refresh live).
- Heart container pickup → post as <3 inline, e.g.
  ハートのうつわを見つけた ！ / <3 / ハートのレベルが１つあがった.
- Sign left-arrow → <- inline: この先 <- / カカリコ村.
- Sign down-arrow → ↓ inline: この先 ↓ / カカリコ村.
- Link-face sprite (wanted poster etc.) → ignore, not text, no symbol.
Status: recorded only. Triage + scoping after FFVI run.

## FFVI live run notes
Same 3 issues as Zelda: (a) latency, (b) half-block-then-repeat,
(c) hallucinations.
Battle finding: action-menu slot 1 is NOT always
たたかう — intro shows まどう (Magitek). Fixed-4-slot assumption
broken; BattleCommands/splitter/glossary impact. Magic menu
(ケアル/ファイア + MP panel) shot banked as battle-UI reference.
Party info: ?????? for unnamed Tina (also reward bar + level-up
banner ??????がレベルアップ); named rows ウェッジ/ビックス live
(qmask territory; Wedge/Biggs EN).
Half-block-then-repeat PROOF banked (panel shot: coal-mine line
posts first half twice instead of completing).
FFVI brackets: closing 」 has a curled variant (OCR confusion
candidate); ロック「 speaker-script form re-confirmed.
Decision screen (save-point はい/いいえ + arrow): same rule as
Zelda — positioned decision box, question + options in EXACT
in-game positions, arrow itself not posted.

## Live triage verdicts (2026-10-10, both runs — keeper 9.8MB/78k lines)
New stamped corpora: Zelda 1395 ocr/135 bubbles (wt 100%,
blocks 4926, conf<1 61%); FFVI 1524 ocr/222 bubbles (battle-
frame:fire 110, dialogue-fire 58). Loop stamps land (66/52).
Zelda DECISION fired live (delete-data menu, correct box);
FFVI DECISION fired on garbled read (needs the positioned-box
rule). Zelda sign reads post WITHOUT arrows; heart line
garbled by the sprite (ハート→外国/パート/ト) — sprite-spec
instances confirmed.
LATENCY: Zelda weak-hold fires live with lags 12–45 loops
(12 fires); FFVI has ZERO weak-hold fires (publish-new/
pageturn only, lags ≤38, mostly ≤7). "Open-5s-then-posts-on-
close" = flush-on-pageturn on close — policy, not loop speed.
TITLE: 4 publishes total, all logo-screen quiet-loop; 17:27
Zelda instance needs game-context check; 20:32 session has
no corpus (diag off?) — open.
SUSPECT-HOLD: 118 live holds (div up to 1.00) — first live
proof it engages. Starvation smell: top held lines (カンテラ
×14, 図書館 ×11, いたぞ-line ×9, legit dialogue ×9/×6/×4)
show ZERO later translate lines. INTERACTION BUG: （１）
カンテラ suspect-held 14× then WEAK-HOLD-published at loop
889 (lag 26) — weak-hold path doesn't check div.
NAMES: ログ/ロック/ＤＶＤ instability (pins bypassed by
misreads); ウェッジ/ビックス + ?????? live (qmask territory).
DUPLICATION: coal-mine half-posted-twice (panel proof) +
ログ/ロック update chains — update policy posts misread
variants, no clause awareness.
BATTLE: まどう rows publish (act=4, 218 lines) — slot
correctness vs shots still to verify; action-fuzzy live
("ただか"→"たたかう" d=2). Boot ERRORs + auto-restart
re-proven twice (attempt=1 → healthy). min-spec REDUCED both
runs (rec 846–1469ms) — loop pace itself is a latency input.
No profanity-hold; no meta-refusal text found in keeper
(Zelda meta-hallucination needs EN-side hunt).

## Session state — 2026-10-10 pre-compaction resume ledger
Shipped (all replay-paritied 0/263-identical unless noted, all revertible):
- sentdedup (exact doubles) → revert sentdedup
- fuzzy-halves ratio 0.40 vocab-guarded → revert fuzzy-halves
- confw second pass (NormItemKey, 40 mined pairs @0.4) → revert confw
- A1 averaging trial (live, verdict-open) → revert a1-trial
- rec-beam probe: beam strings + div + suspect flag, parity 39/39 →
  revert rec-beam
- suspect-hold A1 (div≥0.20 holds count+text) → revert suspect-hold
- profanity guard (EN stems + JA alibi, ------ pattern) →
  revert profanity-guard
- qmask (?-runs through CAT) → revert qmask
- name placeholders (E010) + 12 manual pins (Mash replaces Matthew) →
  revert namemask
- FFVI run fixups (7 pairs), title weak-hold guard (!_frameIsTitle),
  startup-survival batch, titlegeo, keeplog, rec-gen line, longbox watch,
  prov-stab observability (trailing window, log-only),
  M7c slice v1 (injectable clock, corpus wt, simcheck PASS),
  M7c slice v2 (decision seam + simreplay: 81/83 + 99/100 overlap),
   M7c slice v3 (block+pack feed: extras halved, 82/83 + 97/100),
   M7c slice v4 (banking kept, estimator convicted+reverted),
   Bottleneck 6 measured (erasure/lag agree sim/live; probe audit PASS; no behavior change),
   Bottleneck 7 measured (recall proxies healthy; frame audit queued for play; no behavior change),
   Bottleneck 8 priced (JA-fire delta zero; price is menu/CAT-side; checklist shipped),
   Hygiene logging shipped (spend/cache lines, first sighting needs live loop),
   Bottleneck 9 shipped (panel budget BUDGET-OK both corpora; p50=2 loops; weak-hold never fired),
   keep-shots sentinel shipped (unarmed default),
   B1 shipped (suspect stain; old-corpora identical; Zelda 54/60 FFVI 50/50),
   B2 shipped (madou commands/splitter/glossary; magic-menu verdict),
   B3 shipped (locke fixups; qmask live proof),
   B4 shipped (scroll-glue guard; update chains classified),
   B5 measured (wall-clock: FFVI 2.4s / Zelda 9.1s p50; CAT p50 3.0s; weak-hold 16s),
   Growth-fast shipped (intro 0->4 fires; old +22 fires, overlap 82->76 intended-change),
   TITLE mistitle confirmed (Zelda sword scene; queued),
   Game #3 = Paper Mario 480p (onboarding next).
Pending live proof (need play with real CAT output): profanity-hold
line, qmask round-trip, namemask round-trip, suspect-hold on misread,
A1 averaging dialogue verdict, fuzzy-halves/[fuzzy-w] in the wild,
titlegeo Zelda, sentdedup Zelda shapes, intro scroll (Zelda + FFVI).
Parked with measured reasons: combiner (thin ceiling + 1 harm),
assembly (no gate; provenance stability≥0.4 keeps 79%/suppresses 83%
is the scoped-but-unimplemented shape), blanket margin (rejected 2×),
ConNet/training (banned), beam scores (zero signal), Ren scheduling
(no cost model), A3 beam-choice (needs shop screens), len-ratio/repeat
guards (n=7), meta-refusal (n=1), live consistency checks (too costly),
empty-logo-title gap, confidently-wrong class (needs symbolic pairs).
Queues: bottlenecks 5–7 UNDEFINED; shop UI deferred
until books done; game #3 after FFVI polish + shop; Zelda confirmatory
run; FFVI shop/inventory screens (A3 material); Wedge/Biggs EN (no
manual source); いたぞ (no panel truth); glossary gaps
(gilded, High Vor ion — exact-match policy intact).
Protocols: taskkill-first rebuilds, GREEN = +0 warnings/0 errors
(2 pre-existing CS8604 at TranslateAndPublishAsync warmup logs),
replay = the two pinned FFVI corpora, git checkout translation_cache
after replays, corpora never rewritten, keeper armed via keep-log.armed,
troubleshoot/ wipes per launch (pull before relaunch).
- Bottleneck-4 papers graded (P1 WMT19 QE, P2 unsupervised QE, P3
  robustness): usable = referenceless framing, severity tiers, MCC,
  dispersion-over-mean (black-box), confusion-mapped perturbations;
  closed = supervised models, glass-box internals, live consistency
  checks, all retraining. Architecture verdict: discrete guards only.
- B4 audit done offline (2026-10-10, 1289 banked dialogue-fire
  bubbles): ja-leak 0, copy-through 0, empty-en 0, repeat 3, len-ratio
  28. Zelda-oracle calibration: len-ratio 5/5 bad (base 0.29), repeat
  2/2 bad — perfect precision, thin n. FFVI exhibits: Ke-fugu,
  tina-foreigner (CAT mangles unpinned dialogue names), one CAT
  meta-refusal ("already in English"). Proposed: name-placeholders via
  qmask machinery (manual names, dialogue path) — awaiting go;
  len-ratio/repeat stay observed (thin); meta-refusal guard queued
  (n=1).
- Name-placeholders SHIPPED (pending replay parity): pack NameGlossary
  (FFVI 12 manual names; others empty) masked through live CAT as
  E010 tokens, restored after (fire + update paths, provider-blind);
  katakana-boundary longest-first (モグリン untouched, ティナ masked —
  verified); CAT-eaten tokens keep EN + [namemask-lost]. Wedge/Biggs
  still unpinned (no manual source). Revert: revert namemask.

## Session state - 2026-10-20 shipped (gated, revertible)
- Z1 dup fix SHIPPED (2bdb05b): quote/bracket family ＂“”「」『』 added to
  StripForOverlap + FoldedCommonSuffixLength two-anchor clause in
  FireHistoryCovers (prefix>=10 AND suffix>=6 folded+stripped,
  direction-free; growth exempt by construction). Gate: 412-corpus
  A/B simreplay sweep - 391 identical, 28 changed all variant-double
  collapses/cleaner-variant swaps, 0 orphans (every suppressed fire
  covered by sibling), 情報 ghost killed on today's + 7 historical
  Zelda corpora; live run 11/11 blocks posted once each.
  Revert: revert two-anchor.
- Zelda intro 1:1 SHIPPED (4644d39): OCR-LM fabricates punctuation the
  screen lacks (、 at wide gaps, trailing 。, ！ where screen has …).
  Restored via pack tables: DisplayFixups +9 intro-unique keys
  (はるか昔/ハイラルの大地/しかし/そこで x2/封印させたそうです/封印は/
  伝説となったころ/もうそこまでせまっていました), OcrFixups +2
  (ささばられる, 消えていきました - reference script truth), + $-anchored
  伝説となったころ ellipsis anchor in ApplyZeldaOcrFixups.
  Gate insight: simreplay is fixup-INERT (decision seam feeds the
  banked `extracted` string, never re-runs the chain) - so fixup
  changes gate on ReplayChecker (--replay, real chain from raw):
  all 50 Zelda corpora, 10,882 lines -> 400 drifts = 343 intended
  (26 unique 1:1 forms, intro lines only) + 57 pre-existing key-free
  (blend-collapse + remembered/mined raw!=recorded classes);
  non-Zelda raw scan (364 corpora + 2 repaired) 0 key hits -> other
  games byte-identical by input-level proof. Live intro run vs the
  reference script pending. Revert: revert intro-punct.

## Session state - 2026-10-21 Z1 WRAPPED (live proof landed)
- Live intro run 08:27-08:29 (log: app-log-intro-live-pass-2026-10-21.log,
  474KB): 11/11 blocks posted once each + title, zero double-posts/wobble
  twins, byte-identical 1:1 vs the reference script (all 11 lines
  compared char-for-char - gap 　, … tails, only アグニム + ささげていった
  blocks keep 。). Both Z1 defects CLOSED live: two-anchor (block 8/11) +
  intro-punct (fabricated 。/、, ささばられる, 消えていきました).
- しかし-line tail strip SHIPPED (cc4decb, joins revert intro-punct):
  ("わきでてきたと言うことです。" -> no 。) in ZeldaPack DisplayFixups,
  comment carries revert phrase. Gate: A/B ReplayChecker 52-corpus sweep
  (49 Zelda + 2 Legend + hwnd; set = baseline-50 + today's live corpus
  +116 lines + hwnd 0) - baseline 402 vs pair 403 drifts: 395 identical,
  7 changed + 1 added, ALL 8 deltas = the designed 。 strip on the
  わきでてきた clause (6 trailing, 1 mid-string block-boundary merge);
  0 removed. Build 17 pre-existing warnings/0 errors (+0 delta).
  Non-Zelda input scan 364 corpora 0 key hits. Live block 5 clean = the
  exe under test contained the pair (exe 08:25 > edit 17:47).
- Gate harness note: Temp\opencode\gate was wiped between sessions - rebuilt
  rp_*/base_* logs + ab_result.txt + nonzelda_scan.txt there this session.
  Old gate_diff/sibling_check/zelda_replay scripts + drift_classified.txt
  are GONE (temp cleanup) - ReplayChecker A/B diff done ad hoc in PS.

## Session state - 2026-10-21 T2 title episode SHIPPED (cdc7128, live gate owed)
- Root cause of no-post-intro-title (investigated, reported): quiet-timer
  TITLE mints via edge-exact `_quietCount == titleBar` (CaptureController
  CheckQuietTitle); the single post-intro attempt (08:29:05, corpus loop ~186)
  was refused by BOTH the 60-loop gameplay veto (block 11 fired ~11 loops
  prior) AND logo geometry (only JA block = the 1995-copyright line
  x=331 w=256 h=38, not a full-bleed band) - and the edge was consumed, so
  no retry existed for the rest of the dwell. Boot worked because the veto
  clock defaults ancient. Fire-history ring (the sign model) never applied:
  TITLE bypasses the dialogue path entirely.
- T2 replacement (revert: revert title-episode): POSITIVE detection -
  evidence = any JA block matching pack FullTitle voicing-tolerant (the B13
  park matcher promoted to positive use); 3 evidence loops publish FullTitle
  once per VISIT (episode); episode ends 20 loops after evidence ends
  (= blind-gap tolerance for the measured 13-loop copyright-only OCR-invisible
  stretch) so return-to-title after intro OR gameplay posts again. No
  copyright/year hints (measured useless: sim 0.00 on all copyright frames).
  Vetoes: battle/menu/candidate. Publish stamps _lastDialogueFireLoop so the
  quiet fallback cannot double-mint. FFVI inert by construction (Latin
  FullTitle never matches JA blocks; quiet path untouched as fallback).
- Offline gates: t2_title_mine.py 8,593 frames - 102/102 title frames match,
  0 false in 3,632 dialogue reads (giant-geometry alone: 4,227 false - pure
  knowledge vs guessing, measured); t2_episode_gate.py state-machine replay -
  16 publishes/14 corpora all correct (today's run [23,196] = boot+post-intro,
  one historical double [32,194], three mid-session returns = the
  after-gameplay scenario, 35 dialogue-only corpora silent, FFVI/PM zero);
  build 0 err/+0 warn; sim structurally untouched (SimReplay only calls
  IsSelfDuplicated). STILL NEEDED: live run (boot->intro->return posts again,
  gameplay silent). Note: corpus boot-title evidence live at sim=1.00 within
  3 loops (loops 21-23) - faster than the old quiet bar=10.

## Session state - 2026-10-21 T2.5 (round-1 live FAILED, root-caused, fixed: 547bd91 + a222797, live round 2 owed)
- Round-1 live (20:56-21:01): boot posted (quiet fallback), post-intro title did
  NOT post, reset-title posted. ZERO [title] episode evidence/publish lines in
  app.log - detector ran (call site shares the try with the quiet path that
  logged) but returned silently every loop; dll string check confirmed binary
  had the code.
- Root cause (tonight's corpus 205651, replay_one): OCR dropped the prolonged-
  sound mark on every title read (神々のトライフォス, no ー) vs morning reads
  (神々のトライフォース, ー present -> containment 1.00). Block still matched
  the WORD after dash-strip (sim 1.00) but the matcher keyed on the literal:
  C# Levenshtein 0.5625, python difflib 0.72, both <0.85 - zero evidence all
  session, quiet fallback covered boot+reset but not post-intro (old veto/edge
  failure unchanged). Also caught: python gate used difflib where C# uses
  Levenshtein - gate/runtime mismatch, fixed for parity.
- T2.5 (547bd91, revert: revert title-episode): TitleNorm strips ー/―/—/‐/－
  on both sides of evidence (key on the word, not the diacritic); matcher
  rewritten as mirror of gate title_sim (TitleNorm containment both ways +
  Unvoice containment + ComputeSimilarity(bn,pn)>=0.85, len>=4 post-norm);
  anti-double guard added: publish requires _titleFireLoop<0 or >=60 loops
  since the last TITLE (quiet runs before us in the same try; our publish
  stamps _lastDialogueFireLoop so quiet's internal 60-loop veto blocks it -
  mutual exclusion both directions; _titleFireLoop inits -1000 = cold start
  never blocks).
- Intro fixups (a222797, revert: revert intro-punct), both flagged/evid-
  enced from tonight's live run: DisplayFixup 伝説となったころ…？ -> …ころ…
  (raw L101 ！？ -> pair ころ！ consumes ！ leaving …？ ; key placed AFTER the
  ころ！ pair so it matches the post-pair state); DisplayFixups
  もうそこ(そう)まではまっていました。 -> もうそこまでせまっていました (raw L181
  OCR misread せ->は beat the correct read L173 in the growth race).
- Gates round 2 (all offline, GREEN): build 0 err/+0 warn; t2_title_mine
  (now Levenshtein+dash-strip, E null-loop guard): 292 match frames/31
  corpora (was 102/14 - ー-drop caught many), 0 dialogue FPs of 3,749 reads;
  t2_episode_gate: 54 publishes/49 zelda corpora (was 16) - 6 historical
  boot+post-intro doubles now covered, tonight's run [28,204,329] = all three
  visits (replay_one), FFVI/PM 0, holds/mined stable; ReplayChecker A/B via
  merged 418-corpus single-pass (replay_merge.py; checker per-line stateless)
  stash-revert of ZeldaPack only: base drift=3916 vs cand=3921 (+5), holds
  2853=2853, mined 662=662; delta = 9 rows ALL in the two designed families
  (2x ころ？, 7x はまって), 0 rows left the drift set (4 lines reappear with
  changed now=), 0 non-intro/non-Zelda hits. Sim structurally untouched.
- STILL NEEDED: live round 2 - boot posts ONCE (episode may be vetoed by
  quiet's earlier publish in the same dwell - expected, one post either way),
  intro -> title posts AGAIN (the money shot, evidence [L204] proven offline),
  gameplay silent, reset/return posts again. THEN close T2 in ROADMAP/BOOKS.

## Session state - 2026-10-22 T2 round-2 live: evidence FIRED, publish VETOED; crossfade dup fixed; round 3 owed
- Round-2 live (02:39-02:43, fresh boot + full intro): title posted NOWHERE
  (boot dwell was only ~8 loops - intro auto-started L27). Log shows the
  detector WORKING for the first time: [title] episode evidence boot
  L20-25 (hits=3 at L22) and post-intro L171-178 (hits=3 at L173) - but
  ZERO [title] episode publish lines. A publish veto held across both
  dwells. Only two fields can do that: _menuSignature or _candidateText
  (battle impossible fresh boot; _titleFireLoop guard passes at -1000;
  quiet's edge is separately explainable: its bar is 10-hinted loops and
  the boot dwell ended before it, post-intro the 60-loop gameplay veto
  ate the single edge - same historical failure mode). Quiet ALSO checks
  menuSig+candidateText, which is why it stayed silent too.
- Fix in place (uncommitted CaptureController + committed-next): (a)
  candidate-is-title exemption - a held candidate that MATCHES pack
  FullTitle is title-path content (B13 park already holds it from
  dialogue), not dialogue-in-progress, so it no longer vetoes; (b)
  BLOCKED diagnostic: every vetoed publish attempt now logs
  [title] episode BLOCKED loop=N menu= candTitle= battle= fire=
  cand="..." menuSig="..." - the next live run names the exact blocker
  if one remains. Quiet path UNTOUCHED (agreed fallback scope).
- Round-2 defect #2 (reported): "ハロハのノハ”多くの人々...消えていきました"
  posted as a duplicate of intro block 4 at 02:41:28. Root cause =
  crossfade frame corpus L54 (block4->5 transition): OCR read the
  half-faded row as ghost prefix + line with a いきました tail; growth
  held it as a NEW line (prefix grew) and flushed it next fire at 02:41:28.
  Fixed via OcrFixups (revert: revert intro-dup):
  ハロハのノハ” -> (strip), 聖地へと消えていきました -> 聖地へと消えていまし
  た (variant collapses into the already-fired line, dedup catches it).
  Deeper fix = crossfade suppression in growth (G1 audit target,
  CaptureController 1349-1392). A/B owed: stash-revert merged-corpus
  replay (running at session end; expect only L54-family deltas).
- Confirmed WORKING round-2: ころ line posted 伝説となったころ… with NO ?
  (a222797 pair proven live); T2.5 evidence matcher proven live (evidence
  lines at both dwells - the ー-strip did its job, no zero-evidence
  recurrence).
- OPEN THREAD (not reported, noticed): block 11 posted with trailing
  。(もうそこまでせまっていました。) + raw-form prefix イケーエにささばられる
  選命 - but corpus L145/L152 extracted are CLEAN (chain fixups fired:
  はまって->せまって ✓ 。 stripped ✓). Posted bubble = RAW L145 text ->
  the fire came from a NON-CHAIN text source (ghost-inset/block-winner or
  mined remember of an old raw) - trace the 02:42:40 fire's winning block
  at L144-152 next session (G1-adjacent).
- STILL NEEDED: live round 3: boot title posts (expect via episode once
  the veto field is named/cleared), post-intro repost, gameplay silent,
  no ハロハ duplicate. Then T2 closes.

## T2.6 UNIFIED ROOT CAUSE (2026-10-22, post-round-2 forensics) - ghost-inset override bypasses the fixup chain
- Replay of tonight's corpus (current build): L54 MATCHES (primary raw was
  clean) -> the ハロハ text was a SECONDARY block, and the posted duplicate
  + the block-11 。 both came from the same source: the ghost-inset
  override (CaptureController ~3919, `return blocks[bestIdx].Text ??`
  under STABLE-DECISION=ghost-inset-override) returns RAW block text with
  NO fixup chain, and growth/candidates feed on it. Every other publish
  path runs ApplyDisplayFixups(Normalize(ApplyZeldaOcrFixups(...))).
- NEXT-SESSION FIX (not shipped - chain-affecting change owes its A/B):
  wrap the ghost-inset return in the standard chain:
  return ApplyDisplayFixups(NormalizePunctForStability(ApplyZeldaOcrFixups(
  blocks[bestIdx].Text))). Then: regenerate gate/merged_all.jsonl (stale -
  predates tonight's corpus), stash-ReplayChecker A/B on the merged file
  (expect: ハロハ L54 + block-11 line + only fixup-key families; WATCH FOR
  existing pairs newly hitting OTHER games' ghost blocks - PM is JA).
  Note: the 2 new OcrFixups (revert intro-dup) are already A/B'd clean on
  418 corpora (zero delta; keys absent from all historical raws) and will
  pull their full weight once the ghost path chains (they only help paths
  that already chain).
- Round-2 A/B results logged: pairs ころ/はまって + crossfade pairs =
  zero unrelated deltas (replay_base2/new2 in gate dir).

## Session state - 2026-10-22 T2 round-3 live: INFRA failure run (not code); title veto NOW NAMED + overridden; round 4 owed
- Round-3 (03:06-03:10, aborted mid-intro): 3/11 intro posts, no title.
  Root causes, all infrastructure:
  1) TWO emulator job ABNORMAL-exits at startup (03:06:49 pid 40544, 03:07:26
     pid 20760) - W1b family, relaunched twice. + sidecar process
     ABNORMAL-exit 03:10:23 at shutdown (3 total tonight).
  2) Translation sidecar (127.0.0.1:8001) REFUSED at 03:08:08-11 exactly when
     intro block 1 fired: fire went out, translation ERRORed -> bubble lost.
  3) OCR loop rate collapsed ~6x (L21->L30 = 56s vs round-2's 1s/loop): intro
     blocks 2 and 4 were never captured as frames at all; blocks 3/5/6 reads
     were suppressed by the DIALOGUE hold machinery (fuzzy-window-keep /
     subpart-suppressed / hold-weak-challenger - untouched by T2 commits).
     Only ころ/アグニム/城の兵達 fired = the 3 posts.
  4) 城の兵達をあやつって？ = script-row promotion fired a PARTIAL weak read
     with hallucinated ？ (round-2 posted the full line; degraded OCR +
     script-promotion behavior) - G1-adjacent, no pair yet (one occurrence).
- TITLE: evidence hit 3/3 at 03:10:13 (loop79-81, post-intro visit) and the
  BLOCKED diagnostic NAMES the blocker for the first time:
  cand="このメニュー" menuSig="これ以上、…" - the menu tracker + a junk
  candidate claiming the title screen's OWN garbage text. Round-2's
  menuSig-or-candidate hypothesis CONFIRMED (menuSig was the field).
- FIX SHIPPED (commit, revert title-episode): evidence-live override -
  while THIS frame still carries title evidence, menuSig/candidate cannot
  veto (they are transition vetoes; no transition while on the title
  screen). Battle veto + 60-loop anti-double always hold. Quiet untouched.
- NO REVERT of this session's commits: diagnosis complete, revert to
  pre-session state would have failed round-3 identically (quiet's bar
  also never reached in the aborted ~10-loop dwell; dialogue loss was
  sidecar/loop-rate). e74db88/dd7998a proven innocent of the 3/11 outcome.
- ROUND 4 GATE: rebuild, boot title posts, intro posts ~all blocks (infra
  permitting), post-intro title posts, gameplay silent, no ハロハ dup.
  If any title post missing, read [title] episode BLOCKED lines (now show
  evidence override effect via ev not needed - blocked only when evidence
  absent + battle/fire).

## Session state - 2026-10-22 T2 round-4 live: ZERO posts - environment never ran the code; real loop-killer FOUND + FIXED
- Round-4 (03:30:51-03:34:16): nothing on screen. Full forensic chain:
  1) Emulator crashed TWICE at startup again (03:30:55, 03:31:15 -
     W1b family continues) and came up with a BARE window title (no ROM
     name) -> 03:31:36 [pack] session Snes9x_1.60 -> universal: the whole
     session ran under the UNIVERSAL pack. Intro script, title detector
     (FullTitle empty = silent early-return BY DESIGN - zero [title]
     episode lines), fixups: all inert. Corpus name proves it (no
     Zelda_ prefix).
  2) OCR DID read the title at L18-19 (03:31:52) as 神々のドライフォース
     (voicing misread) - matcher's Unvoice containment WOULD have matched
     it if the pack had been active.
  3) 03:31:59 [pack] game switch -> zelda fired - one second too late: at
     03:31:58 the pipeline WEDGED. Sidecar never picked up a request
     (pressure logs: sidecar=idle, gpu=u99% 5691/6144MB VRAM, mem=high) ->
     100s HttpClient timeout fired 03:33:38 - and the timeout KILLED THE
     CAPTURE LOOP (03:33:39 loop cancelled/exited, session loops=20). The
     the entire intro played during that frozen window. Quit 03:34:16.
- ROOT CODE BUG FOUND + FIXED (commit, revert loop-timeout-hold): the
  loop's catch (OperationCanceledException) broke on ANY OCE - but
  HttpClient timeouts throw TaskCanceledException which DERIVES from OCE,
  so an inner timeout masqueraded as the loop's own stop signal. Fix: the
  break catch is now filtered on token.IsCancellationRequested (only the
  loop token stops the loop); all other OCEs = nested timeout -> throttled
  quiet hold (first + every 20th, own counter, reset on healthy OCR like
  the transport counter). Build GREEN.
- REMAINING KNOWN FREEZE (G1, not fixed here): the hung request still
  blocks the loop for its full duration (publish/translate awaiting
  inline); the fix stops the DEATH, not the stall. True resilience =
  watchdog + shorter timeouts + sidecar restart on VRAM exhaustion -
  exactly the G1 debugging/hardware audit already queued (hotspots
  CaptureController 1202-1219/1349-1392, main.py 1108-1130/767-780).
- HARDWARE NOTE: RTX 3060 laptop = 6GB VRAM; emulator +
  sidecar model + overlay at 99% GPU / 5691MB = the wedge precondition.
  Closing other GPU apps before runs may prevent recurrence.
- T2 status unchanged in substance: detector proven firing (rounds 2-3
  evidence lines), matcher proven voicing-tolerant (round-4 corpus), all
  vetoes named; rounds 3-4 = infrastructure (sidecar outage, VRAM wedge,
  emulator crashes, universal-pack start). ROUND 5 GATE unchanged: boot
  title posts, intro posts, post-intro title posts, gameplay silent.

## T2 CLOSED - 2026-10-22 round-5 live PASS + TITLE JA body fix
- Round-5 live (04:05-04:07) PASSED the full T2 gate:
  * Boot title posted 04:05:27 via [title] episode publish (L25, hits=3,
    evidenceAge=0 - evidence LIVE at fire time, evidence-live override
    working, zero BLOCKED lines all run).
  * Intro 11/11 blocks posted CLEAN (ころ… no ?, せまって no trailing 。,
    no crossfade duplicate, no hallucinated prefixes).
  * Post-intro title posted 04:07:41 via episode (L197, age=0). Gameplay
    silent. Quiet counter built (3/6/14, hint=False) but never minted -
    episode owns both visits; anti-double held.
  * T2 = done: TITLE posts once per visit, knows via pack FullTitle
    matching (voicing/dash/misread tolerant), re-Posts on return, silent
    in gameplay. Detector shipped across cdc7128..39a8bf6.
- Round-5 defect (reported, fixed same session): TITLE bubble showed
  EN but NO JAPANESE. Cause: the TITLE payload has been (0,"",false) since
  the quiet era - TranslateAndPublishMenuAsync's TITLE branch falls back
  to pack FullTitle for the TRANSLATION line (ApplyTitleFixup TitleMap
  JA->EN canned), but the bubble's source string = rows' raw texts = "".
  Fix (revert title-episode): all three publish sites (quiet-static,
  quiet-settled, episode) now pass (0, FullTitle, true) - JA body shows,
  EN line unchanged (branch runs r.t through ApplyTitleFixup either way).
  Next title post will show: TITLE / ゼルダの伝説 神々のトライフォース /
  The Legend of Zelda: Triforce of the Gods.
- Campaign queue resumes: G1 (debugging/hardware audit - audit first, no
  rewrites; hotspots CaptureController 1202-1219/1349-1392, main.py
  1108-1130/767-780; scope = loop resilience vs hung sidecar requests,
  watchdog, emulator-crash W1b chain, VRAM pressure), then C1.

## Session state - 2026-10-22 round-6: JA title body CONFIRMED live; boot double-post ROOT-CAUSED + FIXED
- Round-6 (04:25): intro 11/11 clean, post-intro title single, TITLE bubble
  now shows TITLE / ゼルダの伝説 神々のトライフォース / EN (3f001e6 fix
  proven live). ONE defect: boot title posted TWICE (04:25:17 + 04:25:19).
- Root cause (log + code): bubble#1 = [title] episode publish (L29, correct
  path). Bubble#2 = [menu] publish TITLE lines=1 (L31) - the MENU TRACKER's
  OWN title publisher: UpdateMenuTracker line 4758 isTitle (blocks<=3 +
  TitleMarker row) -> kind=TITLE -> mint. It normalizes marker rows to
  FullTitle (line 4657-4660) which is why bubble#2 was byte-identical.
  It never read the title clock; its only dedup was sig==_lastPublishedMenu
  (empty at boot -> mint allowed; at post-intro it held the boot sig ->
  deduped, which is why post-intro LOOKED single - the double class was
  always there, boot just exposes it).
- FIX (commit, revert title-episode): UpdateMenuTracker takes iteration;
  TITLE-kind mints now share the same contract as episode+quiet: skip if
  `_titleFireLoop` <60 loops old, and stamp BOTH `_titleFireLoop` +
  `_lastDialogueFireLoop` when minting (so episode defers via title clock,
  quiet defers via dialogue clock - three-way mutual exclusion, same 60
  semantics the episode already had). Build GREEN.
- ROUND 7 GATE: boot title ONE bubble, post-intro ONE, intro 11/11, JA+EN
  body on both titles. Watch for [menu] publish TITLE without a nearby
  episode publish - if it ever appears >60 loops after an episode publish,
  that's a legit tracker fallback post, not a double.

## T2 FINAL CLOSE - 2026-10-22 round-7 (07:22-07:26) FULL PASS
- All three title visits posted EXACTLY ONCE each, all via [title] episode
  publish with evidenceAge=0 (boot 07:22:40, post-intro 07:24:54, and the
  hard one: played gameplay (rupee NPC dialogue 07:26:02) then RETURNED to
  title -> third post 07:26:29). Zero tracker mints, zero quiet mints,
  zero BLOCKED lines. The a867a43 shared-clock anti-double held: single
  bubbles everywhere. Intro 11/11 (one OCR garbage variant on block 10 -
  pre-existing class, translation followed the misread - OCR quality, not
  machinery).
- T2 visit semantics PROVEN end-to-end: post once per visit (3 hits/loop),
  blind-gap reset during gameplay (>20 loops no evidence), re-post on
  return, silent during gameplay. The episode detector OWNS titles now;
  quiet + tracker = clock-coordinated fallbacks.
- T2 state: DONE. Detector: engine-side (pack-parameterized via FullTitle/
  TitleMarker/TitleMap), revert phrases: revert title-episode / revert
  intro-punct / revert intro-dup / revert loop-timeout-hold. Known scope
  items carried forward (NOT blockers): matcher HasJapanese gate = JA-title
  assumption inherited from B13 (generalize when F2x/FFVI title activates);
  tracker purity block 4766 is a pre-existing Zelda-gated branch (cited
  2026-10-07, FFVI unverifiable - predates T2).
- NEXT: G1 (debugging/hardware audit: hung-sidecar watchdog, emulator
  W1b crash chain, VRAM pressure; T2.6 ghost-inset chain-wrap folds in),
  then C1 (category measurement pass).

## Round-7 Q&A finding - 2026-10-22 unknown-game (universal) marker guard
- Asked: would a random untested game with no pack fixups be recognized?
  Answer wired into the design: UNKNOWN game -> universal pack (PackRegistry
  "never wrong-pack guesses") -> FullTitle="" -> episode detector + quiet
  BOTH refuse to fire (empty target = no guessing, by original T2
  requirement). Dialogue/menu/translation machinery still runs (structural,
  game-blind). Adding a minimal pack (just FullTitle + TitleMarker, zero
  fixups) enables full title detection for a JA-title game - fixups are
  post-text quality only, never required for detection.
- Finding from that question: UniversalPack.TitleMarker = "" and .NET
  Contains("") is always true -> unguarded marker normalization wiped EVERY
  menu row to "" on unknown games + sparse frames could mint degenerate
  TITLE bubbles (round-4's first universal session = this class). Fixed:
  revert universal-marker-guard - marker normalization + isTitleFrame +
  isTitle all gated on non-empty marker. Inert for Zelda/FFVI/PM (all
  declare non-empty markers). Build GREEN, no A/B owed (change is
  conditional on marker=="" = universal only).

## STANDING POLICY - 2026-10-22 (see ROADMAP "SCALING DOCTRINE")
Directive: a single person cannot playtest every game -> default to
universal/scalable fixes, stop one-game fixups as the default move.
Every future defect goes through the fix ladder (engine/class ->
self-learning -> pack data -> [forbidden] one-off). Zelda/FFVI pairs =
legacy bootstrapping, ease off going forward. Codified in ROADMAP.

## CONTINUOUS STRENGTHENING confirmed - 2026-10-22
Doctrine extension: every onboarded game teaches ALL games (words,
error patterns, structure); older games strengthen as new ones onboard.
Verified live in code: Loop 1 compounding (per-game mined -> >=2-game
agreement -> _global.json -> loaded for all games, 89 global pairs,
non-seal Dolphin game contributing). Amendment appended to ROADMAP
"SCALING DOCTRINE". No code change needed - mechanism exists; doctrine
now requires every future knowledge item to have a path to a shared
store.

## G1 AUDIT COMPLETE + FIX BATCH SHIPPED - 2026-10-22 (commit 8b50b17; live gate owed)
Audit findings (evidence-first, all mechanism-proven):
1) THE 100s FREEZE, fully mapped: OcrClient.cs:42 + Offlinetranslationprovider.cs:48
   built new HttpClient() with NO Timeout = the 100s default = the entire
   round-4 wedge window. A hung translate ALSO held one of the 4 _catGate GPU
   slots the whole time (4 wedges = every future translate queued behind dead
   requests). Loop survived (39a8bf6) but froze request-lifetime.
2) W1b RECLASSIFICATION (CORRECTION to rounds 3-4 entries below - entries stay
   as written, this supersedes their attribution): job events come ONLY from
   the sidecar's job tree (SidecarProcessManager assigns _process only - the
   emulator is NEVER in the job). Startup ABNORMAL-exit-process = python
   import probes (round-7 same pattern: exit + ABNORMAL same pid 23ms apart
   right after [sstartup] stage=imports-done; documented benign in-code since
   2026-10-06). Shutdown ABNORMALs = job-close kills (round-7: 4 within 100ms
   of "App exiting - stopping sidecar"). Round-4's "emulator crashed at
   03:30:55/03:31:15" = those probes from TWO APP launches (03:30:51 and
   03:31:12) - launch #1 died silently mid-warmup (log stops 03:31:11.087, no
   OnExit, no DispatcherUnhandledException, no WER dump) and it was
   relaunched. Round-3's REAL story: up to FIVE app launches with TWO RUNNING
   SIMULTANEOUSLY (duplicate [env] lines 82ms apart, "log-cost probe failed:
   file being used by another process", second boot's lines interleaved with
   the first instance's live OCR loops) = the app has NO single-instance
   guard; two hosts = two sidecars fighting :8000/:8001 + two capture loops
   + split GPU - that IS round-3's 6x OCR collapse + sidecar-refused outage.
   The reported Snes9x crashes are real but live outside our process;
   only the bare-window-title aftermath is visible to us. REMAINING UNKNOWN:
   launch #1's silent death (round-4) - no dump, no exception log = manual kill
   or sub-handler native crash; instrumentation (warmup-tick heartbeat +
   crash handlers + WER armed) is already sufficient, wait for recurrence.
3) VRAM: precondition confirmed (round-4 boot 5691/6144MB, ~453MB free under
   main.py's 3072MB CAT floor which is fail-open + allocator-snapshot
   observe-only). No new VRAM code: the timeout caps bound the damage class;
   close-GPU-apps guidance stands.
4) T2.6 GHOST-INSET: the chain-wrap already SHIPPED (CaptureController
   2217-2224: ghost winner -> LookupMined -> full chain; corpus keeps raw
   provenance). Owed A/B DONE: regenerated gate/merged_all.jsonl (429 files,
   50267 lines, 2 known gzip truncations pre-existing), stash-revert A/B
   base-vs-G1 = STRIPPED DELTA 0 (identical checked=45077 match=40479
   drift=3931 mined-or-stale=667 holds=2991) = G1 fixes provably
   text-path-inert. Pair-family census on the drift surface: all hits in
   expected families (crossfade tail + intro pairs retroactively cleaning
   old raws); anchored pairs narrow (聖地へと/伝説となった/もうそこまで);
   the single BARE pair 消えていきました->消えてしました (line 19,
   confirmed for Zelda) is Zelda-PACK-scoped = zero live cross-game
   exposure (universal/PM packs lack it; replay's cross-game hits are the
   documented "replay defaults to Zelda chains" artifact). T2.6 CLOSED.
Fixes shipped (8b50b17): (a) revert g1-timeouts - OCR 15s, translate 30s;
(b) revert g1-single-instance - named mutex Local\WunderLanguage_SingleInstance
at [ModuleInitializer] (before App.Main, zero parked-file edits; --replay/
--simcheck/--simreplay exempt; second launch logs + message + exit 1; static
field holds the owned mutex against GC); (c) revert g1-circuit-breaker -
3+ consecutive nested timeouts -> 2s /health probe (static client); unhealthy
= quiet hold (own delay+continue, honors token) with first+every-20th log;
healthy = close + reset both counters.
LIVE GATE OWED: (1) normal round behaves like round-7 (timeouts/breaker inert
on healthy paths); (2) double-launch test - second copy must show "already
running" and exit, first unaffected; (3) no [g1] lines + no nested-timeout
spam on a healthy run. G1 close + C1 start after the gate.

## G1 LIVE GATE PASSED - 2026-10-22 (G1 = DONE)
Clean run (title + intro movie only): title posted BEFORE and AFTER the
intro, all intro blocks posted - the round-7 reference behavior held with
the G1 resilience batch active (timeouts/circuit breaker inert on healthy
paths = as designed). No nested-timeout spam reported. Double-launch dialog
not exercised manually - it self-validates on the first accidental
double-launch ([single-instance] log line is the proof). Parked W1b files
remain uncommitted as required. G1 closed: audit + fixes (8b50b17) + A/B
(zero delta) + live gate. NEXT: C1 (category measurement pass, offline,
corpus-only, no behavior change - ROADMAP line for scope).

## C1 CATEGORY MEASUREMENT PASS - DONE 2026-10-22 (full record)
Observe-only harness `src/WunderLanguage.Host/Capture/CatStats.cs`
(revert: `revert catstats` + the --catstats line in SingleInstanceGuard;
zero engine edits - reflection-samples private tracker state, feeds
corpora through the REAL ProcessOcrObservationAsync like SimReplay).
`--catstats <dir>` = one process over all corpora (~95s for 431).
Artifact: gate\catstats_c1_v3.log (full [catstats] census, 243KB).
Build GREEN 0/17 both versions.

METHOD (two truth levels - the honesty core): (1) SIM ATTEMPTS = dialogue
fires captured in the seam, PRE-guard (live-funnel guards don't run in
sim - SimReplay B4 note); (2) PUBLISH TRUTH = recorded live dialogue
bubbles (loop-stamped, B6) joined to the sampled frame category at their
live loop = what was actually seen on screen. Frame classes from REAL state:
stable menu (_menuSignature && _menuStableCount>=2 = mint-eligible),
transient menu-shaped (count<2 = crawls/moving text), battle
(BattleFrame.Classify>0 called directly - the in-engine battle tracker
is FFVI-gated by the Zelda repair, so non-FFVI battle shape is only
visible harness-side), in-game default.

NUMBERS (431 corpora, 45,369 fed lines, 0 errors):
- Frames: ingame 40,321 (88.9%) / transient menu-shaped 3,164 (7.0%) /
  stable menu 1,403 (3.1%) / battle-shaped 388+93 both (0.86%+).
- Attempts: 3,178 fires; 256 (8.1%) on non-ingame frames
  (publishnew=231 dominant). Funnel asymmetry: FFVI 220 junk-class
  attempts -> 1 published (99.5% caught, the bolt-on works); Zelda
  18 -> 14 (NO bolt-on = publishes flow).
- Publish truth (stamped subset 563/3,472 = 16%; recent sessions):
  16 flagged on non-ingame frames (2.8%). Content spot-check of ALL
  flagged corpora: REAL JUNK = menu garbage, 3-4 instances (~0.6%):
  (a) Zelda 20261010 loop 3593 - save-menu rows published as dialogue
  (セーブして続ける/セーブしておわる/セーブしないで続けろ);
  (b) FFVI 20261010 - magic-menu SPELL LISTS published as dialogue
  (サンダービーム/バイオブラスタ..., loops 895 + 2299);
  (c) PM 20261012 loop 357 - date/number screen garbage
  (大学校は１９９９年１２月１６日...). THE CLASS IS UNIVERSAL - hits
  every game = tier-1 fix target, not a per-game bug.
- THE ROUTING COUNTER-EVIDENCE: 14 of the 16 flags were BattleFrame
  FALSE POSITIVES - correct dialogue on date-stamped text screens
  (Zelda intro crawl, ３００９年 rows read as battle stat rows). The
  23 transient-menu publishes = correct (crawls). Battle-shape is the
  strongest available route signal and it still misreads non-FFVI
  layouts - routing on it would have SUPPRESSED ~14 correct publishes.
- DECISION (ROADMAP watch item closed): **OPTION 1 - display tagging**
  as universal category semantics; routing stays evidence-triggered
  (the FFVI bolt-on pattern), no universal routing layer. Junk too
  rare (~0.6%) to route; misclassification cost of Option 2 = lost
  correct lines, which the safety-valve rule forbids.
- C2 NAMED: menu-garbage class fix - menu rows must never publish as
  dialogue (universal, tier-1, hold-and-release: withhold candidate
  while frame is a stable menu, release on exit - delayed label, never
  a suppressed line). Plus BattleFrame label-independence (universal
  battleLoops=0: shape detector blind without pack labels - unknown-
  game battles currently unmeasured).

CAVEATS ON FILE: publish truth = stamped subset only (2,909 publishes
predate loop stamps - attempt view covers all 431); transient-menu junk
can hide under the crawl assumption (spell lists = transient-classified
but garbage content - the ~0.6% is a FLOOR); recBattle=22 on Zelda +
56 on universal corpora = session-boundary pack-attribution artifact
(corpus rotates on window title, pack switches on detection - minor,
noted); title category re-measured only via tracker mints (episode
detector = live-provable only, T2 already gated).

## C2 MENU-GARBAGE CLASS FIX - CODED + OFFLINE-GATED 2026-10-22 (live gate owed)
Tier-1 universal engine fix for C1's one content-verified junk class:
menu rows (save options, date/number screens, stationary spell lists)
published as DIALOGUE on stable-menu frames. Revert: `revert c2-menu-hold`.
Files: CaptureController.cs (the hold), CatStats.cs (Part-2 probe).
Build GREEN 0/17.

DESIGN (single choke, omission-only): the STABLE-DECISION ladder already
has hold precedents (hold-anchor, title-guard) but flush/growth roads
bypass the ladder, so the hold sits INSIDE PublishDecisionAsync at the
true single choke - AFTER the sim record (sim keeps measuring the
attempt class, B4-style - catstats A/B confirmed identical) and BEFORE
RecordFire (a held text must never poison fire-history or the release
would self-block via the history guard). Live-only (`!_simMode`).
Predicate HeldByStableMenu: candidate matches a row of _menuSignature
by identity / fragment-of-row / merged-rows containment - same-frame
OCR identity makes real junk match reliably. Safety floors: candidate
>=4 chars, fragment direction needs the ROW longer, merged direction
needs a WHOLE >=8-char row inside the candidate (short-row containment
would hold sentences that merely mention a menu word). Only STABLE
menus hold (tracker mint-eligibility >=2 loops same signature):
transient menu-shaped text = crawls keep publishing (C1 proved those
23 publishes correct). Updates excluded (not new dialogue - same rule
as the recency stamp). Held fires do NOT stamp _lastDialogueFireLoop
(titles unaffected) and leave the candidate alive: it fires later or
dies by its own staleness = delayed label, never a suppressed line.

GATES: replay A/B ZERO DELTA (stash -> rebuild -> replay -> pop ->
rebuild -> replay, identical extraction both sides - live-only hold
proven inert offline); catstats full-sweep A/B ZERO DELTA across all
431 corpus lines + SUMMARY on every v3 column (sim untouched as
designed). Artifact: gate\catstats_c2_v1.log.

PART-2 RE-SCOPE (evidence-based, replaces loose BattleFrame
"label-independence"): loosening Classify would ship exactly the
false-positive class C1 convicted (14/16 publish-truth battle flags =
correct dialogue on date-stamped text screens) into a path that feeds
routing/suppression - the safety valve forbids it. What shipped
instead: an observe-only harness probe (CatStats bFfviProbe = Classify
with FFVI weapon labels on non-FFVI corpora). Result: 102 probe loops
total - concentrated in the two Zelda sessions with real battles
(59/23 = cross-detection of actual battle screens), universal corpora
~1-2 boundary frames each. Unknown-game battle prevalence by the
FFVI-shape detector is therefore NEAR-ZERO outside real battle
sessions: a label-free shape detector remains FUTURE work and must
pass the Zelda date-screen test before any engine use.

LIVE GATE OWED (manual): stable menu screens show zero dialogue bubbles
of their rows ([publish] menu-hold lines in app.log prove the hold);
MENU tracker mints unchanged; dialogue after menu exit fires normally;
round-7 title/intro behavior unchanged. NAMED RESIDUAL: cursor-moving
menus (FFVI spell lists mid-page-turn) reset tracker stability each
move and stay transient = NOT held by v1; overlaps F2x battle-UI
scope or a future tier-2 content guard.

## T3+C3 - BOOT-TITLE FASTPATH + OVERLAY READBACK GUARD
### (2026-10-22 - CODED + OFFLINE-GATED; live gates owed)

Trigger: a 40-min Zelda live run (20:25-20:35, interleaved
with decision mockups) reported (1) first load posted neither title
nor intro while the return visit posted both - "work out why, we need
100% reliability"; (3) four "hallucination" posts - "stop them for
all games, scalably"; (2) DECISIONS category now needed (queued, see
ROADMAP D1); (4) inventory menu explicitly deferred to Z2.

T3 ROOT CAUSE (first-visit title). The episode detector needs
TitleEpisodePublishAt=3 evidence loops; the boot logo window offered
fewer. Forensics chain: iterations 18-30 = "[loop N] frame unchanged,
skipping OCR" while mockup #2 covered the screen (correct skips, no
logo reads exist for them - corpus rows confirm loop 17 = mockup,
not logo); when the mockup cleared (~20:27:26) the logo was up only
~2-4s before the game AUTO-ADVANCED into the intro crawl -
corrected 2026-10-22: the title->intro transition is the game's own
timer, NOT player input (the click-through theory was wrong). The
window is therefore game-determined and identical for every player:
the fastpath is the correct UNIVERSAL fix, and the live gate needs no
input at all - cold boot, watch (loop 40+ already reads crawl
fragments) = ZERO to two settled full-title reads < 3. The second visit lingered (copyright phase settled loops 158-171,
logo evidence 174/175/176 = 3 hits -> publish 20:28:57). NOT pack lag:
RefreshGameSession healed zelda at iteration 20 (20:27:17, one second
after the logo appeared) via the window-title path, and ScoreContent
needs >=2 signature votes the single logo read could not give; NOT
universal blindness beyond that heal (the FullTitle gate only silenced
pre-heal iterations). Round-7 passed because that run lingered.

T3 FIX (revert: revert title-fastpath). Inside CheckTitleEpisode the
evidence loop flags "strong" when a block CONTAINS the full
TitleNorm'd pack title (bn >= pn.Length && bn.Contains(pn), or the
unvoiced variant) and accelerates _titleEpisodeHits straight to
TitleEpisodePublishAt: ONE definitive read publishes this same loop
through the UNCHANGED veto block (menu/candidate/battle/recency,
including its evidence-live override). Justification: the T2 miner
already measured full-title containment at 102/102 title frames and
0 false matches in 3,632 dialogue reads, so one read outranks the
3-hit soft confirmation by construction. Latin titles (FFVI) stay
inert behind HasJapanese exactly as before. Intro blocks on a fast
first pass remain READ-limited (mid-scroll fragments never give the
script matcher a clean sighting - reading speed, not engine; watch in
the live gate).

C3 ROOT CAUSE (hallucinations) - TWO classes, evidence-split.
(a) OVERLAY SELF-READBACK, 4 of 4 flagged posts: the overlay renders
recent fires INSIDE the capture region; the OCR re-reads them with
mutated edges while the feed scrolls (reads land timed with new
posts/scroll-line fires on screens with no game dialogue):
そうですね。そういうことですか against shown それでもそうですね。そういうこと
ですが、 (shared run 15); そういうことですが、これから (run 10);
さあ、どうする？しょうぶする (run 8 against the shown
あんた、やってみないかい？さあ、どうする？); and that merge itself against
the original gambler post ~230 loops earlier (run 10:
あんた、やってみない). Every pre-existing dupe rule is HEAD-anchored
(containment, 0.85 similarity, digit-strip, prefix-10, two-anchor
10+6) and the whole history is FireHistoryCap=8 entries inside
FireHistoryLoopWindow=10 - an edge mutation keeping a MIDDLE run,
older than 10 loops, leaks all of them. (b) WEAK-HOLD STALE FIRE,
1 of 4: これからのサイトは、 = a real intro-crawl row read ONCE at
loop 555 (サイト = OCR misread), then weak-held through 18 ellipsis
loops and fired at loop 573 after the row had scrolled away.

C3 FIX (revert: revert readback-run-guard). _postedTexts store
(appended in RecordFire alongside _recentFires; horizon
ReadbackWindowLoops=400, cap ReadbackStoreCap=200 - B19's cap-8/
window-10 semantics untouched) plus ONE new rule at the tail of
FireHistoryCovers: incoming strictly CONTAINING a shown line stays
exempt (growth = typewriter completion, and exact/superset re-shows
keep their current repost behavior), otherwise a contiguous shared
run >= ReadbackRunBar=8 at ANY position parks pre-translate.
LongestCommonRun = classic O(n*m) DP over StripForOverlap'd strings
(punctuation counts: it is part of the visual run).

GATES. Build strict GREEN 0 errors / 17 warnings both sides (exact
baseline). Replay A/B ZERO DELTA (4,600 lines, exit-mismatch verdict
3931 identical) - CAVEAT NOW MEASURED: the replay harness re-runs
EXTRACTION only (zero STABLE-DECISION/[publish] lines in its log), so
that delta proves fixup-path neutrality, NOT guard behavior; the
publish-path surface is --catstats. catstats full-sweep A/B: base 108
history-parked -> new 615 (delta 507 parks; 321 unique new-only
texts, artifacts gate\catstats_c3_v1_base.log + _new.log): ALL 321
audited line-by-line - every one a duplicate/wobble/merge/battle-
command/party-row/item-menu/emulator-chrome re-read of content
already shown, ZERO clean first-time dialogue lines. Title path inert
in catstats (0 [title] lines) = fastpath offline-inert by
construction. Decision screens confirmed present in corpora as D1
fixtures (save-point "はい/いいえ", gambler さあ、どうする？ list).

C2 LIVE GATE EVALUATED on this session: outcome criteria MET -
zero dialogue bubbles of stable-menu rows (GAME OVER/save 20:33:18,
inventory 20:29:56, PLAYER SELECT), MENU mints unchanged, dialogue
fired after menus, round-7 title/intro behavior held on the return
visit. The specific [publish] menu-hold line never appeared because
upstream guards pre-empted every instance (subpart-suppressed at
loops 529-531 on the save rows) - the hold stands as an unengaged
backstop; first-fire evidence still unobserved. C2 = CLOSED with this
note.

LIVE GATES OWED. T3: cold boot posts the title on the FIRST visit
even at the game's own auto-advance speed (no input needed - the
title->intro transition is a timer; [title] episode evidence ...
strong -> episode publish), and the return visit still posts exactly
once per visit. C3: a replayed session shows zero re-posts of overlay content
([publish] history-parked lines carry the mutation class) with NO
real dialogue missing (safety valve - corpus audit says none, live is
the final gate) and title/intro/menu flows unchanged. While awaiting
those: D1 (Decisions category) is the build work.

NAMED RESIDUAL (class b, evidence-gated): weak-hold stale fires.
publish-weak-hold fires at weakHold~=18 on hold-survival alone; the
GOOD fire (mockup #3 line, fired while still on screen) and the BAD
fire (crawl row, fired after departure) are identical in every
observable we capture - stableCount 1-3 at fire, ~18-19 loops of
ellipsis-challenger hold, zero candidate re-reads inside either
window. No measured discriminator exists yet; frame-diff/scroll state
for loops 555-573 was never logged. Next move: capture frame-motion
state during weak-hold windows, then gate a motion-abort rule on that
data. Do NOT retune weakHold bars without it.

D1 (DECISIONS) CODED + OFFLINE-GATED 2026-10-23, live gate owed
(revert: revert d1-decisions). Root causes from the 6 troubleshoot
fixtures (forensics 2026-10-22/23): (a) the blocks.Count<3 gate dropped
2-block decision frames; (b) tall cls-mirror blocks arrive BOTH
Y-grouped into lines AND re-attached, so ？-bearing merged text landed
in the options bucket and the question check rejected the box (this is
what killed the shop fixture); (c) TryBuildDecisionRows hard-required a
？ (qi<0 -> false), so no-？pickers were impossible; (d) OCR flattens
multi-line boxes into one NMerge block with no separator - flattened
pickers cannot split without sub-line geometry (stays a named
residual). Design, all universal structure, zero per-game strings:
tall-block contract (tall JA blocks appear exactly once as their own
row); decision check runs FIRST (decHit gates the two fragment gates);
？-bearing option pieces SKIPped, not rejected + options.Distinct();
options-only branch for no-？pickers (texts.Count 3-4, maxLen<2*minLen
length spread - a real picker is a comparable column, family-(b) chrome
pairs are not - sentence punctuation rejected); question gates: length
<=20 (real prompts 8-17, FP dialogue questions 27-41), no speaker
bracket 「 (dialogue attribution; the one real quoted prompt uses 『),
no space anywhere in the prompt (all 9 real prompts are unbroken
phrases; also catches the detached-？battle rows たたかう ティナ ？ and the
cell-pair reads ウェッジビックス?); option-nature gate: each option must
be hiragana-bearing, pure digit (fullwidth １/２/３ - hiragana-only
rejected them at first, caught by the fixture check before ship), or
bracket-led (〈左〉 （右）), else it is a name cell (ウェッジビックス /
マッシュ / 魔導アーマー…). Measured ladder, 433-corpus --catstats sweep
(deterministic): 186 -> 120 -> 41 -> 23 -> 13 mints. Final 13 audited
line-by-line: 9/9 REAL fixtures (イカダに乗りますか？ 〈乗る〉〈乗らない〉,
『どっちに行くんだ！？ まっすぐ 〈左〉（右）, status, 仲間にしますか？ はいいいえ,
save-point x2, 説明を聞きますか？, PLAYER SELECT どのデーターをけしますか？ with
7 rows, gambler さあ、どうする？ しょうぶする) + 4 named FPs = the Zelda
hermit dialogue (ちゃんと、きこえましたか？ | わっうーんぜん family -
question+hiragana callout, label-only under the safety valve).
A/B vs base (base = f536a06, sweep catstats_c3_v1_new.log): the
checkpoint claim "base mints ZERO DECISION" was WRONG - base mints 8.
All 8 identified via publish-context extraction: 152248 x2 (ユーまどう
そうそうですウェッジビックス, ハイウェイス…ティナ ？ | まほうアイテム), 144032 x2
(シビーラビット ？ | マッシュ … battle pair), 161344 x1 (まほうアイテム battle),
155310 x1 (…？ウェッジビックス …。おその) = all battle/name-pair FPs, 4 of
them followed by the pre-existing [menu] ERROR NRE (391 in BOTH C3
logs - not D1's; D1 actually reduced it 601->444 by minting fewer
menus); 202619 x1 = PLAYER SELECT (real, kept); 203005 x1 = hermit as a
7-row decision (now reshaped to 2-row). Zero real decisions lost.
MENU 301->300: two FFVI MENU(3)->DECISION swaps with content intact
(question + flattened はいいいえ vs はい/いいえ rows) + the Zelda hermit
re-shape; TITLE 16=16, gameover 17=17, [publish] history-parked
615->613. CORRECTED: the battle-veto comment claimed IsPartyStatusBlock
"killed 94 of 186" - WRONG, the predicate never fires (FFVI command
rows sit at y=994 h=160 on a 780px frame = nh 0.21; it needs nh<0.13 =
~102px). The row-count + prompt-shape + option-nature gates do the
killing; the veto stays as a geometry guard with a corrected comment.
Residuals: shop sweep frame merges question+options into one row so the
option length bar (>12) rejects it - fixture path works, sweep path
needs sub-line splits; hermit 4 FP; flattened no-？pickers; battle
question rows whose OCR drops the space (none observed - watch).
Live gate owed: the 6 mockups + gambler/PLAYER SELECT tag DECISIONS,
dialogue path byte-identical.

D-SUB (decision sub-lines) CODED + SIDECAR-FRAME-TESTED 2026-10-23,
live gate owed (revert: revert decision-sublines). The first live gate
session (2026-10-23 03:36-03:48, cold boot + decisions route) proved
the D1 category end-to-end (DECISION tag + rows live at 03:46:54.407)
but short: rows=さあ、どうする？ | しょうぶする dropped the second
option, and the start-point picker posted IN-GAME TEXT. Forensics from
the session log: [blocks] n=3 "さあ、どうする？しょうぶする" = the
detector found all three line regions but the chest-sprite boxes
chain-merged them into ONE block, and the recognizer (manga-ocr is a
single-LINE model) dropped line 3 inside the merged crop - the same
merge class behind the shop sweep chaos (どうするあるよ？レッか。いらない
どうするあるよ？ = question+options merged + question echo). Design,
all universal: merge_nearby_boxes now returns the member raw boxes; in
the rec loop a merged block that is n>=2 AND h>=40 AND question-bearing
(？ in the rec text = decision-prompt shape) also recs each member
sub-box and ships "lines" [{t,box}] + a [sublines] log line. Single-
line and non-question blocks never pay a crop, so multi-line DIALOGUE
pages without ？ (the dominant FFVI case) are untouched. Host:
OcrBlock.Lines (absent in old sidecars/corpora -> null -> dormant) +
TryBuildDecisionRows expands blocks with >=2 lines into per-line rows;
parts without lines keep the exact old trim-join (replay byte-
identical). Verification: sidecar frame test on the saved troubleshoot
captures - gambler zelda_203101: lines=3 = さあ、どうする？ / しょうぶする /
逃げだす (y=277/332/393), the dropped option recovered, +~300ms on that
frame (1022ms total request); shop zelda_203449: detector split Q and
いらない into separate n=1 boxes on that frame (かう sits on a chest
sprite - no clean box ever fires, detector-quality residual; vocab mode
still drops the classical merged block), so the host mints Q + いらない;
picker control zelda_202935: no ？ -> no lines attached, the 2-row
no-question residual stands by design. Build GREEN 0 err / 17 warn.
Sweep A/B (435 corpora): the 433 pre-session corpora are byte-
identical in DECISION content (12 distinct row-sets = v5's, zero new
FP shapes); the +1 DECISION / +2 MENU / +2 TITLE delta = the 2 NEW
corpora from the 03:37 session itself (20261023_033712/033733) replaying
the on-disk captures (gambler rows identical); [sublines] never fires in
replay; two runs r1==r2 deterministic. VERIFICATION CAVEAT: the corpus
JSONL schema strips blocks to t/x/y/w/h/c/n/s/d, so future corpora do
NOT carry lines either - the sub-line path is live-only verified
(sidecar frame test + the owed live session); adding lines to the
capture schema is a future corpora decision. Residuals: かう-on-sprite
detector miss (shop mints Q + one option until the detector keeps the
line); picker stays MENU/dialogue (2-row no-question, by design); +300ms
on question-box frames only; live watch for new DECISION FPs on ？-
bearing FFVI dialogue pages (they now pay the sub-line cost). T3 and
C3 CLOSED from the same session's log: T3 = title posted on the first
visit (03:37:34.997, hits=3 evidenceAge=0, cold boot no input) and
exactly one post per visit across 3 visits (03:39:49.065 return after
intro, 03:48:17.756 post-reset); C3 = 4 [publish] history-parked lines,
all intro-crawl re-reads parked "covered by recent fire", zero overlay
re-posts, no dialogue missing, 0 errors in the whole session. D1 live
gate remaining: gambler DECISION with BOTH options + shop DECISION
tag, dialogue path byte-identical.

D2 (decision tiering) CODED + SWEEP-GATED 2026-10-23, live gate owed
with D1 pass 2 (revert: revert decision-tiering). Scaling hole
raised in review: the D1 absolute length caps (question ≤20,
option ≤12) were
calibrated on SNES-era corpora (real prompts 8-17 chars, dialogue-
question FPs 27-41) - a verbose modern prompt would fail the gate and
the screen would degrade to IN-GAME TEXT (late label, never
suppressed, but the category is lost). Constraints: no new detector
(sprites stay invisible), structure-only,
universal. Design - length was proxying for "prompt, not dialogue
line", so swap the proxy for structure. Three gates: (1) ？-tail
prompt gate, applied to SUB-LINE-sourced question rows only: the
row's last char must be ？/?. Dialogue lines carry ？ mid-row
("ロック「ん？ 気がついたのか" splits into a question fragment plus
sentence text that reads option-shaped) and die here at any length -
the strictness that pays for the relaxed caps below (shape tight,
length loose). Merged/replay rows keep the lenient first-？ split
(unreliable geometry; the sweep surface stays valid). (2) tiered
question cap: STRONG cluster = >=2 judgeable options (len>=2 - a
stray single char can't carry strength) AND every option no longer
than the question itself (a choice is a LABEL beside its prompt, not
a second sentence) -> cap relaxes 20->40. (3) tiered option cap
12->16 under the same strong tier. WEAK cluster (anything else,
including merged replay rows that read as one option after the
？-split) keeps the exact D1 bars. All universal, no per-game
strings. Verification: GREEN 0 err / 17 warn. Sweep A/B (435
corpora, gate/catstats_d2_v1.log + v2 vs the dsub_v2 baseline): base
== r1 == r2, DECISION=14 / MENU=302 / TITLE=18, 12 distinct row-sets,
byte-count identical (13,861,900) - zero delta BY DESIGN: no SNES
prompt exceeds 17 chars and no FP dialogue question carries a strong
option cluster, so the relaxed tier admits nothing new, and the
？-tail gate is dormant on replay (corpus schema strips lines - same
caveat as D-SUB). The bundle's value is the future path: a long
modern prompt with a real choice column mints instead of degrading;
mid-？ dialogue rows die live at any length. Residuals: tail gate +
tier numbers (40/16) tuned on SNES corpora only - re-measure when
modern-game corpora exist (R2-R4 add them); rhetorical dialogue
mimicking question+options still mints (hermit family, unchanged,
label-only); the options-only picker branch keeps its absolute 2-12
caps (no-question = no relative reference, by design). Live gate:
same session as D1 pass 2 - gambler BOTH options, shop tag, FFVI
？-dialogue FP watch + tail-gate behavior on live sub-line rows (a
sub-line dialogue row with mid-？ must NOT mint).

CAT-RELIABILITY (translator crash class) INVESTIGATED + HARDENED
2026-10-23, live gate owed (revert: revert cat-reliability; NOTE: the
fix LIVES in the parked uncommitted files SidecarProcessManager.cs +
AppShell.cs per the W1b protocol - a git checkout of those files
would silently drop it). The post-D2 live session
(09:18:19-09:25:08) posted ONLY the title; every other line died at
translation. Forensics: the CAT sidecar (port 8001, translator)
segfaulted (exit -1073741819 = 0xC0000005) 4x during safetensors
4-bit shard reads (faulthandler stack: torch/storage.py __getitem__
<- transformers _load_state_dict_into_meta_model <- main.py
_load_cat_stage), initial + 3 restarts, ALL inside a ~105s window
(09:18:53-09:20:28); the restart budget (3, 25s apart) burned inside
the window; per the old policy exhaustion was log-only = silent.
Detection was healthy the whole session: 9 [sublines] events, and the
gambler box split LIVE as さあ、どうする？ | しょうぶする | 逃げだす - BOTH
options, the first live proof of D-SUB's value; every publish then
died at [translate] ERROR ...127.0.0.1:8001 (connection refused).
Title posted from the translation cache. Class history: this is the
2026-10-14 + 2026-10-17 convicted family (cat_service.py header +
SidecarProcessManager W1 note "CAT 4-bit weight load segfaults...
on 6GB VRAM"; the 10-17 fix was the process split) in its CROSS-
PROCESS form: the process was clean, but the CAT load window
overlapped the OCR model load + the emulator/game = transient
system pressure on the mmap'd shard reads. Verified transient:
standalone loads succeeded 2/2 outside the window (09:37 pre-fix and
the mmap-off gate below). No drift anywhere: cat_service.py unchanged
since 10-17, venv pinned since 10-17 (transformers 4.57.6 / torch
2.13.0+cu126 / bnb 0.50.2), the D-SUB main.py diff touched only
detector/rec lines (82-455), the CAT path (630-682) is byte-
identical to the 03:36 session that loaded fine. Hardening, all
engine-class universal: (1) HF_HUB_DISABLE_MMAP=1 on the CAT spawn -
mmap'd safetensors reads ARE the segfault mechanism under system
pressure; plain reads are the documented Windows mitigation (+~1s on
the one-time load). (2) CAT restart backoff 10s/60s/240s (was 3x25s)
so a transient window gets outlasted - the 09:18 window (~105s)
would have been cleared by attempt 3; OCR keeps its fast 5s. (3)
budget exhaustion raises the EngineDown panel notice for BOTH roles
with role-specific wording ("Translation engine stopped..." vs the
OCR line) - the old "fallback covers" assumption is FALSE for the
Offline provider (measured: 5 silent minutes, zero bubbles, no
visible sign). Verification: build GREEN 0 err/17 warn; Gate A =
standalone CAT load with HF_HUB_DISABLE_MMAP=1 (gate/
cat_load_mmap_off.log): ready on cuda, weights 14.5s (vs 24.3s
without - no cost, possibly faster). Gate B = induced-death
restart-spacing on the live host: death1 09:53:23.9 -> attempt=1 ->
respawn 09:53:35.9 (~12s), death2 09:54:14.6 -> attempt=2 -> respawn
09:55:16.6 (~62s) - both backoff steps measured, the third (240s)
shares the code path.
Live gate owed: next live session loads CAT and translations flow;
if a crash window recurs, watch [job:cat] attempt= spacing and the
panel notice on exhaustion (no more silent dead sessions).

CRASH-DIAG LOGGER + WINDOWS EVENT-LOG FORENSICS (the "why NOW" set)
2026-10-23, after the run-2/run-3 analysis (order: analyze
first, then improve the logger so the data needed for diagnosis is
actually captured; revert: revert crash-diag-logger; NOTE both files
are again UNCOMMITTED by protocol - SidecarProcessManager.cs parked
W1b, cat_service.py untracked - this entry is the revert map).
Findings, in order:
(1) WINDOWS HAD THE ANSWERS ALL ALONG: Application log EventID=1000
records every unhandled crash - 56 python.exe events in 7 days:
10-16 x2 (19:03, 23:32), 10-17 x46 storm (00:03:38-01:09:20 - the
night the W1 split was born), 10-19 x2 (03:57, 03:58), 10-23 x6
(run 2 x4, run 3 x2). Modules/offsets: 55x torch_cpu.dll+0x8e4a279
(stamp 0x6a48329e) + 1x c10.dll+0x90514 - 56 of 56 at a FIXED
instruction, exception 0xC0000005 throughout. Consequences: this is a
deterministic fixed fault site, not scattered pressure corruption; the
class is 8 DAYS OLD (predates the W1 split, predates D-SUB/D1/D2 and
all 10-23 fixes - none of them caused it); it moves in STREAKS (two
storms, 2 events, FOUR quiet days full of good sessions incl. the
03:36 run, then today's 6) - the quiet days were state, not a fix.
(2) ENVIRONMENT CLEAN: torch_cpu.dll 27/08/2026; venv newest edits
17/10 01:19 (hf_xet/transformers/hf-hub installed DURING the 10-17
storm); GPU driver 30/09/2026 - nothing changed before today's
streaks. The 10-17 header conviction ("manga-OCR residency poisons
safetensors reads") is WEAKENED: today's 6 crashes are the clean CAT
process with no OCR model resident - if poisoning is the mechanism it
cannot be in-process (cross-process/system state instead, or the
split never removed the real trigger).
(3) EXACT-INSTRUCTION EVIDENCE PRESERVED: 6 minidumps at
%LOCALAPPDATA%\CrashDumps\python.exe.{24028,30876,31136,32128,36080,
40932}.dmp + 6 WER ReportArchive\AppCrash_python.exe_* reports (today,
09:19/09:20/10:09) + the host's own [wer] localdumps dir
Roaming\WunderLanguage\dumps (exists, empty - dumps land in
LOCALAPPDATA\CrashDumps instead). Optional next step: disassemble a
dump's exception thread for the torch_cpu function at 0x8e4a279.
(4) THE LOGGER GAP (confirmed): total RAM was logged at
boot, available RAM/commit/VRAM NEVER at death; stderr ring truncated
faulthandler to 3KB (run-3 torch frames lost); the event log was never
read. Built (engine-class, revert: revert crash-diag-logger): [C#]
death forensics now = exit + system-snapshot (GlobalMemoryStatusEx:
availPhys/freeCommit/load%) + windows-fault (EventID=1000 last-60min,
pid match else newest-python, compact module=/offset=/exc=) +
loader-timeline (tail of the python sampler CSV) + a 12KB/40-line
ring (was 3KB/15); spawn passes WUNDER_LOGDIR to both roles.
[python] cat_service arms all-threads faulthandler ->
Roaming\WunderLanguage\cat_crash_full.log (append - a restart never
erases a death dump) and a 1s sampler -> diag_cat_load.csv
(availPhys/totalPhys/freeCommit/commitLimit/load%/rss/vramFree +
boot marker with interpreter pid; ~80KB/hour of runtime), armed
BEFORE import main so the whole import+load timeline is captured.
Known caveat: the host's _process pid is the venv LAUNCHER pid
(46208-style) while WER records the interpreter child (49108-style) -
pid match usually misses and the newest-python fallback carries
attribution (harmless: module/offset are constant in this class).
Gates: GREEN 0 err/17 warn; XPath validated against the live
Application log (syntax OK, empty-window OK); fault regexes validated
against a real EventID=1000 message; live induced-death gate (taskkill
exit=1, distinguishable from AV -1073741819): forensics block showed
system-snapshot availPhysMB=12236/32620 freeCommitMB=15286/49004
load%=62, windows-fault empty-window line, 15-row loader-timeline
(rss 30->1112MB during load, vramFree 910 at ready), armed line in
the 12KB ring; 0 leftover pythons after cleanup. HEALTHY-LOAD
BASELINE for comparison against the next streak: availPhys
~11.4-12.1GB free, load 62-65%, freeCommit ~10.1GB, vramFree
~900MB post-load. Also observed, unresolved: BOTH crash sessions
opened by sweeping 2 stray pythons at startup (run 2 pids 9136/10408
@09:18:22; run 3 pids 17864/28132 @10:08:36/50) while the verified-
healthy Gate B run left none; and the machine was REBOOTED 11:47:53
today (fresh state for the next gate). The next AV death now
auto-records module+offset AND the pre-death memory timeline in ONE
forensics block - "was it pressure / why now" becomes answerable at
the next streak onset instead of retroactively.

ERROR-CODE FEED BUILT + GATED — 2026-10-23 (revert: revert error-codes)
Same parked/uncommitted batch as cat-reliability (App.xaml.cs, AppShell.cs,
SidecarProcessManager.cs parked) plus uncommitted SidePanelWindow.xaml.cs
and new untracked Diagnostics/ErrorCodes.cs — nothing committed until W1b
unparks, per protocol. Approved spec: compact "Error Code N" chips in
the translation feed, clickable -> popup, wording "slightly more detailed"
than the starter set. Build: ONE central registry (ErrorCodes.cs: code ->
chip line / popup title / What-happened / What-to-do) so chip text and
popup text can never drift apart; ONE amber chip row per session that
updates IN PLACE as state worsens (E1 retrying -> E2 spent -> E4) - amber
border + hint line, visually distinct from dialogue, chrome like
ShowNotice (never in _history; copy-all and the corpus miner never see
it). Click opens a non-modal dark-theme popup (amber title, What happened
/ What to do sections, "Error code: N" footer, accent OK, Escape closes,
centered on the panel, closes-and-reopens per click so stale E1 text can
never sit over an E2 state). Registry carries all six codes:
E1 translator failed to start (CAT death inside the load window, retries
running), E2 translator stopped (budget spent, relaunch to resume), E3
OCR stopped, E4 game window lost (reconnect), E5 low-VRAM and E6 no
translation source - E5/E6 are registry-complete but NOT wired: their
triggers need a signal the host does not yet surface (a VRAM reading -
the existing nvidia-smi pressure tick in App is the likely hook - and a
provider-health probe); wire them through the same two events, do not
re-word them. Wiring: E1 = first CAT death with InLoadWindow() (<=45s;
measured load is 15-25s) via the new ErrorCodeNotice event - makes a
retrying burst visible instead of silent; E2/E3 = budget exhaustion via
EngineDown, which now carries the CODE instead of free text (role
resolves to E2/E3 inside the manager - the registry owns all wording);
E4 = OnCaptureWindowLost, where the blocking MessageBox was REPLACED by
the chip (no focus steal; flagged to the player - object and it comes
back). PENDING-SIGNAL REPLAY (closes a pre-existing hole): all three
signals are one-shot, but the only subscriber (AppShell
BuildCaptureController) exists from Connect onward - an error fired
while sitting at the Connect window used to be lost forever and the
connected session would start silently broken, the exact class this
feature exists to kill. SetPendingError(code, role) keeps the last
signal; a healthy restart of THAT role clears it (role-guarded so an
OCR restart can never wipe a pending CAT error); AppShell replays it at
capture build. GATE SURFACE: --errortest [code] (App.xaml.cs) shows a
bare SidePanelWindow + the real ShowError path (no emulator, no sidecar,
no GPU); chip and popup render to PNGs OFF THE VISUAL TREE
(RenderTargetBitmap) after a REAL handler click (TestClickChip ->
OnChipClicked - the exact path a mouse click takes). Why tree-dumps
instead of screen capture: the first gate attempt used screen
coordinates and THE EMULATOR WAS RUNNING with a game open - the
test panel opened behind their fullscreen game and the synthetic click
landed IN THE GAME (harmless miss on a dialog, but coordinate-based
clicks/screenshots on a live desktop are now banned; the visual-tree
dump is immune and needs no focus). En-route bug: chip position
logging moved to DispatcherPriority.ApplicationIdle and re-logged on
every call - a Loaded-priority PointToScreen on an ownerless window
returns PRE-CASCADE coordinates the panel then moves away from (878,233
logged vs true 942,297); and the MaxWidth-capped chip Border needed
HorizontalAlignment.Left (a capped Stretch resolves to CENTER in WPF).
Gates: GREEN 0 err/17 warn through the builds; --errortest sequence
PASSED 8/8 (E1 posted, E2 in-place update, popup via real handler
click, panel_e2/popup_e2/panel_e4 PNGs, E4 in-place update, unknown
'E9' dropped with a log line); PNGs eyeballed - popup = amber title +
What happened / What to do + full detailed wording + code footer +
accent OK button; chip = amber-bordered row + "(click for details)",
placeholder cleared; manager side on a REAL host (induced mid-load
taskkill): "[job:cat] load-window death - error chip E1 signaled
(retrying, budget 0/3)" then "[job] restart healthy" (pending signal
cleared). NOT live-gated (accepted, noted): E4 trigger (WindowLost
needs a real window death), pending-replay at Connect (connecting
would attach to the live game), panel-side E2/E3 (emission
background-gated; rendering is the same ShowError path gated via
--errortest). Known cosmetic: in the unsized test panel the chip
floats mid-feed; the real 380px panel left-anchors it.

Update, same day: full exhaustion background gate PASSED - 4 induced
kills spaced by the 10s/60s/240s backoff; death 1 logged "load-window
death - error chip E1 signaled (retrying, budget 0/3)", death 4 logged
"restart budget exhausted - engine stays down until relaunch (error chip
E2)" - the EngineDown payload change is live-verified end to end on the
manager side; panel-side E2 rendering is the same ShowError path gated
via --errortest.

2026-10-24, batch: every-block-post (miss-fix + jp-first + loss-ledger)
(revert: revert dwell-sight1, revert salvage-starved, revert kana-bar10,
 revert dec-probe, revert decision-echo-split, revert jp-first)

Root causes proven from the 2026-10-24 live run (03:23:59-03:41:44,
app.log + 3 troubleshoot shots) and fixed here:

1. STARVATION (block 11 lost, かけたルビー lost): frame-hash-equal
   loops skip OCR and never increment stableCount, and the dwell
   publisher only engaged at sc>=2 - a single-sighting text on a
   static frame froze at sc=1 and died on screen change. Measured:
   324 candidate sightings, 180 at sc=1, 95 replaced while sc<3.
   Fix A (revert dwell-sight1): dwell accrues from sighting 1 - an
   unchanged frame hash IS stability. Fix B (revert salvage-starved):
   snapshot the candidate at observation entry; when it dies below
   RequiredStableReadings, TrySalvageStarved fires it through
   PublishDecisionAsync(kind=salvage) or logs a [loss] discard line
   with the reason. FireHistoryCovers parks anything an existing road
   (dwell/flush/pageturn/growth/weakhold) already fired synchronously
   - double-fire impossible by construction. Guards mirror the dwell
   gate (junk/ellipsis/blend/no-JA/anchorless/menu/title/short/
   shown-dup).

2. WEAK-CHALLENGER DISCARD (そういえば、そうですね。 lost): 98
   hold-weak-challenger events vs 12 publish-new; a pure-hiragana
   line under 12 chars was judged non-substantial and discarded
   while a stale line held 19 loops. Fix C (revert kana-bar10):
   HasAnchorSubstance long-kana bar 12 -> 10. Grunts peak at ~8,
   so 10 still separates speech from noise; all downstream gates
   unchanged.

3. DECISIONS (2 of 3 unrecognized):
   a. Decision 2 (gambler yes/no): its tail "♪じゃない どうするあるよ？"
      carried the question echoed by the flattened box read; the old
      RemoveAll dropped the WHOLE ？-bearing piece -> 0 options ->
      return false -> suppressed. Fix D1 (revert decision-echo-split):
      split ？-bearing pieces on ？, drop fragments equal to the
      question minus its trailing ？ (structural echo test, no game
      strings), keep the rest. Label over omission: a residual
      mislabel is a label, never a suppressed line.
   b. Decision 3 (tall single-block box, blocks=2): failed to an
      unnamed silent gate - offline simulation of TryBuildDecisionRows
      returns TRUE for its row, so the blocker is a caller gate that
      leaves no trace. Fix D2 (revert dec-probe): [dec-probe] logs
      inputs (rows L/B prefixed) + every silent return in
      UpdateMenuTracker (inputgrid/battle-owned/battle-remnant/
      blocks<3/no-ja-rows/content/dialogue-owned-exact/
      dialogue-owned/menu-stable/dup-sig) + every gate inside
      TryBuildDecisionRows (question-short/prompt-bracket/
      prompt-space/subline-qrow-not-qterminated/options-count-N/
      option-sentence-punct/option-nature/question-cap-N/
      option-cap-N) + the decHit outcome. Gate-only: no publish
      change. Next live run names the blocker exactly.

4. JP-FIRST POSTING (standing doctrine: 1:1 Japanese at minimum, every
   block, every NPC): the panel used to wait for translation - 8-18s
   under GPU load (block 10: fire 03:26:46 -> post 03:27:04 = 18.2s).
   Fix E (revert jp-first): TranslateAndPublishAsync posts the JA
   immediately with a pending marker (const PendingTranslationMarker
   "…", must match SidePanelWindow.PendingEnMarker) right after the
   [translate-fire] log - every guard above it already ran, so what
   posts is exactly what the old code posted after the wait. The EN
   refresh fills the SAME bubble in place when it lands (panel fill
   branch: exact raw-JA match against the bubble ring, exempt from
   the 15s gap window since EN latency exceeds it, fills only while
   the shown EN is pending). staleCovered exempts jp-first posts
   (refresh, never append). Menu path: TranslateAndPublishMenuAsync
   posts JA-first (skip TITLE - synchronous fixup) then re-invokes
   with the real EN; ShowMenu tracks _pendingMenuJa + captured
   element refs (en/ja blocks + ascii host) so the fill lands on the
   right bubble even after later appends, drops on pending-dupe, and
   drops the fill if a growth-update rewrote the JA since fire.
   Sim/replay invisible: PublishDecisionAsync returns pre-translate
   in sim mode; corpus records at completion unchanged.

Expected catstats A/B diffs (publish-path surface): salvage adds
publishes for starved candidates (kind=salvage); kana-bar10 lets
10-11 kana lines past anchorless gates; decision-echo-split can mint
DECISION where the tail was previously emptied. JP-first itself is
invisible to replay (pre-translate return in sim).

Verification plan: GREEN build, --catstats A/B with the deltas
explained, then a live session - [loss]/[dec-probe]/[menu] jp-first
lines + eyeball checks on the feed (JP within ~1s of every line,
EN filling in place).

2026-10-24, every-block-post batch GATES: GREEN + catstats A/B PASS
(revert: revert dwell-sight1, revert salvage-starved, revert kana-bar10,
 revert dec-probe, revert decision-echo-split, revert jp-first)

GREEN both sides: base (HEAD CaptureController.cs stashed) and new
(batch restored, hash-verified byte-identical to pre-stash backup)
each 0 err / 17 warn = exact baseline. A/B = --catstats full sweep
over %APPDATA%\WunderLanguage\corpus (441 corpora, exit 0 both,
artifacts Temp\opencode\catstats_base.log 172,581 lines +
catstats_new.log 190,514 lines):

- ALL record-side counters IDENTICAL (recPub 646, recUpdPub 83,
  recDlgDec 1549, recDlgFire 1823, recMenuT/D/M 64/15/108,
  junkStableMenu 5, junkBattle 15): the recorded corpora are
  inputs, so equality here proves the harness saw the same data
  and every delta below is publish-side only.
- simFires 2636 -> 4149 (+1513, +57%): the fix-class delta.
  Per-corpus: 291 up, 149 unchanged, ONE down by 2 (FFVI
  20261001_155940 8->6, a recPub=0 unlabeled corpus - kana-bar10
  lets a 10-kana line hold the slot, so a weaker duplicate fire it
  used to displace no longer fires: dedup, not loss; matches
  simUpdates 491->489). Zero corpora lost.
- Salvage accounting (new log): 1774 SALVAGE-publish, 6494
  starved-discard with reasons (already-fired 1765 = the
  FireHistoryCovers park doing its double-fire-impossible job,
  junk 1436, menu-or-title-owns 1272, continuation 846,
  anchorless 717, blend 313, already-shown 72, too-short 48,
  non-ja 24, incomplete-sacrifice 1). 1191 unique salvaged texts,
  30-random sample eyeballed = real FFVI/Paper Mario dialogue
  (ケフカ lines, たすけて…たすけてください, しかし、それらのでき事が
  伝説となったころ！) - no junk artifacts.
- STABLE-DECISION variant shifts all trace to the fixes:
  hold-weak-challenger 8497->8397 (-100 = kana lines now publish),
  subpart-suppressed -55, scroll-line -41, flush-on-pageturn +37,
  hold-stained +16, hold-continuation +18; every other variant
  within +-4.
- dec-probe live in replay: 2399 decHit outcome lines + gate
  histogram naming every silent gate (blocks<3 919, content 726,
  options-count-0 654, prompt-bracket 545, option-nature 461,
  prompt-space 317, dialogue-owned-exact 234, battle-owned 139,
  question-short 128, menu-stable 90, question-cap-20 63,
  battle-remnant 40, dialogue-owned 28, option-sentence-punct 26,
  dup-sig 22, no-ja-rows 21, question-cap-40 18, option-cap-12 15;
  decHit=True 156). The probe is the instrument that names
  decision 3's blocker on the next live run.
- jp-first: 319 MENU/DECISION pending-post lines in replay (menu
  path has no sim gate; MenuTranslated has no replay subscriber -
  display-only, publish surface unaffected by design).

Remaining gate: live session (JP within ~1s of every line, EN fills
in place, [loss]/[dec-probe] lines present, decision-3 blocker named).

2026-10-26, post-run forensics + F1-F4 batch - GATES GREEN + catstats A/B
PASS (revert: revert occlusion-hold, revert challenger-salvage, revert
chart-clear-salvage, revert question-cap-scale)

FORENSICS INPUT: live run 2026-10-24 10:29:03-10:43:11 (55 fires; log
Temp\opencode\app_live_2026-10-24b.log; corpus Zelda 20261024_102851,
483 records). Three reported complaints: phantom posts while roaming; misses
on '...'/'!'/'?'/'1' punctuation; decisions not recognized.

PHANTOM CLASS - ROOT CAUSE PROVEN: capture occlusion (not OCR
hallucination, not panel echo, not corrections injection).
- WindowCapture.CaptureWindowRegion hot path = TryGetWindowBounds +
  BitBlt of the SCREEN DC (GetDC(NULL) SRCCOPY) at the game rect;
  PrintWindow only on BitBlt failure (zero fallback lines all run) ->
  capture reads whatever is composited above the game.
- Corrections refuted: phantom records are type=ocr with raw==extracted,
  mined=false; mined=true fired ONCE all run (legit 城の兵達→あやつり
  fixup) -> LookupMined injection out.
- Panel echo refuted: first_ocr precedes first_publish for every phantom;
  _history is in-memory only (SidePanelWindow.xaml.cs, no persistence);
  panel starts empty each launch.
- rec-beam refuted: real intro text has identical suspect/divmax.
- Intruder = persistent FOREIGN window over the capture region: same
  strings recur across many sessions AND two games (Zelda + FFVI) back to
  >= 2026-10-07 (Ｗｅｂサイト, ファンディングサービス,
  １日２０１８年１１月１１日); 10:39:17-10:40:01 (~45s) whole-frame
  crowdfunding-page text at c=1.00 while the focus gate held emulator
  (fg=emulator during foreign captures) -> occluder sits ABOVE the game,
  foreground untouched. Frame census: 405 [blocks] frames, ZERO with both
  real-inset and phantom-edge ja blocks (10 phantom-only, 229 real-only,
  166 neither). Nothing garbage posted (menu/title/anchorless/len gates
  ate every candidate) - the class is capture-side, not pipeline-side.
- F1 = WindowCapture.IsCapturedRegionOccluded: EnumWindows top-down
  Z-order, stop at target (enumerated-before = above); skip invisible,
  iconic, DWM-cloaked (DWMWA_CLOAKED=14 - virtual-desktop/UWP ghosts keep
  Z-order while invisible), same-PID (own chrome = companion policy);
  overlap of the exact capture rect >= max(4096, area/50) (~2%); returns
  false if the target handle is never seen. Controller gate sits right
  after focus-release, mirrors the focus hold (cost/session holds,
  transition log NAMES the occluder handle+title, %20 throttle) and on
  clear drops the frame hashes exactly like refocus-catchup.

'!' MISS - THE RUN'S ONLY SILENT DEATH: loop 717 chart-suppressed (kana
input grid) cleared the held wanted-poster line おたずお者…。！ (sc=1,
adopted 10:35:13) BEFORE the tail's starvation snapshot and returned at
the branch -> no [loss], no salvage, candidate gone by 10:35:40. Every
other candidate death this run got a [loss] line; phantom_deaths scan
found exactly this one. F3 = capture chartPrior/chartPriorSc inside the
chart branch, judge via TrySalvageStarved right after the clear (the
branch already cleared _menuSignature, so the helper judges the current
screen; sc guard matches the tail's < RequiredStableReadings).

CHALLENGER CLASS: 30 OCR texts never became candidateText (23 non-junk)
-> no stableCount, no road, no [loss] (ひとり、２００, そして今も、森の奥…,
マスターソートは…). Cross-checked against fires: foreign garbage (F1 kills
at source), 、-ending fragments (continuation labels), near-dup variants
of posted lines, small genuine remainder. F2 = tail tracks the latest
qualifying non-candidate read (_challText/_challSc/_challTried): alive =
equal/Contains/HasCommonPrefix(10) lineage with the current read (grows to
the longer form); death judged through TrySalvageStarved ONCE per distinct
string, skipping dead==salvPrior/_candidateText (paths that already own
it); seed = non-empty, != candidate, != salvPrior, HasJapanese, not
ellipsis/junk, StripForOverlap>=4, menu/title excluded at seed (no
per-frame menu-churn loss lines).

DECISION MISS - question-cap: gambler box dec-probe rows=5
L'かけたルビーがふえるかへるか' | L'２０ルビーで１はつしょうぶだ' |
L'あんた、やってみないかい？' | L'はい' | B'．．．' -> gate=question-cap-20:
3 substantial prompt rows joined = 43 chars > weak 20; strong cluster
needs >=2 judgeable options and only はい arrived (the いいえ row never
read). blocks=2 would NOT have blocked it (line 5285: blocks.Count<3 &&
!decHit - decHit bypasses the fragment gate). F4 = promptRows =
qparts.Count (junk/ellipsis pre-rows never enter qparts, so single-row
questions keep the exact 20/12 bars); multiPrompt = promptRows>=2 &&
options>=1 && judgeable>=1 -> qCap = max(tier, 20+20*(promptRows-1)) =
60 here; oCap moves only with strongCluster. Unchanged: master-sword box
(promptRows=1 -> 20/12, dies option-cap-12 as before), options-count-0
screens (die before the cap as before). Expected live: DECISION with 4
rows (question + はい) instead of the 10:42:34 merged IN-GAME TEXT, no
double-post (probe-pass sets menuSignature, which suppresses the dwell
road that fired it as dialogue).

GATES (2026-10-26): build BOTH sides 0 err / 17 warn exact baseline
(base = HEAD 3946ecc stashed; new restored hash-verified byte-identical).
catstats A/B full sweep 443 corpora both sides (Temp\opencode\
catstats_base.log 192,183 lines / catstats_new.log 194,422; prior-batch
base preserved as catstats_base_prevbatch.log):
- record-side IDENTICAL on all 443 (fed, recPub, recUpdPub, recDlgDec,
  recDlgFire, recMenuT/D/M, recBattle, junk*, noFrame, unstamped);
  lone okTransient 2->3 is runtime classification (ingame -4 /
  transient +4 = F4 recognizing frames as menu/decision).
- simFires 4196 -> 4310 (+114, +2.7%); simUpdates 489 = 489;
  stableLoops/battleLoops/bTracker/bFfviProbe identical.
- [loss] ledger: SALVAGE-publish 1800->1925 (+125), already-fired
  1786->2296 (+510 = F2 labeling parked dupes - double-fire impossible),
  already-shown +33, anchorless +1136, menu-or-title-owns +281,
  blend +107, continuation +41, junk +7; too-short/non-ja/
  incomplete-sacrifice flat. All labels, zero suppressed content.
- decHit=True 161 -> 182 (+21 = F4 mints on the corpus surface).
- gained 103 unique salvage texts (102 clean / 1 junk-like); the 8
  lost-from-SALVAGE are re-routed: 3 of 4 sampled show already-fired in
  the new log = they still publish, via a road + an F2 label instead.
Remaining gate: LIVE run (emulator + app reopen) - acceptance: zero
foreign/phantom posts while roaming; '!'/'?'/'...'/digit lines post
([loss] SALVAGE-publish where salvaged); gambler box tagged DECISION with
its はい row; occlusion-hold log line names the intruder if a window sits
over the game.

H-PHANTOM ROOT CAUSE (2026-10-27): phantom posts RECURRED in the 10-27
run (そう思うほうがなかったのか / そういうことですから、キャラクラクター /
そういえば、そうですね。) and 10-24b (そういうことでしょうか / それでも、
これからのサービスでは / ファンディングサービス) with F1 occlusion-hold
SILENT - no foreign window. Forensics: cls (classical-proposer) blocks
rotate fluent text at fixed rect (136,234,593,168) while REAL dialogue
is on screen -> the rec-beam hallucinates from game GRAPHICS
(logo/texture), a SECOND phantom cause beside occlusion. Tuners:
Temp\opencode\hallu_replay.py v2 (replays corpus frames - kills 9/9
known phantoms, 0 confirmed-real), h4_final.py v4 (H4 threshold sweep).
Five universal fixes (no game branches), all in CaptureController.cs:

H1 frame-level ja block-sanity veto - ProcessOcrObservationAsync ENTRY,
before the kana-chart gate (so SimReplay/CatStats measure it); A-side
skips MineCorrection when the same veto would fire (mined pairs stay
clean). Rules inside if(fw>0&&fh>0): edge x<=0.02*fw / y<=0.02*fh /
right>=0.98*fw / bottom>=0.98*fh; giant h>0.32*fh OR n>=7 OR
area>0.40*fw*fh; lowconf c<0.95 (unknown dims -> lowconf-only).
Veto = >=1 ja block and ALL fail -> extractedText="" + Diag-gated
"[blocks] block-reject vetoed" log; sets _loopJaPassing=false. The
lineheight rule was DROPPED in tuning (counterproductive). Block
trackers (menu/title/battle/scroll/chart) read ocrBlocks directly -
untouched. -> revert block-sanity

H2 sticky source confirmation - _candidateSourceOk born at adoption
from the birth-frame _loopJaPassing, sticky-OR each unchanged loop;
priors captured beside chartPrior/salvPrior (one loop old by
construction - errs toward KEEPING real posts); challenger seed gated
&& _loopJaPassing with _challSourceOk=true / _challSrcDiv;
TrySalvageStarved(iteration, old, oldSc, sourceConfirmed, srcDiv) ->
Loss("unconfirmed-source") after anchorless. Replay: 2 fires in 445
corpora (ultra-conservative by design). -> revert source-confirm

H3 position-based hold-decay (a string-staleness variant was tried and
REJECTED in tuning - position-based is the shipped rule): single
bookkeeping block before the candidateText= log - candidate changed ->
reinit (rect = best text-matching H1-passing ja block, else largest
passing; seen=iteration; div reset); unchanged -> sticky-OR occupancy /
div max. Decay else-if BEFORE hold-weak-challenger: substantial
candidate + non-substantial incoming + non-gameover + _candidateSrcKnown
&& iteration-_candidateSrcSeenLoop >= HoldDecayLoops(3) -> log
STABLE-DECISION=hold-decayed, adopt fresh (mirrors fresh-read block).
Replay: 523 fires; weak-hold 98->18 mostly REDIRECTED (texts reappear
in the GAINED salvage list = same line, new road). -> revert hold-decay

H4 decode disagreement - DecodeDisagreeDiv=0.25; _candidateSrcDiv =
sticky max over the candidate lifetime of MatchingDiv (div of ja blocks
matching the candidate via containment-either-way or
HasCommonPrefix>=6 - matches ALL ja blocks, phantom sources usually FAIL
H1 so they never pass); challenger div updated at seed + alive growth;
Loss("decode-disagree") in TrySalvageStarved after unconfirmed-source.
0.25 keeps the real peak 0.207 (さあどうする) vs oracle 0.20. Falls
OPEN (0) with no match/div data - corpora recorded before the `d`
sidecar field (~345/445) are unaffected BY DESIGN; future corpora all
carry d. Replay: 534 gated. -> revert decode-agree

H5 per-publish frame dumps - Diag-gated _dumpFrame clone (~2.8MB LOH,
loop-scoped) + _dumpLoop before the ProcessOcrObservationAsync call;
DumpPublishFrame(text, loop, kind) (lock _dumpLock, ring 80 ->
%APPDATA%\WunderLanguage\publish-dumps\pub_{n%80:00}_{loop}_{kind}.png
+ index.txt "fn|loop|text"); calls after RecordFire in
PublishDecisionAsync and at TranslateAndPublishMenuAsync entry; dispose
in Stop. -> revert publish-dump

GATES (2026-10-27): build BOTH sides 0 err / 17 warn exact baseline
(base = HEAD 350dfa0 stashed; new restored). catstats A/B full sweep 445
corpora both sides (Temp\opencode\applog_catstats_base.log vs
applog_catstats_new.log; analysis ab_diff.py / ab_percorpus.py /
ab_lost.py / probe_losses.py / probe2.py):
- KILLS: every known phantom dead in replay - そう思う 1->0, そういえば
  3->0, そうで 2->0, web それはそういう 1->0; cls-junk 今後は、おまえ
  56->1, 時時時間終わり 39->2, 時間時間かかった 12->1, 時時時計終わり 12->2,
  このメニュー 6->0, このメッセージ 3->0, リスクエル / 上記の記事 / うん ボン /
  うん ホン -> decode-disagree. Residual 1-2 per string = corpora WITHOUT
  the `d` field (H4 falls open by design).
- GAINS: 118 distinct salvage texts +166 fires, overwhelmingly REAL
  lines previously stuck behind junk: 朝までには戻ってくる +14,
  ブーメランだ！ +10, あっ魔法の力が足りない +8, ＭＡＰを手に入れた +4,
  アグニム intro +3, 大きなカギを手に入れた +3, この先が、教会の中 +3,
  村の長老に会いなさい +2, 司祭は、人間ではないわ +2 ...
- LOSSES: 140 distinct -297 fires (net -131), junk-heavy (the kills
  above + ウェッジビックス web mash, date-salads, メニューアップデータ
  ベーションサービス ghost). Real-looking losses attributed per [loss]
  line: menu-or-title-owns (おじいちゃん / ブラインド variants - PRE-
  existing gate), blend/continuation/already-fired (お城のまわり,
  ここのレバー, ゼルダ姫を - PRE-existing), and RE-ROUTED: 全知全能 /
  ７賢者の血 / カンテラ / とにかく１Ｆ / おじいちゃん still show
  SALVAGE-publish somewhere in the new log. NEW-gate real cost across
  ALL 445 corpora: 4 clean lines at decode-disagree (いいねえ。いえ、
  いいんじゃない。 / ああ、そうですか ティナ / いや、いいけど、いまだ
  しょう / あ、そうだったんだろうなんだよ リリー) + stutter variants
  (ティナがレベルアップ x2, フィガロ城) - all oracle-flagged wrong reads
  (div>0.25 = 82% precision) - plus 2 unconfirmed-source.
- Totals: simFires 4323->4022 (-301 = junk killed + roads rerouted),
  simJunk 252->237, SALVAGE-publish 1932->1801, publish-new 1602->1573,
  publish-weak-hold 108->20, hold-decayed 523, decode-disagree 534,
  unconfirmed-source 2, junk +1271 (H3 churn - more distinct strings
  reach salvage and die at the FIRST gate = correct labels, zero
  publishes).
- vetoed=0 in the replay logs = the [blocks] block-reject log is
  Diag-gated and catstats runs Diag OFF; H1's effect is still visible
  (phantom strings absent from post-veto OCR-result lines entirely,
  e.g. そう思う 0 lines). Live runs have Diag on -> the line appears.
Remaining gate: LIVE run - acceptance: zero phantom posts while roaming
WITH F1 occlusion-hold silent (proves the graphics-hallucination path is
dead); with Diag on, "[blocks] block-reject vetoed" +
discard reason=unconfirmed-source / decode-disagree lines appear;
publish-dumps\ gains a png+index.txt per publish; real item-get lines
(朝まで/ブーメラン-class) still post.

Z2 INVENTORY EVIDENCE + LEAK FIX (2026-10-27, offline portion):
z2_mine.py/z2_mine2.py scanned all 63 Zelda corpora for the pause screen.
The 2026-10-08 SVG geometry is now CITED against real frames (the
"unlocks when cited" condition is met): item-name box (0.666,0.070,
0.295,0.187) holds カンテラ/ブーメラン/（１）カンテラ, pendant
(0.693,0.313) ペンダント, DO commands (0.048,0.669) がっぐ…ひっぱる /
よむ / はなす, EQUIPMENT (0.688,0.673) reads as Latin (Ｅａｕｌｐｔｉｃｈｉ /
ＥＧＵＩＰＭＥＮＴ) = passes untranslated, ITEM area = sprites (invisible to
OCR). Current behavior: the MENU road already fires the joined screen
correctly (menu-fire:MENU 'カンテラ\nペンダント\n\n…かっくはひっぱる\nよむ
はなす' + menu-update on selection change, right category); the dialogue
road leaked it LIVE 3x (publish-weak-hold '（１）カンテラ' in two corpora +
'… カンテラ カンテラ'). Root cause in C2 HeldByStableMenu: candidate
（１）カンテラ (7ch) vs row カンテラ (4ch) - equality no, fragment no (row
shorter), merged no (row <8 floor): the （１）enumerator defeats all three
containment rules. FIX (revert z2-menu-decor): rule 4 - remove ALL
occurrences of a row (>=4ch) from the candidate; if the remainder is
DECORATION ONLY (DecorOnly: enumerators/digits/punct/whitespace) the menu
owns it. Content remainders can never hold: 'カンテラを手に入れた！' leaves
'を手に入れた！'. GATES: build 0/17 exact; constructive proof z2_gate.py -
positives = all 3 live leaks held (old=False, new=True via decor rule);
sweep = 3016 recorded dialogue fires x worst-case merged row sets (no
time co-occurrence = deliberate upper bound): old rules held 47, rule 4
adds EXACTLY 4 holds = the leaks themselves, zero real dialogue touched;
catstats full re-run zero delta on every counter (SALVAGE-publish 1801,
publish-new 1573, publish-weak-hold 20, per-corpus simFires 449) - the
choke sits behind !\_simMode so sim cannot reach it (C2's original gate
argument, re-verified empirically instead of assumed).
5-BOX VIEW (the Z2 spec proper): the inventory feed view - item name as
the ONLY translated field, other four boxes static chrome, sprites blank
- is display work in SidePanelWindow and cannot be verified offline.
Deferring to the bulk live session is also the doctrine-safe order:
shrinking the MENU bubble to one field now would omit content from the
feed until a view exists to render the chrome (label over omission).

## 2026-10-29 - offline queue drain: P3/P4/P5-P8 knowledge (ledger-only batch, no code)
PHANTOM SOURCE SOLVED corpus-side (full replay evidence in ROADMAP P3):
the fluent phantom family lives in corpora as the RAW field of live OCR
records over textless map/overworld frames - blocks beneath are
dot-garbage ('．．．' conf 1.0): the rec-beam hallucinating off game
graphics (the 2026-10-27 H-batch root cause, now corpus-anchored:
10-07_204617 loop 1664, 10-08_203005 loops 1782-1798, 10-10_171811
loops 1924-1940). Replay = exactly ONE fire, in the pre-d corpus
(blocks d=0/4167 = H4 structurally open there); every other appearance
killed (menu-or-title-owns x3, blend x2, already-fired x1), modern
d-bearing instance included; 10-23/24/27 captures = 100% d coverage.
Standing recurrence probes: '外国よりうつわ…', '外側に何かようかのう…' -
a d=0 fire on these = report, never tune.
MEASUREMENT TRAPS (all cost real time this batch): (1) corpus JSON
escapes Japanese as \uXXXX - raw-line substring scans over corpus files
MUST json-decode first (two 'absent from every corpus' readings were
void); (2) truth-set probes are whitespace-insensitive but NOT
OCR-fidelity-insensitive - a claimed 'still-miss' needs a manual
context pass (2 of 5 claims were matcher artifacts: 175205_983 fired as
growth-fast-fresh with OCR punctuation the truth lacks; 184638_835's
panel family fires while truth-correct 魔導 never OCRs); (3)
'[catstats] corpus=' headers print at the END of their section; (4)
two corpus gzips are crash-truncated and scanners must skip cleanly
(Snes9x_1.60_20261019_035824 + one Zelda_no_Densetsu tail).
CONFUSIONPAIRS / PROMOTION: ConFoldText is comparison-only (all 11
callers = twin/absorb/history/containment), so pair appends are
low-risk but stay measured-spread-gated - the only multi-game,
non-artifact candidates ((…,．) 232 x3 files, (…,・) 216 x3 files)
merge ZERO extra twins across 3,374 fired texts under C#-parity fold
=> nothing appended (144 candidates reviewed total; the rest =
single-game garble-alignment artifacts or unsafe global swaps like
ホ/ポ, ビ/ピ). PromoteGlobalCorrections counts one FILE = one vote, so
the orphaned PM duplicate file (two ids, known ResolveGameId bug) could
self-promote a single-game pair to _global if an identical raw lands in
both files - not triggered today (PM keys differ across its two files;
_global = 88 pairs all sane, zero hallucinated values). Fold the orphan
merge into the id-normalization fix when it goes.
NAMES: official FFVI English = "Wedge" (every source) + "Biggs" (every
official re-release and JP materials that use English text; 'Vicks' =
1994 Woolsey only) => per the 2026-10-09 rule "manual differs from
Woolsey, manual wins" the pair is Biggs/Wedge - ready to pin when FFVI
names work resumes. Mash memo (memo/ffvi.json) = 9 pairs under provider
'DeepL (unreliable-offline fallback)' incl garble-key junk ('ただから'
-> "Just Because" sitting next to the correct たたかう -> "Fight") and
dialogue leaking into battle-name rows ('またな。' -> "See you later.")
=> policy recommendation: expire to empty (pending go-ahead).

2026-10-30 BULK LIVE SESSION (5 launches; played live; keep-log.armed
sentinel VALIDATED - 5 session banners recovered from app2.log with zero
loss; lesson: taskkill /F finalizes nothing - the Zelda corpus gzip is the
THIRD crash-truncated file (recoverable incrementally: 388 lines incl the
menu fires), harvest/validate corpus BEFORE any forced kill).
THREE DEATH CLASSES, all SILENT (zero error chips across 1.75M log chars):
(1) FFVI leg3 = sidecar HTTP accept-loop death 14:01:21 - WinError 64 inside
asyncio accept_coro ("Task exception was never retrieved" - nobody owns the
listener), OCR POSTs then connection-refused 127.0.0.1:8000 for 5+ min,
transport-hold counter 1->120, process stays alive (pressure sidecar:idle)
so nothing watched it; window handle valid until quit 14:07:11 (the
'window died' was Snes9x closed manually AFTER giving up). Context: GPU
96-100% util, CAT generation 38.1s/20.7s on that leg. => the transport-death
class has NO E-code surface - holds are logged, never surfaced to the feed.
(2) PM leg4 = translation circuit open (OfflineTranslationProvider 30s
timeout x3 while GPU u100% / VRAM 5663/6144MB; health probe failed) ->
'[g1] circuit open' -> LOOP HOLD (83/115 holds, ocr=25) = CAPTURE FREEZES on
translator failure, and the jp-first bubble (スターストーンと魔法の地図...) never
EN-retried - stuck at the pending marker forever. Directive 2026-10-30:
capture must not depend on EN - keep capturing + posting JA-pending while
EN retries in background and late-fills the bubble when it lands.
Capture-continue + pending-retry = approved design, next build (also surfaces
the circuit as a chip - second silent class).
(3) TITLE legs B1/B2 = CheckTitleEpisode.Match() requires HasJapanese(block)
AND pack-FullTitle containment, so latin-logo titles (FFVI 'FINAL FANTASY VI'
logo shot 13:53:25, PM 'Paper Mario' logo) can NEVER produce evidence -
zero [title] episode lines in both legs (not a veto: the detector never
ran). Title spec 2026-10-30: post the TITLE TEXT ONLY - FFVI dragon +
flame effects over the text are irrelevant ('no matter the effect or
business of the title, we just want the text itself'); PM's flashing
start-prompt line under the logo = EXCLUDE ('additional text too complex and
confusing, not reliable - focus purely on the title text'). Latin-title
path = price over captured title frames before any build (the HasJapanese
gate is deliberate - B13/T2 history - do not just delete it).
Z2 5-box v1 LIVE-VERIFIED (screenshot: outline + 5 boxes + item live-switch
ブーメラン->カンテラ + EN strip Boomerang; pack-constant chrome correct). v2
spec (2026-10-30): (1) BOTTLE STATE - corpus shows the びん-selection
fire as ACTION-ONLY rows ('．．．かっくはひっぱる ．．． / よむ はなす' - NO びん row,
NO ペンダント, NO ＥＧＵＩＰＭＥＮＴ; ペンダント-gated detection therefore failed and
it fell through to the generic menu path) -> detect this signature and
render mid+equip as ONE tall box, 1 frame, no animation; every row present
is chrome. (2) EN MIRROR - below the separator duplicate the whole box grid
in EN: live item EN top-right, pack-constant action EN bottom-left ('to
shoulder  to read  to speak' / 'to pull' - canonical forms, NOT the
translator's '...and carry it, pull it...' / 'Reading and speaking'),
'Pendant' mid, EQUIPMENT unchanged. Normal-state corpus confirms EN
row-alignment already carries 'Boomerang'/'Pendant'/'Cantera'.
SESSION OUTCOMES: phantom probes DEAD (外国よりうつわ… = 0 hits; 外側に何かようかのう…
appeared once inside OCR garbage at 14:27:04 and was sent-deduped - never
published; no d=0 fire). DECISION = 1x (さあ、どうする？, 3 rows, no
question-cap); spawn-choice (2 options, no question row) not decision-shaped
= D1 class. B16b NOT met - zero runtime absorb lines (only build/miner
strings). Miscapture evidence (report: 'obvious miscaptures'):
フスターソード = OCR マ->フ misread with EN faithful to the WRONG JA (same
string correct later as マスターソード) = recognition variance, not translation
hallucination - pairs harvested in corpus.

## 2026-11-12 - translation-crash ROOT CAUSE PROVEN + UX wave live-confirmed (ledger catch-up)

TRANSLATION CRASH - CAUSATION, NOT CORRELATION (fix = 25904c6, revert:
revert commit-precheck; full evidence in the commit message):
- Fault: 0xC0000005 in torch_cpu.dll offset 0x8e4a279 (build 0x6a48329e),
  stack from_pretrained -> load_shard_file ->
  _load_state_dict_into_meta_model -> torch.storage.__getitem__, ~2-3s into
  the 4-bit weight load. 11 Windows Event-1000 AVs, ALL at the identical
  offset (Oct 23 x7, Nov 12 x2) = deterministic, not random corruption.
- Trigger: system-wide FREE commit (GlobalMemoryStatusEx ullAvailPageFile;
  the total-avail form is CHARGE - a sign bug in repro v1 burned an hour on
  this) below ~11GB at the instant the load spikes ~6.7GB of commit in 1s.
  diag_cat_load.csv 26 boots: pre-spike free commit separates perfectly -
  3 crashes at 9284/10641/10675MB, 17 clean all >=12215MB, zero overlap
  -> threshold 11500MB (WUNDER_CAT_MIN_FREE_COMMIT_MB).
- EXONERATED with evidence: availPhys (clean Nov-11 boot survived dipping
  to 3462MB mid-load; repro crashed at 8.88GB avail); fullscreen-timing
  (purity repro: pressure held by a SEPARATE process, no game, no display
  change anywhere in the run, byte-identical AV); model shards (untouched
  since Aug 30, clean loads through Nov 11); packages, OS/driver,
  DeepL/network, zombies, batches 4-7.
- Three repros: v1 sign bug -> overshot to total commit exhaustion ->
  clean MemoryError, weights never ran (the exhaustion class is a clean
  MemoryError, NOT this AV - distinct classes); v2 same-process eater ->
  AV; v3 purity separate-process -> AV. All memory auto-released; machine
  recovered (avail ~20GB).
- Fix mirrors the existing VRAM pre-check in _load_cat_stage (same spot,
  same fail-open, same env-override pattern - extended machinery, no
  parallel gate): checked right before from_pretrained; skip -> READY
  cat=disabled-low-commit + reason cat-low-commit + /health ok_states
  whitelist. cat_service.py was untracked production code -> 2001f2e
  tracks it as-is FIRST so the revert contract covers the file.
- Gates: Test A (override 99999 -> skip fires, no lazy re-trigger) PASS;
  Test C (healthy 22761MB -> full load -> ready -> translation
  unreliable=False) PASS; Test B pressure integration THE A/B (eater held
  freeCommit=10257MB avail=6289MB = the exact natural-crash band, real
  production cat_service boots -> skip line, /health status=ok
  cat=disabled-low-commit, /translate blank + reason=cat-low-commit, no
  AV; same state pre-fix = deterministic AV) PASS; catstats A/B vs
  i5_catstats_H PER-CORPUS IDENTICAL (466 common, 0 changed; +1 = new
  corpus Big_Walk_20261112_121913 from the live session, not a change).
  Live: `host-commit check: 12495MB free, proceeding`, no chip.

UX WAVE LIVE-CONFIRMED (live session 15:25:48-15:27:37 + explicit
confirmation of all three remaining checks 2026-11-12):
- commit-precheck: healthy-path line above, zero error chips all session.
- b7 dock-hide/dockvis: True fullscreen (game rect == monitor exactly) ->
  False windowed -> True fullscreen -> False after game close; correct
  throughout, including the 150ms-tick re-checks.
- b4 calib-cover: [calibrate] pass=2 converged=True scale=1.250x1.250
  (ctor was 1.50x1.50 = the stale-144-ghost disease); the calibration
  window was re-dragged to the true screen bottom and the overlay lands
  right = live pass.
- b5 feed-defer: `Settings saved` fires post-move, not mid-drag; no
  mid-drag freeze observed = live pass.
- b6 feed-resize: popped-out feed drag-resized, reflow + persist
  across pop-out/dock = live pass.
- b1 pop-out feed: restored feed position (1569.6,75.2), hotkey
  Ctrl+Shift+D, DETACHED flips - live-used all session.
- Still owed: b2 hdr-detect E9 wording eyeball + HDR-on proof, b3
  capture-swap engage/miss arm - both need an HDR-enabled display (this
  box: DELL G2724D + ASUS VP228 both hdr=on-supported/enabled=0); pending
  an HDR-capable machine.

TWO NEW OBSERVATIONS FROM THAT SESSION - root-caused in code, batches
APPROVED but NOT YET BUILT (recorded as diagnosis only):
1. No taskbar button while popped out: only BottomBarWindow.xaml:6 has
   ShowInTaskbar="True" (title "WunderLanguage"); SidePanelWindow.xaml:5
   is False by design; popout = bars hidden -> the sole taskbar button
   disappears until Dock restores the bars. Proposed batch 8 (revert
   taskbar-feed): toggle the panel's ShowInTaskbar while detached
   (docked state byte-identical).
2. Windowed->popout->fullscreen dance: the docked panel z-pairs DIRECTLY
   ABOVE THE EMULATOR (AppShell.PairGroupAboveEmulator, 150ms tick) - not
   the topmost band - so a fullscreen game wins the z-fight and hides the
   docked panel + its Pop-out button; the detached feed is the only
   topmost-band window (why popout exists at all). The detector already
   exists = b7's dockvis (game-covers-monitor, re-checked every 150ms +
   on bounds change). Proposed batch 9 (revert auto-popout): coverage
   true + docked -> auto-invoke the existing detach path (auto-flag);
   coverage false + auto-popped -> auto-redock; manual pop stays popped,
   manual dock clears the flag. The session log shows the exact workaround:
   15:26:32 windowed -> 15:26:35 DETACHED -> 15:26:37 fullscreen.


2026-11-13 - UX WAVE BATCHES 8/9 LIVE-CONFIRMED + BATCH 10 LAUNCH-
GEOMETRY ROOT CAUSE (three commits, gates green each, catstats A/B
PER-CORPUS IDENTICAL each - 466 common, 0 changed, 0 lost):

BATCH 8 `0da1cf1` taskbar-feed (revert taskbar-feed) - LIVE PASS.
- Fix: SidePanelWindow.SetDetached flips Title="WunderLanguage" FIRST
  (button born labeled) then ShowInTaskbar=true; redock restores
  byte-identical (flag false + empty title) so the window-picker
  empty-title skip contract is unchanged; CloseShouldExit => _detached
  wired into AppShell's existing _sidePanel.Closed handler ->
  Application.Current.Shutdown() when the popped-out feed closes.
- Proven, not assumed: batch-1's raw WS_EX_NOACTIVATE survives WPF's
  ShowInTaskbar hide/show cycle because OnShowInTaskbarChanged reads
  the LIVE ex-style via GetWindowLong and SetTaskbarStatus touches only
  WS_EX_APPWINDOW (Window.cs source), and AppShell already applies the
  raw style before panel SetDetached.
- Gate first run FAILED onlyBitDiffers; diagnosed with a stage trace
  BEFORE touching the assertion: ShowInTaskbar alone moved
  0x8080000 -> 0x80C0000 = EXACTLY WS_EX_APPWINDOW; the stray 0x100
  landed with the ResizeMode.CanResize line (= batch-6's
  WS_EX_WINDOWEDGE) and left with NoResize. Production corroborates:
  batch-1's redock read 0x8080108 on 2026-11-12, before batch 8
  existed. Gate now asserts the exact post-flip state
  pre|APPWINDOW|WINDOWEDGE + an in-gate ResizeMode provenance control.

BATCH 9 `db2ddef` auto-popout (revert auto-popout) - LIVE PASS.
- Live-confirmed: windowed->fullscreen auto-popped within a tick, back to
  windowed auto-redocked ("other than that it looked to work").
- Policy = AutoDetachForCoverage pure fn evaluated ONLY on coverage
  edges; flag = NextAutoFlag (only an AUTO pop claims, every dock
  releases); auto moves persist:false so a transient fullscreen never
  writes FeedDetached. Gate truth table 6/6 + flag table 4/4 +
  sequences S1-S4.

BATCH 10 `154245b` popout-anchor (revert popout-anchor) - OFFLINE
COMPLETE, LIVE OWED (relaunch-straight-into-fullscreen check).
- BUG (reported): game already fullscreen -> start WunderLanguage -> attach
  -> set region -> feed invisible somewhere; only the windowed->fullscreen
  cycle made it appear. Players launch straight into fullscreen, so the
  pop must place itself.
- ROOT CAUSE, proven from the mirrored session log (app2.log 12:35:44,
  full chain):
  1. OnBoundsChanged at Start positioned the DOCKED panel against the
     fullscreen rect: "actual sidePanel rect: (L2557,T-77,...)" =
     right of a monitor-covering game (= DELL/ASUS seam) and the
     fullscreen top-bar position (0 - 80 + 3 shadow comp = -77).
  2. 66 ms later the batch-9 coverage edge fired the auto-pop, which
     INHERITED that anchor: "feed DETACHED at (2045.6,-61.6)" = phys
     (2557,-77) - straddling the seam, top off-screen = "invisible
     somewhere".
  3. The working cycle (12:36:11) popped from a windowed anchor
     (2050,59) over the game - why windowed-first worked.
- Fix = ClampFeedRect (pure full-containment clamp; coverage-aware
  generalization of b4's ClampToVirtualScreen, which stays the
  restore-path guard with its looser 40-DIP grab rule) +
  AnchorFeedOnPop from SetDetached(true): covered -> clamp fully inside
  the game monitor, else into batch-3's raw GetVirtualScreenRect;
  raw USER32 space throughout (TryGetUserRect documented
  same-coordinates as SetWindowPos - no DIP/DWM ambiguity).
- PMv2 DPI-SEAM INSIGHT, PROVEN by the gate's first failure (not
  assumed): clamped with the window at 304px wide, settled readback
  380px wide - raw px write -> move across this box's 125%/100% seam ->
  WPF re-applies its DIP cache at the new DPI -> SIZE changes AFTER the
  clamp. Position top-left survives the dance exactly; size does not.
  AnchorFeedOnPop is therefore a CONVERGENCE LOOP (clamp -> move ->
  Pump(60) -> re-read -> re-clamp, max 3, identity breaks,
  non-convergence logged). Gate log: pass 1 (2557,-77)304x938 ->
  (2256,0), pass 2 (2256,0)380x1173 -> (2180,0), pass 3 contained.
- Gate --popanchor (real HWND, contract-based assertions because the
  DPI dance legitimately moves size): covered repro lands 2180,0 fully
  inside + top-0; uncovered clamps into virtual screen; windowed
  (2050,59) position-identity (live 12:36:11 spot); covered identity;
  pure oversized pin (0,0); pure pull-in (0,414). All ok, exit 0.

Evidence, every batch: build 0 err/17 warn = baseline; gates
popanchor/autopopout/taskbarfeed/dockvis/feedresize/feeddefer/
captureswap/calibcover/hdrtest all exit 0; errortest PASS 7/7 (taskkill
harness - by design it never exits); catstats A/B vs i5_catstats_H
PER-CORPUS IDENTICAL each time (+3rd Big_Walk corpus today = the
12:35 repro session itself, pre-existing on disk).

Live gates owed: batch 10 relaunch check; batches 2/3 HDR proofs (no
HDR on this machine - deferred to an HDR-capable display).

## 2026-11-15 - fullscreen wave + feed-selfmask live-confirmed; leg-4 UX trio root-caused (ledger catch-up)

FULLSCREEN WAVE (Okami legs 3-4; full evidence in each commit message):
- fullscreen-fg `3120ac1`: 4145 focus-hold loops / 0 publishes over 28
  min of play = the FOCUS GATE, not OCR, was the leg-2 blocker: PCSX2
  F11 renders in a NEW top-level HWND of the same process while the
  attached MAIN window hides, so fg==attached can never match. The
  predicate moved to WindowCapture.FocusAllowed with the fullscreen
  signature (attached NOT visible + foreground in the attached
  process); visible-attached stays first so a windowed same-process
  dialog (settings over game list) still holds - occlusion skips
  same-process windows, so this predicate is the only catcher.
- fs-capture `0e894cc`: stale-rect capture proven - slice anchored at
  (529,320)-(1831,1066) while live dialogue ink sat at y=1152-1200,
  0/13 rows inside the picture (slice_now.png = cutscene artwork).
  Fix direction, now the standing design principle: DERIVE EVERYTHING
  FROM LIVE SCREEN STATE EACH LOOP - re-resolve the capture target
  from USER32 every loop (largest visible top-level window of the
  attached process; largest not foreground, so a dialog over the game
  can never become the surface), read that window's OWN rect whole in
  physical pixels (any aspect/resolution/dialog position/monitor),
  process-derived so a dead/recreated HWND reacquires next loop, frame
  hash drops on target transitions.
- fs-coverage `b21db62`: coverage read the same hidden stale rect ->
  GameCoversMonitor false for the WHOLE F11 session (zero dockvis/
  auto-popout lines all leg) -> the coverage edge never fired, and the
  docked bars + feed stayed z-paired above the hidden main = BEHIND
  the fullscreen game (z probe: bars idx 36, game idx 30). Fix =
  CoverageWindowFor, the single resolver for "the surface SHOWING the
  game right now", consumed by RefreshDockAffordance + the pop anchor
  (and, from today, RefreshFeedOpacity). Live-confirmed leg 3.
- feed-selfmask `2be72c8`: the whole-frame win created a NEW failure
  class - our own popped-out feed inside the frame, OCR reading its
  history UI as dialogue (leg-3 garbage: fullwidth suspect-holds,
  stableCount starved 1-2, rec p50 394ms -> 4877ms by 13 crops/frame).
  Root fix = MaskOwnUi black-fills same-process windows out of the
  bitmap BEFORE any metric or OCR - pixel masking, not a block filter,
  because the sidecar merges rawText from the same pixels (a filter
  would leave candidates dirty while the feed stayed clean). Leg-4
  proof: 370 mask lines, 0 Macebook, stableCount 27, loop p50
  ~5000ms -> 45-48ms (~10x), suspect-hold holds real JP (頭突き/
  ジャンプ), 367 OCR results / 39 publishes, autonomous pop->dock, 0
  exceptions. The 69 leg-4 losses are all starved sc=1/2 singletons
  (decode-disagree 14, already-fired 15, menu-or-title 14, salvage 12,
  continuation 5, junk 4) - pre-training, deliberately untouched.
- Env-only gate fixes (zero product code): case7-env-tolerant
  `560e8e4` (fscapture case-7 tray pick made Z-order-tolerant for a
  fullscreen occluder above the taskbar), captureswap-topmost
  `96596ac` (raw-BitBlt test window enforces its own on-screen
  precondition).

LEG-4 UX TRIO (user's two observations, both root-caused with
evidence; commit messages carry the full chains):
- opacity-live `ecc4d8f`: the log line IS the proof - `popout: feed
  opacity -> 1 (overlaps game=False)` at 16:30:28 while the game
  stayed fullscreen all leg. RefreshFeedOpacity intersected the RAW
  attached HWND (hidden/stale in fullscreen) so intersection answered
  "no overlap" and the feed sat solid over the game. Same resolver
  class as fs-coverage: read CoverageWindowFor; windowed path
  byte-identical (resolver returns the handle unchanged).
- opacity-release `15fa964`: the position refresh runs on a 250ms
  LocationChanged throttle, and DragMove blocks until button-up - so
  the final drop position can be missed entirely (user report: "if I
  move the popout it still gets stuck in solid mode"). Fix: DragEnded
  event raised in the finally after DragMove (fires exactly once per
  finished drag) -> AppShell refreshes opacity UNSthrottled at the
  true drop -> feed fades back to resting 0.75 over the game.
- edge-resize `525c991`: user report "we can't currently resize the
  popout". feed-resize (b6aa8a1) already shipped CanResize + size
  persistence, but there was ZERO hit-test machinery in the codebase.
  Empirical gate FIRST (production styles + real injected input):
  pre-fix edge drag ours=True thick=True layered=True dwmInset=0 yet
  dw=0 - a WindowStyle=None WPF window answers WM_NCHITTEST itself
  (HTCLIENT), so the native WS_THICKFRAME sizing border can never
  engage; WM_NCLBUTTONDOWN passes through to DefWindowProc fine, so
  an NCHITTEST-only fix sufficed. Post-fix A/B: same drag dw=-40
  exact. Hook answers the native HT codes via pure EdgeHitTest (corner
  beats its two edges and moves BOTH axes; sides one axis; interior
  passes through to WPF; 7px band at window DPI; DETACHED only -
  docked size stays owned by OnBoundsChanged). Gate adds a 12-point
  table + three real drags: bottom-right corner dW=dH=-30 uniform,
  top-right corner uniform, side clamp to MinWidth 340 exact with
  dH=0 (the user's "corner = uniform, sides from 1 side" contract).
  ENVIRONMENT FINDINGS (log-only, never asserted): (a) this box
  intermittently refuses WS_EX_TOPMOST - SetWindowPos reports
  ok=True lastErr=0 while the bit stays unset (observed green ->
  red -> green across identical runs), so the gate owns its
  on-screen precondition by GEOMETRY (second-monitor park + readback
  loop, HWND_TOP push) + WindowFromPoint proof AT THE POINT, never a
  style bit; (b) AllowsTransparency + the root Border's CornerRadius=8
  leave the outer arc pixels fully transparent, and Windows passes
  clicks on transparent pixels through to the window below - ALPHA
  BEATS Z-ORDER (proven: ours=False at (Right-2,Bottom-2) with
  topmostNow=True while center and side points resolve to us) - so
  corner test points sit 3px inside: opaque AND within the band,
  exactly where a real user's cursor lands. Revert-phrase compile
  check run for edge-resize (revert -> 0 errors -> restore).
HARNESS NOTES: --errortest never exits by design (the dispatch comment
  says taskkill; sequence completes in ~16s, then the process sits) -
  the runner must kill it ~20s after start and judge by the dumped
  PNGs + log lines, not by exit code. Two gate runs in parallel trip
  the single-instance guard ("already running - two copies would fight
  the GPU"); dismissing that popup only makes the EXTRA copy back off
  (exit 1) - gates run strictly one at a time. Log rotation is
  per-startup with a 3-file window: mid-suite runs lose their lines -
  trust exit codes, re-run standalone for detail.

2026-11-16 - CATHERINE LEG 1 (5 report items, all root-caused) +
TWO FIXES (loop-survive `28fe8c2`, punct-1to1 `62f71aa`, both gated
red->green, both revert-phrase compile-checked, pushed):
- Session: app.log 17:28:31-17:46:48, 11891 lines; 817 loops / 726
  OCR / 41 skipped / 50 holds / 59 jp-first publishes / jarate 72% /
  0 exceptions; detmean 81ms recmean 299ms, loop p50 43-45ms, OCR
  p50 471-799ms, publish p50 605-659ms.
- #1 ALT-TAB DEATH - the loop, not focus. Evidence chain:
  `[17:43:44.762] suppressed scroll-composite` -> IsUnterminatedComposite
  L5357 -> old `return true` L2590 -> caller L3596 `if (...) return;`
  exits RunLoopAsync PERMANENTLY (fire-and-forget L1392, no
  supervisor; the return even skipped the "CaptureController loop
  exited" L3661 log, hiding the death). Loop frozen at 817 for 3 min
  while the game kept playing (troubleshoot PNGs 17:44:06 / 17:45:48:
  game rendering, feed stuck). Focus handling itself PROVEN WORKING
  (17:35:27 alt-tab -> hold -> refocus catch-up -> resumed). History:
  kill predates m7c, introduced `856cacc` 2026-09-19. Sole producer
  verified (L2590 the only `return true` in the observation step;
  enclosing-loops script: `break` targets the main `while` L2924).
- FIX A `28fe8c2` (revert: revert loop-survive): suppression returns
  `false` (skips ONE publish; R2 hold unchanged, next loops
  re-evaluate), caller `return;` -> `break;` (any future exit reaches
  the exited log). Gate BUILT FIRST: SimReplay loopExitSignals counter
  + LOOP-EXIT-SIGNAL log + LOOP-SURVIVE-FAIL verdict -> rc=1. RED =
  killer corpus `..._174323` (loops 801-817) signaled at loop 817 -
  the exact live death loop; control corpus 173700 rc=0 (kill class
  rare, matches live 1/817). GREEN = killer rc=0 with suppression
  still logged, control identical metrics (simFires=4, overlap=4);
  re-verified green after batch B.
- #2 PUNCTUATION - transform proven AND linked to #1:
  NormalizePunctForStability L1241 `・`/`＂`/`"`->`…`, L1253
  `．`/`.`->`…`, L1246 mid-`!!`->`…`, L1264 `…+！`->`…`; 0 published
  lines carried `＂` (raw `こんな＂怖い噂＂をご存知？` -> published
  `こんな…怖い噂…`). THE KILLER LINK: raw
  `Ｙａｕｂａ．ｃｏｍｅｎｄａｉｎｏｎｅｃｔｏｐｙ`'s `．`->`…` forge
  FABRICATED the mid-string `…` that IsUnterminatedComposite saw and
  that killed loop 817 - raw byte-stable across loops 815-817.
- FIX B `62f71aa` (revert: revert punct-1to1; gate: revert
  punct-1to1-gate): remove ALL cross-character substitutions; KEEP
  same-char repairs (end-doubled `！！`->`！` = OCR doubling of a true
  single; `…`-run collapses), pack-gated bracket strip, trailing
  numbers, spaced-Latin join. Data scope (Catherine 700 OCR lines):
  `・` 17 / `＂` 78 / `．` 63 all fired 100%; ASCII `"`/`.` raw `…！`
  mid-`!!` firings 0; raw never emits `…` (reads `．`); 0 pure-punct
  rows in 2094 mined corrections (7 files) - mined data can't undo
  the batch. Detector forge-parity: terminal set +`．`/`.`; mid-scan =
  min-position over `{'…','・','＂','"','．','.'}` + adjacent `!!`
  run with p>0 && p<len-1, then `。` >=0 - byte-identical detection
  vs pre-B (position-0 blocker quirk mirrored; FFVI loop-804 leading
  `・` trip-new exposed the order-0 asymmetry that the rewrite fixed).
- Gate B (ReplayChecker Trip() + trip-equality): rc = tripNew +
  tripLostGenuine; rawGenuine = raw has `…。．.` else loss is
  fabricated-`…` relief. Baseline: Zelda/Catherine rc=0; FFVI rc=1
  trip-lost={426,1805} (pre-existing recorded-era bracket drift) +
  relief=1. RED after B1: killer lost=3, Zelda +1, FFVI 11/11/8
  (Zelda mined 0->706 = pure-punct now==raw, expected). FINAL:
  FFVI IDENTICAL to baseline (lost={426,1805}, relief=1, new=0);
  Zelda/killer/Catherine rc=0, all trip counters 0.
- 1:1 PROOF: 552 drift lines across 4 captured logs
  (gate/{zelda,ffvi,cat173214,cat173237}_postB.log) = 0 violations
  (no output punct raw never had); money lines now==raw byte-identical
  (`これからで、皆さんはこんな＂怖い噂＂をご存知？` loops 190-192
  file ..._173214; `今宵、ご紹介する＂キャサリン＂は異色の＂恋愛ホラー＂作品。`
  loops 205-208 file ..._173237) - both sit in the mined bucket
  (now==raw = 1:1 by definition).
- #3 four hallucination candidates (log-only): この世は１つの部員に
  すぎぬ… 17:31:23 / ゴールデさん、こんばんか… 17:32:19 / テレビの施末は
  ホレヒの前… 17:33:21 (self-corrected 2s) / ローグウォーン遊、岐川劇場
  17:35:53. #4 menu finding (EN options + black JP explanation boxes)
  deferred until after all onboarding. #5 latency: jp->EN bimodal
  ~60s (pending-EN retry pump) vs 0.4-0.8s fast path - tune later.
- UX live on leg 1: [feed-selfmask] CONFIRMED, 0.75 opacity CONFIRMED;
  drag-release fade + edge/corner resize NOT EXERCISED (owed to KH3D
  leg 1). CAT translation disabled confirmed (`CAT stage failed` +
  DLL ImportError; `/v1/models 404` spam) - release-build queue.
- Revert-phrase compile checks: `revert loop-survive` reverse-edits
  -> 0 errors; `revert punct-1to1` (checkout 28fe8c2 file) -> 0
  errors; restore to HEAD -> final build green + sanity gates
  (--simreplay rc=0 suppression fires; --replay rc=0 trip 0/0/0).

2026-11-23 - fullscreen z-order root cause + fix chain (fs-nudge)

- ROOT CAUSE CHAIN: OpenGL fullscreen window sized EXACTLY to its monitor
  -> DWM/Windows bypasses composition for that window (Qt-documented,
  doc.qt.io/qt-6.11/windows-issues.html; Qt's own fix = WS_BORDER) ->
  other top-level windows physically cannot be composited above it ->
  feed (z-verified topmost, TM=True) invisible over the game. Proven
  live: notepad behind the z-verified fullscreen game; 1px off-screen
  nudge -> composition resumes -> notepad + feed visible instantly. Not
  MPO (registry test negative; values still pending revert-mpo.bat, but
  EXONERATED for G7 below); Vulkan composes (user notepad test);
  DirectX untested (Yakuza 0 when onboarded).
- FIX = persistent 1px off-screen nudge: window (mon.Left-1, mon.Top)
  size (W+1, H) -> size != monitor (breaks the bypass trigger) while the
  extra pixel hangs in empty space (monitor fully covered, zero
  drawn-pixel change, game crops exactly its outermost 1px off-screen -
  the user-approved invisible crop). Applied on the coverage edge,
  re-asserted on DRIFT by the existing 150ms z-order tick (the emulator
  re-asserts exact fullscreen geometry on focus return - PROVEN by probe
  win= 0,0,2560x1440 after alt-tab - so a one-shot nudge always dies),
  released on coverage clear only if the rect is still ours (the game's
  own windowed move is never stomped). Multi-monitor: EnumDisplayMonitors
  adjacency, first free strip edge L/T/R/B, all-abutting fallback =
  spill left 1px. Revert: revert fs-nudge. Commit b69624d.
- GATE EVIDENCE: G1-G10 ALL PASS + captureswap x5 green (dup=ok,
  madAC=0.0, madAB~5.9) with azahar windowed. G7 red-while-azahar-
  fullscreen proven environmental by stash (baseline fails IDENTICALLY)
  - camera C = DXGI duplication returns ACCESS_LOST on acquire during GL
  fullscreen: the controlled version of the dup=timeout/access-lost
  flapping already seen in probe logs during fullscreen (track-B bypass
  signal, now with a toggle test: windowed=ok x5 / fullscreen=access-lost
  x3).
- LIVE EVIDENCE: consistency contract met - feed visible over azahar GL
  fullscreen through attach, alt-tab round trip, F11 out/in, and a fresh
  app relaunch while fullscreen; one in-fullscreen post attempt observed
  by the user (camera/OCR path alive during fullscreen = KH3D final-leg
  territory). User confirmed: "finally it works".

2026-12-02 - KH3D LEG 5 (live 2026-12-01): title/decision SILENT-DEATH
root cause proven + 3 fixes, all verification green; KH3D ONBOARDED

- SYMPTOM (live): KH3D title screen, slide-pad popup and game-mode
  popup all OCR'd correctly (rows in log) but NOTHING published - no
  title card, no decision box, no error. Telephone-variant frames
  (loops 82-92) published plain dialogue with decHit=false. Same story
  legs 1-4. Pixel truth re-confirmed from pub_08_89_pageturn.png: game
  draws `いや やっぱり記憶は消えてなかったのか？` (halfwidth space, no 、;
  やっぱり = や+っ+ぱ+り, ぱ=U+3071); OCR's 遠慮 was a consistent slot
  misread, not the game's text.
- ROOT CAUSE CHAIN (proven end-to-end): Battleframe.Classify
  party-status arm L43 `topJa>=1 && bottomJa>=1` - NO width floor -
  fires on title frames (cls=2) -> party status TRUE -> L7654 `continue`
  drops every IsPartyStatusBlock description block out of line-building
  -> the declared-decision path (DescriptionDecision / khTitleMenu /
  PopupSlidePad / PopupGameMode) never sees its description -> declared
  match impossible -> decHit=false -> title CARD dies (khTitleMenu
  requires isDecision) AND the DECISION box dies with it, silently.
  Alternatives eliminated with evidence: (A) add a width floor to
  Classify - FFVI has 7 REAL top-JA hits at width <0.35, would break its
  first-battle detection; (C) exempt the drop only when !isDecision -
  disables FFVI's first-battle party-status drop (the drop exists for
  that frame class). (D) chosen: exempt only what the declared path
  itself would consume.
- FIX 1 (Option D) `revert party-drop-declared` - CaptureController
  L7654: `if (battleFrame && IsPartyStatusBlock(b.Text) &&
  !IsDeclaredDescriptionBlock(b.Text)) continue;` + helper L6981. The
  helper mirrors the declared-path test EXACTLY (pack OcrFixups ->
  NormalizePunct -> DescFold containment; gates Options>=2,
  Descriptions>=1, fold>=6) - the exemption cannot fire on a block the
  declared path would not have consumed, so FFVI's non-declared
  party-status drop behavior is unchanged. DescFold (L5438) strips ALL
  punctuation (keeps digits/latin/kana/CJK), so declared
  `このゲームは、拡張…` (with 、) fold-matches fixed row
  `このゲームは拡張…` (no 、) - string-level proof that slidepad/mode/title
  declared matches survive fixup variance.
- FIX 2 `revert dec-probe` (observability extension, log-only, 13
  uses): decProbe armed at L7611 by ？ OR any IsDeclaredDescriptionBlock
  block; `rows=` logged at its ORIGINAL site inside
  TryBuildDecisionRows (L7062-7077) + probe re-armed there for declared
  candidates - a declared candidate's gate state is visible even when
  TryBuildDecision returns false, which WAS the leg-5 blind spot (sim3
  logged nothing because the probe was ？-only). Edit-4 structure
  restored: dIdx back inside `if (ddLayouts.Count > 0)`.
- FIX 3 `revert kh-popups` - Kh3dPack.OcrFixups, 28 rows L215-269,
  audited 0 problems (31 rows total, 22/22 from-keys in corpus,
  idempotent, no latin): 10 title rows, 2 mode, 3 slidepad, 7 記憶-line
  slot rows (tail LAST so the corrupted row heals first) + the corrupted
  row repaired PROGRAMMATICALLY from corpus ground truth
  (`おまeme構が戻った` family -> `おまえ 記憶が戻った`, byte-exact cps
  304A 307E 3048 7D50 69CB - never typed by hand). The bare latin `eme`
  row was DROPPED: zero latin-eme forms exist anywhere (sweep/live/sim
  hits=0) = 1-frame transcription artifact. Typing-hazard lessons
  recorded: the え+結 boundary serializes as latin `eme` - never type
  these strings, rebuild from corpus ground truth with python file
  output; chr()-built canonicals must be checked against pack bytes
  (ぱ=U+3071 - an analyzer canon_slot omitting ぱ caused a false FAIL);
  PowerShell pipes mangle CJK (file output only), inline python -c with
  CJK breaks.
- SIM4 ADJUDICATION (documented delta, NOT a regression): dup-sig
  22 -> 49. Cause = fix 1 lets title/mode frames BUILD the declared
  decision (veto-bypass=declared + decHit=True) so repeat frames now
  REACH the signature check and PARK as dups (sim3 logged nothing -
  probe was ？-only). Mints 5/5, fills 5/5, publish-new 2, salvage 2,
  TITLE 1 all at parity -> zero publishes lost. an_sim4 expectation
  changed to `dup-sig >= sim3` with rationale comment - same
  documented-delta pattern as `declared-parked` 12->10.
- VERIFICATION (all green): (1) rowfix wrote OK + rowaudit 0 problems;
  (2) proof_fixups ALL GREEN (mirror rows in pack order, derived
  FR_KEKKOU/FR_DENWA/TO_OMAE from pack with cps asserts, 17 new CASES,
  3 TWIN groups, DECL-from-pack fold-proof section) + proof_lint 0 +
  proof_slotchk 0; (3) build 0 errors, exactly 17
  CS8604/8601/8600 warnings; (4) gate suite SUITE RESULT: ALL PASS
  (G3 FFVI, G4-G6 Catherine, killer cmp=identical; KH3D G1/G2 rc-clean
  - no re-baseline needed); (5) sim4 + an_sim4 ALL GREEN; (6) leg-5
  sim 0 problems - publish TITLE loop 18/19 (kh3d title-menu card),
  3x publish DECISION (title `ゲームを最初からプレイします | ▸ ニューゲーム | ロード`;
  slidepad whole-block `…使いますか？ | はい | いいえ` with no sidecar
  sublines - sim/live parity achieved; mode 5-line w/ header
  `▸ スタンダードモード`), question-cap-40: 0, veto-bypass=declared x35 /
  decHit=True x35, loop 19/26 rows+decHit (26 park as dup), loop 56
  revisit `update -> 3 lines` (update-in-place contract), all new-row
  fixups fire in-corpus (サーム x61, フレイ x14, セップ x12, 乾が弱く x20,
  たのし、のる x28, ３０歳 x6, ３７歳 x2, スラベルトル x8, 自然は x8,
  構が戻った x4, お実家 x4), convergence omae x12 / slot x8, 0 ERRORs;
  (7) CAT EN proofs 5/5 - slot line -> "No, after all, the memories
  didn't disappear, did they?", `おまえ 記憶が戻ったのか？` -> "Did you
  remember?", title/slidepad/mode descs all sane (sidecar stopped
  after); (8) analyzer-bug fixes stayed in the harness, not product -
  probe lines log BEFORE the OCR-result marker (window must look +/-30
  lines around `[loop N]`), canon_slot must include ぱ, REQUIRED vs
  INFO fixup marks not conflated.
- Evidence: snapshot `app_log_kh3d_liveleg5_20261201_125553.log`
  (session end, before gates), corpus 145 entries, dumps pub_00-11,
  0 ERRORs. KH3D ONBOARDED (user pre-approved). Standing deferrals:
  previously-onboarded popup re-checks -> pre-playtest week; resize-lag
  residual, menu-finding (#4), beam-ranking, dictionary rescoring,
  crop-collage batching NOT NOW.

## 2026-12-02 - CAT startup root cause FIXED (offline batch, user out at work; 3 batches, all green, live-owed noted)

- ROOT CAUSE (proven from recorded logs): the 2026-11-25 17:29 chain -
  free host commit was already exhausted when the CAT loader reached
  `from transformers import`, which died mid-native-call ("error return
  without exception set"); the spike then broke uvicorn's own `import
  httptools` (DLL "Not enough memory resources are available") and the
  whole CAT process died; the host restarted it and attempt 2 hit the
  2026-11-12 pre-weights commit check clean (3748MB < 11500MB ->
  disabled-low-commit). Two structural gaps made it fatal instead of
  transient: (1) the pre-check ran AFTER the imports - too late, the
  imports themselves are load; (2) no retry existed - python's one-shot
  `_cat_load_started` latch + terminal-state handling in
  `_ensure_cat_async` never re-arm, and cat_service._boot loads
  synchronously before serving (quiet-load conviction 2026-10-17) so an
  in-process reload was never an option. Machine was already tight
  before the crash (16:39 run skipped at 6646MB < 11500MB).
- BATCH A `revert cat-preimport` (ocr-service/main.py, _load_cat_stage):
  hoisted the GlobalMemoryStatusEx commit check above the transformers
  import (cuda-only, same WUNDER_CAT_MIN_FREE_COMMIT_MB threshold
  default 11500, same (total-avail) form, fail-open; pre-weights check
  kept). Low commit now skips cleanly BEFORE the import.
- BATCH B `revert cat-retry` (SidecarProcessManager.cs +
  MemoryPressure.cs): when the cat-role watcher observes
  `disabled-low-commit`, arm a commit-free watcher (5s poll via new
  MemoryPressure.FreeCommitMb - same GlobalMemoryStatusEx number python
  compares, same env threshold) and when free >= threshold kill the CAT
  tree via TryRestartForCommitFree (mirrors TryRestartDeaf: guards then
  kill) so the EXISTING OnTreeDied path owns forensics + restart budget
  + terminal E2. Bound = existing budget (3/session, CAT backoff
  10s/60s/240s); budget spent = log once and leave the healthy fallback
  serving (never kill into terminal). Guards: stop / restarting / live
  PID / budget - deliberately NOT `_serviceReady` (cat's fresh-spawn
  path never sets it; only WaitForHealthyAsync does and cat skips that
  path - proven by code read, spawn returns before the health wait).
- BATCH C `revert v1models-filter` (ShouldLogSidecarLine, beside the
  GET /health line): drop `GET /v1/models` access lines. Poller proved
  end-to-end: OpenCode Desktop background service (`opencode-cli.exe
  serve --service`, PID 24008, UA opencode/latest/2.2.5/cli)
  health-gates on GET /health 200 then probes GET /v1/models every
  ~30s; the sidecar correctly 404s (it is not an LLM server) but the
  relay passed the line every 30s - 1195 hits in app2.log by 2026-12-01
  12:51. Caught live: dummy listeners on 8000/8001 (2s stall) + netstat
  peer sampler -> pid 24008; why /health never appeared in logs: it
  has been deliberately filtered all along - same chatter class.
- PROOFS (all live, offline): (1) skip path - manual sidecar with
  WUNDER_CAT_MIN_FREE_COMMIT_MB=999999: "skipped (pre-import): only
  19766MB ... need 999999MB", NO tokenizer-loading line above it,
  /health {"cat":"disabled-low-commit"}; (2) happy path - normal
  sidecar: "pre-import commit check: 19804MB free, proceeding" ->
  import -> tokenizer -> pre-weights 19131MB -> "ready on cuda" in 20s,
  EN 5/5; (3) squeeze end-to-end through the HOST (T=15134MB, 7000MB
  VirtualAlloc commit held): spawn -> "skipped (pre-import): only
  9571MB" relayed -> stage=cat-disabled-low-commit -> "[cat-retry]
  armed (free=9828MB min=15134MB budget 0/3)" -> squeeze killed ->
  1s later "[cat-retry] host commit freed (16848MB >= 15134MB)" ->
  "commit-free retry: pid=27568 ... killing tree (budget 0/3)" ->
  existing OnTreeDied "translator death: retrying WITH translator" ->
  restart attempt=1 -> new process "pre-import commit check: 16890MB
  free, proceeding" -> "ready on cuda" -> stage=cat-ready ms=14172
  (29s release-to-ready); EN 5/5 against the recovered sidecar; (4)
  filter - 0 GET /v1/models lines relayed since the new-binary launch
  while netstat shows opencode-cli polling :8000 at exact 30s cadence
  (13:52:39 / 13:53:09); the 5 EN POSTs still relayed (POSTs stay); the
  one GET /health line in the snapshot sits INSIDE the death-forensics
  dump (raw _recentOutput ring, unfiltered by design).
- REVERT CHECKS (all 3 phrases): cat-preimport - block removed ->
  py_compile OK -> restore byte-identical (sha BCEDC0ABD10E5212);
  v1models-filter - line removed -> build 0/17 -> restore
  byte-identical (sha 26BB1A7B613A318E); cat-retry - all 3 pieces
  removed (call site + 2 methods + FreeCommitMb) -> build 0/17 ->
  restore byte-identical (shas match).
- VERIFICATION (green): py_compile OK; build 0 errors / exactly 17
  CS8604/8601/8600 warnings (forced -t:Rebuild on final bytes); gate
  suite SUITE RESULT: ALL PASS (G1-G10, probe exceptions 0, wgc 0).
- EVIDENCE: snapshot `app_log_catfix_offline_20261202_135432.log`
  (17KB, taken at session end before gates: 0 v1/models lines, 2
  cat-retry lines). Stale-binary footnote: the first squeeze run
  accidentally launched bin\Debug\net8.0-windows\ (apphost+dll dated
  2026-11-20, pre-dates the wgc-cam-d TFM) - old code ran and showed
  terminal-skip + unfiltered spam (useful "before" contrast); correct
  output is net8.0-windows10.0.22621.0 (all 3 new strings verified in
  the DLL by UTF-16 scan) and every proof was re-run there.
- LIVE-OWED: real-leg EN confirmation rides P4G leg 1 (offline EN
  5/5 proven now); budget-give-up branch (`_restarts >= 3` -> leave
  serving) code-reviewed only, not live-exercised (same expression as
  OnTreeDied's proven terminal check).

## 2026-12-02 - Persona 5 pack skeleton (offline batch; structure only, content owed to the leg-1 corpus)

- AMENDED same-day 2026-12-02: onboarding target switched to Persona 4
  Golden (user owns P4G on Steam - no P5 purchase for testing); the
  pack retargeted Persona5 -> Persona4 and `revert p4-skeleton`
  supersedes `revert p5-skeleton`. What shipped and the proofs below
  stay as run (persona5-routed equivalence numbers); the retarget's
  re-proofs are in the plan-change entry at the tail. LIVE-OWED lines
  below now mean the P4G leg 1.
- WHAT SHIPPED: new pack file
  src/WunderLanguage.Host/Packs/Persona5/Persona5Pack.cs + routing in
  PackRegistry (Persona5GameId const + Resolve branch) + SimReplay
  filename mirror. ONE revert phrase for the batch:
  `revert p5-skeleton` (delete the file + the const and Resolve branch
  + the SimReplay branch).
- DESIGN: structural template = Kh3dPack (newest complete pack: static
  class carrying the data + sealed *PackInstance : IPack delegating to
  it); content = UniversalPack neutral baseline mirrored member for
  member. Catherine has no pack file (its leg 1 was forensics-only), so
  KH3D is the reference. Every content-bearing member is empty;
  IsMenuHeaderRow delegates to UniversalPack.IsMenuHeaderRow (the same
  delegation Kh3d uses); DescriptionDecision => null and
  DescriptionDecisions is deliberately NOT overridden (the IPack default
  derives an empty list from null - the exact single path
  UniversalPackInstance flows through); calibration doubles neutral
  0/0/1.0/1.0; TryInventoryLayout returns false; TitleLogoUnreadable
  false; empty TitleMap/LatinTitleForms so no title card can fire.
  ScoreContent untouched - no persona5 votes until declared content
  exists (fingerprinting stays evidence-only).
- WIRING SURVEY (before writing): the ONLY live seam is
  SetSession(_gameId) -> Resolve (CaptureController L1072/L1498);
  GameId string branches exist only for FFVI battle + Zelda title
  special-cases (content-driven - none owed to a skeleton); no
  settings-side pack enumeration exists; IsKnown has no callers. So the
  batch is exactly: file + const + Resolve branch + SimReplay branch.
- ROUTING TOKEN - micro-decision recorded: ship the separator-folded
  PERSONA5 token NOW rather than waiting for leg 1's window-title
  measurement. Rationale: the pack mirrors universal exactly, so the
  branch is behavior-neutral BOTH ways - a token miss at leg 1 falls to
  universal (identical behavior, zero cost) and a hit costs nothing
  today; leg 1 measures the real native-PC window title and the line
  adjusts if it differs. Standing rule intact: the routing key is the
  only thing shipped - NO declared content from guesses/web images;
  title-match/fixups/layouts fill from the leg-1 corpus.
- PROOF - behavioral equivalence on real corpus (not just
  "gates did not notice"): copied the KH3D gate corpus to a
  PERSONA5-named file (no KINGDOM_HEARTS token, so the kh3d branch
  cannot claim it) and ran --simreplay twice on the SAME bytes -
  auto-route (filename -> pack=persona5) and forced
  (second arg "universal" -> pack=universal). done/exit lines
  byte-identical with only the pack= field masked:
  fed=36 wt=36/36 blocks=31/36 dims=2534x1219(banked) simFires=5
  recordedFires=4 fireOverlap=4, rc=0 both. Proves (a) the skeleton
  processes a real corpus exactly like the unknown-game path, (b) the
  Resolve/SimReplay routing fires end-to-end.
- VERIFICATION (green): build 0 errors / exactly 17 warnings; gate
  suite SUITE RESULT: ALL PASS (G1 pack=kh3d, G2 pack=universal, G3-G6
  cmp=identical, G7 probe exceptions 0, G8/G9 green, G10 wgc 0 +
  probe D present - both new branches non-interfering); revert check
  for `revert p5-skeleton` - all three pieces removed in one pass ->
  build 0/17 -> restore byte-identical (shas Persona5Pack
  9C6D1AC3DAA88C43 / PackRegistry BF99F303B71EEDE0 / SimReplay
  64070AA22358E8AD) -> final -t:Rebuild on the restored bytes 0/17,
  PERSONA5 + persona5 string literals verified in the output DLL by
  UTF-16 scan (type names live in metadata #Strings as UTF-8, so their
  absence in that scan is expected, not a miss).
- EVIDENCE: snapshot `app_log_p5skeleton_20261202_141911.log` (14.5KB,
  taken before the gate run per the session-end log-preservation rule;
  carries both equivalence runs' simreplay done lines).
- LIVE-OWED (everything rides P4G leg 1): content fill - title card,
  OCR/display fixups, declared layouts, glossaries - from the leg-1
  corpus; window-title token confirmation (adjust the PERSONA4 line if
  the real title differs); and the leg itself is the fleet's FIRST
  modern-fullscreen/DirectX capture-path test (native PC, never an
  emulator - user correction 2026-11-30 stands).

## 2026-12-02 - popout lag forensics (offline, report-only - no code shipped)

- WHAT: investigated the standing "popout set-region/move/resize lag"
  report (filed 2026-11-23, listed as "not yet investigated") from the
  recorded logs - app2.log carries 1668 ui-hitch probe lines, of which
  1468 parse cleanly. Analysis only; no fix needed for the reported
  symptom (see headline), one new report-only lead recorded.
- HEADLINE: THE REPORT WAS ALREADY ROOT-CAUSED AND FIXED two days
  after filing. `revert loop-offthread` (shipped 2026-11-25) - the
  CaptureController comment at L1502-1516 quotes the report almost
  verbatim ("the repeated hitch felt when moving/resizing the feed and
  when setting a region"): the capture loop ran on the UI thread
  (tid=1) in 96-509ms synchronous chunks, so every capture batch
  stalled any drag. Post-fix contexts show loop-start on tid=11..17,
  never tid=1. The ui-hitch probe (AppShell L243-270, 16ms tripwire,
  >=40ms logged with fg/popup/detached/covers context, cap 200) shipped
  the same day IN RESPONSE to the report - so the reported session has
  no telemetry, but every session since does. That is why the census
  starts 2026-11-25.
- CENSUS: 1468 hitches, ALL tid=1 (probe watches only the UI thread);
  gap p50=43ms p90=99ms p99=355ms max=4096ms; 922/1468 with
  detached=true. Per-date count / >=100ms / max: 11-25 823/87/4096,
  11-26 76/7/289, 11-27 33/5/338, 11-28 154/14/438, 11-29 63/6/434,
  11-30 287/21/683, 12-01 32/6/406. The 4096ms ceiling sits on
  11-25 = the loop-offthread fix-development day; post-fix max is
  683ms.
- CORRELATION (+/-3s, same date; hitch attributable to nearest activity
  line): popout 592 events -> 186 with a >=100ms hitch nearby; bounds
  569 -> 68; dockvis 82 -> 21; fsnudge 33 -> 21; region-set 2 -> 2
  (max 819ms). Correlation is strong but NOT causal on its own, so
  every post-fix hitch >=150ms was read in full context.
- VERDICT - four stall classes, none a user drag: (1) STARTUP RESTORE
  STORM: "popout: restored feed position" -> hotkey registration ->
  ForceTopmost (PostRestoreBurst) x~10 -> "[calibrate] overlay
  coverage", 100-683ms (the 11-30 671ms example sits entirely inside
  this burst); (2) AUTO-POPOUT/DOCK COVERAGE TRANSITION: hitch lands
  ~30ms after "auto-popout: coverage edge -> feed POPPED OUT" - anchor
  pass + fsnudge + OnBoundsChanged + DeferWindowPos + WPF layout all
  on tid=1, 175-520ms popout-side, 195-308ms dock-side; (3)
  FIRST-CAPTURE INIT: [wgc] camera D / [capture-probe] at loop start,
  200-434ms; (4) SYNC I/O ON THE UI THREAD: "Settings saved" /
  "[shot] saved" / stage=cat-ready completion, 175-355ms.
- HONEST LIMIT (telemetry gap): live popout MOVE = DragMove()
  (SidePanelWindow L1028) - unlogged; the live resize SizeChanged
  logger (L702-709) is wired test-harness-only, and [feedresize]
  appears 0 times in both app2.log and app2.log.prev. Therefore "no
  drag-adjacent hitches in the data" proves NOTHING about drag
  smoothness - it proves drag telemetry does not exist. Recorded as
  absence of evidence, not evidence of absence.
- LIVE-OWED (rides P4G leg 1): ~1min deliberate exercise with the
  ui-hitch probe live - drag-move the popped-out feed, then
  edge/corner-resize it; any >=40ms gap during the drag is the
  missing measurement. Sits beside the already-owed drag-release fade
  0.75 + resize checks in the outstanding-gates line.
- NEW LEAD (report-only, deliberately no build): class 2 - the
  auto-popout/dock coverage transition stalls the UI thread
  ~150-520ms on EVERY flip (sync window chain + opacity + anchor +
  fsnudge + DeferWindowPos + WPF layout + PostRestoreBurst). It is
  one-shot per fullscreen toggle and attention is on the game, so it
  is not priced as work now; logged so a future "feed janks when the
  game goes fullscreen" report starts from evidence instead of a fresh
  dig.
- TOOLS (untracked, rerunnable): C:\Users\RamuneGaming\AppData\Local\
  Temp\opencode\hitch_mine2.py -> hitch_report.txt (540 lines: per-date
  stats, correlation table, context dump for every post-fix >=150ms
  stall). NOTE: websearch for P5 display-mode options failed HTTP 402
  (search unavailable this session) - native-PC fullscreen/borderless
  behavior is measured live at leg 1 instead (measure-it-live rule).

## 2026-12-02 - plan change: Persona 5 -> Persona 4 Golden + pack retarget (`revert p4-skeleton` supersedes `revert p5-skeleton`)

- DECISION (user message): already owns Persona 4 Golden on Steam ->
  the next onboarding becomes P4G instead of buying Persona 5 purely
  for testing. Nothing about the test rationale is lost: P4G is still a
  native DirectX PC game (never an emulator), so the leg remains the
  fleet's first modern-fullscreen/DirectX capture-path test and keeps
  the R4 1080p resolution-matrix slot (inline REPLACED marker on the
  pick ladder, same style as the NieR -> Catherine swap).
- WHAT CHANGED (one batch, one phrase `revert p4-skeleton`): the
  2026-12-02 skeleton retargeted in place -
  Packs/Persona5/Persona5Pack.cs -> Packs/Persona4/Persona4Pack.cs
  (namespace, Persona4Pack / Persona4PackInstance, header comment),
  PackRegistry Persona5GameId ("persona5") -> Persona4GameId
  ("persona4") + Resolve token PERSONA5 -> PERSONA4, SimReplay
  filename branch + packUsed="persona4". The PERSONA5 token could
  never have matched P4G's title ("Persona 4 Golden" folds to
  PERSONA4GOLDEN), so the rename pre-leg was mandatory, not cosmetic.
  Verified: zero persona5 references remain anywhere in src/.
  `revert p5-skeleton` (committed earlier the same day) is retired -
  `revert p4-skeleton` is the phrase for the skeleton now.
- PROOFS (all re-run on the retargeted bytes): (1) equivalence on real
  corpus - same KH3D gate corpus copied to a PERSONA4-named file, run
  twice (auto-route pack=persona4 vs forced universal): done/exit
  byte-identical with only pack= masked - fed=36 wt=36/36 blocks=31/36
  dims=2534x1219(banked) simFires=5 recordedFires=4 fireOverlap=4,
  rc=0 both; (2) build 0 errors / exactly 17 warnings; (3) gate suite
  SUITE RESULT: ALL PASS (G1-G10); (4) revert check - file + both
  branches stripped in one pass -> build 0/17 -> restore
  byte-identical (shas 36AEFE6F0C313B8F / 6C9E5F03973C975C /
  818688929F57FEA9) -> final -t:Rebuild 0/17 with PERSONA4 + persona4
  literals present and PERSONA5 / persona5 absent in the output DLL
  (UTF-16 scan).
- LEDGER AMENDS: every forward-looking mention (header status, Next
  lines, outstanding gates, LIVE-OWED obligations) now reads Persona 4
  Golden / P4G leg 1; the two skeleton entries carry same-day
  amendment notes and keep their proofs as run; dated queue history
  (Nov entries naming Persona 5) untouched per the NieR REPLACED
  precedent; R4 ladder got the inline REPLACED marker. The P5
  display-mode websearch note (HTTP 402) is superseded - P4G's
  fullscreen/borderless options get measured live at leg 1 anyway.
- PARKED: if Persona 5 is bought later it gets its own pack (1:1
  per-game rule); nothing in this batch blocks that.
- EVIDENCE: snapshot `app_log_p4retarget_20261202_193844.log` (14.5KB,
  pre-gates per the log-preservation rule; carries both equivalence
  runs' done lines).
- LIVE-OWED (all P4G leg 1): window-title token confirmation (adjust
  the PERSONA4 line if the measured title differs), content fill from
  the leg-1 corpus, CAT real-leg EN + budget-give-up branch,
  drag-release fade + edge/corner resize + drag-hitch exercise, first
  modern-fullscreen/DirectX capture test.

## 2026-12-03 - GitHub split: engine private, review layer public (release-prep IP protection)

- WHAT (user request): the project is complete enough to release as a
  product - stop publishing complete code that enables a 1:1 copy, but
  keep showing the extent of the work (resume value + openness).
  Partial reuse to build something unique is fine; straight cloning is
  not.
- ANALYSIS BEFORE TOUCHING ANYTHING: the public repo carried 137
  tracked files = the ENTIRE product (48 C# files / 26,932 lines +
  ocr-service Python / eval data / 9 tools / docs layer: README +
  ROADMAP 112KB + BOOKS 229KB + PERFORMANCE + SYNTHETIC + design PDF).
  Secret scan CLEAN - no key material ever tracked (.deeplkey excluded
  by design; all DeepL hits are code/docs mentions). Metadata: 0
  forks / 0 stars / 0 watchers (nothing to migrate), no license (= 
  all rights reserved by default), local .git = 3.0 GB of history -
  reason enough to never rewrite it.
- ACTION (all reversible; ZERO history rewrite, ZERO deletions):
  (1) existing repo renamed -> `WunderLanguage-private` AND set
  private in ONE authenticated API PATCH (credential read via git
  credential manager, never printed); (2) new public repo
  `ramunegaming/WunderLanguage` - the SAME URL the website/resume
  links already use - as a SINGLE squashed commit (9b6f64a, 31 files):
  rewritten README (overview + architecture diagram + by-the-numbers
  table + explicit "engine source is private" boundary), ROADMAP,
  BOOKS, PERFORMANCE, SYNTHETIC, design handover PDF, eval/ truth set,
  collect_logs.ps1, samples/ (IPack contract + PackRegistry routing +
  Persona4Pack structure-only skeleton = ~400 lines proving real
  engineering, useless for cloning); (3) local wiring: main repo
  origin -> WunderLanguage-private.git, new working dir
  D:\Wunderlanguage-showcase with origin = the public repo.
- PROOFS: showcase git ls-files = exactly the 31 curated files with
  zero matches for ^src/ ^ocr-service/ ^tools/; API visibility checks
  green both ways (public repo readable anonymously, private repo
  returns 404 to anonymous requests and private=True sizeKB=18894
  branch main when authenticated); showcase push created new branch
  main; private repo dry-run push "Everything up-to-date".
- OPEN DECISIONS (both RESOLVED same day - see next entry): (a)
  LICENSE -> `revert license`; (b) DOC SYNC CADENCE -> `revert
  sync-script`.
- REVERT: `revert github-split` (delete the showcase repo, rename
  WunderLanguage-private back to WunderLanguage + set public, delete
  D:\Wunderlanguage-showcase).

## 2026-12-03 - WunderLanguage Materials License v1.0 + showcase sync script (github-split follow-ups)

- WHAT (user request): close github-split OPEN DECISIONS (a)+(b) -
  a proper license (the user has trademarked the WunderLanguage IP)
  and, if warranted, a sync script for the showcase docs cadence.
- LICENSE IDENTITY (user-specified): published under the brand
  RamuneSoft; the creator's online name is RamuneGaming; the legal
  copyright holder is John Frederick Crean; WunderLanguage is a
  trademark of the Licensor.
- BOUNDARIES (user-specified, FEATURE-based): other people MAY
  build simple live-translation tools from the published materials
  (window capture -> OCR -> translate -> display, categories like
  menus / decisions / titles, "without all the bells and
  whistles"). They MAY NOT: (a) build translation tools with
  communal / language-learning features - solely the Licensor's
  property, whether or not the Software implements them yet;
  (b) use the Licensor's CAT Translate refinements (upstream CAT
  may be sourced separately, but "it'd be before my refinements");
  (c) touch the Software / engine source (closed, separate terms);
  (d) use the WunderLanguage / RamuneSoft names or marks.
- ACTION: (1) `LICENSE` - "WunderLanguage Materials License v1.0",
  scoped to the published Materials only (docs / ledgers / eval /
  samples; the Software explicitly out of scope), 6 sections:
  grant, permitted field, reserved rights, attribution (John
  Frederick Crean / RamuneSoft + ramunesoft.com link), termination,
  AS-IS disclaimer; (2) `sync_showcase.ps1` - copies LICENSE +
  ROADMAP + BOOKS + PERFORMANCE + SYNTHETIC + design PDF +
  collect_logs.ps1 + samples/*.cs engine -> showcase, refuses to
  run on a dirty showcase, guards that showcase origin is the
  PUBLIC repo (never ...-private.git), no-ops when identical,
  else commits + pushes; README deliberately NOT synced
  (showcase-specific); (3) engine-side `samples/` created - curated
  structure-only snapshots, byte-identical to what was already
  published, with a header warning NOT to refresh them from src/
  after content fill (so declared per-game content can never leak
  into the public repo); (4) showcase README "Source & license"
  section now links the license (showcase 100bb6e).
- PROOFS (all run BEFORE this commit): build 0 errors / 17
  warnings; gate suite SUITE RESULT: ALL PASS (app.log snapshotted
  first); engine samples byte-identical to showcase samples (3/3
  SHA match); sync script run LIVE twice - run #1 change path
  copied + committed + pushed LICENSE + ROADMAP.md (showcase
  d08a641, remote verified = local), run #2 no-op path exit 0
  ("already up to date"); LICENSE SHA256 byte-identical in both
  repos (9AEA53F78264E97187643A48369A9099A4CAE30E8822EE1506FD6DFE4
  68271B7).
- BUG FOUND + FIXED IN-BATCH (same file, `revert sync-script`):
  run #1's final status line threw PS5.1 NativeCommandError - git
  push's stderr progress redirected via 2>&1 under
  $ErrorActionPreference='Stop' terminates AFTER a successful push
  (exit 1 despite green). Fixed: no stderr redirection,
  `git push --quiet` + explicit $LASTEXITCODE checks. Run #2
  exercised the fixed script green.
- FLAGS (reported to user, not blockers): the license grants the
  permitted field for ANY purpose - a functional boundary, not an
  economic one (user specified features, not commerce; confirm or
  add a noncommercial clause); not legal advice; (tm) -> (r) swap
  if/when the trademark registration issues.
- REVERT: `revert license` (delete LICENSE, restore showcase README
  license section to the all-rights-reserved text) and `revert
  sync-script` (delete sync_showcase.ps1 + engine samples/).