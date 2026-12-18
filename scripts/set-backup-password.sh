#!/usr/bin/env bash
# Imposta la password di cifratura dei backup negli user-secrets dell'API (Backup:Password).
#
# Uso:
#   scripts/set-backup-password.sh
#
# La password viene chiesta due volte senza mostrarla e passata agli user-secrets
# tramite stdin: non resta nella cronologia del terminale né nell'elenco dei processi.
# Conservarla anche nel password manager: senza, i backup nel cloud sono illeggibili.

source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"

command -v dotnet > /dev/null || fail "dotnet non è installato."

echo "Mentre scrivi la password non compare nulla (come con sudo): scrivila e premi Invio."
printf 'Nuova password di cifratura dei backup: '
read -rs first || { echo; fail "Annullato."; }
echo
printf 'Ripeti la password: '
read -rs second || { echo; fail "Annullato."; }
echo

[ -n "$first" ] || fail "La password non può essere vuota."
[ "$first" = "$second" ] || fail "Le due password non coincidono."
[ "${#first}" -ge 12 ] || fail "Usare almeno 12 caratteri."

# Valore JSON: vanno protetti solo \ e ".
escaped="$(printf '%s' "$first" | sed -e 's/\\/\\\\/g' -e 's/"/\\"/g')"

printf '{"Backup:Password":"%s"}' "$escaped" \
    | dotnet user-secrets set --project "$SECRETS_PROJECT" > /dev/null

ok "Password salvata negli user-secrets (Backup:Password)."
echo "  Ricordati di conservarla anche nel password manager."
