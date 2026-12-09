# TR-001 — Handshake de oleada

| Campo | Valor |
|-------|--------|
| TR | TR-001 |
| Estado | Pendiente de Revisión |
| C1 | [c1-20261207-TR-001.md](../../08-control/c1-20261207-TR-001.md) — Apto con observaciones |
| HU | [HU-001](../../03-historias-usuario/002-UpdateAgente/HU-001-handshake-oleada.md) |
| SPEC | SPEC-AGW-002 §8.3, §8.5, F7, CA-13, CA-S11, CA-S12, Q2, Q8, A1-H1, A1-H6 |
| Repo | ambos. Este: `PaqContracts`, `PaqAgent`, status de `PaqGateway`. TANGO: la decisión de no llamar al Gateway |
| Orden | 1 |
| Dependencia | SPEC-AGW-001 (heartbeat, readiness, códigos ya cerrados) |
| D1 | [d1-20261208-TR-001.md](../../08-control/d1-20261208-TR-001.md) — confirmado el 2026-12-08 |

### Discrepancias

§8.3 menciona un acuse opcional de la versión pedida. La HU lo deja fuera: no tiene nombre. Manda ese alcance. Esta TR no agrega el campo.

### Decisiones cerradas (post-C1, 2026-12-07)

| ID | Decisión |
|----|----------|
| R1 | Esquema listo = `schema_ready` u `operational`. El resto de la escala, incluido `degraded`, responde `AGENT_WAVE_PENDING`. Q-S7 no se cierra y no se agregan tokens. |
| R2 | El `GET /internal/agents/{id}/status` ya existente devuelve también el último `agentVersion`, `waveVersion`, `schemaVersionApplied` y `readiness`. No hay endpoint nuevo. El Gateway no decide la oleada. |
| R3 | Si no se llama al Gateway, no hay job ni `jobId`. |
| R4 | La ficha de operaciones se busca por el semver anunciado. No viaja en el heartbeat. Dónde se guarda es de D1. |

### No cerrar

Q-S7. La escala sigue siendo la de SPEC-AGW-001.

### Tareas

**Este repo**

- [x] `AgentHeartbeat` incluye `waveVersion` (semver de la oleada lista, por ejemplo `1.4.0`). Siguen `agentId`, `clientId`, `agentVersion`, `schemaVersionApplied`, `readiness` y `timestampUtc`.
- [x] El mensaje no trae la lista de operaciones.
- [x] `waveVersion` no se adelanta solo porque cambió el exe. Permanece en la oleada anterior hasta que el programa y el esquema de la oleada nueva están listos.
- [x] No se agrega el acuse de la versión pedida.
- [x] El status del Gateway expone el último `waveVersion`, `agentVersion`, `schemaVersionApplied` y `readiness` (R2).
- [x] Test: el heartbeat serializa `waveVersion` y no serializa una lista de operaciones. Con readiness distinto de `schema_ready` y de `operational`, `waveVersion` sigue en la anterior.

**TANGO** (`PaqSuite-IA-TANGO`)

- [ ] Antes de `sendJob`, la operación pertenece a la oleada que el agente anunció y el readiness es `schema_ready` u `operational` (R1).
- [ ] La ficha de la oleada, en el catálogo de TANGO, dice qué operaciones trae ese semver. El host no lee esa lista desde el heartbeat.
- [ ] Si falta la operación o el esquema no está listo, la API responde `AGENT_WAVE_PENDING` y no llama al Gateway.
- [ ] Ese caso no usa `AGENT_OFFLINE`, `AGENT_TIMEOUT` ni `AGENT_AUTH_FAILED`, y no ejecuta SQL directo.
- [ ] Con `agent_id`, estas familias no se migran ni se corren por SQL directo (CA-S11).
- [ ] Test: operación de una oleada posterior, o esquema sin listo, responde `AGENT_WAVE_PENDING` y el cliente del Gateway no se invoca.

**Común**

- [x] El hub sigue en `/agent-hub`. El online lo decide el Gateway (TTL 90 s). El ruteo sigue por `agent_id`. Sin Tailscale. Sin `dev-agent-token`.

### Traza (este repo)

| | |
|--|--|
| Archivos | `src/PaqContracts/Contracts.cs`; `src/PaqAgent/Wave/WaveVersionSelector.cs`; `src/PaqAgent/Options/AgentOptions.cs`; `src/PaqAgent/Services/AgentGatewayConnector.cs`; `src/PaqAgent/appsettings.json`; `src/PaqAgent/appsettings.local.json.example`; `src/PaqGateway/Services/AgentRegistry.cs`; `src/PaqGateway/Hubs/AgentHub.cs`; `src/PaqGateway/Program.cs`; `tests/PaqAgent.Tests/WaveVersionSelectorTests.cs`; `tests/PaqGateway.Tests/GatewayTests.cs` |
| Comandos | `dotnet test tests/PaqAgent.Tests` filtro WaveVersionSelectorTests: 5 passed. `dotnet test tests/PaqGateway.Tests` filtro WaveHandshakeTests + AgentPresenceTests + InternalApiKeyTests: 3 passed. Para copiar la DLL se detuvo el `PaqGateway.exe` de Debug que tenía el archivo tomado (PID 10816). |
| Notas | `waveVersion` sale de la configuración, no del ensamblado. El candidato nuevo queda vacío hasta TR-006. `schemaVersionApplied` se reenvía tal como llega; esta TR no lo calcula contra SQL. El status existente suma los cuatro campos. No hay endpoint nuevo. |
| Pendientes | Volver a levantar el Gateway de Debug si se lo estaba usando. |

### Traza (TANGO)

| | |
|--|--|
| Archivos | |
| Comandos | |
| Notas | |
| Pendientes | La guarda `AGENT_WAVE_PENDING` y la ficha de operaciones. No se codeó PHP en este repo. |
