from pathlib import Path
import math, random
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "assets" / "sprites" / "props"
S = 3

# Each prop owns a stable seed so repeated runs produce identical pixels.
PROPS = (
    "PROP_DEAD_TREE", "PROP_ASH_BOULDER", "PROP_RUIN_PILLAR", "PROP_BURNT_WAGON",
    "PROP_EMBER_BRAZIER", "PROP_CRATER_SHARD", "PROP_CRYPT_PILLAR", "PROP_SARCOPHAGUS",
    "PROP_BONE_PILE", "PROP_IRON_BRAZIER", "PROP_FLOODED_STATUE", "PROP_WAR_BANNER",
    "PROP_SPEAR_RACK", "PROP_FORTRESS_PILLAR", "PROP_WARD_PYLON", "PROP_OBSIDIAN_SPIRE",
    "PROP_SANCTUARY_LANTERN", "PROP_SUPPLY_CRATES",
)
INK=(20,19,22,255); STONE=(58,59,60,255); LIT=(103,99,88,255); IRON=(49,53,57,255)
GOLD=(151,115,57,255); EMBER=(239,102,35,255); TEAL=(71,156,143,255); IVORY=(183,171,143,255)

def sc(p): return tuple(round(v*S) for v in p)
def poly(d,p,c,o=INK,w=1): d.polygon([sc(q) for q in p],fill=c); d.line([sc(q) for q in p+[p[0]]],fill=o,width=max(1,w*S),joint="curve")
def line(d,p,c,w=1): d.line([sc(q) for q in p],fill=c,width=max(1,w*S),joint="curve")
def ell(d,b,c,o=None,w=1): d.ellipse(sc(b),fill=c,outline=o,width=max(1,w*S))
def rect(d,b,c,o=INK,w=1): d.rectangle(sc(b),fill=c,outline=o,width=max(1,w*S))

def draw(name, im, rng):
 d=ImageDraw.Draw(im)
 # Grounded isometric footprint shadow.
 ell(d,(24,98,104,119),(8,8,12,105))
 if name=="PROP_DEAD_TREE":
  poly(d,[(55,105),(49,83),(53,65),(43,50),(48,47),(57,61),(60,43),(56,28),(62,25),(65,48),(73,37),(77,21),(82,22),(78,43),(67,59),(69,76),(83,61),(91,43),(96,44),(91,66),(75,84),(74,105)],(62,48,39,255))
  for pts in [[(54,70),(40,60),(34,45)],[(48,51),(37,43),(34,32)],[(76,55),(85,35),(85,24)],[(84,58),(98,52),(102,41)],[(59,45),(52,33),(54,20)]]: line(d,pts,(76,59,44,255),4)
  for x in (51,59,68,75): line(d,[(x,98),(x+rng.randint(-8,8),106)],(91,66,47,255),2)
 elif name=="PROP_ASH_BOULDER":
  poly(d,[(25,91),(31,68),(46,55),(53,38),(71,34),(82,48),(96,55),(104,80),(91,101),(42,106)],(47,48,49,255))
  poly(d,[(31,68),(46,55),(53,38),(69,51),(62,72),(46,84)],(82,80,74,255)); poly(d,[(69,51),(82,48),(96,55),(88,70),(72,73)],(63,64,63,255))
  line(d,[(54,40),(59,59),(52,70),(63,82),(58,98)],(25,23,23,255),2); line(d,[(80,72),(88,82),(83,96)],(25,23,23,255),2)
 elif name in ("PROP_RUIN_PILLAR","PROP_CRYPT_PILLAR","PROP_FORTRESS_PILLAR"):
  if name=="PROP_FORTRESS_PILLAR":
   poly(d,[(35,101),(35,37),(47,29),(83,29),(94,38),(94,101)],(57,58,58,255));
   for y in (40,84,96): rect(d,(31,y,98,y+7),IRON,GOLD,1)
   line(d,[(43,48),(43,78)],(93,91,82,255),3)
  else:
   poly(d,[(43,100),(43,40),(50,32),(78,32),(85,40),(85,100)],(67,67,65,255));
   for x in (50,58,67,76): line(d,[(x,44),(x,94)],(91,88,80,255),2)
   for y in ((46,85,96) if name=="PROP_CRYPT_PILLAR" else (45,91)): rect(d,(39,y,89,y+6),LIT)
   if name=="PROP_CRYPT_PILLAR":
    for x,y in ((48,72),(78,56),(60,91)): ell(d,(x,y,x+4,y+7),(58,91,70,220),None)
   else:
    poly(d,[(43,40),(50,32),(78,32),(85,40),(77,45),(52,45)],(78,76,70,255));
    for x,y in ((35,97),(91,100),(40,105)): poly(d,[(x,y),(x+7,y-9),(x+12,y+1)],(74,71,66,255))
 elif name=="PROP_BURNT_WAGON":
  line(d,[(27,81),(98,82)],(101,66,43,255),5); ell(d,(36,73,70,105),None,(43,39,35,255),4); ell(d,(41,78,65,100),None,(109,75,47,255),2)
  for a in range(0,360,60): line(d,[(53,89),(53+14*math.cos(math.radians(a)),89+14*math.sin(math.radians(a)))],(105,75,51,255),2)
  poly(d,[(36,72),(43,51),(81,51),(89,72)],(73,48,35,255)); line(d,[(43,55),(81,69)],(31,28,27,255),3); line(d,[(51,52),(48,69),(66,57)],(29,26,25,255),2)
 elif name in ("PROP_EMBER_BRAZIER","PROP_IRON_BRAZIER"):
  teal=name=="PROP_IRON_BRAZIER"; fire=(119,213,177,255) if teal else EMBER
  # halo on a separate layer, blurred before foreground metalwork.
  halo=Image.new("RGBA",im.size); hd=ImageDraw.Draw(halo); hd.ellipse(sc((39,22,89,71)),fill=(*fire[:3],76)); im.alpha_composite(halo.filter(ImageFilter.GaussianBlur(10*S))); d=ImageDraw.Draw(im)
  line(d,[(60,55),(60,99)],IRON,4); line(d,[(60,84),(43,101)],IRON,3); line(d,[(60,84),(78,101)],IRON,3); line(d,[(60,85),(60,103)],IRON,3)
  ell(d,(39,48,81,62),IRON,GOLD,2); poly(d,[(39,53),(44,71),(76,71),(81,53)],IRON,GOLD,2)
  for x,y in ((49,58),(59,56),(69,60)): ell(d,(x,y,x+7,y+6),fire,None)
  if not teal: poly(d,[(50,50),(55,36),(60,46),(66,29),(70,50)],(255,137,45,255),(176,63,22,255))
  else: poly(d,[(52,49),(56,35),(61,44),(66,31),(70,50)],(134,221,184,255),(60,137,130,255))
 elif name in ("PROP_CRATER_SHARD","PROP_OBSIDIAN_SPIRE","PROP_WARD_PYLON"):
  poly(d,[(34,101),(43,88),(78,87),(91,102)],(47,43,42,255))
  if name=="PROP_CRATER_SHARD": poly(d,[(49,94),(44,67),(55,53),(58,23),(68,51),(80,66),(72,94)],(145,68,34,255),(231,133,48,255),2); poly(d,[(58,29),(63,56),(54,72)],(232,145,55,255),None)
  elif name=="PROP_OBSIDIAN_SPIRE": poly(d,[(43,96),(50,59),(56,50),(60,17),(68,48),(75,57),(81,95)],(37,34,42,255),(20,19,25,255),2); line(d,[(60,31),(62,54),(55,69),(63,80)],EMBER,2); line(d,[(68,56),(73,68)],(240,133,50,255),1)
  else:
   poly(d,[(44,96),(47,45),(60,22),(73,44),(77,96)],(58,63,68,255),(28,32,37,255),2); poly(d,[(60,22),(67,45),(61,51)],(92,99,101,255),None); line(d,[(60,48),(60,85)],(89,209,221,255),2); line(d,[(48,63),(71,63)],(113,207,215,255),1)
 elif name=="PROP_SARCOPHAGUS":
  poly(d,[(26,68),(62,54),(101,68),(62,85)],(76,74,68,255)); poly(d,[(26,68),(26,94),(62,111),(62,85)],(53,53,52,255)); poly(d,[(62,85),(101,68),(101,94),(62,111)],(65,64,60,255)); poly(d,[(23,62),(60,46),(105,63),(62,82)],(95,91,82,255)); line(d,[(45,55),(56,65),(50,72)],(37,36,34,255),2); rect(d,(58,72,66,84),GOLD)
 elif name=="PROP_BONE_PILE":
  for x,y in ((36,83),(49,70),(63,82),(76,68),(84,86)):
   ell(d,(x,y,x+24,y+12),IVORY); ell(d,(x+5,y+3,x+18,y+9),(85,78,68,255),None)
  ell(d,(48,58,68,76),(174,161,132,255),INK,1); ell(d,(52,64,57,69),(37,34,32,255),None); ell(d,(61,64,66,69),(37,34,32,255),None); line(d,[(54,73),(62,73)],(57,52,46,255),1)
 elif name=="PROP_FLOODED_STATUE":
  poly(d,[(36,98),(40,57),(49,42),(72,42),(82,57),(86,98)],(66,68,67,255)); poly(d,[(36,59),(39,36),(53,24),(72,28),(83,48),(78,62),(71,48),(49,48)],(55,59,59,255));
  for x,y in ((40,70),(77,83),(53,91)): ell(d,(x,y,x+8,y+12),(59,121,104,230),None); line(d,[(50,61),(55,75)],(94,91,82,255),2)
 elif name=="PROP_WAR_BANNER":
  line(d,[(59,24),(59,105)],IRON,4); poly(d,[(61,28),(94,34),(86,58),(94,80),(62,73)],(91,36,41,255),(38,27,29,255)); line(d,[(63,31),(90,36),(84,58),(90,75)],GOLD,2); poly(d,[(70,43),(79,52),(70,63),(66,54)],GOLD,None)
 elif name=="PROP_SPEAR_RACK":
  line(d,[(37,62),(84,62)],(95,68,44,255),5); line(d,[(37,90),(84,90)],(95,68,44,255),5)
  for x in (42,53,64,75): line(d,[(x,84),(x+4,28)],(131,102,67,255),2); poly(d,[(x+3,31),(x+4,20),(x+9,30)],IRON,(143,146,139,255),1)
 elif name=="PROP_SANCTUARY_LANTERN":
  halo=Image.new("RGBA",im.size); ImageDraw.Draw(halo).ellipse(sc((39,26,82,68)),fill=(237,166,62,65)); im.alpha_composite(halo.filter(ImageFilter.GaussianBlur(9*S))); d=ImageDraw.Draw(im)
  line(d,[(59,48),(59,105)],IRON,4); poly(d,[(45,48),(50,34),(69,34),(75,48),(69,65),(50,65)],IRON,GOLD,2); poly(d,[(52,48),(55,39),(65,39),(68,49),(64,59),(55,59)],(247,175,65,255),(255,218,128,255),1); poly(d,[(46,34),(59,26),(73,34)],IRON,GOLD,1); ell(d,(48,102,70,108),IRON,GOLD,1)
 elif name=="PROP_SUPPLY_CRATES":
  poly(d,[(26,66),(55,53),(81,64),(51,78)],(122,79,45,255)); poly(d,[(26,66),(26,91),(51,105),(51,78)],(82,52,34,255)); poly(d,[(51,78),(81,64),(81,90),(51,105)],(101,64,39,255));
  for pts in [[(30,68),(55,58),(76,66)],[(30,75),(51,87),(77,73)],[(34,72),(34,91)],[(47,78),(47,101)],[(58,76),(58,101)],[(73,70),(73,94)]]: line(d,pts,(156,112,62,255),2)
  ell(d,(73,83,99,101),(57,48,38,255),IRON,2); ell(d,(73,80,99,88),IRON,GOLD,1); line(d,[(86,85),(86,99)],(116,83,53,255),2)


def main():
 OUT.mkdir(parents=True,exist_ok=True)
 for index,name in enumerate(PROPS):
  im=Image.new("RGBA",(128*S,128*S),(0,0,0,0)); draw(name,im,random.Random(0xA510+index*97))
  im.resize((128,128),Image.Resampling.LANCZOS).convert("RGBA").save(OUT/(name+".png"),optimize=True)
 print(f"Generated {len(PROPS)} deterministic RGBA sprites in {OUT}")

if __name__=="__main__": main()
