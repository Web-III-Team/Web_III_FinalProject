# Plan (R-PIV) Skill

When asked to plan an issue, do not write code. Follow these steps:
1. **Research:** Read the GitHub issue and all relevant existing models, repositories, and services using the GitHub MCP server.
2. **Identify Gaps:** Point out missing data lookups or un-implemented interfaces needed for the feature.
3. **Step-by-Step Plan:** Output a numbered list of files to change, the exact logic required, and the verification steps. 
4. **Constraints:** Enforce strict service boundaries (no cross-service DB queries) and keep domain rules out of controllers.
Wait for human approval and adjustments before moving to implementation.
