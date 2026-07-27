---
name: skill-creator
description: Create new skills, modify and improve existing skills, and measure skill performance. Use when users want to create a skill from scratch, edit, or optimize an existing skill.
---

# Skill Creator

A meta-skill for creating new skills and iteratively improving existing ones.

## Anatomy of a Skill

```text
skill-name/
├── SKILL.md (required - YAML frontmatter + Markdown instructions)
└── Bundled Resources (optional)
    ├── scripts/    - Executable scripts
    ├── references/ - Docs loaded into context
    └── assets/     - Templates / assets
```

## Workflow

1. **Capture Intent**: Identify what the skill enables, trigger conditions, expected output, and test cases.
2. **Draft SKILL.md**:
   - `name`: Lowercase identifier
   - `description`: Detailed trigger conditions (make pushy to avoid undertriggering).
   - Instructions: Imperative, clear domain guidance under 500 lines.
3. **Iterate & Verify**: Test on real scenarios, collect feedback, refine guidelines.
