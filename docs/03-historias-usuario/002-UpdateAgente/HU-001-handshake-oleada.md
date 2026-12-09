# HU-001 — El agente anuncia la oleada y el host no pide lo que no está listo

| Campo | Valor |
|-------|--------|
| Identificador | HU-001 |
| Estado | Pendiente de Revisión |
| Épica | 002-UpdateAgente |
| Prioridad | MUST |
| Roles | PaqAgent, TANGO |
| Dependencias | SPEC-AGW-001 (heartbeat y códigos de error ya cerrados) |
| Clasificación | HU COMPLEJA |
| Repo de implementación | este (`PaqContracts`, `PaqAgent`) y **PaqSuite-IA-TANGO** (la decisión de no llamar al Gateway) |
| SPEC | [SPEC-AGW-002](../../02-producto/SPEC-AGW-002-update-agente-y-esquema.md) §8.3, §8.5, F7, CA-13, CA-S12, Q2, Q8, A1-H1, A1-H6 |
| B1 | 2026-12-07 — Lista para TR: Sí con observaciones |
| TR | [TR-001](../../04-tareas/002-UpdateAgente/TR-001-handshake-oleada.md) — Pendiente de Revisión. Este repo hecho; TANGO pendiente |
| C1 | [c1-20261207-TR-001.md](../../08-control/c1-20261207-TR-001.md) — Apto con observaciones |

### Narrativa

Como **Tango** quiero **saber qué oleada tiene lista cada agente y no pedirle una operación que esa oleada no trae, o cuyo esquema no está listo**, para no romper pantallas contra un programa o unas bases viejas.

### Alcance in

- El heartbeat agrega `waveVersion`: el semver de la oleada que el agente ya tiene lista, por ejemplo `1.4.0`.
- `waveVersion` no es `agentVersion` ni `schemaVersionApplied`. Esos dos siguen informando el programa que corre y el esquema aplicado, y pueden diferir.
- El agente no envía la lista de operaciones. El catálogo de AWS dice qué operaciones trae esa oleada.
- Hasta que el programa y el esquema de la oleada nueva están listos, `waveVersion` sigue siendo la oleada anterior.
- Antes de enviar un trabajo, la operación pertenece a la oleada anunciada y el esquema de esa oleada está listo. Si falta alguna, Tango no llama al Gateway y responde `AGENT_WAVE_PENDING`.
- No se reutilizan `AGENT_OFFLINE`, `AGENT_TIMEOUT` ni `AGENT_AUTH_FAILED`. No hay fallback SQL.

### Alcance out

- El aviso de actualización y el reemplazo del programa (HU-005, HU-006).
- Un acuse de la versión pedida dentro del heartbeat. No tiene nombre y no se agrega.
- Nombres nuevos de readiness. Sigue la escala de SPEC-AGW-001.

### Criterios de aceptación

1. El heartbeat incluye `waveVersion` con el semver de la oleada lista.
2. `agentVersion` y `schemaVersionApplied` pueden ser distintos de `waveVersion`.
3. El mensaje no trae la lista de operaciones.
4. Con el esquema de la oleada nueva sin terminar, `waveVersion` sigue en la oleada anterior.
5. Si la operación no está en la oleada anunciada, o el esquema no está listo, la API responde `AGENT_WAVE_PENDING` y no llama al Gateway.
6. En ese caso no hay SQL directo contra el cliente.

```gherkin
Feature: Oleada anunciada
  Scenario: El esquema nuevo todavía no está listo
    Given el agente ya corre el programa nuevo
    And el esquema de esa versión no está listo
    When envía el heartbeat
    Then waveVersion es la oleada anterior

  Scenario: La operación no pertenece a la oleada anunciada
    Given el agente anunció waveVersion 1.3.0
    And la operación pedida pertenece a 1.4.0
    When Tango va a enviar el trabajo
    Then responde AGENT_WAVE_PENDING
    And no llama al Gateway
```

### Reglas

1. `waveVersion` es el semver de la oleada lista. No es una lista de operaciones ni un apodo.
2. El catálogo de AWS, no el agente, dice qué operaciones trae esa oleada.
3. «Esquema listo» no agrega tokens nuevos. La escala sigue siendo la de SPEC-AGW-001. Q-S7 no abre otra lista.
4. Un solo código, `AGENT_WAVE_PENDING`, cubre las dos causas: la operación no está en la oleada anunciada, o el esquema no está listo.

### Supuestos

- El heartbeat de SPEC-AGW-001 sigue igual y esta historia solo agrega `waveVersion`.
- El acuse opcional de la versión pedida no se construye: no tiene nombre.

### Dudas y decisiones pendientes

- Q-S7 sigue abierta. No bloquea: no se inventan strings de readiness en la TR.

### Veredicto B1

Lista para TR: **Sí con observaciones**. La observación es usar la escala de readiness ya cerrada y no nombrar el acuse que el SPEC dejó sin nombre.

