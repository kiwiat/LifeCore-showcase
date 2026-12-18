using System.Net;
using System.Net.Http.Json;
using LifeCoreUI.Models.Fatture;
using LifeCoreUI.Models.FattureLuce;
using Microsoft.AspNetCore.WebUtilities;

namespace LifeCoreUI.Services;

/// <summary>
/// Esito dell'operazione di pagamento di una fattura.
/// </summary>
public enum PagaEsito
{
    /// <summary>La fattura è stata segnata come pagata.</summary>
    Pagata,

    /// <summary>La fattura risultava già pagata.</summary>
    GiaPagata,

    /// <summary>La fattura richiesta non è stata trovata.</summary>
    NonTrovata
}

/// <summary>
/// Client HTTP per la gestione delle fatture tramite API.
/// </summary>
/// <param name="api">Client per l'invio di richieste autenticate.</param>
public class FatturaApiClient(AuthorizedApiClient api)
{
    /// <summary>
    /// Recupera le fatture applicando filtri e ordinamento.
    /// </summary>
    public async Task<List<FatturaDto>> GetTutteAsync(
        FiltroFattureRequest? filtri = null,
        CancellationToken ct = default)
    {
        var parametri = new Dictionary<string, string?>();

        if (filtri is not null)
        {
            if (filtri.Tipo.HasValue)
                parametri["Tipo"] = filtri.Tipo.Value.ToString();

            if (filtri.Pagata.HasValue)
                parametri["Pagata"] = filtri.Pagata.Value.ToString();

            if (!string.IsNullOrWhiteSpace(filtri.MeseRiferimento))
                parametri["MeseRiferimento"] = filtri.MeseRiferimento;

            parametri["OrdinaPer"] = filtri.OrdinaPer.ToString();
            parametri["Direzione"] = filtri.Direzione.ToString();
        }

        var url = parametri.Count > 0
            ? QueryHelpers.AddQueryString("api/fatture", parametri)
            : "api/fatture";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<List<FatturaDto>>(cancellationToken: ct)
            ?? [];
    }

    /// <summary>
    /// Segna una fattura come pagata.
    /// </summary>
    public async Task<PagaEsito> PagaAsync(
        int id,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post, $"api/fatture/{id}/paga");

        using var response = await api.SendAsync(request, ct);

        return response.StatusCode switch
        {
            HttpStatusCode.NoContent => PagaEsito.Pagata,
            HttpStatusCode.Conflict => PagaEsito.GiaPagata,
            HttpStatusCode.NotFound => PagaEsito.NonTrovata,
            _ => throw new HttpRequestException(
                $"Risposta inattesa dall'API: {(int)response.StatusCode}")
        };
    }

    /// <summary>
    /// Crea una nuova fattura.
    /// </summary>
    public async Task<EsitoCreazione> CreaAsync(
        CreaFatturaRequest request,
        CancellationToken ct = default)
    {
        using var message = new HttpRequestMessage(
            HttpMethod.Post, "api/fatture")
        {
            Content = JsonContent.Create(request)
        };

        using var response = await api.SendAsync(message, ct);

        if (response.IsSuccessStatusCode)
            return new EsitoCreazione(true);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var problema = await response.Content
                .ReadFromJsonAsync<ProblemaValidazione>(
                    cancellationToken: ct);

            return new EsitoCreazione(false, problema?.Errors);
        }

        throw new HttpRequestException(
            $"Risposta inattesa dall'API: {(int)response.StatusCode}");
    }

    /// <summary>
    /// Elimina una fattura.
    /// </summary>
    public async Task<bool> EliminaAsync(
        int id,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Delete, $"api/fatture/{id}");

        using var response = await api.SendAsync(request, ct);

        return response.StatusCode switch
        {
            HttpStatusCode.NoContent => true,
            HttpStatusCode.NotFound => false,
            _ => throw new HttpRequestException(
                $"Risposta inattesa dall'API: {(int)response.StatusCode}")
        };
    }

    /// <summary>
    /// Modifica una fattura esistente.
    /// </summary>
    public async Task<bool> ModificaAsync(
        int id,
        ModificaFatturaRequest request,
        CancellationToken ct = default)
    {
        using var message = new HttpRequestMessage(
            HttpMethod.Put, $"api/fatture/{id}")
        {
            Content = JsonContent.Create(request)
        };

        using var response = await api.SendAsync(message, ct);

        return response.StatusCode switch
        {
            HttpStatusCode.NoContent => true,
            HttpStatusCode.NotFound => false,
            _ => throw new HttpRequestException(
                $"Risposta inattesa dall'API: {(int)response.StatusCode}")
        };
    }

    /// <summary>
    /// Rappresenta l'esito della creazione di una fattura.
    /// </summary>
    public record EsitoCreazione(
        bool Successo,
        Dictionary<string, string[]>? Errori = null);

    /// <summary>
    /// Rappresenta la risposta degli errori di validazione dell'API.
    /// </summary>
    private record ProblemaValidazione(
        Dictionary<string, string[]>? Errors);
}