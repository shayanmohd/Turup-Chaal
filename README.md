<div align="center">

<img src="docs/banner.png" alt="Turup Chaal" width="820">

# Turup Chaal

**A complete, shipped 4-player online multiplayer card game for Android, built solo in Unity and C#.**

Turup Chaal (also known as Court Piece or Rang) is a classic South Asian trick-taking card game. This repository contains the full source of a production title published on Google Play: an authoritative rules engine, host-authoritative online multiplayer, a code-generated interface, a procedural card-art pipeline, and a fully automated signed-build pipeline.

![Unity](https://img.shields.io/badge/Unity-2022.3_LTS-000000?logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/C%23-5.7k_lines-239120?logo=csharp&logoColor=white)
![Photon](https://img.shields.io/badge/Multiplayer-Photon_PUN2-1f6feb)
![Android](https://img.shields.io/badge/Platform-Android_(IL2CPP)-3ddc84?logo=android&logoColor=white)
![Status](https://img.shields.io/badge/Status-Published_on_Google_Play-b4892a)

</div>

<table>
<tr>
<td align="center"><img src="docs/menu.png" width="240"><br><sub>Main menu</sub></td>
<td align="center"><img src="docs/trump.png" width="240"><br><sub>Trump selection</sub></td>
<td align="center"><img src="docs/gameplay.png" width="240"><br><sub>Live trick play</sub></td>
</tr>
</table>

## What it is

A full two-versus-two trick-taking game. Four players form two teams. The trump caller picks a trump suit ("turup") from their first five cards, the rest of the deck is dealt in the traditional 5-4-4 pattern, and the two teams battle through the hand. The first team to seven tricks wins. You can play a single-device practice match against three seats, or create a private online room and play with three friends over a shared six-character code.

## Engineering highlights

These are the parts worth a closer look if you are evaluating the code.

- **A rules engine with zero engine dependencies.** All game logic (dealing, trump validation, follow-suit enforcement, trick resolution, scoring) lives in `Assets/Scripts/Core` as plain C# with no reference to `UnityEngine` types. It is deterministic (seeded shuffles), event-driven, and reads like a spec. The exact same engine instance is the source of truth in both local play and as the host authority online.

- **Host-authoritative multiplayer that never trusts the client.** In an online room, one peer runs the authoritative engine. Every other client sends typed intents (join, select trump, play a card); the host validates each one against the rules and only then applies it and broadcasts the result. See the anti-cheat design below.

- **Server-side state redaction (anti-cheat by construction).** Snapshots are redacted per recipient before they are sent. Each client receives a game state containing only its own hand; opponents' cards and the undealt deck are stripped out on the host. A modified client cannot reveal what it was never sent.

- **The entire scene and interface are generated from code.** There is no hand-wired scene. An editor script (`SceneAutoWire`) builds every panel, button, and layout, and wires all component references programmatically. This keeps the interface diffable in version control and reproducible from a single command.

- **Procedural card art and a headless build pipeline.** Card sprites are generated in-editor, and a single pipeline entry point imports art, builds the scene, configures Android player settings, and produces a signed App Bundle without opening the editor.

- **Shipped, not a prototype.** Published to production on Google Play across 177 countries, built for ARM64 and ARMv7 with IL2CPP.

## How online multiplayer works

```
  Client B                     Host (room master)                  Client C
  --------                     ------------------                  --------
  tap card  --- PlayCardIntent -->  TurupGameManager
                                    validate against rules
                                    apply move, advance turn
                                    build redacted snapshot
                                    per player
             <-- your-hand-only --  broadcast  -- your-hand-only -->
  render                                                            render
```

- The room master holds the only authoritative `RoomState`.
- Non-host clients never mutate game state directly. They raise intents over Photon; the host is the single writer.
- Before broadcasting, the host clones the state and clears every hand except the target player's, plus the remaining deck and any private trump-choice cards. Each client is sent a view of the game that contains nothing it should not know.
- The same code path also handles graceful failures: a host or player leaving mid-match ends the match cleanly for everyone rather than leaving a stalled table.

## Architecture

The codebase is organized by responsibility, with a strict rule that the core logic stays free of engine and network concerns.

| Layer | Location | Responsibility |
|------|----------|----------------|
| Core | `Assets/Scripts/Core` | Authoritative rules engine and data models. Pure C#. |
| Networking | `Assets/Scripts/Networking` | Host-authoritative Photon sync, intents, per-player redaction. |
| Local | `Assets/Scripts/Local` | Single-device pass-and-play bootstrap. |
| UI | `Assets/Scripts/UI` | Screen routing, HUD, and object-pooled card rendering. |
| Bootstrap | `Assets/Scripts/Bootstrap` | Startup composition and dependency wiring. |
| Editor | `Assets/Editor` | Code-generated scene, procedural card art, and the signed-build pipeline. |

The core engine communicates outward only through events (`OnStateChanged`, `OnRuleViolation`). The UI, the local bootstrap, and the online orchestrator all subscribe to the same engine, which is why one rules implementation serves every mode.

## Project structure

```
Assets/
  Scripts/
    Core/          TurupGameManager (rules), TurupModels (state)
    Networking/    PhotonRoomGateway, TurupOnlineOrchestrator, TurupNetEvents
    Local/         LocalPassAndPlayBootstrap
    UI/            TurupAppController, GameUIManager, CardVisual, CardVisualPool
    Bootstrap/     AppBootstrap, GameSystemsAutoInstaller
    Config/        LowMemoryGuard
    Ads/           AdMobService (optional, disabled in the shipped build)
  Editor/          SceneAutoWire, FullPipeline, BuildAAB, PlayerSettingsConfigurator,
                   CardArtGenerator, RealCardImporter
  Plugins/Android/ Gradle and manifest templates
  Resources/       Generated card sprites
ProjectSettings/   Unity project configuration
```

## Tech stack

- **Engine:** Unity 2022.3 LTS
- **Language:** C# (roughly 5,700 lines of first-party code)
- **Scripting backend:** IL2CPP, targeting ARM64 and ARMv7
- **Multiplayer:** Photon PUN2 (Realtime)
- **Platform:** Android, distributed as a signed Android App Bundle

## Building it yourself

This repository intentionally excludes third-party SDKs and all signing material. To build:

1. Open the project in **Unity 2022.3 LTS**.
2. Import **Photon PUN2** from the Unity Asset Store and paste your own Photon App ID into the PUN wizard. The networking layer compiles to a safe no-op stub until Photon is present.
3. From the editor menu, run the **Turup Chaal** build steps (generate sprites, build the scene, configure Android settings), or build the scene manually.
4. Provide your own Android keystore to sign a release build.

Local practice mode runs without Photon or any online setup.

## Notes

- Designed, engineered, and shipped end to end as a solo project.
- Third-party SDKs (Photon, and an optional and currently disabled AdMob integration) are not redistributed here; import them separately.
- No signing keys, passwords, or account identifiers are included in this repository.

## License

Released under the MIT License. See [LICENSE](LICENSE).
