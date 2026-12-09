# HU-004 — Confirmar la versión para la flota

| Campo | Valor |
|-------|--------|
| Identificador | HU-004 |
| Estado | Especificado |
| Épica | 002-UpdateAgente |
| Prioridad | MUST |
| Roles | Operador del sitio `tango.paqsystems.com` |
| Dependencias | HU-002 |
| Clasificación | HU COMPLEJA |
| Repo de implementación | **PaqSuite-IA-TANGO** |
| SPEC | [SPEC-AGW-002](../../02-producto/SPEC-AGW-002-update-agente-y-esquema.md) F3, F4, §8.2, §8.3, CA-05 a CA-10, CA-12, Q1, Q4, A1-H7, C5 |
| B1 | 2026-12-07 — Lista para TR: Sí con observaciones |
| TR | [TR-005](../../04-tareas/002-UpdateAgente/TR-005-confirmar-oleada.md) — Especificado. D1 hecho; el PHP no se escribió acá |
| C1 | [c1-20261207-TR-005.md](../../08-control/c1-20261207-TR-005.md) — Apto con observaciones |

### Narrativa

Como **operador del único sitio de Tango** quiero **confirmar una versión una sola vez para los clientes de ese deploy**, para no recorrer cincuenta pantallas y para que los agentes en línea se enteren en el momento.

### Alcance in

- Una ruta interna de `tango.paqsystems.com`, fuera del menú de empresas. El sitio atiende a los cincuenta clientes.
- Entran las mismas personas que operan ese sitio en Forge. Un usuario de un cliente no entra. No se crea un rol nuevo y no se inventa el slug.
- La pantalla muestra la flota. Puede filtrar por un cliente. Sin filtro, recorre todos los agentes habilitados. Un agente con `activo=0` no entra.
- Confirmar escribe la versión pedida en `empresas_conexion.version_migration` y avisa ya a los agentes en línea, con versión, dirección, SHA256 e identificador de seguimiento.
- Sin confirmar, no se marca la versión pedida ni se avisa.
- El mismo efecto, para toda la flota y sin abrir la pantalla, lo hace el comando de Forge. Sin la confirmación explícita, o sin versión, el comando no hace nada. El nombre del comando sigue provisorio.
- El deploy de todos los días no avisa a los agentes.
- Un fallo de un cliente no detiene al resto.
- El que está apagado queda pendiente. No se vuelve a confirmar ese cliente (HU-006).

### Alcance out

- El opt-in para que un deploy cotidiano dispare la oleada. Es COULD.
- Actualizar una sola empresa desde el ABM. Queda fuera de este SPEC.
- El filtro de piloto de laboratorio. Es SHOULD.

### Criterios de aceptación

1. Un usuario de un cliente no entra a la pantalla. Sí entra quien opera el sitio en Forge.
2. Confirmar sin filtro recorre todos los agentes habilitados y guarda `version_migration` en la fila de cada cliente alcanzado.
3. Confirmar con filtro de un cliente no toca a los demás.
4. Sin confirmar, no se guarda la versión pedida ni se avisa.
5. El comando de Forge sin confirmación, o sin versión, no hace nada. Con confirmación y versión, el lote es total.
6. Un deploy de Tango sin opt-in de oleada no avisa agentes.
7. Un agente fallido no detiene al resto del lote.

```gherkin
Feature: Confirmar la versión
  Scenario: Un cliente se filtra
    Given el operador abre la pantalla del sitio único
    When confirma 1.4.0 solo para un cliente
    Then ese cliente queda con version_migration 1.4.0
    And los demás clientes no cambian

  Scenario: El comando no está confirmado
    Given el comando de Forge no trae la confirmación
    When se ejecuta
    Then no avisa a los agentes

  Scenario: El deploy de todos los días
    Given un deploy de Tango sin opt-in de oleada
    When termina el deploy
    Then no avisa a los agentes
```

### Reglas

1. Hay una fila de `empresas_conexion` por cliente. La versión pedida se escribe en `version_migration`.
2. El aviso a los que están en línea lleva `version`, `url`, `sha256` y `traceId`.
3. El tablero usa `applied`, `pending-offline` y `failed`. No se agrega un cuarto estado.
4. `last_seen_at` ya existe como auditoría. Si el agente está en línea lo decide el Gateway.
5. Habilitado, para entrar al lote, es `activo`. No se usa otro nombre.
6. La regla de producto es avisar a todos los habilitados. El filtro por cliente solo existe en la pantalla. El comando de Forge siempre es total.

### Supuestos

- El nombre del comando Artisan y el del método de aviso siguen los provisionales del SPEC (Q5). Usarlos no cierra la pregunta.
- No se inventa un rol ni un slug. La ruta queda fuera del menú de empresas.

### Dudas y decisiones pendientes

- Q5: nombre final del Artisan y del método de aviso. No bloquea si la TR usa los provisionales y los deja marcados.

### Veredicto B1

Lista para TR: **Sí con observaciones**. La observación es no bautizar el comando ni el aviso con un nombre nuevo.

