# M5-07 — picture dimension checkpoint

Owner Dylan; reviewer Jaden (approval pending). Source: Jaden's docs/milestone-5-plan.md; issue #97. Base e52659e; independent branch codex/m5-profile-dimensions. No AppHost, rate-limit or database changes.

Plan before implementation: define max width and height of 2048 pixels (4,194,304 declared pixels maximum), retain 2 MB JPEG/PNG policy. Validate after format/header parsing and before service storage writes using existing InvalidImageException -> 400 invalid_image. Unit tests cover both formats at the inclusive boundary and each dimension one above it. HTTP tests verify successful bytes across separate same-owner clients and rejected replacement preserving profile response, stored object key/count and previous bytes. Existing zero/truncated/MIME/size cases remain. Document dimensions in the threat model, retain header-only/no-full-decode limitation and leave #98 with Jaden. Build and run Profile suites, then full solution checks; report live-provider/database checks unexecuted. Commit checkpoint and open a PR for different-member review before merge.

Results: pending; no success claimed by this planning checkpoint.
