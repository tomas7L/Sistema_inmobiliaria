# Estado del proyecto

_Última actualización: 2026-12-02 (cierre), con #196 y #197 mergeados_

> Este archivo **apunta**, no resume. El estado real de una implementación vive en
> `openspec/changes/<change>/tasks.md`, y el porqué de cada decisión vive en Engram.
> Si este archivo y `tasks.md` se contradicen, **gana `tasks.md`**.

## En qué estamos

**No hay changes abiertos.** Lo que se puede construir sin Nicolás está hecho. Lo que falta depende de la reunión con él.
Esta sesión entraron, como cambios sueltos: el selector de mes en los campos de período (#196) y el centrado de sus flechas (#197).
Se sumaron las preguntas N23 a N26 a `lectura-reunion-nicolas.md` y se armó la carpeta de la app para instalar la prueba con pendrive.
Engram `decisions/month-picker`, `decisions/cash-desk-credit-debit-balance`, `decisions/trial-install-package`.

## Próximos pasos

1. **Tomás habla con un profesor sobre cuánto cobrar.** Si lo pide, armarle un resumen de una página para el profesor: qué hace el
   sistema, cuánto trabajo llevó y qué falta. Base: la sección "Precio del sistema" (parte D) de `lectura-reunion-nicolas.md`.
2. **Mandar el WhatsApp para coordinar la reunión.** Tomás lo quiere corto, solo día y horario, sin contar lo hecho ni pedir el Excel
   ni el logo. Texto en Engram `decisions/trial-install-package`.
3. **Reunión con Nicolás:** se muestra desde la PC de Tomás. Todo lo que hay que hablar está en `lectura-reunion-nicolas.md` (raíz,
   local, no va al repo): Excel, prioridades, logo, avisos, datos (N1 a N22), **C3 saldo a favor y deudor (N23 a N25)**, **C4 índices
   propios (N26)**, precio, Supabase Pro y de quién es la cuenta, D3 contratos escaneados y E facturación con ARCA.
4. **Al final de la reunión, instalar la prueba en sus PC con pendrive** (convicción alta). Una semana apuntando a **PRUEBA**, con
   datos inventados y la guía impresa. Producción recién con Pro, la cuenta a nombre de Nicolás y la carga inicial.
5. **Después de la reunión:** pasar sus respuestas a `openspec/domain/respuestas-del-dueno.md` y decidir el próximo change
   (`carga-inicial`, contratos escaneados, `liquidacion-al-dueno`, o saldo a favor y deudor si dice que sí). Panorama: Engram
   `plan/remaining-work-panorama`.

## Pendientes / bloqueos

- **La carpeta para el pendrive** es `C:\Users\buffa\Downloads\SistemaInmobiliaria-PRUEBA` (158 MB, de `develop` en #197,
  autocontenida: no pide .NET). Si el código cambia antes de la reunión, **regenerarla**; el procedimiento está en Engram
  `decisions/trial-install-package`. `dotnet publish` copia el `appsettings.json` del repo, que apunta a **producción**: siempre
  reemplazarlo y pasar el `grep` de abajo antes de copiarla. En cada PC: copiar a `C:\SistemaInmobiliaria`, acceso directo, y
  "Más información → Ejecutar de todas formas" (no está firmada). Antes de ir: **un usuario por persona** en Usuarios de PRUEBA.
- **Nada de saldo a favor, saldo deudor ni índices propios antes del sí de Nicolás.** El saldo deudor contradice su "solo pagos
  totales" (`respuestas-del-dueno.md` §6). Engram `decisions/cash-desk-credit-debit-balance`.
- **Depósito en garantía y Reserva** (los tiene su sistema viejo) no están en ninguna spec ni en las preguntas. Tomás no decidió si
  se suman como N27.
- **Contratos escaneados (`openspec/specs/contract-documents/spec.md`) no se construyen antes del sí de Nicolás.** Supabase Storage
  no encaja: pide Supabase Auth o una llave de servidor; lo probable es guardar el archivo en la base. Hay que cambiar la spec antes
  de programar. Engram `discovery/contract-documents-storage-auth`.
- **ARCA: proyecto aparte y pago, después de la carga inicial, y antes de diseñar, el contador.** Sección E de
  `lectura-reunion-nicolas.md`; `openspec/domain/respuestas-del-dueno.md` §10.
- **Pasar el proyecto de producción a una cuenta de Supabase a nombre de Nicolás, antes de cargar datos reales**, con Volkode
  invitado como miembro. No transferir nada antes de la reunión. Engram `decisions/supabase-ownership`.
- **Producción no tiene backups** (plan gratis) y se pausa después de una semana sin uso. Pro recomendado con convicción fuerte.
- **La guía de uso** es `docs/guia-de-uso.md`. El PDF (`C:\Users\buffa\Downloads\Guia de uso - Sistema de alquileres.pdf`) no va al
  repo: si la guía cambia, regenerarlo (HTML propio + `msedge --headless --print-to-pdf`; no hay librería de Markdown en Python).
  No menciona todavía el selector de mes.
- **Nunca compilar con `--no-incremental`:** copia el `appsettings.json` del repo (producción) sobre el compilado de PRUEBA. Engram
  `lessons/no-incremental-overwrites-appsettings`.
- **El `appsettings.json` compilado apunta a la base de PRUEBA** (`chygrzoqmcqpncogeiuz`, `aws-1-sa-east-1`), solo en
  `src/Inmobiliaria.Desktop/bin/Release/net10.0-windows/appsettings.json` (ignorado por git). Lo que trae el repo es producción; los
  dos difieren solo en `Supabase/Host` y `Supabase/ProjectRef`. Antes de **cada** apertura:
  `grep -oE "chygrzoqmcqpncogeiuz|bwiqgfhokolndygqkchp"` sobre el compilado; si sale `bwiqgfhokolndygqkchp`, no abrir.
- **La app se abre con `Start-Process` de PowerShell, aparte**, y la abre siempre el asistente. Si un build de Desktop falla con
  MSB3021/MSB3027, la app está abierta: cerrarla (`taskkill //IM Inmobiliaria.Desktop.exe`, sin `/F`). Si Tomás la está mostrando,
  compilar con `-o` a una carpeta temporal para comprobar que compila sin cerrarla.
- **La Data API sigue apagada en producción y en prueba, y así se queda.**
- **Producción** es `bwiqgfhokolndygqkchp`, `aws-0-sa-east-1`, confirmada el 02/12 en `20261113165451_RevokeSupabaseApiRoles`. El
  único usuario es `nicolas`: antes de entregar, restablecer su contraseña desde Usuarios.
- **Al instalar, todas las PC se actualizan juntas**, y conviene borrar `%LOCALAPPDATA%\SistemaInmobiliaria\logs` en la PC de la
  inmobiliaria (puede tener contraseñas de antes de #81). El tema de cada PC vive en `%LOCALAPPDATA%\SistemaInmobiliaria\tema.txt`.
- **`carga-inicial` tiene que rechazar saldos iniciales negativos** (`archive/2026-12-01-gestion-de-alquileres/tasks.md`, 5.11).
- **La contraseña de aplicación de Gmail de la prueba** (credencial `SistemaInmobiliaria/Gmail` en esta PC): Tomás la revoca cuando
  ya no la necesite. En las PC de la inmobiliaria no está configurada: desde ahí no salen avisos.
- **Tomás:** imprimir un recibo en papel para ver que el "$" entra; se puede hacer en la PC de la inmobiliaria durante la prueba.
- **Base de prueba:** Admin `tomas`; Empleados `muñoz` y `muñoz20`, desactivados. "Prueba, Maria": cobro 24306/24307 (07/2026)
  vigente, honorarios 7 %, aviso de diciembre enviado el 01/12. Cancelados: "Sosa, Ana" (San Martín 345) y "Vera, Marta"
  (Belgrano 613). Recargo 2 % diario (el real de Nicolás).
- **El lienzo de Mateo** es `https://claude.ai/artifact/WDjHN85XeYCXCTxx6pv1UU`. Engram `reference/mateo-canvas`.
- **`C:\Users\buffa\Downloads\Del Lago Alquileres-PantallasPrueba.html` tiene datos reales:** nunca publicarlo ni commitearlo.
- **`.atl/skill-registry.md` aparece modificado solo por los finales de línea:** descartarlo, nunca commitearlo así.
- **`engram doctor`** marca dos avisos de sincronización con la nube, que nunca se configuró.

## Precondiciones del próximo paso

| | |
|---|---|
| **Docker** | No para el profesor, el mensaje ni la reunión. Sí para cualquier cambio que toque `Inmobiliaria.Infrastructure` |
| **Supabase** | **PRUEBA** despausada antes de mostrarle el sistema a Nicolás y mientras dure la prueba en sus PC. Producción no se toca |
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

# La carpeta del pendrive sigue apuntando a PRUEBA
grep -oE "chygrzoqmcqpncogeiuz|bwiqgfhokolndygqkchp" /c/Users/buffa/Downloads/SistemaInmobiliaria-PRUEBA/appsettings.json
```

Esperado en `develop` (#197): **Domain 868 y Presentation 942 pasados, 0 fallas, 0 omitidos**, build sin advertencias. Infrastructure
se corrió completa con Docker el 2026-12-01 sobre #187 (965 pasados, 7 m 32 s); #188 a #197 no la tocan. El modelo en sintonía con
`20261113165451_RevokeSupabaseApiRoles`.

**Leer la salida por el contador de errores o el código de salida, nunca por un patrón.** En esta máquina dotnet responde en
español ("Superado", "Con error", "Omitido").

### Archivos clave para abrir primero

| Para qué | Dónde |
|---|---|
| Cómo trabajamos | `CLAUDE.md` (raíz) |
| Todo lo de la reunión | `lectura-reunion-nicolas.md` (raíz, local) |
| La carpeta para instalar la prueba | `C:\Users\buffa\Downloads\SistemaInmobiliaria-PRUEBA` |
| La guía del personal | `docs/guia-de-uso.md` |
| Lecciones de pantallas (22) | `memory/wpf-screen-lessons.md` |
| Cómo se archiva un change | `openspec/changes/archive/2026-12-01-gestion-de-alquileres/archive-report.md` |
| Reglas vivas | `openspec/specs/` (15 capabilities) |
| Lo que dijo el dueño | `openspec/domain/respuestas-del-dueno.md` |

### Herramientas

gentle-ai **5.1.0**, engram **3.7.1**, Docker 29.9.3 con `postgres:17.6`, `gh` 2.102.0 logueado como `tomas7L`. En la herramienta
Bash, las ediciones de C# y XAML van con scripts de Python (los heredocs se rompen con los apóstrofes; en un string de Python, una
ruta `Assets\agency` convierte `\a` en un carácter de control: usar `chr(92)` o raw strings); un comentario XML no puede contener
`--`. La revisión de gentle-ai se hace en un clon temporal con un commit "candidate" que tiene solo el código y los tests
(`--base-ref HEAD~1 --committed-only`); el permiso se le pregunta a Tomás cada vez.
