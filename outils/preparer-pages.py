#!/usr/bin/env python3
"""Prépare la version navigateur publiée pour GitHub Pages.

Le site est servi dans un sous-dossier (https://<compte>.github.io/<dépôt>/) : on règle la balise <base>,
puis on recalcule l'empreinte de index.html dans le manifeste du service worker, sans quoi le navigateur
refuserait de garder la table de jeu hors ligne. Les copies compressées (.br, .gz) ne servent pas sur Pages.

Usage : preparer-pages.py <dossier wwwroot publié> </chemin/de/base/>
"""
import base64
import hashlib
import json
import pathlib
import sys

PREFIXE = "self.assetsManifest = "


def empreinte(contenu: bytes) -> str:
    return "sha256-" + base64.b64encode(hashlib.sha256(contenu).digest()).decode("ascii")


def main() -> None:
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    racine = pathlib.Path(sys.argv[1])
    base = sys.argv[2]
    if not (base.startswith("/") and base.endswith("/")):
        sys.exit(f"Le chemin de base doit commencer et finir par « / » : {base!r}")

    index = racine / "index.html"
    html = index.read_bytes()
    ancienne = b'<base href="/" />'
    if html.count(ancienne) != 1:
        sys.exit("Balise <base href=\"/\" /> introuvable (ou en double) dans index.html")
    html = html.replace(ancienne, f'<base href="{base}" />'.encode("utf-8"))
    index.write_bytes(html)
    (racine / "404.html").write_bytes(html)
    (racine / ".nojekyll").write_bytes(b"")

    for compresse in [*racine.rglob("*.br"), *racine.rglob("*.gz")]:
        compresse.unlink()

    manifeste = racine / "service-worker-assets.js"
    texte = manifeste.read_text(encoding="utf-8")
    if not texte.startswith(PREFIXE):
        sys.exit("Manifeste du service worker inattendu")
    donnees = json.loads(texte[len(PREFIXE):].strip().rstrip(";"))
    nouvelle = empreinte(html)
    entrees = [a for a in donnees["assets"] if a["url"] == "index.html"]
    if len(entrees) != 1:
        sys.exit("index.html absent du manifeste du service worker")
    entrees[0]["hash"] = nouvelle
    donnees["version"] = f'{donnees["version"]}-{hashlib.sha256(html).hexdigest()[:8]}'
    manifeste.write_text(PREFIXE + json.dumps(donnees, indent=2, ensure_ascii=False) + ";\n", encoding="utf-8")

    print(f"Base {base}, index.html {nouvelle}, version {donnees['version']}")


if __name__ == "__main__":
    main()
