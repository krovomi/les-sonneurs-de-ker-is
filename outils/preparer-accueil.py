#!/usr/bin/env python3
"""Fabrique la page d'installation des Sonneurs de Kêr-Is, à la racine du site.

La page (site/index.html) reconnaît l'appareil et propose la bonne installation ; le jeu lui-même est servi
dans le sous-dossier jouer/. Ce script y place le logo (repris du sprite du jeu, src/KerIs.Ui/Sprites.cs),
le code QR de l'adresse du site, les polices et les adresses du dépôt.

Usage : preparer-accueil.py <dossier site> <dossier de sortie> --site https://compte.github.io/depot/
                            --depot https://github.com/compte/depot --version 0.1.2
Le code QR demande le paquet segno (pip install segno).
"""
import argparse
import pathlib
import re
import shutil
import sys
from urllib.parse import urlparse

RACINE = pathlib.Path(__file__).resolve().parent.parent
SPRITES = RACINE / "src" / "KerIs.Ui" / "Sprites.cs"
POLICES = RACINE / "src" / "KerIs.Ui" / "wwwroot" / "fonts"
POLICES_UTILES = [
    "cormorant-garamond-latin-600-normal.woff2",
    "cormorant-garamond-latin-700-normal.woff2",
    "cormorant-unicase-latin-500-normal.woff2",
    "cormorant-unicase-latin-700-normal.woff2",
    "alegreya-latin-400-italic.woff2",
    "alegreya-sans-latin-400-normal.woff2",
    "alegreya-sans-latin-500-normal.woff2",
    "alegreya-sans-latin-700-normal.woff2",
]


def sprite_du_logo() -> str:
    """Les définitions du sprite du jeu et le logo, sans sa ligne de marée : la page la trace sur toute sa largeur."""
    source = SPRITES.read_text(encoding="utf-8")
    svg = source[source.index("<svg"): source.rindex("</svg>") + len("</svg>")]
    defs = re.search(r"<defs>.*?</defs>", svg, re.S)
    logo = re.search(r'<symbol id="logoKeris".*?</symbol>', svg, re.S)
    if not defs or not logo:
        sys.exit("Logo ou définitions introuvables dans Sprites.cs")
    sans_ligne, n = re.subn(r'<use href="#lgLigne"[^>]*/>\s*', "", logo.group(0))
    if n != 2:
        sys.exit(f"La ligne de marée du logo a changé dans Sprites.cs ({n} tracés trouvés, 2 attendus)")
    sans_ligne = sans_ligne.replace('id="logoKeris"', 'id="logoPage"', 1)
    return f'<svg class="sprite" aria-hidden="true" focusable="false">{defs.group(0)}{sans_ligne}</svg>'


def code_qr(adresse: str) -> str:
    try:
        import segno
    except ImportError:
        sys.exit("Le paquet segno manque : pip install segno")
    qr = segno.make(adresse, error="m")
    # Sombre sur transparent : le cadre de nacre de la page fait le fond et une partie de la marge blanche.
    return qr.svg_inline(dark="#05101d", light=None, border=2, omitsize=True, title="Code QR vers " + adresse)


def main() -> None:
    lecteur = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    lecteur.add_argument("site", type=pathlib.Path)
    lecteur.add_argument("sortie", type=pathlib.Path)
    lecteur.add_argument("--site", dest="adresse", required=True)
    lecteur.add_argument("--depot", required=True)
    lecteur.add_argument("--version", required=True)
    args = lecteur.parse_args()

    adresse = args.adresse if args.adresse.endswith("/") else args.adresse + "/"
    base = urlparse(adresse).path or "/"
    depot = args.depot.rstrip("/")

    html = (args.site / "index.html").read_text(encoding="utf-8")
    for repere in ("<!--SPRITE-->", "<!--QR-->"):
        if html.count(repere) != 1:
            sys.exit(f"Repère {repere} absent ou en double dans la page")
    html = html.replace("<!--SPRITE-->", sprite_du_logo()).replace("<!--QR-->", code_qr(adresse))
    html = (html.replace("{{BASE}}", base).replace("{{SITE}}", adresse)
                .replace("{{DEPOT}}", depot).replace("{{VERSION}}", args.version))
    reste = re.findall(r"\{\{[A-Z]+\}\}", html)
    if reste:
        sys.exit(f"Repères non remplacés : {sorted(set(reste))}")

    args.sortie.mkdir(parents=True, exist_ok=True)
    (args.sortie / "index.html").write_text(html, encoding="utf-8")
    # La page d'erreur de GitHub Pages : la même page, dont la balise <base> garde les liens justes.
    (args.sortie / "404.html").write_text(html, encoding="utf-8")
    (args.sortie / ".nojekyll").write_bytes(b"")

    polices = args.sortie / "polices"
    polices.mkdir(exist_ok=True)
    for nom in POLICES_UTILES:
        shutil.copy2(POLICES / nom, polices / nom)
    for licence in POLICES.glob("OFL*"):
        shutil.copy2(licence, polices / licence.name)

    print(f"Page d'installation : {adresse} (base {base}), version {args.version}")


if __name__ == "__main__":
    main()
