# Les codes des 12 signes, à imprimer à côté de chaque signe des cartes noyées et de braise (pip install segno reportlab).
# python outils/codes-des-signes.py [dossier]
import segno
from reportlab.lib.pagesizes import A4
from reportlab.lib.units import mm
from reportlab.pdfgen import canvas
noms = [("CLOCHE","la Cloche"),("CLE","la Clé"),("POISSON","le Poisson"),("COIFFE","la Coiffe"),("BATTOIR","le Battoir"),("ANCRE","l'Ancre"),
        ("MOUETTE","la Mouette"),("LANTERNE","la Lanterne"),("CHENE","le Chêne"),("EPI","l'Épi"),("COQUILLE","la Coquille"),("COURONNE","la Couronne")]
import sys
out = (sys.argv[1] if len(sys.argv) > 1 else "sortie/codes-des-signes") + "/"
import os; os.makedirs(out, exist_ok=True)
c = canvas.Canvas(out + "codes-des-signes.pdf", pagesize=A4)
W, H = A4
c.setFont("Helvetica-Bold", 14); c.drawString(20*mm, H-20*mm, "Les Sonneurs de Kêr-Is : codes des 12 signes")
c.setFont("Helvetica", 9)
c.drawString(20*mm, H-27*mm, "À imprimer à côté du signe, dans la même encre (thermochromique ou hydrochromique), environ 12 mm de côté.")
c.drawString(20*mm, H-32*mm, "Le code ne dit que le signe : le secret de la nuit, c'est l'appli qui le choisit. Ici en noir, pour les essais.")
cote = 34*mm
for i, (code, nom) in enumerate(noms):
    q = segno.make("KERIS:SIGNE:" + code, error="m", micro=False)
    q.save(out + f"signe-{code.lower()}.png", scale=12, border=2)
    q.save(out + f"signe-{code.lower()}.svg", border=2)
    col, row = i % 4, i // 4
    x0, y0 = 20*mm + col*45*mm, H - 45*mm - (row+1)*55*mm
    m = q.matrix; n = len(m); s = cote / (n + 4)
    for y, ligne in enumerate(m):
        for x, v in enumerate(ligne):
            if v: c.rect(x0 + (x+2)*s, y0 + cote - (y+3)*s, s, s, stroke=0, fill=1)
    c.drawCentredString(x0 + cote/2, y0 - 6*mm, nom)
c.save()
print(n)
