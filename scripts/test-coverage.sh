#!/usr/bin/env bash
# Esegue i test unitari del backend e genera il report di copertura HTML.
#
# Uso:
#   scripts/test-coverage.sh
#
# È anche la risorsa "test" dell'AppHost (pulsante ▶ nella dashboard di Aspire).
# Il report va in TestResults/apphost/report ed è servito dalla risorsa "copertura".
# Migrations e file generati sono esclusi: vedi LifeCore/Docs/Test.md.

set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
OUT="$ROOT/TestResults/apphost"

cd "$ROOT"

# Svuota il contenuto ma non la cartella del report: il server della copertura la sta servendo.
rm -rf "$OUT/coverage"
mkdir -p "$OUT/report"
rm -rf "$OUT/report/"*

dotnet tool restore > /dev/null

# Build in una cartella separata: se l'API è avviata dall'AppHost,
# la build normale sovrascriverebbe i file che sta usando.
dotnet test LifeCoreTests \
    --artifacts-path "$OUT/build" \
    --collect:"XPlat Code Coverage" \
    --results-directory "$OUT/coverage"
esito=$?

if compgen -G "$OUT/coverage/*/coverage.cobertura.xml" > /dev/null; then
    dotnet tool run reportgenerator \
        -reports:"$OUT/coverage/*/coverage.cobertura.xml" \
        -targetdir:"$OUT/report" \
        -reporttypes:"Html;TextSummary" \
        -assemblyfilters:"+LifeCore" \
        -filefilters:"-**/Migrations/**;-**/obj/**" > /dev/null

    echo
    cat "$OUT/report/Summary.txt"
else
    echo "Nessun dato di copertura: i test non sono partiti." >&2
fi

exit $esito
