# HU-007 — Aplicar el SQL de la versión en las empresas

| Campo | Valor |
|-------|--------|
| Identificador | HU-007 |
| Estado | Pendiente de Revisión |
| Épica | 002-UpdateAgente |
| Prioridad | MUST |
| Roles | PaqAgent |
| Dependencias | HU-003 para el paquete de alta. La usan HU-005 y HU-006 |
| Clasificación | HU COMPLEJA |
| Repo de implementación | este (`PaqAgent`) |
| SPEC | [SPEC-AGW-002](../../02-producto/SPEC-AGW-002-update-agente-y-esquema.md) §8.6, S4, S6, S9, S10, CA-S03 a CA-S08, CA-S14, Q-S2, Q-S4, Q-S9, Q-S12 |
| B1 | 2026-12-07 — Lista para TR: Sí con observaciones |
| TR | [TR-004](../../04-tareas/002-UpdateAgente/TR-004-sql-empresas.md) — Pendiente de Revisión. Falta el pack real |
| C1 | [c1-20261207-TR-004.md](../../08-control/c1-20261207-TR-004.md) — Apto con observaciones |

### Narrativa

Como **agente** quiero **aplicar el SQL de la versión primero en el diccionario y después en cada empresa activa**, para que una empresa que falla no deje a las demás sin una segunda chance, y para anotar en cada una la versión que sí quedó instalada.

### Alcance in

- El paquete trae el SQL de Framework con el mismo manifiesto que un host aplica en modo directo, más los scripts `PAQ_*` de esta oleada. No hay una segunda copia del DDL de Framework en este repo.
- Orden: diccionario y después las empresas. El diccionario, si falla, corta el recorrido.
- Se recorren las empresas con `Habilita` (o `habilita`) en 1. El resto no se toca.
- Al terminar bien el SQL de una empresa, el agente escribe `pq_empresa.version_migration` con el semver. La columna, si falta, la crea Framework.
- En actualización no se cambian contraseñas, no se recrea la empresa inicial y no se pisan los valores de parámetros personalizados. Caption y tooltip sí pueden cambiar.
- Si una empresa falla, se informa cuál. En el mismo ciclo hay una segunda pasada, solo para las que no llegaron. Si vuelve a fallar, no se reintenta en cada heartbeat. La próxima chance automática es al reconectar. Confirmar de nuevo la oleada abre otro ciclo.
- Los scripts de actualización se pueden volver a correr. El journal no se construye.
- En MONO, la única base recibe el update. No hay alta de empresa.

### Alcance out

- El journal local (COULD, Q-S5).
- El overlay de módulos por cliente (COULD, Q-S3). El supuesto de trabajo es producto completo.
- Una segunda cuenta SQL para DDL y para ejecución (Q-S1). Se usa la cuenta que ya tiene el agente.

### Criterios de aceptación

1. El update no cambia contraseñas ni recrea la empresa inicial.
2. Solo se recorren empresas con `Habilita` en 1.
3. Un valor personalizado de parámetro permanece. Caption y tooltip pueden cambiar.
4. Si falla el diccionario, no se recorren empresas y el esquema no queda listo.
5. Si falla la empresa k, se informa cuál, el diccionario ya aplicado queda documentado y hay una segunda pasada solo para las que no llegaron.
6. Si la segunda pasada falla, no se insiste en cada heartbeat.
7. Cada empresa que termina bien queda con `version_migration` en el semver de esa oleada.
8. El paquete de la oleada X incluye los scripts `PAQ_*` de esa oleada y el manifiesto de Framework de esa versión.

```gherkin
Feature: SQL de la versión
  Scenario: Una empresa falla
    Given el diccionario ya se aplicó
    And la empresa 2 falla
    When termina el primer recorrido
    Then se informa la empresa 2
    And hay una segunda pasada solo para las que no llegaron

  Scenario: La segunda pasada también falla
    Given la empresa 2 falló otra vez en la segunda pasada
    When el agente sigue enviando heartbeats
    Then no reintenta el SQL en cada heartbeat

  Scenario: La empresa termina bien
    Given el SQL de la empresa 1 termina bien
    When el agente anota el resultado
    Then pq_empresa.version_migration de esa empresa es la versión de la oleada
```

### Reglas

1. El paquete trae `schemaVersion`, listas ordenadas de diccionario y de empresa (path y sha256) y seeds marcados `install` o `update`. El update no incluye usuarios.
2. El mapa módulo → scripts es opcional. No es parte de esta TR mientras Q-S3 siga en el supuesto de producto completo.
3. Empresa activa = `Habilita` en 1. Si la columna no está con esa mayúscula, se usa `habilita`.
4. `version_migration` vacía o anterior a la pedida significa que esa empresa no está al día. El agente la escribe solo cuando el SQL de esa empresa termina bien.
5. Si la columna no existe, la agrega Framework (CC #23). Esta historia no inventa otro nombre.
6. Re-ejecutar el update es seguro porque los scripts son idempotentes. El journal no se construye.
7. En MONO hay una sola base. No hay alta de empresa.

### Supuestos

- Se usa la misma credencial SQL del alta. Q-S1 no crea una segunda cuenta.
- Tango en modo agente se trata como producto completo. El overlay por módulo es COULD.

### Dudas y decisiones pendientes

- Q-S1, Q-S3 y Q-S5 siguen abiertas. No bloquean: no hay segunda cuenta, no hay overlay y no hay journal.

### Veredicto B1

Lista para TR: **Sí con observaciones**. Las observaciones son esas tres reglas de trabajo. La TR no las cierra.

