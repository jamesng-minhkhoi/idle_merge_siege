#!/usr/bin/env python3
"""Appends the unit-info / affinity keys to the 15 runtime CSVs and the handoff mirrors. Safe to run twice.

Usage (from the repository root): python3 game/Tools/apply_unit_info_strings.py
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
    "info.hp": (12, "troop card", ["HP {0}", "PV {0}", "PV {0}", "PV {0}", "LP {0}", "PS {0}", "ОЗ {0}", "PŻ {0}", "Can {0}", "HP {0}", "HP {0}", "HP {0}", "HP {0}", "生命 {0}", "生命 {0}"]),
    "info.atk": (12, "troop card", ["ATK {0}", "ATQ {0}", "ATQ {0}", "ATQ {0}", "ANG {0}", "ATT {0}", "АТК {0}", "ATK {0}", "Saldırı {0}", "ATK {0}", "ATK {0}", "攻撃 {0}", "공격 {0}", "攻击 {0}", "攻擊 {0}"]),
    "info.range": (14, "troop card, in squares", ["Range {0}", "Alcance {0}", "Alcance {0}", "Portée {0}", "Weite {0}", "Gittata {0}", "Дальн. {0}", "Zasięg {0}", "Menzil {0}", "Jarak {0}", "Tầm {0}", "射程 {0}", "사거리 {0}", "射程 {0}", "射程 {0}"]),
    "info.shield": (16, "troop card", ["Shield {0}", "Escudo {0}", "Escudo {0}", "Bouclier {0}", "Schild {0}", "Scudo {0}", "Щит {0}", "Tarcza {0}", "Kalkan {0}", "Perisai {0}", "Khiên {0}", "シールド {0}", "보호막 {0}", "护盾 {0}", "護盾 {0}"]),
    "info.skill": (18, "heading", ["Skill", "Habilidad", "Habilidade", "Talent", "Fähigkeit", "Abilità", "Умение", "Umiejętność", "Yetenek", "Keahlian", "Kỹ năng", "スキル", "기술", "技能", "技能"]),
    "info.troops": (18, "heading on a pack card", ["Troops", "Tropas", "Tropas", "Troupes", "Truppen", "Truppe", "Отряды", "Oddziały", "Birlikler", "Pasukan", "Lính", "部隊", "부대", "部队", "部隊"]),
    "info.later": (18, "after a troop name: not joined yet", ["later", "más tarde", "depois", "plus tard", "später", "più avanti", "позже", "później", "sonra", "nanti", "mở sau", "後で加入", "나중에 합류", "稍后加入", "稍後加入"]),
    "info.strong": (30, "shown troop hits this faction harder", ["{0} ×1.25", "{0} ×1,25", "{0} ×1,25", "{0} ×1,25", "{0} ×1,25", "{0} ×1,25", "{0} ×1,25", "{0} ×1,25", "{0} ×1,25", "{0} ×1,25", "{0} ×1,25", "{0} ×1.25", "{0} ×1.25", "{0} ×1.25", "{0} ×1.25"]),
    "info.weak": (30, "shown troop hits this faction softer", ["{0} ×0.80", "{0} ×0,80", "{0} ×0,80", "{0} ×0,80", "{0} ×0,80", "{0} ×0,80", "{0} ×0,80", "{0} ×0,80", "{0} ×0,80", "{0} ×0,80", "{0} ×0,80", "{0} ×0.80", "{0} ×0.80", "{0} ×0.80", "{0} ×0.80"]),
    "info.same": (60, "troop card matchup caption", [
        "Its own hits. Same faction ×1.00.", "Sus propios golpes. Misma facción ×1,00.", "Os golpes dela. Mesma facção ×1,00.", "Ses propres coups. Même faction ×1,00.", "Eigene Treffer. Gleiche Fraktion ×1,00.", "I suoi colpi. Stessa fazione ×1,00.", "Его удары. Своя фракция ×1,00.", "Jej ciosy. Ta sama frakcja ×1,00.", "Kendi vuruşları. Aynı taraf ×1,00.", "Serangannya. Faksi sama ×1,00.", "Đòn của lính này. Cùng phe ×1,00.", "この部隊の攻撃。同じ勢力は×1.00。", "이 부대의 공격 기준. 같은 진영 ×1.00.", "按该部队的攻击计算。同阵营×1.00。", "以該部隊的攻擊計算。同陣營×1.00。"]),
    "info.legend": (60, "under the affinity chain", [
        "Troop hits: forward ×1.25 · back ×0.80 · same ×1.00", "Golpes: a favor ×1,25 · en contra ×0,80 · igual ×1,00", "Golpes: a favor ×1,25 · contra ×0,80 · igual ×1,00", "Coups : sens ×1,25 · inverse ×0,80 · même ×1,00", "Treffer: vorwärts ×1,25 · zurück ×0,80 · gleich ×1,00", "Colpi: avanti ×1,25 · indietro ×0,80 · uguale ×1,00", "Удары: по стрелке ×1,25 · обратно ×0,80 · свои ×1,00", "Ciosy: zgodnie ×1,25 · wstecz ×0,80 · równe ×1,00", "Vuruş: ileri ×1,25 · geri ×0,80 · aynı ×1,00", "Serangan: maju ×1,25 · balik ×0,80 · sama ×1,00", "Đòn lính: thuận ×1,25 · ngược ×0,80 · cùng ×1,00", "部隊の攻撃：順×1.25 · 逆×0.80 · 同×1.00", "공격: 순방향 ×1.25 · 역방향 ×0.80 · 동일 ×1.00", "部队攻击：顺向×1.25 · 逆向×0.80 · 同阵营×1.00", "部隊攻擊：順向×1.25 · 逆向×0.80 · 同陣營×1.00"]),
    "info.synergy": (100, "from fort 12", [
        "2 troop types of one faction: +1 shield each. 3 roles: +1 first siege hit.", "2 tipos de una facción: +1 escudo cada uno. 3 roles: +1 primer golpe de asedio.", "2 tipos de uma facção: +1 escudo cada. 3 funções: +1 no 1º golpe do cerco.", "2 types d'une faction : +1 bouclier chacun. 3 rôles : +1 au 1er coup de siège.", "2 Typen einer Fraktion: je +1 Schild. 3 Rollen: +1 erster Belagerungstreffer.", "2 tipi di una fazione: +1 scudo ciascuno. 3 ruoli: +1 primo colpo d'assedio.", "2 вида одной фракции: +1 щит каждому. 3 роли: +1 первый удар осады.", "2 typy jednej frakcji: +1 tarczy każdy. 3 role: +1 pierwszy cios oblężenia.", "Bir taraftan 2 tür: her birine +1 kalkan. 3 rol: ilk kuşatma vuruşu +1.", "2 jenis satu faksi: +1 perisai masing-masing. 3 peran: +1 serangan kepung pertama.", "2 loại lính cùng phe: mỗi đội +1 khiên. 3 vai trò: +1 đòn công thành đầu.", "同じ勢力の2種類：各シールド+1。3つの役割：最初の攻城+1。", "같은 진영 2종: 각 보호막 +1. 역할 3개: 첫 공성 타격 +1.", "同阵营2种部队：各护盾+1。3种定位：首次攻城+1。", "同陣營2種部隊：各護盾+1。3種定位：首次攻城+1。"]),
    "info.close": (40, "pinned card", ["Tap outside or × to close", "Toca fuera o × para cerrar", "Toque fora ou × para fechar", "Touchez dehors ou × pour fermer", "Daneben oder × tippen: schließen", "Tocca fuori o × per chiudere", "Нажмите мимо или ×, чтобы закрыть", "Dotknij obok lub ×, by zamknąć", "Kapatmak için dışına veya × dokun", "Ketuk luar atau × untuk tutup", "Chạm ngoài hoặc × để đóng", "外側か×をタップで閉じる", "바깥이나 ×를 눌러 닫기", "点外部或×关闭", "點外部或×關閉"]),
    "info.release": (40, "held preview", ["Lift your finger to close", "Levanta el dedo para cerrar", "Solte o dedo para fechar", "Levez le doigt pour fermer", "Finger heben zum Schließen", "Alza il dito per chiudere", "Уберите палец, чтобы закрыть", "Unieś palec, aby zamknąć", "Kapatmak için parmağını kaldır", "Angkat jari untuk menutup", "Nhấc ngón tay để đóng", "指を離すと閉じる", "손가락을 떼면 닫힘", "松开手指关闭", "放開手指關閉"]),
    "info.hint": (46, "one-time shop tip", ["Hold a troop or tap i to read about it.", "Mantén una tropa o toca i para ver más.", "Segure uma tropa ou toque em i.", "Maintenez une troupe ou touchez i.", "Truppe halten oder i antippen.", "Tieni premuta una truppa o tocca i.", "Удерживайте отряд или нажмите i.", "Przytrzymaj oddział lub dotknij i.", "Birliği basılı tut veya i'ye dokun.", "Tahan pasukan atau ketuk i.", "Giữ một lính hoặc chạm i để xem.", "部隊を長押しかiをタップで詳細。", "부대를 길게 누르거나 i를 탭하세요.", "长按部队或点i查看详情。", "長按部隊或點i查看詳情。"]),
    "info.fort_prefers": (22, "RUNE / CRYSTAL, followed by a faction and ×2", ["Fort prefers", "El fuerte prefiere", "Forte prefere", "Fort sensible à", "Festung: Vorzug", "Il forte teme", "Крепости опасны", "Twierdza: słabość", "Kale tercihi", "Benteng memilih", "Pháo đài chuộng", "砦が弱い勢力", "요새 선호", "堡垒偏好", "堡壘偏好"]),
    "info.fort_changes": (50, "CRYSTAL", ["The fort's preference changes every round", "La preferencia del fuerte cambia cada ronda", "A preferência do forte muda a cada rodada", "La préférence du fort change à chaque tour", "Der Vorzug der Festung wechselt jede Runde", "La preferenza del forte cambia ogni turno", "Слабость крепости меняется каждый раунд", "Słabość twierdzy zmienia się co rundę", "Kalenin tercihi her turda değişir", "Pilihan benteng berubah tiap ronde", "Phe pháo đài chuộng đổi mỗi lượt", "砦の弱点は毎ラウンド変化", "요새 선호는 라운드마다 바뀜", "堡垒偏好每回合改变", "堡壘偏好每回合改變"]),
    "info.detail.E01": (70, "exact rule", [
        "Once each phase: that first hit does 2 less.", "Una vez por fase: ese primer golpe hace 2 menos.", "Uma vez por fase: o 1º golpe causa 2 a menos.", "Une fois par phase : ce 1er coup fait 2 de moins.", "Einmal je Phase: erster Treffer 2 weniger.", "Una volta per fase: il primo colpo fa 2 in meno.", "Раз за этап: первый удар слабее на 2.", "Raz na etap: pierwszy cios słabszy o 2.", "Her aşamada bir kez: ilk vuruş 2 az.", "Sekali tiap fase: pukulan pertama -2.", "Mỗi giai đoạn một lần: đòn đầu giảm 2.", "各フェーズ1回：最初の一撃を2軽減。", "단계마다 한 번: 첫 타격 피해 -2.", "每阶段一次：首次伤害-2。", "每階段一次：首次傷害-2。"]),
    "info.detail.E02": (60, "exact rule", ["First hit: +1 damage.", "Primer golpe: +1 de daño.", "1º golpe: +1 de dano.", "Premier coup : +1 dégât.", "Erster Treffer: +1 Schaden.", "Primo colpo: +1 danno.", "Первый удар: +1 урон.", "Pierwszy cios: +1 obrażeń.", "İlk vuruş: +1 hasar.", "Pukulan pertama: +1.", "Đòn đầu: +1 sát thương.", "最初の一撃：ダメージ+1。", "첫 타격: 피해 +1.", "首击：伤害+1。", "首擊：傷害+1。"]),
    "info.detail.E03": (60, "exact rule", ["Splash: 35% damage.", "Salpicadura: 35 % del daño.", "Respingo: 35% do dano.", "Éclat : 35 % des dégâts.", "Flächentreffer: 35 % Schaden.", "Colpo ad area: 35% del danno.", "Брызги: 35% урона.", "Rozprysk: 35% obrażeń.", "Sıçrama: hasarın %35'i.", "Percikan: 35% kerusakan.", "Lan sang: 35% sát thương.", "範囲ダメージ：35%。", "광역 피해: 35%.", "溅射：35%伤害。", "濺射：35%傷害。"]),
    "info.detail.G01": (70, "exact rule", ["Once, below half HP: heals 15% of max HP.", "Una vez, bajo media vida: cura 15 % de la máxima.", "Uma vez, abaixo da metade: cura 15% do máximo.", "Une fois, sous la moitié : soigne 15 % du max.", "Einmal unter halben LP: heilt 15 % der max. LP.", "Una volta, sotto metà PS: cura il 15% del max.", "Раз, ниже половины: лечит 15% макс. ОЗ.", "Raz, poniżej połowy: leczy 15% maks. PŻ.", "Bir kez, can yarının altında: %15 iyileşir.", "Sekali, di bawah separuh: pulih 15% HP maks.", "Một lần, khi dưới nửa máu: hồi 15% máu tối đa.", "HP半分未満で1回：最大HPの15%回復。", "HP 절반 미만 시 1회: 최대 HP의 15% 회복.", "生命低于一半时一次：回复最大生命15%。", "生命低於一半時一次：回復最大生命15%。"]),
    "info.detail.G03": (60, "{0} = heal at this rank", ["Every 3rd action: heals {0}.", "Cada 3.ª acción: cura {0}.", "A cada 3ª ação: cura {0}.", "Toutes les 3 actions : soigne {0}.", "Jede 3. Aktion: heilt {0}.", "Ogni 3ª azione: cura {0}.", "Каждое 3-е действие: лечит {0}.", "Co 3. akcję: leczy {0}.", "Her 3. eylemde: {0} iyileştirir.", "Tiap aksi ke-3: memulihkan {0}.", "Mỗi hành động thứ 3: hồi {0}.", "3回目の行動ごと：{0}回復。", "3번째 행동마다: {0} 회복.", "每第3次行动：回复{0}。", "每第3次行動：回復{0}。"]),
    "info.detail.G04": (60, "exact rule", ["First hit each phase: 2 less.", "Primer golpe de cada fase: 2 menos.", "1º golpe de cada fase: 2 a menos.", "1er coup de chaque phase : 2 de moins.", "Erster Treffer je Phase: 2 weniger.", "Primo colpo di ogni fase: 2 in meno.", "Первый удар этапа: на 2 слабее.", "Pierwszy cios etapu: o 2 mniej.", "Her aşamada ilk vuruş: 2 az.", "Pukulan pertama tiap fase: -2.", "Đòn đầu mỗi giai đoạn: giảm 2.", "各フェーズの最初の一撃を2軽減。", "단계별 첫 타격 피해 -2.", "每阶段首次受击：伤害-2。", "每階段首次受擊：傷害-2。"]),
    "info.detail.F01": (80, "exact rule", [
        "+2 shield at start. Resists the first chill only if shielded when hit.", "+2 de escudo al empezar. Resiste el primer frío solo si tiene escudo.", "+2 de escudo no início. Resiste ao 1º gelo só se tiver escudo.", "+2 bouclier au début. Résiste au 1er gel seulement avec un bouclier.", "+2 Schild zu Beginn. Erste Kälte prallt nur mit Schild ab.", "+2 scudo all'inizio. Resiste al primo gelo solo con lo scudo.", "+2 щита в начале. Первый холод блокируется, пока есть щит.", "+2 tarczy na start. Opiera się 1. zmrożeniu tylko z tarczą.", "Başta +2 kalkan. İlk donmaya yalnızca kalkanlıyken direnir.", "+2 perisai di awal. Tahan dingin pertama hanya bila berperisai.", "+2 khiên lúc đầu. Chỉ chặn đòn lạnh đầu nếu còn khiên khi trúng.", "開始時シールド+2。シールドがある時のみ最初の冷気を防ぐ。", "시작 시 보호막 +2. 보호막이 있을 때만 첫 냉기를 막음.", "开场护盾+2。仅在有护盾时抵挡首次冰冻。", "開場護盾+2。僅在有護盾時抵擋首次冰凍。"]),
    "info.detail.F04": (80, "{0} = shield cap at this rank", [
        "Every 3rd action: fills a shield up to {0}; only the missing amount.", "Cada 3.ª acción: rellena el escudo hasta {0}; solo lo que falta.", "A cada 3ª ação: completa o escudo até {0}; só o que falta.", "Toutes les 3 actions : remplit un bouclier jusqu'à {0}, le manque seul.", "Jede 3. Aktion: füllt einen Schild bis {0}, nur das Fehlende.", "Ogni 3ª azione: riempie uno scudo fino a {0}, solo il mancante.", "Каждое 3-е действие: щит до {0}, только недостающее.", "Co 3. akcję: uzupełnia tarczę do {0}, tylko brakujące.", "Her 3. eylemde: kalkanı {0} olana dek doldurur, yalnız eksiği.", "Tiap aksi ke-3: isi perisai sampai {0}, hanya kekurangannya.", "Mỗi hành động thứ 3: bù khiên tới {0}, chỉ phần còn thiếu.", "3回目の行動ごと：シールドを{0}まで不足分だけ補充。", "3번째 행동마다: 보호막을 {0}까지 부족분만 보충.", "每第3次行动：护盾补至{0}，只补缺额。", "每第3次行動：護盾補至{0}，只補缺額。"]),
}


def append(path, rows):
    """Adds rows whose key is not yet in the file; existing lines are left byte for byte."""
    data = path.read_bytes()
    newline = "\r\n" if b"\r\n" in data else "\n"
    present = {row[0] for row in csv.reader(io.StringIO(data.decode("utf-8-sig"))) if row}
    out = io.StringIO()
    writer = csv.writer(out, lineterminator=newline)
    writer.writerows(row for row in rows if row[0] not in present)
    added = out.getvalue()
    if not added:
        return
    if data and not data.endswith(b"\n"):
        added = newline + added
    path.write_bytes(data + added.encode("utf-8"))
    print(f"updated {path.relative_to(ROOT)}")


def main():
    for key, (_, _, texts) in KEYS.items():
        assert len(texts) == len(LANGS), key
    for index, lang in enumerate(LANGS):
        rows = [[key, value[2][index]] for key, value in KEYS.items()]
        append(RUNTIME / f"{lang}.csv", rows)
        if lang == "en":
            append(HANDOFF / "STRINGS_EN.csv", [[k, v[2][0], v[0], v[1]] for k, v in KEYS.items()])
        else:
            append(HANDOFF / "strings" / f"{lang}.csv", rows)


if __name__ == "__main__":
    main()
