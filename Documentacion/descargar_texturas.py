"""
Descarga las texturas PBR y el cielo HDRI (Poly Haven, licencia CC0) que usa el proyecto
y genera Assets/ThirdParty/PolyHaven/CREDITOS.md con autor y enlace de cada una.

    python Documentacion/descargar_texturas.py

Solo se bajan los mapas que usa el shader Standard: color (diff) y normal (nor_gl, convención OpenGL = Unity).
"""
import json
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DEST = ROOT / "Assets" / "ThirdParty" / "PolyHaven"

# id de Poly Haven -> para qué lo usamos
TEXTURES = {
    "leafy_grass": "césped del terreno (calle, green, rough, tee)",
    "sand_01": "arena de los bunkers",
    "sandy_gravel_02": "caminos de albero",
    "painted_plaster_wall": "paredes encaladas de la casa club",
    "floor_tiles_06": "suelo de baldosas de la casa club",
    "wood_floor": "suelo de madera del bar y de La Cabaña",
    "raw_plank_wall": "paredes de tablones de La Cabaña",
    "wood_floor_deck": "tarimas de las terrazas y puente",
    "clay_roof_tiles_02": "tejado de teja árabe de la casa club",
    "roof_slates_02": "tejado de La Cabaña",
    "bark_brown_02": "corteza de las encinas",
    "pine_bark": "corteza de los pinos",
    "brown_leather": "cuero de taburetes y asientos del carrito",
    "denim_fabric": "vaqueros de los personajes",
    "waffle_pique_cotton": "polos y camisas (relieve del tejido)",
    "rough_linen": "lona de sombrillas y delantales",
    "marble_01": "encimera de mármol de la barra",
    "terry_cloth": "toallas",
}
MAPS = {"Diffuse": "diff", "nor_gl": "nor_gl"}
HDRI = ("kloofendal_48d_partly_cloudy_puresky", "2k")

UA = {"User-Agent": "GolfClub-student-project"}


def get_json(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=60) as r:
        return json.load(r)


def download(url, path):
    if path.exists() and path.stat().st_size > 0:
        return
    path.parent.mkdir(parents=True, exist_ok=True)
    with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=120) as r:
        path.write_bytes(r.read())
    print("  ", path.relative_to(ROOT))


def authors(asset):
    info = get_json(f"https://api.polyhaven.com/info/{asset}")
    return ", ".join(info.get("authors", {}).keys()), info.get("name", asset)


def main():
    credits = []
    for asset, use in TEXTURES.items():
        files = get_json(f"https://api.polyhaven.com/files/{asset}")
        for key, short in MAPS.items():
            url = files[key]["1k"]["jpg"]["url"]
            download(url, DEST / asset / f"{asset}_{short}_1k.jpg")
        who, name = authors(asset)
        credits.append((name, asset, who, use))

    # Cielo: la versión JPG "tonemapped" reducida a 4096 px. Un .hdr en WebGL pesa más de 10 MB
    # y en pantalla se ve igual; la luz ambiente y los reflejos se calculan a partir de este cielo.
    hdri, _ = HDRI
    files = get_json(f"https://api.polyhaven.com/files/{hdri}")
    sky = DEST / "HDRI" / f"{hdri}_4k.jpg"
    if not sky.exists():
        from PIL import Image
        cache = ROOT / "Documentacion" / ".cache" / f"{hdri}.jpg"
        download(files["tonemapped"]["url"], cache)
        Image.open(cache).convert("RGB").resize((4096, 2048), Image.LANCZOS).save(sky, quality=90)
        print("  ", sky.relative_to(ROOT))
    who, name = authors(hdri)
    credits.append((name, hdri, who, "cielo, luz ambiente y reflejos"))

    lines = ["# Créditos de texturas de terceros", "",
             "Todas son de [Poly Haven](https://polyhaven.com) con licencia **CC0** (dominio público).",
             "No hace falta atribución, pero la dejamos indicada como pide el enunciado.", "",
             "| Recurso | Autor/a | Uso en el proyecto | Enlace |", "|---|---|---|---|"]
    for name, asset, who, use in credits:
        kind = "hdris" if asset == hdri else "textures"
        lines.append(f"| {name} | {who} | {use} | https://polyhaven.com/a/{asset} |")
    (DEST / "CREDITOS.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print("Créditos:", (DEST / "CREDITOS.md").relative_to(ROOT))


if __name__ == "__main__":
    main()
