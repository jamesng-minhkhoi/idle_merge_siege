# Cold look, round 1, 2026-12-30
Reviewer: an independent agent without project history; saw 16 unlabelled pictures. Order: p01 result_loss, p02 scout, p03 hud_draft, p04 pause, p05 book, p06 settings, p07 unlock, p08 map, p09 language, p10 help_offer, p11 hud_siege, p12 leave_run, p13 result_win, p14 buy_look, p15 idle_claim, p16 hud_field.
Full reply, unchanged:

COLD VISUAL REVIEW, p01 to p16
Basis: only the 16 still pictures. I opened all of them and nothing else. Motion, sound and tap behaviour cannot be judged from stills. Positions are approximate pixels in the 720 x 1560 image as shown to me.

1. WHAT EACH PICTURE IS, AND WHAT THE PLAYER DOES NEXT

- p01: Defeat screen. A torn flag says "Keep trying" over the fort, with a partly red wheel. Next: tap "Try again", or "Map" to leave.
- p02: Scouting report before a fight. It shows the enemy layout and a "Preferred: Frost" hint, with three element banners below. Next: probably pick a banner, then "March". It is unclear which banner is chosen now.
- p03: Preparation before a battle. Red enemies stand near the gate, two blue knights are mine, and a tray offers three troops for 1 token each. Next: buy or drag a troop, or tap "Battle".
- p04: Pause screen with an hourglass lying on its side. Next: "Resume", or "Leave battle".
- p05: Collection box with 12 figures, 5 of them dark silhouettes not yet owned. Next: unclear. The big button says "Use this look", but no figure is marked as selected and no look is shown.
- p06: Settings as an open case with buckle straps as switches. Sound and Music look on, Vibration looks off. Next: flip a strap, open "Language", or "Close the lid".
- p07: Reward or unlock. A Fire Mage comes out of a crate. Next: tap "Welcome".
- p08: Campaign map with a path of forts, stars and coins. Next: tap "Next fort".
- p09: Language choice with 15 hanging tags, English selected. Next: tap a tag, or go back.
- p10: Tutorial board explaining merging. Next: tap "Show me".
- p11: The siege or gate phase of a battle, with a large wheel showing a frost symbol over the gate. Next: unclear. There is no prompt, no button and no marked target. The player either watches or taps the wheel.
- p12: Confirmation for leaving the battle. Next: "Stay" or "Leave battle".
- p13: Victory with 2 of 3 stars and +25 coins. Next: "Next fort", "Again" or "Map".
- p14: Shop offer: a frost knight for 250 coins on a balance scale. Next: "Trade" or back.
- p15: Offline income of 120 coins in a sack. Next: "Collect".
- p16: Automatic field battle with rings under the units that look like health. Next: watch, or pause.

2. PARTS THAT LOOK GENERATED, DEFAULT, UNFINISHED OR OUT OF PLACE (worst first)

1. p10, chalkboard drawing, centre. The drawing contradicts the sentence. The text says to drag two matching troops together, but the arrow runs from the lower left figure to an EMPTY dashed cell, while the second figure stands in the cell above it. It teaches "move to an empty cell", not "merge". The figures are a circle over an arc, a default user icon that also reads as a sad face. The lines are perfectly even vector strokes, not chalk. There is no result and no sign of what "matching" means.
2. p05, whole screen logic. The title is "Collection", the main button is "Use this look", and nothing is selected. The button has no object. It looks like the button of another state (the "Looks" tab) left on the wrong page. The lid panel (y 217 to 363) holds only the title in its upper half, with a blank lower half as if a line of content is missing.
3. p11 and p16, bottom of the screen from y 1190 to 1560. About a quarter of the screen is flat empty pale blue, with no ground, control or information. The board floats like a model in an editor viewport. p09 has the same hole in grey.
4. The same dimmed castle scene lies behind p01, p02, p04, p05, p06, p07, p09, p10, p12, p13, p14 and p15. The shop, the collection, settings and the language list all sit on a frozen battle, including enemies and my two knights. It reads as one template with a different prop pasted on top. In p14, p09 and p15 the live figures compete directly with the content.
5. p01, base of the flag pole (x 62 to 310, y 835 to 915). A smooth cream oval floats over the tiles and a knight. It could be sand, a stone, bread or a surfboard. It has no texture or contact with the ground and looks like an unfinished primitive. The splinter at the right edge of the flag (x 570 to 655, y 545 to 580) also hangs without a cause.
6. p02, the three banners at the bottom. The state is contradictory. The report recommends Frost, but the fire banner is raised and gold-edged as if chosen, while the frost banner hangs lower with a dark edge. The green one is rolled up without explanation. I cannot tell chosen, recommended and locked apart with confidence.
7. p13, third star (x 452 to 540, y 343 to 425). The missing star is a hole through which random pieces of grey wall and red roof show. It is probably meant as a cut-out, but it looks like a broken image or masking error. The two gold stars also do not cover their holes: dark slivers show along the top edges.
8. p16, the rings at the units' feet. They are drawn flat over legs, shield and robe instead of lying around the base, so they cut through the figures (clearest at the left red knight's shield and the orange mage). They look like a debug overlay.
9. p03, tray, top left (x 75 to 375, y 995 to 1038). Three tokens sit half on the frame and half on a dark bar that ends without reason at mid width. It looks misaligned, and the empty bar does not explain itself. The tray also cuts across the front row of tiles and ends the board abruptly.
10. p04, the hourglass. It is huge and semi-transparent, and it lies across the gate and all enemies. Red bodies and torches shine through the glass and mix with the sand, which makes a muddy patch in the middle of the screen.
11. p08, bottom. The scroll ends, a strip of pale sky follows, and then a flat brown block starts with a hard edge at y 1264. That block has no detail or edge treatment and looks like a placeholder footer. The coin sack and the collection box lie over the scroll roll, pins and path end without a shared surface.
12. p12, envelope. The card is shifted left (x 78 to 602) while the text and buttons are centred on the screen, so the text sits visibly right of centre on its card. The string runs past the card on both sides and ends stiffly in the air. The two knights on the flap do not explain leaving; they look like a versus picture.

Smaller recurring oddity outside the ranking: the left tower has a flag, the right tower has a bare pole in every scene with the castle. Because it repeats everywhere, it looks like a missing asset, not a decision.

3. SWAP TEST

Could go into another game with little or no change:
- p15 (sack of coins, "Collect"): standard idle game reward.
- p06 (settings): the straps have character, but nothing belongs to this game.
- p09 (language list): any medieval or wooden-style game.
- p08 (campaign map): the standard winding level path with three stars per level.
- p10 (tutorial board): any grid game; the figures are not even this game's figures.
- p04 (pause): the hourglass has nothing to do with sieges or merging.
- p07 (crate reveal): any collecting game; only the figure would change.
- p13 (victory): a standard three-star result, although the fort picture ties it slightly to the theme.

Less exchangeable: p01, p02, p03, p05, p11, p12, p14, p16. Of these, p02 and p11 are the most specific. p03 and p16 still resemble many toy-like castle battlers. No picture except p10 mentions or shows merging, so the set as a whole does not reveal that merging is the core action.

4. NO WORDS TEST (text blurred)

Not understandable:
- p10: the drawing would teach the wrong action, moving to an empty cell.
- p12: two knights on an envelope could be a duel, a letter, an invitation or a trade. Nothing says "you are leaving".
- p05: the box of figures is clear, but the purpose of the big button and of the two tags is not.
- p11: it has no words already, and the wheel's meaning and the expected action remain a guess.

Only partly understandable:
- p01: the torn flag suggests defeat, but the intact fort and the wheel do not explain what was missed.
- p02: the layout reads as a plan, but the purpose of the banners does not.
- p04: a time symbol is visible, but it could mean waiting or loading as easily as pause.
- p07: a new figure is clear, its role is not.
- p06: instrument and horn are readable; the bell for vibration reads as notifications or sound.

Understandable without words: p03, p08, p09 (as a list of choices), p13, p14, p15, p16.

5. SQUINT TEST (first thing seen is neither main action nor main content)

- p14: the two big red roofs and the group of red enemies win. The offered knight and the coins are small, at the outer edges, and the middle of the picture is a bare wooden post.
- p09: a grid of red patches mixed with red roofs, red enemies and red flags. The selected yellow tag does stand out, but the rest merges into the background.
- p11: the red roofs come first, then the wheel. The wheel is the content, but it shares its colours with the gate and roofs around it.
- p16: the roofs again, although the fight is the content. The two blue knights, the player's own side, are the smallest strong shape and are seen from behind.
- p04: the hourglass, a decoration, comes before both "Paused" and "Resume".
- p07: the crate is much larger than the Fire Mage. The new figure should be the star, but it stands small above a big brown block, close to roofs of nearly the same orange-red.
- p01: the big cream flag surface comes first, which is the message, so this is acceptable. But the cream oval base draws the eye before the wheel.

No problem: p02, p03, p05, p06, p08, p10, p12, p13, p15.

6. QUESTIONS THAT LEAVE OR SPEND SOMETHING

- p12 (leave battle): No. "Stay" is the large green button and "Leave battle" is a small pale tag. The consequence is stated. One weakness: the tag is the brightest object in the lower half and sits above the main button, so it is read first.
- p04 (leave from pause): No. "Resume" is dominant. The same brightness remark applies to the tag.
- p14 (spend 250 coins): YES. "Trade" is the only large button, in the same green and the same place as the harmless "Resume", "Stay" and "Collect". The only refusal is the small back arrow at the top left, far from the thumb. There is no "keep my coins" choice, and neither the coins I own nor what would remain is shown. A player tapping through the usual green button would spend by habit.
- p03 (spend tokens; start battle): Partly. The troop prices are small but present. "Battle" is the most inviting element even with three unspent tokens, and nothing warns about them.
- p02 ("March"): Partly. It is the inviting answer even when the chosen element may not match the recommendation, and the picture does not make that visible.
- p01 and p13 ("Try again", "Again", "Map"): no cost is shown. If there is one, it is hidden.

7. LEGIBILITY

Touching an edge or badly seated:
- p15: "Income while away" is pressed against the top edge of the tag (y 860 to 890), with nearly no margin, while there is free space below. Its left end also reaches into the slanted corner.
- p16: "Field Battle" sits too high in its banner, close to the upper edge, with empty space below.
- p07: "Fire Mage" is close to the top edge of the tag, and the subtitle close to the bottom edge.
- p02: the lower row of the grid reaches exactly to both paper edges (x 116 and 604). The figures stand high in their cells, and helmets and swords cross the lines.
- p06: the "Sound" row is tight against the top edge of the paper, while the space under "Vibration" is generous.
- p09: "Tiếng Việt" nearly fills its tag from side to side; "Português (Brasil)" and "Bahasa Indonesia" are squeezed into two smaller lines.
- p09: "Tap a tag" lies directly on the scene, partly at the grass and earth edge, without a panel.

Overlapping:
- p08: the stars under the first fort (x 137 to 207, y 1162) lie on the edge of the scroll roll, next to the coin sack, which hides the start of the path. The star icon at the top left touches the pin, and the "Settings" tag touches the pin at the right.
- p14: the price tag covers the end of the scale's base and part of the battlefield; the pans, enemies and shields overlap into one tangle.
- p03, p11, p16: the front red demon covers the red knight behind it, and the units' shields run into each other. The enemies are hard to count.
- p13: the lower tip of the banner covers the two blue knights so that only their bases stick out.

Too small:
- p08: the fort pictures and especially the stars under them (about 20 px each); the difference between a gold and a dark star at the fourth fort is easy to miss.
- p02: the enemy figures, especially the thin sword soldiers. The element of each enemy is not marked.
- p03: the play-like symbol inside the tokens. It looks like a media "play" button and does not say what the currency is.
- p01 and p13: the lower tags ("Map", "Again") are small and close to the bottom.
- p05: the element symbols in the cell corners.

Too weak:
- p05: the five locked silhouettes are almost black on almost black, and two of them (row 3 middle, row 4 middle) are barely recognisable shapes. Their symbols are dimmed as well.
- p08: the three future forts and the grey dotted path fade into the paper. This is understandable as "locked", but the shapes are hard to tell apart.
- p02: the flame on the red banner is red on red, and the leaf on the green rolled banner is green on green.
- p11 and p01: the difference between the wheel's red and dark brown segments is weak, and there is no number. In p01 the hub is empty, so the wheel has no label at all.
- p16: the remaining health in the rings is hard to read, because the missing part is dark on dark green and the red rings sit on red figures.

Consistency: old-style figures (14, 340, 250, 120, +25) jump in height, so small numbers such as "120" look like lower-case letters beside the capitals. Titles and buttons use one typeface while hints and labels ("Preferred: Frost", "Income while away", the settings rows) use a plainer one; the plain one looks like a system fallback next to the carved props.
