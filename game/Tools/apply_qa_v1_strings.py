#!/usr/bin/env python3
"""Applies the QA V1 ability and cue texts to the 13 languages besides en and vi, in both the handoff source
(Idle_Merge_Siege_Handoff/content/strings) and the game copy (Assets/Resources/Strings). en and vi are already
edited. Rows are replaced in place; key order and every other row stay. Safe to run twice.
Run build_text.py afterwards so the Japanese, Korean and Chinese fonts contain the new characters."""
import os

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..'))
DIRS = [ROOT + '/Idle_Merge_Siege_Handoff/content/strings', ROOT + '/game/Assets/Resources/Strings']
KEYS = ['ability.E01', 'ability.G01', 'ability.F01', 'ability.F02', 'ability.F03', 'ability.F04',
        'battle.blocked', 'battle.resisted']

TEXT = {
    'de': ['Schützt beim 1. Treffer den Freund dahinter oder nahebei.', 'Heilt sich einmal, wenn unter halbem Leben.',
           'Startet mit Schild, der die erste Kälte abwehren kann.', 'Treffer 1, 5, 9 lassen den Gegner aussetzen.',
           'Stärker, wenn er allein in der Spalte startet.', 'Füllt den Schild des Schwächsten bis Geist-Rang + 1.',
           'Geblockt', 'Abgewehrt'],
    'es': ['Suaviza el 1.er golpe al aliado de atrás o al más cercano.', 'Se cura una vez al bajar de media vida.',
           'Empieza con un escudo que puede resistir el primer frío.', 'Sus golpes 1, 5 y 9 dejan sin turno al rival.',
           'Más fuerte si empieza solo en su columna.', 'Rellena el escudo del más débil hasta su propio rango + 1.',
           'Bloqueado', 'Resistido'],
    'fr': ["Adoucit le 1er coup sur l'allié derrière, sinon le proche.", 'Se soigne une fois sous la moitié de sa vie.',
           'Commence avec un bouclier qui peut résister au 1er gel.', "Ses coups 1, 5, 9 font passer un tour à l'ennemi.",
           "Plus fort s'il commence seul dans sa colonne.", "Bouclier du plus faible rechargé : rang de l'Esprit + 1.",
           'Bloqué', 'Résisté'],
    'it': ["Attenua il 1° colpo sull'alleato dietro, o sul più vicino.", 'Si cura una volta sotto metà salute.',
           'Inizia con uno scudo che può resistere al primo gelo.', 'I colpi 1, 5 e 9 fanno saltare il turno al nemico.',
           'Più forte se inizia solo nella sua colonna.', 'Ricarica lo scudo del più debole: grado dello Spirito + 1.',
           'Bloccato', 'Resistito'],
    'pt-BR': ['Suaviza o 1º golpe no aliado de trás, ou no mais perto.', 'Cura a si mesmo uma vez abaixo de meia vida.',
              'Começa com um escudo que pode resistir ao 1º gelo.', 'Os golpes 1, 5 e 9 tiram um turno do rival.',
              'Mais forte se começar sozinho na coluna.', 'Recarrega o escudo do mais fraco: nível do Espírito + 1.',
              'Bloqueado', 'Resistiu'],
    'ru': ['Смягчает 1-й удар по союзнику сзади, иначе по ближнему.', 'Раз лечит себя, когда здоровья меньше половины.',
           'Начинает со щитом, который может отразить первый холод.', 'Удары 1, 5, 9 заставляют врага пропустить ход.',
           'Сильнее, если начинает один в столбце.', 'Восполняет щит слабейшему до «ранг духа + 1».',
           'Блок', 'Устоял'],
    'pl': ['Osłabia 1. cios w sojusznika z tyłu, inaczej najbliższego.', 'Raz leczy się, gdy ma mniej niż pół zdrowia.',
           'Zaczyna z tarczą, która może odeprzeć pierwszy chłód.', 'Ciosy 1, 5 i 9 zabierają wrogowi turę.',
           'Silniejszy, gdy zaczyna sam w kolumnie.', 'Uzupełnia tarczę najsłabszego do: ranga Ducha + 1.',
           'Blok', 'Odparte'],
    'tr': ['Arkasındaki, yoksa en yakın dostun ilk darbesini azaltır.', 'Canı yarının altına inince bir kez iyileşir.',
           'İlk soğuğa direnebilen bir kalkanla başlar.', '1., 5. ve 9. vuruşu düşmana tur kaçırtır.',
           'Sütununda yalnız başlarsa daha güçlüdür.', "En zayıfın kalkanını Ruh rütbesi + 1'e doldurur.",
           'Engellendi', 'Direndi'],
    'id': ['Meredam serangan pertama ke teman di belakang/terdekat.', 'Sekali memulihkan diri saat di bawah separuh nyawa.',
           'Mulai dengan perisai yang bisa menahan beku pertama.', 'Serangan ke-1, 5, 9 membuat musuh kehilangan giliran.',
           'Lebih kuat jika mulai sendirian di kolomnya.', 'Isi perisai teman terlemah sampai tingkat Roh + 1.',
           'Ditahan', 'Kebal'],
    'ja': ['後ろの味方（いなければ近く）への初撃を弱める。', 'HPが半分未満になると一度だけ自分を回復。',
           '盾付きで開始。最初の凍えを防ぐことがある。', '1・5・9回目の攻撃で敵の行動を1回止める。',
           '開始時に列で一人なら強くなる。', '一番弱い味方の盾を自分のランク+1まで補う。',
           'ガード', '抵抗'],
    'ko': ['뒤의 아군(없으면 가까운 아군)의 첫 피해를 줄여요.', '체력이 절반 아래면 한 번 스스로 회복해요.',
           '방패로 시작해요. 첫 냉기를 막을 수 있어요.', '1, 5, 9번째 공격에 적이 한 차례 쉬어요.',
           '시작할 때 열에 혼자면 강해져요.', '가장 약한 아군의 방패를 자신의 등급+1까지 채워요.',
           '막음', '저항'],
    'zh-Hans': ['减轻身后友军（否则最近友军）首次受到的伤害。', '生命低于一半时自我治疗一次。',
                '开场带护盾，可抵抗第一次寒冻。', '第1、5、9次攻击使敌人跳过一回合。',
                '开场时独占一列则更强。', '将最虚弱友军的护盾补到自身阶级+1。',
                '格挡', '抵抗'],
    'zh-Hant': ['減輕身後夥伴（否則最近夥伴）首次受到的傷害。', '生命低於一半時自我治療一次。',
                '開場帶護盾，可抵抗第一次寒凍。', '第1、5、9次攻擊使敵人略過一回合。',
                '開場時獨占一列則更強。', '將最虛弱夥伴的護盾補到自身階級+1。',
                '格擋', '抵抗'],
}


def quote(value):
    return '"' + value.replace('"', '""') + '"' if ',' in value or '"' in value else value


for language, values in TEXT.items():
    new = dict(zip(KEYS, values))
    for folder in DIRS:
        path = f'{folder}/{language}.csv'
        with open(path, encoding='utf-8', newline='') as f:
            rows = f.read().split('\n')
        found = set()
        for i, row in enumerate(rows):
            key = row.split(',', 1)[0]
            if key in new:
                rows[i] = key + ',' + quote(new[key]) + ('\r' if row.endswith('\r') else '')
                found.add(key)
        missing = set(KEYS) - found
        if missing:
            raise SystemExit(f'{path}: missing {sorted(missing)}')
        with open(path, 'w', encoding='utf-8', newline='') as f:
            f.write('\n'.join(rows))
        print('updated', path)
