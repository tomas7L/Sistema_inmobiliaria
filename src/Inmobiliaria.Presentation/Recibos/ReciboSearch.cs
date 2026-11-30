using System.Globalization;

namespace Inmobiliaria.Presentation.Recibos;

/// <summary>How a screen reads a typed recibo number, and what it says when nothing has it (spec Requirement 13).</summary>
public static class ReciboSearch
{
    public const string TypeANumber = "Escriba el número de uno de los dos recibos.";

    /// <summary>The typed number matches none of the recent collections; Enter searches the older ones.</summary>
    public static string NotAmongRecent(string number) =>
        $"Entre los 50 más recientes no hay ningún recibo con el número {number}. Presione Enter para buscarlo entre los anteriores.";

    /// <summary>The typed name matches no tenant among the recent collections; older ones are found by number only.</summary>
    public static string NotAmongRecentByName(string name) =>
        $"Entre los 50 más recientes no hay ningún cobro de \"{name}\". Para uno anterior, búsquelo por número de recibo.";

    public static string NotFound(long number) => $"No hay ningún recibo con el número {number}.";

    /// <summary>Digits only; the reader itself returns nothing for a number the column cannot hold.</summary>
    public static bool TryParse(string? text, out long number) =>
        long.TryParse(text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out number);
}
