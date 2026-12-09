# HU-002 — Publicar el instalador de una versión

| Campo | Valor |
|-------|--------|
| Identificador | HU-002 |
| Estado | Especificado |
| Épica | 002-UpdateAgente |
| Prioridad | MUST |
| Roles | Operador PaqSystems |
| Dependencias | Ninguna de esta épica. El árbol de descarga es el de D9 |
| Clasificación | HU SIMPLE |
| Repo de implementación | **PaqSuite-IA-TANGO** |
| SPEC | [SPEC-AGW-002](../../02-producto/SPEC-AGW-002-update-agente-y-esquema.md) §8.1, F2, CA-01, C6, Q8 |
| B1 | 2026-12-07 — Lista para TR: Sí con observaciones |
| TR | [TR-002](../../04-tareas/002-UpdateAgente/TR-002-publicar-artefacto.md) — Especificado. D1 hecho; el PHP no se escribió acá |
| C1 | [c1-20261207-TR-002.md](../../08-control/c1-20261207-TR-002.md) — Apto con observaciones |

### Narrativa

Como **operador de PaqSystems** quiero **publicar un solo instalador versionado, con su SHA256 y su manifiesto**, para que el alta y la actualización bajen el mismo archivo y nadie confirme una versión que no está publicada.

### Alcance in

- Un único `PaqAgentSetup.exe` sirve para el alta y para la actualización.
- El manifiesto trae `version`, `sha256`, `url` y `schemaVersion`. `version` es el semver y, a la vez, el identificador de la oleada.
- `schemaVersion` es un campo propio. En un drop que publica programa y esquema juntos puede repetir el mismo string.
- La página pública muestra versión, fecha, SHA256, instructivo y el botón de descarga. La dirección no lleva token ni exige login.
- Si el manifiesto no coincide con la versión que se quiere confirmar, no se avisa a los agentes.

### Alcance out

- El host y el path exactos de la página. Sigue el placeholder hasta cerrar Q-D9-1.
- Elegir disco de Forge, S3 o redirect (Q6). La URL pública es el contrato.
- Authenticode.
- Copiar `PaqAgent.dll` como publicación.

### Criterios de aceptación

1. La página sirve el exe, el SHA256 y el manifiesto de la versión X.
2. La URL no lleva token.
3. El manifiesto tiene `version`, `sha256`, `url` y `schemaVersion`.
4. `version` es el semver de la oleada. No hay una etiqueta aparte.
5. Si el manifiesto no coincide con X, la confirmación de esa versión no sale.

```gherkin
Feature: Publicar el instalador
  Scenario: Artefacto alineado
    Given el exe, el SHA256 y el manifiesto dicen 1.4.0
    When una persona abre la página pública
    Then puede bajar el instalador
    And la dirección no lleva token

  Scenario: El manifiesto no coincide
    Given el manifiesto no dice la versión que se quiere confirmar
    When el operador confirma esa versión
    Then no se avisa a los agentes
```

### Reglas

1. El mismo exe sirve para el alta y para la actualización.
2. `releasedAt` puede faltar. `version`, `sha256`, `url` y `schemaVersion` no.
3. La página humana muestra versión, fecha, SHA256, instructivo y botón.
4. GitHub Releases no es el canal del cliente.

### Supuestos

- La dirección pública puede seguir en el placeholder `https://<host-tango>/descargas/agente` hasta cerrar Q-D9-1.
- Dónde se guarda el archivo (disco de Forge, S3 o redirect) no cambia el contrato: lo que importa es la URL pública (Q6).

### Dudas y decisiones pendientes

- Q-D9-1: host y path exactos. No bloquea el diseño del artefacto.
- Q6: storage. No bloquea.

### Veredicto B1

Lista para TR: **Sí con observaciones**. La TR puede publicar contra el placeholder y cualquier storage que D9 ya permite. No cierra Q-D9-1 ni Q6.

