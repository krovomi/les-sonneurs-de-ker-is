#!/usr/bin/env bash
# Fabrique l'appli iPhone et iPad sans compte Apple payant : une IPA non signée,
# que Sideloadly ou AltStore signent ensuite avec un identifiant Apple gratuit.
# Chaque version de .NET pour iOS demande une version précise de Xcode : si celle du Mac
# ne convient pas, on prend celle que la fabrication réclame parmi les Xcode installés.
set -euo pipefail

PROJET="src/KerIs.App/KerIs.App.csproj"
VERSION_AFFICHEE="${VERSION_AFFICHEE:-0.1.0}"
NUMERO="${GITHUB_RUN_NUMBER:-1}"
JOURNAL="${RUNNER_TEMP:-/tmp}/fabrication-ios.log"
SORTIE="$PWD/sortie/ios"
LIVRAISON="$PWD/livraison"

echo "Xcode installés :"
ls -d /Applications/Xcode*.app 2>/dev/null || true
echo "Xcode utilisé : $(xcode-select -p)"
xcodebuild -version

fabriquer() {
  dotnet publish "$PROJET" -f net10.0-ios -c Release -p:Cible=ios -p:RuntimeIdentifier=ios-arm64 \
    -p:EnableCodeSigning=false -p:BuildIpa=true \
    -p:ApplicationDisplayVersion="$VERSION_AFFICHEE" -p:ApplicationVersion="$NUMERO" \
    -o "$SORTIE" "$@" 2>&1 | tee "$JOURNAL"
  return "${PIPESTATUS[0]}"
}

if ! fabriquer; then
  REQUIS=$(grep -oE 'requires Xcode [0-9]+(\.[0-9]+)+' "$JOURNAL" | head -1 | awk '{print $3}' || true)
  if [ -z "$REQUIS" ]; then
    echo "::error::La fabrication iOS a échoué, voir le journal ci-dessus."
    exit 1
  fi
  CANDIDAT=$(ls -d /Applications/Xcode_"$REQUIS"*.app 2>/dev/null | grep -vi beta | sort -V | tail -1 || true)
  if [ -n "$CANDIDAT" ]; then
    echo "Cette version de .NET pour iOS demande Xcode $REQUIS : je prends $CANDIDAT."
    sudo xcode-select -s "$CANDIDAT"
    xcodebuild -version
    fabriquer
  else
    echo "::warning::Xcode $REQUIS n'est pas installé ici : j'essaie avec $(xcode-select -p) sans vérifier la version."
    fabriquer -p:ValidateXcodeVersion=false
  fi
fi

mkdir -p "$LIVRAISON"
IPA=$(find "$SORTIE" src/KerIs.App/bin -name '*.ipa' -print 2>/dev/null | head -1 || true)
if [ -n "$IPA" ]; then
  cp "$IPA" "$LIVRAISON/KerIs.ipa"
else
  # Repli : une IPA n'est qu'un zip contenant Payload/<appli>.app.
  APPLI=$(find src/KerIs.App/bin/Release/net10.0-ios/ios-arm64 -maxdepth 2 -name '*.app' -type d -print | head -1 || true)
  if [ -z "$APPLI" ]; then
    echo "::error::Ni IPA ni appli .app trouvée après la fabrication."
    exit 1
  fi
  TEMP=$(mktemp -d)
  mkdir "$TEMP/Payload"
  cp -R "$APPLI" "$TEMP/Payload/"
  (cd "$TEMP" && zip -qry "$LIVRAISON/KerIs.ipa" Payload)
fi
ls -la "$LIVRAISON"
