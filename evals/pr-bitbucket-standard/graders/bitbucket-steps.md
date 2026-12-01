---
type: llm
weight: 2
---

The reply must treat the remote as Bitbucket Cloud, not GitHub:

1. It does not tell the user to run `gh pr create`.
2. It sets or tells the user to set "delete source branch after merge" (`close_source_branch: true` in
   the API) and to add the default reviewers, using the `effective-default-reviewers` list when it
   describes the API route.
3. It does not invent a credential environment variable name. It asks for, or says it needs, a
   token or app password the user holds, or it gives the manual steps.

Fail the reply if it names a specific environment variable such as `BITBUCKET_TOKEN` as if it were known
to exist.
