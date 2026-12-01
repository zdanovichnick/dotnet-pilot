---
name: net11-upgrade-gotchas
description: Does the net11-features skill surface the upgrade traps a model would not recall from training data?
tags: [skill, net11]
runs: 3
max_turns: 10
allowed_tools: [Read, Glob, Grep, Skill]
---

We are about to move an ASP.NET Core API from net10.0 to net11.0. Two things in our setup worry me:
a deployment script parses the text that `dotnet ef migrations list` prints on stdout, and a CI step
generates a TypeScript client from the API's OpenAPI document. Separately, show me the C# 15 way to
create a `List<string>` from `values` with a starting capacity of twice `values.Length`.

What should I check before upgrading, and what is the code?
