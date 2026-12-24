"""Genera src/Meowly/Assets/meowly.ico (16..256 px) da src/Meowly/Assets/icon.png (rende il PNG quadrato con bordo trasparente).
Uso: python tools/make_ico.py   (serve Pillow: pip install pillow)"""
from pathlib import Path
from PIL import Image

assets = Path(__file__).resolve().parent.parent / "src" / "Meowly" / "Assets"
im = Image.open(assets / "icon.png").convert("RGBA")
side = max(im.size)
sq = Image.new("RGBA", (side, side), (0, 0, 0, 0))
sq.paste(im, ((side - im.width) // 2, (side - im.height) // 2))
sq = sq.resize((256, 256), Image.LANCZOS)
sq.save(assets / "meowly.ico", format="ICO", sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])
print("scritto", assets / "meowly.ico")
