#!/usr/bin/env python3
"""Writes release/LISTINGS.csv and release/listings/<lang>.txt, and checks the limits of both stores."""
import csv, pathlib, re, sys
R = pathlib.Path(__file__).resolve().parents[2] / "Idle_Merge_Siege_Handoff/release"
NAME = "Idle Merge Siege"
LOC = {"en":("en-US","en-US"),"es":("es-ES","es-ES"),"pt-BR":("pt-BR","pt-BR"),"fr":("fr-FR","fr-FR"),"de":("de-DE","de-DE"),"it":("it","it-IT"),"ru":("ru","ru-RU"),"pl":("pl","pl-PL"),"tr":("tr","tr-TR"),"id":("id","id"),"vi":("vi","vi"),"ja":("ja","ja-JP"),"ko":("ko","ko-KR"),"zh-Hans":("zh-Hans","zh-CN"),"zh-Hant":("zh-Hant","zh-TW")}
# lang: subtitle(30), short(80), search words(100), promotional(170), description
T = {
"en":("Merge troops, take the fort","Merge toy troops, scout the enemy and storm 200 forts. Plays offline, no ads.",
"army,battle,castle,strategy,offline,tactics,autobattler,knight,formation,conquer,puzzle,mage,kingdom",
"200 forts, 12 troops and 5 kinds of fort gates. No ads, no purchases, no account. Everything you win, you earn by playing.",
"""Drag two matching toy troops together and they become one stronger troop. Place your little army, look at who stands against you, and storm the fort.

HOW A BATTLE GOES
- Scout: see every enemy before you fight, and choose your pack.
- Recruit and merge: you only get a few recruits, so each one counts.
- Fight: your troops do the rest. Whoever is still standing breaks the seal of the gate.

WHAT WAITS FOR YOU
- 200 forts in 10 chapters
- 12 troops in three factions: Ember, Grove and Frost. Each has its own talent.
- 5 kinds of fort, each with its own rule
- Forts you captured send coins while you are away. Trade them for new looks.

FAIR AND QUIET
- No ads and no purchases
- No account, and no internet needed
- Lost three times? Nia shows you a solution. It costs nothing.
- 15 languages, changeable in the settings"""),
"es":("Une tropas y toma el fuerte","Une tropas de juguete, explora al enemigo y asalta 200 fuertes. Sin anuncios.",
"fusionar,ejercito,batalla,castillo,estrategia,asedio,sin internet,tactica,caballero,mago,puzle,reino",
"200 fuertes, 12 tropas y 5 tipos de fuerte. Sin anuncios, sin compras y sin cuenta. Todo lo que ganas, lo ganas jugando.",
"""Arrastra dos tropas de juguete iguales y se convertirán en una más fuerte. Coloca tu pequeño ejército, mira a quién tienes enfrente y asalta el fuerte.

ASÍ ES UNA BATALLA
- Explora: ves a todos los enemigos antes de luchar y eliges tu grupo.
- Recluta y une: tienes pocos reclutas, así que cada uno cuenta.
- Lucha: tus tropas hacen el resto. Las que sigan en pie rompen el sello de la puerta.

QUÉ TE ESPERA
- 200 fuertes en 10 capítulos
- 12 tropas de tres facciones, cada una con su propio talento
- 5 tipos de fuerte, cada uno con su regla
- Los fuertes capturados te envían monedas mientras no estás. Cámbialas por nuevos aspectos.

JUSTO Y TRANQUILO
- Sin anuncios ni compras
- Sin cuenta y sin necesidad de internet
- ¿Has perdido tres veces? Nia te enseña una solución. No cuesta nada.
- 15 idiomas, que puedes cambiar en los ajustes"""),
"pt-BR":("Junte tropas e tome o forte","Junte tropas de brinquedo, espie o inimigo e tome 200 fortes. Sem anúncios.",
"exercito,batalha,castelo,estrategia,cerco,offline,tatica,cavaleiro,mago,quebra-cabeca,reino,formacao",
"200 fortes, 12 tropas e 5 tipos de forte. Sem anúncios, sem compras e sem conta. Tudo o que você ganha vem do jogo.",
"""Arraste duas tropas de brinquedo iguais e elas viram uma mais forte. Posicione seu pequeno exército, veja quem está do outro lado e tome o forte.

COMO É UMA BATALHA
- Espie: veja todos os inimigos antes de lutar e escolha seu grupo.
- Recrute e junte: são poucos recrutas, então cada um conta.
- Lute: suas tropas fazem o resto. Quem continuar de pé quebra o selo do portão.

O QUE ESPERA POR VOCÊ
- 200 fortes em 10 capítulos
- 12 tropas de três facções, cada uma com seu talento
- 5 tipos de forte, cada um com sua regra
- Os fortes tomados mandam moedas enquanto você está fora. Troque por novos visuais.

JUSTO E TRANQUILO
- Sem anúncios e sem compras
- Sem conta e sem precisar de internet
- Perdeu três vezes? A Nia mostra uma solução. Não custa nada.
- 15 idiomas, que você troca nas configurações"""),
"fr":("Fusionne, prends le fort","Fusionne des troupes-jouets, observe l’ennemi et prends 200 forts. Sans pub.",
"armee,bataille,chateau,strategie,hors ligne,tactique,chevalier,mage,puzzle,royaume,troupes,assaut",
"200 forts, 12 troupes et 5 types de forts. Sans pub, sans achat et sans compte. Tout ce que tu gagnes, tu le gagnes en jouant.",
"""Fais glisser deux troupes identiques l’une sur l’autre : elles deviennent une troupe plus forte. Place ta petite armée, regarde qui se trouve en face et prends le fort.

LE DÉROULEMENT D’UNE BATAILLE
- Observe : tu vois tous les ennemis avant de combattre et tu choisis ton clan.
- Recrute et fusionne : les recrues sont peu nombreuses, chacune compte.
- Combats : tes troupes font le reste. Celles qui sont encore debout brisent le sceau de la porte.

CE QUI T’ATTEND
- 200 forts en 10 chapitres
- 12 troupes de trois factions, chacune avec son talent
- 5 types de forts, chacun avec sa règle
- Les forts capturés t’envoient des pièces en ton absence. Échange-les contre de nouvelles apparences.

JUSTE ET TRANQUILLE
- Sans publicité ni achat
- Sans compte et sans connexion internet
- Trois défaites ? Nia te montre une solution. C’est gratuit.
- 15 langues, à changer dans les réglages"""),
"de":("Truppen vereinen, Fort stürmen","Vereine Truppen, späh den Feind aus, erobere 200 Festungen. Ohne Werbung.",
"armee,schlacht,strategie,offline,taktik,ritter,magier,puzzle,burg,belagerung,verschmelzen,heer",
"200 Festungen, 12 Truppen und 5 Arten von Festungen. Keine Werbung, keine Käufe, kein Konto. Alles, was du gewinnst, erspielst du dir.",
"""Zieh zwei gleiche Spielzeugtruppen zusammen, und sie werden zu einer stärkeren. Stell deine kleine Armee auf, sieh dir an, wer gegen dich steht, und stürme die Festung.

SO LÄUFT EINE SCHLACHT
- Spähen: Du siehst jeden Gegner vor dem Kampf und wählst dein Paket.
- Anwerben und vereinen: Du bekommst nur wenige Rekruten, also zählt jeder.
- Kämpfen: Den Rest erledigen deine Truppen. Wer noch steht, bricht das Siegel am Tor.

DAS ERWARTET DICH
- 200 Festungen in 10 Kapiteln
- 12 Truppen aus drei Fraktionen, jede mit eigenem Talent
- 5 Arten von Festungen, jede mit eigener Regel
- Eroberte Festungen schicken dir Münzen, während du weg bist. Tausch sie gegen neue Stile.

FAIR UND RUHIG
- Keine Werbung und keine Käufe
- Kein Konto, kein Internet nötig
- Dreimal verloren? Nia zeigt dir eine Lösung. Das kostet nichts.
- 15 Sprachen, in den Einstellungen umschaltbar"""),
"it":("Unisci truppe, prendi il forte","Unisci truppe giocattolo, studia il nemico ed espugna 200 forti. Senza annunci.",
"esercito,battaglia,castello,strategia,assedio,offline,tattica,cavaliere,mago,puzzle,regno,fusione",
"200 forti, 12 truppe e 5 tipi di forte. Niente pubblicità, niente acquisti, nessun account. Tutto quello che ottieni lo vinci giocando.",
"""Trascina due truppe giocattolo uguali una sull’altra e diventeranno una truppa più forte. Schiera il tuo piccolo esercito, guarda chi hai di fronte ed espugna il forte.

COME SI SVOLGE UNA BATTAGLIA
- Esplora: vedi tutti i nemici prima di combattere e scegli il tuo gruppo.
- Recluta e unisci: le reclute sono poche, quindi ognuna conta.
- Combatti: al resto pensano le tue truppe. Quelle ancora in piedi spezzano il sigillo della porta.

COSA TI ASPETTA
- 200 forti in 10 capitoli
- 12 truppe di tre fazioni, ognuna con il suo talento
- 5 tipi di forte, ognuno con la sua regola
- I forti conquistati ti mandano monete mentre non ci sei. Scambiale con nuovi aspetti.

ONESTO E TRANQUILLO
- Niente pubblicità e niente acquisti
- Nessun account e nessun bisogno di internet
- Hai perso tre volte? Nia ti mostra una soluzione. Non costa nulla.
- 15 lingue, da cambiare nelle impostazioni"""),
"ru":("Объединяй отряды, бери форты","Объединяй игрушечные отряды, изучай врага и бери 200 фортов. Без рекламы.",
"слияние,армия,битва,замок,стратегия,осада,без интернета,тактика,рыцарь,маг,головоломка,крепость",
"200 фортов, 12 отрядов и 5 видов крепостей. Без рекламы, покупок и учётной записи. Всё, что у тебя есть, выиграно в игре.",
"""Перетащи один отряд на такой же, и они станут одним, более сильным. Расставь свою маленькую армию, посмотри, кто стоит напротив, и возьми форт.

КАК ПРОХОДИТ БОЙ
- Разведка: ты видишь всех врагов до боя и выбираешь свой клан.
- Набор и слияние: новобранцев мало, поэтому важен каждый.
- Бой: остальное сделают твои отряды. Те, кто устоял, ломают печать на воротах.

ЧТО ТЕБЯ ЖДЁТ
- 200 фортов в 10 главах
- 12 отрядов из трёх фракций, у каждого свой талант
- 5 видов крепостей, у каждой своё правило
- Взятые форты присылают монеты, пока тебя нет. Меняй их на новые облики.

ЧЕСТНО И СПОКОЙНО
- Без рекламы и покупок
- Без учётной записи и без интернета
- Три поражения? Ния покажет решение. Это бесплатно.
- 15 языков, язык можно сменить в настройках"""),
"pl":("Łącz oddziały, zdobywaj forty","Łącz zabawkowe oddziały, badaj wroga i zdobądź 200 fortów. Bez reklam.",
"armia,bitwa,zamek,strategia,oblezenie,offline,taktyka,rycerz,mag,logiczna,krolestwo,wojsko",
"200 fortów, 12 oddziałów i 5 rodzajów twierdz. Bez reklam, zakupów i konta. Wszystko zdobywasz, grając.",
"""Przeciągnij jeden oddział na drugi taki sam, a powstanie silniejszy. Ustaw swoją małą armię, sprawdź, kto stoi naprzeciwko, i zdobądź fort.

JAK WYGLĄDA BITWA
- Zwiad: widzisz wszystkich wrogów przed walką i wybierasz swój zestaw.
- Rekrutacja i łączenie: rekrutów jest niewielu, więc liczy się każdy.
- Walka: resztą zajmą się twoje oddziały. Te, które przetrwają, łamią pieczęć bramy.

CO NA CIEBIE CZEKA
- 200 fortów w 10 rozdziałach
- 12 oddziałów z trzech frakcji, każdy z własnym talentem
- 5 rodzajów fortów, każdy z własną zasadą
- Zdobyte forty przysyłają monety, gdy cię nie ma. Wymień je na nowe wyglądy.

UCZCIWIE I SPOKOJNIE
- Bez reklam i bez zakupów
- Bez konta i bez internetu
- Trzy porażki? Nia pokaże ci rozwiązanie. To nic nie kosztuje.
- 15 języków do wyboru w ustawieniach"""),
"tr":("Birlik birleştir, kaleyi al","Oyuncak birlikleri birleştir, düşmanı incele, 200 kaleyi ele geçir. Reklamsız.",
"asker,ordu,savas,strateji,kusatma,internetsiz,taktik,sovalye,buyucu,bulmaca,krallik,birlestirme",
"200 kale, 12 birlik ve 5 kale türü. Reklam yok, satın alma yok, hesap yok. Kazandığın her şeyi oynayarak kazanırsın.",
"""Aynı iki oyuncak birliği üst üste sürükle, daha güçlü tek bir birlik olsunlar. Küçük ordunu yerleştir, karşında kimin durduğuna bak ve kaleyi al.

BİR SAVAŞ NASIL GEÇER
- Keşfet: Savaştan önce bütün düşmanları görür, paketini seçersin.
- Topla ve birleştir: Az sayıda acemi alırsın, bu yüzden her biri önemlidir.
- Savaş: Gerisini birliklerin yapar. Ayakta kalanlar kapının mührünü kırar.

SENİ NELER BEKLİYOR
- 10 bölümde 200 kale
- Üç gruptan 12 birlik, her birinin kendi yeteneği var
- 5 kale türü, her birinin kendi kuralı var
- Aldığın kaleler sen yokken altın gönderir. Bunları yeni görünümlerle değiştir.

ADİL VE SAKİN
- Reklam yok, satın alma yok
- Hesap yok, internet gerekmez
- Üç kez mi kaybettin? Nia sana bir çözüm gösterir. Ücretsizdir.
- Ayarlardan değiştirebileceğin 15 dil"""),
"id":("Gabung pasukan, rebut benteng","Gabungkan pasukan mainan, amati musuh, rebut 200 benteng. Tanpa iklan.",
"perang,tentara,kastil,strategi,offline,taktik,kesatria,penyihir,teka-teki,kerajaan,formasi,tempur",
"200 benteng, 12 pasukan, dan 5 jenis benteng. Tanpa iklan, tanpa pembelian, tanpa akun. Semua didapat dengan bermain.",
"""Seret dua pasukan mainan yang sama, dan keduanya menjadi satu pasukan yang lebih kuat. Atur pasukan kecilmu, lihat siapa lawanmu, lalu rebut bentengnya.

JALANNYA PERTEMPURAN
- Intai: lihat semua musuh sebelum bertempur dan pilih paketmu.
- Rekrut dan gabungkan: rekrutmu sedikit, jadi setiap rekrut berarti.
- Bertempur: pasukanmu mengurus sisanya. Yang masih berdiri memecahkan segel gerbang.

YANG MENANTIMU
- 200 benteng dalam 10 bab
- 12 pasukan dari tiga faksi, masing-masing dengan keahliannya
- 5 jenis benteng, masing-masing dengan aturannya
- Benteng yang direbut mengirim koin saat kamu pergi. Tukar dengan tampilan baru.

ADIL DAN TENANG
- Tanpa iklan dan tanpa pembelian
- Tanpa akun dan tanpa internet
- Kalah tiga kali? Nia menunjukkan jalannya. Gratis.
- 15 bahasa, bisa diganti di pengaturan"""),
"vi":("Ghép quân, chiếm pháo đài","Ghép quân đồ chơi, do thám kẻ địch, chiếm 200 pháo đài. Không quảng cáo.",
"chien thuat,cong thanh,lau dai,tran chien,offline,hiep si,giai do,vuong quoc,doi hinh,quan doi",
"200 pháo đài, 12 đội quân và 5 loại pháo đài. Không quảng cáo, không mua hàng, không tài khoản. Mọi thứ đều có được nhờ chơi.",
"""Kéo hai đội quân đồ chơi giống nhau vào nhau, chúng sẽ thành một đội mạnh hơn. Xếp đội quân nhỏ của bạn, xem ai đang đứng đối diện, rồi chiếm pháo đài.

MỘT TRẬN ĐÁNH DIỄN RA THẾ NÀO
- Do thám: thấy mọi kẻ địch trước trận đánh và chọn gói quân.
- Tuyển và ghép: bạn chỉ có ít tân binh, nên đội nào cũng quan trọng.
- Chiến đấu: quân của bạn lo phần còn lại. Đội nào còn đứng vững sẽ phá phong ấn trên cổng.

ĐIỀU GÌ ĐANG CHỜ BẠN
- 200 pháo đài trong 10 chương
- 12 đội quân thuộc ba phe, mỗi đội một tài riêng
- 5 loại pháo đài, mỗi loại một luật riêng
- Pháo đài đã chiếm gửi xu cho bạn khi bạn vắng mặt. Đổi xu lấy diện mạo mới.

CÔNG BẰNG VÀ YÊN TĨNH
- Không quảng cáo, không mua hàng
- Không cần tài khoản, không cần mạng
- Thua ba lần? Nia chỉ cho bạn một cách giải. Miễn phí.
- 15 ngôn ngữ, đổi được trong phần cài đặt"""),
"ja":("おもちゃの部隊で砦を攻略","おもちゃの部隊をマージして、敵を偵察し、200の砦を攻め落とそう。広告なし、オフラインで遊べます。",
"マージ,軍隊,放置,戦略,攻城戦,オフライン,オートバトル,城,騎士,魔法,パズル,合成,陣形,バトル,タクティクス",
"砦は200、部隊は12、砦の種類は5つ。広告も課金もアカウントもありません。すべて遊んで手に入ります。",
"""同じおもちゃの部隊を2つ重ねると、ひとつの強い部隊になります。小さな軍隊を並べ、相手を見きわめて、砦を攻め落としましょう。

バトルの流れ
・偵察:戦う前に敵がすべて見えます。使うパックを選びます。
・雇ってマージ:雇える数はわずか。ひとつひとつが大切です。
・戦闘:あとは部隊におまかせ。立っている部隊が門の封印を破ります。

遊べる内容
・10の章に200の砦
・3つの陣営、12の部隊。それぞれに特技があります
・5種類の砦。それぞれにルールがあります
・落とした砦は、留守のあいだもコインを届けます。新しい見た目と交換できます

フェアで静かなゲーム
・広告なし、課金なし
・アカウントもインターネットも不要
・3回負けたら、ニアが解き方を見せてくれます。無料です
・15の言語に対応。設定で変えられます"""),
"ko":("장난감 부대로 성채를 점령","장난감 부대를 합치고, 적을 정찰하고, 성채 200곳을 점령하세요. 광고 없음, 오프라인 플레이.",
"머지,군대,방치형,전략,공성전,오토배틀,성,기사,마법사,퍼즐,합성,전투,진형,전술,왕국",
"성채 200곳, 부대 12종, 성채 종류 5가지. 광고도, 구매도, 계정도 없습니다. 모두 플레이로 얻습니다.",
"""같은 장난감 부대 둘을 끌어 합치면 더 강한 부대 하나가 됩니다. 작은 군대를 배치하고, 상대를 살펴본 뒤 성채를 점령하세요.

전투의 흐름
- 정찰: 싸우기 전에 모든 적을 보고 팩을 고릅니다.
- 모집과 합치기: 모집할 수 있는 수가 적으니 하나하나가 중요합니다.
- 전투: 나머지는 부대가 알아서 합니다. 끝까지 서 있는 부대가 성문의 봉인을 깹니다.

기다리고 있는 것들
- 10개 장, 성채 200곳
- 세 진영의 부대 12종, 저마다 다른 재주
- 성채 5종류, 저마다 다른 규칙
- 점령한 성채는 자리를 비운 동안에도 코인을 보냅니다. 새로운 모습으로 교환하세요.

공정하고 조용하게
- 광고 없음, 구매 없음
- 계정도 인터넷도 필요 없음
- 세 번 졌나요? 니아가 해법을 보여 줍니다. 무료입니다.
- 15개 언어 지원, 설정에서 변경"""),
"zh-Hans":("合成玩具小队,攻下堡垒","合成玩具小队,侦察敌人,攻下200座堡垒。没有广告,可以离线玩。",
"军队,放置,策略,攻城,自走棋,单机,城堡,骑士,法师,益智,布阵,战斗,王国,战术,离线",
"200座堡垒,12种小队,5类堡垒。没有广告,没有内购,不用账号。一切都靠玩来获得。",
"""把两个相同的玩具小队拖到一起,它们就会变成一个更强的小队。排好你的小军队,看清对面是谁,然后攻下堡垒。

一场战斗是这样的
- 侦察:开战前就能看到所有敌人,再选择你的小队包。
- 招募与合成:招募次数不多,每一个都很重要。
- 战斗:剩下的交给小队。还站着的小队会打破城门的封印。

等着你的内容
- 10个章节,200座堡垒
- 三个阵营,12种小队,各有所长
- 5类堡垒,各有各的规则
- 攻下的堡垒会在你离开时送来金币,可以换取新外观

公平又安静
- 没有广告,没有内购
- 不用账号,不用联网
- 输了三次?妮娅会演示一种解法,完全免费
- 支持15种语言,可在设置中更换"""),
"zh-Hant":("合成玩具小隊,攻下堡壘","合成玩具小隊,偵察敵人,攻下200座堡壘。沒有廣告,可以離線玩。",
"軍隊,放置,策略,攻城,自走棋,單機,城堡,騎士,法師,益智,佈陣,戰鬥,王國,戰術,離線",
"200座堡壘,12種小隊,5類堡壘。沒有廣告,沒有內購,不用帳號。一切都靠玩來獲得。",
"""把兩個相同的玩具小隊拖到一起,它們就會變成一個更強的小隊。排好你的小軍隊,看清對面是誰,然後攻下堡壘。

一場戰鬥是這樣的
- 偵察:開戰前就能看到所有敵人,再選擇你的小隊包。
- 招募與合成:招募次數不多,每一個都很重要。
- 戰鬥:剩下的交給小隊。還站著的小隊會打破城門的封印。

等著你的內容
- 10個章節,200座堡壘
- 三個陣營,12種小隊,各有所長
- 5類堡壘,各有各的規則
- 攻下的堡壘會在你離開時送來金幣,可以換取新外觀

公平又安靜
- 沒有廣告,沒有內購
- 不用帳號,不用連網
- 輸了三次?妮婭會示範一種解法,完全免費
- 支援15種語言,可在設定中更換"""),
}
bad = 0
def lim(lang, what, s, n):
    global bad
    if len(s) > n: bad += 1; print(f"{lang} {what}: {len(s)} > {n}: {s}")
(R / "listings").mkdir(exist_ok=True)
rows = []
for lang, (sub, short, words, promo, desc) in T.items():
    lim(lang, "subtitle", sub, 30); lim(lang, "short", short, 80); lim(lang, "words", words, 100); lim(lang, "promo", promo, 170); lim(lang, "description", desc, 4000)
    seen = set(re.findall(r"\w+", (NAME + " " + sub).lower()))
    for w in words.split(","):
        if w.lower() in seen: bad += 1; print(lang, "search word already used:", w)
        seen.add(w.lower())
    p = f"release/listings/{lang}.txt"; (R / "listings" / f"{lang}.txt").write_text(desc + "\n", encoding="utf-8")
    for store, line2, sw, pr in (("ios", sub, words, promo), ("android", short, "", "")):
        rows.append([store, lang, LOC[lang][store == "android"], NAME, line2, sw, pr, p, "waiting for the final game", "Claude (AI), 2026-12-30", "", "", "app name", "DRAFT"])
with open(R / "LISTINGS.csv", "w", newline="", encoding="utf-8") as f:
    w = csv.writer(f); w.writerow("store,language,store_locale,app_name,subtitle_or_short,search_words,promotional_text,description_path,pictures_in_language,written_by,checked_by,checked_date,left_untranslated,status".split(",")); w.writerows(rows)
print(len(rows), "rows,", bad, "faults"); sys.exit(bool(bad))
