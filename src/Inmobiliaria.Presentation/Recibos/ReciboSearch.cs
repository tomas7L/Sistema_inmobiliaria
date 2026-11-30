using System.Globalization;

namespace Inmobiliaria.Presentation.Recibos;

/// <summary>How a screen reads a typed recibo number, and what it says when nothing has it (spec Requirement 13).</summary>
public static class ReciboSearch
{
    public const string TypeANumber = "Escriba el número de uno de los dos recibos.";

    /// <summary>The fewest letters, folded, a tenant search needs, as the account search (busqueda-de-cobros-por-inquilino Decision 11).</summary>
    public const int MinimumNameLength = 2;

    public const string TypeTwoLetters = "Escriba al menos dos letras del nombre del inquilino.";

    /// <summary>The recent list's footer while it shows the newest collections.</summary>
    public const string RecentFooter = "Se muestran los 50 más recientes. Los anteriores se encuentran con Enter, por número o por inquilino.";

    /// <summary>The list's title while it shows a tenant search's results.</summary>
    public static string ResultsFor(string name) => $"Cobros de \"{name}\"";

    /// <summary>More payments matched than the list shows.</summary>
    public static string OnlyNewestFor(string name) =>
        $"Se muestran los 50 cobros más recientes de \"{name}\". Escriba más del nombre para acotar.";

    /// <summary>No payment in the history was printed for the name.</summary>
    public static string NoPaymentFor(string name) => $"No hay ningún cobro de \"{name}\".";

    /// <summary>The typed number matches none of the recent collections; Enter searches the older ones.</summary>
    public static string NotAmongRecent(string number) =>
        $"Entre los 50 más recientes no hay ningún recibo con el número {number}. Presione Enter para buscarlo entre los anteriores.";

    /// <summary>The typed name matches no tenant among the recent collections; Enter searches every payment.</summary>
    public static string NotAmongRecentByName(string name) =>
        $"Entre los 50 más recientes no hay ningún cobro de \"{name}\". Presione Enter para buscarlo entre todos los cobros.";

    public static string NotFound(long number) => $"No hay ningún recibo con el número {number}.";

    /// <summary>Digits only; the reader itself returns nothing for a number the column cannot hold.</summary>
    public static bool TryParse(string? text, out long number) =>
        long.TryParse(text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out number);
}
