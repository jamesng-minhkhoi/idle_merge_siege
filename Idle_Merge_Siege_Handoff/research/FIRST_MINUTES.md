# First minutes: every new player gets through
Status: READY. This file is knowledge, not a form to fill. Last read 2026-12-29; read the sources again when that is older than 180 days, and look at how this game's own closest games begin.

Read it before designing the first unit of play. The plan goes into `spec/FIRST_STEPS.csv`; row FM5 and row FM3 of the scorecard prove it.

## The rule
A new player who does not read, does not know this kind of game and is a little clumsy still reaches the first payoff and the end of the first units of play. Three things make that true, in this order:
1. **Make it easier.** Remove whatever is not the core action. One new action at a time; the next only after the last was done once. Easy also means forgiving: wide targets, near misses that count, no clock, nothing to lose.
2. **Show it.** The thing to touch looks touchable, and the gesture is shown on the real object: a hand that drags the real piece along the real path. If the words were deleted, it would still be clear.
3. **Always a way on.** Help grows when there is no progress, and its last step gets the player past the point. There is no state in the first units from which a player cannot go on.

A guide does not repair a first unit that is too hard. Look for something to remove before adding an arrow.

## The help ladder
| Step | When | What happens |
|---|---|---|
| 0 Clear by itself | Always | What matters stands out, the rest is quiet |
| 1 Show | At once for something new; after a short pause or a few misses for something known | The gesture is shown on the real object, again and again until it is done |
| 2 Offer | No progress for a while, or more misses | A visible, friendly offer to help with this step |
| 3 Way on | The player accepts, or in some games by itself | The step gets done, or gets so easy that it cannot fail |

- **Measure progress, not touches.** A player who taps wildly is stuck, although never idle. Only real progress sets the ladder back.
- **Count silent failures.** A drop beside the target, a tap on nothing and a wrong order are misses, even when the game ignores them.
- **Steps 1 to 3 cost nothing in the first units:** no coins, no advert, no lost star, no teasing words.
- **Show, do not force.** Do not lock the screen to a single button. Players may do it their own way, and someone who knows the game can go straight past the guide.
- **The guide leaves by itself** once the action has been done a few times. The ladder stays for the whole game, with longer waits.
- It has to work with motion reduced, large text, sound off, left hand, the smallest phone and every launch language.

## What "a way on" means in different games
Examples only. Choose what suits this game, and write it for each step.

| Kind of game | A way on that fits |
|---|---|
| Puzzle, repair, hidden object | The step is done for the player; or a piece falls into place |
| Match and sorting | First boards cannot be lost; more moves; the helpful move is marked |
| Action, platform, runner | Fall back a few steps, not to the start; slower or fewer hazards after each loss; the hard part may be skipped |
| Racing | Rivals wait; steering help; the first race counts at any place |
| Card, strategy, versus | First opponents are the computer, are said to be so, and play gently; a good move is suggested |
| Builder, idle | The next useful thing glows; something always becomes affordable by waiting |
| Story | Every choice leads on |
| Word, quiz | Letters are revealed one after another until the answer is there |
| Creative toy | Nothing can go wrong; show one thing worth trying |

**When being hard is the point** (some action, roguelike, simulation and expert puzzle games): losing may stay, but learning the controls may not be the hard part, and the first loss has to teach and lead straight back in. Record it as a LOCKED `design` decision whose value begins with `HARD_START`, with games that show it works for this audience, and name its ID in `way_on`. "Players should figure it out" is not such a reason.

## How to prove it
1. **The one-minute look.** Cover all words on a picture of each step. Can someone who does not know the game point at what to touch, and show the movement?
2. **Newcomers played by the computer** (row FM5), on every build. They use only touches at places on the screen, and each must finish the first units within a time limit:
   - the copier does only what the guide shows;
   - the helpless one presses only the help;
   - the clumsy one copies badly: lets go beside the target, stops halfway, taps the wrong thing in between;
   - the random one touches anywhere, and follows the guide only now and then.
   They must play the real build through the real input. A test that calls the game's own functions proves nothing here. If this kind of game cannot be played by a script, a person plays the four parts and films it.
3. **People** (row FM3). At least three who never saw the game. Say nothing. Write down each pause of more than about five seconds, each wrong touch and each question; ask afterwards what they thought they had to do. Fix, then try with the next person at once. The computer shows that a way exists; only people show that it is understood.
4. **Players** after release. Each step has its own event name, so that the step where people leave can be seen. A single "tutorial finished" number does not tell where.

## Numbers to start from
Starting points, not facts about this game. Replace them with what the closest games and the own players show.
- Finishing one of the first units: aim for 90% or more of those who start it; below about 80%, treat it as broken (rule of thumb among makers, not a study).
- One step loses clearly more players than the steps around it: that step is the next work.
- Later units may be hard. Make one easy again whenever something new is introduced.

## What the evidence says, and how far it goes
| Finding | Source | Limit |
|---|---|---|
| Among levels, a low pass rate goes with more players leaving, most of all among players who had not finished a level in that session; successful games drop the difficulty again when something new is introduced | Roohi and others 2020: 95,266 players, 168 levels of one match puzzle. https://arxiv.org/abs/2008.12937 | One game; goes together, not proved to be the cause |
| Tutorials helped a lot in a complex game (up to 29% longer play, 75% more progress) and made no clear difference in two simple ones. Help given in the moment beat help given beforehand in the complex game. Forcing players along the tutorial showed no benefit. Help on demand was good in one game, neutral in one, harmful in one | Andersen and others, CHI 2012: over 45,000 players, 8 versions, 3 games. https://grail.cs.washington.edu/projects/game-abtesting/chi2012/ | Web games, one of them scientific; not phone games |
| Making the game easier kept players longer and earned more in a large field experiment | Columbia and Harvard, over 300,000 players. https://business.columbia.edu/research-brief/digital-future/easier-games-more-revenue | Known only from a summary; read the paper before relying on it |
| A very hard level earned the most at once and also lost the most players; smoothing the 100 least enjoyed levels had a very large effect | King, talk at GDC 2024, reported by mobilegamer.biz | A company's own account; years of data on one kind of game |
| Watching 20 single steps and guiding by a hand and arrows raised the share finishing the tutorial from 29% to about 66% | devtodev, Epic Mine | One case told by a seller of such tools, no comparison group |
| Blend teaching into play, let players do it instead of read it, about eight words at most at a time, messages only for those who go wrong, teach over many levels | George Fan, GDC 2012, on Plants vs. Zombies | Experience of one designer; widely shared |

**What speaks against more guidance:** in simple games it may change nothing, and too much of it annoys. That is why easier comes first, why nobody is forced, and why the guide disappears.
