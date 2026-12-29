# The game's website
Status: READY. This file is process. Fill `release/SITE_BRIEF.csv` before designing the home page and `release/WEBSITE_PAGES.csv` for the addresses. How to find this game's own page: `research/WEBSITE_CRAFT.md`.

The stores need public web addresses before they accept a game, and players and press need one page that sells it. Build one small site that does both, in this game's repo (`site/`). It never contains a playable version unless the owner asks for one.

## Two steps
1. **Early, plain:** privacy, support and, if needed, account deletion pages, before the first store records are filled in. Test channels and services ask for these links. Until step 2 is done, the top address leads to the support page or is not given to anyone; **a plain page is never the home page**, not even for a few days, because the stores and testers already link to it.
2. **With the store art, finished:** the home page that presents the game, in the final look, built out of this game's own world. The website is a job of its own with its own idea, not the store pictures on a page. If the release cannot wait for it, the owner says so and the store's marketing address stays empty; it is not filled with a stopgap.

## Pages
| page | Needed | What it must have |
|---|---|---|
| `home` | Always | Below |
| `privacy` | Always; both stores ask for it, also from a game that collects nothing | A web page, not a PDF, open in every country and without sign-in. Name of the game and developer as in the store, a privacy contact, what is collected, why, who receives it, how long it is kept, how to have it deleted. Also linked inside the game |
| `support` | Always; the App Store requires it | A real way to reach a person, answers to common questions (lost progress, purchases, adverts), and what the owner agreed to show as name and address |
| `terms` | When something is sold or players have accounts | Text approved by the owner |
| `delete` | When players have accounts | Works without the game: how to ask for deletion, what is deleted, what is kept and for how long. The request is tested once from start to end |
| `app-ads` | When adverts are shown | `/app-ads.txt` at the top of the site, with the exact line from the advert service |

Legal texts describe what this build really does, checked against the code and every added service. The owner approves them; the lead does not invent a company, address or promise.

## Home page
The look, the order and the number of parts are open: they come from the game, by the method in `research/WEBSITE_CRAFT.md`. What every home page has to achieve, however it does it:
- **First screen:** the game's logo, its one-sentence promise, the strongest picture or a short muted clip of real play, and the store buttons. A visitor knows in five seconds what the player does.
- **Further down, in whatever form suits the game:** real play in motion, what makes it different, an answer to what visitors doubt, languages and devices, links to support and privacy, a press kit if press is expected.
- **Store buttons** use the official badges by the stores' current rules and lead to the right page. Before release they say the truth ("coming soon"), never a dead link.
- **It belongs to the game:** same letters, colours and art. A ready-made look fails, and so does the page of our last game in new colours. Score it like the store pictures, 8 or higher from a reviewer who did not build it.
- **Phone first:** readable at 360 pixels wide, no sideways scrolling, pictures compressed, quick on mobile data, keyboard and screen reader usable, no sound that starts by itself.
- **Being found and shared:** title and description per language, one address per language with `hreflang` links, a sharing picture, icon, `sitemap.xml`, and `robots.txt` that does not block the pages or `app-ads.txt`.
- **No trackers by default.** If visitors are counted, the privacy page says so, and consent is asked where the law needs it.
- No invented reviews, awards, player numbers or release dates.

## Free hosting
Read on 2026-12-27; check again as `fact` questions.
- **Cloudflare Pages, free plan, is the default** for a game that earns money. The address is `<project>.pages.dev`. The limits page (20,000 files, 25 MiB per file, 500 builds a month) names no ban on commercial use.
- **Vercel's free Hobby plan is only for personal or non-commercial use** by its terms. A game with purchases or adverts needs its paid plan, which is a cost for the owner to approve, or another host.
- Choose a project name that matches the game and is still free; the address goes into both stores, the game and the advert service, and is hard to change later. An own domain looks better and moves with you; it costs money, so the owner decides.
- Upload the finished folder with the host's tool, using the account named in the intake. Never touch other projects in it. Making the project and putting the site online needs the owner's yes.
- `app-ads.txt` on a free address: the store's website field must hold exactly this address, and the advert service must show the file as found. Until it does, the row is not PASS.

## Where the addresses go
App Store: support, privacy, and the marketing address (home). Google Play: website, privacy, and account deletion in the data safety form. Advert service, the game's settings screen, the video channel and social pages: home.

## Check on the live site
Open every address from outside, signed out, on a phone; for each, record status 200 and a capture in `qa/evidence/`. Try each link and button, the support address (send one message, with the owner's yes) and the deletion request. Check all launch languages, or note why a page is in one language only. Repeat before every submission and after every change of purchases, adverts, data or name.

Sources: https://developer.apple.com/help/app-store-connect/reference/app-information/platform-version-information/ , https://developer.apple.com/help/app-store-connect/reference/app-information/app-information/ , https://support.google.com/googleplay/android-developer/answer/10144311 , https://support.google.com/googleplay/android-developer/answer/13327111 , https://support.google.com/admob/answer/9363762 , https://developers.cloudflare.com/pages/platform/limits/ , https://vercel.com/legal/terms
