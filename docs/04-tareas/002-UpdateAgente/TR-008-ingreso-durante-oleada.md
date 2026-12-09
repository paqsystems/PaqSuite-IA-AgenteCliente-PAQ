# TR-008 — Ingreso durante la oleada

| Campo | Valor |
|-------|--------|
| TR | TR-008 |
| Estado | Pendiente de Revisión |
| C1 | [c1-20261207-TR-008.md](../../08-control/c1-20261207-TR-008.md) — Apto con observaciones |
| Repo | ambos. TANGO: el selector. Este: el agente responde el job |
| HU | [HU-008](../../03-historias-usuario/002-UpdateAgente/HU-008-ingreso-durante-oleada.md) |
| SPEC | SPEC-AGW-002 F11, CA-S16, Q-S11, A1-H7 |
| Orden | 8 |
| Dependencia | TR-005 (`empresas_conexion.version_migration`). TR-004 (el agente escribe `pq_empresa.version_migration`) |
| D1 | [d1-20261208-TR-008.md](../../08-control/d1-20261208-TR-008.md) — confirmado al pedir D1 y D de todas |

El aviso al elegir una empresa no tiene nombre en el SPEC. C1 R1 lo deja como job `ExecuteJob` con parámetro `nombreBd` y respuesta `versionMigration`. El nombre de la operación queda en una constante provisional. Los tests no afirman ese string.

### Decisiones cerradas (post-C1, 2026-12-07)

| ID | Decisión |
|----|----------|
| R1 | Job al elegir: parámetro `nombreBd`, respuesta `versionMigration`. Timeout 30 s. `jobId` lo asigna el Gateway. |
| R2 | Agente offline: `AGENT_OFFLINE`, no se entra, la empresa sigue visible. Versión distinta o consulta que no confirma: aviso y no se entra. Versión pedida vacía: no se consulta por versión. |
| R3 | Las pantallas nuevas salen cuando `waveVersion` iguala la versión pedida. |

### Tareas

- [ ] Durante la oleada el login no se bloquea.
- [ ] El selector muestra todas las empresas a las que el usuario tiene acceso, también las que todavía no terminaron.
- [ ] Con `empresas_conexion.version_migration` vacía no hay oleada pedida y el selector no cancela por versión.
- [ ] Si elige una empresa y hay versión pedida, el host manda un job con `nombreBd` y `traceId` (R1). Entra solo si la respuesta trae `versionMigration` igual a `empresas_conexion.version_migration`. No decide con el heartbeat anterior y no lee el SQL del cliente por su cuenta.
- [x] El agente responde ese job leyendo `pq_empresa.version_migration` de esa `nombreBd`.
- [ ] Agente offline: `AGENT_OFFLINE`, no se entra y la empresa sigue visible. Valores distintos, o consulta que no confirma: aviso de versión y no se entra (R2).
- [ ] Una empresa que falló la segunda pasada sigue en aviso hasta que el recorrido le escriba la versión. Cuando el valor coincide, elegirla entra.
- [ ] Las pantallas nuevas de esa oleada aparecen para el cliente cuando el agente anuncia la oleada (`waveVersion` igual a la versión pedida: todas las empresas habilitadas llegaron). No se habilitan de a una empresa.
- [ ] Actualizar una empresa desde el ABM queda fuera. Sin Tailscale. Sin fallback SQL. Sin `dev-agent-token`.
- [ ] Test: el login sigue; el selector muestra la empresa que no llegó; elegirla avisa y no entra; con la versión pedida vacía no cancela por versión; las pantallas nuevas no aparecen hasta el anuncio del agente.

### Traza

| | |
|--|--|
| Archivos | `CompanyVersionRead`, `SqlWaveCompanyStore`, `WaveJobCoordinator` |
| Comandos | `dotnet test tests/PaqAgent.Tests --filter CompanyVersionReadTests` |
| Notas | El nombre de la operación es provisional (Q5). El test usa un almacén en memoria. `SqlWaveCompanyStore` lee la columna si existe y, si no, devuelve vacío. El agente no decide si el usuario entra |
| Pendientes | Selector, login y pantallas nuevas: TANGO |
