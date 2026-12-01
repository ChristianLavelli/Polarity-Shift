# Polarity Shift

**Shift your polarity. Change your approach. Survive the facility.**

A single-player sci-fi action game created by **Christian Lavelli** for **Game Off 2026**, exploring the theme **SHIFT** through positive and negative polarity.

Switch polarity to pass through matching barriers and fire opposite-polarity shots to damage enemies. Combine shooting, cover, stealth takedowns, and melee attacks across three levels.

## Gameplay

- **Polarity switching:** Change between positive and negative polarity to navigate barriers and fight enemies.
- **Combat and stealth:** Confront robots, turrets, and drones, or approach carefully and use stealth takedowns.
- **Rechargeable weapons:** Manage a shared battery reserve for both shot polarities.
- **Supercharge pickups:** Refill your battery and gain eight seconds of shooting without consuming charges.
- **Environmental interactions:** Climb ladders, clear the final level's fog, and reach the final terminal.

## Controls

| Input | Action |
| --- | --- |
| WASD / Arrow keys | Move |
| Mouse | Aim |
| Left mouse button | Shoot |
| Shift | Switch polarity |
| Q | Melee attack |
| E | Interact: cover, stealth takedowns, ladders, and terminal |
| P | Pause / Resume |

Melee attacks damage enemies regardless of polarity. Contextual prompts indicate when interactions are available.

## Theme: SHIFT

Shifting polarity changes how the player interacts with enemies and barriers. Matching a barrier's polarity allows passage, while opposite-polarity shots damage enemies.

The Shift key directly controls this central mechanic.

## Play

The Web build has been tested in a browser. A link to the playable itch.io version will be added after publication.

Keyboard and mouse are required.

## Built With

| Technology | Use |
| --- | --- |
| Unity 6.3 LTS — `6000.3.27f1` | Game engine |
| Universal Render Pipeline | Rendering and visual effects |
| Unity Input System | Player input |
| AI Navigation | Enemy navigation |
| Animation Rigging | Character aiming and poses |
| C# / ShaderLab / HLSL | Gameplay systems and custom rendering |

## Source Project

The repository includes:

- Gameplay and UI scripts.
- A custom fog navigation outline shader and Renderer Feature.
- Scenes and gameplay prefabs.
- Animator Controllers and Avatar Masks.
- Unity package dependencies and project settings.

**External assets are required to restore the complete Unity project.**

Third-party asset packages, external FBX models and animations, and selected edited audio and texture files are excluded. Opening the project without these dependencies will produce missing references.

Restoring the assets may require manually reassigning references, particularly where their GUIDs differ. The repository has not been verified as a standalone, reproducible build.

These source exclusions do not affect the separately distributed playable Web build.

## Credits

**Game development:** Christian Lavelli.

The game uses third-party environment art, character models, animations, UI assets, and audio. Asset credits are available in the game's Credits menu.

Third-party content remains subject to its respective licences. Any third-party files included in this repository retain their applicable licence and attribution requirements.
