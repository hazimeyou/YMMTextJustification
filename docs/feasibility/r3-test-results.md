# Tests

All integrated YMM4 T01–T15 are BLOCKED / NOT_RUN. The standalone renderer checks normal, longest, fixed, paragraph exclusions, multiple paragraphs, blank lines, punctuation, mixed text and spacing limits; its metrics agree with calculated final widths within 0.05. Font and size editing, timeline preview, video output and repeated YMM4 layout are NOT_RUN.

R1 regression: 27 PASS, 0 FAIL, 0 skipped. Shape Release build: 0 warnings, 0 errors. R2 DirectWrite probe: PASS. The first harness build failed on an ambiguous `FactoryType`; qualifying the Direct2D enum fixed it and the rerun passed. A YMM4 product defect cannot be assessed without integrated execution. Logs are under `../../artifacts/feasibility/r3/`.
