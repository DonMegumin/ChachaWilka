using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace ChachaWilka.Models;

public static partial class ValidacionTienda
{
    public const string Correo = @"[A-Za-z0-9_%+'-]+(?:\.[A-Za-z0-9_%+'-]+)*@(?:[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z]{2,63}";
    public const string ErrorCorreo = "Ingresa un correo con un dominio válido, como nombre@ejemplo.com.";
    public const string ErrorPersona = "Escribe un nombre con letras. Puedes usar espacios, puntos, apóstrofos y guiones.";
    public const string ErrorCatalogo = "Usa letras, números, espacios o signos habituales como guiones y paréntesis.";
    public const string ErrorTelefono = "Usa entre 7 y 15 dígitos. Puedes empezar con + para el código de país.";

    [GeneratedRegex(@"\A\p{L}[\p{L}\p{M} .'’\-–]*\z")]
    private static partial Regex Persona();
    [GeneratedRegex(@"\A[\p{L}\p{M}0-9 ().,&'’\-–]+\z")]
    private static partial Regex Catalogo();
    [GeneratedRegex("""\A[\p{L}\p{M}0-9 \r\n.,;:!?¿¡"'“”’()/\-–—#°ºª%+&@]+\z""")]
    private static partial Regex Redaccion();
    [GeneratedRegex(@"\A\+?[0-9]{7,15}\z")]
    private static partial Regex NumeroTelefono();

    public static bool EsNombrePersona(string valor) => TieneLetras(valor) && Persona().IsMatch(valor);
    public static bool EsNombreCatalogo(string valor) => TieneLetras(valor) && Catalogo().IsMatch(valor);
    public static bool EsTexto(string? valor, int maximo, int minimo = 2) =>
        valor?.Trim() is { } texto && texto.Length >= minimo && texto.Length <= maximo &&
        TieneLetras(texto) && Redaccion().IsMatch(texto);
    public static bool EsTelefono(string valor) => NumeroTelefono().IsMatch(valor) && TieneCifrasDistintas(valor.TrimStart('+'));
    public static bool TieneCifrasDistintas(string valor) => valor.Length > 1 && valor.Any(cifra => cifra != valor[0]);

    private static bool TieneLetras(string valor) => valor.Where(char.IsLetter).Take(2).Count() == 2;
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class NombrePersonaAttribute : ValidationAttribute
{
    public NombrePersonaAttribute() : base(ValidacionTienda.ErrorPersona) { }
    public override bool IsValid(object? value) =>
        value is not string texto || string.IsNullOrWhiteSpace(texto) || ValidacionTienda.EsNombrePersona(texto.Trim());
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class NombreCatalogoAttribute : ValidationAttribute
{
    public NombreCatalogoAttribute() : base(ValidacionTienda.ErrorCatalogo) { }
    public override bool IsValid(object? value) =>
        value is not string texto || string.IsNullOrWhiteSpace(texto) || ValidacionTienda.EsNombreCatalogo(texto.Trim());
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class TextoTiendaAttribute(int maximo, int minimo = 2) : ValidationAttribute("Escribe un texto válido con letras y signos de puntuación habituales.")
{
    public override bool IsValid(object? value) =>
        value is not string texto || string.IsNullOrWhiteSpace(texto) || ValidacionTienda.EsTexto(texto, maximo, minimo);
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class TelefonoTiendaAttribute : ValidationAttribute
{
    public TelefonoTiendaAttribute() : base(ValidacionTienda.ErrorTelefono) { }
    public override bool IsValid(object? value) =>
        value is not string texto || string.IsNullOrWhiteSpace(texto) || ValidacionTienda.EsTelefono(texto.Trim());
}
