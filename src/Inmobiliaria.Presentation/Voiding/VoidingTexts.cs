namespace Inmobiliaria.Presentation.Voiding;

/// <summary>The voiding screen's fixed operator texts.</summary>
public static class VoidingTexts
{
    public const string Done = "Cobro anulado.";

    /// <summary>The review's first line: the payment, reversed.</summary>
    public static string PaymentReversed(DateOnly period) =>
        "Corrección: reversa el cobro del período " + Common.Formats.Period(period);

    /// <summary>The review's second line, when the payment carried recargo: that recargo, reversed.</summary>
    public const string RecargoReversed = "Corrección: reversa el recargo cobrado con ese cobro";

    /// <summary>Before the reason is written: anyone may void a payment this young.</summary>
    public static string AnyUserNote =>
        $"Este cobro tiene {Domain.Collection.CollectionRules.VoidingFreeWindowDays} días o menos: puede anularlo cualquier usuario.";

    /// <summary>Before the reason is written: past the free window, only an Admin may, and this user is one.</summary>
    public static string AdminOnlyNote =>
        $"Este cobro tiene más de {Domain.Collection.CollectionRules.VoidingFreeWindowDays} días: solo puede anularlo un Administrador.";

    /// <summary>The voiding was recorded but the pair could not be read back to show it annulled.</summary>
    public const string DoneButNotShown =
        "Cobro anulado. No se pudo mostrar el recibo actualizado: búsquelo otra vez para verlo anulado. No vuelva a anularlo.";
}
