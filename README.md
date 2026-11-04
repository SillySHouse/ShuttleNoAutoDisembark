# Just Stay in the Passenger Shuttle

Colonists stay inside a passenger shuttle after it lands, instead of piling out on their own.
You decide when they get off.

RimWorld **1.4 / 1.5 / 1.6**. Requires [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077).

**[Subscribe on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3708816802)**

## The problem

Vanilla auto-unload fires the instant a shuttle touches down — and it only unloads **colonists**.
Visitors, prisoners and cargo stay aboard. There is no way to say *"land first, I'll decide."*

## Features

### Stay aboard on landing

Passengers remain in the shuttle until you unload them. Manual unloading is untouched — the
shuttle's own unload/release button works exactly as before.

### Three optional buttons

Each can be shown or hidden in the mod settings:

| Button | What it does |
|---|---|
| **Auto-unload toggle** | Turn landing auto-unload on/off. Unlike vanilla, when on it unloads *everything*, not just colonists. |
| **Unload all passengers** | Pawns only — cargo stays aboard. |
| **Unload all cargo** | Cargo only — pawns stay aboard. |

### Keep carried items

Optional. Stops pawns from dropping whatever they were carrying the moment they step off.
Useful when you are ferrying a specific item and don't want it dumped at the landing site.

## Settings

Everything is toggleable from **Options → Mod settings**. There is a master switch; turning it off
disables the mod without losing your other choices.

## Install

**[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3708816802):** subscribe, and make
sure it loads *after* Harmony.

**Manual:** put the `ShuttleNoAutoDisembark` folder into `RimWorld/Mods/`, so you end up with
`.../RimWorld/Mods/ShuttleNoAutoDisembark/`.

## Compatibility

Works with the **Odyssey** shuttles on 1.6 — shuttle detection does not require `CompShuttle`.

Patches the shuttle arrival and unload flow. Method names shift between RimWorld versions and
expansions, so patch targets are resolved at runtime from a list of candidates — if a version
doesn't match, the mod logs what it couldn't find and keeps running rather than breaking your save:

```
[ShuttleNoAutoDisembark] Type RimWorld.TransportShip not found; ...
[ShuttleNoAutoDisembark] No arrival methods found ...
```

If you see either line, open an issue with your RimWorld version and the log.

## Building from source

Open `Source/ShuttleNoAutoDisembark/ShuttleNoAutoDisembark.csproj` and add references from
`RimWorldWin64_Data/Managed/`:

```
Assembly-CSharp.dll
0Harmony.dll
UnityEngine.dll
UnityEngine.CoreModule.dll
```

Output lands in `Assemblies/ShuttleNoAutoDisembark.dll`.

`tools/` holds the reflection and IL-dump scripts used to locate the patch targets — useful if you
are porting this to a new RimWorld version.

## Changelog

- **v1.1** — option to keep carried items on disembark
- **v1.0** — three optional unload buttons

---

[简体中文 README](README.zh-CN.md)
