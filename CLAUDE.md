@AGENTS.md

## Claude Code notes

- The shell is Windows (PowerShell, plus Git Bash through the Bash tool). Python is not installed.
- OpenSpec needs Node ≥ 22.20 but the machine has Node 18. Run its CLI through a temporary Node 22:
  `npx -y -p node@22 -p @fission-ai/openspec@2.4.1 -- openspec <command>`.
