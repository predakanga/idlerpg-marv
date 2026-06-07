# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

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
- The main solution is stored in cableguy-marv.slnx
- Commit liberally while coding