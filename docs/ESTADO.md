# Estado del proyecto

_Última actualización: 2026-12-02, con #186 a #193 mergeados y los defectos conocidos resueltos sin commitear_

> Este archivo **apunta**, no resume. El estado real de una implementación vive en
> `openspec/changes/<change>/tasks.md`, y el porqué de cada decisión vive en Engram.
> Si este archivo y `tasks.md` se contradicen, **gana `tasks.md`**.

## En qué estamos

**No hay changes abiertos.** Esta sesión se archivaron `notificaciones` y `gestion-de-alquileres`
(`openspec/changes/archive/2026-12-01-*`), y se mergearon fuera de OpenSpec, como pantallas sueltas: "Guardar cambios" apagado
sin cambios (#187), el login y el cambio de contraseña al lienzo (#189, #190) y el modo oscuro por PC (#191). Engram
`decisions/login-redraw`, `decisions/dark-mode-per-pc`, `decisions/save-disabled-until-dirty`.

## Próximos pasos

1. **"Limpiar" en la Caja, paso 1:** mergeado en #192. Engram `decisions/caja-limpiar`.
2. **Índices queda como está (02/12):** no hay prueba pendiente. Su mamá calcula el ajuste a mano con la calculadora de Clarín; el
   sistema hace la misma cuenta por detrás. Las dos mejoras (qué contratos usa cada índice, traer el valor desde Ajustes) no se
   pidieron.
3. **Guía de uso de Ajustes e Índices para el personal:** ofrecida, no pedida todavía.
4. **Reunión con Nicolás:** `lectura-reunion-nicolas.md` (raíz, local), preguntas N1 a N22 abiertas.
5. **Panorama de lo que falta:** Engram `plan/remaining-work-panorama`. `carga-inicial` espera el Excel; `liquidacion-al-dueno` no
   tiene requisitos; `contract-documents` tiene spec pero no código de subida a Supabase Storage.
6. **Facturación electrónica con ARCA: proyecto aparte, pago, después de la carga inicial** (dicho a Nicolás en la reunión).
   Hoy él factura a mano en el portal de ARCA. Qué implica y quién factura según el contador:
   `openspec/domain/respuestas-del-dueno.md` §10 y Engram `discovery/arca-invoicing-and-pricing`. Antes de diseñar, el contador.
7. **Antes de instalar en la inmobiliaria:** la lista de puesta en marcha de abajo. El ícono del `.exe` entró en #193.

## Pendientes / bloqueos

- **Nunca compilar con `--no-incremental`:** copia el `appsettings.json` del repo (producción) sobre el compilado de PRUEBA. Engram
  `lessons/no-incremental-overwrites-appsettings`.
- **El `appsettings.json` compilado apunta a la base de PRUEBA** (`chygrzoqmcqpncogeiuz`, `aws-1-sa-east-1`), solo en
  `src/Inmobiliaria.Desktop/bin/Release/net10.0-windows/appsettings.json` (ignorado por git). Lo que trae el repo es producción.
  Antes de **cada** apertura: `grep -oE "chygrzoqmcqpncogeiuz|bwiqgfhokolndygqkchp"` sobre el compilado; si sale
  `bwiqgfhokolndygqkchp`, no abrir.
- **La app se abre con `Start-Process` de PowerShell, aparte**, y la abre siempre el asistente. Si un build de Desktop falla con
  MSB3021/MSB3027, la app está abierta: cerrarla (`taskkill //IM Inmobiliaria.Desktop.exe`, sin `/F`).
- **La Data API sigue apagada en producción y en prueba, y así se queda.**
- **En producción el único usuario es `nicolas`.** Antes de entregar, restablecer su contraseña desde Usuarios para que elija la suya.
- **La contraseña de aplicación de Gmail de la prueba** (credencial `SistemaInmobiliaria/Gmail` en esta PC): Tomás la revoca cuando
  ya no la necesite.
- **Producción no tiene backups** (plan gratis de Supabase). Pro (USD 25/mes) recomendado con convicción fuerte. Engram
  `decisions/notificaciones-c-and-pro`.
- **Pasar el proyecto de producción a una cuenta de Supabase a nombre de Nicolás, antes de cargar datos reales**, con Volkode
  invitado como miembro (recomendado el 02/12, en lugar de una organización de Volkode). Se le propone en la reunión
  (`lectura-reunion-nicolas.md`, Supabase Pro). No transferir nada antes.
- **Al instalar, todas las PC se actualizan juntas**, y conviene borrar `%LOCALAPPDATA%\SistemaInmobiliaria\logs` en la PC de la
  inmobiliaria (puede tener contraseñas de antes de #81). El tema de cada PC vive en `%LOCALAPPDATA%\SistemaInmobiliaria\tema.txt`.
- **`carga-inicial` tiene que rechazar saldos iniciales negativos** (`archive/2026-12-01-gestion-de-alquileres/tasks.md`, 5.11).
- **El lienzo de Mateo** es `https://claude.ai/artifact/WDjHN85XeYCXCTxx6pv1UU`: `list` con `scope: files`, después `read` con
  `paths` de `project/<Nombre>.dc.html`; estilos en `project/caja.css` (paletas `.t-light` y `.t-dark` en sus dos primeras líneas).
  Engram `reference/mateo-canvas`.
- **`C:\Users\buffa\Downloads\Del Lago Alquileres-PantallasPrueba.html` tiene datos reales:** nunca publicarlo ni commitearlo.
- **Producción** es `bwiqgfhokolndygqkchp`, `aws-0-sa-east-1`.
- **Base de prueba:** Admin `tomas`; Empleados `muñoz` y `muñoz20`, desactivados (`muñoz20` se usó el 01/12 para probar el cambio
  de contraseña obligatorio y se volvió a desactivar). "Prueba, Maria": cobro 24306/24307 (07/2026) vigente, honorarios 7 %, aviso
  de diciembre enviado el 01/12. Cancelados: "Sosa, Ana" (San Martín 345) y "Vera, Marta" (Belgrano 613). Recargo de PRUEBA 2 %
  diario.
- **Defectos conocidos (02/12), sin commitear, esperando a Tomás:** la espera del login ya no usa el reloj de Windows
  (`LoginGate.cs`, tiempo transcurrido); el comentario falso de `RentAdjustment.Confirm` corregido. La "conexión caída entre el
  login y la ventana principal" **no se puede dar** hoy: ese camino no toca la base (`SessionServicesTests` lo prueba) y el
  cambio de contraseña obligatorio atrapa toda falla. Engram `bug/login-wait-wall-clock`.
- **`.atl/skill-registry.md` aparece modificado solo por los finales de línea:** descartarlo, nunca commitearlo así.
- **Tomás:** imprimir un recibo en papel en PRUEBA para ver que el "$" entra. La impresora no la toma su PC nueva (drivers).
- **`engram doctor`** marca dos avisos de sincronización con la nube, que nunca se configuró.

## Precondiciones del próximo paso

| | |
|---|---|
| **Docker** | Sí para cualquier cambio que toque `Inmobiliaria.Infrastructure`; no para pantallas (Presentation y Desktop) |
| **Supabase** | **PRUEBA** despausada solo si el próximo paso se prueba en vivo. Producción no se toca |
| **Límite diario** | Tomás pasa el porcentaje al arrancar |

## Para retomar

```bash
# La segunda inspección
git fetch --all && git status --porcelain
git rev-list --left-right --count HEAD...origin/develop
git diff --stat HEAD origin/develop

# La suite completa, con Docker PRENDIDO (nunca --no-incremental)
dotnet build Inmobiliaria.sln --configuration Release
dotnet test Inmobiliaria.Core.slnf --configuration Release

# El modelo de EF sigue coincidiendo con la última migración
dotnet ef migrations has-pending-model-changes -p src/Inmobiliaria.Infrastructure -s src/Inmobiliaria.Infrastructure
```

Esperado en `develop` (#193): **Domain 868 y Presentation 926 pasados, 0 fallas, 0 omitidos**, build sin advertencias. Infrastructure
se corrió completa con Docker el 2026-12-01 sobre #187 (965 pasados, 7 m 32 s); #188 a #191 no la tocan. El modelo en sintonía con
`20261113165451_RevokeSupabaseApiRoles`.

**Leer la salida por el contador de errores o el código de salida, nunca por un patrón.** En esta máquina dotnet responde en
español ("Superado", "Con error", "Omitido").

### Archivos clave para abrir primero

| Para qué | Dónde |
|---|---|
| Cómo trabajamos | `CLAUDE.md` (raíz) |
| La Caja, paso 1 (la búsqueda y "Limpiar") | `src/Inmobiliaria.Presentation/CashDesk/AccountPickerViewModel.cs`, `src/Inmobiliaria.Desktop/Views/CashDeskView.xaml` |
| Lecciones de pantallas (22) | `memory/wpf-screen-lessons.md` |
| El tema | `src/Inmobiliaria.Desktop/Themes/` (`Palette.Light`, `Palette.Dark`, `Controls`), `ThemeSwitcher.cs`, `WindowFrame.cs` |
| Cómo se archiva un change | `openspec/changes/archive/2026-12-01-gestion-de-alquileres/archive-report.md` |
| Reglas vivas | `openspec/specs/` (14 capabilities, más `tenant-notices`) |
| Lo que dijo el dueño | `openspec/domain/respuestas-del-dueno.md` |

### Herramientas

gentle-ai **5.1.0**, engram **3.7.1**, Docker 29.9.3 con `postgres:17.6`, `gh` 2.102.0 logueado como `tomas7L`. En la herramienta
Bash, las ediciones de C# y XAML van con scripts de Python (los heredocs se rompen con los apóstrofes); un comentario XML no puede
contener `--`. La revisión de gentle-ai se hace en un clon temporal con un commit "candidate" que tiene solo el código y los tests
(`--base-ref HEAD~1 --committed-only`); el permiso se le pregunta a Tomás cada vez.
