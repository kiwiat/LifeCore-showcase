using System.Security.Cryptography;
using System.Text;

namespace LifeCore.Features.GestioneDb.Services;

/// <summary>
/// Cifratura dei backup compatibile con gli script (openssl enc -aes-256-cbc -md sha256 -pbkdf2 -iter 600000):
/// un file cifrato dall'app si decifra con gli script e viceversa.
/// </summary>
/// <remarks>
/// Formato OpenSSL: "Salted__" + 8 byte di salt + dati AES-256-CBC (padding PKCS7).
/// Chiave (32 byte) e IV (16 byte) derivano dalla password con PBKDF2-SHA256.
/// <para>
/// Integrità (encrypt-then-MAC, audit S-04): accanto a ogni file cifrato c'è un <c>.mac</c> di una riga,
/// <c>v1 &lt;salt&gt; &lt;hmac&gt;</c>. La chiave del MAC è la chiave AES che openssl deriva dalla password
/// con un salt diverso (8 byte casuali), scritta in esadecimale maiuscolo e usata come testo:
/// così lo script la ricava con <c>openssl enc … -S salt -P</c> e verifica con <c>openssl dgst -sha256 -hmac</c>.
/// L'HMAC-SHA256 copre tutto il file cifrato, intestazione compresa.
/// </para>
/// </remarks>
public static class CifraturaBackup
{
    private const int Iterazioni = 600_000;
    private static readonly byte[] Intestazione = "Salted__"u8.ToArray();

    /// <summary>
    /// Cifra <paramref name="origine"/> in <paramref name="destinazione"/>.
    /// </summary>
    public static async Task CifraAsync(string origine, string destinazione, string password, CancellationToken ct)
    {
        var salt = RandomNumberGenerator.GetBytes(8);
        using var aes = CreaAes(password, salt);

        await using var output = File.Create(destinazione);
        await output.WriteAsync(Intestazione, ct);
        await output.WriteAsync(salt, ct);

        await using var cifrato = new CryptoStream(output, aes.CreateEncryptor(), CryptoStreamMode.Write);
        await using var input = File.OpenRead(origine);
        await input.CopyToAsync(cifrato, ct);
    }

    /// <summary>
    /// Decifra <paramref name="origine"/> in <paramref name="destinazione"/>.
    /// </summary>
    /// <exception cref="CryptographicException">Password sbagliata o file danneggiato.</exception>
    public static async Task DecifraAsync(string origine, string destinazione, string password, CancellationToken ct)
    {
        await using var input = File.OpenRead(origine);
        using var aes = await LeggiIntestazioneAsync(input, password, ct);

        await using var output = File.Create(destinazione);
        await using var decifrato = new CryptoStream(input, aes.CreateDecryptor(), CryptoStreamMode.Read);
        await decifrato.CopyToAsync(output, ct);
    }

    /// <summary>
    /// Impronta SHA-256 del contenuto decifrato, senza scriverlo su disco:
    /// serve a verificare che una copia cifrata corrisponda all'originale.
    /// </summary>
    public static async Task<byte[]> HashDecifratoAsync(string cifrato, string password, CancellationToken ct)
    {
        await using var input = File.OpenRead(cifrato);
        using var aes = await LeggiIntestazioneAsync(input, password, ct);
        await using var decifrato = new CryptoStream(input, aes.CreateDecryptor(), CryptoStreamMode.Read);

        return await SHA256.HashDataAsync(decifrato, ct);
    }

    /// <summary>
    /// Estensione del file con il MAC, aggiunta al nome del file cifrato.
    /// </summary>
    public const string EstensioneMac = ".mac";

    private const string VersioneMac = "v1";

    /// <summary>
    /// Calcola il MAC di <paramref name="cifrato"/> e lo scrive in <paramref name="destinazioneMac"/>.
    /// </summary>
    public static async Task ScriviMacAsync(string cifrato, string destinazioneMac, string password, CancellationToken ct)
    {
        var salt = RandomNumberGenerator.GetBytes(8);
        var mac = await CalcolaMacAsync(cifrato, password, salt, ct);

        await File.WriteAllTextAsync(
            destinazioneMac,
            $"{VersioneMac} {Convert.ToHexString(salt)} {Convert.ToHexStringLower(mac)}\n",
            ct);
    }

    /// <summary>
    /// Verifica il MAC di un file cifrato, se c'è.
    /// </summary>
    public static async Task<EsitoMac> VerificaMacAsync(string cifrato, string password, CancellationToken ct)
    {
        var percorsoMac = cifrato + EstensioneMac;

        if (!File.Exists(percorsoMac))
            return EsitoMac.Mancante;

        var parti = (await File.ReadAllTextAsync(percorsoMac, ct))
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parti.Length != 3 || parti[0] != VersioneMac)
            return EsitoMac.NonValido;

        byte[] salt, atteso;

        try
        {
            salt = Convert.FromHexString(parti[1]);
            atteso = Convert.FromHexString(parti[2]);
        }
        catch (FormatException)
        {
            return EsitoMac.NonValido;
        }

        if (salt.Length != 8)
            return EsitoMac.NonValido;

        var calcolato = await CalcolaMacAsync(cifrato, password, salt, ct);

        return CryptographicOperations.FixedTimeEquals(calcolato, atteso)
            ? EsitoMac.Valido
            : EsitoMac.NonValido;
    }

    private static async Task<byte[]> CalcolaMacAsync(string cifrato, string password, byte[] salt, CancellationToken ct)
    {
        var chiave = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password), salt, Iterazioni, HashAlgorithmName.SHA256, 32);

        // Come openssl -P: chiave in esadecimale maiuscolo, usata come stringa da openssl dgst -hmac.
        var chiaveTesto = Encoding.ASCII.GetBytes(Convert.ToHexString(chiave));

        await using var input = File.OpenRead(cifrato);
        return await HMACSHA256.HashDataAsync(chiaveTesto, input, ct);
    }

    private static async Task<Aes> LeggiIntestazioneAsync(Stream input, string password, CancellationToken ct)
    {
        var intestazione = new byte[16];
        await input.ReadExactlyAsync(intestazione, ct);

        if (!intestazione.AsSpan(0, 8).SequenceEqual(Intestazione))
            throw new CryptographicException("Il file non è un backup cifrato di LifeCore.");

        return CreaAes(password, intestazione[8..]);
    }

    private static Aes CreaAes(string password, byte[] salt)
    {
        var chiaveEIv = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password), salt, Iterazioni, HashAlgorithmName.SHA256, 48);

        var aes = Aes.Create();
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = chiaveEIv[..32];
        aes.IV = chiaveEIv[32..];

        return aes;
    }
}

/// <summary>
/// Esito della verifica del MAC di un backup cifrato.
/// </summary>
public enum EsitoMac
{
    /// <summary>Il file è integro e cifrato con questa password.</summary>
    Valido,

    /// <summary>Il file .mac non c'è (backup precedente a dicembre 2026).</summary>
    Mancante,

    /// <summary>Il file è stato modificato, il .mac è illeggibile o la password è un'altra.</summary>
    NonValido
}
