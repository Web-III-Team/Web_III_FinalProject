# Feedback workflow reflection

Small checkpoints, explicit approval, and tests helped most: they kept the work
reviewable as the AI turned the design into a working endpoint. Reducing scope
to a local demonstration gave the assignment a clear finish line. The final
verified run had 36 passing tests; four database tests were skipped.

The AI introduced unnecessary complexity by tackling PostgreSQL permissions,
TLS, and isolated database setup before there was a working endpoint. That was
too much for a workflow demonstration, and changing scope meant correcting
several stale documents. The initial plan also needed a separate fresh-session
review, which was completed before feature implementation.

Human judgment was needed to decide what belonged in the assignment, approve
the smaller sample-data scope, and review each checkpoint. The existing database
work was preserved but deferred. Live database checks and the HTTPS smoke test
remain unexecuted; passing sample-data tests does not verify those features.

Next time, we would define the smallest demonstrable outcome first and agree on
what done means. We would build one endpoint with explicitly enabled fictional
sample data, then add persistence only if it served the assignment's goals.
