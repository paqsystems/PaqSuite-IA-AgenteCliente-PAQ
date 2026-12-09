# HU-003 — Instalar un agente nuevo, con el SQL de alta

| Campo | Valor |
|-------|--------|
| Identificador | HU-003 |
| Estado | Pendiente de Revisión |
| Épica | 002-UpdateAgente |
| Prioridad | MUST |
| Roles | Administrador del servidor del cliente |
| Dependencias | HU-003 de 001-Conectividad (el asistente de credenciales ya existe). HU-002 de esta épica (el instalador publicado) |
| Clasificación | HU COMPLEJA |
| Repo de implementación | este (`PaqAgentInstaller`) |
| SPEC | [SPEC-AGW-002](../../02-producto/SPEC-AGW-002-update-agente-y-esquema.md) F1, CA-02, CA-14, CA-16, CA-S01, CA-S02, CA-S08, CA-S13, Q-S8, A1-H2, A1-H3 |
| B1 | 2026-12-07 — Lista para TR: Sí |
| TR | [TR-003](../../04-tareas/002-UpdateAgente/TR-003-instalacion-con-sql.md) — Pendiente de Revisión. Falta aplicar el SQL de alta |
| C1 | [c1-20261207-TR-003.md](../../08-control/c1-20261207-TR-003.md) — Apto con observaciones. R1 confirmada el 2026-12-08 |

### Narrativa

Como **administrador del servidor del cliente** quiero **instalar PaqAgent una vez, con el asistente y el SQL de alta**, para que el servicio quede en marcha con el diccionario y una empresa, sin usar la pantalla de versiones.

### Alcance in

- El sitio de Tango ya está desplegado. Esta instalación no usa la pantalla ni el comando de Forge.
- El asistente pide la identidad, prueba SQL y prueba el gateway. Después corre el SQL de alta: diccionario y una empresa, con usuarios de arranque y rol supervisor.
- Si el SQL de alta falla, no se crea el servicio y no queda `appsettings.local.json`. El asistente se puede volver a correr sin `--force`.
- Si la prueba de conexión falla, tampoco se crea el servicio.
- Volver a correr el instalador donde el alta ya terminó, sin `--force`, se frena y no duplica usuarios ni la empresa.
- `--force` no aparece en el asistente. Solo está en el runbook de soporte, para rehacer un alta que sí terminó. No lo usa Forge ni el deploy.
- MONO o MULTI se lee de `tenancy` en la configuración local (`single` o `multi`). No se vuelve a preguntar en cada oleada.
- En MONO, una sola base recibe el alta. No existe alta de empresa.

### Alcance out

- La actualización silenciosa de un agente que ya existe (HU-005).
- Sembrar el resto de las empresas (HU-009).
- Crear la base física de una empresa.

### Criterios de aceptación

1. Un alta que termina bien deja el exe en modo install, el archivo de configuración creado y el servicio en marcha.
2. Quedan el diccionario y exactamente una fila en `pq_empresa`, con supervisor, admin y PQ.
3. Si el SQL de alta falla, no queda servicio ni `appsettings.local.json`.
4. Re-ejecutar el alta sin `--force` no duplica usuarios ni la empresa.
5. El asistente no ofrece `--force`.
6. El asistente se usa en el alta. El servicio, cuando se actualiza solo, no muestra asistente.

```gherkin
Feature: Alta del agente
  Scenario: Alta feliz
    Given el sitio de Tango ya está desplegado
    And no hay un PaqAgent instalado
    When el administrador completa el asistente y el SQL de alta termina bien
    Then el servicio queda en marcha
    And existe una empresa

  Scenario: Falla el SQL de alta
    Given el asistente ya probó la conexión
    When el SQL de alta falla
    Then no se crea el servicio
    And no queda appsettings.local.json

  Scenario: El agente ya estaba instalado
    Given el alta anterior terminó bien
    When se vuelve a correr el instalador sin --force
    Then no duplica usuarios ni la empresa
```

### Reglas

1. Orden: comprobar SHA256, asistente, archivo de configuración, prueba de gateway, SQL de alta, servicio en marcha.
2. El SQL de alta crea diccionario y exactamente una empresa.
3. Los usuarios de arranque y el hash son los de §8.8, alineados a GEN-18. Esta historia no inventa otros.
4. Si la prueba de conexión falla, no se crea el servicio. Eso ya estaba cerrado para la prueba previa. Si falla el SQL, tampoco queda instalación.
5. `--force` no está en el asistente ni en Forge ni en el deploy.

### Supuestos

- El asistente de credenciales de la épica 001 sigue siendo el de esta alta. Esta historia le agrega la fase SQL y la regla de no dejar instalación a medias.
- Una sola credencial SQL hasta que se cierre Q-S1. No se crea una segunda cuenta.

### Dudas y decisiones pendientes

Ninguna que frene la TR. Q-S1 sigue abierta y no cambia este alta.

### Veredicto B1

Lista para TR: **Sí**.

