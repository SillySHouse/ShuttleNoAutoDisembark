# Just Stay in the Passenger Shuttle

Provides fine-grained control over passenger shuttle unloading. After landing, passengers and cargo stay aboard by default; automatic unloading of cargo and passengers can be enabled separately for your colony and for other maps, and buttons are provided to unload all passengers or all cargo.

RimWorld **1.6 / 1.7**. Requires [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077).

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
| **Colony / away auto-unload settings** | Two buttons: one for landings on your colony (home) map, one for everywhere else. Clicking one expands two toggle buttons — auto unload cargo, auto unload passengers (click again to collapse); the same four toggles are also in Mod Settings. After landing it runs the matching manual unload: cargo only, passengers only, or with both on *everything* (cargo and passengers together; vanilla only unloads colonists). Changes apply from the next landing. |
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

Game references come from the `Krafs.Rimworld.Ref` 1.6 NuGet package (restored from nuget.org via
`NuGet.config`); Harmony comes from `Source/ShuttleNoAutoDisembark/Libs/0Harmony.dll`. No local game
install is needed. Building against the 1.6 API on purpose: that DLL runs natively on 1.6 and through
1.7's compatibility layer.

```
dotnet build Source/ShuttleNoAutoDisembark/ShuttleNoAutoDisembark.csproj -c Release
```

Output lands in `Assemblies/ShuttleNoAutoDisembark.dll`.

`tools/` holds the reflection and IL-dump scripts used to locate the patch targets — useful if you
are porting this to a new RimWorld version.

## Changelog

- **v1.1** — option to keep carried items on disembark
- **v1.0** — three optional unload buttons

---

[简体中文 README](README.zh-CN.md)
