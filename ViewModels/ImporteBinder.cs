using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ChachaWilka.ViewModels;

public sealed partial class ImporteBinder : IModelBinder
{
    [GeneratedRegex(@"\A[0-9]{1,12}(?:[.,][0-9]{1,2})?\z")]
    private static partial Regex Formato();

    public Task BindModelAsync(ModelBindingContext contexto)
    {
        var valor = contexto.ValueProvider.GetValue(contexto.ModelName);
        if (valor == ValueProviderResult.None)
            return Task.CompletedTask;

        contexto.ModelState.SetModelValue(contexto.ModelName, valor);
        var texto = valor.FirstValue?.Trim();
        if (valor.Length == 1 && texto is not null && Formato().IsMatch(texto) &&
            decimal.TryParse(texto.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var importe))
        {
            contexto.Result = ModelBindingResult.Success(importe);
        }
        else
        {
            contexto.ModelState.TryAddModelError(contexto.ModelName, "Ingresa un importe con hasta dos decimales y sin separadores de miles.");
        }
        return Task.CompletedTask;
    }
}
