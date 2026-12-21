# Changelog

## Python 0.4.0 — 2026-12-21

- **Breaking:** require Python 3.12 or newer for the Python package and notebook extra.
- Resolve secure Notebook dependencies: Pillow 13+, SoupSieve 4+, Tornado 6.6.1+.
- Validate Python 3.12 and 3.15 on Linux and Windows and add notebook import smoke checks.
- Publish verified Python wheel and source distribution as GitHub preview assets; PyPI publication remains separately authenticated.
- Identify empty and malformed scenario and suite JSON files.

## Python 0.2.0 — 2026-10-20

- Add lazy `Suite` collection with `@suite.scenario`, composable `@parametrize`
  and `@expect` assertions. Native runs keep their worker isolation and original
  evidence; definition errors are detected before backend execution.
- Add immutable `Cell`, `Region` and `Scenario` inputs, atomic report saving,
  concise report summaries, and `@game.paused` with verified final pause.
- Support `Game()` and environment-token defaults, preserving the Python 0.1 API.

## Python 0.1.0 — 2026-10-20

- Add the separately versioned `oniharness` Python 0.1.0 package, developed with
  uv and Python 3.15: isolated CLI tests with retained failure reports, bounded
  process-tree cleanup, loopback JSON/SSE/TOON MCP transport, pause-verified
  observations, runnable examples, Python package verification and PyPI workflow.

## Unreleased

- Default real-game launches to verified batch/Null-device headless mode, without
  a game window or graphical fallback. Capture native error-dialog details
  without suppressing native crash handling.
- Add an explicit experimental Steam-launched real-game workflow, optional
  Unity rendering companion, bounded smoke steps and a read-only text spectator
  sharing the AI's recorded map. Native fixtures remain game-free. See
  `docs/runtime.md` for installation, evidence limits and compatibility checks.

Add the `oni-harness` agent skill and an isolated continuous physics playground
with state-driven actions, bounded observation, fresh per-run traces, exact
repeat comparison, a self-contained HTML viewer and optional GIF/PNG rendering.
The CLI/Core v0.1.0 API and release artifacts are unchanged.

## 0.1.0 — 2026-10-19

First public preview: independent CLI/Core packages, isolated JSON and C# tests,
bounded worker output, timeout/crash handling, metadata discovery and method
contracts. A pinned Linux x64 adapter drives ONI build 744825's real native
simulation without a game or Unity Player process.

Examples cover sealed gas mass, solid heat exchange, falling liquid, custom
materials, energy injection, cell replacement, portable mod logic and one
installed game C# method. Native repeatability is compared by final state hash.

Full colony saves, duplicants/AI, prefabs, building lifecycle and Harmony patch
execution are not supported. See `docs/capabilities.md` for exact evidence limits.
