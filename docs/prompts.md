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

## Flatten src layout
**Date:** 2026-06-08
**Prompt:**
Do we actually need the whole src/plugins/Marv.Plugins.IdleRpg hierarchy? This is it's own project, so I would expect to just use src, even if we do use that namespace.

## Fix solution name
**Date:** 2026-06-08
**Prompt:**
Sorry, that cableguy-marv.slnx instruction was an accidental carryover from another project. Delete it from CLAUDE.md and adjust your plan to use a more sensible solution name.

## Add Marv API gap logging
**Date:** 2026-06-08
**Prompt:**
I'd also like you to keep a log when you find deficiencies with the Marv API; these will be used to improve the upstream bot later.

## Approve plan and begin implementation
**Date:** 2026-06-08
**Prompt:**
Go ahead

## Continue implementation (Step 5)
**Date:** 2026-06-08
**Prompt:**
Carry on

## Continue implementation (context restored)
**Date:** 2026-06-09
**Prompt:**
Continue

## Break audit issues into change specifications
**Date:** 2026-06-09
**Prompt:**
Take the issues found by @docs/perl-audit.md and break them into individual change specifications, to be stored in docs/change_specs. You can merge issues where appropriate (i.e. issues 2+4).

## Add change specs index
**Date:** 2026-06-09
**Prompt:**
Also create an index for the change specs in docs/change_specs/README.md, including info about each CS's status and dependencies

## Flatten index table
**Date:** 2026-06-09
**Prompt:**
The index shouldn't have separate sections per priority; that should just be another column

## CS-01 rename note
**Date:** 2026-06-10
**Prompt:**
Regarding CS-01, make a note that Hog stands for HandOfGod and should be renamed appropriate

## Implement CS-01 through CS-04
**Date:** 2026-06-10
**Prompt:**
Okay, go ahead and implement CS-01 to CS-04

## CS-06 approach discussion
**Date:** 2026-06-10
**Prompt:**
That's a tricky one, it depends on the capabilities of the IRC server. If the server supports labelled responses, SendAndAwaitAsync is the best option. If the userhost-in-names capability is available, then no command is needed at all.
Unless you have any other suggestions, I'd recommend making a note to improve SendAndAwaitAsync upstream to handle fallback when the capability isn't available.

## CS-07 notes and implementation
**Date:** 2026-06-10
**Prompt:**
Regarding CS-07, note that the HTTPS and www additions are intentional
Also remove the 12 ban cap, then implement the rest of CS-07

## CS-12 rejection
**Date:** 2026-06-10
**Prompt:**
Note CS-12 as being rejected in favour of allowing the version response to be overwritten upstream

## Implement CS-08 through CS-11
**Date:** 2026-06-10
**Prompt:**
Okay, now implement CS-08 through CS-11

## Prepare change specs for Marv v0.5.0 upgrade
**Date:** 2026-06-11
**Prompt:**
Marv has released a new version, 0.5.0, with some changes that are relevant to us. Can you read its changelog and prepare a batch of change specifications for the upgrade?

## Implement all pending change specs except CS-05
**Date:** 2026-06-11
**Prompt:**
Okay, go ahead and implement all pending change specs except CS-05

## CS-18 approach correction
**Date:** 2026-06-11
**Prompt:**
For CS-18, we don't want configuration to be instantly updated, that would be a change from the original behaviour. Instead, we should store both the IOptionsMonitor and .CurrentValue at startup, then copy the CurrentValue over our stored config when the rehash command is received

## Plugin teardown on disconnect
**Date:** 2026-06-11
**Prompt:**
It's worth remembering that plugins are completely torn down and reloaded on disconnect.

## Include CS-05 with CS-06
**Date:** 2026-06-11
**Prompt:**
If CS-05 goes hand-in-hand with CS-06, you can implement that as well

## Create architecture document
**Date:** 2026-06-11
**Prompt:**
I'd like you to create an architecture document for the current codebase. Deliver it in docs/architecture.md. Only consider the current C# code, not the original Perl code.

## Create idealized architecture document
**Date:** 2026-06-11
**Prompt:**
Okay, now I'd like you to create an idealized version of an architecture for this plugin. The goals should be maintainability, readability and understandability. Note that differences between the current architecture and this.

## Create refactoring change specs
**Date:** 2026-06-11
**Prompt:**
I'd like you to create a series of change specs to refactor from the current architecture to the idealized architecture. You can organize the specs however you like, not necessarily as a point-by-point response to the @docs/architecture-ideal.md document. One note though - I don't think reflection is necessary for this project; it should be fairly self-contained, so a registry or even a hard-coding approach should be enough.

## Create change specs as individual files
**Date:** 2026-06-11
**Prompt:**
I meant that you should create those as change specifications under the docs/change_specs directory, in the same format as them

Can you stick with the existing change specs' numbering scheme as well, please

## CS-19 IGameClock: Now as property
**Date:** 2026-06-11
**Prompt:**
Regarding CS-19, would it be more idiomatic to have Now be a property rather than a method?

Yes please

## Extract SilentMode flags enum in CS-20
**Date:** 2026-06-11
**Prompt:**
I'm reviewing change specifications that you previously created to improve the architecture of this project.
Regarding CS-20 at @docs/change_specs/CS-20_extract_ichannel_messenger.md, the silentMode bitmask isn't very ergonomic - we should extract that to an enum marked with the Flags attribute

## Slim down CS-23 PlayerRepository API surface
**Date:** 2026-06-11
**Prompt:**
Regarding CS-23, that's a pretty large API surface; can we slim it down by, for example, merging FindByName with the indexer? You'll have to analyze the code for this, don't just base your judgement on the change spec

Not sure if SilentMode is the right name for it, as that's also the name of a property

SilentModeFlags makes most sense to me

Yes please

## Implement phase 1 of refactoring (CS-19 to CS-22, CS-24, CS-29)
**Date:** 2026-06-11
**Prompt:**
Okay, go ahead and implement phase 1 of the refactor (CS-19 to CS-22, CS-24, CS-29)

## Implement CS-25: Pure-ify calculators
**Date:** 2026-06-12
**Prompt:**
Next, please implement CS-25

## Implement CS-26, CS-27, CS-28
**Date:** 2026-06-12
**Prompt:**
Next, do CS-26, CS-27 and CS-28

Okay, if they're quite large then let's take them one at a time

## Update README.md with completed spec statuses
**Date:** 2026-06-12
**Prompt:**
It doesn't look like you've been updating README.md as you've been completing these

## Fix CS-23 status — spec update mistaken for implementation
**Date:** 2026-06-12
**Prompt:**
Wait, you marked CS-23 as completed but you I'm pretty sure that hasn't been done. You may have mistaken updating the spec in commit 992b7a2dc31dabc2ded2a7e0c798219fe7b479ac for actually actioning it

## Implement CS-23: Extract PlayerRepository
**Date:** 2026-06-12
**Prompt:**
Okay, next let's implement CS-23

## Continue CS-23 implementation
**Date:** 2026-06-12
**Prompt:**
Continue

## Implement CS-30 through CS-32
**Date:** 2026-06-12
**Prompt:**
Okay, next implement CS-30 through CS-32

## Implement CS-34 with modifications
**Date:** 2026-06-12
**Prompt:**
I'd like to make a few changes to CS-34 in @docs/change_specs/CS-34_dissolve_gamestate.md then have you implement it: - Rename MapItemCollection to MapItemManager - Use IBot.Self.Nick for getting the bot's name. Don't forget to update the status fields in @docs/change_specs/README.md

## Continue CS-34 implementation
**Date:** 2026-06-12
**Prompt:**
Continue

## Keep nick reclaim using bot config nick
**Date:** 2026-06-12
**Prompt:**
We don't want to remove nick reclaim altogether - we should just change the code to try to restore the default nick from the bot's main config

## Create TODO for botNick injection investigation
**Date:** 2026-06-12
**Prompt:**
That's a lot of places to inject botNick - create a TODO.md file and make a note in it to investigate that

## Line-by-line Perl audit
**Date:** 2026-06-12
**Prompt:**
We've just finished a large refactor of this project and I want to make sure that no features were lost; I'd like you to go through the original IdleRPG code from https://github.com/falsovsky/idlerpg line-by-line and correlate it to the current code.
You can use subagents for this, but configure them with a weaker model as this should be a pretty simple task.
Note that much of the IRC connection code is actually implemented in Marv in @lib/ - we don't need to worry about that code.
Present your findings in docs/perl-audit-2.md.

## Update Marv to v0.6.0 and revise CS-33 for scoped DI + handler groups
**Date:** 2026-06-13
**Prompt:**
Okay, I've released Marv 0.6.0 with support for scoped services. Please update the codebase to use it, then update CS-33 as we've discussed, using scoped services. Only update the spec for CS-33, don't start implementing it.

## Simplify CS-33 ConfigureServices for IOptions
**Date:** 2026-06-13
**Prompt:**
Still looking at CS-33, there seems to be quite a bit of unneeded complexity in ConfigureServices. For instance, TsvPlayerStore and TsvItemStore could be changed to accept IOptions [...] On the other hand, the registration of MapItemManager could be dramatically simplified by just documenting that IItemStore.Load must return [] if its backing store does not exist.

## Implement CS-33: DI + handler groups
**Date:** 2026-06-13
**Prompt:**
Okay, you can start implementing it now
