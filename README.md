# Astra for 7 Days to Die

A game integration that makes **Astra** better in 7 Days to Die. It runs on the Astra Unity foundation
([astra-bepinex](https://github.com/mihailinl/astra-bepinex)), which already draws her inside the
game, lit by its sun and hidden by its walls. This plugin adds what is specific to 7 Days to Die.

Only you see her. Single-player and co-op games without anti-cheat only.

## Install with Astra

Paste this repository's address into Astra's **Games** tab:

```
https://github.com/Fallen-J2/Astra7DaysToDie
```

Astra fetches the latest release's `astra-gi.zip`, installs it into a profile of its own and starts
7 Days to Die with it when you press Play.

## Parameters it sends

Her animation set reads these raw facts (pack authors: this is what you can react to):

| parameter | type | meaning |
|---|---|---|
| `speed`, `airborne` | float, bool | measured by the Astra foundation in every game |
| `swimming` | bool | the player is in water (`isInWater`) |
| `underwater` | bool | the player's head is under the water (`isHeadUnderwater`) |
| `crouching` | bool | the player is crouched (`bCrouching`) |
| `ladder` | bool | the player is on a ladder (`isLadderAttached`) |
| `in_vehicle` | bool | the player rides or drives something (`AttachedToEntity`) |

She follows the local player of the world (`World.m_LocalPlayerEntity`) through that player's own
camera, walks on the game's own solid layers (read from its `Constants`), and at night the game's sun
goes dark for her too (`SkyManager.sunIntensity`).

## What she says and does in the game (Astra Link)

When Astra starts the game with this integration (Astra's catalogue, or «Загрузить из папки» in
Developer Mode) and you switch its Link on, she is told what the world is like, reacts to what happens
to you, and can answer about it. She stays a look-and-talk companion:

| tool | what it answers |
|---|---|
| `move` | follow you, wait where she stands, or walk up to you |
| `get_status` | your health, stamina and water; the day, the hour, the biome; night, blood moon |
| `threats_nearby` | living zombies, animals and bandits around you: how many, the nearest, how far |

She is told, now and then, the day and hour, whether it is night or a blood moon, your health,
stamina and water, the biome you stand in and how many players are in the world. She is told when a
session starts or ends, when you are hurt badly, when you fall, when you die and when you are alive
again — those are her cues to comment, help, or just say something.

Every tool is a look or a word: she cannot mine, build, fight, loot, carry or use anything, and no
tool of hers is `danger = "game"`. That is also why she is always said to be *not alone* in the world:
Astra then refuses any world-changing tool this integration never declared.

Astra Link needs an Astra build with the link test stand; in a normal Astra the integration installs
and she is drawn and follows you, but she is told nothing and answers no tools.

## Other players do not see her

She is your picture of her, composited into your own camera and drawn only on your screen: the
foundation has no world entity for her, so nobody else in the game sees, hears or can touch her. A
companion other players see would be a networked entity in the game's own world — mods on every
client, a different and much larger project. This integration does not claim that.

## Build

```bash
bash tools/fetch.sh       # once: the pinned Astra SDK into nuget-local/, the foundation into foundation/
dotnet build -c Release   # → bin/Release/netstandard2.1/Astra7DaysToDie.dll and astra-item.json
bash tools/make-astra-gi.sh   # → astra-gi.zip, what a release carries
```

`GameDir` stays empty: the game's own types are reached by name through `Astra.Sdk.GameType`, so
this builds from public packages alone, in CI too. Commit `packages.lock.json`: CI restores exactly
those packages.

## Release

1. Bump the version in three places: `<Version>` in `Astra7DaysToDie.csproj`, `[integration].version`
   in `astra-gi.toml`, `version` in `astra-item.toml`.
2. Commit, then tag and push: `git tag v0.1.0 && git push origin v0.1.0`.
   `.github/workflows/release.yml` builds `astra-gi.zip`, attests it and attaches it to the tag's
   release.

A tag is final: Astra records each tag's zip by its digest. To fix anything, publish a new tag.

The attestation is GitHub's signed statement that this repository's `release.yml` made this exact
zip from the tagged commit. Astra's Workshop takes a release only with one, signed by that file: do
not rename or move the workflow, and keep its attestation step and its permissions. A zip attached
by hand (`gh release create … astra-gi.zip`) has none and is refused.

Astra's Workshop checks every release's `astra-gi.toml`. Keep its `[integration.loader]` table (it
names `winhttp.dll`, the one file placed beside the game's program that the game loads by itself)
and its `[integration.capabilities]` table (it says this integration receives the avatar bridge's
token), and keep the `id` under a prefix of your own: `astra.` and `minice.` are reserved for
Astra's own integrations. A release without the two tables, or with a reserved id, is refused.

A newer foundation for your players: `tools/fetch.sh` says how to move to it.

## Rules of the road

- Send raw facts (`climbing = true`), never animation names for movement: her animation set decides
  what a fact looks like, and a pack author can change it without touching code.
- Never touch rendering, the socket or the frame ring. The foundation owns them; if you need
  something from them, open an issue on the foundation.
- Never put the game's files, or code decompiled from it, in this repository or its zip.
- Single-player and co-op games without anti-cheat only.

The full guide: [Write a game integration](https://github.com/mihailinl/astra-bepinex/blob/main/docs/WRITE-AN-INTEGRATION.md).
