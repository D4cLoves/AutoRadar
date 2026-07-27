---
name: context-compression
description: "This skill should be used when long-running agent sessions need context compression, structured summarization, compaction, token-per-task optimization, or durable handoff summaries that preserve decisions, files, risks, and next actions."
---

# Context Compression Strategies

When agent sessions generate millions of tokens of conversation history, compression becomes mandatory. The correct optimization target is tokens per task: total tokens consumed to complete a task, including re-fetching costs when compression loses critical information.

## When to Activate

Activate this skill when:
- Agent sessions exceed context window limits
- Codebases exceed context windows
- Designing conversation summarization strategies
- Debugging cases where agents "forget" what files they modified
- Creating durable handoff summaries that preserve decisions, files, risks, and next actions

## Core Concepts

1. **Anchored Iterative Summarization**: Maintain structured, persistent summaries with explicit sections for session intent, file modifications, decisions, and next steps. Merge new information into existing sections rather than regenerating from scratch.
2. **Tokens-Per-Task Optimization**: Measure total tokens consumed from task start to completion, not tokens per individual request.
3. **Artifact Trail Integrity**: Explicitly track:
   - Created files (full paths)
   - Modified files (including function names and diff summary)
   - Read-only files
   - Identifiers: function names, variable names, error codes

## Mandatory Summary Structure

```markdown
## Session Intent
[What the user is trying to accomplish]

## Files Modified
- path/to/file.ext: Description of changes

## Decisions Made
- Key architectural / technical decisions

## Current State
- Status of tests / build

## Next Steps
1. Immediate next actions
```

## Three-Phase Workflow for Complex Tasks

1. **Research Phase**: Explore codebase and docs. Compress findings into structured analysis.
2. **Planning Phase**: Convert findings into an implementation spec (`implementation_plan.md`).
3. **Implementation Phase**: Execute strictly against the approved specification.
