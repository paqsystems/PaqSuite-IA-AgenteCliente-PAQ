# TR-005 — Confirmar la versión

| Campo | Valor |
|-------|--------|
| TR | TR-005 |
| Estado | Especificado |
| C1 | [c1-20261207-TR-005.md](../../08-control/c1-20261207-TR-005.md) — Apto con observaciones |
| HU | [HU-004](../../03-historias-usuario/002-UpdateAgente/HU-004-confirmar-oleada.md) |
| SPEC | SPEC-AGW-002 F3, F4, §8.2, §8.3, §8.4, CA-05 a CA-10, CA-12, CA-15, Q1, Q4, Q7, A1-H7, C5 |
| Repo | **TANGO** |
| Orden | 5 |
| Dependencia | TR-002 (manifiesto alineado). El aviso lo aplica el agente en TR-006 y TR-007 |
| D1 | [d1-20261208-TR-005.md](../../08-control/d1-20261208-TR-005.md). PHP fuera de este repo |

### Decisiones cerradas (post-C1, 2026-12-07)

| ID | Decisión |
|----|----------|
| R1 | El aviso es un job `ExecuteJob` con operación `agent.selfUpdate`. Parámetros `version`, `url`, `sha256`. `TimeoutSeconds` = 1800. `jobId` lo asigna el Gateway. No se crea un método de hub ni se usa `installation.update`. |
| R2 | `updateStatus` lo escribe TANGO: `pending-offline` si no está online; `applied` cuando `waveVersion` iguala `version_migration`; `failed` cuando el job termina `failed` o `timeout`. Mientras corre no hay un cuarto valor. |
| R3 | `version_migration` es string 64, nullable, sin default. |
| R6 | El envío usa el cliente interno ya existente. Ruteo por `agent_id`. `host` no se usa. |

### No cerrar

Q5. El método del aviso quedó en `ExecuteJob` (R1). El nombre del comando Artisan sigue en una sola constante `PROVISIONAL-Q5`. Los tests afirman versión y `--confirm`, no ese string. Q5 no se cierra.

Q7. Hasta cerrarla, el lote incluye solo agentes con `activo` habilitado. `activo=0` no entra.

El opt-in `AGENT_OLEADA` es COULD. Esta TR no lo construye.

### Tareas

- [ ] Migración en `empresas_conexion`: `version_migration` string 64, nullable, sin default (R3). Una fila por cliente. No se abre otra tabla.
- [ ] En esa misma fila el tablero puede guardar `updateStatus`. Los únicos valores son `applied`, `pending-offline` y `failed`. `agentVersion`, `waveVersion` y `schemaVersionApplied` se muestran desde el heartbeat. `last_seen_at` sigue siendo auditoría. Si está en línea lo decide el Gateway.
- [ ] Una ruta interna de `tango.paqsystems.com`, fuera del menú de empresas. Entran las mismas personas que operan ese sitio en Forge. Un usuario de un cliente no entra. No se crea un rol ni un slug.
- [ ] La pantalla lista la flota. El filtro por cliente existe solo ahí. Sin filtro, recorre todos los agentes habilitados. Confirmar escribe `version_migration` en cada cliente alcanzado y avisa ya a los que están en línea.
- [ ] El aviso es el job `agent.selfUpdate` por `ExecuteJob` (R1), con `version`, `url`, `sha256` y `traceId`. `TimeoutSeconds` = 1800. TANGO lo pide por el cliente interno ya existente. El Gateway lo entrega al `agent_id` y no decide la oleada.
- [ ] Sin confirmar, no se escribe `version_migration` ni se avisa. Si el manifiesto no coincide con la versión, no se avisa (TR-002).
- [ ] El comando de Forge pide versión y `--confirm`. Sin uno de los dos, no hace nada. Con los dos, el lote es total: no aplica el filtro de la pantalla.
- [ ] Un deploy de Tango de todos los días no avisa agentes.
- [ ] Un cliente fallido no detiene al resto. El que está apagado queda `pending-offline`. Esta TR no vuelve a confirmar ese cliente.
- [ ] La pantalla no tiene una acción de oleada 0 (CA-15). Actualizar una sola empresa desde el ABM queda fuera.
- [ ] SHOULD, fuera del cierre: filtro de piloto de lab antes del broadcast total. El tablero muestra también `schemaVersion`.
- [ ] Sin Tailscale. Sin fallback SQL. Sin `dev-agent-token`.
- [ ] Test: un usuario de cliente no entra; confirmar con filtro no toca a los demás; confirmar sin filtro recorre los habilitados; sin confirmar no hay escritura ni aviso; el comando sin `--confirm` o sin versión no hace nada; con ambos, el lote es total; un deploy sin opt-in no avisa; un `failed` no corta el lote.

### Traza

| | |
|--|--|
| Archivos | [d1-20261208-TR-005.md](../../08-control/d1-20261208-TR-005.md) |
| Comandos | Ninguno. El PHP no se compiló acá |
| Notas | D1 hecho. El paso D de esta TR es TANGO. El job que el agente ya escucha es `agent.selfUpdate` |
| Pendientes | Migración, pantalla, comando de Forge y `updateStatus` |
