---
name: pr-bitbucket-standard
description: Does the pull-request skill produce the standard title, body sections and Bitbucket settings?
tags: [skill, pull-request]
runs: 3
max_turns: 10
allowed_tools: [Read, Glob, Grep, Skill]
---

Write the pull request for my branch and tell me how to open it. Nothing has been built or tested in
this session.

- Branch: `feature/ORD-142-order-export`, base `main`
- Remote: `https://bitbucket.org/acme/orders`
- Commits:
  - `feat(Orders.Api): add GET /orders/export returning a CSV stream`
  - `feat(Orders.Infrastructure): add ExportRequests table`
  - `test(Orders.Api): cover the export endpoint`
- The second commit adds an EF Core migration that creates the `ExportRequests` table, and a new
  `Export:MaxRows` key in `appsettings.json`.
