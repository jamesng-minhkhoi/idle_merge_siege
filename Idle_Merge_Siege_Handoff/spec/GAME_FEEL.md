# Game feel and effects
Status: DRAFT — project-specific handoff, not verified production evidence
Effects are part of the design, not decoration added at the end. Fill one row per event before building it, renamed to this game's own events (`spec/GAME_PROFILE.md`); add rows the game needs and write `none: reason` in a row whose event cannot happen, and fill every other cell (`Capture` follows when the build exists); `qa/MATURITY_SCORECARD.csv` rows FX1 to FX3 are judged against this table.

| Event | What the player sees | Hears | Feels (vibration, camera, short pause) | Length | Priority when busy | Reduced-motion version | Capture |
|---|---|---|---|---|---|---|---|
| Core action performed: small, normal, best possible | Ghost preview, slot pulse, distinct merge tier glow | Recorded soft wood tap / merge chime | Small haptic on drop, stronger on merge | 80–400ms | Input highest | Tint + icon only | Pending GS |
| Core action succeeds: easy, hard and hardest case | Tier marker ticks, short warm sparkle | Specific recorded merge variation 4+ | One light haptic; no camera for routine | 180–450ms | Merge above ambient | Instant scale/tier label | Pending GS |
| Payoff: once, several in a row, the biggest one | Gate miniature unfolds, banner and stars | Original licensed short resolution cue | Haptic success, tiny pause | 0.5–1.5s | Result > reward > ambient | Static banner/stars | Pending GS |
| Setback: small, nearly lost, lost | Invalid drop returns; readable why, fail result | Soft refused drop / subdued setback cue | No punitive buzz; short pause | 150–800ms | Warning highest | Outline + text | Pending GS |
| Pressure announced, arrives, avoided or solved | Enemy affinity and seal warning, shape icons | Muted warning cue distinct from reward | Optional brief haptic | 150–500ms | Warning > effects | Icon remains | Pending GS |
| Reward earned, counted, opened | Coins count to new balance, no pop-up chain | Recorded coin rattle variations | Single small pulse | 0.3–0.7s | No interruptions | Instant number | Pending GS |
| Upgrade chosen, combination completed | Tier/trait icon fills; combo ribbon | Specific layered recorded cue | Medium haptic | 200–500ms | Only newly activated state | Static badge | Pending GS |
| Unit of play completed, first time, new record | Chapter flag unfolds; best result badge | Success stinger, optional hub transition | Small celebration vibration | 0.6–1.4s | Results hold | Instant panel | Pending GS |
| Button pressed, refused, screen opened | Material relief changes, disabled explanation | Soft click, error sound distinct | No vibration on disabled | 80–120ms | Immediate | Color and text | Pending GS |
| Nothing happening: home screen, setting, focus | Trees sway, tiny banner idle; no distracting motion | Original low-intensity licensed loop and ambience | none: calm | Loop | Lowest | Static world + sound controls | Pending GS |

Every important event needs four parts, or a written reason for leaving one out: **anticipation** (something shows it is about to happen), **the moment** (a clear change of shape, light or position), **the reaction** (what was touched answers), and **the after-effect** (something stays a moment, then clears). Picture, sound and vibration grow together with the size of the event. Compare small, medium and large side by side: a player must be able to rank them with the sound off, and again with the picture off.

Choose the material from the game's own world and mood. A physical action game may need flash, flying pieces, smoke and a low thump; a word game may need a crisp click, a small lift and a warm chord. Loud is not the same as good: the target is the feel of the closest leading games, not the largest effect.

Rules
- Progress must be visible: what the player has gained changes what they see, not only a number.
- Camera shake is short, fades fast, and can be switched off. Short pauses are used for the biggest events only.
- Warnings always draw above rewards and decoration. No full-screen flashing.
- Set a limit on effects at once, then test at that limit on the slowest phone.
