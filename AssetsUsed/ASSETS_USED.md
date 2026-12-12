# Assets used in Notebook Hoops

Every asset the game uses, grouped by type. The right-hand column says where it appears in the Unity **Hierarchy**
(names there are written as `Label [asset path]`, so you can read the asset off the object name).

| Asset | Where it is used (Hierarchy path) |
|---|---|
| `sprites/ball_256.png` | World > Ball (SpriteRenderer); UI Stage > HUD > Shots icons (Image) |
| `sprites/ball_shadow.png` | World > Ball Shadow |
| `sprites/eraser.png` | World > Gameplay Only > Eraser (levels 4+ / Endless tier 3) |
| `sprites/hoop_backboard.png` | World > Hoop > Backboard |
| `sprites/hoop_rim_back.png` | World > Hoop > Rim (back) |
| `sprites/hoop_net.png` | World > Hoop > Net Pivot > Net |
| `sprites/hoop_rim_front.png` | World > Hoop > Rim (front) |
| `sprites/wind_squiggle.png` | UI Stage > HUD > wind indicator (3 squiggles) |
| `ui/paper_tile_64.png` | World > Notebook Page > Paper (tiled) |
| `ui/margin_line.png` | World > Notebook Page > Margin Line |
| `ui/punch_hole.png` | World > Notebook Page > Punch Hole x3 |
| `ui/coffee_ring.png` | World > Notebook Page > Coffee Ring |
| `ui/title_underline.png` | UI Stage > Title > titleText > Title underline |
| `ui/sticky_note_9slice.png` | Play button, level note, Endless card, pause/done/exit cards |
| `ui/tape.png` | Tape on sticky notes (pause, done, level tip note) |
| `ui/button_outline_9slice.png` | Outline buttons (Settings, Exit, back, Restart, Menu...) and the HUD hint pill |
| `ui/button_ink_9slice.png` | Filled buttons (Resume, Next level, Try again, Exit) |
| `ui/button_circle.png` | Round buttons: pause, mute, volume - and + |
| `ui/index_card_9slice.png` | Level select cards |
| `ui/icon_pause.png` | HUD pause button |
| `ui/icon_sound.png` | HUD mute button (sound on) |
| `ui/icon_muted.png` | HUD mute button (muted) |
| `ui/score_box.png` | HUD score boxes, settings/pause checkbox, Out-of-shots boxes and card |
| `ui/check.png` | Red tick in score boxes and mute checkbox |
| `ui/star_filled.png` | Level-complete stars |
| `ui/multiplier_badge.png` | Endless HUD streak badge |
| `ui/hatch_orange_tile.png` | Volume slider fill (tiled) |
| `fx/aim_dot.png` | Aim preview dots (replaced at runtime by a crisp procedural dot of the same size) |
| `fx/dash_segment.png` | Hoop track line and drag band (tiled) |
| `fx/confetti_star.png` | Level-complete confetti |
| `fx/confetti_sparkle.png` | Level-complete confetti |
| `fx/confetti_dot.png` | Level-complete confetti |
| `fx/confetti_check.png` | Level-complete confetti |
| `fx/confetti_squiggle.png` | Level-complete confetti |
| `audio/bgm.mp3` | Audio > Music (bgm) - loops from launch |
| `audio/sfx_click.wav` | Audio > SFX click - every button press |
| `audio/sfx_shoot.wav` | Audio > SFX shoot - plays when a basket is scored |
| `audio/sfx_rim.wav` | Audio > SFX rim - ball hits the rim |
| `audio/sfx_block.wav` | Audio > SFX block - eraser blocks the ball |
| `audio/sfx_land.wav` | Audio > SFX land - new ball lands |
| `audio/sfx_miss.wav` | Audio > SFX miss - missed shot |
| `audio/sfx_win.wav` | Audio > SFX win - level cleared |
| `audio/sfx_lose.wav` | Audio > SFX lose - out of shots |
| `audio/sfx_wind.wav` | Audio > Wind Loop - loops while wind blows (level 5, Endless tier 4+) |
| `fonts/PatrickHand.ttf` | All body text (Text components) |
| `fonts/PermanentMarker.ttf` | Headings: title, level names, popups |
| `cursor/cursor.png` | Mouse cursor (Cursor.SetCursor at launch) |
| `icon/app_icon.png` | Windows exe / player icon (Player Settings) |

Not shipped because the game does not use them: `cross.png`, `motion_lines.png`, `star_empty.png`, `sfx_swish.wav`.

Sound sources: the shoot, rim, block, click, wind and music sounds were chosen by the project owner; the remaining sounds, the sprites, UI art and confetti come from the design handoff. Fonts: Patrick Hand and Permanent Marker (Google Fonts). Check each source's licence before reusing outside this project.
