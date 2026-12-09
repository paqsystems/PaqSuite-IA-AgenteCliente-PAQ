# Instalación y actualización de PaqAgent

Relato en lenguaje humano de [SPEC-AGW-002](SPEC-AGW-002-update-agente-y-esquema.md). Si este texto y el SPEC dicen cosas distintas, manda el SPEC.

Hay un solo sitio de Tango, `tango.paqsystems.com`. Atiende a los cincuenta clientes. El deploy de ese sitio ya existe antes de instalar cualquier agente. Cada cliente tiene, en su propio servidor, Windows, SQL Server y un servicio llamado PaqAgent. PaqSystems no entra por SQL a ese servidor: le pide al agente que lo haga.

---

## Las piezas

| Qué | Dónde | Para qué sirve |
|-----|--------|----------------|
| El sitio Tango | AWS, un solo deploy | Pantallas, el ABM de empresas y la confirmación de una versión |
| `empresas_conexion` | Base de catálogo en AWS, una fila por cliente | La versión que ese cliente debe alcanzar: `version_migration` |
| PaqAgent | Servicio Windows en el servidor del cliente | Habla con Tango y ejecuta el SQL local |
| `PaqAgentSetup.exe` | El mismo instalador para el alta y para la actualización | Trae el programa y el paquete SQL de esa versión |
| `pq_empresa` | SQL del cliente, una fila por empresa | La versión que esa empresa ya tiene instalada: también `version_migration` |
| `waveVersion` | Lo que el agente anuncia al conectarse | La versión que ya tiene lista. Hasta que el programa y las bases coinciden, sigue anunciando la anterior |

El mismo nombre `version_migration` significa dos cosas, según la tabla. En AWS es la versión pedida para todo el cliente. En cada empresa es la versión que esa empresa ya tiene.

Una empresa está activa cuando `Habilita` (o `habilita`) vale 1. Eso no dice si ya recibió la versión.

El agente sabe si el cliente es de una sola base o de varias porque lo tiene guardado en su configuración (`tenancy`: `single` o `multi`). No se le vuelve a preguntar en cada versión.

```mermaid
flowchart LR
  subgraph aws [AWS]
    sitio["tango.paqsystems.com"]
    catalogo["empresas_conexion<br/>version pedida"]
  end
  subgraph cliente [Servidor del cliente]
    agente["PaqAgent"]
    sql["SQL Server"]
    empresas["pq_empresa<br/>version instalada"]
  end
  sitio --> catalogo
  sitio -->|"pide trabajo"| agente
  agente --> sql
  sql --> empresas
```

---

## 1. Instalar un agente nuevo

El sitio de Tango ya está desplegado. Esta instalación no usa la pantalla de versiones ni el comando de Forge. La hace el administrador del servidor del cliente, una vez.

1. Baja el instalador desde la página pública y comprueba el SHA256. La dirección no lleva una clave.
2. Lo ejecuta en modo alta. Ve el asistente.
3. Completa la identidad, prueba SQL y prueba la conexión con el gateway.
4. El instalador aplica el SQL de alta: el diccionario y una empresa. Crea los usuarios de arranque y el rol de supervisor.
5. Crea el servicio y lo deja en marcha.

Si alguien vuelve a correr el instalador donde el agente ya quedó instalado, se frena. No recrea usuarios ni la empresa. La opción para rehacer un alta que sí terminó se llama `--force` y solo está en el instructivo de soporte. El asistente no la muestra. Forge y el deploy de todos los días no la usan.

```mermaid
flowchart TD
  inicio["El sitio Tango ya existe"] --> bajar["Bajar el instalador y comprobar el SHA256"]
  bajar --> asistente["Asistente: identidad, SQL y gateway"]
  asistente --> prueba{"La prueba de conexión funciona"}
  prueba -->|no| sinServicio["No se crea el servicio"]
  prueba -->|sí| sql["SQL de alta: diccionario y una empresa"]
  sql --> sqlOk{"El SQL termina bien"}
  sqlOk -->|no| limpio["No queda servicio ni archivo de configuración"]
  limpio --> bajar
  sqlOk -->|sí| servicio["Servicio en marcha"]
```

---

## 2. Publicar una versión

Una versión es un solo número, el del instalador. Por ejemplo `1.4.0`. Trae el programa y el SQL juntos. No hay un botón de «solo bases».

Quien publica deja alineados el instalador, su SHA256 y el manifiesto. Si no coinciden con el número confirmado, no se avisa a nadie.

El SQL del Framework entra como el de cualquier otro proyecto: el mismo manifiesto que el sitio aplicaría si tuviera la base a mano. El instalador lleva ese paquete adentro. Los scripts propios de Tango que ya viven en este repo viajan con él. No se guarda una segunda copia del Framework en el repo del agente.

El deploy de Tango de todos los días no avisa a los agentes y no les actualiza las bases.

---

## 3. Confirmar la versión

Hay una sola pantalla, en `tango.paqsystems.com`, fuera del menú de las empresas. La abren las mismas personas que operan ese sitio en Forge. Un usuario de un cliente no entra. No hace falta una confirmación por cliente: el sitio es uno para los cincuenta.

En la pantalla se ve la flota. Se puede filtrar un cliente. Sin filtro, la confirmación alcanza a todos los agentes habilitados. Confirmar escribe la versión pedida en `empresas_conexion.version_migration` y avisa a los que están en línea.

El mismo efecto, para toda la flota y sin abrir la pantalla, lo hace un comando en Forge. Sin la confirmación explícita, ese comando no hace nada. No forma parte del deploy de todos los días.

```mermaid
flowchart TD
  publicar["Instalador, SHA256 y manifiesto alineados"] --> como{"Cómo se confirma"}
  como --> pantalla["Pantalla única del sitio"]
  como --> forge["Comando de Forge, para todos"]
  pantalla --> filtro{"Hay filtro de un cliente"}
  filtro -->|sí| uno["Solo ese cliente"]
  filtro -->|no| todos["Todos los agentes habilitados"]
  forge --> todos
  uno --> marca["Se guarda la versión pedida"]
  todos --> marca
  marca --> enLinea["Los que están en línea reciben el aviso ahora"]
  marca --> apagados["Los apagados quedan pendientes"]
```

---

## 4. Un agente que está en línea

Recibe la versión, la dirección del instalador, el SHA256 y un identificador de seguimiento.

1. Baja el manifiesto y comprueba el número y el hash.
2. Se actualiza solo, sin asistente y sin volver a pedir el usuario SQL. No toca su archivo de configuración.
3. Aplica el SQL de actualización: primero el diccionario y después cada empresa activa, de a una.
4. En cada empresa que termina bien, escribe `version_migration` con el número nuevo.
5. Cuando el programa y las bases quedaron listos, anuncia `waveVersion` con ese número.

Hasta ese momento sigue anunciando la versión anterior. Tango no ofrece las pantallas nuevas.

El diccionario, si falla, corta todo: no se recorren las empresas. Si falla una empresa, se anota cuál. En el mismo ciclo hay una segunda pasada, solo para las que no llegaron. Si esa también falla, no se reintenta en cada latido. La próxima chance automática es cuando el agente vuelva a conectarse. Confirmar de nuevo la versión abre otro ciclo.

Hay treinta minutos para bajar el programa, reemplazarlo y recorrer las bases. El instalador no pasa de 200 MB. Si se pasa cualquiera de esos límites, la actualización queda fallida y no se sigue esperando.

```mermaid
sequenceDiagram
  participant Sitio as Sitio Tango
  participant Agente as PaqAgent
  participant Sql as SQL del cliente
  Sitio->>Agente: Aviso con versión, dirección y SHA256
  Agente->>Agente: Comprueba el hash y reemplaza el programa
  Agente->>Sql: Diccionario
  Agente->>Sql: Cada empresa activa
  Agente->>Sql: Escribe version_migration en la empresa que terminó
  Agente->>Sitio: Anuncia waveVersion cuando programa y bases coinciden
```

---

## 5. Un agente apagado, o instalado después

La confirmación no se repite para ese cliente. Queda pendiente. Cuando se conecta, mira la versión pedida. Si no es la que ya tiene lista, y el programa ya sabe actualizarse solo, hace el mismo camino del apartado 4.

Un agente que se instala después de confirmada la versión se entera en la primera conexión y se actualiza igual.

Si el programa que está instalado todavía no entiende el aviso, no entra en un bucle. Soporte corre una vez el instalador nuevo en ese servidor, sin borrar la configuración, aplica el SQL pendiente y comprueba que quedó en línea. Eso no es un botón de la pantalla. Copiar el programa suelto no es el procedimiento.

---

## 6. Qué ve una persona mientras las bases se actualizan

El login no se bloquea. En el selector aparecen todas las empresas a las que esa persona tiene acceso, también las que todavía no terminaron. Ocultarlas generaría la duda de si perdió el acceso.

Si elige una empresa cuyo `version_migration` no es el de `empresas_conexion`, Tango le pregunta al agente en ese momento, muestra un aviso y cancela el ingreso. Cuando el SQL de esa empresa termina bien, elegirla entra.

Las pantallas nuevas de la versión aparecen para el cliente cuando el agente anuncia la versión, es decir cuando todas las empresas activas llegaron. No se avisan de a una empresa.

---

## 7. Alta de una empresa nueva, con varias empresas

No es una versión nueva. La base física de esa empresa ya existe. El ABM de Empresas de Tango es quien empieza. No escribe en el SQL del cliente.

1. El ABM manda al agente el identificador de la empresa, un identificador de seguimiento y el nombre de la base.
2. No viajan la contraseña, la cadena de conexión ni el archivo de configuración del agente. El agente usa el usuario SQL que guardó en el alta.
3. Si la base no existe, el agente no escribe nada.
4. Siembra esa base con la versión que ya tiene anunciada. No la adelanta respecto de las empresas que todavía están atrás.
5. Si la siembra termina bien, inserta la fila en `pq_empresa` y escribe ahí `version_migration`.
6. Si `empresas_conexion` pide una versión posterior, esa empresa entra en el mismo recorrido que las que faltan.
7. Una segunda ejecución no duplica objetos. Hay diez minutos. Si se pasan, queda fallida.

```mermaid
sequenceDiagram
  participant Abm as ABM de Empresas
  participant Agente as PaqAgent
  participant Sql as SQL del cliente
  Abm->>Agente: empresa, seguimiento y nombre de la base
  Agente->>Sql: Abre la base con el usuario que ya tiene
  alt La base no existe o el SQL falla
    Agente-->>Abm: Error, sin fila a medias
  else La siembra termina bien
    Agente->>Sql: Inserta pq_empresa y version_migration
    Agente-->>Abm: Lista
  end
```

---

## 8. Cuando algo sale mal

| Qué pasó | Qué queda | Qué sigue |
|----------|-----------|-----------|
| Falla la prueba de conexión en un alta nueva | No se crea el servicio | Se puede volver a correr el asistente |
| Falla el SQL de un alta nueva | No queda servicio ni archivo de configuración | Se puede volver a correr el asistente, sin `--force` |
| El hash del instalador no coincide | No se reemplaza el programa y no corre el SQL. La configuración sigue intacta | La versión queda fallida |
| El programa nuevo ya está puesto y después falla el SQL | Queda el programa nuevo. El agente sigue anunciando la versión anterior | Una segunda pasada en el mismo ciclo. Si falla, al reconectar. No se vuelve a poner el programa viejo |
| Falla el diccionario | No se recorren las empresas | La versión queda fallida. El esquema no se da por listo |
| Falla una empresa | Las que terminaron conservan su `version_migration`. La que falló no | Segunda pasada solo para las que no llegaron. Después, al reconectar |
| Se pasan los 30 minutos, los 10 minutos del alta de empresa, o el instalador supera 200 MB | La operación queda fallida | No se sigue esperando |
| Alguien entra a una empresa que todavía no tiene la versión pedida | Ve el aviso y no entra | Cuando esa empresa termina, puede elegirla |
| Tango quiere una operación de una versión que el agente todavía no anuncia, o cuyo esquema no está listo | No llama al agente. Responde que la versión está pendiente | No hay un atajo por SQL |
| Un cliente no tiene agente | Este circuito no se usa | El sitio actualiza sus bases como hasta ahora |

Un fallo de un cliente no detiene al resto de la flota.

---

## Lo que este relato no cierra

El nombre del comando de Forge, el nombre interno del aviso y el nombre del trabajo de alta de empresa siguen provisorios. La dirección exacta de la descarga pública también. Esos nombres no cambian los circuitos de arriba.
