# Felipe — individual contribution

## Work items and PRs

| Work item | What I did | PR |
|---|---|---|
| [M5-03 (#105)](https://github.com/Web-III-Team/Web_III_FinalProject/issues/105) | Planned and built the Aspire AppHost for seven APIs, their local PostgreSQL databases, and the React client. | [#113](https://github.com/Web-III-Team/Web_III_FinalProject/pull/113), [#116](https://github.com/Web-III-Team/Web_III_FinalProject/pull/116) |
| [M5-06 (#108)](https://github.com/Web-III-Team/Web_III_FinalProject/issues/108) | Drafted the README and architecture guide and documented how to start the app locally with Aspire. | [#112](https://github.com/Web-III-Team/Web_III_FinalProject/pull/112), [#116](https://github.com/Web-III-Team/Web_III_FinalProject/pull/116) |
| Clubs & Events sign-in | Added email and password sign-in so we could demo Clubs & Events when OAuth was unavailable. | [#130](https://github.com/Web-III-Team/Web_III_FinalProject/pull/130) |
| Reviews | Reviewed changes to shared contracts, service configuration, frontend deployment, and submission docs. | [#114](https://github.com/Web-III-Team/Web_III_FinalProject/pull/114), [#115](https://github.com/Web-III-Team/Web_III_FinalProject/pull/115), [#125](https://github.com/Web-III-Team/Web_III_FinalProject/pull/125), [#128](https://github.com/Web-III-Team/Web_III_FinalProject/pull/128) |

In earlier milestones, I worked on the Clubs and Events services and the Clubs & Events React client.

## Paragraph

I built the Aspire AppHost so we could start the React client, all seven APIs, and a separate PostgreSQL container for each API from one place. I also drafted the README and architecture guide and added the steps for running the project locally. The hardest part was getting the APIs to wait for their database schemas, so I made them wait for database setup to finish before starting. I checked that all seven APIs reported healthy and that a Venues record survived an AppHost restart. That taught me to check whether a dependency is ready to use, even when its container is already running. Next time, I’d add a smoke test with fresh database volumes earlier so we can catch startup issues sooner.

## For the slide

### Felipe Mesa | Aspire AppHost and documentation

- **AppHost (#105).** Wired seven APIs, seven local PostgreSQL databases, and the React client. PRs #113 and #116.
- **Documentation (#108).** Drafted the README and architecture guide and documented how to run the app with Aspire. PRs #112 and #116.
- **Hardest part.** Made the APIs wait for database setup to finish before starting.
- **What I learned.** A database container can be running before its schema is ready. I checked all seven API health endpoints and verified that a Venues record survived a restart.
- **Next time.** Add a smoke test with fresh database volumes earlier.

[Local AppHost validation](evidence/milestone-5/apphost-local.md)
