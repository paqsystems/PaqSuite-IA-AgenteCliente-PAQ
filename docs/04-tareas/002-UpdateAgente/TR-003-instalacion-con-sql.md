# TR-003 — Instalación con SQL de alta

| Campo | Valor |
|-------|--------|
| TR | TR-003 |
| Estado | Pendiente de Revisión |
| C1 | [c1-20261207-TR-003.md](../../08-control/c1-20261207-TR-003.md) — Apto con observaciones. R1 confirmada el 2026-12-08 |
| HU | [HU-003](../../03-historias-usuario/002-UpdateAgente/HU-003-instalacion-con-sql.md) |
| SPEC | SPEC-AGW-002 F1, §8.8, CA-02, CA-14, CA-16, CA-S01, CA-S02, CA-S08, CA-S13, Q-S8, A1-H2, A1-H3 |
| Repo | **este** (`PaqAgentInstaller`, empaquetado) |
| Orden | 3 |
| Dependencia | HU-003 de 001-Conectividad (asistente ya existente). TR-002 (instalador publicado). El recorrido de update de todas las empresas es TR-004 |
| D1 | [d1-20261208-TR-003.md](../../08-control/d1-20261208-TR-003.md) — confirmado al pedir D1 y D de todas |

### Decisiones cerradas (post-C1, 2026-12-08)

| ID | Decisión |
|----|----------|
| R1 | En el alta el asistente pregunta una sola vez `single` o `multi` y lo guarda en `tenancy`. Las oleadas no lo preguntan. `single`: diccionario y empresa en `sql.database`. `multi`: `sql.database` es el diccionario; el seed `install` inserta una sola fila; los scripts de empresa corren en su `nombre_bd`. Esa base física ya existe. Si no existe, o el seed no trae `nombre_bd`, no queda servicio ni configuración. No se pide una segunda base. |
| R2 | El checkbox de D14 sigue vigente solo para la prueba del gateway. El fallo del SQL no lo usa: no queda servicio ni `appsettings.local.json`. |
| R3 | Una sola credencial SQL. Q-S1 no se cierra. |
| R4 | Usuarios y hash: SPEC §8.8. |

### No cerrar

Q-S1. Se usa la credencial SQL que el asistente ya guarda. No se crea una segunda cuenta.

### Tareas

- [ ] Orden del alta: comprobar SHA256, asistente, escribir la configuración, probar el gateway, SQL de alta, servicio en marcha. El sitio de Tango ya está desplegado. Esta corrida no abre la pantalla de versiones ni el comando de Forge.
- [ ] El SQL de alta aplica diccionario y exactamente una empresa. Seeds marcados `install`. Usuarios y hash: SPEC §8.8, alineados a GEN-18. Rol supervisor. Esta TR no inventa otros usuarios.
- [ ] En el alta el asistente pregunta una sola vez `single` o `multi` y lo guarda en `tenancy` (R1). Las oleadas no lo preguntan. `single`: diccionario y empresa en `sql.database`, y no existe alta de empresa. `multi`: `sql.database` es el diccionario; el seed `install` inserta una sola fila; los scripts de empresa corren en su `nombre_bd`. Si esa base no existe, o el seed no trae `nombre_bd`, no queda servicio ni configuración. No se pide una segunda base.
- [x] Si la prueba de SQL falla, no se crea el servicio. El checkbox de D14 sigue vigente solo si falla la prueba del gateway (R2). Si el SQL de alta falla, tampoco se crea el servicio y no queda `appsettings.local.json`. El asistente se puede volver a correr sin `--force`.
- [x] Volver a correr el alta donde ya terminó, sin `--force`, se frena y no duplica usuarios ni la empresa.
- [x] `--force` no aparece en el asistente. Queda solo en el runbook de soporte, para rehacer un alta que sí terminó. No lo usa Forge ni el deploy.
- [x] El asistente se usa en el alta. El reemplazo que dispara el servicio queda para TR-006 y no muestra asistente.
- [x] No se crea la base física de una empresa. Sin Tailscale. Sin `dev-agent-token`.
- [ ] Test: alta `single` y alta `multi` que terminan dejan servicio en marcha, `tenancy` guardado y una fila en `pq_empresa`. En `multi`, si `nombre_bd` no existe, no queda servicio ni `appsettings.local.json`. Re-ejecutar sin `--force` no duplica. Una segunda corrida de oleada no vuelve a preguntar `tenancy`.

### Traza

| | |
|--|--|
| Archivos | `InstallGate`, `InstallSqlPhase`, `WizardForm`, `AppSettingsLocalWriter`, `CredentialValidator`, `InstallerSession`, `Program.cs` del instalador |
| Comandos | `dotnet test tests/PaqAgentInstaller.Tests` — 13 correctos |
| Notas | Sin `--force` no pisa un alta existente. Si falta `Sql/wave-pack.json`, no llama al servicio. En un alta nueva borra el json; con `--force` restaura el json anterior. `tenancy` se pregunta y se guarda. El recorrido de scripts es `WaveSqlRun` y el asistente todavía no lo llama |
| Pendientes | Aplicar diccionario y la empresa inicial, usuarios §8.8, y el alta `single`/`multi` contra un SQL real |
