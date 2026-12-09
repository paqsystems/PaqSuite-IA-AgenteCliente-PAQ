# TR-004 — SQL de la versión en las empresas

| Campo | Valor |
|-------|--------|
| TR | TR-004 |
| Estado | Pendiente de Revisión |
| C1 | [c1-20261207-TR-004.md](../../08-control/c1-20261207-TR-004.md) — Apto con observaciones |
| HU | [HU-007](../../03-historias-usuario/002-UpdateAgente/HU-007-sql-empresas.md) |
| SPEC | SPEC-AGW-002 §8.6, S4, S6, S9, S10, CA-S03 a CA-S08, CA-S13, CA-S14, CA-S15, Q-S2, Q-S4, Q-S9, Q-S12 |
| Repo | **este** (`PaqAgent`, empaquetado) |
| Orden | 4 |
| Dependencia | TR-003 (paquete de alta). La usan TR-006 y TR-007 |
| D1 | [d1-20261208-TR-004.md](../../08-control/d1-20261208-TR-004.md) — confirmado al pedir D1 y D de todas |

### Discrepancias

§8.6 nombra un journal local. §5.3 lo deja COULD y la HU prohíbe construirlo. Manda la HU. El update es idempotente por checksum de los scripts. No hay tabla ni archivo de journal.

CA-S07 aborta el primer recorrido en la empresa que falla. La HU pide informar cuál y una segunda pasada para las que no llegaron. La TR hace las dos cosas: corta el primer recorrido en esa empresa y, en el mismo ciclo, recorre solo las que no llegaron.

### Decisiones cerradas (post-C1, 2026-12-07)

| ID | Decisión |
|----|----------|
| R1 | El resultado informa `dictionaryApplied`, `failedCompany` (`nombreBd`) y `pendingCompanies`. |
| R2 | Si falta la columna `version_migration`, esa empresa falla como cualquiera que no llegó. No se crea la columna acá. |
| R3 | No hay journal nuevo. No se extiende `paq_sp_migrations` para cerrar Q-S5. El checksum del manifiesto se verifica antes de ejecutar el archivo. |

### No cerrar

Q-S1, Q-S3 y Q-S5. Una sola credencial SQL, la del alta. Producto completo: no hay mapa módulo → scripts. No hay journal.

### Tareas

- [ ] El exe embute el pack de la oleada: `schemaVersion`, listas ordenadas `dictionary[]` y `company[]` (path y sha256) y seeds `install` o `update`. El update no incluye usuarios.
- [ ] El SQL de Framework entra por el mismo manifiesto que un host aplica en modo directo (`framework-{semver}.json` más el manifiesto del proyecto). Los `PAQ_*` siguen en `src/PaqAgent/Sql/`. No hay una segunda copia del DDL GEN en este repo ni un volcado aparte.
- [ ] Orden de aplicación: diccionario y después empresas. Idempotente por checksum. Si el diccionario falla, no se recorren empresas y el esquema no queda listo (`schema_ready` no se anuncia).
- [ ] Se recorren empresas con `Habilita` (si no está, `habilita`) en 1. El resto no se toca. En MONO la única base recibe el update y no hay alta de empresa.
- [x] Al terminar bien el SQL de una empresa, el agente escribe `pq_empresa.version_migration` con el semver. No crea la columna ni le pone otro nombre. Si falta, esa empresa se informa como no actualizada: la columna la agrega FRAMEWORK (CC #23).
- [ ] El update no cambia contraseñas, no recrea la empresa inicial y no pisa `valor_*` de un parámetro personalizado. Caption y tooltip pueden cambiar.
- [x] Si falla la empresa k, el resultado trae `dictionaryApplied`, `failedCompany` y `pendingCompanies` (R1). El primer recorrido se detiene. En el mismo ciclo hay una segunda pasada solo para `pendingCompanies`. Si vuelve a fallar, no se reintenta en cada heartbeat. La próxima chance automática es al reconectar. Confirmar de nuevo la oleada abre otro ciclo. Si falta la columna, esa empresa entra en `pendingCompanies` (R2).
- [ ] Sin `agent_id`, este runner no es el camino (CA-S15). Sin Tailscale. Sin SQL libre. La contraseña no se loguea.
- [ ] Test: el update no cambia contraseñas ni recrea la empresa inicial; solo entra `Habilita=1`; un `valor_*` personalizado permanece; el fallo de diccionario no recorre empresas; el fallo de la empresa k informa cuál y la segunda pasada no incluye a las que ya terminaron; un heartbeat posterior no relanza el SQL; la empresa que termina queda con `version_migration` de esa oleada.

### Traza

| | |
|--|--|
| Archivos | `src/PaqAgent/Wave/WaveSqlRun.cs`. `SqlMigrationRunner` no se modificó |
| Comandos | `dotnet test tests/PaqAgent.Tests --filter WaveSqlRunTests` |
| Notas | Sesión de prueba, sin SQL Server. Checksum antes de ejecutar. Seeds `install` no entran en el update. `RetryOnHeartbeat` queda en false. El arranque del servicio no llama a este recorrido |
| Pendientes | Embutir el pack, el manifiesto de Framework y enganchar este recorrido al job de actualización cuando haya scripts reales |
