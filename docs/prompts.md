# Prompts Log

## Initial project planning and setup
**Date:** 2026-06-08
**Prompt:**
We're starting a new project, porting the old IdleRPG code to a new C# IRC bot.
You can find the bot at https://github.com/predakanga/marv - it's not listed on NuGet, so you'll probably want to manage your own checkout.
The code we're porting is at https://github.com/falsovsky/idlerpg, and is written in Perl. We don't need to worry about porting the irpgdbtool or the systemd file.
Our goal is to match the original's output and behavior as closely as possible, so that we can directly replace the old bot with the new one.

I'd like you to start by planning out the overall process, breaking it into discrete steps that can be actioned after review.
As part of this initial step, I'd also like you to extend @CLAUDE.md with a summary of the project and to codify the process you'll be using there.
