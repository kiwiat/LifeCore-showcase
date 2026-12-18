#!/usr/bin/env bash
# Pubblica la porta di SQL Server solo su 127.0.0.1 (audit S-01).
#
# Uso:
#   scripts/sql-solo-localhost.sh
#
# Un container creato con "-p 1433:1433" accetta connessioni da tutta la rete (Wi-Fi, VPN).
# La porta di un container non si cambia: lo script lo ricrea con la stessa immagine, le stesse
# variabili MSSQL_*, gli stessi volumi e la stessa policy di riavvio, cambiando solo la porta.
# I dati stanno nel volume, quindi non si perdono.
#
# Il container vecchio non viene cancellato subito: è rinominato <nome>-prima-di-s01 e fermato.
# Se qualcosa non va: docker rm -f <nome> && docker rename <nome>-prima-di-s01 <nome> && docker start <nome>
# Quando il nuovo funziona: docker rm <nome>-prima-di-s01

source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"

check_container

old="$CONTAINER-prima-di-s01"

bindings="$(docker inspect --format '{{json .HostConfig.PortBindings}}' "$CONTAINER")"
case "$bindings" in
    *'"HostIp":"127.0.0.1"'*)
        if ! echo "$bindings" | grep -q '"HostIp":""'; then
            ok "La porta di '$CONTAINER' è già solo su 127.0.0.1: niente da fare."
            exit 0
        fi
        ;;
esac

if docker inspect "$old" > /dev/null 2>&1; then
    fail "Esiste già il container '$old': controllalo ed eliminalo prima di rilanciare."
fi

image="$(docker inspect --format '{{.Config.Image}}' "$CONTAINER")"
restart="$(docker inspect --format '{{.HostConfig.RestartPolicy.Name}}' "$CONTAINER")"

# Variabili ACCEPT_EULA e MSSQL_* (password compresa): passano da docker inspect a docker run
# senza essere stampate.
env_args=()
while IFS= read -r line; do
    [ -n "$line" ] && env_args+=(-e "$line")
done < <(docker inspect --format '{{range .Config.Env}}{{println .}}{{end}}' "$CONTAINER" | grep -E '^(ACCEPT_EULA|MSSQL_)=?' || true)

# Volumi e cartelle montate, come sono.
mount_args=()
while IFS='|' read -r type name source destination; do
    case "$type" in
        volume) mount_args+=(-v "$name:$destination") ;;
        bind)   mount_args+=(-v "$source:$destination") ;;
    esac
done < <(docker inspect --format '{{range .Mounts}}{{.Type}}|{{.Name}}|{{.Source}}|{{.Destination}}{{println}}{{end}}' "$CONTAINER")

echo
echo "  Container:  $CONTAINER"
echo "  Immagine:   $image"
echo "  Porta ora:  $(docker port "$CONTAINER" 1433/tcp | tr '\n' ' ')"
echo "  Porta dopo: 127.0.0.1:1433"
echo "  Montaggi:   ${mount_args[*]}"
echo "  Riavvio:    ${restart:-no}"
echo
echo "  API e UI vanno fermate prima (dashboard di Aspire o Rider)."
printf "Ricreare il container? [s/N] "
read -r answer
case "$answer" in
    s|S|si|SI|sì) ;;
    *) fail "Operazione annullata." ;;
esac

info "Arresto e rinomina del container attuale in '$old'..."
docker stop "$CONTAINER" > /dev/null
docker rename "$CONTAINER" "$old"
docker update --restart no "$old" > /dev/null

info "Creazione del nuovo container..."
docker run -d \
    --name "$CONTAINER" \
    --restart "${restart:-unless-stopped}" \
    "${env_args[@]}" \
    -p 127.0.0.1:1433:1433 \
    "${mount_args[@]}" \
    "$image" > /dev/null

info "Attesa di SQL Server..."
load_password
for _ in $(seq 1 30); do
    if sql "SELECT 1;" > /dev/null 2>&1; then
        ok "SQL Server risponde su 127.0.0.1:1433."
        echo
        echo "  Porta: $(docker port "$CONTAINER" 1433/tcp | tr '\n' ' ')"
        echo "  Contenuto:"
        print_counts "$DATABASE"
        echo
        echo "  Se API e UI funzionano, elimina il vecchio container: docker rm $old"
        exit 0
    fi
    sleep 2
done

fail "SQL Server non risponde. Per tornare indietro: docker rm -f $CONTAINER && docker rename $old $CONTAINER && docker start $CONTAINER"
