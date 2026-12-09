# 04 — Tareas técnicas — 002-UpdateAgente

Origen: [HU 002-UpdateAgente](../../03-historias-usuario/002-UpdateAgente/README.md) y [SPEC-AGW-002](../../02-producto/SPEC-AGW-002-update-agente-y-esquema.md).

Cada TR sigue **C1 → D1 (si la HU es COMPLEJA) → D → E → F1 → F**. C1: las nueve pasaron. D1 del 2026-12-08 está en `docs/08-control/`. En este repo hay D de TR-001 y de TR-003, TR-004, TR-006, TR-007, TR-008 y TR-009, con casilleros abiertos. TR-002 y TR-005 siguen en TANGO, sin PHP acá.

El orden de ejecución es la columna Orden (el §12 del SPEC). El número de TR no manda.

| Orden | HU | TR | Repo | C1 |
|------:|----|----|------|----|
| 1 | HU-001 | [TR-001 Handshake de oleada](TR-001-handshake-oleada.md) | ambos | Apto con observaciones |
| 2 | HU-002 | [TR-002 Publicar el instalador](TR-002-publicar-artefacto.md) | TANGO | Apto con observaciones |
| 3 | HU-003 | [TR-003 Instalación con SQL de alta](TR-003-instalacion-con-sql.md) | este | Apto con observaciones |
| 4 | HU-007 | [TR-004 SQL de la versión en las empresas](TR-004-sql-empresas.md) | este | Apto con observaciones |
| 5 | HU-004 | [TR-005 Confirmar la versión](TR-005-confirmar-oleada.md) | TANGO | Apto con observaciones |
| 6 | HU-005 | [TR-006 Actualización en línea](TR-006-actualizacion-en-linea.md) | este | Apto con observaciones |
| 7 | HU-006 | [TR-007 Actualización al conectar](TR-007-actualizacion-al-conectar.md) | ambos | Apto con observaciones |
| 8 | HU-008 | [TR-008 Ingreso durante la oleada](TR-008-ingreso-durante-oleada.md) | ambos | Apto con observaciones |
| 9 | HU-009 | [TR-009 Alta de empresa](TR-009-alta-empresa.md) | ambos | Apto con observaciones |

El PHP se escribe en `PaqSuite-IA-TANGO`. Este repo no lo scaffoldea.

Contratos que ya están cerrados y estas TR no reabren: `traceId`, estados de job D12 (`success`, `failed`, `timeout`, `offline`, `degraded`, `cancelled`), hub `/agent-hub`, heartbeat 30 s, TTL 90 s, ruteo por `agent_id`, un agente por cliente (D13). Sin Tailscale. Sin fallback SQL cuando hay `agent_id`. Sin `dev-agent-token`.
