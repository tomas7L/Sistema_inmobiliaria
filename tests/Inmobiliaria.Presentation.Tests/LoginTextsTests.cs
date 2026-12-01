using Inmobiliaria.Presentation.Login;

namespace Inmobiliaria.Presentation.Tests;

/// <summary>
/// The login and change-password windows redrawn to the designer's canvas ("Login" and "CambiarClave", 2026-12-01): what
/// their buttons say in each state, and the canvas's own words.
/// </summary>
public class LoginTextsTests
{
    [Fact]
    public void TheLoginButton_ReadsIngresar_VerificandoWhileChecking_AndTheTimeLeftDuringAWait()
    {
        Assert.Equal("Ingresar", LoginTexts.LoginButton(isBusy: false, waitLeft: null));
        Assert.Equal("Verificando…", LoginTexts.LoginButton(isBusy: true, waitLeft: null));
        Assert.Equal("Espere 2:30", LoginTexts.LoginButton(isBusy: false, waitLeft: TimeSpan.FromSeconds(150)));
        Assert.Equal("Espere 0:01", LoginTexts.LoginButton(isBusy: true, waitLeft: TimeSpan.FromMilliseconds(300)));
    }

    [Fact]
    public void TheChangeButton_ReadsCambiarContrasena_AndCambiandoWhileSaving()
    {
        Assert.Equal("Cambiar contraseña", LoginTexts.ChangeButton(isBusy: false));
        Assert.Equal("Cambiando…", LoginTexts.ChangeButton(isBusy: true));
    }

    [Fact]
    public void TheWindowsSayWhatTheCanvasSays()
    {
        Assert.Equal("Gestión de alquileres", LoginTexts.AppName);
        Assert.Equal("Bienvenido", LoginTexts.Welcome);
        Assert.Equal("Ingrese con su usuario para empezar a trabajar.", LoginTexts.Prompt);
        Assert.Equal("Cambiar contraseña", LoginTexts.ChangeTitle);
        Assert.Equal("Su contraseña es provisoria. Para entrar, elija una nueva.", LoginTexts.ChangeProvisional);
        Assert.Equal("Si cancela, vuelve al inicio de sesión: sin cambiar la contraseña no se entra.", LoginTexts.ChangeCancelNote);
    }
}
