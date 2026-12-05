"""
Monta el PDF de esquema (plano) a partir de lo que exporta Unity en Assets/Docs
(Golf > Construir todo) y lo imprime con Chrome/Edge en modo headless.

    python Documentacion/build_pdf.py

Salida: Assets/Docs/plano_campo_golf.pdf  (y Documentacion/plano.html para revisarlo)
"""
import base64
import html
import io
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DOCS = ROOT / "Assets" / "Docs"
OUT_HTML = ROOT / "Documentacion" / "plano.html"
OUT_PDF = DOCS / "plano_campo_golf.pdf"

# Rellenar cuando estén publicados
BUILD_URL = "https://mdiaz-ai.github.io/campo-golf-valdeencinas/"
REPO_URL = "https://github.com/Mdiaz-ai/campo-golf-valdeencinas"
AUTORES = ["Miguel Díaz", "Juan Esteban de la Iglesia", "(compañero/a 3)"]


def svg(name):
    text = (DOCS / name).read_text(encoding="utf-8")
    return text[text.index("<svg"):]


def img(name, max_w=1600, quality=82):
    """Inserta una captura como JPEG en base64 (las PNG pesan mucho para un PDF)."""
    path = DOCS / name
    try:
        from PIL import Image
        im = Image.open(path).convert("RGB")
        if im.width > max_w:
            im = im.resize((max_w, round(im.height * max_w / im.width)), Image.LANCZOS)
        buf = io.BytesIO()
        im.save(buf, "JPEG", quality=quality)
        data, mime = buf.getvalue(), "jpeg"
    except ImportError:
        data, mime = path.read_bytes(), "png"
    return f"data:image/{mime};base64,{base64.b64encode(data).decode()}"


def prefab_table():
    rows = []
    for line in (DOCS / "lista_prefabs.md").read_text(encoding="utf-8").splitlines()[2:]:
        cells = [c.strip() for c in line.strip("|").split("|")]
        if len(cells) == 3:
            rows.append(cells)
    groups = {}
    for folder, name, uses in rows:
        groups.setdefault(folder, []).append((name, uses))
    out = []
    for folder, items in groups.items():
        lis = "".join(
            f"<tr><td>{html.escape(n)}</td><td class='n'>{'*' if not u.isdigit() else u}</td></tr>"
            for n, u in items)
        out.append(f"<div class='pf'><h3>{folder} <span>({len(items)})</span></h3><table>{lis}</table></div>")
    return "".join(out), len(rows)


# --------------------------------------------------------------------------- molécula
# Nodos colocados más o menos donde están en el campo (norte arriba), pero lo que
# importa son las relaciones, no la forma (Totten, cap. 3).
NODES = {
    # id: (x, y, tipo, etiqueta)
    "ent":  (500, 548, "E", "Arco de entrada"),
    "rec":  (500, 455, "I", "Recepción (hub)"),
    "tie":  (330, 470, "I", "Tienda"),
    "ves":  (380, 400, "E", "Vestuarios"),
    "bar":  (640, 430, "I", "Bar «Hoyo 19»"),
    "ter":  (520, 335, "P", "Terraza club"),
    "t1":   (165, 350, "E", "Salida H1"),
    "c1":   (170, 235, "P", "Calle H1"),
    "g1":   (195, 115, "I", "Green H1"),
    "cab":  (335, 125, "I", "La Cabaña"),
    "tcab": (395, 205, "P", "Terraza cabaña"),
    "t2":   (520, 85,  "E", "Salida H2"),
    "lag":  (650, 245, "P", "Lago y fuente"),
    "pue":  (700, 120, "S", "Puente"),
    "g2":   (845, 310, "I", "Green H2"),
    "pg":   (790, 480, "I", "Putting green"),
}
# (a, b, estilo)  estilo: walk | main | see | ball
EDGES = [
    ("ent", "rec", "main"), ("rec", "tie", "walk"), ("rec", "ves", "walk"), ("rec", "bar", "walk"),
    ("bar", "ter", "walk"), ("rec", "ter", "walk"), ("ter", "t1", "main"),
    ("t1", "c1", "ball"), ("c1", "g1", "ball"),
    ("g1", "cab", "main"), ("cab", "tcab", "walk"), ("tcab", "t2", "main"),
    ("t2", "lag", "ball"), ("lag", "g2", "ball"),
    ("t2", "pue", "walk"), ("pue", "g2", "walk"),
    ("g2", "pg", "main"), ("pg", "rec", "main"),
    ("ter", "lag", "see"), ("ter", "g2", "see"), ("tcab", "lag", "see"), ("pue", "lag", "see"),
]
# Dónde va cada etiqueta respecto a su nodo (dx, dy, anchor); por defecto, debajo.
LABELS = {
    "c1": (48, 5, "start"), "g2": (36, 5, "start"), "bar": (38, 5, "start"),
    "rec": (-14, 50, "end"), "t2": (0, -29, "middle"), "g1": (0, -39, "middle"),
    "cab": (0, -39, "middle"), "pue": (0, -27, "middle"), "t1": (-28, 5, "end"),
}
RADIUS = {"E": 20, "I": 30, "P": 40, "S": 18}
FILL = {"E": "#f3d9b1", "I": "#cfe8c9", "P": "#bcdcf0", "S": "#f6b26b"}


def molecule_svg():
    s = ["<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 1000 600' width='100%' font-family='Segoe UI, Arial, sans-serif'>",
         "<defs><marker id='ma' viewBox='0 0 10 10' refX='9' refY='5' markerWidth='7' markerHeight='7' orient='auto'>"
         "<path d='M0,0 L10,5 L0,10 z' fill='#2e7d32'/></marker></defs>",
         "<rect width='1000' height='600' fill='#fff'/>"]
    import math
    for a, b, style in EDGES:
        x1, y1, ta, _ = NODES[a]
        x2, y2, tb, _ = NODES[b]
        d = math.hypot(x2 - x1, y2 - y1)
        ux, uy = (x2 - x1) / d, (y2 - y1) / d
        x1, y1 = x1 + ux * RADIUS[ta], y1 + uy * RADIUS[ta]
        x2, y2 = x2 - ux * (RADIUS[tb] + 2), y2 - uy * (RADIUS[tb] + 2)
        if style == "main":
            attr = "stroke='#444' stroke-width='5'"
        elif style == "walk":
            attr = "stroke='#666' stroke-width='2'"
        elif style == "see":
            attr = "stroke='#1f77b4' stroke-width='2' stroke-dasharray='7 6'"
        else:  # vuelo de la bola: un solo sentido
            attr = "stroke='#2e7d32' stroke-width='3' marker-end='url(#ma)'"
        s.append(f"<line x1='{x1:.0f}' y1='{y1:.0f}' x2='{x2:.0f}' y2='{y2:.0f}' {attr}/>")
    for key, (x, y, t, label) in NODES.items():
        r = RADIUS[t]
        if t == "S":
            s.append(f"<polygon points='{x},{y-r-4} {x+r+4},{y} {x},{y+r+4} {x-r-4},{y}' fill='{FILL[t]}' stroke='#333' stroke-width='2'/>")
        else:
            s.append(f"<circle cx='{x}' cy='{y}' r='{r}' fill='{FILL[t]}' stroke='#333' stroke-width='2'/>")
        s.append(f"<text x='{x}' y='{y+6}' text-anchor='middle' font-size='17' font-weight='700'>{t}</text>")
        dx, dy, anchor = LABELS.get(key, (0, r + 17, "middle"))
        s.append(f"<text x='{x + dx}' y='{y + dy}' text-anchor='{anchor}' font-size='14' fill='#222'>{html.escape(label)}</text>")
    # leyenda
    lx, ly = 805, 40
    s.append(f"<g font-size='13' fill='#222'>")
    for i, (t, txt) in enumerate([("E", "estrecho"), ("I", "íntimo / cómodo"), ("P", "prospectivo"), ("S", "punto de Steiner")]):
        y = ly + i * 30
        if t == "S":
            s.append(f"<polygon points='{lx},{y-11} {lx+11},{y} {lx},{y+11} {lx-11},{y}' fill='{FILL[t]}' stroke='#333'/>")
        else:
            s.append(f"<circle cx='{lx}' cy='{y}' r='11' fill='{FILL[t]}' stroke='#333'/>")
        s.append(f"<text x='{lx}' y='{y+4}' text-anchor='middle' font-size='11' font-weight='700'>{t}</text>")
        s.append(f"<text x='{lx+20}' y='{y+5}'>{txt}</text>")
    y = ly + 4 * 30 + 6
    for attr, txt in [("stroke='#444' stroke-width='5'", "camino principal"),
                      ("stroke='#666' stroke-width='2'", "se puede ir"),
                      ("stroke='#1f77b4' stroke-width='2' stroke-dasharray='7 6'", "se ve, no se llega"),
                      ("stroke='#2e7d32' stroke-width='3' marker-end='url(#ma)'", "vuelo de la bola")]:
        s.append(f"<line x1='{lx-14}' y1='{y}' x2='{lx+5}' y2='{y}' {attr}/><text x='{lx+20}' y='{y+5}'>{txt}</text>")
        y += 26
    s.append("</g></svg>")
    return "".join(s)


# --------------------------------------------------------------------------- HTML
def page(body, cls=""):
    return f"<section class='page {cls}'>{body}</section>"


def build_html():
    prefabs, n_prefabs = prefab_table()
    autores = " · ".join(html.escape(a) for a in AUTORES)
    pages = []

    pages.append(page(f"""
<div class='cover'>
  <div class='cover-txt'>
    <p class='kicker'>Sistemas Interactivos · Máster UPM · 2026-27</p>
    <h1>Campo de Golf Valdeencinas</h1>
    <p class='sub'>Esquema del espacio: plano, zonificación, recorridos, interacción y kit de prefabs</p>
    <p class='who'>Grupo 1: {autores}</p>
    <table class='facts'>
      <tr><td>Superficie vallada</td><td>88 × 66 m ≈ <b>5.800 m²</b></td></tr>
      <tr><td>Escala</td><td>1 unidad de Unity = 1 m · módulo 2 × 2 m</td></tr>
      <tr><td>Contenido</td><td>2 hoyos (par 3), casa club 240 m² con el bar «Hoyo 19», bar «La Cabaña» 48 m², putting green</td></tr>
      <tr><td>Personajes</td><td>6 NPC con diálogo, hechos y animados por código</td></tr>
      <tr><td>Recorrido completo</td><td>2-3 min andando · 5-8 min jugando los dos hoyos</td></tr>
      <tr><td>Verbo principal</td><td><b>GOLPEAR</b></td></tr>
      <tr><td>Unity</td><td>6000.6.3f1 · Input System · WebGL</td></tr>
    </table>
  </div>
  <img class='cover-img' src='{img("vista_cenital.png", 1400)}'>
</div>""", "cover-page"))

    pages.append(page(f"""
<h2>1. Plano general <small>escala 1 u = 1 m · norte arriba</small></h2>
<div class='fig'>{svg("plano_general.svg")}</div>""", "full"))

    pages.append(page(f"""
<h2>2. Zonificación y recorridos</h2>
<div class='cols'>
<div>
<h3>Zonas</h3>
<ul>
<li><b>Acceso (sur).</b> Aparcamiento de carritos y arco de entrada: es el único hueco de la valla (8 m), así que todo el mundo entra por el mismo sitio.</li>
<li><b>Casa club (sur, centro).</b> Hub del espacio. Recepción (Lucía), tienda, secretaría, vestuarios con taquillas y lavabo, y bar «Hoyo 19» (Paco), con terraza al norte.</li>
<li><b>Hoyo 1 «El Encinar» (oeste).</b> Par 3 de unos 35 m hacia el norte, entre encinas, con bunker junto al green.</li>
<li><b>La Cabaña (noroeste).</b> Bar pequeño de madera entre los dos hoyos para descansar. Marta sirve refrescos y agua.</li>
<li><b>Hoyo 2 «La Fuente» (norte → este).</b> Par 3 de unos 43 m por encima del lago con fuente.</li>
<li><b>Putting green (sureste).</b> Zona de prácticas con tres banderas, una cesta de bolas y Ramón practicando el swing.</li>
</ul>
<h3>Recorrido principal</h3>
<p>Entrada → recepción → terraza → salida H1 → green H1 → La Cabaña → salida H2 → (lago o puente) → green H2 → putting green → vuelta a la casa club. Es un circuito cerrado, sin vuelta atrás obligatoria (línea roja discontinua en el plano).</p>
<p><b>Atajo:</b> el puente de madera cruza el lago y ahorra rodearlo (línea naranja). Es el punto de Steiner de la molécula.</p>
</div>
<div>
<h3>Elementos de Lynch / Totten</h3>
<table class='lynch'>
<tr><td>Hito</td><td>El chorro de la fuente y el mástil del club: se ven desde casi todo el campo.</td></tr>
<tr><td>Nodo / hub</td><td>Recepción: de ahí se va a todas las salas y al campo.</td></tr>
<tr><td>Senda</td><td>Caminos de arena entre la casa club, los tees y los greens.</td></tr>
<tr><td>Borde</td><td>Valla perimetral y talud de tierra. El lago es un borde "blando": se cruza por el puente.</td></tr>
<tr><td>Distrito</td><td>Edificios (suelo duro, techo), campo (césped) y zona de prácticas.</td></tr>
<tr><td>Llegada</td><td>Desde el arco ya se ve la casa club con su mástil al fondo del camino.</td></tr>
<tr><td>Prospect / refugio</td><td>Las terrazas miran al campo (prospect); el bar y La Cabaña son el refugio.</td></tr>
</table>
<h3>¿Dónde se podría perder el jugador?</h3>
<p>Entre los árboles del hoyo 1. Por eso dejamos pasillos de vista sin árboles (terraza → fuente y cabaña → salida H2), pusimos carteles en cada salida y el minimapa marca siempre la bandera del hoyo que se está jugando.</p>
</div>
</div>""", "text"))

    pages.append(page(f"""
<h2>3. Molécula del espacio <small>nodos por tamaño (E/I/P), relaciones, no forma</small></h2>
<div class='fig mol'>{molecule_svg()}</div>
<p class='cap'>La forma sigue al juego: las flechas verdes son el vuelo de la bola (solo hacia delante) y el puente es el atajo a pie.
Desde la terraza del club y la de La Cabaña se ve el lago, pero no se llega directamente: hay que jugar o ir por el camino.</p>""", "full"))

    pages.append(page(f"""
<h2>4. Planta de la casa club <small>cada tramo de pared lleva la letra de su prefab</small></h2>
<div class='fig'>{svg("planta_casa_club.svg")}</div>""", "full"))

    pages.append(page(f"""
<h2>5. Planta de La Cabaña</h2>
<div class='fig half'>{svg("planta_cabana.svg")}</div>""", "full"))

    pages.append(page(f"""
<h2>6. Kit de prefabs <small>{n_prefabs} prefabs propios · número = veces que aparece en la escena</small></h2>
<p class='note'>Todo está hecho por el grupo: primitivas sobre el mismo módulo de 2 m (paredes, suelos y techos encajan sin huecos), árboles generados por código (tronco con ramas y copa de hojas) y mallas torneadas por código para los personajes, la vajilla, las botellas, la fuente y las papeleras. Lo único de terceros son las texturas fotográficas y el cielo (Poly Haven, CC0). Las esquinas
llevan su pilar y los desniveles se salvan con escalones o rampa. Los marcados con * no están colocados en la escena: se crean mientras se juega (bolas de práctica, latas, botellas de agua) o, como Pared_Madera_Hueco_2m, están en el kit pero esta versión no los usa.</p>
<div class='pfgrid'>{prefabs}</div>""", "text"))

    pages.append(page(f"""
<h2>7. Locomoción, verbo e interfaz</h2>
<div class='cols'>
<div>
<h3>Locomoción: primera persona a pie</h3>
<p>Un campo se entiende estando dentro: las distancias y los desniveles se ven a la altura de los ojos. Para que sea cómodo:</p>
<ul>
<li>Arranque y frenada cortos (0,15 s y 0,1 s), ni instantáneo ni "patinando".</li>
<li>Coyote time y buffer de salto de 0,12 s.</li>
<li>Correr con Shift; viaje rápido 1-7 con corte limpio (sin mover la cámara sola) y B para ir a tu bola.</li>
<li>Sensibilidad ajustable y sacudida de cámara que se puede quitar (pausa).</li>
</ul>
<h3>Verbo: GOLPEAR</h3>
<p>Se carga la potencia manteniendo el clic y el palo depende de dónde está la bola: hierro en la salida, wedge en el rough, sand wedge en el bunker, putter en el green. Feedback: sonido distinto para cada golpe, hitstop, sacudida, partículas y estela, y la bandera salta al embocar.</p>
</div>
<div>
<h3>Interfaz: dónde estoy / qué puedo hacer</h3>
<ul>
<li>Retícula que cambia de forma y color según lo que miras.</li>
<li>Resaltado del objeto apuntado y texto con la acción ("E: abrir puerta").</li>
<li>Recuadro "ESTÁS EN" con la zona y el terreno que pisas.</li>
<li>Minimapa con orientación, bola y puntos de interés; mapa grande con M.</li>
<li>Panel del hoyo (par, golpes, metros a la bandera) y tarjeta con Tab.</li>
</ul>
<div class='shots2'><img src='{img("captura_hoyo2.png", 900)}'><img src='{img("captura_bar.png", 900)}'></div>
</div>
</div>""", "text"))

    pages.append(page(f"""
<h2>8. Verbos secundarios, personajes y luz</h2>
<div class='cols'>
<div>
<h3>Qué más se puede hacer</h3>
<ul>
<li><b>Sentarse</b> (E) en sillas, taburetes y bancos. Sentado se puede mirar, beber y hablar; con Espacio te levantas.</li>
<li><b>Conducir el carrito</b>: E para subir y WASD. Si va a chocar se para, y se inclina con el terreno.</li>
<li><b>Beber</b>: con la bebida en la mano, F o clic derecho da un sorbo. Vacía se tira a la papelera, o se lanza desde lejos y si entra cuenta como canasta.</li>
<li>Sombrillas que se pliegan, grifos con chorro, timbre en recepción, lavabo en los vestuarios, tele con cuatro canales, gramola, interruptores, puertas y taquillas.</li>
</ul>
<h3>Bar «Hoyo 19»</h3>
<p>Barra con trasbarra de mármol y botellero con espejo. La cafetera y el grifo de cerveza preparan la bebida con una pequeña espera (vapor, chorro y sonido), y lo que pides se apunta en la cuenta (<i>BarTab</i>) que se paga en la caja registradora. Completan la sala la pizarra con la carta, dos cuadros con fotos del campo y tres lámparas colgantes sobre la barra que se apagan con el interruptor.</p>
</div>
<div>
<h3>Personajes</h3>
<p>Seis NPC: Lucía (recepción), Paco (camarero del Hoyo 19), Marta (La Cabaña), Andrés y Clara (clientes sentados en el bar) y Ramón (golfista en el putting green). Cada parte del cuerpo es una malla torneada generada por código sobre un esqueleto de pivotes, y <i>NpcAnimator</i> los anima con cuaterniones, sin clips: respiran, parpadean, mueven la boca al hablar y miran al jugador cuando se acerca.</p>
<p>La conversación es sencilla, con opciones numeradas (teclas 1-N). A Paco y a Marta se les pide algo de beber y te lo dejan en la barra. Si les das con una bola o una lata se tambalean y se quejan.</p>
<h3>Iluminación y agua</h3>
<ul>
<li>Luz precalculada: lightmaps con oclusión ambiental en edificios y terreno. El sol es mixto: se hornea su luz rebotada y las sombras siguen en tiempo real.</li>
<li>Las lámparas son de tiempo real porque se encienden y apagan con el interruptor.</li>
<li>Sondas de luz para los NPC y lo que se mueve, y una sonda de reflejo por sala.</li>
<li>Agua con shader propio: dos capas de ondas y Fresnel (desde arriba se ve el fondo y en ángulo rasante refleja el cielo). La fuente es de piedra torneada.</li>
</ul>
</div>
</div>""", "text"))

    pages.append(page(f"""
<h2>9. Capturas</h2>
<div class='shots'>
<figure><img src='{img("captura_llegada.png", 1000)}'><figcaption>Llegada por el arco</figcaption></figure>
<figure><img src='{img("captura_terraza.png", 1000)}'><figcaption>Vista desde la terraza (prospect)</figcaption></figure>
<figure><img src='{img("captura_hoyo1.png", 1000)}'><figcaption>Salida del hoyo 1</figcaption></figure>
<figure><img src='{img("captura_cabana.png", 1000)}'><figcaption>La Cabaña</figcaption></figure>
</div>""", "full"))

    pages.append(page(f"""
<div class='links'>
<h2>Enlaces</h2>
<p class='lk'><span>Build WebGL (jugar en el navegador)</span><a href='{BUILD_URL}'>{BUILD_URL}</a></p>
<p class='lk'><span>Repositorio</span><a href='{REPO_URL}'>{REPO_URL}</a></p>
<p class='small'>Grupo 1: {autores}</p>
</div>""", "last"))

    css = """
@page { size: A4 landscape; margin: 11mm 13mm; }
* { box-sizing: border-box; }
body { font-family: 'Segoe UI', Arial, sans-serif; color: #1d2a1f; margin: 0; font-size: 10.5pt; line-height: 1.38; }
.page { page-break-after: always; height: 187mm; overflow: hidden; display: flex; flex-direction: column; }
.page:last-child { page-break-after: auto; }
h1 { font-size: 30pt; margin: 4mm 0 2mm; color: #1f4d2b; line-height: 1.1; }
h2 { font-size: 16pt; color: #1f4d2b; margin: 0 0 3mm; border-bottom: 2px solid #1f4d2b; padding-bottom: 1.5mm; }
h2 small { font-size: 10pt; font-weight: 400; color: #555; margin-left: 3mm; }
h3 { font-size: 11.5pt; margin: 3mm 0 1.5mm; color: #2d6a3a; }
ul { margin: 0 0 2mm; padding-left: 5mm; } li { margin-bottom: 1.2mm; }
p { margin: 0 0 2mm; }
.fig { flex: 1; min-height: 0; display: flex; justify-content: center; align-items: center; }
.fig svg { max-width: 100%; max-height: 100%; width: auto; height: 100%; }
.fig.half svg { height: 100%; }
.mol svg { height: 100%; }
.cap { font-size: 9.5pt; color: #444; margin-top: 2mm; }
.cover { display: flex; gap: 8mm; height: 100%; align-items: center; }
.cover-txt { flex: 0 0 46%; }
.cover-img { flex: 1; width: 52%; border: 1px solid #ccc; }
.kicker { text-transform: uppercase; letter-spacing: .08em; font-size: 9pt; color: #5a7a5f; }
.sub { font-size: 12.5pt; color: #444; }
.who { font-weight: 600; margin: 4mm 0; }
.facts { border-collapse: collapse; font-size: 10pt; width: 100%; }
.facts td { padding: 1.6mm 2mm; border-bottom: 1px solid #dde5dd; }
.facts td:first-child { color: #5a7a5f; width: 36%; }
.cols { display: grid; grid-template-columns: 1fr 1fr; gap: 9mm; }
.lynch { border-collapse: collapse; font-size: 9.6pt; }
.lynch td { border-bottom: 1px solid #e2e8e2; padding: 1.2mm 2mm; vertical-align: top; }
.lynch td:first-child { font-weight: 700; white-space: nowrap; color: #2d6a3a; }
.note { font-size: 9.6pt; color: #333; }
.pfgrid { column-count: 4; column-gap: 5mm; font-size: 9pt; }
.pf { margin-bottom: 3mm; }
.pf h3 { margin: 0 0 1mm; font-size: 10.5pt; break-after: avoid; } .pf h3 span { color: #777; font-weight: 400; }
.pf table { border-collapse: collapse; width: 100%; }
.pf td { border-bottom: 1px solid #e6ece6; padding: .45mm 1mm; }
.pf td.n { text-align: right; color: #555; width: 10mm; }
.shots2 { display: grid; grid-template-columns: 1fr 1fr; gap: 3mm; margin-top: 3mm; }
.shots2 img { width: 100%; border: 1px solid #ccc; }
.shots { display: grid; grid-template-columns: 1fr 1fr; gap: 4mm; flex: 1; }
.shots figure { margin: 0; } .shots img { width: 100%; border: 1px solid #ccc; display: block; }
figcaption { font-size: 9pt; color: #555; margin-top: 1mm; }
.links { margin: auto; width: 75%; }
.lk { font-size: 13pt; display: flex; flex-direction: column; margin: 6mm 0; }
.lk span { font-size: 10pt; color: #5a7a5f; text-transform: uppercase; letter-spacing: .06em; }
.lk a { color: #1f4d2b; font-weight: 600; }
.small { color: #666; margin-top: 10mm; }
"""
    return f"<!DOCTYPE html><html lang='es'><head><meta charset='utf-8'><title>Campo de Golf Valdeencinas · plano</title><style>{css}</style></head><body>{''.join(pages)}</body></html>"


def find_browser():
    for p in [r"C:\Program Files\Google\Chrome\Application\chrome.exe",
              r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
              shutil.which("chrome"), shutil.which("msedge"), shutil.which("chromium")]:
        if p and Path(p).exists():
            return p
    sys.exit("No encuentro Chrome ni Edge para imprimir el PDF")


if __name__ == "__main__":
    OUT_HTML.write_text(build_html(), encoding="utf-8")
    browser = find_browser()
    subprocess.run([browser, "--headless=new", "--disable-gpu", "--no-pdf-header-footer",
                    f"--print-to-pdf={OUT_PDF}", OUT_HTML.as_uri()], check=True,
                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    print(f"PDF: {OUT_PDF} ({OUT_PDF.stat().st_size / 1e6:.1f} MB)")
