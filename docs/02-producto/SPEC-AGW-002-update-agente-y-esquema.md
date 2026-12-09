# SPEC-AGW-002 — Actualización del agente y esquema SQL

| Campo | Valor |
|-------|--------|
| Identificador | SPEC-AGW-002 |
| Épica | `002-UpdateAgente` |
| Versión | 0.1 (Paso A) |
| Fecha | 2026-12-07 |
| Estado | **Pendiente** |
| Dependencia | [SPEC-AGW-001](SPEC-AGW-001-producto.md) (Fase 1 / caño). No reabre D1–D19 |
| Repos | Este (`PaqAgent`, `PaqAgentInstaller`, `PaqContracts`, `PaqGateway` mínimo, empaquetado). Contrato Laravel en **PaqSuite-IA-TANGO**. Familias PQ / matriz: **FRAMEWORK** (el exe embute una copia versionada) |
| HU / TR | [HU-001](../03-historias-usuario/002-UpdateAgente/HU-001-handshake-oleada.md) a [HU-009](../03-historias-usuario/002-UpdateAgente/HU-009-alta-empresa.md). [TR-001](../04-tareas/002-UpdateAgente/TR-001-handshake-oleada.md) a [TR-009](../04-tareas/002-UpdateAgente/TR-009-alta-empresa.md). D1 hecho. En este repo hay D parcial. TR-002 y TR-005 siguen Especificadas: el PHP es de TANGO |
| Insumos | [circuito-actualizacion-agente-funcional.md](circuito-actualizacion-agente-funcional.md), [insumo-spec-agw-002-update-agente.md](agente-gateway/insumo-spec-agw-002-update-agente.md), [circuito-objetos-sql-agente-funcional.md](circuito-objetos-sql-agente-funcional.md), [insumo-spec-agw-002-objetos-sql.md](agente-gateway/insumo-spec-agw-002-objetos-sql.md) |

Fuente canónica de Fase 2 (binario) y Fase 3 (objetos SQL). Si un relato, un insumo o un runbook contradicen este SPEC, manda este SPEC. Las preguntas de la §11 siguen abiertas: no se cierran en implementación.

Dos frentes, **un** SPEC, implementación por slices (§12):

| Frente | Qué cierra |
|--------|------------|
| **C — binario** | Cómo llega una versión nueva de `PaqAgent` a cada servidor, sin copiar `PaqAgent.dll` como circuito de producto |
| **A — esquema** | Quién aplica DDL, seeds y SP en el SQL del tenant cuando Laravel no tiene connection string |

---

## 1. Problema

PaqSuite vive en AWS. El agente es un servicio Windows en el servidor del cliente, al lado de SQL Server Tango. Cada oleada de operaciones exige un programa nuevo en **ese** servidor.

Hoy no hay canal de producto para:

- saber qué versión, qué oleada y qué esquema declara cada agente;
- impedir que el host mande una operación que ese agente no soporta o cuyo esquema no está listo;
- publicar `PaqAgentSetup.exe` versionado en el árbol D9, con SHA256 y manifiesto;
- disparar, con confirmación humana, la actualización de los tenants con `agent_id`;
- actualizar el programa **sin** pisar `appsettings.local.json` y **sin** volver a pedir token ni SQL;
- aplicar el paquete SQL de esa oleada en el cliente (install ≠ update).

Copiar `PaqAgent.dll` (o un delta de binarios) sobre `C:\PaqSystems\PaqAgent` es un atajo de laboratorio. **No** es el circuito acordado ni una HU de este SPEC. El procedimiento manual de soporte no escala a una flota.

En modo agente, Forge **no** puede `migrate` el SQL del tenant. Sin el frente A, el servicio puede quedar en línea y las pantallas rotas.

---

## 2. Solución

1. Las APIs entran por **oleadas** (un drop versionado), no de a una pantalla ni de a un fix.
2. Un único artefacto `PaqAgentSetup.exe` en el **mismo árbol D9** sirve para el alta y para el update. El exe reconoce si ya está instalado.
3. La oleada confirma **binario + esquema**. No hay botón staff “solo SQL” en esta versión del contrato.
4. El agente declara versión, el identificador de la oleada y el esquema aplicado. No envía la lista de operaciones (Q2). El host mira ese identificador en el catálogo de AWS y no envía el job de negocio si la operación no pertenece a esa oleada, o si el esquema no está listo. Error de producto estable. Sin fallback SQL.
5. Consola **staff en TANGO**, fuera del menú de usuarios, con confirmación explícita. Regla de producto: broadcast a las filas con agente habilitado. En la pantalla interactiva se puede filtrar por cliente.
6. Disparador alternativo: comando Artisan invocable desde Forge. Siempre broadcast total. No corre en cada Deploy de TANGO.
7. Catálogo en AWS: versión deseada de la oleada. Si el agente está en línea, se le avisa ahora. Si está apagado, el pedido queda pendiente y se aplica al reconectar, sin volver a confirmar ese cliente.
8. Upgrade disparado por el servicio: silencioso, no pisa `appsettings.local.json`, conserva identidad y SQL, y aplica el paquete SQL en modo update.
9. **Oleada 0** es runbook de soporte, una vez por instalación que todavía no entiende self-update. No es un botón de producto.
10. Self-update del binario y apply SQL son **runtime** del agente. No son operaciones de la whitelist de SP de negocio. El apply SQL sí ejecuta el T-SQL del paquete.

```text
Operador publica exe + sha256 + manifest (versión X)
        → confirma (pantalla staff o Artisan --confirm)
        → TANGO marca desired y avisa a los agent_id del lote
        → PaqGateway solo transporta
        → PaqAgent valida manifest y hash, corre PaqAgentSetup en upgrade quiet
        → el instalador reemplaza el programa, conserva el JSON local, aplica SQL update
        → heartbeat: agentVersion + schemaVersionApplied + id de oleada
```

---

## 3. Decisiones cerradas

Este SPEC no las reabre.

### 3.1 Frente C (binario)

| Id | Decisión |
|----|----------|
| C1 | Staff en TANGO. No hay app Laravel aparte ni ítem de menú de usuario |
| C2 | Broadcast total es la regla de producto |
| C3 | Filtro por cliente solo en la pantalla interactiva |
| C4 | Forge Command/Recipe dispara el mismo motor y siempre es total |
| C5 | El Deploy Script cotidiano de TANGO no actualiza agentes, salvo opt-in explícito de ese release (`AGENT_OLEADA` o equivalente). El opt-in es COULD |
| C6 | Árbol de descarga = D9: landing pública, sin login, sin token en la URL |
| C7 | Mismo exe para alta y update |
| C8 | El upgrade no pisa `appsettings.local.json` y no vuelve a pedir token ni SQL |
| C9 | El upgrade que dispara el servicio es silencioso (sesión 0: sin wizard) |
| C10 | Oleada 0 = soporte, una vez por instalación que no entiende self-update |
| C11 | Un agente offline no aborta el lote; queda pendiente hasta el heartbeat |
| C13 | Sin Tailscale, sin fallback SQL en modo agente, sin `dev-agent-token` |
| C14 | GitHub Releases no es canal de cliente. Espejo CI/ops interno permitido |
| C15 | Authenticode no es MUST en este corte (igual que D9 del MVP) |

### 3.2 Frente A (esquema)

| Id | Decisión |
|----|----------|
| S1 | En modo agente aplica el cliente (instalador o runner). Forge no migra el SQL remoto de ese tenant |
| S2 | Mismo `PaqAgentSetup.exe`. No hay un segundo instalador “de BD” |
| S3 | La oleada confirma binario + esquema. S3 reemplaza el hueco viejo “SQL después” |
| S4 | Install (fail-if-exists) ≠ update (idempotente, sin re-seed de users) |
| S5 | MULTI (`tenancy=multi`): diccionario + una empresa inicial en `PQ_EMPRESA`. El valor se lee de la configuración local |
| S6 | MULTI update: diccionario + todas las empresas habilitadas en `PQ_EMPRESA`, secuencial, hasta la versión deseada de `empresas_conexion` |
| S7 | MULTI alta empresa: no es oleada. Job de runtime, contrato `seedEmpresaNueva`. La BD física ya existe. Idempotente. No toca users ni rol globales. Se siembra con la oleada que el agente ya anuncia (Q-S10). Después entra al mismo recorrido hacia la versión de `empresas_conexion` |
| S8 | MONO (`tenancy=single`): seguridad, config y negocio en la única BD. MONO update: insert/update. Sin alta de empresa. El valor se lee de la configuración local y no se vuelve a preguntar en cada oleada (A1-H2) |
| S9 | Diccionario fail-fast. Empresas secuencial. Abortar y reportar la empresa fallida. En el mismo ciclo hay una segunda pasada, solo para las que no llegaron (Q-S9). Si vuelve a fallar, no se reintenta en cada heartbeat: la próxima chance automática es al reconectar. Confirmar de nuevo la oleada abre otro ciclo |
| S10 | En update, `pq_parametros_gral` solo cambia caption/tooltip. Nunca `valor_*` |
| S11 | El paquete trae el Framework GEN completo. Tango en modo agente se trata como producto completo mientras Q-S3 siga abierta |
| S12 | Los SP pueden instalarse aunque el módulo no esté contratado. Menús y parámetros siguen el contrato GEN-24 |
| S13 | El upgrade no pide de nuevo el usuario SQL ni pisa `appsettings.local.json` |
| S14 | El runner de esquema no es un job de la whitelist de SP de negocio |
| S15 | Sin Tailscale, sin fallback SQL en modo agente, sin `dev-agent-token` |
| S16 | La oleada 0, al correr el exe nuevo, aplica también el SQL pendiente |

Siguen vigentes de Fase 1: D9 (artefacto y canal), heartbeat con `agentVersion` y `schemaVersionApplied`, un agente activo por tenant (D13), `appsettings.local.json` fuera de git.

---

## 4. Actores

| Actor | Rol |
|-------|-----|
| Operador PaqSystems | Publica el artefacto D9. Confirma la oleada (pantalla o Forge). Lee el tablero |
| Administrador del servidor del cliente | Solo el alta inicial y la oleada 0 |
| Usuario de PaqSuite | No opera el update. En MULTI, el ABM de empresas dispara la siembra vía host → agente |
| TANGO (Laravel) | Catálogo desired + status. Pantalla staff. Artisan. Handshake antes de `sendJob`. No migra el SQL del tenant con agente |
| PaqGateway | Transporta el job o el hint. No decide versiones ni interpreta T-SQL |
| PaqAgent | Declara versión, id de oleada y esquema. Aplica self-update y el runner |
| PaqAgentSetup | Install vs upgrade. Payload embebido (D9): programa + paquete SQL |
| Host sin `agent_id` | Sigue GEN-18 en el host (Artisan). Fuera de este runner |

---

## 5. Alcance

### 5.1 Entra

**Binario**

- Modelo de oleada (Q2 y Q8 cerradas): un solo identificador, el semver del instalador (`1.4.0`). El agente declara solo ese id. En AWS, esa fila se abre en el exe (url y sha256), el `schemaVersion` y el conjunto de operaciones.
- Handshake antes de `sendJob`.
- Manifest de descarga (`version`, `sha256`, `url`, `schemaVersion`) + landing D9 + servir el exe (TANGO).
- Catálogo AWS: versión deseada de la oleada y estado por `agent_id`.
- Pantalla staff: listado, filtro por cliente, confirmación, tablero (`applied` / `pending-offline` / `failed`, y el estado de esquema).
- Artisan invocable desde Forge: misma operación, broadcast total, confirmación por flags.
- Runtime de self-update (nombre de trabajo provisional `agent.selfUpdate`, Q5) y catch-up en el heartbeat si desired ≠ actual.
- Instalador: detección install vs upgrade; upgrade silencioso; no borrar el JSON local.
- Oleada 0 documentada como runbook, no como acción de la pantalla.
- Fallo parcial, timeout propio del update, hash mismatch, agente que todavía no entiende self-update.

**Esquema**

- Paquete SQL embebido: `dictionary/`, `company/`, seeds `install` vs `update`, orden, checksums, `schemaVersion`.
- Install (wizard, no quiet): diccionario + una empresa; fail-if-exists; users admin/PQ, Supervisor, permisos, menús, parámetros, SP y tablas Framework. `--force` no aparece en el asistente. Solo está en el runbook de soporte, para rehacer un alta que ya existe. No lo usa Forge ni el deploy.
- Update (quiet cuando lo dispara el servicio): diccionario + empresas habilitadas; sin re-seed de users; parámetros solo meta.
- Job de alta empresa MULTI (nombre provisional `schema.seedEmpresa`): contrato `seedEmpresaNueva`.
- Heartbeat ya existente: `schemaVersionApplied`, más el id de oleada. Hasta que el esquema de la oleada nueva está listo, el agente sigue declarando la oleada anterior.
- Familias de objetos (inventario, no DDL fila a fila): seguridad, `pq_menus`, `pq_parametros_gral`, componentes Framework, users/rol/permisos, SP `PAQ_*` / `pq_sp_*`, tablas de trabajo de módulos.
- Dual-path: sin `agent_id`, el dueño sigue siendo GEN-18 en el host.

### 5.2 No entra

- Copiar `PaqAgent.dll` o un publish suelto como procedimiento de flota o de lab “oficial”.
- Usuarios del tenant disparando el update.
- Cada Deploy de TANGO actualizando agentes (salvo el COULD de opt-in).
- Auto-update sin confirmación humana de la oleada. El agente no mira GitHub por su cuenta.
- N agentes por tenant (sigue D13).
- Redis, escalado del Gateway, Authenticode como MUST.
- Zip o SFX de cara al cliente. Token en la URL. Tailscale. Fallback SQL en modo agente. `dev-agent-token`.
- Reabrir el caño de SPEC-AGW-001.
- Forge `migrate` contra el SQL del tenant en modo agente.
- Crear la BD física de una empresa nueva.
- ABM de la matriz `PQ_INSTALACION_*` en el cliente.
- Re-seed de passwords `admin` / `PQ` en cada oleada.
- SQL libre desde el agente en jobs de negocio.
- Pixel del ABM de empresas.
- Desde el ABM de empresas, disparar la actualización de una sola empresa. Queda anotado para más adelante. No entra en este SPEC.
- Vault de passwords SQL.
- Dispatcher genérico operación→SP como parte de este circuito.

### 5.3 Should / Could

| Prioridad | Ítem |
|-----------|------|
| SHOULD | Pin versionado `…/agente/{version}/PaqAgentSetup.exe` además del “vigente” |
| SHOULD | Allowlist del host de descarga en el agente. No bajar de una URL arbitraria del payload |
| SHOULD | El filtro de la pantalla incluye un piloto de lab antes del primer broadcast total |
| SHOULD | El tablero staff muestra `schemaVersion` además de `agentVersion` |
| SHOULD | Usuario SQL de runtime (`EXEC`) distinto del usuario de install/update (DDL), si se cierra Q-S1. Este SPEC no inventa la segunda cuenta |
| SHOULD | Dry-run o listado de scripts pendientes en diagnostics |
| COULD | Opt-in `AGENT_OLEADA` al final de un Deploy TANGO que exija esa oleada |
| COULD | Semáforo de soporte (no de usuario final) “agente desactualizado” |
| COULD | Overlay GEN-24 por cliente si Tango deja de ser producto completo |
| COULD | Journal local: aplicar solo scripts cuyo checksum no esté registrado |

---

## 6. Repos

| Recorte | Repo |
|---------|------|
| Heartbeat de capacidades, self-update, catch-up, runner SQL, journal | Este |
| Detección install / upgrade y flags silenciosos | Este (`PaqAgentInstaller`) |
| DTO de heartbeat, job de update, job de alta empresa, constantes | Este (`PaqContracts`) |
| Ruteo del job o hint, sin lógica de oleada | Este (`PaqGateway`, mínimo) |
| `pack-installer.ps1` + SHA256 + carpeta SQL embebida | Este |
| Landing D9, manifest, storage del exe, pantalla staff, Artisan, catálogo, handshake | **TANGO** |
| Familias PQ / SP de Framework (origen) | **FRAMEWORK**, con el mismo manifiesto que un host aplica en modo directo. El exe embute ese pack de la oleada |
| Matriz y export de seeders (GEN-24) | FRAMEWORK + ops PAQSYSTEMS dev. El artefacto entra al pack |
| Ops de negocio nuevas de cada oleada | TANGO + Framework según esa oleada. Fuera de este SPEC, salvo que el handshake las liste |

---

## 7. Flujos

### F1 — Instalación nueva

Landing pública → el administrador verifica SHA256 → exe en modo **install** → JSON local + prueba de Gateway → paquete SQL de install (diccionario + una empresa) → servicio Running. No usa la pantalla staff ni el Artisan de oleada. Si el SQL de install falla, no se crea el servicio y no queda `appsettings.local.json`. El alta no existe: el asistente se puede volver a correr sin `--force`. `--force` queda para rehacer un alta que sí terminó, y solo en el runbook de soporte.

### F2 — Publicar oleada

Exe + `.sha256` + `manifest.json` alineados a la versión X. Prohibido el broadcast si el manifest no coincide con X.

### F3 — Disparo pantalla staff

Operador del deploy único `tango.paqsystems.com` abre la ruta interna, fuera del menú de empresas. Ese deploy atiende a los 50 clientes. Ve la flota, puede filtrar por un `cliente` y confirma la versión X. El sistema marca desired y recorre los `agent_id` del filtro o todos los habilitados. Entran las mismas personas que operan ese sitio en Forge. Un usuario de cualquiera de esos clientes no entra. Este SPEC no inventa un rol ni un slug: la ruta queda en TANGO, fuera del menú, con ese guard (Q1, 2026-12-07).

### F4 — Disparo Forge

Artisan con versión y `--confirm` (nombre = Q5). Sin `--confirm` o sin versión: no-op. Siempre total. No vive en el Deploy Script por defecto.

### F5 — Agente en línea

Recibe `{ version, url, sha256, traceId }` al confirmar la oleada, porque está en línea → baja el manifest → valida versión y hash → upgrade silencioso → runner SQL en modo update → heartbeat nuevo. Hash mismatch: no reemplaza binarios, no aplica SQL, status `failed`, JSON intacto. Si el exe ya fue reemplazado y el SQL de update falla, el programa nuevo permanece, la oleada queda `failed` y el agente sigue anunciando la oleada anterior. No se revierte el exe.

### F6 — Agente apagado

El lote sigue. Status `pending-offline`. Al conectarse (heartbeat), si la versión de `empresas_conexion` no es la oleada que tiene lista y el binario ya entiende self-update, aplica F5 sin re-confirmar ese cliente. Lo mismo para un agente que se instala después de confirmada la oleada: en la primera conexión se entera y se actualiza. Si no entiende self-update: oleada 0; no hay loop de jobs de negocio. El Deploy Script cotidiano de TANGO no es este disparo (C5).

### F7 — Handshake

Antes de `sendJob(operation)`: la operación pertenece a la oleada que el agente declaró **y** el esquema de esa oleada está listo. El catálogo de AWS dice qué operaciones trae cada oleada. Si no: no se llama al Gateway para esa op. La API responde `AGENT_WAVE_PENDING`. No se reutiliza `AGENT_OFFLINE`, `AGENT_TIMEOUT` ni `AGENT_AUTH_FAILED`. Sin fallback SQL.

### F8 — Oleada 0

Runbook: detener el servicio, correr el exe nuevo (upgrade interactivo o quiet) o reemplazar binarios **sin** borrar el JSON, aplicar el SQL pendiente, arrancar, verificar online + handshake. No es una acción automática de la pantalla staff.

### F9 — Alta empresa MULTI

El ABM de Empresas de Tango dispara el alta. No escribe en el SQL del cliente. Manda un job al agente (`empresaId`, `traceId`, `nombreBd`) → el agente abre esa base con el usuario SQL del alta y corre `seedEmpresaNueva` con la oleada que ya anuncia, no con una versión más nueva que el resto todavía no tiene. Si la siembra termina bien, el agente inserta la fila en `pq_empresa` y escribe ahí `version_migration`. Si falla, no deja la fila a medias. Por el Gateway no viajan la contraseña ni la cadena de conexión. BD ausente: abort sin escribir. Segunda ejecución: no duplica. Si `empresas_conexion.version_migration` pide una versión posterior, esa empresa entra al mismo recorrido que las que faltan (A1-H5, 2026-12-07).

### F10 — Tenant sin agente

No usa este runner. GEN-18 en el host.

### F11 — Ingreso durante la oleada

El login no se bloquea. El selector muestra todas las empresas a las que el usuario tiene acceso, también las que todavía no terminaron. Cada empresa guarda en `pq_empresa.version_migration` la versión que tiene instalada. Si elige una cuyo valor no es el `version_migration` de `empresas_conexion`, el host consulta al agente en ese momento, muestra un aviso y cancela el ingreso. No la oculta. Cuando el SQL de esa empresa termina bien, el agente escribe ahí la versión y elegirla entra. Una empresa que falló la segunda pasada sigue dando aviso hasta que el recorrido le escriba la versión. La columna de `pq_empresa` la crea FRAMEWORK si no existe (CC #23).

Las pantallas nuevas de la oleada, para el cliente, siguen el anuncio del agente: aparecen cuando todas las empresas habilitadas llegaron. No se avisa empresa por empresa.

---

## 8. Contratos

JSON y propiedades en **camelCase**. Los nombres de operación y de Artisan marcados abajo son provisionales (Q5).

### 8.1 Manifest público

| Campo | Obligatorio | Nota |
|-------|-------------|------|
| `version` | Sí | Semver del artefacto y, a la vez, identificador de la oleada (Q8). No hay una etiqueta aparte |
| `sha256` | Sí | Del exe |
| `url` | Sí | HTTPS del exe, mismo árbol D9. Host exacto = Q-D9-1. Placeholder vigente: `https://<host-tango>/descargas/agente` |
| `schemaVersion` | Sí | Esquema de esa oleada. Campo propio del catálogo. En un drop que publica programa y esquema juntos puede repetir el mismo string (`1.4.0`) |
| `releasedAt` | No | |

Landing humana: versión, fecha, SHA256, instructivo, botón. URL sin token.

### 8.2 Catálogo AWS

No vive en el SQL del cliente.

- Ficha de la oleada (`1.4.0`): exe, sha256, `schemaVersion` y operaciones. Es un catálogo de publicaciones, no una fila por cliente.
- Por cliente hay **una** fila en `empresas_conexion` (Q3 cerrada). La versión deseada está en `version_migration`, el mismo nombre que en `pq_empresa` (A1-H7). En esta fila es la oleada pedida para todo el cliente. En `pq_empresa` es la versión ya instalada en esa empresa. No hay una fila por empresa de Tango, ni una tabla nueva para el pedido del cliente.
- `PQ_EMPRESA` está en el SQL del cliente y puede tener varias empresas. El agente las pone al día con `empresas_conexion.version_migration`. Si una empresa no llega, el agente la informa. En el mismo ciclo hay una segunda pasada, solo para las que no llegaron. Si vuelve a fallar, no se reintenta en cada heartbeat: la próxima chance automática es al reconectar (Q-S9).
- En la misma fila de `empresas_conexion` se muestran también `agentVersion`, `waveVersion`, `schemaVersionApplied` y `updateStatus`. `last_seen_at` ya existe como auditoría. El online lo decide el Gateway (D16).

`updateStatus` del tablero, valores de producto ya nombrados en el relato: `applied`, `pending-offline`, `failed`. El estado degradado de esquema se nombra en Q-S7; no se inventa una lista cerrada extra.

### 8.3 Heartbeat

`AgentHeartbeat` ya tiene `agentId`, `clientId`, `agentVersion`, `schemaVersionApplied`, `readiness`, `timestampUtc`.

Agregar:

- `waveVersion`: id de la oleada lista (Q2, Q8 y A1-H6). Es el semver, por ejemplo `1.4.0`. No es `agentVersion` ni `schemaVersionApplied`, no es una lista de operaciones y no es un apodo aparte;
- ack opcional de desired aplicado.

`agentVersion` es el exe que está corriendo. `schemaVersionApplied` es el esquema que quedó aplicado. Los dos son datos de soporte y pueden diferir. El id de oleada que el agente anuncia pasa al semver nuevo solo cuando el programa y el esquema de esa oleada están listos. Hasta entonces sigue anunciando la oleada anterior, y el host no ofrece las operaciones nuevas.

Wire protocol (Q4 cerrada el 2026-12-07). Las dos vías:

- Al confirmar la oleada (pantalla staff o Artisan), se avisa ya a los agentes en línea, con `{ version, url, sha256, traceId }`.
- Al conectarse, el agente apagado o instalado después se entera si la versión de `empresas_conexion` no es la oleada que tiene lista, y se actualiza sin una nueva confirmación.

El Deploy Script cotidiano de TANGO no avisa (C5). El nombre del método SignalR del aviso inmediato sigue provisional (Q5).

### 8.4 Aviso de update (runtime)

Payload mínimo: `version`, `url`, `sha256`, `traceId`.

- SHOULD: rechazar `url` cuyo host no sea el D9 configurado.
- Timeout de la oleada (descarga, reemplazo y SQL de las empresas): 30 minutos. Timeout de `seedEmpresaNueva`: 10 minutos. Tamaño máximo del exe: 200 MB (Q9, 2026-12-07). Al pasar cualquiera de esos techos, queda `failed` y no se sigue esperando.
- Agente sin handler: resultado unsupported. Status `failed`. No reintentar en caliente como si fuera una op de clientes.

Nombre provisional del trabajo: `agent.selfUpdate`.

### 8.5 Handshake del host

Condición para llamar al Gateway: la operación pertenece a la oleada declarada por el agente **y** el esquema de esa oleada está listo. Si falta alguna, la API de producto responde `AGENT_WAVE_PENDING` y no hay SQL directo.

### 8.6 Paquete SQL embebido

- `schemaVersion`.
- Listas ordenadas `dictionary[]` y `company[]` (path + sha256).
- Seeds etiquetados `install` o `update`. Update no incluye users.
- Mapa módulo → scripts: opcional (GEN-24).

Journal local de scripts aplicados + checksum (tabla o archivo = Q-S5). Re-ejecutar update es seguro.

Los scripts actuales en `src/PaqAgent/Sql/` son el núcleo `PAQ_*`. El paquete de la oleada incluye además el SQL de FRAMEWORK. FRAMEWORK es un proyecto más, como los hosts: su SQL entra por el mismo manifiesto que un host ya aplica en modo directo (`framework-{semver}.json` junto al manifiesto del proyecto). El exe embute ese pack. No hay un volcado aparte ni una segunda copia del DDL GEN en este repo. El agente lo aplica en el SQL del cliente con el mismo orden (diccionario, luego empresas) y la misma idempotencia por checksum (Q-S4, 2026-12-07).

### 8.7 Job de alta empresa

Nombre provisional: `schema.seedEmpresa`. Payload: `empresaId`, `traceId` y `nombreBd`. El ABM dispara el alta y no escribe en el SQL del cliente. El agente usa el usuario SQL del alta, siembra la base y, si termina bien, inserta la fila en `pq_empresa`. Si falla, no deja la fila a medias. Por el Gateway no viajan la contraseña, la cadena de conexión ni `appsettings.local.json` (Q-S6 y A1-H5, 2026-12-07). Timeout: 10 minutos. Agente sin handler: unsupported; el ABM no deja la empresa a medias.

### 8.8 Users de install

Solo en install. Alineado a GEN-18: `admin` / `Paqsystems`; `PQ` / `PaqSystems26*`; `firstLogin` = no. El algoritmo de hash es el que ya usa el producto / `PAQ_Auth_Login`. Este SPEC no inventa otro.

---

## 9. Criterios de aceptación

### 9.1 Binario

| CA | Verificable |
|----|-------------|
| CA-01 | La landing D9 sirve exe + sha256 + manifest. La URL no lleva token |
| CA-02 | Alta nueva: exe en modo install; JSON creado; servicio Running |
| CA-16 | Si el SQL de un alta nueva falla, no se crea el servicio y no queda `appsettings.local.json`. El asistente se puede volver a correr sin `--force` |
| CA-17 | Si el SQL de update falla con el exe ya reemplazado, el programa nuevo permanece, la oleada queda `failed` y el agente sigue anunciando la oleada anterior. No se revierte el exe |
| CA-03 | Upgrade: JSON intacto; servicio Running; `agentVersion` = X |
| CA-04 | Hash distinto: no reemplaza binarios; status `failed`; JSON intacto; no corre el SQL de la oleada |
| CA-05 | Un usuario de cualquiera de los clientes no entra a la pantalla. Sí entra quien opera el sitio Forge de `tango.paqsystems.com`. No se crea un rol nuevo |
| CA-06 | Staff sin confirmar no marca desired ni avisa agentes |
| CA-07 | Staff con filtro de un `cliente` no toca otros `agent_id` |
| CA-08 | Staff sin filtro recorre todos los `agent_id` habilitados |
| CA-09 | Artisan sin `--confirm` es no-op. Con confirmación y versión, el lote es total |
| CA-10 | Un Deploy TANGO sin opt-in de oleada no avisa agentes |
| CA-11 | Offline queda `pending-offline`. Al reconectar, si el binario ya sabe actualizarse, aplica X (programa y SQL pendiente) |
| CA-12 | Un `failed` no detiene el resto del lote |
| CA-13 | El host no envía una operación que no pertenece a la oleada declarada por el agente, ni cuando el esquema de esa oleada no está listo. Responde `AGENT_WAVE_PENDING`. Sin fallback SQL |
| CA-14 | Wizard solo en install o upgrade interactivo. El servicio usa quiet |
| CA-15 | Oleada 0 está documentada y no es una acción automática de la pantalla |

### 9.2 Esquema

| CA | Verificable |
|----|-------------|
| CA-S01 | Install nuevo: diccionario + exactamente una `pq_empresa`; Supervisor; admin y PQ; permisos |
| CA-S02 | Re-ejecutar install sin `--force` hace fail-if-exists y no duplica users ni empresa. `--force` no está en el asistente: solo en el runbook de soporte |
| CA-S03 | Update no cambia passwords ni recrea la empresa inicial |
| CA-S04 | Update MULTI recorre empresas con `Habilita` (o `habilita`) en 1 y no toca las demás |
| CA-S05 | En update, `valor_*` de un parámetro personalizado permanece. Caption y tooltip pueden cambiar |
| CA-S06 | Fallo en diccionario: aborta, no recorre empresas, readiness ≠ esquema listo |
| CA-S07 | Fallo en la empresa k: aborta el lote, reporta cuál y deja documentado el diccionario ya aplicado. En el mismo ciclo hay una segunda pasada solo para las empresas que no llegaron. Si esa también falla, no se insiste en cada heartbeat; la próxima chance automática es al reconectar |
| CA-S08 | Upgrade quiet no muestra wizard ni pide SQL de nuevo |
| CA-S09 | `seedEmpresaNueva` con BD inexistente aborta sin escribir. El job trae `empresaId`, `traceId` y `nombreBd`. No trae contraseña ni cadena de conexión |
| CA-S10 | Una segunda `seedEmpresaNueva` no duplica objetos. La siembra usa la oleada que el agente ya anuncia. Si la fila del cliente pide una versión posterior, esa empresa queda en el mismo recorrido |
| CA-S11 | El host en modo agente no llama migrate ni SQL directo para estas familias |
| CA-S12 | El handshake no envía una op de la oleada nueva si el esquema no está listo |
| CA-S13 | MONO: una sola BD recibe install y update. No existe alta de empresa |
| CA-S14 | El paquete de la oleada X incluye los scripts `PAQ_*` de esa oleada, idempotentes |
| CA-S15 | Tenant sin `agent_id`: este runner no es el camino |
| CA-S16 | Durante la oleada el login sigue. El selector muestra todas las empresas del usuario. Elegir una cuyo `pq_empresa.version_migration` no es el `empresas_conexion.version_migration` muestra aviso y cancela el ingreso |

---

## 10. Riesgos

| Riesgo | Nota |
|--------|------|
| Huevo y gallina | Self-update exige oleada 0. El binario actual no entiende el aviso |
| Sesión 0 | Un upgrade con UI falla. MUST quiet |
| Acoplar Deploy PHP a Windows | Prohibido por defecto (C5) |
| Exe publicado ≠ versión confirmada | MUST validar manifest vs X |
| Job de update en la whitelist de SP | Prohibido. Es runtime |
| URL arbitraria en el job | Allowlist D9 (SHOULD) |
| Timeout de jobs de negocio | La oleada espera hasta 30 minutos. La siembra de una empresa, hasta 10 minutos. El exe no pasa de 200 MB |
| Capacidades viejas | Heartbeat 30 s. El host usa el último reportado |
| Binario nuevo + esquema viejo | Si el SQL de update falla con el exe ya reemplazado, el programa nuevo permanece y la oleada queda `failed`. El agente sigue declarando la oleada anterior hasta que el esquema está listo. No se revierte el exe (A1-H4) |
| Permisos SQL del wizard | DDL vs `EXEC`. Q-S1 |
| Copiar migrate de Laravel | El paquete es T-SQL. Eloquent no corre en el runner |
| Dos aplicadores | Mismos SP; host (sin agente) y agente (con agente) |

---

## 11. Preguntas

### Cerradas

| Id | Decisión |
|----|----------|
| Q2 | 2026-12-07. El agente declara **solo el identificador de la oleada**. No envía la lista de operaciones. El catálogo en AWS dice qué operaciones trae esa oleada. Hasta que el esquema de la oleada nueva está listo, el agente sigue declarando la oleada anterior. |
| Q8 | 2026-12-07. Ese identificador **es el semver del instalador** (`1.4.0`). No hay etiqueta aparte. En AWS la ficha de la oleada se abre en exe (url, sha256), `schemaVersion` y operaciones. `schemaVersion` es un campo propio; puede repetir el mismo string. `agentVersion` y `schemaVersionApplied` siguen informando el exe que corre y el esquema aplicado, aunque la oleada anunciada siga siendo la anterior. |
| Q3 | 2026-12-07. `empresas_conexion` tiene **una fila por cliente**. La versión de oleada deseada vive en esa fila. `PQ_EMPRESA` (varias empresas, en el SQL del cliente) se pone al día con esa versión. No se abre una tabla nueva para el pedido del cliente. |
| Q-S10 | 2026-12-07. Una empresa nueva se siembra con la oleada que el agente **ya anuncia** (la que está lista). No se adelanta a las empresas que todavía no llegaron a la versión de `empresas_conexion`. Después entra en ese mismo recorrido. |
| Q-S9 | 2026-12-07. Una segunda pasada en el mismo ciclo, solo para las empresas que no llegaron. Si vuelve a fallar, no se reintenta en cada heartbeat. La próxima chance automática es al reconectar. Confirmar de nuevo la oleada abre otro ciclo. |
| Q4 | 2026-12-07. Las dos vías. Al confirmar la oleada se avisa ya a los que están en línea. Al conectarse se entera el que estaba apagado y el que se instaló después, si la versión de la fila no es la oleada que tiene lista. El Deploy Script cotidiano de TANGO no avisa (C5). |
| Q9 | 2026-12-07. Oleada: 30 minutos. Empresa nueva: 10 minutos. Exe: 200 MB. Al pasar el techo, `failed` y no se sigue esperando. |
| Q-S11 | 2026-12-07. Durante la oleada el login no se bloquea. El selector muestra todas las empresas a las que el usuario tiene acceso. Si elige una que todavía no terminó, aviso y se cancela el ingreso. No se ocultan. Actualizar una empresa desde el ABM queda fuera de este SPEC. |
| A1-H1 | 2026-12-07. Si el host no llama al Gateway porque la operación no está en la oleada anunciada o el esquema no está listo, el código es `AGENT_WAVE_PENDING`. Uno solo para las dos causas. |
| A1-H2 | 2026-12-07. MONO y MULTI se leen de `tenancy` en la configuración local: `single` o `multi`. No se vuelve a preguntar en cada oleada. |
| Q-S2 | 2026-12-07. Empresa activa = columna `Habilita` (si no está, `habilita`) con valor 1. No indica si la empresa ya recibió la oleada. |
| Q-S12 | 2026-12-07. `pq_empresa.version_migration` guarda la versión instalada en esa empresa (el semver, por ejemplo `1.4.0`). Vacía o anterior = no está al día. Al terminar bien el SQL de esa empresa, el agente la escribe. La columna, si falta, la agrega FRAMEWORK (CC #23 de `00-ControlCalidad-PQ`). |
| Q-S8 | 2026-12-07. `--force` del instalador de Windows solo está en el runbook de soporte. El asistente del cliente no lo muestra. No es el `migrate --force` de Forge ni corre con el deploy. |
| A1-H3 | 2026-12-07. Si el SQL de un alta nueva falla, no queda instalación: no se crea el servicio y no queda `appsettings.local.json`. El asistente se puede volver a correr sin `--force`. |
| A1-H4 | 2026-12-07. Si el SQL de update falla con el exe ya reemplazado, el programa nuevo permanece y la oleada queda `failed`. El agente sigue anunciando la oleada anterior. No se revierte el exe. El reintento es la segunda pasada y, si vuelve a fallar, al reconectar. |
| Q-S6 | 2026-12-07. El job de alta trae `empresaId`, `traceId` y `nombreBd`. El agente abre esa base con el usuario SQL del alta. Por el Gateway no viajan la contraseña, la cadena de conexión ni `appsettings.local.json`. |
| Q-S4 | 2026-12-07. FRAMEWORK es un proyecto más, como los hosts. Su SQL entra por el mismo manifiesto (`framework-{semver}.json` + el manifiesto del proyecto). El exe embute ese pack. No hay un volcado aparte ni una segunda copia del DDL GEN en este repo. El agente lo aplica como el host en modo directo: diccionario, luego empresas, idempotente por checksum. |
| Q1 | 2026-12-07. Una sola pantalla en el deploy único `tango.paqsystems.com`, que atiende a los 50 clientes. Ruta interna, fuera del menú de empresas. La abren las mismas personas que operan ese sitio en Forge, y el comando Artisan de ese sitio es la misma confirmación sin pantalla. Un usuario de cliente no entra. No se inventa un rol ni un slug. |
| A1-H6 | 2026-12-07. El heartbeat agrega `waveVersion`: el semver de la oleada que el agente ya tiene lista. No es `agentVersion` ni `schemaVersionApplied`. |
| A1-H7 | 2026-12-07. `empresas_conexion.version_migration` guarda la oleada pedida para el cliente. Mismo nombre que `pq_empresa.version_migration`, que guarda la versión ya instalada en esa empresa. |
| A1-H5 | 2026-12-07. El ABM de Empresas dispara el alta y no escribe en el SQL del cliente. El agente inserta la fila en `pq_empresa` cuando la siembra termina bien. Si falla, no deja la fila a medias. |

### Abiertas

No se inventan en implementación. A1 las clasifica (`bloquea` / `no bloquea`).

| Id | Pregunta |
|----|----------|
| Q-D9-1 | Host y path exactos de la landing. Placeholder: `https://<host-tango>/descargas/agente`. No bloquea el diseño; bloquea el doc de publicación |
| Q5 | Nombre final del Artisan, de `agent.selfUpdate` y de `schema.seedEmpresa` |
| Q6 | Storage del exe: disco Forge del site TANGO, S3, o redirect. D9 ya permite Forge o S3 |
| Q7 | ¿`activo=0` entra al broadcast? Este SPEC, hasta cerrarlo, incluye **solo agentes habilitados** |
| Q-S1 | ¿El mismo login SQL sirve para DDL del wizard y para `EXEC` de runtime? |
| Q-S3 | ¿Tango agente es siempre producto completo o hay overlay GEN-24 por `agent_id`? Supuesto de trabajo: completo |
| Q-S5 | Journal: tabla o archivo |
| Q-S7 | Strings canónicos de `readiness` (`schema_ready`, `degraded`, u otros) |

---

## 12. Slices

Orden de valor para HU futuras. El código del slice 1 puede existir antes que el runner completo. El contrato de la oleada igual reserva el paquete SQL.

1. Handshake + oleada en el contrato (versión de programa **y** de esquema). En lab, el SQL puede seguir aplicándose a mano.
2. Árbol D9 + manifest, con `schemaVersion`. Q-D9-1 puede seguir en placeholder.
3. Instalador dual (install vs upgrade quiet) con fase SQL. El runner v1 puede limitarse a los `PAQ_*` ya versionados.
4. Runner install/update de familias PQ GEN + journal.
5. Catálogo desired + pantalla staff + Artisan, con tablero de esquema.
6. Self-update (F5/F6) que dispara el update SQL.
7. `schema.seedEmpresa` (MULTI).

---

## 13. Trazabilidad

- [SPEC-AGW-001](SPEC-AGW-001-producto.md) §4 / D5 y §5.1 / D9.
- [decisiones-tecnicas.md](decisiones-tecnicas.md) D9, D13.
- [fases-roadmap.md](fases-roadmap.md) Fase 2 y Fase 3.
- [urls-deploy.md](../06-operacion/urls-deploy.md), [empaquetado-instalador.md](../06-operacion/empaquetado-instalador.md), [instalacion-agente.md](../06-operacion/instalacion-agente.md).
- `AgentHeartbeat` en `src/PaqContracts/Contracts.cs` (`agentVersion`, `schemaVersionApplied`).
- Scripts `src/PaqAgent/Sql/`.
- Framework (alineación, no copia ciega): GEN-18 (`18-instalacion-y-actualizacion.md`, `SPEC-001-18`, `seedEmpresaNueva`) y GEN-24. Doc 34 del Framework es el orquestador del host; este SPEC es el canal del agente.
- [actualizacion-agentes-release-train.md](actualizacion-agentes-release-train.md) describe el bundle de compatibilidad. No sustituye este SPEC.

---

## 14. Este paso

Paso A escrito. A0 publicado en Jira: [PIATANGO-543](https://paqsystems.atlassian.net/browse/PIATANGO-543), columna SPEC (2026-12-07). A1, tercera pasada: Apto con observaciones (`docs/08-control/a1-20261207-SPEC-AGW-002.md`). Paso B: nueve HU en [002-UpdateAgente](../03-historias-usuario/002-UpdateAgente/README.md), estado Pendiente. Paso B1 (2026-12-07): las nueve están listas para TR; varias, con observaciones que no cierran Q5, Q6, Q-D9-1, Q-S1, Q-S3, Q-S5 ni Q-S7. Paso C (2026-12-07): [TR-001](../04-tareas/002-UpdateAgente/TR-001-handshake-oleada.md) a [TR-009](../04-tareas/002-UpdateAgente/TR-009-alta-empresa.md). Paso C1 (2026-12-08): las nueve TR están Especificadas. R1 de TR-003 quedó confirmada: en el alta se pregunta una vez `single` o `multi`; con varias, `sql.database` es el diccionario y la empresa inicial sale del seed. Sin código. No se implementa hasta C1 apto del recorte que se vaya a codear. Relato humano: [circuito-humano-instalacion-y-actualizacion.md](circuito-humano-instalacion-y-actualizacion.md).
