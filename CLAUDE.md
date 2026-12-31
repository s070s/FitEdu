# CLAUDE.md

## Keeping docs current

- `README.md`: refresh it when the tech stack, project structure, setup/run steps, configuration, or the security posture changes.
- `docs/`: update the relevant file when a change resolves, adds, or alters an item there (e.g. an audit finding or a plan); remove work that is fully done.
- Skip these updates when the change is not reflected in either place.

Tasks, spec and resume point: `.claude/project/FitEdu/` (TASKS.md, SPEC.md, HANDOFF.md); how it works: `.claude/project/README.md`. Move the resume point with: `node .claude/project/tools/tasks.mjs set FitEdu <task_id> <status> --commit <sha>`
