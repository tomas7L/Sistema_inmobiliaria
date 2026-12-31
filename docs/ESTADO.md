# Estado del proyecto

_Última actualización: 2026-12-31, 05:00 (cierre), con #205 mergeado_

> Este archivo **apunta**, no resume. El estado real de una implementación vive en
> `openspec/changes/<change>/tasks.md`, y el porqué de cada decisión vive en Engram.
> Si este archivo y `tasks.md` se contradicen, **gana `tasks.md`**.

## En qué estamos

Dos changes abiertos en `openspec/changes/`:

- **`personas-juridicas`**: el código está mergeado (#204 y #205). Falta solo la prueba en PRUEBA (`tasks.md`, 2.4) y archivarlo.
- **`iva-en-el-recibo`**: propuesta aprobada (`proposal.md`). **Falta la spec.**

## Próximos pasos

1. **Escribir la spec de `iva-en-el-recibo`** (`openspec/changes/iva-en-el-recibo/spec.md`) y su extracto
   `lectura-spec-iva-en-el-recibo.md`. Tomás la lee y la aprueba. Fuentes: la propuesta (§4 y §5) y
   `openspec/domain/respuestas-del-dueno.md` §18.
2. **La prueba de `personas-juridicas` en PRUEBA**, cuando Tomás quiera: despausar PRUEBA, correr la migración `AddPartyKind` (abajo,
   "Aplicar una migración") y probar Personas. Después, archivar el change.
3. **Lo que sigue de la reunión**, en `openspec/domain/respuestas-del-dueno.md`, Round 3 (§18 a §26): recibos por mail, los dos avisos,
   Sellos, índices propios, la planilla.

## Pendientes / bloqueos

- **Tomás no lee diseños** (2026-12-31): los revisa el asistente y sigue, sin extracto ni aprobación. `CLAUDE.md` todavía dice lo
  contrario en "What Tomás reads"; corregirlo si Tomás está de acuerdo.
- **El programa actual no funciona contra una base sin la migración `AddPartyKind`.** No está aplicada en PRUEBA ni en producción.
- **La carpeta del pendrive quedó vieja** (`C:\Users\buffa\Downloads\SistemaInmobiliaria-PRUEBA` y `D:\SistemaInmobiliaria-PRUEBA`): no
  tiene personas jurídicas. Regenerarla después de la prueba: Engram `decisions/trial-install-package`. `dotnet publish` copia el
  `appsettings.json` del repo, que apunta a **producción**: siempre reemplazarlo y pasar el `grep` de abajo.
- **El PDF de la guía quedó viejo** (`C:\Users\buffa\Downloads\Guia de uso - Sistema de alquileres.pdf`): `docs/guia-de-uso.md` cambió en
  #205. Cómo se arma: Engram `config/guide-pdf-regeneration`.
- **El contador tiene que confirmar**, antes de cargar contratos reales con IVA, cuáles lo llevan y si el recargo también
  (`iva-en-el-recibo/proposal.md` §5). No frena la spec.
- **A Nicolás no se le manda nada por ahora.** No se cargan datos reales.
- **Precio:** Tomás y su compañero deciden si cambia por el alcance nuevo. Engram `decisions/price-nicolas`.
- **Archivos con datos reales, nunca publicarlos ni commitearlos:** `C:\Users\buffa\Downloads\Gmail - RV_ DICIEMBRE 2026.html` y
  `C:\Users\buffa\Downloads\Del Lago Alquileres-PantallasPrueba.html`. En el repo, ejemplos siempre inventados.
- **ARCA:** las facturas las siguen haciendo ellos (confirmado el 31/12). `respuestas-del-dueno.md` §10.
- **Un Administrador no se reinicia desde Usuarios:** se hace por SQL y lo corre Tomás. Engram `config/reset-admin-password-sql`.
- **Contratos escaneados:** hay que cambiar `openspec/specs/contract-documents/spec.md` antes de programar. Engram
  `discovery/contract-documents-storage-auth`.
- **Pasar producción a una cuenta de Supabase de Nicolás antes de cargar datos reales.** Engram `decisions/supabase-ownership`.
- **Producción no tiene backups** y el script de copia no está hecho. Engram `decisions/free-plus-backup-script`.
- **`carga-inicial` tiene que rechazar saldos iniciales negativos** (`archive/2026-12-01-gestion-de-alquileres/tasks.md`, 5.11).
- **Nunca compilar con `--no-incremental`:** pisa el `appsettings.json` de PRUEBA con el de producción. Engram
  `lessons/no-incremental-overwrites-appsettings`.
- **Antes de cada apertura de la app:** `grep -oE "chygrzoqmcqpncogeiuz|bwiqgfhokolndygqkchp"` sobre
  `src/Inmobiliaria.Desktop/bin/Release/net10.0-windows/appsettings.json`; si sale `bwiqgfhokolndygqkchp` (producción), no abrir.
- **La app se abre con `Start-Process` de PowerShell, aparte.** Si es para mostrarla, la abre Tomás. Engram
  `discovery/claude-update-closes-app`. Si un build falla con MSB3021/MSB3027, la app está abierta: cerrarla sin `/F`.
- **La Data API sigue apagada en producción y en prueba, y así se queda.**
- **Al instalar, todas las PC se actualizan juntas**, y conviene borrar `%LOCALAPPDATA%\SistemaInmobiliaria\logs` en las de la
  inmobiliaria (pueden tener contraseñas de antes de #81).
- **Tomás:** revocar la contraseña de aplicación de Gmail de la prueba cuando no la necesite, e imprimir un recibo en papel para ver
  que el "$" entra.
- **`.atl/skill-registry.md` a veces aparece modificado solo por los finales de línea:** descartarlo, nunca commitearlo así.

## Precondiciones del próximo paso

| | Spec del IVA | Prueba de `personas-juridicas` |
|---|---|---|
| **Docker** | No | No |
| **Supabase** | No | **PRUEBA despausada**, y la migración corrida por Tomás. Producción no se toca |

## Para retomar

```bash
# La segunda inspección
git fetch --all && git status --porcelain
git rev-list --left-right --count HEAD...origin/develop
git diff --stat HEAD origin/develop

# La suite completa, con Docker PRENDIDO (nunca --no-incremental)
dotnet build Inmobiliaria.sln
dotnet test Inmobiliaria.Core.slnf

# El modelo de EF sigue coincidiendo con la última migración
dotnet ef migrations has-pending-model-changes -p src/Inmobiliaria.Infrastructure -s src/Inmobiliaria.Infrastructure
```

Esperado en `develop` con #205: **Domain 910, Presentation 973 e Infrastructure 1092 pasados, 0 fallas, 0 omitidos** (corrida completa
con Docker el 2026-12-31), build sin advertencias. Última migración: `20261231071131_AddPartyKind`.

**Leer la salida por el contador de errores o el código de salida, nunca por un patrón.** En esta máquina dotnet responde en
español ("Superado", "Con error", "Omitido").

**Aplicar una migración** (la corre Tomás, en una ventana de PowerShell aparte, nunca con `!`; el asistente nunca toca la contraseña):
variable `INMOBILIARIA_DB` con
`Host=aws-1-sa-east-1.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.chygrzoqmcqpncogeiuz;Password=...;SSL Mode=Require`
para PRUEBA (producción: `aws-0-sa-east-1` y `postgres.bwiqgfhokolndygqkchp`); la contraseña se pide con `Read-Host -AsSecureString`;
después `dotnet ef database update -p src/Inmobiliaria.Infrastructure -s src/Inmobiliaria.Infrastructure`.

### Archivos clave para abrir primero

| Para qué | Dónde |
|---|---|
| Cómo trabajamos | `CLAUDE.md` (raíz) |
| Lo próximo | `openspec/changes/iva-en-el-recibo/proposal.md` |
| Formato de spec a seguir | `openspec/changes/personas-juridicas/spec.md`, y su extracto `lectura-spec-personas-juridicas.md` (local) |
| Lo que dijo el dueño | `openspec/domain/respuestas-del-dueno.md` |
| Reglas vivas | `openspec/specs/` |
| La guía del personal | `docs/guia-de-uso.md` |
| Lecciones de pantallas | `memory/wpf-screen-lessons.md` |

### Herramientas

Docker 29.10.2 con `postgres:17.6`, `gh` logueado como `tomas7L`. Las ediciones de C# y XAML van con scripts de Python (los heredocs
se rompen con los apóstrofes). La suite de Infrastructure se puede partir en tres filtros en paralelo. Una pantalla se puede dibujar a
PNG sin base de datos: Engram `personas-juridicas/pr2-followups`. La revisión de gentle-ai necesita `--untracked-scope=select`, el hash
del inventario y un `--intended-untracked` por archivo nuevo; el permiso se le pregunta a Tomás cada vez.
