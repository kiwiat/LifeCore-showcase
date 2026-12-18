#!/usr/bin/env bash
# Serve il report di copertura creato da test-coverage.sh.
#
# Uso:
#   PORT=5199 scripts/serve-coverage.sh
#
# È la risorsa "copertura" dell'AppHost, che imposta PORT da sola.

set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
REPORT="$ROOT/TestResults/apphost/report"

mkdir -p "$REPORT"

# Pagina d'attesa finché i test non sono mai stati eseguiti.
if [ ! -f "$REPORT/index.html" ]; then
    cat > "$REPORT/index.html" <<'HTML'
<!doctype html>
<html lang="it">
<meta charset="utf-8">
<title>Copertura LifeCore</title>
<body style="font-family: system-ui, sans-serif; padding: 2rem;">
<h1>Nessun report ancora</h1>
<p>Avvia la risorsa <strong>test</strong> dalla dashboard di Aspire, poi ricarica questa pagina.</p>
</body>
</html>
HTML
fi

cd "$ROOT"
dotnet tool restore > /dev/null

exec dotnet tool run dotnet-serve --directory "$REPORT" --port "${PORT:-5199}"
