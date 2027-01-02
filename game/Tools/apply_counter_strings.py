#!/usr/bin/env python3
"""Appends the scout counter keys to the 15 runtime CSVs and the handoff mirrors. Only adds missing keys.

Usage (from the repository root): python3 game/Tools/apply_counter_strings.py
"""
from apply_ftue_strings import HANDOFF, LANGS, RUNTIME, append

# key: (max length, note, texts in LANGS order)
KEYS = {
    "scout.counter_title": (28, "scout strip heading", ["Suggested counters", "Contras sugeridos", "Counters sugeridos", "Contres conseillés", "Empfohlene Konter", "Contromosse consigliate", "Кого взять против", "Polecane kontry", "Önerilen karşılıklar", "Saran penangkal", "Gợi ý khắc quân địch", "おすすめの対抗", "추천 상성", "推荐克制", "推薦剋制"]),
    "scout.counter_chip": (32, "faction, then number of enemy squads it counters", ["{0} · foes: {1}", "{0} · enemigos: {1}", "{0} · inimigos: {1}", "{0} · ennemis : {1}", "{0} · Gegner: {1}", "{0} · nemici: {1}", "{0} · врагов: {1}", "{0} · wrogów: {1}", "{0} · düşman: {1}", "{0} · musuh: {1}", "{0} · {1} địch", "{0} · 敵{1}", "{0} · 적 {1}", "{0} · 敌人{1}", "{0} · 敵人{1}"]),
    "scout.counter_none": (50, "no open pack counters these enemies", ["No open pack counters these foes.", "Ningún grupo abierto los supera.", "Nenhum grupo aberto os supera.", "Aucun clan ouvert ne les contre.", "Kein offenes Volk kontert sie.", "Nessun gruppo aperto li contrasta.", "Открытые наборы их не бьют.", "Otwarte grupy ich nie kontrują.", "Açık gruplar onlara üstün değil.", "Belum ada kelompok penangkal.", "Chưa tộc nào mở khắc được địch.", "有利な陣営はまだありません。", "상성인 세력이 아직 없습니다.", "尚无可用的克制阵营。", "尚無可用的剋制陣營。"]),
    "scout.counter_locked": (40, "locked faction, then its unlock level", ["{0} unlocks at level {1}", "{0}: se abre en el nivel {1}", "{0}: abre no nível {1}", "{0} : niveau {1}", "{0} ab Level {1}", "{0}: dal livello {1}", "{0}: с уровня {1}", "{0}: od poziomu {1}", "{0}: {1}. seviyede açılır", "{0} terbuka di level {1}", "{0} mở ở cấp {1}", "{0}はレベル{1}で解放", "{0}: 레벨 {1}에 해제", "{0}在第{1}关解锁", "{0}在第{1}關解鎖"]),
}


def main():
    for i, lang in enumerate(LANGS):
        rows = [[k, v[2][i]] for k, v in KEYS.items()]
        print(f"{lang}: +{append(RUNTIME / f'{lang}.csv', rows)}")
        if lang != "en":
            append(HANDOFF / "strings" / f"{lang}.csv", rows)
    print("STRINGS_EN: +%d" % append(HANDOFF / "STRINGS_EN.csv", [[k, v[2][0], v[0], v[1]] for k, v in KEYS.items()]))


if __name__ == "__main__":
    main()
