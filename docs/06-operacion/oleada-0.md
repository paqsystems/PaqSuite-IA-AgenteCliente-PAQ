# Oleada 0

Una vez por instalación que todavía no entiende el aviso `agent.selfUpdate`. No es un botón de la pantalla de versiones y no se copia `PaqAgent.dll`.

1. Detener el servicio: `Stop-Service PaqAgent`.
2. Correr el `PaqAgentSetup.exe` nuevo. No borrar `appsettings.local.json`.
3. Si el alta ya terminó, hace falta el argumento `--force`. Sin ese argumento el asistente se frena.
4. Aplicar el SQL que esa oleada trae para el diccionario y las empresas habilitadas.
5. Arrancar el servicio y comprobar que el agente quedó en línea.

`--force` es solo este runbook. No está en el asistente ni en el deploy de Forge.
