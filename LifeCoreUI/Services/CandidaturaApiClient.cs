using System.Net;
using System.Net.Http.Json;
using LifeCore.Domain.Entities;
using LifeCore.Features.Candidature.Commands;
using LifeCore.Features.Candidature.Queries;
using LifeCoreUI.Models.Candidature;

namespace LifeCoreUI.Services;

/// <summary>
/// Client HTTP per le candidature e il loro diario.
/// </summary>
/// <param name="api">Client per l'invio di richieste autenticate.</param>
public class CandidaturaApiClient(AuthorizedApiClient api)
{
    /// <summary>
    /// Elenco delle candidature; con <paramref name="testo"/> cerca anche in note, annuncio e diario.
    /// </summary>
    public async Task<List<CandidaturaDto>> GetTutteAsync(
        string? testo = null,
        CancellationToken ct = default)
    {
        var url = string.IsNullOrWhiteSpace(testo)
            ? "api/candidature"
            : $"api/candidature?testo={Uri.EscapeDataString(testo.Trim())}";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<List<CandidaturaDto>>(cancellationToken: ct)
            ?? [];
    }

    /// <summary>
    /// Scheda di una candidatura con annuncio e diario; <see langword="null"/> se non esiste.
    /// </summary>
    public async Task<CandidaturaDettaglioDto?> GetAsync(
        int id,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/candidature/{id}");
        using var response = await api.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<CandidaturaDettaglioDto>(cancellationToken: ct);
    }

    /// <summary>
    /// Crea una candidatura; restituisce il suo identificativo.
    /// </summary>
    public Task<EsitoSalvataggio> CreaAsync(
        CandidaturaRequest request,
        CancellationToken ct = default)
    {
        return InviaAsync(HttpMethod.Post, "api/candidature", request, ct);
    }

    /// <summary>
    /// Modifica una candidatura; se cambia lo stato, l'API lo registra nel diario.
    /// </summary>
    public Task<EsitoSalvataggio> ModificaAsync(
        CandidaturaRequest request,
        CancellationToken ct = default)
    {
        return InviaAsync(HttpMethod.Put, $"api/candidature/{request.Id}", request, ct);
    }

    public async Task<bool> EliminaAsync(
        int id,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"api/candidature/{id}");
        using var response = await api.SendAsync(request, ct);

        return response.StatusCode switch
        {
            HttpStatusCode.NoContent => true,
            HttpStatusCode.NotFound => false,
            _ => throw new HttpRequestException($"Risposta inattesa dall'API: {(int)response.StatusCode}")
        };
    }

    /// <summary>
    /// Aggiunge una voce al diario.
    /// </summary>
    public Task<EsitoSalvataggio> AggiungiEventoAsync(
        int candidaturaId,
        DateTime data,
        TipoEventoCandidatura tipo,
        string? persona,
        string testo,
        CancellationToken ct = default)
    {
        return InviaAsync(
            HttpMethod.Post,
            $"api/candidature/{candidaturaId}/eventi",
            new { CandidaturaId = candidaturaId, Data = data, Tipo = tipo, Persona = persona, Testo = testo },
            ct);
    }

    public async Task<bool> EliminaEventoAsync(
        int eventoId,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"api/candidature/eventi/{eventoId}");
        using var response = await api.SendAsync(request, ct);

        return response.StatusCode switch
        {
            HttpStatusCode.NoContent => true,
            HttpStatusCode.NotFound => false,
            _ => throw new HttpRequestException($"Risposta inattesa dall'API: {(int)response.StatusCode}")
        };
    }

    /// <summary>
    /// Aggiunge una cosa da chiarire.
    /// </summary>
    public Task<EsitoSalvataggio> AggiungiDomandaAsync(int candidaturaId, string testo, CancellationToken ct = default)
    {
        return InviaAsync(
            HttpMethod.Post,
            $"api/candidature/{candidaturaId}/domande",
            new { CandidaturaId = candidaturaId, Testo = testo },
            ct);
    }

    /// <summary>
    /// Segna una domanda come chiarita o di nuovo aperta, con la risposta.
    /// </summary>
    public Task<EsitoSalvataggio> AggiornaDomandaAsync(int domandaId, bool chiarita, string? risposta, CancellationToken ct = default)
    {
        return InviaAsync(
            HttpMethod.Put,
            $"api/candidature/domande/{domandaId}",
            new { Id = domandaId, Chiarita = chiarita, Risposta = risposta },
            ct);
    }

    public async Task<bool> EliminaDomandaAsync(int domandaId, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"api/candidature/domande/{domandaId}");
        using var response = await api.SendAsync(request, ct);

        return response.StatusCode switch
        {
            HttpStatusCode.NoContent => true,
            HttpStatusCode.NotFound => false,
            _ => throw new HttpRequestException($"Risposta inattesa dall'API: {(int)response.StatusCode}")
        };
    }

    /// <summary>
    /// Le tue regole per la ricerca di lavoro.
    /// </summary>
    public async Task<string> GetRegoleAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/candidature/regole");
        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<RegoleCandidatureDto>(cancellationToken: ct))?.Testo ?? "";
    }

    public Task<EsitoSalvataggio> SalvaRegoleAsync(string testo, CancellationToken ct = default)
    {
        return InviaAsync(HttpMethod.Put, "api/candidature/regole", new { Testo = testo }, ct);
    }

    private async Task<EsitoSalvataggio> InviaAsync(
        HttpMethod metodo,
        string url,
        object corpo,
        CancellationToken ct)
    {
        using var message = new HttpRequestMessage(metodo, url)
        {
            Content = JsonContent.Create(corpo)
        };

        using var response = await api.SendAsync(message, ct);

        if (response.IsSuccessStatusCode)
            return new EsitoSalvataggio(true);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return new EsitoSalvataggio(false, ["La candidatura non esiste più."]);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var problema = await response.Content.ReadFromJsonAsync<ProblemaValidazione>(cancellationToken: ct);

            return new EsitoSalvataggio(false,
                problema?.Errors?.SelectMany(e => e.Value).ToList() ?? ["I dati inseriti non sono validi."]);
        }

        throw new HttpRequestException($"Risposta inattesa dall'API: {(int)response.StatusCode}");
    }

    /// <summary>
    /// Esito di un salvataggio verso l'API.
    /// </summary>
    /// <param name="Errori">Messaggi da mostrare, se il salvataggio non è riuscito.</param>
    public record EsitoSalvataggio(bool Successo, List<string>? Errori = null);

    private record ProblemaValidazione(Dictionary<string, string[]>? Errors);
}
