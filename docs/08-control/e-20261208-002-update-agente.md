# Paso E — 002-UpdateAgente

| Campo | Valor |
|-------|--------|
| Fecha | 2026-12-08 |
| Comando | `dotnet test PaqAgentGateway.sln` |
| Resultado | Exit 0. PaqAgent.Tests 343 correctos, 2 omitidos, 0 con error. PaqAgentInstaller.Tests 16 correctos, 0 con error. PaqGateway.Tests 6 correctos, 0 con error. |
| Lote | `dotnet test PaqAgentGateway.sln --filter FullyQualifiedName~Tr00` |

El lote nombra las nueve TR. TR-002 y TR-005 quedan omitidos a propósito: su prueba es PHPUnit en `PaqSuite-IA-TANGO` y esta solución no la corre.

| TR | Qué se ejecutó | Qué no queda probado |
|----|----------------|----------------------|
| TR-001 | `Tr001HandshakeBatchTests` (2) y `WaveHandshakeTests.Status_returns_last_heartbeat_wave_fields` dentro de los 6 del Gateway | `AGENT_WAVE_PENDING` antes de `sendJob`. Es TANGO |
| TR-002 | Omitido | Página, SHA256, manifiesto y el aviso que no dispara |
| TR-003 | `Tr003InstalacionBatchTests` (3) y `Tr003InstalacionSqlBatchTests` (3) | Servicio Windows en marcha, fila real en `pq_empresa`, usuarios §8.8 |
| TR-004 | `Tr004SqlEmpresasBatchTests` (4), sin SQL Server | Pack embutido, `valor_*` en una base real, que un heartbeat de proceso no relance el SQL |
| TR-005 | Omitido | Pantalla, comando, migración y `updateStatus` |
| TR-006 | `Tr006ActualizacionBatchTests` (4) | Bajar el exe y reemplazarlo en el servicio. A los 30 minutos el job medido es `timeout`, no la palabra `failed` del tablero |
| TR-007 | `Tr007AlConectarBatchTests` (2): el mismo aviso no pide otra clave, y una operación de negocio no la consume este handler | El envío al conectar y la cola de TANGO |
| TR-008 | `Tr008IngresoBatchTests` (2): versión de esa base, o vacía si no hay fila | Login, selector y pantallas |
| TR-009 | `Tr009AltaEmpresaBatchTests` (4). A los 600 s el job es `timeout` y no inserta | El ABM y el `INSERT` contra un SQL Server |

Ninguna TR pasa a Finalizado por este paso.
