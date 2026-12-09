# genera_scena.py
# Genero lo sfondo low-poly del simulatore web: un ufficio con finestra sulla città, scrivania, lampada, quadro e pianta.
# Versione 2 (3 dicembre 2026): pavimento a listelli, nuvole e finestre accese in città, orologio, oggetti sulla scrivania
# e ombre morbide, per un ambiente più credibile senza perdere lo stile low-poly.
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
                   libro1=(196, 92, 72), libro2=(74, 110, 150), libro3=(222, 186, 96), pavimento2=(186, 157, 125), nuvola=(246, 248, 250),
                   finestrella=(176, 198, 220), finestrella_on=(196, 214, 232), davanzale=(240, 236, 228), orologio=(250, 248, 244),
                   cornice=(70, 78, 92), lancette=(40, 46, 58), tastiera=(222, 224, 228), tazza=(236, 238, 240), cassetto=(166, 120, 80),
                   tappeto2=(150, 170, 194), fuga=(150, 122, 94)),
    "sera": dict(muro=(48, 56, 72), zoccolo=(40, 46, 60), pavimento=(34, 36, 46), cielo=(46, 66, 110), citta=(22, 30, 46),
                 citta2=(32, 42, 62), telaio=(62, 72, 90), tappeto=(44, 56, 80), scrivania=(96, 68, 48), legno=(62, 44, 32),
                 schermo=(24, 34, 52), schermo_luce=(70, 130, 200), sedia=(38, 48, 68), lampada=(255, 196, 110), vaso=(124, 72, 54),
                 foglia=(42, 78, 56), foglia2=(54, 96, 68), quadro=(72, 80, 100), quadro2=(112, 88, 70), mensola=(80, 58, 42),
                 libro1=(120, 60, 50), libro2=(50, 72, 104), libro3=(136, 116, 70), pavimento2=(30, 32, 41), nuvola=(70, 86, 124),
                 finestrella=(30, 40, 60), finestrella_on=(242, 196, 112), davanzale=(58, 66, 82), orologio=(86, 94, 112),
                 cornice=(36, 42, 54), lancette=(200, 206, 216), tastiera=(70, 78, 94), tazza=(110, 118, 134), cassetto=(88, 62, 44),
                 tappeto2=(56, 70, 98), fuga=(22, 24, 32)),
}
# Strati semitrasparenti (nome che inizia con "@"): colore e opacità per giorno e sera. Non li divido in triangoli.
VELI = {"giorno": {"@ombra": ("#3a2a1c", .16), "@sole": ("#fff6dc", .28), "@riflesso": ("#ffffff", .22)},
        "sera": {"@ombra": ("#000000", .30), "@sole": ("#ffd58a", .0), "@riflesso": ("#9fc0ff", .08)}}
LUCE = {"giorno": (630, 330, 1000), "sera": (1452, 318, 700)}

def rett(x, y, w, h): return [(x, y), (x + w, y), (x + w, y + h), (x, y + h)]

def oggetti(rnd):
    # Sotto i listelli un fondo scuro: si vede solo nelle fughe tra un'asse e l'altra.
    o = [("muro", rett(0, 0, W, 770), 90), ("zoccolo", rett(0, 740, W, 30), 200), ("fuga", rett(0, 770, W, 230), 800)]
    # Pavimento a listelli: file di assi di lunghezza diversa, sfalsate, in due toni di legno.
    for r, (y, h) in enumerate([(770, 34), (804, 42), (846, 50), (896, 50), (946, 54)]):
        x = -rnd.randint(0, 160)
        while x < W:
            l = rnd.randint(220, 380)
            o.append(("pavimento" if rnd.random() > .45 else "pavimento2", rett(max(0, x), y, min(l, W - max(0, x)) - 3, h - 2), 150))
            x += l
    o += [("cielo", rett(300, 90, 640, 520), 70)]
    for cx, cy, sc in [(420, 170, 1.0), (760, 140, .8), (600, 230, .6)]:  # nuvole
        o.append(("nuvola", [(cx - 70 * sc, cy + 16 * sc), (cx - 40 * sc, cy - 10 * sc), (cx - 6 * sc, cy - 26 * sc), (cx + 36 * sc, cy - 14 * sc),
                             (cx + 74 * sc, cy + 16 * sc)], 400))
    x = 300
    while x < 940:  # palazzi dietro la finestra
        w = rnd.randint(60, 110); h = rnd.randint(150, 330)
        ww = min(w, 940 - x)
        o.append(("citta" if rnd.random() > .4 else "citta2", rett(x, 610 - h, ww, h), 60))
        # Finestre dei palazzi: di giorno riflessi chiari, di sera alcune accese.
        for fy in range(610 - h + 18, 600, 30):
            for fx in range(x + 10, x + ww - 16, 22):
                if rnd.random() < .45:
                    o.append(("finestrella_on" if rnd.random() < .5 else "finestrella", rett(fx, fy, 10, 14), 400))
        x += w
    o += [("telaio", rett(288, 78, 664, 16), 400), ("telaio", rett(288, 606, 664, 22), 400), ("telaio", rett(288, 78, 16, 550), 400),
          ("telaio", rett(936, 78, 16, 550), 400), ("telaio", rett(612, 78, 14, 550), 400), ("telaio", rett(304, 300, 632, 10), 400)]
    o += [("@riflesso", [(340, 600), (420, 600), (560, 310), (480, 310)], 0), ("@riflesso", [(660, 600), (700, 600), (860, 310), (820, 310)], 0)]
    o += [("davanzale", [(272, 622), (968, 622), (978, 640), (262, 640)], 400)]
    o += [("@sole", [(330, 772), (940, 772), (1180, 1000), (420, 1000)], 0)]
    o += [("@ombra", [(752, 990), (1590, 990), (1508, 826), (852, 826)], 0)]
    o += [("tappeto", [(760, 985), (1580, 985), (1500, 830), (860, 830)], 120)]
    o += [("tappeto2", [(800, 960), (1560, 960), (1554, 948), (806, 948)], 400), ("tappeto2", [(842, 868), (1520, 868), (1514, 856), (848, 856)], 400)]
    # Orologio da parete: ottagono con cornice, quadrante e lancette.
    oc = [(160 + 52 * math.cos(math.pi / 8 + k * math.pi / 4), 190 + 52 * math.sin(math.pi / 8 + k * math.pi / 4)) for k in range(8)]
    oi = [(160 + 44 * math.cos(math.pi / 8 + k * math.pi / 4), 190 + 44 * math.sin(math.pi / 8 + k * math.pi / 4)) for k in range(8)]
    o += [("cornice", oc, 400), ("orologio", oi, 400), ("lancette", [(157, 192), (163, 192), (162, 156), (158, 156)], 400),
          ("lancette", [(158, 187), (161, 193), (188, 206), (186, 210)], 400)]
    o += [("mensola", rett(1050, 150, 330, 14), 400)]
    lx = 1062
    for k, h in enumerate([86, 70, 92, 64, 80, 74]):  # libri sulla mensola
        o.append((["libro1", "libro2", "libro3"][k % 3], rett(lx, 150 - h, 30, h), 400)); lx += 34
    o += [("quadro", rett(1270, 60, 100, 80), 400), ("quadro2", rett(1280, 70, 80, 60), 400)]
    o += [("@ombra", [(990, 806), (1550, 806), (1590, 832), (960, 832)], 0)]
    o += [("scrivania", rett(1000, 560, 540, 36), 120), ("legno", rett(1030, 596, 24, 210), 400), ("legno", rett(1486, 596, 24, 210), 400)]
    o += [("cassetto", rett(1370, 596, 116, 96), 400), ("legno", rett(1410, 636, 36, 7), 400)]
    o += [("schermo", rett(1120, 390, 240, 150), 80), ("schermo_luce", rett(1132, 402, 216, 126), 70), ("legno", rett(1226, 540, 28, 20), 400)]
    o += [("tastiera", [(1150, 552), (1320, 552), (1332, 560), (1138, 560)], 400), ("tazza", rett(1396, 528, 24, 32), 400),
          ("libro2", rett(1030, 548, 84, 12), 400), ("libro3", rett(1038, 536, 70, 12), 400), ("libro1", rett(1034, 524, 78, 12), 400)]
    o += [("@ombra", [(1176, 888), (1306, 888), (1320, 904), (1162, 904)], 0)]
    o += [("sedia", [(1170, 630), (1310, 630), (1322, 760), (1160, 760)], 80), ("sedia", rett(1228, 760, 26, 130), 400),
          ("sedia", [(1180, 888), (1302, 888), (1294, 898), (1188, 898)], 400)]
    o += [("lampada", [(1404, 330), (1500, 330), (1474, 276), (1430, 276)], 400), ("legno", rett(1448, 330, 8, 230), 400)]
    o += [("@ombra", [(56, 788), (214, 788), (236, 808), (40, 808)], 0)]
    o += [("vaso", [(70, 690), (200, 690), (184, 790), (86, 790)], 400)]
    o += [("foglia", [(135, 690), (40, 600), (20, 470), (110, 560)], 400), ("foglia2", [(135, 690), (120, 520), (150, 360), (180, 540)], 400),
          ("foglia", [(135, 690), (210, 540), (270, 440), (240, 600)], 400), ("foglia2", [(135, 690), (60, 520), (80, 420), (130, 560)], 400),
          ("foglia2", [(135, 690), (190, 600), (300, 560), (220, 640)], 400), ("foglia", [(135, 690), (110, 480), (100, 330), (140, 470)], 400),
          ("foglia", [(135, 690), (20, 640), (-10, 580), (70, 610)], 400)]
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
    if nome in ("lampada", "schermo_luce", "finestrella_on") and tono == "sera" or nome in ("lampada", "schermo_luce") or (nome == "cielo" and tono == "giorno"): luce = max(luce, 1.0)
    # Ogni faccia riceve una piccola variazione di luce: è questo che dà l'aspetto "sfaccettato".
    f = round(luce * (1 + rnd.uniform(-0.06, 0.06)) * 20) / 20
    return "#%02x%02x%02x" % tuple(max(0, min(255, int(c * f))) for c in (r, g, b))

def genera(tono):
    rnd = random.Random(11)
    pezzi = []
    # Disegno gli oggetti nell'ordine dell'elenco (prima lo sfondo, poi ciò che sta davanti). Raggruppo per colore
    # solo dentro lo stesso oggetto: raggruppare tutta la scena per colore cambierebbe l'ordine e mescolerebbe i livelli.
    for nome, poli, cella in oggetti(random.Random(5)):
        if nome.startswith("@"):
            c, opac = VELI[tono][nome]
            if opac > 0:
                pezzi.append('<path fill="%s" fill-opacity="%s" stroke="none" d="M%sZ"/>' % (c, opac, "L".join("%.0f %.0f" % p for p in poli)))
            continue
        per_colore = {}
        for t in triangoli(poli, cella, rnd):
            per_colore.setdefault(colore(nome, t, tono, rnd), []).append("M%.0f %.0fL%.0f %.0fL%.0f %.0fZ" % (t[0][0], t[0][1], t[1][0], t[1][1], t[2][0], t[2][1]))
        # Contorno dello stesso colore della faccia: copre le sottili fessure chiare tra triangoli vicini.
        pezzi += ['<path fill="%s" stroke="%s" d="%s"/>' % (c, c, "".join(p)) for c, p in per_colore.items()]
    corpo = "".join(pezzi)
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
