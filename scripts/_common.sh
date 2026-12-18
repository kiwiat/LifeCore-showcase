#!/usr/bin/env bash
# Funzioni condivise da db-backup.sh, db-restore.sh e set-backup-password.sh.
# Funziona su macOS (bash 3.2) e Linux.

set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

# Valori sovrascrivibili tramite variabili d'ambiente.
CONTAINER="${LIFECORE_SQL_CONTAINER:-sqlserver}"
DATABASE="${LIFECORE_DB:-LifeCoreDb}"
BACKUP_DIR="${LIFECORE_BACKUP_DIR:-$ROOT_DIR/DBBackup}"

# Copia cifrata nel cloud (vedi cloud_dir) e quanti backup conservare lì.
CLOUD_KEEP="${LIFECORE_CLOUD_KEEP:-30}"

# Progetto i cui user-secrets contengono le password (sa e cifratura dei backup).
SECRETS_PROJECT="${LIFECORE_SECRETS_PROJECT:-$ROOT_DIR/LifeCore}"

CONTAINER_BACKUP_DIR="/var/opt/mssql/backup"
CONTAINER_DATA_DIR="/var/opt/mssql/data"
SQLCMD="/opt/mssql-tools18/bin/sqlcmd"

info()  { printf '\033[1;34m▶\033[0m %s\n' "$*"; }
ok()    { printf '\033[1;32m✔\033[0m %s\n' "$*"; }
fail()  { printf '\033[1;31m✖\033[0m %s\n' "$*" >&2; exit 1; }

# Verifica che Docker sia disponibile e che il container SQL Server sia avviato.
check_container() {
    command -v docker > /dev/null || fail "Docker non è installato."
    docker info > /dev/null 2>&1 || fail "Docker non è avviato."

    local running
    running="$(docker inspect --format '{{.State.Running}}' "$CONTAINER" 2>/dev/null || true)"
    [ "$running" = "true" ] || fail "Il container '$CONTAINER' non esiste o non è avviato."
}

# Recupera la password di 'sa', in ordine:
# 1. variabile d'ambiente SA_PASSWORD
# 2. connection string negli user-secrets dell'API
# 3. richiesta interattiva
load_password() {
    if [ -n "${SA_PASSWORD:-}" ]; then
        return
    fi

    if command -v dotnet > /dev/null; then
        SA_PASSWORD="$(dotnet user-secrets list --project "$SECRETS_PROJECT" 2>/dev/null \
            | sed -n 's/^ConnectionStrings:DefaultConnection = .*Password=\([^;]*\).*/\1/p')"
    fi

    if [ -z "${SA_PASSWORD:-}" ]; then
        printf 'Password di sa: '
        read -rs SA_PASSWORD
        echo
    fi

    [ -n "$SA_PASSWORD" ] || fail "Password di sa non disponibile."
}

# Esegue una query nel container. La password passa da variabile d'ambiente,
# così non compare nell'elenco dei processi.
sql() {
    docker exec -e SQLCMDPASSWORD="$SA_PASSWORD" "$CONTAINER" \
        "$SQLCMD" -S localhost -U sa -C -b -h -1 -W -s "|" \
        -Q "SET NOCOUNT ON; $1"
}

# Mostra il numero di righe delle tabelle principali.
print_counts() {
    local db="$1"
    sql "USE [$db];
         SELECT 'Fatture',     COUNT(*) FROM Fatture
         UNION ALL SELECT 'Candidature', COUNT(*) FROM Candidature
         UNION ALL SELECT 'Utenti',      COUNT(*) FROM AspNetUsers
         UNION ALL SELECT 'BackgroundJobs', COUNT(*) FROM BackgroundJobs;" \
        | awk -F'|' 'NF == 2 { printf "    %-15s %s\n", $1, $2 }'
}

# Porta in $BACKUP_DIR un file creato da SQL Server nella cartella di backup del container.
# Se quella cartella è collegata a DBBackup/ (bind mount, vedi LifeCore/Docs/Database.md)
# il file è già sul computer: copiarlo e poi cancellarlo dal container lo eliminerebbe.
fetch_backup() {
    local name="$1"

    if [ -f "$BACKUP_DIR/$name" ]; then
        return
    fi

    docker cp "$CONTAINER:$CONTAINER_BACKUP_DIR/$name" "$BACKUP_DIR/$name" > /dev/null
    docker exec "$CONTAINER" rm -f "$CONTAINER_BACKUP_DIR/$name"
}

# Cartella del cloud in cui salvare i backup cifrati, in ordine:
# 1. variabile d'ambiente LIFECORE_CLOUD_DIR
# 2. Google Drive per desktop su macOS ("Il mio Drive" o "My Drive")
# 3. ~/GoogleDrive/LifeCoreBackup su Linux, sincronizzata con rclone (solo se esiste già)
# Se non c'è, non stampa nulla: la copia nel cloud viene saltata.
# Stesso ordine di CartelleBackup.CartellaCloudPredefinita nell'app.
cloud_dir() {
    if [ -n "${LIFECORE_CLOUD_DIR:-}" ]; then
        echo "$LIFECORE_CLOUD_DIR"
        return
    fi

    local drive
    for drive in "$HOME"/Library/CloudStorage/GoogleDrive-*/"Il mio Drive" \
                 "$HOME"/Library/CloudStorage/GoogleDrive-*/"My Drive"; do
        if [ -d "$drive" ]; then
            echo "$drive/LifeCoreBackup"
            return
        fi
    done

    if [ -d "$HOME/GoogleDrive/LifeCoreBackup" ]; then
        echo "$HOME/GoogleDrive/LifeCoreBackup"
    fi
}

# Recupera la password di cifratura dei backup, in ordine:
# 1. variabile d'ambiente LIFECORE_BACKUP_PASSWORD
# 2. user-secrets dell'API, chiave Backup:Password (impostarla con scripts/set-backup-password.sh)
# 3. richiesta interattiva, solo se c'è un terminale (non nel job automatico)
load_backup_password() {
    if [ -z "${LIFECORE_BACKUP_PASSWORD:-}" ] && command -v dotnet > /dev/null; then
        LIFECORE_BACKUP_PASSWORD="$(dotnet user-secrets list --project "$SECRETS_PROJECT" 2>/dev/null \
            | sed -n 's/^Backup:Password = //p')"
    fi

    if [ -z "${LIFECORE_BACKUP_PASSWORD:-}" ] && [ -t 0 ]; then
        printf 'Password di cifratura dei backup: '
        read -rs LIFECORE_BACKUP_PASSWORD
        echo
    fi

    [ -n "${LIFECORE_BACKUP_PASSWORD:-}" ] || fail "Password di cifratura dei backup non disponibile."

    # openssl la legge dall'ambiente: non compare nell'elenco dei processi.
    export LIFECORE_BACKUP_PASSWORD
}

# Cifra e decifra con AES-256 e una chiave derivata dalla password (PBKDF2).
# Gli stessi parametri funzionano con OpenSSL su macOS e Linux.
OPENSSL_ENC=(enc -aes-256-cbc -md sha256 -pbkdf2 -iter 600000 -pass env:LIFECORE_BACKUP_PASSWORD)

encrypt_file() { openssl "${OPENSSL_ENC[@]}" -salt -in "$1" -out "$2"; }
decrypt_file() { openssl "${OPENSSL_ENC[@]}" -d -in "$1" -out "$2"; }

# Integrità dei file cifrati (encrypt-then-MAC, audit S-04), uguale a CifraturaBackup nell'app.
# <file>.mac contiene "v1 <salt> <hmac>": la chiave è quella che openssl deriva dalla password con
# quel salt (esadecimale maiuscolo, usata come testo), l'HMAC-SHA256 copre tutto il file cifrato.
mac_of() {  # mac_of <file> <salt_hex>
    local key
    key="$(openssl "${OPENSSL_ENC[@]}" -S "$2" -P | sed -n 's/^key *= *//p' | tr '[:lower:]' '[:upper:]')"
    [ -n "$key" ] || return 1
    openssl dgst -sha256 -hmac "$key" < "$1" | awk '{ print tolower($NF) }'
}

write_mac() {  # write_mac <file_cifrato>
    local salt mac
    salt="$(openssl rand -hex 8 | tr '[:lower:]' '[:upper:]')"
    mac="$(mac_of "$1" "$salt")" || return 1
    printf 'v1 %s %s\n' "$salt" "$mac" > "$1.mac"
}

# verify_mac <file_cifrato>: 0 valido, 1 non valido, 2 file .mac mancante.
verify_mac() {
    [ -f "$1.mac" ] || return 2
    local version salt expected
    read -r version salt expected < "$1.mac"
    [ "$version" = "v1" ] && [ -n "$salt" ] && [ -n "$expected" ] || return 1
    [ "$(mac_of "$1" "$salt")" = "$(echo "$expected" | tr '[:upper:]' '[:lower:]')" ]
}

# Nome stabile del computer, uguale a quello che usa l'app nei manifest
# (CartelleBackup.Computer): su macOS quello delle Impostazioni, altrimenti l'hostname corto.
nome_computer() {
    if [ "$(uname)" = "Darwin" ]; then
        scutil --get LocalHostName 2>/dev/null && return
    fi
    hostname -s
}

nome_sistema() {
    case "$(uname)" in
        Darwin) echo "macOS" ;;
        Linux)  echo "Linux" ;;
        *)      echo "Windows" ;;
    esac
}

# Data e ora ISO 8601 con fuso nel formato +02:00, leggibile dall'app.
adesso_iso() {
    date +%Y-%m-%dT%H:%M:%S%z | sed 's/\(..\)$/:\1/'
}

# Impronta del database (scripts/sql/impronta.sql) come array JSON, per manifest e allineamento.
impronta_json() {
    sql "USE [$DATABASE]; $(cat "$ROOT_DIR/scripts/sql/impronta.sql")" \
        | awk -F'|' 'NF == 3 {
              printf "%s{ \"tabella\": \"%s\", \"righe\": %s, \"impronta\": %s }", sep, $1, $2, $3
              sep = ",\n    "
          }'
}

# Scrive il manifest di un backup: scrivi_manifest <file.bak> <origine> <impronta_json> <cartella>
scrivi_manifest() {
    local file="$1" origine="$2" impronta="$3" cartella="$4"

    cat > "$cartella/${file%.bak}.manifest.json" <<JSON
{
  "versione": 1,
  "file": "$file",
  "computer": "$(nome_computer)",
  "sistema": "$(nome_sistema)",
  "origine": "$origine",
  "creato": "$(adesso_iso)",
  "tabelle": [
    $impronta
  ]
}
JSON
}

# Ricorda con quali dati questo computer era allineato (dopo un backup o un ripristino):
# scrivi_allineamento <backup|ripristino> <file> <impronta_json>
scrivi_allineamento() {
    cat > "$BACKUP_DIR/sincronizzazione.json" <<JSON
{
  "fonte": "$1",
  "file": "$2",
  "data": "$(adesso_iso)",
  "tabelle": [
    $3
  ]
}
JSON
}
