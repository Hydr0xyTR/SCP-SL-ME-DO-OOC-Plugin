[English](README.md) | [Türkçe](README.tr.md)

# SCP:SL Roleplay Chat (`ME` / `DO` / `OOC`)

[![Build and Test](https://github.com/Hydr0xyTR/SCP-SL-ME-DO-OOC-Plugin/actions/workflows/ci.yml/badge.svg)](https://github.com/Hydr0xyTR/SCP-SL-ME-DO-OOC-Plugin/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![EXILED](https://img.shields.io/badge/EXILED-9.15.2-orange.svg)](https://github.com/ExMod-Team/EXILED)
[![LabAPI](https://img.shields.io/badge/LabAPI-1.1.7.0-lightgrey.svg)](https://github.com/northwood-studios/LabAPI)

A lightweight, modular **EXILED** plugin for **SCP: Secret Laboratory** that adds `.me`, `.do`, and `.ooc` roleplay chat commands rendered onto a dedicated, non-overlapping **bottom-left HUD** with strict spectator isolation.

---

## Target Environment

| Component | Target Version |
| --- | --- |
| **SCP: Secret Laboratory** | `14.2.8` |
| **EXILED** | `9.15.2` |
| **LabAPI** | `1.1.7.0` |
| **Runtime** | `.NET Framework 4.8` |

---

## Key Features

- **Three Dedicated Roleplay Commands (Case-Insensitive & Shared 3s Cooldown)**:
  - `.me <action>` — In-character action description (Light Blue `ME` tag)
  - `.do <description>` — In-character scene/state description (Lavender Purple `DO` tag)
  - `.ooc <message>` — Out-of-character chat (Soft Red `OOC` tag)
  - Executed via `CommandSystem.ClientCommandHandler` (`~` client console) and rendered **exclusively on the custom HUD** — never leaked into global game chat.
  - Shared per-player spam cooldown (default: `3` seconds across `.me`, `.do`, and `.ooc`), with private remaining-time feedback (`Bir mesaj daha göndermek için 2 saniye beklemelisin.`).
- **Clean Bottom-Left HUD Layout**:
  ```text
  PlayerName  ME   Knocks firmly on the heavy door.
  PlayerName  DO   The door appears reinforced and locked.
  PlayerName  OOC  Welcome to the server!
  ```
  - Player names in **gold** (`#E9C46A`)
  - Distinct bold tag coloring (`ME` `#56B4E9` light blue, `DO` `#B39DDB` lavender purple, `OOC` `#C96B72` muted crimson red)
  - Message body in **off-white** (`#F1F3F5`), normal weight, styled separately from the tag
- **Zero-Overlap Message Stacking & Independent Lifetimes**:
  - Oldest messages stay at the top; newest messages appear at the bottom.
  - Long messages are automatically word-wrapped into line-bounded rows so consecutive messages never collide.
  - Each message tracks its own independent expiration timestamp via a single next-expiry MEC callback (no idle `while(true)` polling loops).
  - When an older message expires or is cleared, remaining messages smoothly reflow.
- **Strict Spectator Isolation**:
  - `Spectator`, `Overwatch`, `Filmmaker`, unspawned (`None`/`Destroyed`), and dead players **cannot send** `.me`, `.do`, or `.ooc` and **cannot receive or view** any messages.
  - Spectator eligibility is enforced at command execution, recipient distribution, and HUD render time.
  - Switching to Spectator mid-round clears the player's HUD immediately (and optionally clears their previously authored HUD entries).
  - Respawning into an active role immediately restores command access and visibility for new messages without leaking messages sent while spectating.
- **Coexistence & Security**:
  - **Dual HUD Backend (`hud_backend: Auto`)**: Automatically integrates with `HintServiceMeow` (`v5.5.x`) when installed to prevent hint overrides/overlaps with other plugins, and seamlessly falls back to `NativeHint` (`Player.ShowHint`) when HintServiceMeow is absent.
  - **Rich-Text & Injection Protection**: Neutralizes `<`, `>`, `{`, `}`, and control/format characters while preserving full **Turkish (`ĞÜŞİÖÇğüşıöç`)** and Unicode Latin support.
  - **Empty Message Validation**: Sending `.me`, `.do`, or `.ooc` with empty or whitespace-only text sends a private usage hint only to the sender.

---

## Commands & Usage

Open the in-game client console (`~` / `` ` ``) while alive in an active role:

| Command | Example | Empty-Input Usage Hint (Private) |
| --- | --- | --- |
| `.me <text>` | `.me Kapıya Yumruk Atar.` | `Kullanım: .me Kapıya Yumruk Atar.` |
| `.do <text>` | `.do Kapı Sağlam Görünüyor.` | `Kullanım: .do Kapı Sağlam Görünüyor.` |
| `.ooc <text>` | `.ooc Sunucuya Hoş Geldiniz!` | `Kullanım: .ooc Sunucuya Hoş Geldiniz!` |

Commands are case-insensitive (`.me`, `.ME`, `.Me`, `.do`, `.DO`, `.ooc`, `.OOC`).

---

## Installation

1. Download `RoleplayChat.dll` (or `SCP-SL-Roleplay-Chat-v1.0.0.zip`) from the [GitHub Releases](https://github.com/Hydr0xyTR/SCP-SL-ME-DO-OOC-Plugin/releases) page.
2. Place `RoleplayChat.dll` into your server's EXILED plugins directory:
   - **Windows**: `%AppData%\EXILED\Plugins\RoleplayChat.dll`
   - **Linux**: `~/.config/EXILED/Plugins/RoleplayChat.dll`
3. *(Recommended for multi-plugin HUD compatibility)* Install [HintServiceMeow](https://github.com/MeowServer/HintServiceMeow/releases) (`HintServiceMeow.dll`) in `EXILED/Plugins/` (or `EXILED/Plugins/dependencies/`). If you do not use HintServiceMeow, `RoleplayChat` automatically uses its built-in `NativeHint` fallback.
4. Restart the server once to generate the configuration file.
5. Edit the generated config if needed:
   - **Windows**: `%AppData%\EXILED\Configs\Plugins\roleplay_chat\<port>.yml` (or your server port config)
   - **Linux**: `~/.config/EXILED/Configs/Plugins/roleplay_chat/<port>.yml`

See [config/default-config.yml](config/default-config.yml) for a full reference configuration.

---

## Configuration

| Key | Default | Description |
| --- | --- | --- |
| `is_enabled` | `true` | Enables or disables the plugin. |
| `debug` | `false` | Enables verbose debug logging. |
| `message_duration` | `5` | Seconds each message stays visible on the HUD. |
| `max_messages` | `6` | Maximum simultaneous messages on the HUD. |
| `hud_x` | `0` | Horizontal bottom-left HUD coordinate offset. |
| `hud_y` | `860` | Vertical anchor coordinate for the newest (bottom) line. |
| `font_size` | `22` | HUD text font size. |
| `line_spacing` | `8` | Extra vertical spacing between HUD lines. |
| `max_message_length` | `160` | Maximum characters allowed per message. |
| `max_chars_per_line` | `52` | Maximum characters per line before automatic wrapping. |
| `player_name_color` | `#E9C46A` | Hex color for player names (gold). |
| `me_tag_color` | `#56B4E9` | Hex color for `ME` tag (light blue). |
| `do_tag_color` | `#B39DDB` | Hex color for `DO` tag (lavender purple). |
| `ooc_tag_color` | `#C96B72` | Hex color for `OOC` tag (muted crimson red). |
| `message_color` | `#F1F3F5` | Hex color for message text (off-white). |
| `bold_tags` | `true` | Render `ME`/`DO`/`OOC` tags in bold. |
| `enable_me` / `enable_do` / `enable_ooc` | `true` | Independently enable or disable each command. |
| `show_me_messages` / `show_do_messages` / `show_ooc_messages` | `true` | Independently toggle HUD visibility per message type. |
| `clear_player_messages_on_spectator` | `true` | Clear a player's previously sent HUD messages when switching to Spectator. |
| `me_range` / `do_range` / `ooc_range` | `0` | Optional distance limit in meters (`0` = server-wide to active players). |
| `command_cooldown_seconds` | `3` | Shared cooldown in seconds across `.me`, `.do`, and `.ooc` per player (`0` = disabled). |
| `hud_backend` | `Auto` | `Auto`, `HintServiceMeow`, or `NativeHint`. |

---

## Building & Testing from Source

Requires the **.NET SDK** (`.NET 8` or newer) and SCP:SL Managed reference assemblies (`Assembly-CSharp-firstpass.dll`, `UnityEngine.CoreModule.dll`, `UnityEngine.PhysicsModule.dll`, `Mirror.dll`):

```powershell
# Point EXILED_REFERENCES to your server's SCPSL_Data\Managed folder (or .references\)
$env:EXILED_REFERENCES = "C:\Path\To\Server\SCPSL_Data\Managed"

dotnet restore RoleplayChat.sln
dotnet build RoleplayChat.sln -c Release --no-restore
dotnet test RoleplayChat.sln -c Release --no-build --verbosity normal
```

The compiled plugin DLL is output to `src/RoleplayChat/bin/Release/RoleplayChat.dll`.

---

## Project Structure

```text
SCP-SL-Roleplay-Chat/
├── .github/
│   ├── ISSUE_TEMPLATE/
│   ├── PULL_REQUEST_TEMPLATE.md
│   └── workflows/ci.yml
├── config/
│   └── default-config.yml
├── src/RoleplayChat/
│   ├── Commands/
│   ├── Core/
│   ├── Events/
│   ├── Hud/
│   ├── Config.cs
│   ├── Plugin.cs
│   └── RoleplayChat.csproj
├── tests/RoleplayChat.Tests/
├── CHANGELOG.md
├── LICENSE
├── README.md
├── README.tr.md
└── RoleplayChat.sln
```

---

## License

Licensed under the [MIT License](LICENSE) — Copyright (c) 2026 **Hydr0xy**.
