# Cold look, round 2, 2026-12-30
Reviewer: a new independent agent without project history; saw 17 unlabelled pictures. Order: q01 unlock, q02 hud_siege, q03 settings, q04 book_looks, q05 map, q06 leave_run, q07 hud_draft, q08 buy_look, q09 language, q10 result_win, q11 book, q12 scout, q13 pause, q14 result_loss, q15 idle_claim, q16 hud_field, q17 help_offer.
Full reply, unchanged:

COLD VISUAL REVIEW, q01.png to q17.png. All 17 pictures were opened and judged by eye only, as still images. No pixel or contrast measurements were made. Coordinates are approximate, in the 1080 x 2340 pictures.

## 1. What each picture is about, and what the player does next

- **q01**: A new unit, the Fire Mage, has come out of a crate. Tap "Welcome". That word reads as a greeting, not clearly as a button that continues.
- **q02**: A battle in progress at a blue-roofed fort. Four green units are bottom left and a ring on the gate seems to show fort health or progress. The player watches or pauses. No enemy is visible, so I am guessing at the state.
- **q03**: Settings, with sound and music on and vibration off. Flip a strap, open Language, or Close.
- **q04**: A shop or wardrobe of cosmetic looks, with "Grove banner" selected. Tap "Use this look".
- **q05**: Campaign map with a winding route of forts and the current fort flagged. Tap "Next fort".
- **q06**: Confirmation for leaving a battle. Choose "Stay" or "Leave battle".
- **q07**: Preparation before a battle. Place troops from the tray on the tiles, then tap "Fight".
- **q08**: Confirmation of buying the Crystal fort for 600 of 840 coins. Tap "Trade" or "Keep my coins".
- **q09**: Language choice, English selected. Tap a plaque or go back.
- **q10**: Victory: two of three stars, +25 coins. Tap "Next fort", or replay, or go to the map.
- **q11**: Troop collection, with the locked Phoenix selected. Browse, or switch to Looks.
- **q12**: Scouting before a fight: enemy layout, weakness Frost, Frost banner chosen. Tap "March".
- **q13**: Paused battle. Tap "Resume" or "Leave battle".
- **q14**: Defeat, 38% done. Tap "Try again" or go to the map.
- **q15**: Coins earned while away: 120. Tap "Collect".
- **q16**: A "Field battle" starting or running: three fire mages against a tree creature and an archer. Watch or pause. Nothing says whether the player should act.
- **q17**: A hint: merge two matching troops into a stronger one. Tap "Show me".

## 2. What looks generated, default, unfinished or out of place (worst first)

1. **q07, troop prices in the tray (right of each coin, about x 355, 655 and 960, y 1975).** The "1" is dark blue-green on dark brown and almost invisible. It looks like a wrong text colour nobody checked. It is the key number on the screen.
2. **q02, q07, q16, the battlefield.** Large flat single-green ground, plain beige rectangles for the path with hard square ends, and identical bevelled tiles. The cross-path at y 1350-1485 (q02, q16) simply stops at both sides. It looks like a blocked-out level, far below the finish of the figures and wooden UI. In q02 and q16 the bottom 300 px is also empty green.
3. **q16 and q13, see-through units.** Two of the three mages and both enemies are washed out and translucent, while the front mage is solid. It could mean dead, stunned, arriving or a rendering fault. Nothing explains it. In q06 the same ghosts sit behind the dialog.
4. **q02, unit cluster bottom left (x 80-550, y 1340-1780).** Units overlap each other, their neighbours' health bars and the tiles. The front-left tree covers the stone creature. One unit stands on a grey tile that otherwise looks locked. It reads as a pile, not a formation.
5. **q12, mixed drawing styles on one screen.** The three banners (y 1480-1830) are flat vector shapes with outlines, the troops are shaded 3D renders, and the fort sketch (y 485-640) is bare uniform line work like a placeholder icon. The red ring on the sketch circles an empty bit of wall, so its meaning is unclear.
6. **The same desk background on q01, q03, q04, q08, q09, q11, q12, q15.** Brush, pale cube, compass and teal cloth are in exactly the same places every time. The panels cut across the brush in q04, q09, q11 and q12, and across the cube in q04, q09 and q11. The pale cube (right edge, y 1305) is an unidentifiable blank block that looks like a default primitive. The compass looks tappable, but nothing suggests it does anything.
7. **q05, bottom left.** The coin pouch sits directly on top of the compass and hides its ring. This looks like a collision of a button with background decoration. On the right, the miniature box (x 947, y 1990) has a blank white label and twelve empty cells. Neither object has a label, so both look unfinished as buttons.
8. **q10 and q14, scene behind the result.** Victory and defeat show the same intact scene: closed or hidden gate, both defenders standing, both mages unharmed. "Fort captured" is contradicted by the living defenders beside the banner. The result looks pasted over a preparation screen.
9. **q06, the letter.** The marching figures are flat clip-art silhouettes, and the red map pin is a modern navigation-app symbol in a medieval toy world. The string (y 893) starts abruptly inside the left edge, and its loose ends look like bent sticks. The lower fifth of the paper is empty.
10. **q15, the pouch.** Very coarse polygon silhouette, a bulging body with a single bead in the middle that reads as a belly with a navel, and coins lying on a flat brown disc rather than in a bag. It is the hero object of the screen and much rougher than the figures.
11. **q08, the scale.** The fort does not sit in the left pan. It floats in front, is wider than the pan and tilts differently from it. The pan strings disappear behind it. The price tag is hung on the scale's foot at an arbitrary spot.
12. **q05, the map paper.** An empty beige sheet with no terrain, only castles and dashes. The simple two-tower castle (three times along the route) is clearly cruder than the detailed ones. On the faded forts the route dashes show through the buildings. The flag hovers above the current fort instead of being planted in it.

Smaller remarks outside the ranking: the tag string on every paper label (for example q03 "Language", q15) is a stiff angular diamond that looks like a stray arrowhead. q17 names "Nia" but shows no Nia. In q13 the hourglass lies across an enemy and the gate like a dropped object, and both bulbs are full white, so it reads poorly as sand.

## 3. Swap test: could sit in any other game unnoticed

- **Fully interchangeable:** q03 (settings), q09 (language), q15 (idle income).
- **Mostly interchangeable:** q08 (purchase; only the fort model is specific), q13 (pause; only the background is specific), q05 (a standard castle level map).
- **Partly interchangeable:** q01 (new unit reveal), q10 (standard three-star victory), q04 (standard cosmetic grid).
- **More tied to this game:** q07, q12, q17, q11, q14, q02, q16. Even there, the battlefield itself is generic low-poly fantasy.

## 4. No words test: not understandable with text blurred

- **q09**: Fails. A grid of identical red plaques with one gold, and no flag, globe or speech symbol.
- **q06**: Fails in the important part. Soldiers walking to a pin suggests "march on" or "travel", not "you will lose this attempt". The two choices cannot be told apart by meaning.
- **q16**: The state is unclear: ghosted units, no visible action. The title does not help much even when readable.
- **q02**: A fight is recognisable, but not who the opponent is, what the ring counts, or what the player should do.
- **q04**: A grid of things with prices is clear. That the button equips the banner is not. The tick on one item and the frame on another compete as "chosen".
- **q01**: Unit from a crate is clear. What the button does is not.
- **q13**: The hourglass suggests waiting or time running out more than pause. The buttons are not distinguishable by meaning.
- **q03**: The three rows work through icons and straps. The Language tag does not.
- **Understandable without words:** q05, q07, q08, q10, q11, q12, q14 (torn flag and partly filled ring), q15, q17 (merge drawing is clear).

## 5. Squint test: first thing seen is neither main action nor main content

- **q02**: The fort, with its red and white ring, dominates. The units are green on green and sink into the ground.
- **q16**: The big red roofs and the gold gate disc come first. The fighters are pale and washed out.
- **q07**: The red roofs come first. The troop tray, which is what the player needs, is a dark strip with tiny figures.
- **q13**: The white hourglass and the red roofs win over "Resume". The hourglass is neither content nor action. "Leave battle" is also brighter than "Resume".
- **q03**: The bright "Settings" title sheet is as strong as the options, with a large area for one word.
- **q04**: The large bright title sheet with two words comes first. The items for sale sit on near-black cells and recede.
- **q11**: Same as q04 but milder. The bright name sheet beats the figures, though it does carry content.
- **q06**: The illustration of the soldiers comes first, before the sentence stating the consequence.

In the remaining pictures (q01, q05, q08, q09, q10, q12, q14, q15, q17) the first thing seen is the main content or main action.

## 6. Questions that leave or spend something

- **q06 (leave battle):** Mostly no. "Stay" is larger, coloured, framed and lowest, nearest the thumb. But "Leave battle" is the brightest object in the lower half, and it stands in the same place as the "Leave battle" tag in q13. A double tap in q13 could go straight through the confirmation.
- **q08 (spend 600 coins):** Yes. "Trade" is the large teal framed button. "Keep my coins" is a smaller paper tag underneath. The spending answer is clearly the more inviting one. The price and balance are visible, but the remaining balance after the purchase is not shown.
- **q13 (pause, with a way out):** No. "Resume" is the stronger button. "Leave battle" is bright, but a confirmation appears to follow.
- **q04 (looks):** For the selected item the button only says "Use this look" and shows no price, so it does not look like spending. The coin balance is missing on this screen although two items carry prices.
- **q10 and q14 (go to map):** Nothing dangerous. The forward action is dominant.

## 7. Legibility: too small, too weak, touching or overlapping

- **q07**: The prices "1" in the tray are practically unreadable. The three tokens in the small box at top left (x 75-275, y 1862) are tiny, their inner symbol is unrecognisable, and the box overlaps the tray's corner fitting. The tray figures are small. The pause button touches the left tower's flagpole and roof.
- **q02**: Health bars and leaf symbols are tiny. The upper bars are overlapped by the units in front. The fire and frost emblems on the fort walls (x 218 and 863, y 700) are dark and weak, and the left one is nearly invisible.
- **q16**: Health bars and element symbols are very small. The bar of the rear left mage lies across the head of the front mage. The translucent units have weak contrast.
- **q12**: Element drops on the troop cards are small, pale and partly merge with the figure bases. The swords touch or cross the cell frames. The knights fill their cells to the edge. "Weakness" sits slightly higher than "Frost". The sketch is tight under "Scout report". "From fort 21" stands directly on the wood with a plank gap running through it.
- **q11**: "Joins at fort 9" is small and squeezed into the frame. The other four locked troops show no condition at all. The leaf symbols are dark on dark and weak. The bee silhouette touches its leaf symbol.
- **q10**: The points of the stars run up to the teal band, and the dashed third star overlaps it.
- **q05**: The earned stars under the forts are small and overlap each other, and the missing star is hard to tell from the others at a glance. The counters sit tight under the paper roll. The title nearly touches the crystal fort and its route. The upper forts are pale. The bottom-left fort and its stars nearly sit on the lower edge.
- **q09**: Labels sit visibly above the centre of their plaques. "Português (Brasil)", "Bahasa Indonesia" and "Phone language" almost reach the inner edge. The rings do not line up consistently with the bars they should hang from. The bottom row overlaps the lower frame bar.
- **q08**: The balance "840" lies across the edge of the cloth, with the coin half on wood and half on fabric. The fort covers the brush and the pan strings.
- **q04**: The selected tag "Looks" is greyer than the unselected "Troops", so the active tab looks disabled. The same happens in q11 with "Troops". The difference between the tick (in use) and the gold frame (selected) is not explained.
- **q03**: The vibration strap hangs over the edge of its plate, and the row sits close to the bottom edge of the sheet while the top has more air. On and off differ only in the strap shape, with no colour or word.
- **q14**: "38% done" crosses the fold line of the flag. Readable, but untidy. The ring shows three of eight segments, which matches.
- **q13 and q06**: The "Leave battle" tag covers the front mage, with his head and staff sticking out above it. In q13 the "Paused" sign covers the upper part of the gate disc.
- **q17**: Text is readable. The second line, "It is free and costs no stars", says the same thing twice. The crown overlaps the tip of the helmet.
- **q01 and q15**: Text is readable. The q01 name tag covers most of the crate front and sticks out past its right side.
