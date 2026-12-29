"""13 tàu mẹ Viễn chinh dựng theo ảnh concept. Chạy nền:
blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P BlenderSource/fleet_bosses.py -- Leviathan [Hydra ...|all] [draft] [nobake]
Kết quả: BlenderSource/Motherships/<Tên>Boss và Assets/_Game/Models/Boss."""
import sys,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
import bpy,goliath_boss as G,importlib
#            P light accent glow recess steel cream window copper deck trim hot ember
SPEC=dict(
Leviathan=(2,'fleet_a','2C3B80 EDE3D0 C97B48 2BE6CC 1C2032 3E445A F2E8D6 FFC14A 8C5534 5A6072 D6DADF A8FFF0 12AF9E'),
Hydra=(3,'fleet_a','AE7E3F D6A657 A32638 FF3A1C 2B2428 574D4C E9D3A0 FFC04A 5A2A24 7D7682 D9B26A FFB49A FF5A20'),
Tempest=(4,'fleet_b','3B32A8 CBC8D0 2C2585 C58CFF 25243A 5A5A6E E6E2EE FFC65A 7C7A92 6A6878 E2B24E F1E2FF 8E50EA'),
Aegis=(5,'fleet_a','3D56B8 EEE1CC 1FD2C0 38E4F0 232A46 4C5168 F4EADA 3CD6EE B78333 4A589E D9A94A C8FFFF 1794D8'),
HiveQueen=(6,'fleet_b','5A5A66 777886 F6B614 FFB01C 212129 3B3B46 F2D680 FFC43C 7A4C0E 575864 E9B21E FFE684 DE880E'),
Kraken=(7,'fleet_a','42627A E2E7EA D9482A FFB02E 1E2731 3B4753 F7931C FFC24A 6D7E8A 7E8E9A E9BF30 FFE490 F4801C'),
Eclipse=(8,'fleet_b','383743 A9A5B8 931F60 B65EFF 1B1A22 2C2A35 D9D4E2 FFDF8C 4B3651 4F4C5A D9B24A EBCDFF 7A2ACE'),
Chronos=(9,'fleet_b','F0F1F5 CDD2DD 2D3DB2 2FE0E6 1F2740 565D73 F6F4EE 38D8EA E3AA3E 4B568F E6B24A D2FFFF 18A8DC'),
Ragnarok=(10,'fleet_c','42414A 5F5E68 C92A30 FF8C1E 1E1B21 504E57 8F1C28 FFC24C 74361E 4C4A53 DCAC3C FFDC60 F0540E'),
Archangel=(11,'fleet_c','F2ECE4 FBF7F0 D9A33A 4BEE9E 23413E 77756C F6F0E4 FFE08A A87A28 8E949E E8C050 D0FFE6 17606A'),
Abyss=(12,'fleet_c','40507C 9C9BAA E9AF2C EE72FF 241F38 4C4662 D8CFA8 FFDA8C 020104 5C5773 C99A3A FFDCFF BC38E8'),
Oblivion=(13,'fleet_c','AEAAAB D3CFCF C9282C FF7C1C 25252C 585861 F0EDEA FFC93C 8C2C1A 868992 E2B232 FFD2A8 FF3C18'),
Omega=(14,'fleet_c','3D3943 5E5964 A21F33 FF2C2C 1F1B23 4A4751 DDA731 FFDB8E A97A22 59555F E2B442 FFC6B8 CE1628'))
VIEW=dict(Leviathan=(42,-11),Hydra=(46,-10),Tempest=(33,-13),Aegis=(29,-15),HiveQueen=(-45,-9),Kraken=(46,-9),Eclipse=(66,-13),Chronos=(54,-18),Ragnarok=(58,-11),Archangel=(28,-12),Abyss=(74,-10),Oblivion=(33,-23),Omega=(27,-10))   # hướng nhìn của từng ảnh: xoay, cúi
if __name__=='__main__':
    opts=sys.argv[sys.argv.index('--')+1:]
    for name,(i,mod,pal) in SPEC.items():
        if name not in opts and 'all' not in opts:continue
        G.PAL=pal.split();G.GLOW={3:.85,7:.9,11:1,12:.6};G.BOSS=name;G.LABEL=f'{i:02d}_{name}_Boss';G.OUT=G.HERE/'Motherships'/(name+'Boss');G.OUT.mkdir(parents=True,exist_ok=True)
        G.SHIP=getattr(importlib.import_module(mod),name.lower());G.AUTO=VIEW[name];G.PX=1536;G.POSE={};G.STATS.clear();G.PACK=False
        for lv in range(1 if 'draft' in opts else 3):G.build(lv,opts)
        if 'draft' not in opts and 'nobake' not in opts:G.publish()
        print('BOSS OK',name,G.STATS['tris'],flush=True)
