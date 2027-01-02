#!/usr/bin/env python3
"""Appends the FTUE B keys to the 15 runtime CSVs and the handoff mirrors. Only adds missing keys; safe to run twice.

Usage (from the repository root): python3 game/Tools/apply_ftue_strings.py
"""
import csv
import io
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
RUNTIME = ROOT / "game/Assets/Resources/Strings"
HANDOFF = ROOT / "Idle_Merge_Siege_Handoff/content"

LANGS = ["en", "es", "pt-BR", "fr", "de", "it", "ru", "pl", "tr", "id", "vi", "ja", "ko", "zh-Hans", "zh-Hant"]

# key: (max length, note, texts in LANGS order)
KEYS = {
    "ftue.merge": (60, "fort 1 strip", ["Drag matching troops together.", "Junta dos tropas iguales.", "Junte duas tropas iguais.", "Réunissez deux troupes pareilles.", "Zieh gleiche Truppen zusammen.", "Unisci due truppe uguali.", "Соедините одинаковые отряды.", "Połącz dwa takie same oddziały.", "Aynı iki birliği birleştir.", "Gabungkan dua pasukan sama.", "Kéo hai lính giống nhau để ghép.", "同じ部隊を重ねて合体。", "같은 부대를 끌어 합치세요.", "拖动相同部队进行合并。", "拖動相同部隊進行合併。"]),
    "ftue.deploy": (60, "fort 1 strip", ["Drag the troop to the lit tile.", "Lleva la tropa a la casilla.", "Arraste a tropa até a casa.", "Glissez la troupe sur la case.", "Zieh die Truppe aufs Feld.", "Porta la truppa sulla casella.", "Перетащите отряд на клетку.", "Przeciągnij oddział na pole.", "Birliği parlayan kareye çek.", "Seret pasukan ke petak.", "Kéo lính vào ô sáng.", "光るマスへ部隊を動かす。", "빛나는 칸으로 끌어 놓으세요.", "把部队拖到亮起的格子。", "把部隊拖到亮起的格子。"]),
    "ftue.battle": (60, "fort 1 strip", ["Tap Battle.", "Toca Batalla.", "Toque em Batalha.", "Touchez Combat.", "Tippe auf Kampf.", "Tocca Battaglia.", "Нажмите «Бой».", "Dotknij przycisku walki.", "Savaş'a dokun.", "Ketuk Bertarung.", "Chạm Chiến đấu.", "バトルをタップ。", "전투를 누르세요.", "点击战斗。", "點擊戰鬥。"]),
    "ftue.recruit": (60, "fort 3 strip", ["Tap a troop to recruit (1 credit).", "Toca una tropa: recluta (1 punto).", "Toque para recrutar (1 ponto).", "Touchez pour recruter (1 point).", "Tippe zum Anwerben (1 Punkt).", "Tocca per reclutare (1 punto).", "Нажмите, чтобы нанять (1 очко).", "Dotknij, by zwerbować (1 punkt).", "Asker almak için dokun (1 puan).", "Ketuk untuk merekrut (1 poin).", "Chạm lính để tuyển (1 điểm).", "タップで雇用（1ポイント）。", "눌러서 모집 (1점).", "点击部队招募（1点）。", "點擊部隊招募（1點）。"]),
    "ftue.recruit_more": (60, "fort 3 strip", ["Recruit another, then merge.", "Recluta otra y júntalas.", "Recrute outra e junte.", "Recrutez-en une autre et fusionnez.", "Noch eine anwerben, dann mischen.", "Reclutane un'altra e unisci.", "Наймите ещё и соедините.", "Zwerbuj drugi i połącz.", "Bir tane daha al, birleştir.", "Rekrut lagi, lalu gabung.", "Tuyển thêm, rồi ghép.", "もう1体雇って合体。", "하나 더 모집해 합치세요.", "再招一个，然后合并。", "再招一個，然後合併。"]),
    "ftue.ready": (60, "fort 3 strip", ["Army ready. Start the battle!", "¡Ejército listo! A luchar.", "Exército pronto. À batalha!", "Armée prête. Au combat !", "Armee bereit. Auf in den Kampf!", "Esercito pronto. In battaglia!", "Армия готова. В бой!", "Armia gotowa. Do walki!", "Ordu hazır. Savaş başlasın!", "Pasukan siap. Mulai!", "Đội hình sẵn sàng. Chiến đấu!", "準備完了。出撃！", "준비 완료. 전투 시작!", "队伍就绪，开战！", "隊伍就緒，開戰！"]),
    "ftue.claim": (60, "map note, fort 4", ["Your land earned coins. Collect them.", "Tu tierra dio monedas. Recógelas.", "Sua terra rendeu moedas. Colete.", "Vos terres rapportent. Récoltez.", "Dein Land bringt Münzen. Hol sie.", "Le tue terre rendono. Raccogli.", "Земли принесли монеты. Заберите.", "Twoje ziemie dały monety. Zbierz.", "Toprakların para kazandı. Topla.", "Wilayahmu memberi koin. Ambil.", "Đất của bạn sinh xu. Nhận nhé.", "領地のコインを受け取ろう。", "영토의 코인을 받으세요.", "领地产出了金币，领取吧。", "領地產出了金幣，領取吧。"]),
    "ftue.formation": (60, "fort 6 strip", ["Guard in front, mage behind.", "Escudo delante, mago detrás.", "Escudo à frente, mago atrás.", "Garde devant, mage derrière.", "Wache vorne, Magier hinten.", "Guardia davanti, mago dietro.", "Щит впереди, маг сзади.", "Tarcza z przodu, mag z tyłu.", "Kalkan önde, büyücü arkada.", "Penjaga depan, penyihir belakang.", "Lá chắn trước, pháp sư sau.", "盾は前、魔法使いは後ろ。", "방패는 앞, 마법사는 뒤.", "盾兵在前，法师在后。", "盾兵在前，法師在後。"]),
    "ftue.rule1": (90, "rule card", ["Ranged troops hit the nearest enemy.", "A distancia: atacan al más cercano.", "À distância: atacam o mais próximo.", "À distance : l'ennemi le plus proche.", "Fernkämpfer treffen den Nächsten.", "Da lontano: colpiscono il più vicino.", "Стрелки бьют ближайшего врага.", "Dystansowi biją najbliższego wroga.", "Menzilliler en yakın düşmanı vurur.", "Jarak jauh menyerang yang terdekat.", "Lính xa đánh địch gần nhất.", "遠距離部隊は一番近い敵を狙う。", "원거리 부대는 가장 가까운 적을 칩니다.", "远程部队攻击最近的敌人。", "遠程部隊攻擊最近的敵人。"]),
    "ftue.rule2": (90, "rule card", ["Equal distance? Same lane, else front row, then tank.", "¿Empate? Su carril; si no, primera fila y tanque.", "Empate? Mesma coluna; senão, linha da frente e tanque.", "Égalité ? Même couloir, sinon 1er rang, puis tank.", "Gleich weit? Gleiche Spur, sonst vorne, dann Tank.", "Pari? Stessa corsia, poi prima fila, poi tank.", "Поровну? Своя линия, иначе передний ряд, затем танк.", "Remis? Ten sam tor, potem przód, potem tank.", "Eşitse: aynı sütun, yoksa ön sıra, sonra tank.", "Sama jauh? Lajur sama, lalu depan, lalu tank.", "Xa bằng nhau? Cùng cột, rồi hàng trước, rồi đỡ đòn.", "同距離なら同じ列、次に前列、次にタンク。", "거리가 같으면 같은 줄, 앞줄, 탱커 순.", "距离相同：同列优先，再前排，再坦克。", "距離相同：同列優先，再前排，再坦克。"]),
    "ftue.rule3": (90, "rule card", ["It keeps that target until it falls or leaves range.", "Mantiene el objetivo hasta que caiga o se aleje.", "Mantém o alvo até ele cair ou sair do alcance.", "La cible reste jusqu'à sa chute ou hors de portée.", "Das Ziel bleibt, bis es fällt oder außer Reichweite ist.", "Tiene il bersaglio finché cade o esce dal raggio.", "Цель держит, пока та не падёт или не уйдёт.", "Trzyma cel, aż padnie lub wyjdzie z zasięgu.", "Hedef düşene ya da menzilden çıkana dek sürer.", "Target dipertahankan sampai tumbang atau menjauh.", "Giữ mục tiêu đến khi nó gục hoặc ra khỏi tầm.", "倒れるか射程外まで同じ敵を狙う。", "쓰러지거나 사거리를 벗어날 때까지 유지합니다.", "目标倒下或出射程前不换。", "目標倒下或出射程前不換。"]),
    "ftue.near": (20, "rule card diagram", ["Nearest", "Más cercano", "Mais próximo", "Le plus proche", "Am nächsten", "Più vicino", "Ближайший", "Najbliższy", "En yakın", "Terdekat", "Gần nhất", "一番近い", "가장 가까움", "最近", "最近"]),
    "ftue.lane": (20, "rule card diagram", ["Same lane", "Mismo carril", "Mesma coluna", "Même couloir", "Gleiche Spur", "Stessa corsia", "Своя линия", "Ten sam tor", "Aynı sütun", "Lajur sama", "Cùng cột", "同じ列", "같은 줄", "同一列", "同一列"]),
    "ftue.held": (20, "rule card diagram", ["Held", "Fijado", "Mantido", "Maintenue", "Gehalten", "Mantenuto", "Держит", "Trzymany", "Kilitli", "Ditahan", "Giữ mục tiêu", "固定", "유지", "锁定", "鎖定"]),
    "ftue.scout": (60, "scout note, fort 8", ["Tap i to read. Tap a pack to choose.", "i para leer. Toca un grupo para elegir.", "i para ler. Toque num grupo para escolher.", "i pour lire. Touchez un clan pour choisir.", "i zum Lesen. Volk antippen zum Wählen.", "i per leggere. Tocca un gruppo per sceglierlo.", "i: прочитать. Нажмите набор, чтобы выбрать.", "i: czytaj. Dotknij grupy, by wybrać.", "i ile oku. Seçmek için gruba dokun.", "i untuk baca. Ketuk kelompok untuk memilih.", "Chạm i để xem. Chạm tộc để chọn.", "iで情報。タップで種族を選択。", "i는 정보, 누르면 선택.", "点 i 查看，点阵营选择。", "點 i 查看，點陣營選擇。"]),
    "ftue.two_packs": (60, "scout note, fort 11", ["Now choose two packs.", "Ahora elige dos grupos.", "Agora escolha dois grupos.", "Choisissez maintenant deux clans.", "Wähle jetzt zwei Völker.", "Ora scegli due gruppi.", "Теперь выберите два набора.", "Teraz wybierz dwie grupy.", "Artık iki grup seç.", "Sekarang pilih dua kelompok.", "Giờ hãy chọn hai tộc.", "今度は2種族を選ぼう。", "이제 두 진영을 고르세요.", "现在选择两个阵营。", "現在選擇兩個陣營。"]),
    "ftue.reroll": (60, "fort 9 strip", ["Swap troops once for free.", "Cambia las tropas gratis una vez.", "Troque as tropas grátis uma vez.", "Changez les troupes, 1 fois gratuit.", "Einmal gratis Truppen tauschen.", "Cambia le truppe gratis una volta.", "Один раз смените выбор бесплатно.", "Raz za darmo wymień oddziały.", "Birlikleri bir kez bedava değiştir.", "Tukar pasukan gratis sekali.", "Đổi lính miễn phí 1 lần.", "無料で1回だけ入れ替え。", "무료로 한 번 교체하세요.", "可免费换一次部队。", "可免費換一次部隊。"]),
    "ftue.reroll_done": (60, "after the free reroll", ["New offers, same credits.", "Nuevas ofertas, mismos puntos.", "Novas ofertas, mesmos pontos.", "Nouvelles offres, mêmes points.", "Neue Auswahl, gleiche Punkte.", "Nuove offerte, stessi punti.", "Новый выбор, очки те же.", "Nowe oferty, te same punkty.", "Yeni teklifler, aynı puan.", "Tawaran baru, poin tetap.", "Khay mới, điểm tuyển không đổi.", "新しい候補、ポイントはそのまま。", "새 후보, 점수는 그대로.", "新的候选，点数不变。", "新的候選，點數不變。"]),
    "ftue.fort_double": (60, "rune fort note", ["The fort's faction breaks the seal twice as fast.", "La facción preferida rompe el doble.", "A facção preferida quebra em dobro.", "La faction voulue brise deux fois plus.", "Das Wunschvolk bricht doppelt.", "La fazione richiesta rompe il doppio.", "Нужная фракция ломает печать вдвое.", "Wybrana frakcja łamie pieczęć podwójnie.", "İstenen taraf mührü iki kat kırar.", "Faksi pilihan memecah segel dua kali.", "Phe pháo đài chuộng phá ấn gấp đôi.", "砦が好む勢力は封印を2倍削る。", "요새가 원하는 진영은 봉인 2배.", "堡垒偏好的阵营破印翻倍。", "堡壘偏好的陣營破印翻倍。"]),
    "ftue.synergy": (60, "synergy note", ["Two troop types, one faction: +1 shield.", "Dos tipos de una facción: +1 escudo.", "Dois tipos da mesma facção: +1 escudo.", "Deux types d'une faction : +1 bouclier.", "Zwei Arten, ein Volk: +1 Schild.", "Due tipi, una fazione: +1 scudo.", "Два отряда одной фракции: +1 щит.", "Dwa typy jednej frakcji: +1 tarczy.", "Aynı taraftan iki tür: +1 kalkan.", "Dua jenis satu faksi: +1 perisai.", "2 loại lính cùng phe: +1 khiên.", "同じ勢力の2種でシールド+1。", "같은 진영 2종: 보호막 +1.", "同阵营两种部队：护盾+1。", "同陣營兩種部隊：護盾+1。"]),
    "ftue.phoenix": (60, "Phoenix note", ["Phoenix strikes the farthest enemy in reach.", "El fénix ataca al más lejano a su alcance.", "A fênix ataca o mais distante ao alcance.", "Le phénix vise le plus lointain à portée.", "Der Phönix trifft den Fernsten in Reichweite.", "La fenice colpisce il più lontano a tiro.", "Феникс бьёт самого дальнего в радиусе.", "Feniks bije najdalszego w zasięgu.", "Anka menzildeki en uzağı vurur.", "Phoenix menyerang yang terjauh.", "Phượng hoàng đánh địch xa nhất trong tầm.", "不死鳥は射程内の一番遠い敵を狙う。", "불사조는 사거리 내 가장 먼 적을 칩니다.", "凤凰攻击射程内最远的敌人。", "鳳凰攻擊射程內最遠的敵人。"]),
}


def keys_in(path):
    with path.open(encoding="utf-8-sig", newline="") as f:
        return {row[0] for row in csv.reader(f) if row}


def append(path, rows):
    """Appends the rows whose key is not there yet, keeping the file's line ending."""
    have = keys_in(path)
    rows = [r for r in rows if r[0] not in have]
    if not rows:
        return 0
    data = path.read_bytes()
    eol = "\r\n" if b"\r\n" in data else "\n"
    out = io.StringIO()
    csv.writer(out, lineterminator=eol).writerows(rows)
    lead = b"" if data.endswith(b"\n") else eol.encode()
    path.write_bytes(data + lead + out.getvalue().encode("utf-8"))
    return len(rows)


def main():
    for i, lang in enumerate(LANGS):
        added = append(RUNTIME / f"{lang}.csv", [[k, v[2][i]] for k, v in KEYS.items()])
        print(f"{lang}: +{added}")
        if lang != "en":
            append(HANDOFF / "strings" / f"{lang}.csv", [[k, v[2][i]] for k, v in KEYS.items()])
    print("STRINGS_EN: +%d" % append(HANDOFF / "STRINGS_EN.csv", [[k, v[2][0], v[0], v[1]] for k, v in KEYS.items()]))


if __name__ == "__main__":
    main()
