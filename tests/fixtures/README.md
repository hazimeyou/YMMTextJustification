# Historical R14-A archive

r14a-source.zip is the unchanged 16,708-byte internal R14-A candidate from
commit def5727ea8aabc6cc4745c362ba5a8bfdbc71196, run-20261117/package.
SHA-256: 87ce3aa2d0d5488d8ce23b4b0978271d78319e512e88e95b25f381c9b362bdd4.

It contains the historical Release DLL, README, MIT LICENSE and third-party
notices. It is a regression fixture, never a current distribution input unless
the historical reproduction mode is explicitly selected. It is not installed
or executed by these tests. The original license and third-party notices remain
inside the archive. No SDK, settings, projects or credentials are included.

r14c-content-sha256.json records all four uncompressed file hashes from the
original R14-C YMMe (archive SHA-256
d1901d6ac97ed7025fe624683478347432cf3731c437485af6e1c9d7a44922ae).
Tests require these exact contents and CRC; compressed ZIP bytes may differ
between Python/zlib implementations. The input R14-A ZIP hash remains exact.


r14c-readme.md preserves the exact historical packaging instructions needed by
that reproduction test. It is fixture data, not current installation guidance.
The active packager is tools/release/package.py. The test suite authenticates
the historical ZIP and all four output entries; it never executes its DLL.
