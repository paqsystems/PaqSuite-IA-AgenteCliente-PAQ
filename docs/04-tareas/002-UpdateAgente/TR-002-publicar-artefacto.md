# TR-002 — Publicar el instalador

| Campo | Valor |
|-------|--------|
| TR | TR-002 |
| Estado | Especificado |
| C1 | [c1-20261207-TR-002.md](../../08-control/c1-20261207-TR-002.md) — Apto con observaciones |
| HU | [HU-002](../../03-historias-usuario/002-UpdateAgente/HU-002-publicar-artefacto.md) |
| SPEC | SPEC-AGW-002 §8.1, F2, CA-01, C6, Q8 |
| Repo | **TANGO** |
| Orden | 2 |
| Dependencia | Árbol de descarga D9 |
| D1 | [d1-20261208-TR-002.md](../../08-control/d1-20261208-TR-002.md). PHP fuera de este repo |

### Decisiones cerradas (post-C1, 2026-12-07)

| ID | Decisión |
|----|----------|
| R1 | Si `releasedAt` no viene, la página no inventa la fecha. Igual publica versión, SHA256, instructivo y botón. |

### No cerrar

Q-D9-1 y Q6. La URL pública puede seguir el placeholder `https://<host-tango>/descargas/agente`. El archivo puede vivir en el storage que D9 ya permite. La TR no elige el host definitivo ni el depósito.

### Tareas

- [ ] Una página pública sirve un solo `PaqAgentSetup.exe`, su SHA256 y un `manifest.json` de la versión X. La misma URL no lleva token y no pide login.
- [ ] El manifiesto trae `version`, `sha256`, `url` y `schemaVersion`. `releasedAt` puede faltar.
- [ ] `version` es el semver y el identificador de la oleada. No hay una etiqueta aparte. `schemaVersion` es un campo propio y puede repetir el mismo string.
- [ ] La página muestra versión, fecha, SHA256, instructivo y el botón de descarga.
- [ ] Si el manifiesto no dice la versión que se quiere confirmar, esa confirmación no avisa a los agentes. La comprobación queda usable por TR-005.
- [ ] GitHub Releases no es el canal del cliente. Copiar `PaqAgent.dll` no es la publicación. Authenticode no es MUST.
- [ ] SHOULD, fuera del cierre: además del vigente, un path versionado `…/agente/{version}/PaqAgentSetup.exe`.
- [ ] Test: la página de X devuelve exe, SHA256 y manifiesto alineados; una confirmación cuyo manifiesto no es X no dispara aviso.

### Traza

| | |
|--|--|
| Archivos | [d1-20261208-TR-002.md](../../08-control/d1-20261208-TR-002.md) |
| Comandos | Ninguno. El PHP no se compiló acá |
| Notas | D1 hecho. El paso D de esta TR es TANGO |
| Pendientes | Página pública, manifiesto y el aviso que no dispara si la versión no coincide |
