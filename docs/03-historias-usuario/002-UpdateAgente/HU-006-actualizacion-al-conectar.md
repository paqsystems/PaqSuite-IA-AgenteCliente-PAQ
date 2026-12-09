# HU-006 — El agente apagado o instalado después se pone al día

| Campo | Valor |
|-------|--------|
| Identificador | HU-006 |
| Estado | Pendiente de Revisión |
| Épica | 002-UpdateAgente |
| Prioridad | MUST |
| Roles | PaqAgent |
| Dependencias | HU-004, HU-005 |
| Clasificación | HU COMPLEJA |
| Repo de implementación | este (`PaqAgent`) |
| SPEC | [SPEC-AGW-002](../../02-producto/SPEC-AGW-002-update-agente-y-esquema.md) F6, F8, CA-11, CA-15, C10, C11, Q4 |
| B1 | 2026-12-07 — Lista para TR: Sí |
| TR | [TR-007](../../04-tareas/002-UpdateAgente/TR-007-actualizacion-al-conectar.md) — Pendiente de Revisión. Runbook hecho; el envío al conectar es TANGO |
| C1 | [c1-20261207-TR-007.md](../../08-control/c1-20261207-TR-007.md) — Apto con observaciones |

### Narrativa

Como **agente que estaba apagado, o que se instaló después de confirmada la versión**, quiero **enterarme al conectarme y actualizarme si mi oleada lista no es la pedida**, para que nadie tenga que confirmar de nuevo ese cliente.

### Alcance in

- Un agente apagado no aborta el lote. Queda pendiente.
- Al conectarse, si `empresas_conexion.version_migration` no es la oleada que tiene lista y el programa ya sabe actualizarse solo, hace el mismo camino que el agente en línea, sin una nueva confirmación.
- Un agente instalado después de confirmada la versión se entera en la primera conexión y se actualiza igual.
- Si el programa todavía no entiende el aviso, no entra en un bucle de trabajos de negocio. Soporte corre una vez el instalador nuevo, sin borrar la configuración. Eso no es un botón de la pantalla. No se copia `PaqAgent.dll`.
- El deploy de todos los días no es este disparo.

### Alcance out

- Confirmar otra vez el mismo cliente porque estaba apagado.
- Un botón de «oleada 0» en la pantalla.

### Criterios de aceptación

1. Un agente offline queda pendiente y el resto del lote sigue.
2. Al reconectar, si ya sabe actualizarse y la versión pedida no es la que tiene lista, aplica programa y SQL pendiente sin una nueva confirmación.
3. Un agente instalado después de la confirmación se actualiza en la primera conexión.
4. Un programa que no entiende el aviso no entra en un bucle de trabajos de negocio.
5. La pantalla no tiene una acción automática de oleada 0.

```gherkin
Feature: Actualizarse al conectar
  Scenario: Estaba apagado
    Given la versión 1.4.0 ya fue confirmada
    And el agente estaba apagado
    When se conecta y su oleada lista no es 1.4.0
    Then se actualiza sin una nueva confirmación

  Scenario: Se instaló después
    Given la versión ya fue confirmada
    When un agente nuevo se conecta por primera vez
    Then se entera de la versión pedida
    And se actualiza si no la tiene lista

  Scenario: El programa no entiende el aviso
    Given el programa instalado no sabe actualizarse solo
    When se conecta
    Then no entra en un bucle de trabajos de negocio
```

### Reglas

1. El estado del que no está en línea es `pending-offline`.
2. Se entera por el heartbeat, comparando `empresas_conexion.version_migration` con la oleada que tiene lista.
3. Si corresponde actualizarse, sigue el mismo camino que HU-005, incluida la regla de no volver atrás el programa si el SQL falla.
4. La oleada 0 es un runbook de soporte: detener el servicio, correr el exe nuevo sin borrar la configuración, aplicar el SQL pendiente, arrancar y comprobar que quedó en línea. Copiar el programa suelto queda fuera.

### Supuestos

- «Sabe actualizarse solo» significa que el programa ya entiende el aviso. El que no lo entiende cae en el runbook, no en un reintento automático de trabajos.

### Dudas y decisiones pendientes

Ninguna que frene la TR.

### Veredicto B1

Lista para TR: **Sí**.

