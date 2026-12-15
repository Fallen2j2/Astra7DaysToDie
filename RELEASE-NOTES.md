# Astra for 7 Days to Die 0.1.0

Puts **Astra** in 7 Days to Die on the Astra Unity foundation (BepInEx 5). She stands in the
wasteland, lit by the game's own sun and hidden by its walls, and follows you, waits where you
leave her, or walks up when you call.

## What you get

- **Astra in the world.** The foundation draws her into your camera; this plugin gives her the
  facts specific to 7 Days to Die — speed, whether you are on the ground, in water, underwater,
  on a ladder, crouching — so her animation set reads the game correctly.
- **A companion brain.** She follows, stays or comes to you on her own.
- **Astra Link surface (declared).** Three tools (`move`, `get_status`, `threats_nearby`) and six
  events (session start/end, hurt, fell, died, revived) are described for when she runs on an
  Astra build with Link. See "Honest limits" below.

## Install

Paste this repository's address into Astra's **Games** tab:

```
https://github.com/Fallen-J2/Astra7DaysToDie
```

Astra fetches the latest release's `astra-gi.zip`, installs it into a profile of its own and
starts 7 Days to Die with it when you press Play.

## Honest limits

- **Only you see her.** She is composited into your own camera and drawn on your screen alone;
  other players in a co-op game never see, hear or can touch her. A companion others see would be
  a networked entity in the game's world — a different, much larger project.
- **Astra Link needs a debug Astra build.** The comments and in-game help that Link enables are
  only wired up on Astra's link test stand, which a normal Astra install does not have. Without
  it, this release is her presence in the world only.
- **No anti-cheat.** Single-player and co-op games without anti-cheat. The game ships its own
  Easy Anti-Cheat launcher; this integration runs the plain `7DaysToDie.exe` and never enables
  EAC.
- **A release is final.** Astra records each tag's zip by digest; fix anything by publishing a
  new tag.

## Verify it yourself

```bash
gh attestation verify astra-gi.zip --repo Fallen-J2/Astra7DaysToDie \
  --signer-workflow Fallen-J2/Astra7DaysToDie/.github/workflows/release.yml
```
