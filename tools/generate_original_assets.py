#!/usr/bin/env python3
"""Deterministic procedural dark-fantasy asset generator. Requires Pillow 10.3.0."""
from __future__ import annotations
import argparse, json, math, random, struct, wave
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

ROOT=Path(__file__).resolve().parents[1]; AS=ROOT/'assets'; S=3
COLORS={'Fire':(226,75,24),'Cold':(75,190,235),'Lightning':(250,220,85),'Chaos':(151,65,220),'Acid':(100,220,55),'Physical':(190,190,180)}
def data(folder, ident):
    try: return json.loads((ROOT/'data'/folder/f'{ident}.json').read_text(encoding='utf-8'))
    except (OSError,ValueError): return {}
def canvas(size, color=(0,0,0,0)):
    return Image.new('RGBA',(size*S,size*S),color)
def poly(d, pts, fill, outline=None, width=1):
    p=[(int(x*S),int(y*S)) for x,y in pts]; d.polygon(p,fill=fill)
    if outline: d.line(p+[p[0]],fill=outline,width=max(1,int(width*S)),joint='curve')
def line(d, pts, fill, width=1): d.line([(int(x*S),int(y*S)) for x,y in pts],fill=fill,width=max(1,int(width*S)),joint='curve')
def ellipse(d, box, fill, outline=None, width=1): d.ellipse(tuple(int(v*S) for v in box),fill=fill,outline=outline,width=max(1,int(width*S)))
def finish(im,size,grain=0):
    im=im.resize((size,size),Image.Resampling.LANCZOS)
    if grain:
        p=im.load(); rng=random.Random(9173+size)
        for y in range(size):
            for x in range(size):
                r,g,b,a=p[x,y]
                if a: n=rng.randint(-grain,grain); p[x,y]=(max(0,min(255,r+n)),max(0,min(255,g+n)),max(0,min(255,b+n)),a)
    return im

def frame(im, ornate=False):
    d=ImageDraw.Draw(im); n=im.width/S
    d.rectangle((5*S,5*S,(n-6)*S,(n-6)*S),outline=(15,12,12,255),width=4*S)
    d.rectangle((8*S,8*S,(n-9)*S,(n-9)*S),outline=(110,78,38,255) if ornate else (83,91,94,255),width=2*S)
    for x in (12,n-13):
        for y in (12,n-13): ellipse(d,(x-2,y-2,x+2,y+2),(190,139,55,255),outline=(40,27,16,255))
    if ornate: d.rectangle((13*S,13*S,(n-14)*S,(n-14)*S),outline=(207,156,64,210),width=S)

def glow(im, color, radius=12):
    lay=Image.new('RGBA',im.size); d=ImageDraw.Draw(lay); n=im.width/S
    ellipse(d,(n*.22,n*.22,n*.78,n*.78),(*color,105)); im.alpha_composite(lay.filter(ImageFilter.GaussianBlur(radius*S)))

def icon(ident, kind, color, size=128, cls=''):
    im=canvas(size,(13,17,22,255)); d=ImageDraw.Draw(im); frame(im,kind=='unique'); glow(im,color,10)
    cx=size/2; rng=random.Random(sum(map(ord,ident)))
    if kind=='gem':
        shape=ident[-1]; pts={'0':[(48,25),(70,25),(82,38),(82,59),(60,78),(38,59),(38,38)],'1':[(40,32),(70,32),(78,43),(70,68),(40,68),(32,43)],'2':[(60,22),(80,43),(60,75),(40,43)],'3':[(43,27),(69,35),(76,55),(60,73),(42,57)],'4':[(60,20),(76,43),(60,77),(44,43)],'5':[(42,33),(60,24),(78,33),(78,57),(60,71),(42,57)]}.get(shape[-1],[(60,22),(80,43),(60,75),(40,43)])
        poly(d,pts,(color[0]//2,color[1]//2,color[2]//2,255),(190,205,210,255),2)
        for i in range(1,len(pts)-1): poly(d,[pts[0],pts[i],pts[i+1]],(min(255,color[0]+35),min(255,color[1]+35),min(255,color[2]+35),180))
        ellipse(d,(45,33,50,38),(255,255,245,230))
    elif kind in ('skill','unique'):
        # Every skill has a bespoke central glyph composed of sharp vector strokes.
        forms={'SKL001':[(60,27),(72,42),(64,42),(75,56),(58,50),(51,62),(49,44)],'SKL002':[(60,23),(64,43),(78,33),(68,49),(88,52),(68,56),(78,72),(62,63),(57,83),(54,62),(38,73),(49,56),(31,51),(51,47)],'SKL003':[(42,28),(55,43),(48,52),(65,60),(55,74),(72,82)],'SKL004':[(42,39),(59,30),(76,42),(72,60),(57,70),(44,62),(50,50),(66,46)],'SKL005':[(35,65),(46,52),(58,44),(72,42),(84,48),(74,56),(61,54),(49,63)],'SKL006':[(60,23),(55,48),(64,48),(52,78),(58,56),(50,56)],'SKL007':[(42,32),(48,59),(54,42),(60,73),(67,45),(73,62),(78,32)],'SKL008':[(42,52),(49,40),(57,48),(63,35),(72,50),(80,57),(73,68),(54,70),(42,62)],'SKL009':[(52,28),(69,29),(64,51),(75,51),(57,78),(60,57),(49,57)],'SKL010':[(60,28),(76,35),(80,51),(68,48),(75,63),(59,73),(43,62),(50,55),(40,44),(55,47)]}
        iid=ident if kind=='skill' else ''
        pts=forms.get(iid,[(60,27),(75,48),(67,72),(48,68),(43,48)])
        poly(d,pts,(*color,255),(255,213,120,255),2)
        for p in pts[::2]: ellipse(d,(p[0]-2,p[1]-2,p[0]+2,p[1]+2),(255,235,160,255))
    else:
        # equipment silhouette selected directly from data ItemClass
        c=cls.lower(); metal=(115,132,139,255); gold=(193,142,54,255); dark=(35,30,28,255)
        if any(x in c for x in ('wand','staff','sword','dagger','bow')):
            if 'bow' in c:
                line(d,[(40,25),(53,42),(58,60),(53,78),(40,95)],gold,4); line(d,[(40,25),(40,95)],(218,204,161,255),1)
            else:
                line(d,[(44,79),(75,32)],metal,7); line(d,[(39,73),(52,84)],gold,4)
                if 'wand' in c or 'staff' in c: ellipse(d,(69,24,82,37),(*color,255),outline=gold,width=2)
                if 'sword' in c: line(d,[(53,65),(73,78)],gold,4)
        elif 'ring' in c or 'amulet' in c:
            ellipse(d,(37,37,80,80),None,outline=gold,width=7); ellipse(d,(52,35,67,50),(*color,255),outline=metal,width=2)
            if 'amulet' in c: line(d,[(40,35),(60,22),(78,35)],gold,2)
        elif 'quiver' in c:
            poly(d,[(43,34),(73,30),(77,78),(48,87)],(91,50,27,255),gold,2)
            for x in (50,59,68): line(d,[(x,40),(x-7,19)],(190,180,150,255),2)
        elif 'shield' in c:
            poly(d,[(35,28),(82,28),(78,65),(59,85),(39,66)],metal,gold,3); ellipse(d,(53,43,65,55),(*color,255))
        else:
            poly(d,[(38,35),(48,25),(72,25),(82,36),(76,55),(80,74),(65,80),(59,68),(52,80),(38,72),(43,55)],metal,gold,2)
            line(d,[(60,37),(60,67)],(205,180,115,255),2)
        if kind=='unique':
            for a in range(0,360,45):
                x=cx+38*math.cos(math.radians(a)); y=cx+38*math.sin(math.radians(a)); ellipse(d,(x-2,y-2,x+2,y+2),(255,199,77,255))
    return finish(im,size,2)

def sprite(ident):
    im=canvas(128); d=ImageDraw.Draw(im); seed=sum(map(ord,ident)); rng=random.Random(seed)
    palettes=[(55,63,68),(112,74,65),(68,57,88),(76,80,75),(98,55,51)]
    col=palettes[seed%len(palettes)]; accent=(60,225,208,255) if ident in ('HERO_ASHWALKER','MON001') else (238,111,46,255)
    # soft foot shadow, torso and hood/helm remain alpha cutout
    ellipse(d,(32,104,96,119),(12,10,17,115)); poly(d,[(39,57),(48,42),(78,42),(89,61),(84,105),(42,105)],(*col,255),(22,23,27,255),2)
    poly(d,[(42,52),(46,27),(60,17),(78,27),(84,53),(73,45),(53,45)],(*col,255),(20,20,23,255),2)
    ellipse(d,(51,38,56,42),accent); ellipse(d,(69,38,74,42),accent)
    line(d,[(74,80),(98,45)],(165,151,122,255),5); poly(d,[(94,48),(101,30),(106,50)],accent,(220,210,170,255),1)
    for i in range(3): line(d,[(45+i*15,89),(39+i*15,104)],(105,84,64,255),2)
    return finish(im,128,1)

def tile(name):
    seed=sum(map(ord,name)); rng=random.Random(seed); base=(34+seed%30,37+(seed//3)%25,40+(seed//7)%25); im=canvas(256,(*base,255)); d=ImageDraw.Draw(im)
    # periodic low-frequency illumination and modular stone seams
    pix=im.load()
    for y in range(256):
        for x in range(256):
            wavev=math.sin(2*math.pi*x/256)*math.cos(2*math.pi*y/256)*5
            n=rng.randrange(-2,3); pix[x,y]=tuple(max(0,min(255,int(c+wavev+n))) for c in base)+(255,)
    if name=='TILE_BRIDGE':
        for y in range(0,256,32): d.line((0,y*S,255*S,y*S),fill=(20,17,16,255),width=2*S)
        for y in range(8,256,32):
            for x in range(14,256,32): ellipse(d,(x-2,y-2,x+2,y+2),(140,116,77,255))
    else:
        for y in range(0,256,64):
            off=32 if (y//64)%2 else 0
            for x in range(-64,320,64):
                xx=x+off; d.rectangle((xx*S,y*S,(xx+62)*S,(y+62)*S),outline=(base[0]+22,base[1]+23,base[2]+24,255),width=2*S)
                if rng.random()<.4: line(d,[(xx+8,y+20),(xx+20,y+28),(xx+18,y+38)],(17,18,19,255),1)
    if 'WATER' in name:
        for k in range(8):
            y=k*34; line(d,[(x,y+int(5*math.sin((x/256)*math.tau+k))) for x in range(257)],(45,107,115,170),1)
    return finish(im,256,1).convert('RGB')

def audio(path, mode):
    rate=22050; duration={'BOSS_PHASE':1.4,'LEVEL_UP':1.1}.get(mode,.42); count=int(rate*duration); rng=random.Random(sum(map(ord,mode)))
    with wave.open(str(path),'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(rate); buf=bytearray()
        for i in range(count):
            t=i/rate; env=(1-math.exp(-t*90))*math.exp(-t*(2.4 if 'BOSS' in mode else 5.5)); f={'HIT_PHYS':95,'HIT_CRIT':180,'SKILL_CAST':440,'LOOT_DROP':520,'LOOT_PICKUP':760,'EQUIP':300,'BOSS_PHASE':62,'LEVEL_UP':660}[mode]
            sig=math.sin(math.tau*(f*t+70*t*t if mode in ('SKILL_CAST','LEVEL_UP') else f*t))
            if mode in ('HIT_PHYS','HIT_CRIT'): sig=.7*sig+.3*rng.uniform(-1,1)
            val=max(-32767,min(32767,int(sig*env*16000))); buf.extend(struct.pack('<h',val))
        w.writeframes(buf)

def generate():
    for i in range(1,11):
        ident=f'SKL{i:03}'; obj=data('Skills',ident); typ=obj.get('damageType','Physical'); icon(ident,'skill',COLORS.get(typ,COLORS['Physical'])).save(AS/'icons/skills'/f'{ident}.png')
    for i in range(1,13):
        ident=f'SUP{i:03}'; icon(ident,'gem',COLORS[list(COLORS)[(i-1)%len(COLORS)]] ,96).save(AS/'icons/supports'/f'{ident}.png')
    for i in range(1,31):
        ident=f'BASE{i:03}'; obj=data('BaseItems',ident); icon(ident,'item',COLORS['Physical'],128,obj.get('itemClass','Armor')).save(AS/'icons/items'/f'{ident}.png')
    for i in range(1,7):
        ident=f'UNI{i:03}'; obj=data('Uniques',ident); base=obj.get('baseItemId',f'BASE{i:03}'); cls=data('BaseItems',base).get('itemClass','Armor'); icon(base,'unique',(232,153,48),128,cls).save(AS/'icons/uniques'/f'{ident}.png')
    names=['HERO_ASHWALKER']+[f'MON{i:03}' for i in range(1,6)]+[f'B{i:02}' for i in range(1,7)]+['SB01','SB02']
    for ident in names: sprite(ident).save(AS/'sprites/combatants'/f'{ident}.png')
    tiles=[f'AR{i:02}' for i in range(1,15)]+['TILE_FLOOR_ALT_FIELDS','TILE_FLOOR_ALT_CRYPT','TILE_FLOOR_ALT_KEEP','TILE_WALL_STONE','TILE_WALL_BRICK','TILE_SECRET_WALL','TILE_BRIDGE','TILE_WATER','TILE_BOSS_DOOR','TILE_SHRINE']
    for name in tiles: tile(name).save(AS/'tilesets'/f'tileset_{name}.png')
    for name in ('UI_FRAME_PANEL','UI_FRAME_ORNATE','UI_GLOBE_MASK','UI_PAPERDOLL_BG'):
        im=canvas(256,(18,22,27,210)); frame(im,name=='UI_FRAME_ORNATE')
        if name=='UI_GLOBE_MASK':
            im=canvas(256); d=ImageDraw.Draw(im); ellipse(d,(14,14,242,242),(26,34,41,220),(183,150,89,255),4); glow(im,(100,190,210),6)
        elif name=='UI_PAPERDOLL_BG':
            d=ImageDraw.Draw(im); ellipse(d,(48,40,208,200),None,(133,104,62,190),2); poly(d,[(110,72),(128,53),(146,72),(158,111),(145,159),(111,159),(96,111)],(35,40,44,180),(105,115,119,180),2)
        finish(im,256,1).save(AS/'ui'/f'{name}.png')
    for name in ('HIT_PHYS','HIT_CRIT','SKILL_CAST','LOOT_DROP','LOOT_PICKUP','EQUIP','BOSS_PHASE','LEVEL_UP'): audio(AS/'audio'/f'SFX_{name}.wav',name)

def verify():
    manifest_path = AS / 'asset_manifest.json'
    assert manifest_path.exists(), f'Missing manifest: {manifest_path}'
    import json
    manifest = json.loads(manifest_path.read_text(encoding='utf-8'))
    entries = manifest.get('entries', [])
    assert len(entries) >= 88, f'Manifest entry count {len(entries)} < 88'
    png_count = 0
    wav_count = 0
    for entry in entries:
        res_path = entry['resPath']
        rel = res_path[len('res://assets/'):] if res_path.startswith('res://assets/') else res_path
        p = AS / rel
        assert p.exists(), f'Missing asset listed in manifest: {p}'
        if entry['category'] == 'AudioSfx':
            with wave.open(str(p), 'rb') as w:
                assert w.getnchannels() == 1 and w.getsampwidth() == 2 and w.getframerate() == 22050, f'Invalid WAV {p}'
            wav_count += 1
        else:
            with Image.open(p) as im:
                im.verify()
            if entry['category'] == 'CombatantSprite':
                with Image.open(p) as im:
                    assert im.mode == 'RGBA' and im.getchannel('A').getextrema()[0] == 0, f'{p}: transparency missing'
            png_count += 1
    print(f'Verified {png_count} PNGs and {wav_count} WAVs from asset_manifest.json ({len(entries)} entries); headers, PCM format, and sprite alpha passed.')
if __name__=='__main__':
    ap=argparse.ArgumentParser(); ap.add_argument('--verify',action='store_true'); args=ap.parse_args()
    if args.verify: verify()
    else: generate(); verify()


