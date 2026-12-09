# TR-009 — Alta de empresa

| Campo | Valor |
|-------|--------|
| TR | TR-009 |
| Estado | Pendiente de Revisión |
| C1 | [c1-20261207-TR-009.md](../../08-control/c1-20261207-TR-009.md) — Apto con observaciones |
| HU | [HU-009](../../03-historias-usuario/002-UpdateAgente/HU-009-alta-empresa.md) |
| SPEC | SPEC-AGW-002 F9, §8.7, S7, CA-S09, CA-S10, CA-S13, Q-S6, Q-S10, A1-H5, Q9 |
| Repo | ambos. Este: `PaqAgent`, `PaqContracts`. TANGO: el ABM dispara el trabajo |
| Orden | 9 |
| Dependencia | TR-001, TR-004. El cliente ya está en `tenancy=multi` |
| D1 | [d1-20261208-TR-009.md](../../08-control/d1-20261208-TR-009.md) — confirmado al pedir D1 y D de todas |

### Decisiones cerradas (post-C1, 2026-12-07)

| ID | Decisión |
|----|----------|
| R1 | El alta escucha `schema.seedEmpresa`. No se reutiliza `company.provision` como cierre de Q5. |
| R2 | `TimeoutSeconds` = 600. Al cumplirse, el job termina `timeout`. Siembra fallida o base inexistente: `failed` y no escribe. No cambia el `updateStatus` de la oleada. |
| R4 | `success` solo cuando la fila quedó insertada con `version_migration` de la oleada ya anunciada. |
| R5 | Sin handler: `failed` y `errorCode=unsupported`. El ABM no deja la empresa a medias. |

### No cerrar

Q5. El trabajo se llama `schema.seedEmpresa` y queda marcado provisional. El comportamiento es el contrato `seedEmpresaNueva`. No se le pone otro nombre en esta TR.

### Tareas

**TANGO**

- [ ] El ABM de Empresas dispara el alta y no escribe en el SQL del cliente. No crea la base física. No toca usuarios ni roles globales. En MONO esta historia no se ejecuta.
- [x] El trabajo lleva `empresaId`, `traceId` y `nombreBd`. No lleva contraseña, cadena de conexión ni `appsettings.local.json`.
- [ ] Si el agente no tiene el handler, responde `failed` con `errorCode=unsupported` y el ABM no deja la empresa a medias (R5).
- [ ] A los 10 minutos (`TimeoutSeconds` = 600) el job termina `timeout` y no se sigue esperando. Si la siembra falla o la base no existe, el job termina `failed` y no escribe. El ABM no deja la empresa a medias. Esto no cambia el `updateStatus` de la oleada (R2).
- [ ] Actualizar una empresa ya existente desde el ABM queda fuera.

**Este repo**

- [ ] El agente abre `nombreBd` con el usuario SQL del alta, el que ya tiene guardado. Por el Gateway no viaja la contraseña.
- [x] Si la base no existe, no escribe nada.
- [x] Siembra con la oleada que ya anuncia (`waveVersion`), no con una más nueva.
- [x] Si la siembra termina bien, inserta la fila en `pq_empresa` y escribe ahí `version_migration` de esa oleada. Si falla, no deja la fila a medias.
- [x] Una segunda ejecución no duplica objetos.
- [ ] Si `empresas_conexion.version_migration` pide una versión posterior a la anunciada, esa empresa entra al mismo recorrido que las que faltan (TR-004).
- [ ] El Gateway reenvía por `agent_id` y no aplica reglas de oleada. Sin Tailscale. Sin `dev-agent-token`.
- [ ] Test: el payload no trae contraseña ni cadena; base inexistente no escribe; siembra exitosa inserta la fila con la oleada anunciada; siembra fallida no deja fila; la segunda ejecución no duplica; a los 10 minutos queda `failed`.

### Traza (este repo)

| | |
|--|--|
| Archivos | `SeedEmpresaPlan`, `WaveJobCoordinator`, `SqlWaveCompanyStore`. No se usa `company.provision` |
| Comandos | `dotnet test tests/PaqAgent.Tests --filter SeedEmpresaPlanTests` |
| Notas | El nombre es provisional (Q5). El test usa un almacén en memoria. En producción `NoPackCompanySeedRunner` responde que la siembra no está, así que no inserta hasta que el pack exista. 600 s está en `SeedEmpresaPlan` |
| Pendientes | Correr los scripts de siembra de la base `nombreBd` |

### Traza (TANGO)

| | |
|--|--|
| Archivos | Ninguno en este repo |
| Comandos | Ninguno |
| Notas | El ABM que dispara el job no se codeó acá |
| Pendientes | Disparar `schema.seedEmpresa` con `TimeoutSeconds` 600 y no dejar la empresa a medias si el agente responde `failed` o `unsupported` |
