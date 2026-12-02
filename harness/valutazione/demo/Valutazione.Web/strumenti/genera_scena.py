# genera_scena.py
# Genero lo sfondo low-poly del simulatore web: un ufficio con finestra sulla città, scrivania, lampada, quadro e pianta.
# Ogni oggetto è un poligono; lo divido in triangoli DENTRO i suoi bordi (griglia spostata a caso per i rettangoli,
# "ventaglio" dal centro per le altre forme) e coloro ogni faccia con il colore dell'oggetto più la luce della stanza.
# Così i contorni restano netti e l'effetto low-poly sta nelle facce. Il risultato è un SVG statico, giorno e sera:
# il browser lo carica una volta e non fa calcoli. Uso: python3 strumenti/genera_scena.py
import math, random, os

W, H = 1600, 1000

PALETTE = {
    "giorno": dict(muro=(232, 227, 217), zoccolo=(214, 206, 192), pavimento=(198, 170, 138), cielo=(170, 206, 233), citta=(124, 154, 186),
                   citta2=(150, 178, 204), telaio=(250, 248, 244), tappeto=(126, 148, 174), scrivania=(178, 130, 88), legno=(124, 88, 58),
                   schermo=(40, 52, 68), schermo_luce=(110, 160, 220), sedia=(60, 80, 104), lampada=(252, 214, 150), vaso=(206, 122, 86),
                   foglia=(86, 142, 100), foglia2=(112, 166, 118), quadro=(244, 240, 232), quadro2=(214, 166, 118), mensola=(150, 108, 72),
                   libro1=(196, 92, 72), libro2=(74, 110, 150), libro3=(222, 186, 96)),
    "sera": dict(muro=(48, 56, 72), zoccolo=(40, 46, 60), pavimento=(34, 36, 46), cielo=(46, 66, 110), citta=(22, 30, 46),
                 citta2=(32, 42, 62), telaio=(62, 72, 90), tappeto=(44, 56, 80), scrivania=(96, 68, 48), legno=(62, 44, 32),
                 schermo=(24, 34, 52), schermo_luce=(70, 130, 200), sedia=(38, 48, 68), lampada=(255, 196, 110), vaso=(124, 72, 54),
                 foglia=(42, 78, 56), foglia2=(54, 96, 68), quadro=(72, 80, 100), quadro2=(112, 88, 70), mensola=(80, 58, 42),
                 libro1=(120, 60, 50), libro2=(50, 72, 104), libro3=(136, 116, 70)),
}
LUCE = {"giorno": (630, 330, 1000), "sera": (1452, 318, 700)}

def rett(x, y, w, h): return [(x, y), (x + w, y), (x + w, y + h), (x, y + h)]

def oggetti(rnd):
    o = [("muro", rett(0, 0, W, 770), 90), ("zoccolo", rett(0, 740, W, 30), 200), ("pavimento", rett(0, 770, W, 230), 110),
         ("cielo", rett(300, 90, 640, 520), 70)]
    x = 300
    while x < 940:  # palazzi dietro la finestra
        w = rnd.randint(60, 110); h = rnd.randint(150, 330)
        o.append(("citta" if rnd.random() > .4 else "citta2", rett(x, 610 - h, min(w, 940 - x), h), 60))
        x += w
    o += [("telaio", rett(288, 78, 664, 16), 400), ("telaio", rett(288, 606, 664, 22), 400), ("telaio", rett(288, 78, 16, 550), 400),
          ("telaio", rett(936, 78, 16, 550), 400), ("telaio", rett(612, 78, 14, 550), 400)]
    o += [("tappeto", [(760, 985), (1580, 985), (1500, 830), (860, 830)], 120)]
    o += [("mensola", rett(1050, 150, 330, 14), 400)]
    lx = 1062
    for k, h in enumerate([86, 70, 92, 64, 80, 74]):  # libri sulla mensola
        o.append((["libro1", "libro2", "libro3"][k % 3], rett(lx, 150 - h, 30, h), 400)); lx += 34
    o += [("quadro", rett(1270, 60, 100, 80), 400), ("quadro2", rett(1280, 70, 80, 60), 400)]
    o += [("scrivania", rett(1000, 560, 540, 36), 120), ("legno", rett(1030, 596, 24, 210), 400), ("legno", rett(1486, 596, 24, 210), 400)]
    o += [("schermo", rett(1120, 390, 240, 150), 80), ("schermo_luce", rett(1132, 402, 216, 126), 70), ("legno", rett(1226, 540, 28, 20), 400)]
    o += [("sedia", [(1170, 630), (1310, 630), (1322, 760), (1160, 760)], 80), ("sedia", rett(1228, 760, 26, 130), 400)]
    o += [("lampada", [(1404, 330), (1500, 330), (1474, 276), (1430, 276)], 400), ("legno", rett(1448, 330, 8, 230), 400)]
    o += [("vaso", [(70, 690), (200, 690), (184, 790), (86, 790)], 400)]
    o += [("foglia", [(135, 690), (40, 600), (20, 470), (110, 560)], 400), ("foglia2", [(135, 690), (120, 520), (150, 360), (180, 540)], 400),
          ("foglia", [(135, 690), (210, 540), (270, 440), (240, 600)], 400), ("foglia2", [(135, 690), (60, 520), (80, 420), (130, 560)], 400)]
    return o

def triangoli(poli, cella, rnd):
    xs = [p[0] for p in poli]; ys = [p[1] for p in poli]
    if len(poli) == 4 and len(set(xs)) == 2 and len(set(ys)) == 2:
        # Rettangolo: griglia interna con i punti interni spostati a caso; i punti sul bordo restano sul bordo.
        x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
        nx = max(1, round((x1 - x0) / cella)); ny = max(1, round((y1 - y0) / cella))
        g = [[(x0 + (x1 - x0) * i / nx + (rnd.uniform(-.35, .35) * (x1 - x0) / nx if 0 < i < nx else 0),
               y0 + (y1 - y0) * j / ny + (rnd.uniform(-.35, .35) * (y1 - y0) / ny if 0 < j < ny else 0)) for i in range(nx + 1)] for j in range(ny + 1)]
        for j in range(ny):
            for i in range(nx):
                a, b, c, d = g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i]
                yield from ([(a, b, c), (a, c, d)] if (i + j) % 2 else [(a, b, d), (b, c, d)])
    else:
        # Altre forme: divido i lati e faccio un ventaglio di triangoli dal centro (leggermente spostato).
        cx = sum(xs) / len(xs) + rnd.uniform(-4, 4); cy = sum(ys) / len(ys) + rnd.uniform(-4, 4)
        bordo = []
        for k in range(len(poli)):
            p, q = poli[k], poli[(k + 1) % len(poli)]
            n = max(1, round(math.hypot(q[0] - p[0], q[1] - p[1]) / max(cella, 60)))
            bordo += [(p[0] + (q[0] - p[0]) * t / n, p[1] + (q[1] - p[1]) * t / n) for t in range(n)]
        for k in range(len(bordo)):
            yield ((cx, cy), bordo[k], bordo[(k + 1) % len(bordo)])

def colore(nome, t, tono, rnd):
    r, g, b = PALETTE[tono][nome]
    cx = sum(p[0] for p in t) / 3; cy = sum(p[1] for p in t) / 3
    lx, ly, raggio = LUCE[tono]
    d = math.hypot(cx - lx, cy - ly)
    luce = 1.12 - 0.3 * min(d / raggio, 1.3) if tono == "giorno" else 0.85 + 0.42 * max(0, 1 - d / raggio)
    if nome in ("lampada", "schermo_luce") or (nome == "cielo" and tono == "giorno"): luce = max(luce, 1.0)
    # Ogni faccia riceve una piccola variazione di luce: è questo che dà l'aspetto "sfaccettato".
    f = round(luce * (1 + rnd.uniform(-0.06, 0.06)) * 20) / 20
    return "#%02x%02x%02x" % tuple(max(0, min(255, int(c * f))) for c in (r, g, b))

def genera(tono):
    rnd = random.Random(11)
    per_colore = {}
    for nome, poli, cella in oggetti(random.Random(5)):
        for t in triangoli(poli, cella, rnd):
            per_colore.setdefault(colore(nome, t, tono, rnd), []).append("M%.0f %.0fL%.0f %.0fL%.0f %.0fZ" % (t[0][0], t[0][1], t[1][0], t[1][1], t[2][0], t[2][1]))
    # Contorno dello stesso colore della faccia: copre le sottili fessure chiare tra triangoli vicini.
    corpo = "".join('<path fill="%s" stroke="%s" d="%s"/>' % (c, c, "".join(p)) for c, p in per_colore.items())
    alone = ('<radialGradient id="a"><stop offset="0" stop-color="#ffd58a" stop-opacity="%s"/><stop offset="1" stop-color="#ffd58a" stop-opacity="0"/></radialGradient>'
             % ("0.5" if tono == "sera" else "0.18"))
    return ('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 %d %d" preserveAspectRatio="xMidYMid slice">'
            '<defs>%s</defs><g stroke-width="1" stroke-linejoin="round">%s</g><circle cx="1452" cy="318" r="280" fill="url(#a)"/></svg>'
            % (W, H, alone, corpo))

if __name__ == "__main__":
    qui = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "wwwroot")
    for tono in ("giorno", "sera"):
        p = os.path.join(qui, "scena-%s.svg" % tono)
        open(p, "w").write(genera(tono))
        print(os.path.basename(p), os.path.getsize(p) // 1024, "KB")
