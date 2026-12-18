using System.Net;
using System.Net.Http.Json;
using LifeCore.Features.Auto.Commands;
using LifeCore.Features.Auto.Queries;
using static LifeCoreUI.Services.MovimentoApiClient;

namespace LifeCoreUI.Services;

/// <summary>
/// Client HTTP per veicoli, chilometraggio, interventi, controlli e oggetti a bordo.
/// Usa direttamente i comandi e i DTO dell'API: hanno la stessa forma del JSON.
/// </summary>
/// <param name="api">Client per l'invio di richieste autenticate.</param>
public class VeicoloApiClient(AuthorizedApiClient api)
{
    private const string Base = "api/veicoli";

    public async Task<List<VeicoloDto>> GetVeicoliAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Base);
        using var response = await api.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<VeicoloDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<DashboardVeicoloDto?> GetDashboardAsync(int id, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Base}/{id}/dashboard");
        using var response = await api.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DashboardVeicoloDto>(cancellationToken: ct);
    }

    public async Task<StatisticheVeicoloDto?> GetStatisticheAsync(int id, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Base}/{id}/statistiche");
        using var response = await api.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<StatisticheVeicoloDto>(cancellationToken: ct);
    }

    public Task<EsitoSalvataggio> SalvaVeicoloAsync(SalvaVeicoloCommand c, CancellationToken ct = default) =>
        c.Id is { } id ? InviaAsync(HttpMethod.Put, $"{Base}/{id}", c, ct) : InviaAsync(HttpMethod.Post, Base, c, ct);

    public Task<EsitoSalvataggio> EliminaVeicoloAsync(int id, CancellationToken ct = default) =>
        InviaAsync(HttpMethod.Delete, $"{Base}/{id}", null, ct);

    public Task<EsitoSalvataggio> AggiungiKmAsync(AggiungiLetturaKmCommand c, CancellationToken ct = default) =>
        InviaAsync(HttpMethod.Post, $"{Base}/{c.VeicoloId}/km", c, ct);

    public Task<EsitoSalvataggio> EliminaKmAsync(int id, CancellationToken ct = default) =>
        InviaAsync(HttpMethod.Delete, $"{Base}/km/{id}", null, ct);

    public Task<EsitoSalvataggio> SalvaInterventoAsync(SalvaInterventoCommand c, CancellationToken ct = default) =>
        c.Id is { } id
            ? InviaAsync(HttpMethod.Put, $"{Base}/{c.VeicoloId}/interventi/{id}", c, ct)
            : InviaAsync(HttpMethod.Post, $"{Base}/{c.VeicoloId}/interventi", c, ct);

    public Task<EsitoSalvataggio> EliminaInterventoAsync(int id, CancellationToken ct = default) =>
        InviaAsync(HttpMethod.Delete, $"{Base}/interventi/{id}", null, ct);

    public Task<EsitoSalvataggio> SalvaVoceAsync(SalvaVoceControlloCommand c, CancellationToken ct = default) =>
        c.Id is { } id
            ? InviaAsync(HttpMethod.Put, $"{Base}/{c.VeicoloId}/voci-controllo/{id}", c, ct)
            : InviaAsync(HttpMethod.Post, $"{Base}/{c.VeicoloId}/voci-controllo", c, ct);

    public Task<EsitoSalvataggio> EliminaVoceAsync(int id, CancellationToken ct = default) =>
        InviaAsync(HttpMethod.Delete, $"{Base}/voci-controllo/{id}", null, ct);

    public Task<EsitoSalvataggio> RegistraControlloAsync(RegistraControlloCommand c, CancellationToken ct = default) =>
        InviaAsync(HttpMethod.Post, $"{Base}/{c.VeicoloId}/controlli", c, ct);

    public Task<EsitoSalvataggio> EliminaControlloAsync(int id, CancellationToken ct = default) =>
        InviaAsync(HttpMethod.Delete, $"{Base}/controlli/{id}", null, ct);

    public Task<EsitoSalvataggio> SalvaOggettoAsync(SalvaOggettoCommand c, CancellationToken ct = default) =>
        c.Id is { } id
            ? InviaAsync(HttpMethod.Put, $"{Base}/{c.VeicoloId}/oggetti/{id}", c, ct)
            : InviaAsync(HttpMethod.Post, $"{Base}/{c.VeicoloId}/oggetti", c, ct);

    public Task<EsitoSalvataggio> EliminaOggettoAsync(int id, CancellationToken ct = default) =>
        InviaAsync(HttpMethod.Delete, $"{Base}/oggetti/{id}", null, ct);

    private async Task<EsitoSalvataggio> InviaAsync(HttpMethod metodo, string url, object? dati, CancellationToken ct)
    {
        using var message = new HttpRequestMessage(metodo, url);
        if (dati is not null)
            message.Content = JsonContent.Create(dati);

        using var response = await api.SendAsync(message, ct);

        if (response.IsSuccessStatusCode)
            return new EsitoSalvataggio(true);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return new EsitoSalvataggio(false, ["L'elemento non esiste più."]);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var problema = await response.Content.ReadFromJsonAsync<ProblemaValidazione>(cancellationToken: ct);
            return new EsitoSalvataggio(false,
                problema?.Errors?.SelectMany(e => e.Value).ToList() ?? ["I dati inseriti non sono validi."]);
        }

        throw new HttpRequestException($"Risposta inattesa dall'API: {(int)response.StatusCode}");
    }

    private record ProblemaValidazione(Dictionary<string, string[]>? Errors);
}
