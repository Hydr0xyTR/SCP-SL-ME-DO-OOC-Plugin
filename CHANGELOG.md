# Changelog

All notable changes to **SCP-SL-Roleplay-Chat** will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2026-12-06

### Added
- Initial public release for **SCP: Secret Laboratory 14.2.8**, **EXILED 9.15.2**, and **LabAPI 1.1.7.0**.
- Client console commands `.me`, `.do`, and `.ooc` (case-insensitive) via `CommandSystem.ClientCommandHandler`, keeping messages out of global game chat.
- Bottom-left Roleplay HUD with dark-theme palette and distinct per-part coloring:
  - Gold player names (`#E9C46A`)
  - Light blue `ME` tag (`#56B4E9`)
  - Lavender purple `DO` tag (`#B39DDB`)
  - Soft crimson `OOC` tag (`#C96B72`)
  - Off-white message text (`#F1F3F5`)
- Shared 3-second spam cooldown across `.me`, `.do`, and `.ooc` with per-player remaining time feedback and automatic disconnect cleanup.
- Single centralized per-player HUD container combining all active messages with real line breaks, vertical spacing, automatic word wrapping, oldest-top/newest-bottom ordering, and independent per-message lifetimes driven by a single next-expiry scheduler (no idle polling loop).
- Strict Spectator isolation across command execution, recipient distribution, HUD rendering, and mid-round role changes (`Spectator`, `Overwatch`, `Filmmaker`, `None`, `Destroyed`, or dead players cannot send or view any RP messages, and their HUD is cleared immediately upon entering Spectator).
- Dual HUD backend support: automatic `HintServiceMeow` integration (`Auto`) for clean multi-plugin HUD coexistence, plus a built-in `NativeHint` fallback when HintServiceMeow is not installed.
- Empty and whitespace-only command validation with private usage hints (`Kullanım: .me ...`, `.do ...`, `.ooc ...`).
- Rich-text / TMP tag and format-brace sanitization with full Turkish character (`ĞÜŞİÖÇğüşıöç`) support.
- Full YAML configuration (`Config.cs`) with English descriptions, color validation, and runtime `reload configs` support.
- Automated xUnit test suite covering commands, stacking, independent expiration, spectator isolation, sanitization, and config validation.
