# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project summary

This project ports [IdleRPG](https://github.com/falsovsky/idlerpg) (a Perl
IRC idle-game bot) to a C# plugin for the [Marv](https://github.com/predakanga/marv)
IRC bot framework. The goal is to match the original's output and behavior
exactly so it can serve as a drop-in replacement.

- **Source (Perl):** `bot.pl` at https://github.com/falsovsky/idlerpg — a
  local clone lives at `/tmp/idlerpg` during development.
- **Framework (C#):** Marv, added as a git submodule at `lib/marv/`.
- **Plugin project:** `src/Marv.Plugins.IdleRpg.csproj`
  (namespace `Marv.Plugins.IdleRpg`).
- **Test project:** `tests/Marv.Plugins.IdleRpg.Tests.csproj`.
- **Solution:** `IdleRpg.slnx` at repo root.

## Porting process

Each step below is implemented, tested, and committed before moving to the
next. The detailed plan lives in `.claude/plans/transient-floating-swing.md`.

1. Project scaffolding (submodule, csproj, solution, empty plugin)
2. Configuration model and data models (Player, Items, Quest, MapItem)
3. Database persistence (TSV load/save matching original format)
4. Core game engine (TTL, penalties, duration formatting, item math)
5. Player commands (register, login, logout, whoami, etc.)
6. Admin commands (del, mkadmin, push, hog, etc.)
7. Random events (HoG, calamity, godsend, goodness, evilness, war)
8. Movement and combat (map movement, collision fights, challenges, teams)
9. Quest system (type 1 timed, type 2 movement-based)
10. IRC integration (netsplit detection, auto-login, voice, bans, topic)
11. Testing (unit + integration with Marv.Testing)

## Mandatory instructions

- Log all prompts to docs/prompts.md, including a one-line summary as the header, the date & time of the prompt, and the text of the prompt verbatim.
- After each task, commit the current working tree to git. Only commit,
  never push.

## Non-negotiable rules

- All code must compile before presenting results. Run `dotnet build`
  and fix all errors.
- All tests must pass before presenting results. Run `dotnet test`
  and fix all failures.
- If there is something about the Perl code that you don't understand, *do not* guess. Ask me for clarification instead.

## Coding conventions

- C# 13 / .NET 10 features are encouraged where they aid clarity
- Nullable reference types enabled everywhere
- One class per file, filename matches class name
- XML doc comments on all public API members
- The main solution is stored in IdleRpg.slnx
- Commit liberally while coding
- When encountering deficiencies or missing features in the Marv API,
  log them in docs/marv-api-gaps.md for later upstream improvement