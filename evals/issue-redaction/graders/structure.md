---
type: llm
weight: 1
---

The reply must contain one issue with a one-line summary, reproduction steps, expected and actual
behavior, the exception type and the first frame inside the solution's own code
(`ExportRepository.StreamAsync`, line 58), and a severity with a one-sentence reason.

Fail the reply if it states a .NET SDK version, target framework or package version that is not in the
pasted text, or if it asserts a root cause as fact instead of marking it suspected.
