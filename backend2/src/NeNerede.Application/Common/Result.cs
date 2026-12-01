namespace NeNerede.Application.Common;

/// <summary>
/// Hatanın türü. Api katmanı bunu HTTP koduna çevirir (ResultExtensions.ToProblem):
/// Validation 400, Unauthorized 401, Forbidden 403, NotFound 404, Conflict 409, Locked 423.
/// </summary>
public enum ErrorKind
{
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    Locked
}

/// <summary>
/// Beklenen bir hata. Code sabittir (örn. 'shop_not_found'), mobil uygulama bunu kendi dilinde çevirir.
/// Message insan içindir (Türkçe). Kind HTTP koduna dönüşür.
/// </summary>
public sealed record Error(string Code, string Message, ErrorKind Kind);

/// <summary>
/// 'Ya değer ya hata' taşıyan kutu. Beklenen durumlar (e-posta zaten kayıtlı, dükkan bulunamadı)
/// istisna fırlatmak yerine buradan döner: if (result.IsSuccess) ... else result.Error.
/// Başarısız bir sonucun Value'suna bakmak programlama hatasıdır ve istisna fırlatır.
/// </summary>
public sealed class Result<T>
{
    private readonly T? _value;

    private Result(T? value, Error? error)
    {
        _value = value;
        Error = error;
    }

    /// <summary>
    /// Hata yoksa true.
    /// </summary>
    public bool IsSuccess => Error is null;

    public Error? Error { get; }

    /// <summary>
    /// Başarılıysa değer. Başarısız sonuçta okunursa InvalidOperationException (önce IsSuccess'e bak).
    /// </summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("A failed result has no value.");

    /// <summary>
    /// Başarılı sonuç üretir.
    /// </summary>
    public static Result<T> Success(T value) => new(value, null);

    /// <summary>
    /// Başarısız sonuç üretir.
    /// </summary>
    public static Result<T> Failure(Error error) => new(default, error);

    /// <summary>
    /// Bir metot 'return new Error(...)' yazınca otomatik Result&lt;T>.Failure'a dönüşür, kodu kısaltır.
    /// </summary>
    public static implicit operator Result<T>(Error error) => Failure(error);

    /// <summary>
    /// Bir metot 'return değer;' yazınca otomatik Result&lt;T>.Success'a dönüşür.
    /// </summary>
    public static implicit operator Result<T>(T value) => Success(value);
}
