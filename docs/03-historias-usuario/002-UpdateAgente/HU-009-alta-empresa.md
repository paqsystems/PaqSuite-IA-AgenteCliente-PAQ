# HU-009 — Dar de alta una empresa cuando hay varias

| Campo | Valor |
|-------|--------|
| Identificador | HU-009 |
| Estado | Pendiente de Revisión |
| Épica | 002-UpdateAgente |
| Prioridad | MUST |
| Roles | Usuario que opera el ABM de Empresas, PaqAgent |
| Dependencias | HU-001, HU-007. El cliente ya está en `tenancy=multi` |
| Clasificación | HU COMPLEJA |
| Repo de implementación | este (`PaqAgent`) y **PaqSuite-IA-TANGO** (el ABM dispara el trabajo) |
| SPEC | [SPEC-AGW-002](../../02-producto/SPEC-AGW-002-update-agente-y-esquema.md) F9, §8.7, S7, CA-S09, CA-S10, CA-S13, Q-S6, Q-S10, A1-H5, Q9 |
| B1 | 2026-12-07 — Lista para TR: Sí con observaciones |
| TR | [TR-009](../../04-tareas/002-UpdateAgente/TR-009-alta-empresa.md) — Pendiente de Revisión. El agente decide la fila; el ABM es TANGO |
| C1 | [c1-20261207-TR-009.md](../../08-control/c1-20261207-TR-009.md) — Apto con observaciones |

### Narrativa

Como **quien da de alta una empresa en el ABM** quiero **que el agente siembre la base que ya existe y anote la empresa**, para no escribir en el SQL del cliente desde AWS y para no adelantar esa empresa respecto de las que todavía están en una versión anterior.

### Alcance in

- No es una oleada. La base física ya existe.
- El ABM dispara el alta y no escribe en el SQL del cliente.
- El trabajo lleva `empresaId`, `traceId` y `nombreBd`. No lleva contraseña, cadena de conexión ni `appsettings.local.json`.
- El agente abre esa base con el usuario SQL del alta.
- Si la base no existe, no escribe nada.
- Siembra con la oleada que ya anuncia, no con una más nueva que el resto todavía no tiene.
- Si la siembra termina bien, inserta la fila en `pq_empresa` y escribe ahí `version_migration`.
- Si falla, no deja la fila a medias. El ABM no deja la empresa a medias.
- Si `empresas_conexion.version_migration` pide una versión posterior, esa empresa entra al mismo recorrido que las que faltan.
- Una segunda ejecución no duplica objetos. Hay 10 minutos. Al pasarlos, queda fallida.
- El nombre del trabajo sigue provisorio (`schema.seedEmpresa`).
- En MONO esta historia no aplica: no existe alta de empresa.

### Alcance out

- Crear la base física.
- Tocar usuarios o roles globales.
- Actualizar una empresa ya existente desde el ABM. Queda fuera de este SPEC.

### Criterios de aceptación

1. El trabajo trae `empresaId`, `traceId` y `nombreBd`, y no trae contraseña ni cadena de conexión.
2. Con una base inexistente, el agente no escribe.
3. Si la siembra termina bien, existe la fila en `pq_empresa` con `version_migration` de la oleada que el agente ya anunciaba.
4. Si la siembra falla, no queda la fila a medias.
5. Una segunda ejecución no duplica objetos.
6. La siembra no usa una versión más nueva que la que el agente ya anuncia.
7. A los 10 minutos la operación queda fallida y no se sigue esperando.

```gherkin
Feature: Alta de empresa
  Scenario: La siembra termina bien
    Given el cliente tiene varias empresas
    And la base nueva ya existe
    When el ABM dispara el alta con el nombre de esa base
    Then el agente siembra con la oleada que ya anuncia
    And inserta la fila en pq_empresa

  Scenario: La base no existe
    Given el nombre de base no existe
    When el agente recibe el alta
    Then no escribe

  Scenario: La siembra falla
    Given la base existe
    When el SQL de la siembra falla
    Then no queda una fila a medias en pq_empresa
```

### Reglas

1. El alta no toca usuarios ni roles globales.
2. Después de sembrada, si la versión pedida del cliente es posterior a la que el agente anunciaba, esa empresa entra al mismo recorrido que las que faltan.
3. Si el agente no tiene el handler, el resultado es unsupported y el ABM no deja la empresa a medias.
4. A los 10 minutos queda fallida y no se sigue esperando.
5. En MONO esta historia no se ejecuta.

### Supuestos

- El trabajo se llama `schema.seedEmpresa` mientras Q5 siga abierta.
- La base física ya fue creada por fuera de este circuito.

### Dudas y decisiones pendientes

- Q5: nombre final del trabajo. No bloquea si la TR usa el provisorio y lo marca.

### Veredicto B1

Lista para TR: **Sí con observaciones**. La observación es el nombre provisorio del trabajo.

