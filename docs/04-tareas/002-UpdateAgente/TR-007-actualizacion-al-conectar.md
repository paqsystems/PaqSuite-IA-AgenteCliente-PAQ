# TR-007 — Actualización al conectar

| Campo | Valor |
|-------|--------|
| TR | TR-007 |
| Estado | Pendiente de Revisión |
| C1 | [c1-20261207-TR-007.md](../../08-control/c1-20261207-TR-007.md) — Apto con observaciones |
| HU | [HU-006](../../03-historias-usuario/002-UpdateAgente/HU-006-actualizacion-al-conectar.md) |
| SPEC | SPEC-AGW-002 F6, F8, §8.3, CA-11, CA-15, C10, C11, Q4 |
| Repo | ambos. Este: `PaqAgent` y el runbook. TANGO: enviar el aviso al conectar |
| Orden | 7 |
| Dependencia | TR-005, TR-006 |
| D1 | [d1-20261208-TR-007.md](../../08-control/d1-20261208-TR-007.md) — confirmado al pedir D1 y D de todas |

### Discrepancias

La HU marca repo solo este. El agente no lee `empresas_conexion`. El catálogo está en TANGO. C1 R1 confirma el reparto: TANGO envía el mismo job de TR-006, sin confirmación nueva.

F8 dice «o reemplazar binarios». §5.2 y la HU dejan fuera copiar `PaqAgent.dll`. Manda §5.2. La oleada 0 corre el exe nuevo y no borra el JSON.

### Decisiones cerradas (post-C1, 2026-12-07)

| ID | Decisión |
|----|----------|
| R1 | Al conectar, TANGO compara `version_migration` con `waveVersion`. Si difieren, manda el job de TR-006 sin confirmación nueva. |
| R2 | El programa nuevo sin handler responde `failed` con `errorCode=unsupported`. TANGO trata eso y `OPERATION_NOT_ALLOWED` como «no entiende»: no reintenta y no manda trabajos de negocio. `updateStatus=failed`. |
| R4 | La oleada 0 corre el exe nuevo, sin borrar el JSON y sin copiar `PaqAgent.dll`. |

### Tareas

**TANGO**

- [ ] Un agente apagado no aborta el lote. Queda `pending-offline` (TR-005).
- [ ] Al conectar, si `empresas_conexion.version_migration` no es la oleada que el agente anunció y el programa ya entiende el aviso, TANGO envía `{ version, url, sha256, traceId }` sin pedir otra confirmación. El mismo envío cubre al agente que se instala después de confirmada la versión, en la primera conexión.
- [ ] El deploy de todos los días no es este disparo.

**Este repo**

- [ ] Al recibir ese aviso, el agente sigue el camino de TR-006, incluida la regla de conservar el exe nuevo si el SQL falla.
- [ ] Si el programa no tiene el handler, responde `failed` con `errorCode=unsupported`. TANGO trata `unsupported` y `OPERATION_NOT_ALLOWED` como «no entiende»: no reintenta y no encola trabajos de negocio. `updateStatus=failed` (R2).
- [x] Runbook de oleada 0, una vez por instalación que no entiende el aviso: detener el servicio, correr el exe nuevo sin borrar `appsettings.local.json`, aplicar el SQL pendiente, arrancar y comprobar que quedó en línea. No es un botón de la pantalla. No se copia `PaqAgent.dll`.
- [ ] Sin Tailscale. Sin `dev-agent-token`.
- [ ] Test: al conectar con la versión pedida distinta de la oleada lista, el agente se actualiza sin una confirmación nueva. Un programa sin handler no encola trabajos de negocio.

### Traza (este repo)

| | |
|--|--|
| Archivos | El mismo handler de TR-006. Runbook `docs/06-operacion/oleada-0.md` |
| Comandos | Los de TR-006 |
| Notas | El aviso entra por `agent.selfUpdate`. La regla de conservar el exe está en `SelfUpdatePolicy`, pero el reemplazo físico todavía no corre |
| Pendientes | Bajar y reemplazar el exe, igual que TR-006 |

### Traza (TANGO)

| | |
|--|--|
| Archivos | Ninguno en este repo |
| Comandos | Ninguno |
| Notas | El envío al conectar no se codeó acá |
| Pendientes | Comparar `version_migration` con `waveVersion` y mandar `agent.selfUpdate` sin otra confirmación. Tratar `unsupported` y `OPERATION_NOT_ALLOWED` como «no entiende» |
