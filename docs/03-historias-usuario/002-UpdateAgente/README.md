# 03 — Historias de usuario — 002-UpdateAgente

Origen: [SPEC-AGW-002](../../02-producto/SPEC-AGW-002-update-agente-y-esquema.md). A1, tercera pasada: Apto con observaciones.

Una HU = una capacidad observable. Paso C (2026-12-07): una TR por historia, estado Pendiente. Donde B1 dijo «Sí con observaciones», la TR usa la regla de trabajo del SPEC y no cierra la pregunta abierta.

| Orden §12 | HU | Título | Repo | TR |
|----------:|----|--------|------|----|
| 1 | [HU-001](HU-001-handshake-oleada.md) | El agente anuncia la oleada y el host no pide lo que no está listo | este + TANGO | [TR-001](../../04-tareas/002-UpdateAgente/TR-001-handshake-oleada.md) |
| 2 | [HU-002](HU-002-publicar-artefacto.md) | Publicar el instalador de una versión | TANGO | [TR-002](../../04-tareas/002-UpdateAgente/TR-002-publicar-artefacto.md) |
| 3 | [HU-003](HU-003-instalacion-con-sql.md) | Instalar un agente nuevo, con el SQL de alta | este | [TR-003](../../04-tareas/002-UpdateAgente/TR-003-instalacion-con-sql.md) |
| 4 | [HU-007](HU-007-sql-empresas.md) | Aplicar el SQL de la versión en las empresas | este | [TR-004](../../04-tareas/002-UpdateAgente/TR-004-sql-empresas.md) |
| 5 | [HU-004](HU-004-confirmar-oleada.md) | Confirmar la versión para la flota | TANGO | [TR-005](../../04-tareas/002-UpdateAgente/TR-005-confirmar-oleada.md) |
| 6 | [HU-005](HU-005-actualizacion-en-linea.md) | El agente en línea se actualiza solo | este | [TR-006](../../04-tareas/002-UpdateAgente/TR-006-actualizacion-en-linea.md) |
| 6 | [HU-006](HU-006-actualizacion-al-conectar.md) | El agente apagado o instalado después se pone al día | este | [TR-007](../../04-tareas/002-UpdateAgente/TR-007-actualizacion-al-conectar.md) |
| 6 | [HU-008](HU-008-ingreso-durante-oleada.md) | Entrar a una empresa mientras la versión se aplica | TANGO | [TR-008](../../04-tareas/002-UpdateAgente/TR-008-ingreso-durante-oleada.md) |
| 7 | [HU-009](HU-009-alta-empresa.md) | Dar de alta una empresa cuando hay varias | este + TANGO | [TR-009](../../04-tareas/002-UpdateAgente/TR-009-alta-empresa.md) |

**Nota Laravel:** HU-002, HU-004 y HU-008, y la parte de pantalla de HU-001 y HU-009, se implementan en `PaqSuite-IA-TANGO`. Este repo no codea PHP.
