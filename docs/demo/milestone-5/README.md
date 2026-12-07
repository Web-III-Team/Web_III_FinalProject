# Fictional picture fixtures for Dylan's demo

- allowed-fictional-profile.png: valid generated PNG, 96 x 96, under 2 MB. A fictional checkerboard, no personal photo.
- reject-width-2049.png: valid generated PNG, 2049 x 1, under 2 MB. Exactly one pixel above the proposed 2048 width cap. Expected 400 invalid_image and old picture unchanged only after PR #109 is actually present in the deployed revision.

These are upload fixtures, not screenshots or evidence of an executed Azure demo. They were generated as protocol test data with PNG CRCs; neither contains personal information. Use the actual deployment and a separately provisioned test account. See docs/milestone-5-dylan-demo-script.md. Header checks do not constitute full image sanitization.
