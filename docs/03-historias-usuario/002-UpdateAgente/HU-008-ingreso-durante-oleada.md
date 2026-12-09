# HU-008 — Entrar a una empresa mientras la versión se aplica

| Campo | Valor |
|-------|--------|
| Identificador | HU-008 |
| Estado | Pendiente de Revisión |
| Épica | 002-UpdateAgente |
| Prioridad | MUST |
| Roles | Usuario de PaqSuite |
| Dependencias | HU-004, HU-007 |
| Clasificación | HU COMPLEJA |
| Repo de implementación | **PaqSuite-IA-TANGO** y este (el agente responde el job; C1 R1) |
| SPEC | [SPEC-AGW-002](../../02-producto/SPEC-AGW-002-update-agente-y-esquema.md) F11, CA-S16, Q-S11, A1-H7, A1-S9 |
| B1 | 2026-12-07 — Lista para TR: Sí |
| TR | [TR-008](../../04-tareas/002-UpdateAgente/TR-008-ingreso-durante-oleada.md) — Pendiente de Revisión. El agente responde; el selector es TANGO |
| C1 | [c1-20261207-TR-008.md](../../08-control/c1-20261207-TR-008.md) — Apto con observaciones |

### Narrativa

Como **usuario** quiero **seguir viendo todas mis empresas durante una actualización y entrar solo a las que ya están en la versión pedida**, para no creer que perdí un acceso y para no trabajar sobre una base a mitad de la versión.

### Alcance in

- Durante la oleada el login no se bloquea.
- El selector muestra todas las empresas a las que el usuario tiene acceso, también las que todavía no terminaron.
- Si `empresas_conexion.version_migration` está vacía, no hay oleada pedida y el selector no cancela por versión.
- Si elige una empresa cuyo `pq_empresa.version_migration` no es el `version_migration` de `empresas_conexion`, Tango consulta al agente en ese momento, muestra un aviso y cancela el ingreso. No oculta la empresa.
- Cuando el SQL de esa empresa termina bien, elegirla entra.
- Las pantallas nuevas de la oleada aparecen para el cliente cuando el agente anuncia la oleada, es decir cuando todas las empresas habilitadas llegaron. No se avisan de a una empresa.

### Alcance out

- Bloquear el login de todo el cliente mientras corre la versión.
- Actualizar una empresa desde el ABM. Queda fuera de este SPEC.

### Criterios de aceptación

1. Durante la oleada el usuario puede iniciar sesión.
2. El selector muestra todas sus empresas, incluidas las que no terminaron.
3. Elegir una empresa cuya `version_migration` no es la pedida muestra un aviso y cancela el ingreso.
4. Esa empresa sigue visible.
5. Con `empresas_conexion.version_migration` vacía, el selector no cancela por versión.
6. Las pantallas nuevas no aparecen hasta que el agente anuncia la oleada.

```gherkin
Feature: Ingreso durante la oleada
  Scenario: La empresa todavía no llegó
    Given la versión pedida del cliente es 1.4.0
    And la empresa elegida tiene version_migration 1.3.0
    When el usuario la elige
    Then ve un aviso
    And no entra
    And la empresa sigue en la lista

  Scenario: Nadie pidió una versión
    Given empresas_conexion.version_migration está vacía
    When el usuario elige una empresa
    Then el selector no cancela por versión
```

### Reglas

1. La comparación es entre `pq_empresa.version_migration` y `empresas_conexion.version_migration`. El mismo nombre: en la empresa es lo ya instalado; en el cliente es lo pedido.
2. Tango consulta al agente en el momento de la elección. No decide solo con el último heartbeat.
3. Una empresa que falló la segunda pasada sigue dando aviso hasta que el recorrido le escriba la versión.
4. Las pantallas nuevas salen para todo el cliente cuando el agente anuncia la oleada. No se habilitan empresa por empresa.

### Supuestos

- «Durante la oleada» es cuando ya hay una versión pedida. Vacía = nadie confirmó, y no se cancela por versión. Es la lectura de F11 y CA-S16, no una regla nueva.

### Dudas y decisiones pendientes

Ninguna que frene la TR.

### Veredicto B1

Lista para TR: **Sí**.

