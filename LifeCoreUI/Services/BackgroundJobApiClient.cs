using System.Net;
using System.Net.Http.Json;
using LifeCore.BackgroundJobs;
using LifeCore.BackgroundJobs.DTOs;
using LifeCoreUI.Models.BackgroundJobs;

namespace LifeCoreUI.Services;

/// <summary>
/// Client HTTP per la gestione dei background job tramite API.
/// </summary>
/// <param name="api">
/// Client per l'invio di richieste autenticate.
/// </param>
public class BackgroundJobApiClient(AuthorizedApiClient api)
{
    /// <summary>
    /// Recupera le metriche aggregate di un background job.
    /// </summary>
    public async Task<BackgroundJobMetricsDto?> GetMetricsAsync(
        string jobId,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/background-jobs/{jobId}/metrics");

        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<BackgroundJobMetricsDto>(
                cancellationToken: ct);
    }

    /// <summary>
    /// Recupera tutti i background job registrati.
    /// </summary>
    public async Task<List<BackgroundJobStateDto>> GetAllAsync(
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "api/background-jobs");

        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<List<BackgroundJobStateDto>>(
                cancellationToken: ct)
            ?? [];
    }

    /// <summary>
    /// Recupera lo storico delle esecuzioni di un background job.
    /// </summary>
    public async Task<List<BackgroundJobExecutionDto>> GetExecutionsAsync(
        string jobId,
        int limit = 50,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/background-jobs/{jobId}/executions?limit={limit}");

        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<List<BackgroundJobExecutionDto>>(
                cancellationToken: ct)
            ?? [];
    }

    /// <summary>
    /// Abilita l'esecuzione automatica di un background job.
    /// </summary>
    public async Task StartAsync(
        string jobId,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/background-jobs/{jobId}/start");

        using var response = await api.SendAsync(request, ct);

        EnsureSuccess(response);
    }

    /// <summary>
    /// Disabilita l'esecuzione automatica di un background job.
    /// </summary>
    public async Task StopAsync(
        string jobId,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/background-jobs/{jobId}/stop");

        using var response = await api.SendAsync(request, ct);

        EnsureSuccess(response);
    }

    /// <summary>
    /// Avvia immediatamente un background job.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Generata quando il job è già in esecuzione.
    /// </exception>
    public async Task RunAsync(
        string jobId,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/background-jobs/{jobId}/run");

        using var response = await api.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            throw new InvalidOperationException(
                "Il background job è già in esecuzione.");
        }

        EnsureSuccess(response);
    }

    /// <summary>
    /// Verifica che la risposta HTTP abbia avuto esito positivo.
    /// </summary>
    private static void EnsureSuccess(
        HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;

        throw new HttpRequestException(
            $"Risposta inattesa dall'API: {(int)response.StatusCode}");
    }
}