#!/usr/bin/env bash
# Ripristina il database LifeCore da un file di backup.
#
# Uso:
#   scripts/db-restore.sh                 # usa il backup più recente in DBBackup/
#   scripts/db-restore.sh percorso/file.bak
#   scripts/db-restore.sh percorso/file.bak.enc   # copia cifrata scaricata dal cloud
#
# Una copia cifrata si ripristina solo se il suo file .mac (scaricato insieme) conferma che è integra.
# Per un backup precedente a dicembre 2026, senza .mac: LIFECORE_ACCETTA_SENZA_MAC=1 scripts/db-restore.sh …
#
# ATTENZIONE: il database attuale viene sostituito.
# Per sicurezza, prima del ripristino viene salvata una copia del database attuale
# in DBBackup/ con suffisso _pre-restore.

source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"

if [ $# -ge 1 ]; then
    source_file="$1"
else
    source_file="$(ls -1t "$BACKUP_DIR"/*.bak 2>/dev/null | grep -v '_pre-' | head -n 1 || true)"
    [ -n "$source_file" ] || fail "Nessun file .bak trovato in $BACKUP_DIR."
fi

[ -f "$source_file" ] || fail "File non trovato: $source_file"

check_container
load_password

container_file="$CONTAINER_BACKUP_DIR/restore_$(date +%s).bak"
decrypted=""

cleanup() {
    docker exec "$CONTAINER" rm -f "$container_file" > /dev/null 2>&1 || true
    [ -z "$decrypted" ] || rm -f "$decrypted"
}
trap cleanup EXIT

display_name="$(basename "$source_file")"

# Copia cifrata (.bak.enc): si decifra in un file temporaneo, eliminato alla fine.
case "$source_file" in
    *.enc)
        load_backup_password
        info "Verifica di integrità di $display_name..."
        mac_status=0
        verify_mac "$source_file" || mac_status=$?
        case "$mac_status" in
            0) ;;
            2)
                [ "${LIFECORE_ACCETTA_SENZA_MAC:-0}" = "1" ] \
                    || fail "$display_name.mac non trovato: integrità non verificabile. Per un backup precedente a dicembre 2026 rilancia con LIFECORE_ACCETTA_SENZA_MAC=1."
                info "Nessun .mac: ripristino senza verifica di integrità (LIFECORE_ACCETTA_SENZA_MAC=1)."
                ;;
            *) fail "Verifica di integrità di $display_name fallita: file modificato o password diversa." ;;
        esac
        decrypted="$(mktemp)"
        info "Decifratura di $display_name..."
        decrypt_file "$source_file" "$decrypted" 2>/dev/null \
            || fail "Impossibile decifrare $display_name: password sbagliata o file danneggiato."
        source_file="$decrypted"
        ;;
esac

docker exec "$CONTAINER" mkdir -p "$CONTAINER_BACKUP_DIR"
docker cp "$source_file" "$CONTAINER:$container_file" > /dev/null
docker exec -u root "$CONTAINER" chown mssql "$container_file"

info "Verifica del file $display_name..."
sql "RESTORE VERIFYONLY FROM DISK = N'$container_file';" > /dev/null

# Nomi logici dei file contenuti nel backup (dati e log).
file_list="$(sql "RESTORE FILELISTONLY FROM DISK = N'$container_file';")"
data_name="$(echo "$file_list" | awk -F'|' '$3 == "D" { print $1; exit }')"
log_name="$(echo "$file_list"  | awk -F'|' '$3 == "L" { print $1; exit }')"
[ -n "$data_name" ] && [ -n "$log_name" ] || fail "Impossibile leggere i file contenuti nel backup."

exists="$(sql "SELECT COUNT(*) FROM sys.databases WHERE name = N'$DATABASE';" | tr -d '[:space:]')"

echo
if [ "$exists" = "1" ]; then
    echo "  Database attuale ($DATABASE):"
    print_counts "$DATABASE"
    echo
fi
echo "  Verrà ripristinato: $display_name"
echo
printf "Il database '%s' verrà sostituito. Continuare? [s/N] " "$DATABASE"
read -r answer
case "$answer" in
    s|S|si|SI|sì) ;;
    *) fail "Ripristino annullato." ;;
esac

if [ "$exists" = "1" ]; then
    safety_file="${DATABASE}_$(date +%Y-%m-%d_%H%M)_pre-restore.bak"
    info "Copia di sicurezza del database attuale..."
    sql "BACKUP DATABASE [$DATABASE] TO DISK = N'$CONTAINER_BACKUP_DIR/$safety_file'
         WITH INIT, COMPRESSION, CHECKSUM;" > /dev/null
    mkdir -p "$BACKUP_DIR"
    fetch_backup "$safety_file"
    ok "Copia salvata in $BACKUP_DIR/$safety_file"

    # Chiude eventuali connessioni aperte (API in esecuzione).
    sql "ALTER DATABASE [$DATABASE] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;" > /dev/null
fi

info "Ripristino in corso..."
sql "RESTORE DATABASE [$DATABASE]
     FROM DISK = N'$container_file'
     WITH REPLACE, RECOVERY,
          MOVE N'$data_name' TO N'$CONTAINER_DATA_DIR/$DATABASE.mdf',
          MOVE N'$log_name'  TO N'$CONTAINER_DATA_DIR/${DATABASE}_log.ldf';
     ALTER DATABASE [$DATABASE] SET MULTI_USER;" > /dev/null

# Un backup fatto con una versione più vecchia del codice non ha le tabelle nuove: senza migrations
# l'impronta (che le legge) fallirebbe, e l'app cercherebbe tabelle che non ci sono.
migrations_ok=1
if dotnet ef --version > /dev/null 2>&1; then
    info "Applicazione delle migrations mancanti..."
    dotnet ef database update --project "$ROOT_DIR/LifeCore/LifeCore.csproj" > /dev/null 2>&1 || migrations_ok=0
else
    migrations_ok=0
fi

ok "Ripristino completato."
echo "  Contenuto:"
print_counts "$DATABASE"

if [ "$migrations_ok" = "1" ]; then
    # Da qui in poi questo computer è allineato con il backup ripristinato (vedi Gestione Database).
    scrivi_allineamento "ripristino" "$display_name" "$(impronta_json)"
else
    echo
    echo "  Migrations non applicate (dotnet-ef mancante o errore): le applica l'app al prossimo avvio."
    echo "  L'allineamento non è stato salvato: in Gestione Database lo stato sarà \"Da verificare\"."
fi
