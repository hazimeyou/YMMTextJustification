# R3 final report — PARTIAL

The R2 expected HEAD was verified clean and the requested R3 branch was created. YMM4 was not launched because isolation was not verified. Plugin recognition, YMM4 rendering and project persistence remain BLOCKED / NOT_RUN. Standalone Direct2D rendering produced six images, and R1 regression and the DirectWrite probe passed. These results do not prove YMM4 compatibility.

Per-case layout and render times in `render.log` are single observations, affected by cold start and caching, not a benchmark. They exclude PNG encoding; initial factory creation precedes the measured layout section. R1 repeated calculation timings are in `regression.log`. Neither result establishes YMM4 performance.

Next: establish and verify a disposable Windows Sandbox or VM with filesystem, registry, network, shared-folder, host integration and rollback boundaries; then test plugin loading, editing, rendering and project reload inside it. Check the route for exporting evidence before use. Shape shared-data restoration, diagnostics, pixel ink bounds, fallback, line-breaking and soft-wrap behavior remain outstanding.

Evidence: `r3-isolation.md`, `r3-plugin-loading.md`, `r3-rendering.md`, `r3-persistence.md`, `r3-test-results.md`, and `../../artifacts/feasibility/r3/` containing logs and normal, longest, fixed, paragraph, punctuation and mixed PNGs. Generated build binaries are excluded.
