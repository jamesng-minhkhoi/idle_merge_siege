#!/usr/bin/env python3
"""Real searches in both stores for release/KEYWORDS.csv. Public pages only, slow on purpose, nothing about us is sent.
keyword_search.py ios|android OUT.json   (one store per run, so that both can run side by side)"""
import json,re,sys,time,html,statistics as st,urllib.parse,urllib.request
P={
'en':('us','en',['merge army','merge battle','army strategy offline','castle siege','auto battler','idle merge']),
'es':('es','es',['fusionar tropas','juego de merge','batalla de ejercitos','asedio al castillo','estrategia sin internet','juegos idle']),
'pt-BR':('br','pt-BR',['juntar tropas','jogo de merge','batalha de exercitos','cerco ao castelo','estrategia offline','jogos idle']),
'fr':('fr','fr',['fusion armee','jeu de fusion','bataille armee','siege chateau','strategie hors ligne','jeu idle']),
'de':('de','de',['armee verschmelzen','merge spiele','armee schlacht','burg belagerung','strategie offline','idle spiele']),
'it':('it','it',['unire truppe','giochi merge','battaglia eserciti','assedio castello','strategia offline','giochi idle']),
'ru':('ru','ru',['слияние армии','игры слияние','битва армий','осада замка','стратегия без интернета','айдл игры']),
'pl':('pl','pl',['łączenie armii','gry merge','bitwa armii','oblężenie zamku','strategia offline','gry idle']),
'tr':('tr','tr',['asker birleştirme','birleştirme oyunu','ordu savaşı','kale kuşatma','internetsiz strateji','idle oyunlar']),
'id':('id','id',['gabung pasukan','game merge','perang pasukan','serang kastil','strategi offline','game idle']),
'vi':('vn','vi',['ghép quân','game ghép','trận chiến quân đội','công thành','chiến thuật offline','game nhàn rỗi']),
'ja':('jp','ja',['マージ 軍隊','マージゲーム','オートバトラー','攻城戦','戦略 オフライン','放置ゲーム']),
'ko':('kr','ko',['머지 군대','머지 게임','오토배틀러','공성전','전략 오프라인','방치형 게임']),
'zh-Hans':('cn','zh-CN',['合成军队','合成游戏','自走棋','攻城','单机策略','放置游戏']),
'zh-Hant':('tw','zh-TW',['合成軍隊','合成遊戲','自走棋','攻城','單機策略','放置遊戲'])}
def get(u):
    for k in range(4):
        try: return urllib.request.urlopen(urllib.request.Request(u,headers={'User-Agent':'Mozilla/5.0'}),timeout=25).read().decode('utf8','replace')
        except Exception as e: err=e; time.sleep(15*(k+1))
    return 'ERROR '+str(err)
store,out=sys.argv[1:]; res=[]
for lang,(cc,hl,ph) in P.items():
    for q in ph:
        e=urllib.parse.quote(q)
        if store=='ios':
            t=get(f'https://itunes.apple.com/search?term={e}&entity=software&country={cc}&limit=10')
            try: g=[(a['trackName'],a.get('userRatingCount',0)) for a in json.loads(t)['results']]
            except Exception: g=None
            time.sleep(3.2)
        else:
            t=get(f'https://play.google.com/store/search?q={e}&c=apps&hl={hl}&gl={cc}') if cc!='cn' else ''
            g=[]; 
            for m in re.finditer(r'\[\["([\w.]+)",7\]',t):
                n=re.search(r'"([^"]{2,80})",\["[^"]{0,6}",',t[m.end():m.end()+3000]) ; x=(m.group(1),0)
                if x not in g: g.append(x)
            for a in dict.fromkeys(re.findall(r'/store/apps/details\?id=([\w.]+)',t)):
                if (a,0) not in g: g.append((a,0))
            g=None if t.startswith('ERROR') else g[:10]; time.sleep(1.5)
        res.append(dict(store=store,language=lang,country=cc,phrase=q,games=g)); json.dump(res,open(out,'w'),ensure_ascii=False)
print(len(res),'searches,',sum(r['games'] is None for r in res),'failed,',sum(r['games']==[] for r in res),'empty')
