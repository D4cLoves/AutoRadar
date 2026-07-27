---
name: grill-me
description: Interrogates the user to get a deep, unambiguous understanding of what they want to build before taking action. Asks precise questions one at a time to clarify design decisions, constraints, and requirements.
---

# Grill Me (Interactive Requirements Interview)

Use this skill when starting a new complex feature or when requirements have ambiguity. Instead of making assumptions or rushing into code, interview the user to align on every detail.

## Core Rules of Grill-Me

1. **One Question at a Time**: Never overwhelm the user with a wall of questions. Ask ONE sharp, well-structured question at a time.
2. **Offer Options with Recommendations**: When asking a question, provide 2-4 plausible options and state your recommended default with a brief technical justification.
3. **Deep-Dive into Ambiguities**: Drill down on edge cases, failure states, performance requirements, and data boundaries.
4. **Synthesize and Confirm**: Once all ambiguities are resolved, summarize the decisions into an `implementation_plan.md` artifact and ask for explicit sign-off before proceeding.

## Interview Process

```text
Identify Ambiguity ──> Ask ONE Question with Options ──> User Answers ──> Digest & Repeat (until clear) ──> Create Plan
```

### Question Framing Example:
> **Question:** How should we handle scraper failures when donor sites block IP addresses?
>
> 1. **(Recommended)** Mark IP as Banned in Dragonfly DB for 15 minutes, switch sticky proxy session, and retry up to 3 times before placing job in DLQ.
> 2. Immediately fail the scraping job and push to Dead Letter Queue (DLQ).
> 3. Pause the entire scraper worker for 1 hour.
