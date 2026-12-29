#!/usr/bin/env python3
"""Cuts, layers and levels CC0 recordings into the game's cues.  build_audio.py SOURCE_DIR
SOURCE_DIR holds dl/ (music by RandomMind) and x/ (packs by Kenney and rubberduck), see SOURCES.csv.
Nothing is synthesized: every cue starts from a recording."""
import csv, json, subprocess, sys, re
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
R=Path(__file__).resolve().parents[3]; S=Path(sys.argv[1]); O=R/'game/Assets/Resources/Audio'; O.mkdir(parents=True,exist_ok=True)
D='80-CC0-RPG-SFX_0/'; K='RPGsounds_Kenney/'; X='sfx_100_v2/'
def src(n):
    d,b=n.split('/'); return next(p for p in (S/'x'/d).rglob(b+'.*') if p.suffix in('.ogg','.wav'))
# cue: (peak dBFS, longest ms, variants); variant = list of layers (file, gain dB, pitch, delay ms)
C={
'S01_drop':(-9,350,[[(D+f'item_wood_0{i}',0,1,0)] for i in (1,2,3)]+[[(D+'wood_01',0,1.1,0)]]),
'S02_merge':(-5,900,[[(D+'item_stone_0%d'%(i+1),0,1,0),(X+'sfx100v2_glass_0%d'%(i+1),-8,p,60),(D+'item_gem_0%d'%(i+1),-4,p,90)] for i,p in enumerate((1,1.06,1.12,.95))]),
'S03_refused':(-12,300,[[(K+'dropLeather',0,1,0)],[(K+'handleSmallLeather',0,.95,0)]]),
'S04_hit':(-9,450,[[(X+'sfx100v2_wood_hit_01',0,1,0)],[(X+'sfx100v2_wood_hit_02',0,1,0)],[(X+'sfx100v2_wood_hit_03',0,1,0)],[(X+'sfx100v2_metal_hit_01',-3,1.1,0),(D+'wood_03',0,1,0)],[(X+'sfx100v2_metal_hit_02',-3,1.1,0),(D+'wood_04',0,1,0)]]),
'S05_seal':(-8,600,[[(D+'item_stone_0%d'%i,0,1,0),(X+'sfx100v2_glass_0%d'%(i+1),-12,.9,30)] for i in (1,2,3,4)]),
'S06_seal_open':(-3,2200,[[(D+'stones_01',0,.9,0),(X+'sfx100v2_metal_hit_01',-4,.7,40),(K+'doorOpen_1',-2,.9,250),(D+'stones_03',-6,1,420)]]),
'S07_coins':(-8,900,[[(D+f'item_coins_0{i}',0,1,0)] for i in (1,2,3,4)]),
'S08_unlock':(-6,1200,[[(D+'lock_01',0,1,0),(K+'creak2',-6,1.1,120),(K+'cloth2',-2,1,350)]]),
'S09_press':(-13,220,[[(D+'wood_02',0,1.25,0)],[(D+'wood_05',0,1.25,0)],[(D+'item_wood_01',0,1.3,0)],[(D+'item_wood_02',0,1.3,0)]]),
'S10_recruit':(-10,450,[[(K+'handleCoins',-6,1.1,0),(D+'item_wood_03',0,1,70)],[(K+'handleCoins2',-6,1.1,0),(D+'item_wood_02',0,1,70)]]),
'S11_squad_out':(-9,700,[[(K+'cloth1',0,1,0),(D+'item_wood_02',-3,.8,60)],[(K+'cloth3',0,1,0),(D+'item_wood_03',-3,.8,60)]]),
'S12_cloth_open':(-11,600,[[(K+'cloth2',0,1,0)],[(K+'cloth4',0,1,0)]]),
'S13_strap':(-11,350,[[(K+'beltHandle1',0,1,0)],[(K+'beltHandle2',0,1,0)]]),
'S14_star':(-6,700,[[(X+'sfx100v2_metal_0%d'%i,0,p,0),(D+'item_gem_0%d'%i,-3,p,20)] for i,p in ((1,1),(2,1.12),(3,1.25))]),
}
M={ # name: (file, start s, length s or None, mode, loudness LUFS)
'M01_hub':('Loop_The_Old_Tower_Inn.wav',0,None,'loop',-20),
'M02_field':('Loop_The_Bards_Tale.wav',0,None,'loop',-19),
'M03_siege':('battle_1.wav',0,None,'xloop',-18),
'M04_win':('victory.wav',0,9,'sting',-15),
'M05_loss':('defeat.wav',0,8,'sting',-18)}
def ff(*a): return subprocess.run(['ffmpeg','-v','error','-y',*map(str,a)],check=True,capture_output=True,text=True)
def peak(p):
    t=subprocess.run(['ffmpeg','-nostats','-i',str(p),'-af','volumedetect','-f','null','-'],capture_output=True,text=True).stderr
    return float(re.search(r'max_volume: (-?[\d.]+)',t).group(1))
def lufs(p):
    t=subprocess.run(['ffmpeg','-nostats','-i',str(p),'-af','ebur128','-f','null','-'],capture_output=True,text=True).stderr
    return float(re.findall(r'I:\s+(-?[\d.]+) LUFS',t)[-1])
def sfx(a):
    name,i,(pk,ms,_),layers=a; out=O/f'{name}_{i+1}.wav'; tmp=out.with_suffix('.tmp.wav'); inp=[]; f=[]
    for j,(n,g,p,d) in enumerate(layers):
        inp+=['-i',src(n)]
        f.append(f'[{j}:a]aformat=sample_rates=44100:channel_layouts=mono,silenceremove=start_periods=1:start_threshold=-45dB,asetrate={int(44100*p)},aresample=44100,volume={g}dB,adelay={d}[a{j}]')
    n=len(layers); f.append(''.join(f'[a{j}]' for j in range(n))+f'amix=inputs={n}:normalize=0,highpass=f=70,atrim=0:{ms/1000},afade=t=out:st={ms*.7/1000}:d={ms*.3/1000}[o]')
    ff(*inp,'-filter_complex',';'.join(f),'-map','[o]','-c:a','pcm_s16le',tmp)
    ff('-i',tmp,'-af',f'volume={pk-peak(tmp)}dB','-c:a','pcm_s16le',out); tmp.unlink(); return out
def mus(a):
    name,(file,st,ln,mode,l)=a; p=S/'dl'/file; out=O/(name+'.wav'); g=l-lufs(p)
    dur=float(subprocess.run(['ffprobe','-v','error','-show_entries','format=duration','-of','csv=p=0',str(p)],capture_output=True,text=True).stdout)
    if mode=='xloop': # the last 2.5 s melt into the first 2.5 s, so end and start meet
        x=2.5; fl=f'[0:a]asplit[a][b];[a]atrim={x}:{dur},asetpts=PTS-STARTPTS[t];[b]atrim=0:{x},asetpts=PTS-STARTPTS[h];[t][h]acrossfade=d={x}:c1=qsin:c2=qsin[c]'
    elif mode=='sting': fl=f'[0:a]atrim={st}:{st+ln},asetpts=PTS-STARTPTS,afade=t=out:st={ln-3}:d=3[c]'
    else: fl='[0:a]anull[c]'
    ff('-i',p,'-filter_complex',fl+f';[c]volume={g}dB,alimiter=limit=0.85:level=false[o]','-map','[o]','-c:a','pcm_s16le',out); return out
with ThreadPoolExecutor(6) as ex:
    done=list(ex.map(sfx,[(n,i,c,v) for n,c in C.items() for i,v in enumerate(c[2])]))+list(ex.map(mus,M.items()))
    m=list(ex.map(lambda p:(p.name,peak(p),p.stat().st_size//1024),done))
for x in m: print('%-22s peak %6.1f dB %5d KB'%x)
