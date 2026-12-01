namespace Inmobiliaria.Presentation.Login;

/// <summary>
/// What the login window says. The first three are the texts the window always showed; the wait texts are Mateo's,
/// approved by Tomás on 2026-11-13 (limite-de-intentos-de-login, design §5). The length of the wait is written from
/// <see cref="LoginGate.Wait"/>, so changing that constant changes the texts too.
/// </summary>
public static class LoginTexts
{
    public const string Rejected = "Usuario o contraseña incorrectos.";

    public const string NotProvisioned = "Esta cuenta no puede iniciar sesión. Consulte al administrador.";

    public const string NoVerdict =
        "No se pudo conectar con el sistema. Revise la conexión a internet e intente de nuevo. Si sigue igual, avise al administrador.";

    /// <summary>The window's footer (12.3d).</summary>
    public const string HelpFooter = "¿Problemas para entrar? Consulte al administrador.";

    public const string WaitTitle = "Demasiados intentos fallidos";

    public static readonly string TooManyFailures =
        $"Hubo demasiados intentos fallidos. Espere {Clock(LoginGate.Wait)} antes de volver a intentar. Si intenta antes, la espera se alarga.";

    public static readonly string Blocked =
        $"Hubo demasiados intentos fallidos y el ingreso quedó en pausa. Espere {Clock(LoginGate.Wait)} antes de volver a intentar. Si intenta antes, la espera se alarga.";

    /// <summary>The button's text during a wait, for example "Espere 2:30" or "Espere 0:01".</summary>
    public static string Countdown(TimeSpan left) => $"Espere {Clock(left)}";

    // The canvas's "Login" and "CambiarClave" (redrawn 2026-12-01).

    /// <summary>Under the logo, on both windows.</summary>
    public const string AppName = "Gestión de alquileres";

    public const string Welcome = "Bienvenido";

    public const string Prompt = "Ingrese con su usuario para empezar a trabajar.";

    public const string ChangeTitle = "Cambiar contraseña";

    /// <summary>Why the change is asked for: only the forced change, after a provisional password, opens this window.</summary>
    public const string ChangeProvisional = "Su contraseña es provisoria. Para entrar, elija una nueva.";

    public const string ChangeCancelNote = "Si cancela, vuelve al inicio de sesión: sin cambiar la contraseña no se entra.";

    /// <summary>"Ingresar"; "Verificando…" while the login is checked; during a wait, the time left, which wins.</summary>
    public static string LoginButton(bool isBusy, TimeSpan? waitLeft) =>
        waitLeft is { } left ? Countdown(left)
        : isBusy ? "Verificando…"
        : "Ingresar";

    /// <summary>"Cambiar contraseña", or "Cambiando…" while the new one is saved.</summary>
    public static string ChangeButton(bool isBusy) => isBusy ? "Cambiando…" : ChangeTitle;

    /// <summary>Minutes and seconds, rounding a part second up, so the last second still reads 0:01.</summary>
    private static string Clock(TimeSpan time)
    {
        var seconds = (int)Math.Ceiling(Math.Max(0, time.TotalSeconds));
        return $"{seconds / 60}:{seconds % 60:00}";
    }
}
