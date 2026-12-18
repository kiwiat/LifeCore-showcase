#!/usr/bin/env bash
# Crea un backup del database LifeCore e lo copia sul computer.
#
# Uso:
#   scripts/db-backup.sh
#
# Il file viene salvato in DBBackup/ (esclusa da Git) con un nome tipo
# LifeCoreDb_2026-10-20_1830_pc-mac.bak (data, ora e computer). Vengono conservati gli ultimi 10 backup.
#
# Se Google Drive per desktop è installato (o LIFECORE_CLOUD_DIR è impostata),
# una copia cifrata (.bak.enc) va anche nel cloud, in LifeCoreBackup/:
# vengono conservati gli ultimi 30. Vedi LifeCore/Docs/Database.md.

source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"

KEEP="${LIFECORE_BACKUP_KEEP:-10}"


check_container
load_password

timestamp="$(date +%Y-%m-%d_%H%M)"
# Il computer nel nome evita che due computer scrivano lo stesso file nel cloud
# (come CartelleBackup.NomeBackup nell'app): solo lettere, cifre e trattini.
computer="$(nome_computer | sed 's/[^A-Za-z0-9-]/-/g')"
file_name="${DATABASE}_${timestamp}_${computer}.bak"
container_file="$CONTAINER_BACKUP_DIR/$file_name"

mkdir -p "$BACKUP_DIR"
docker exec "$CONTAINER" mkdir -p "$CONTAINER_BACKUP_DIR"

impronta="$(impronta_json)"

info "Backup di $DATABASE in corso..."
sql "BACKUP DATABASE [$DATABASE]
     TO DISK = N'$container_file'
     WITH INIT, COMPRESSION, CHECKSUM;" > /dev/null

info "Verifica del backup..."
sql "RESTORE VERIFYONLY FROM DISK = N'$container_file' WITH CHECKSUM;" > /dev/null

fetch_backup "$file_name"
scrivi_manifest "$file_name" "script" "$impronta" "$BACKUP_DIR"

# Rimuove i backup più vecchi oltre il limite (con i loro manifest).
ls -1t "$BACKUP_DIR"/"${DATABASE}"_*.bak 2>/dev/null | grep -v '_pre-' | tail -n +"$((KEEP + 1))" | while read -r old; do
    rm -f "$old" "${old%.bak}.manifest.json"
done

ok "Backup completato: $BACKUP_DIR/$file_name ($(du -h "$BACKUP_DIR/$file_name" | cut -f1))"
echo "  Contenuto:"
print_counts "$DATABASE"

# Copia cifrata nel cloud.
cloud="$(cloud_dir)"

if [ -z "$cloud" ]; then
    info "Copia nel cloud saltata: Google Drive non trovato (vedi LifeCore/Docs/Database.md)."
else
    load_backup_password
    mkdir -p "$cloud"

    encrypted="$cloud/$file_name.enc"
    check="$(mktemp)"
    trap 'rm -f "$check" "$encrypted.partial"' EXIT

    info "Cifratura e copia nel cloud..."

    # Il file prende il nome definitivo solo dopo la verifica:
    # Drive non carica mai una copia a metà o illeggibile.
    encrypt_file "$BACKUP_DIR/$file_name" "$encrypted.partial"
    decrypt_file "$encrypted.partial" "$check"
    cmp -s "$BACKUP_DIR/$file_name" "$check" || fail "La copia cifrata non corrisponde al backup."
    mv "$encrypted.partial" "$encrypted"
    write_mac "$encrypted" || fail "Impossibile calcolare il MAC della copia cifrata."
    scrivi_manifest "$file_name" "script" "$impronta" "$cloud"

    ls -1t "$cloud"/"${DATABASE}"_*.bak.enc 2>/dev/null | tail -n +"$((CLOUD_KEEP + 1))" | while read -r old; do
        rm -f "$old" "$old.mac" "${old%.bak.enc}.manifest.json"
    done

    ok "Copia cifrata: $encrypted"
fi

scrivi_allineamento "backup" "$file_name" "$impronta"

echo
echo "  Per spostare i dati sull'altro computer: copia il file .bak nella sua cartella DBBackup/"
echo "  (oppure scarica dal Drive il .bak.enc) ed esegui lì: scripts/db-restore.sh <file>"
