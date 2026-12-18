using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using LifeCoreUI.Models.Movimenti;
using Microsoft.AspNetCore.WebUtilities;

namespace LifeCoreUI.Services;

/// <summary>
/// Client HTTP per movimenti, saldo e categorie.
/// </summary>
/// <param name="api">Client per l'invio di richieste autenticate.</param>
public class MovimentoApiClient(AuthorizedApiClient api)
{
    /// <summary>
    /// Recupera una pagina di movimenti filtrati.
    /// </summary>
    public async Task<MovimentiPaginatiDto> GetPaginaAsync(
        FiltroMovimentiRequest filtri,
        CancellationToken ct = default)
    {
        var parametri = new Dictionary<string, string?>
        {
            ["Pagina"] = filtri.Pagina.ToString(CultureInfo.InvariantCulture),
            ["DimensionePagina"] = filtri.DimensionePagina.ToString(CultureInfo.InvariantCulture)
        };

        if (filtri.Tipo.HasValue)
            parametri["Tipo"] = filtri.Tipo.Value.ToString();

        if (filtri.CategoriaId.HasValue)
            parametri["CategoriaId"] = filtri.CategoriaId.Value.ToString(CultureInfo.InvariantCulture);

        if (filtri.Dal.HasValue)
            parametri["Dal"] = filtri.Dal.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        if (filtri.Al.HasValue)
            parametri["Al"] = filtri.Al.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        if (!string.IsNullOrWhiteSpace(filtri.Testo))
            parametri["Testo"] = filtri.Testo;

        if (filtri.ContoId.HasValue)
            parametri["ContoId"] = filtri.ContoId.Value.ToString(CultureInfo.InvariantCulture);

        var url = QueryHelpers.AddQueryString("api/movimenti", parametri);

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<MovimentiPaginatiDto>(cancellationToken: ct)
            ?? new MovimentiPaginatiDto([], 0, 0, 0, 0);
    }

    /// <summary>
    /// Recupera il saldo attuale del conto.
    /// </summary>
    public async Task<SaldoDto> GetSaldoAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/movimenti/saldo");
        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<SaldoDto>(cancellationToken: ct)
            ?? new SaldoDto([], 0);
    }

    /// <summary>
    /// Recupera tutte le categorie.
    /// </summary>
    public async Task<List<CategoriaDto>> GetCategorieAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/categorie");
        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<List<CategoriaDto>>(cancellationToken: ct)
            ?? [];
    }

    /// <summary>
    /// Crea un nuovo movimento.
    /// </summary>
    public Task<EsitoSalvataggio> CreaAsync(
        SalvaMovimentoRequest dati,
        CancellationToken ct = default)
    {
        return InviaAsync(HttpMethod.Post, "api/movimenti", dati, ct);
    }

    /// <summary>
    /// Modifica un movimento esistente.
    /// </summary>
    public Task<EsitoSalvataggio> ModificaAsync(
        int id,
        SalvaMovimentoRequest dati,
        CancellationToken ct = default)
    {
        return InviaAsync(HttpMethod.Put, $"api/movimenti/{id}", dati, ct);
    }

    /// <summary>
    /// Imposta il saldo iniziale del conto.
    /// </summary>
    /// <param name="data">Data del saldo: i movimenti precedenti del conto non contano.</param>
    public Task<EsitoSalvataggio> ImpostaSaldoInizialeAsync(
        decimal saldoIniziale,
        int contoId,
        DateOnly? data,
        CancellationToken ct = default)
    {
        return InviaAsync(
            HttpMethod.Put,
            "api/movimenti/saldo-iniziale",
            new { SaldoIniziale = saldoIniziale, ContoId = contoId, Data = data },
            ct);
    }

    /// <summary>
    /// Registra il profitto attuale del deposito ETF (anche negativo).
    /// </summary>
    public Task<EsitoSalvataggio> ImpostaProfittoAsync(
        decimal profitto,
        DateOnly data,
        CancellationToken ct = default)
    {
        return InviaAsync(
            HttpMethod.Put,
            "api/movimenti/profitto-deposito",
            new { Profitto = profitto, Data = data },
            ct);
    }

    /// <summary>
    /// Elimina un movimento.
    /// </summary>
    /// <returns><see langword="false"/> se il movimento non esiste più.</returns>
    public Task<bool> EliminaAsync(int id, CancellationToken ct = default)
    {
        return EsitoSenzaContenutoAsync(HttpMethod.Delete, $"api/movimenti/{id}", ct);
    }

    /// <summary>
    /// Recupera tutte le ricorrenze.
    /// </summary>
    public async Task<List<RicorrenzaDto>> GetRicorrenzeAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/ricorrenze");
        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<List<RicorrenzaDto>>(cancellationToken: ct)
            ?? [];
    }

    /// <summary>
    /// Crea una ricorrenza.
    /// </summary>
    public Task<EsitoSalvataggio> CreaRicorrenzaAsync(
        CreaRicorrenzaRequest dati,
        CancellationToken ct = default)
    {
        return InviaAsync(HttpMethod.Post, "api/ricorrenze", dati, ct, "La ricorrenza non esiste più.");
    }

    /// <summary>
    /// Modifica una ricorrenza (vale per le scadenze future).
    /// </summary>
    public Task<EsitoSalvataggio> ModificaRicorrenzaAsync(
        int id,
        ModificaRicorrenzaRequest dati,
        CancellationToken ct = default)
    {
        return InviaAsync(HttpMethod.Put, $"api/ricorrenze/{id}", dati, ct, "La ricorrenza non esiste più.");
    }

    /// <summary>
    /// Elimina una ricorrenza; i movimenti già registrati restano.
    /// </summary>
    /// <returns><see langword="false"/> se la ricorrenza non esiste più.</returns>
    public Task<bool> EliminaRicorrenzaAsync(int id, CancellationToken ct = default)
    {
        return EsitoSenzaContenutoAsync(HttpMethod.Delete, $"api/ricorrenze/{id}", ct);
    }

    /// <summary>
    /// Recupera le proposte da confermare.
    /// </summary>
    public async Task<List<MovimentoDaConfermareDto>> GetDaConfermareAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/ricorrenze/da-confermare");
        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<List<MovimentoDaConfermareDto>>(cancellationToken: ct)
            ?? [];
    }

    /// <summary>
    /// Conferma una proposta con l'importo indicato.
    /// </summary>
    public Task<EsitoSalvataggio> ConfermaAsync(
        int id,
        decimal importo,
        CancellationToken ct = default)
    {
        return InviaAsync(
            HttpMethod.Post,
            $"api/ricorrenze/da-confermare/{id}/conferma",
            new { Importo = importo },
            ct,
            "La proposta non esiste più.");
    }

    /// <summary>
    /// Salta una proposta.
    /// </summary>
    /// <returns><see langword="false"/> se la proposta non esiste più.</returns>
    public Task<bool> SaltaAsync(int id, CancellationToken ct = default)
    {
        return EsitoSenzaContenutoAsync(HttpMethod.Post, $"api/ricorrenze/da-confermare/{id}/salta", ct);
    }

    private async Task<bool> EsitoSenzaContenutoAsync(HttpMethod metodo, string url, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(metodo, url);
        using var response = await api.SendAsync(request, ct);

        return response.StatusCode switch
        {
            HttpStatusCode.NoContent => true,
            HttpStatusCode.NotFound => false,
            _ => throw new HttpRequestException(
                $"Risposta inattesa dall'API: {(int)response.StatusCode}")
        };
    }

    private async Task<EsitoSalvataggio> InviaAsync(
        HttpMethod metodo,
        string url,
        object dati,
        CancellationToken ct,
        string messaggioNonTrovato = "Il movimento non esiste più.")
    {
        using var message = new HttpRequestMessage(metodo, url)
        {
            Content = JsonContent.Create(dati)
        };

        using var response = await api.SendAsync(message, ct);

        if (response.IsSuccessStatusCode)
            return new EsitoSalvataggio(true);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return new EsitoSalvataggio(false, [messaggioNonTrovato]);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var problema = await response.Content
                .ReadFromJsonAsync<ProblemaValidazione>(cancellationToken: ct);

            return new EsitoSalvataggio(
                false,
                problema?.Errors?.SelectMany(e => e.Value).ToList()
                ?? ["I dati inseriti non sono validi."]);
        }

        throw new HttpRequestException(
            $"Risposta inattesa dall'API: {(int)response.StatusCode}");
    }

    /// <summary>
    /// Esito di un salvataggio, con gli eventuali messaggi di errore.
    /// </summary>
    public record EsitoSalvataggio(bool Successo, List<string>? Errori = null);

    private record ProblemaValidazione(Dictionary<string, string[]>? Errors);
}
