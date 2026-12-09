# TR-006 — Actualización en línea

| Campo | Valor |
|-------|--------|
| TR | TR-006 |
| Estado | Pendiente de Revisión |
| C1 | [c1-20261207-TR-006.md](../../08-control/c1-20261207-TR-006.md) — Apto con observaciones |
| HU | [HU-005](../../03-historias-usuario/002-UpdateAgente/HU-005-actualizacion-en-linea.md) |
| SPEC | SPEC-AGW-002 F5, §8.4, CA-03, CA-04, CA-14, CA-17, A1-H4, C8, C9, Q9 |
| Repo | **este** (`PaqAgent`, `PaqAgentInstaller`). El Gateway solo reenvía |
| Orden | 6 |
| Dependencia | TR-001, TR-004, TR-005 |
| D1 | [d1-20261208-TR-006.md](../../08-control/d1-20261208-TR-006.md) — confirmado al pedir D1 y D de todas |

### Decisiones cerradas (post-C1, 2026-12-07)

| ID | Decisión |
|----|----------|
| R1 | A los 30 minutos el job termina `timeout` y el tablero queda `failed`. Hash distinto, más de 200 MB o esquema que no quedó listo: el job termina `failed` y el tablero queda `failed`. |
| R2 | `success` solo si el programa quedó reemplazado y `waveVersion` ya es la versión nueva. Si el exe nuevo quedó y el esquema no, el job es `failed` y `waveVersion` sigue en la anterior. |
| R3 | Se escucha `agent.selfUpdate`. No se reutiliza `installation.update` como cierre de Q5. |
| R4 | `TimeoutSeconds` = 1800. |
| R5 | Si el Gateway se reinicia a mitad, el job queda `cancelled` y no se reentrega. La próxima chance es TR-007. |

### No cerrar

Q5. El trabajo se llama `agent.selfUpdate` y queda marcado provisional. No es una operación de la lista de procedimientos de negocio. No se le pone otro nombre en esta TR.

La allowlist del host de descarga es SHOULD. No es condición de cierre.

### Tareas

- [ ] El agente en línea recibe `{ version, url, sha256, traceId }` cuando la oleada se confirma. No mira GitHub por su cuenta.
- [x] Comprueba versión y hash. Si el hash no coincide, no reemplaza el programa, no aplica SQL, deja `appsettings.local.json` intacto y la oleada queda `failed`.
- [ ] Si el hash coincide, el reemplazo es silencioso: sin asistente, sin pedir de nuevo el usuario SQL y sin pisar `appsettings.local.json`. Después corre el SQL de actualización de TR-004.
- [ ] Al terminar el reemplazo, el servicio queda en marcha y `agentVersion` es la versión confirmada. `waveVersion` pasa a ese semver solo cuando el programa y el esquema de esa oleada están listos.
- [ ] Si el SQL falla con el exe ya reemplazado, el programa nuevo permanece, la oleada queda `failed` y `waveVersion` sigue en la oleada anterior. No se vuelve a poner el programa viejo. El reintento del SQL es el de TR-004.
- [ ] Hay 30 minutos (`TimeoutSeconds` = 1800) para bajar, reemplazar y recorrer las bases. El exe no pasa de 200 MB: en ese caso no se reemplaza. A los 30 minutos el job termina `timeout`. En ese techo, en el hash distinto y en el SQL que no dejó el esquema listo, el tablero queda `failed`. El job es `success` solo cuando `waveVersion` ya es la versión nueva (R1, R2). Si el Gateway se reinicia a mitad, el job queda `cancelled` y no se reentrega (R5).
- [ ] El Gateway entrega el aviso al `agent_id` en `/agent-hub` y no aplica reglas de oleada. Logs sin contraseña y sin token en claro.
- [ ] SHOULD, fuera del cierre: rechazar una `url` cuyo host no sea el de descarga configurado.
- [ ] Sin Tailscale. Sin `dev-agent-token`. Sin copia de `PaqAgent.dll` como procedimiento.
- [ ] Test: hash válido deja la configuración intacta y no muestra asistente; hash distinto no reemplaza ni corre SQL; SQL fallido con exe nuevo conserva el exe y el `waveVersion` anterior; pasar 30 minutos o 200 MB deja la oleada `failed`.

### Traza

| | |
|--|--|
| Archivos | `SelfUpdatePolicy`, `WaveJobCoordinator`, `JobOperations.AgentSelfUpdate`, `AgentGatewayConnector` |
| Comandos | `dotnet test tests/PaqAgent.Tests --filter "SelfUpdatePolicyTests|SelfUpdateCoordinatorTests"` |
| Notas | El nombre es provisional (Q5). En producción el cliente no baja el exe (`NoNetworkWaveArtifactClient`) y el reemplazo físico responde que no reemplazó (`PendingWaveBinaryReplacer`). Por eso un job real hoy termina `failed` y no anuncia la versión nueva. 200 MB y 1800 s están en la política |
| Pendientes | Bajar el archivo, reemplazar el exe del servicio en marcha y llamar a `WaveSqlRun` con el pack |
