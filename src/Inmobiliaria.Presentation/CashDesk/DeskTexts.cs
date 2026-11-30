using Inmobiliaria.Domain.Collection;
using Inmobiliaria.Presentation.Common;
using Inmobiliaria.Presentation.Shell;

namespace Inmobiliaria.Presentation.CashDesk;

/// <summary>
/// The cash desk's fixed operator texts. The ledger figure and the recibo totals carry different names on
/// purpose (spec Requirement 8, Decision 25): the handed amount is compared with the first, never the second.
/// </summary>
public static class DeskTexts
{
    public const string LedgerFigureLabel = "Saldo del período";

    /// <summary>Under the summary's title: what confirming does, and that it prints nothing (12.3d).</summary>
    public const string SummaryNote =
        "Al confirmar se registra el cobro y se emiten los dos recibos. No se imprime nada automáticamente.";

    public const string LocatarioTotalLabel = "Total del recibo locatario";

    public const string PropietarioTotalLabel = "Total del recibo propietario";

    public const string HandedAmountLabel =
        "Importe entregado por el inquilino (se compara con el saldo del período: alquiler, cuota, recargo y diferencia de ajuste)";

    public const string ZeroAdministrationRate =
        "El contrato cobra 0% de honorarios de administración. Verifique que sea correcto antes de cobrar.";

    /// <summary>The pending-adjustment check could not run; the payment is not blocked, but the operator is told.</summary>
    public const string AdjustmentCheckFailed =
        "No se pudo verificar si el contrato tiene un ajuste de alquiler pendiente. Revíselo antes de cobrar.";

    /// <summary>The payment was recorded but its recibos could not be read back: say both, and where to look.</summary>
    public static string RecibosNotShown(long locatarioNumber, long propietarioNumber) =>
        $"El cobro quedó registrado (recibos N° {locatarioNumber} y {propietarioNumber}), pero no se pudieron " +
        $"mostrar los recibos. Búsquelos en \"{NavigationTitles.RecentCollections}\". No vuelva a cobrar.";

    /// <summary>The handed amount equals the period's balance (the canvas's chip beside "Continuar al resumen").</summary>
    public const string AmountMatches = "Coincide con el saldo del período";

    public const string AmountDoesNotMatch = "No coincide con el saldo del período";

    /// <summary>After "La cuenta cambió": the amount against the balance the fresh preview found.</summary>
    public static string AmountDoesNotMatchNewBalance(decimal ledgerFigure) =>
        $"No coincide con el nuevo saldo ({Formats.Money(ledgerFigure)})";

    public const string InvalidPeriod = "El período no es válido: escríbalo como mes y año, por ejemplo 11/2026.";

    public const string InvalidReceivedOn =
        "La fecha de cobro no es válida: escríbala como día, mes y año, por ejemplo 05/11/2026.";

    /// <summary>Under the received date: what empty means, and how far back it may go (the domain's own bound).</summary>
    public static string ReceivedOnHint =>
        $"Vacío: se toma el día de hoy. Se puede poner una fecha de hasta {CollectionRules.BackDateBoundDays} días atrás.";

    /// <summary>"N cuentas encontradas" over the search results.</summary>
    public static string AccountsFound(int count) => count == 1 ? "1 cuenta encontrada" : $"{count} cuentas encontradas";

    /// <summary>
    /// The avatar's two letters: the first tenant's first name, then surname ("Fernández, Lucía" is "LF"), as the canvas draws
    /// them. A name with no comma (a company) takes its first two words. Tenants are separated by ";".
    /// </summary>
    public static string Initials(string tenants)
    {
        var first = (tenants ?? string.Empty).Split(';')[0].Trim();
        if (first.Length == 0)
        {
            return string.Empty;
        }

        var comma = first.IndexOf(',');
        var words = comma >= 0
            ? new[] { first[(comma + 1)..].Trim(), first[..comma].Trim() }
            : first.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(words.Where(w => w.Length > 0).Take(2).Select(w => char.ToUpper(w[0], Formats.Agency)));
    }

    public static string Warning(CollectionWarning warning) => warning switch
    {
        CollectionWarning.ZeroAdministrationRate => ZeroAdministrationRate,
        _ => throw new ArgumentOutOfRangeException(nameof(warning), warning, "A warning without operator text."),
    };
}
