using System.Diagnostics;
using System.Security.Cryptography;
using LifeCore.Features.GestioneDb.Services;

namespace LifeCoreTests.Features.GestioneDb;

public class CifraturaBackupTests : IDisposable
{
    private const string Password = "password-di-prova-123";

    private readonly string cartella = Directory.CreateTempSubdirectory("lifecore-cifratura").FullName;

    private string Percorso(string nome) => Path.Join(cartella, nome);

    private string FileDiProva()
    {
        var percorso = Percorso("backup.bak");
        File.WriteAllBytes(percorso, RandomNumberGenerator.GetBytes(100_000));
        return percorso;
    }

    public void Dispose() => Directory.Delete(cartella, recursive: true);

    /// <summary>
    /// Verifica che cifrando e decifrando si ottenga lo stesso file
    /// e che il file cifrato abbia l'intestazione di OpenSSL.
    /// </summary>
    [Fact]
    public async Task CifraEDecifra_RestituisceLoStessoFile()
    {
        var originale = FileDiProva();

        await CifraturaBackup.CifraAsync(originale, Percorso("backup.bak.enc"), Password, CancellationToken.None);
        await CifraturaBackup.DecifraAsync(Percorso("backup.bak.enc"), Percorso("decifrato.bak"), Password, CancellationToken.None);

        Assert.Equal(File.ReadAllBytes(originale), File.ReadAllBytes(Percorso("decifrato.bak")));
        Assert.Equal("Salted__"u8.ToArray(), File.ReadAllBytes(Percorso("backup.bak.enc"))[..8]);
        Assert.Equal(
            SHA256.HashData(File.ReadAllBytes(originale)),
            await CifraturaBackup.HashDecifratoAsync(Percorso("backup.bak.enc"), Password, CancellationToken.None));
    }

    /// <summary>
    /// Verifica che una password sbagliata o un file che non è un backup cifrato vengano rifiutati.
    /// </summary>
    [Fact]
    public async Task Decifra_PasswordSbagliataOFileNonCifrato_LanciaErrore()
    {
        var originale = FileDiProva();
        await CifraturaBackup.CifraAsync(originale, Percorso("backup.bak.enc"), Password, CancellationToken.None);

        // Con una chiave sbagliata il padding finale quasi sempre non è valido (eccezione);
        // circa una volta su 256 lo è per caso e si ottengono solo dati senza senso.
        var errore = await Record.ExceptionAsync(() =>
            CifraturaBackup.DecifraAsync(Percorso("backup.bak.enc"), Percorso("x.bak"), "sbagliata", CancellationToken.None));
        if (errore is null)
            Assert.NotEqual(File.ReadAllBytes(originale), File.ReadAllBytes(Percorso("x.bak")));
        else
            Assert.IsType<CryptographicException>(errore, exactMatch: false);

        await Assert.ThrowsAnyAsync<CryptographicException>(
            () => CifraturaBackup.DecifraAsync(originale, Percorso("x.bak"), Password, CancellationToken.None));
    }

    /// <summary>
    /// Verifica la compatibilità con gli script: un file cifrato dall'app si decifra con openssl
    /// e uno cifrato da openssl si decifra con l'app. Se openssl non è installato il test non fa nulla
    /// (in CI su Ubuntu c'è sempre).
    /// </summary>
    [Fact]
    public async Task CompatibileConOpenSsl_InEntrambeLeDirezioni()
    {
        if (!OpenSslDisponibile())
            return;

        var originale = FileDiProva();

        await CifraturaBackup.CifraAsync(originale, Percorso("app.enc"), Password, CancellationToken.None);
        OpenSsl("-d", Percorso("app.enc"), Percorso("da-openssl.bak"));
        Assert.Equal(File.ReadAllBytes(originale), File.ReadAllBytes(Percorso("da-openssl.bak")));

        OpenSsl("-salt", originale, Percorso("openssl.enc"));
        await CifraturaBackup.DecifraAsync(Percorso("openssl.enc"), Percorso("da-app.bak"), Password, CancellationToken.None);
        Assert.Equal(File.ReadAllBytes(originale), File.ReadAllBytes(Percorso("da-app.bak")));
    }

    /// <summary>
    /// Verifica il MAC (audit S-04): valido sul file appena scritto, non valido se il file cambia
    /// anche di un byte o se la password è un'altra, mancante se il .mac non c'è.
    /// </summary>
    [Fact]
    public async Task Mac_RiconosceFileIntegroAlteratoEMancante()
    {
        var cifrato = Percorso("backup.bak.enc");
        await CifraturaBackup.CifraAsync(FileDiProva(), cifrato, Password, CancellationToken.None);

        Assert.Equal(EsitoMac.Mancante, await CifraturaBackup.VerificaMacAsync(cifrato, Password, CancellationToken.None));

        await CifraturaBackup.ScriviMacAsync(cifrato, cifrato + CifraturaBackup.EstensioneMac, Password, CancellationToken.None);

        Assert.Equal(EsitoMac.Valido, await CifraturaBackup.VerificaMacAsync(cifrato, Password, CancellationToken.None));
        Assert.Equal(EsitoMac.NonValido, await CifraturaBackup.VerificaMacAsync(cifrato, "sbagliata", CancellationToken.None));

        var byte_ = File.ReadAllBytes(cifrato);
        byte_[1000] ^= 0x01;
        File.WriteAllBytes(cifrato, byte_);

        Assert.Equal(EsitoMac.NonValido, await CifraturaBackup.VerificaMacAsync(cifrato, Password, CancellationToken.None));

        File.WriteAllText(cifrato + CifraturaBackup.EstensioneMac, "non è un mac");
        Assert.Equal(EsitoMac.NonValido, await CifraturaBackup.VerificaMacAsync(cifrato, Password, CancellationToken.None));
    }

    /// <summary>
    /// Verifica che il MAC dell'app si ricalcoli con openssl come fa mac_of in scripts/_common.sh:
    /// chiave da "openssl enc … -S salt -P", HMAC con "openssl dgst -sha256 -hmac".
    /// </summary>
    [Fact]
    public async Task Mac_CompatibileConOpenSsl()
    {
        if (!OpenSslDisponibile())
            return;

        var cifrato = Percorso("backup.bak.enc");
        await CifraturaBackup.CifraAsync(FileDiProva(), cifrato, Password, CancellationToken.None);
        await CifraturaBackup.ScriviMacAsync(cifrato, cifrato + CifraturaBackup.EstensioneMac, Password, CancellationToken.None);

        var parti = File.ReadAllText(cifrato + CifraturaBackup.EstensioneMac).Split(' ', StringSplitOptions.TrimEntries);

        var chiave = Esegui("enc", "-aes-256-cbc", "-md", "sha256", "-pbkdf2", "-iter", "600000",
                "-pass", "env:LIFECORE_BACKUP_PASSWORD", "-S", parti[1], "-P")
            .Split('\n')
            .Single(riga => riga.StartsWith("key"))
            .Split('=')[1]
            .Trim()
            .ToUpperInvariant();

        var hmac = Esegui("dgst", "-sha256", "-hmac", chiave, cifrato).Trim().Split(' ')[^1];

        Assert.Equal(parti[2], hmac);
    }

    private static string Esegui(params string[] argomenti)
    {
        ProcessStartInfo info = new("openssl") { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argomento in argomenti)
            info.ArgumentList.Add(argomento);
        info.Environment["LIFECORE_BACKUP_PASSWORD"] = Password;

        using var processo = Process.Start(info)!;
        var output = processo.StandardOutput.ReadToEnd();
        processo.WaitForExit();

        Assert.True(processo.ExitCode == 0, processo.StandardError.ReadToEnd());
        return output;
    }

    /// <summary>
    /// Stessi parametri di encrypt_file/decrypt_file in scripts/_common.sh.
    /// </summary>
    private static void OpenSsl(string modo, string input, string output)
    {
        ProcessStartInfo info = new("openssl")
        {
            ArgumentList = { "enc", "-aes-256-cbc", "-md", "sha256", "-pbkdf2", "-iter", "600000", "-pass", "env:LIFECORE_BACKUP_PASSWORD", modo, "-in", input, "-out", output },
            RedirectStandardError = true
        };
        info.Environment["LIFECORE_BACKUP_PASSWORD"] = Password;

        using var processo = Process.Start(info)!;
        processo.WaitForExit();

        Assert.True(processo.ExitCode == 0, processo.StandardError.ReadToEnd());
    }

    private static bool OpenSslDisponibile()
    {
        try
        {
            using var processo = Process.Start(new ProcessStartInfo("openssl", "version") { RedirectStandardOutput = true })!;
            processo.WaitForExit();
            return processo.ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
