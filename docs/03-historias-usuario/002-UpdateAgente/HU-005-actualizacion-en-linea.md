# HU-005 — El agente en línea se actualiza solo

| Campo | Valor |
|-------|--------|
| Identificador | HU-005 |
| Estado | Pendiente de Revisión |
| Épica | 002-UpdateAgente |
| Prioridad | MUST |
| Roles | PaqAgent |
| Dependencias | HU-001, HU-004, HU-007 |
| Clasificación | HU COMPLEJA |
| Repo de implementación | este (`PaqAgent`, `PaqAgentInstaller`) |
| SPEC | [SPEC-AGW-002](../../02-producto/SPEC-AGW-002-update-agente-y-esquema.md) F5, §8.4, CA-03, CA-04, CA-14, CA-17, A1-H4, C8, C9, Q9 |
| B1 | 2026-12-07 — Lista para TR: Sí con observaciones |
| TR | [TR-006](../../04-tareas/002-UpdateAgente/TR-006-actualizacion-en-linea.md) — Pendiente de Revisión. Falta bajar y reemplazar el exe |
| C1 | [c1-20261207-TR-006.md](../../08-control/c1-20261207-TR-006.md) — Apto con observaciones |

### Narrativa

Como **agente en línea** quiero **bajar la versión confirmada, reemplazar el programa sin preguntar y aplicar el SQL**, para quedar en esa versión sin que nadie entre al servidor del cliente.

### Alcance in

- Al confirmar la oleada, el agente en línea recibe versión, dirección, SHA256 e identificador de seguimiento.
- Comprueba versión y hash. Si el hash no coincide, no reemplaza el programa, no aplica SQL, deja la configuración intacta y la oleada queda fallida.
- Si el hash coincide, se actualiza en silencio: no muestra asistente, no pide de nuevo el usuario SQL y no pisa `appsettings.local.json`.
- Después corre el SQL de actualización (HU-007).
- Si el programa nuevo ya está puesto y el SQL falla, el programa nuevo permanece, la oleada queda fallida y `waveVersion` sigue en la oleada anterior. No se vuelve a poner el programa viejo.
- `waveVersion` pasa al semver nuevo solo cuando el programa y el esquema de esa oleada están listos.
- Hay 30 minutos para bajar, reemplazar y recorrer las bases. El exe no pasa de 200 MB. Al pasar un techo, queda fallida y no se sigue esperando.
- El nombre del trabajo sigue provisorio (`agent.selfUpdate`). No es una operación de la lista de procedimientos de negocio.

### Alcance out

- El catch-up del que estaba apagado (HU-006).
- Copiar `PaqAgent.dll` como procedimiento.
- La allowlist de la dirección de descarga. Es SHOULD.

### Criterios de aceptación

1. Con hash válido, el servicio queda en marcha, la configuración intacta y `agentVersion` igual a la versión confirmada cuando el reemplazo termina.
2. Con hash distinto, no se reemplazan binarios, no corre el SQL y la configuración sigue intacta.
3. La actualización disparada por el servicio no muestra asistente ni pide SQL de nuevo.
4. Si el SQL falla con el exe ya reemplazado, el programa nuevo permanece y el agente sigue anunciando la oleada anterior.
5. Al pasar 30 minutos o 200 MB, la oleada queda fallida y no se sigue esperando.

```gherkin
Feature: Actualización en línea
  Scenario: Hash válido
    Given el agente está en línea y recibe la versión 1.4.0 con un hash válido
    When termina el reemplazo silencioso
    Then la configuración local sigue intacta
    And no mostró asistente

  Scenario: Hash distinto
    Given el hash recibido no coincide
    When el agente valida el manifiesto
    Then no reemplaza el programa
    And no aplica el SQL

  Scenario: El SQL falla después del reemplazo
    Given el programa nuevo ya reemplazó al anterior
    When el SQL de actualización falla
    Then el programa nuevo permanece
    And waveVersion sigue en la oleada anterior
```

### Reglas

1. El aviso trae `version`, `url`, `sha256` y `traceId`.
2. Los 30 minutos cubren la descarga, el reemplazo y el SQL de las empresas. El tope del exe es 200 MB.
3. El reintento del SQL, si falla una empresa, es el de HU-007: una segunda pasada y después al reconectar. No se revierte el exe.
4. Rechazar una dirección que no sea la de descarga configurada es SHOULD, no MUST.

### Supuestos

- El trabajo se llama `agent.selfUpdate` mientras Q5 siga abierta.
- El agente no mira GitHub por su cuenta. Solo actúa cuando la versión fue confirmada.

### Dudas y decisiones pendientes

- Q5: el nombre final del trabajo. No bloquea si la TR usa el provisorio y lo marca.

### Veredicto B1

Lista para TR: **Sí con observaciones**. La observación es el nombre provisorio del trabajo.

