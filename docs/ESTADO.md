# Estado del proyecto

_Última actualización: 2026-12-28 (cierre, antes de la reunión), con #202 mergeado_

> Este archivo **apunta**, no resume. El estado real de una implementación vive en
> `openspec/changes/<change>/tasks.md`, y el porqué de cada decisión vive en Engram.
> Si este archivo y `tasks.md` se contradicen, **gana `tasks.md`**.

## En qué estamos

**La reunión con Nicolás es hoy, lunes 2026-12-28, a las 3:30.** No hay changes abiertos. El recorrido por las pantallas ya se ensayó.
Todo lo que Tomás va a decir y preguntar está en `lectura-guion-nicolas.md` (raíz, local, no está en GitHub); el detalle y los
porqués siguen en `lectura-reunion-nicolas.md`.

**PR pendiente de abrir, desde `ramatomy`:** la ventana principal maximizada (`src/Inmobiliaria.Desktop/MainWindow.xaml`), la
corrección del RIPTE en `docs/guia-de-uso.md` y este archivo. Se abre después de la reunión; el asistente pasa el título y la
descripción con todo lo que tenga la rama (`git log origin/develop..HEAD`).

## Próximos pasos

1. **Cuando Tomás avise, con su compañero:** repasar `lectura-guion-nicolas.md` pregunta por pregunta (P1 a P34, sin P33). Cada una la
   contestan ellos y se saca, o queda para Nicolás. Definen también el precio (en blanco en la sección 7) y el mantenimiento.
2. **Antes de salir, Tomás:** buscar la contraseña provisoria de `nicolas` en PRUEBA o reiniciarla desde Usuarios (nunca pasarla por el
   chat), imprimir la guía nueva, tener abierto el mail del aviso del 01/12 y llevar el pendrive.
3. **En la reunión:** Tomás pide cada tema por el chat ("pasame las preguntas", "pasame ARCA") y el asistente le muestra **solo ese
   tema**, corto y listo para leer en voz alta. Él contesta con el número de la pregunta y el asistente anota. ARCA va después de todas
   las preguntas. **No se cargan datos reales.**
4. **Después:** las respuestas a `openspec/domain/respuestas-del-dueno.md`, el PR pendiente y decidir el próximo change.
   Candidatos: Avisos (Engram `discovery/avisos-gaps-2026-12-28`), que "Anular un cobro" busque por inquilino, `carga-inicial` y la
   copia automática. Panorama: Engram `plan/remaining-work-panorama`.

## Pendientes / bloqueos

- **La carpeta para el pendrive** es `C:\Users\buffa\Downloads\SistemaInmobiliaria-PRUEBA`, copiada idéntica a
  `D:\SistemaInmobiliaria-PRUEBA`, regeneradas el 28/12 con el cambio de `MainWindow.xaml`. Si cambia el código, regenerarlas. Para regenerarla: Engram `decisions/trial-install-package`. `dotnet publish` copia el
  `appsettings.json` del repo, que apunta a **producción**: siempre reemplazarlo y pasar el `grep` de abajo antes de copiarla.
  En cada PC: copiar a `C:\SistemaInmobiliaria`, acceso directo, y "Más información → Ejecutar de todas formas".
- **Para mostrar el sistema en PRUEBA:** el contrato es "Sosa, Ana" de **San Martín 345**, no el de Mitre 88. Tiene un ajuste listo
  (de $ 500.000 a $ 530.498) y debe diciembre: $ 680.000 el 28/12, y $ 10.000 más por cada día. No confirmar el ajuste ni el cobro
  antes de la reunión. Orden: Contratos, Ajustes, Mora, Avisos, Caja, Cobros recientes. En Avisos, no tocar "Enviar".
- **Avisos tiene dos faltantes:** no existe el mail del día 1 para todos, y saltea los contratos con fecha de corte. No programar nada
  antes de ver un mail real de Nicolás (P6). Engram `discovery/avisos-gaps-2026-12-28`.
- **Nada de saldo a favor, saldo deudor ni índices propios antes del sí de Nicolás.** Engram
  `decisions/cash-desk-credit-debit-balance`.
- **Depósito en garantía y Reserva** quedaron como N27 ("¿Los usás?", sin detalles) y las estadísticas como N28, en
  `lectura-reunion-nicolas.md`.
- **Contratos escaneados (`openspec/specs/contract-documents/spec.md`) no se construyen antes del sí de Nicolás.** Supabase Storage
  no encaja: pide Supabase Auth o una llave de servidor; lo probable es guardar el archivo en la base. Hay que cambiar la spec antes
  de programar. Engram `discovery/contract-documents-storage-auth`.
- **ARCA: proyecto aparte y pago, después de la carga inicial, y antes de diseñar, el contador.** Sección E de
  `lectura-reunion-nicolas.md`; `openspec/domain/respuestas-del-dueno.md` §10.
- **Pasar el proyecto de producción a una cuenta de Supabase a nombre de Nicolás, antes de cargar datos reales**, con Volkode
  invitado como miembro. No transferir nada antes de la reunión. Engram `decisions/supabase-ownership`.
- **Producción no tiene backups** (plan gratis) y se pausa después de una semana con poca actividad. Se le propone a Nicolás arrancar
  gratis con una copia diaria nuestra; la VPS, solo si prefiere otra cosa. **El script de copia no está hecho.** Engram
  `decisions/free-plus-backup-script`.
- **La guía de uso** es `docs/guia-de-uso.md`. El PDF (`C:\Users\buffa\Downloads\Guia de uso - Sistema de alquileres.pdf`) no va al
  repo: si la guía cambia, regenerarlo (HTML propio + `msedge --headless --print-to-pdf`; no hay librería de Markdown en Python).
  Ya menciona el selector de mes, la búsqueda mientras se escribe y el DNI. Cómo se arma el PDF: Engram
  `config/guide-pdf-regeneration`.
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
- **Base de prueba:** Admins `tomas` y `nicolas` (confirmado el 04/12); Empleados `muñoz` y `muñoz20`, desactivados. "Prueba, Maria": cobro 24306/24307 (07/2026)
  vigente, honorarios 7 %, aviso de diciembre enviado el 01/12. Cancelados: "Sosa, Ana" (San Martín 345) y "Vera, Marta"
  (Belgrano 613). Recargo 2 % diario (el real de Nicolás).
- **El lienzo de Mateo** es `https://claude.ai/artifact/WDjHN85XeYCXCTxx6pv1UU`. Engram `reference/mateo-canvas`.
- **`C:\Users\buffa\Downloads\Del Lago Alquileres-PantallasPrueba.html` tiene datos reales:** nunca publicarlo ni commitearlo.
- **`.atl/skill-registry.md` aparece modificado solo por los finales de línea:** descartarlo, nunca commitearlo así.
- **`engram doctor`** marca dos avisos de sincronización con la nube, que nunca se configuró.

## Precondiciones del próximo paso

| | |
|---|---|
| **Docker** | No para el ensayo ni para la reunión. Sí para cualquier cambio que toque `Inmobiliaria.Infrastructure` |
| **Supabase** | **PRUEBA** despausada (andaba el 28/12 a la mañana) para la reunión y mientras dure la prueba en sus PC. Producción no se toca |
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

Esperado en `develop` con #202: **Domain 868, Presentation 958 e Infrastructure 973 pasados, 0 fallas, 0 omitidos** (corrida
completa con Docker el 2026-12-04), build sin advertencias. El modelo en sintonía con `20261113165451_RevokeSupabaseApiRoles`.

**Leer la salida por el contador de errores o el código de salida, nunca por un patrón.** En esta máquina dotnet responde en
español ("Superado", "Con error", "Omitido").

### Archivos clave para abrir primero

| Para qué | Dónde |
|---|---|
| Cómo trabajamos | `CLAUDE.md` (raíz) |
| La reunión | `lectura-guion-nicolas.md` (raíz, local); el detalle, en `lectura-reunion-nicolas.md` |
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
