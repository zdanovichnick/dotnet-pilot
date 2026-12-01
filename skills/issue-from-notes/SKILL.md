---
name: issue-from-notes
description: Turn raw notes, a stack trace, build output or pasted logs into one structured .NET bug report or task — environment captured from the solution, secrets and personal data redacted, severity tied to impact.
when_to_use: The user pastes an error, stack trace, build log or rough notes and asks for an issue, ticket or bug report; before filing a defect found while working in a .NET solution.
---

# Issue From Notes

The output is Markdown printed in the reply. This skill does not create the ticket: a Jira or GitHub
issue is created by the tool the team uses, from this text. Write no file unless asked.

## Capture the environment first

Read it from the solution; do not ask for what a command returns.

- `dotnet --version` and the `<TargetFramework>` of the failing project.
- Versions of the packages named in the stack trace (`dotnet list package --include-transitive`,
  or `Directory.Packages.props`).
- OS and whether the run was local, CI or a deployed environment, only when the notes say so.
- Commit or build number when the notes carry one.

Leave a field out when it is unknown. Do not fill it with a plausible value.

## Template

```markdown
## Summary
<one line: what fails, where>

## Environment
- .NET SDK / TFM: 
- Packages: <only those in the trace>
- Where it ran: 

## Steps to reproduce
1. 

## Expected
## Actual
<exception type, message, first frame inside our code>

## Evidence
<trimmed log or trace in a fenced block, correlation or trace id if present>

## Impact
<Critical | High | Medium | Low> — <one sentence>
```

## Rules

- **Redact before writing.** Connection strings, bearer tokens, API keys, passwords, email addresses,
  customer names and IPs become `[REDACTED:<kind>]`. Check the trace and the log lines, not only the
  notes. Redaction is not optional and is not reversed later in the text.
- **Trim the trace** to the exception, its inner exception and the frames inside the solution's own
  namespaces. Keep the framework frames only when the framework call is the suspect.
- **One issue per root cause.** Two unrelated failures in one paste become two reports; say so.
- **Severity follows impact:** Critical is data loss, security exposure or the service down; High is a
  major feature broken with no workaround; Medium has a workaround; Low is cosmetic.
- **Do not diagnose** beyond what the evidence shows. A suspected cause goes under Evidence, marked
  "suspected", with what would confirm it.
- If a build error carries a CS or CA code, quote the code and the file and line.

## See Also
- `skills/pull-request/SKILL.md` — closing the loop when the fix ships
