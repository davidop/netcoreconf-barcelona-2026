# MerlinOps: diseño de integración con Copilot Studio

**Estado a 9/12/2026:** la vía REST de este diseño está construida y conectada en el entorno de desarrollo: el agente publicado llama a la API desplegada con el conector y Entra, verificado con la conexión de David desde el panel de prueba, Teams y Microsoft 365 Copilot; falta la de Érika ([conexión](../copilot-studio/live-connection.md), [estado](status.md)). A2A está construido en local desde el 10/12/2026, desactivado por defecto y sin conectar ([adaptador A2A](copilot-studio-compatibility.md#a2a-adapter-built-locally-2026-12-10)). La diapositiva 12 ejecuta MAF local sobre datos sintéticos; la 11 es Replay. El resto de este documento es el diseño original y no autoriza nuevos cambios en el tenant.

## Decisión

Mantener **A2A autenticado** como primera opción, tal como acordamos en la [arquitectura de la demo](demo-core-architecture.md). Copilot Studio inicia una evaluación; **MAF/.NET** la ejecuta y aplica la política; la consola de David muestra la evidencia. Copilot no publica, no aprueba cambios ni gobierna recursos.

| Opción | Cuándo usarla | Condición de descarte |
| --- | --- | --- |
| A2A + OAuth 2.0 | El tipo de agente y canal reales admiten el conector, se alcanza el servicio HTTPS autorizado y la prueba valida identidad, permisos y contexto enviado. | No hay un modo de autenticación aceptable, la política del entorno lo bloquea o no se puede limitar la información enviada. |
| Herramienta REST + OAuth delegado con Entra | A2A no pasa esas comprobaciones. Se usa el [contrato OpenAPI de respaldo](../contracts/copilot-delegation.openapi.yaml), no una URL de la API local existente. | No hay conexión por usuario, un host autorizado o políticas compatibles. Nunca sustituir por acceso anónimo o credenciales del creador. |
| Demo local | No se ha verificado ninguna conexión segura. | Diapositiva 8 con MAF real local; si la API falla, Replay en la 7. Una conversación separada en Copilot Studio solo si ya está disponible y se presenta explícitamente como no conectada. |

Microsoft documenta A2A para el [harness Microsoft Copilot](https://learn.microsoft.com/en-us/microsoft-copilot-studio/agents-experience/add-agent-to-agent) y para el [harness estándar](https://learn.microsoft.com/en-us/microsoft-copilot-studio/add-agent-agent-to-agent). Su disponibilidad efectiva depende del agente, del entorno y del canal. No confundir conectar un agente remoto desde Copilot Studio con publicar el propio agente de Copilot Studio para clientes A2A. No elegir Container Apps ni aprovisionar otro host como parte de este diseño.

## Primer corte: delegar INC-2042, sin Foundry

1. **Érika** abre una conversación limpia con datos sintéticos y solicita evaluar INC-2042. En REST, una acción explícita recibe solo `incidentId`, `correlationId` opaco y, opcionalmente, un `scenario` de la lista permitida. En A2A, un único skill de evaluación traduce la petición al mismo comando interno. Si no se puede garantizar que el contexto remitido sea exclusivamente sintético, no usar A2A.
2. **El adaptador del servidor** autentica y autoriza antes de encolar. Elige el caso por identificador, no por instrucciones del chat; rechaza campos y escenarios fuera del contrato. Genera un `missionId` propio y asocia `traceId`, sujeto, entorno y procedencia. Una repetición con el mismo actor y la misma correlación no crea otra misión; un payload distinto con la misma correlación se rechaza.
3. **MAF/.NET** ejecuta el grafo existente: misma evidencia de entrada, métricas locales, evaluación de calidad y política independiente. El resultado devuelve solo procedencia, estado, decisión y resumen permitido. Un `DENY` no genera eventos de aprobación ni despliegue; un `PASS` no autoriza acciones.
4. **Érika** ve en Copilot un acuse con el ID de misión. **David** busca ese mismo ID en la futura consola privada y muestra una proyección sin controles ni datos de usuario. Para REST el `202 PENDING_EVALUATION` es un acuse, no un resultado final: el OpenAPI actual aún no define consulta de estado. Una consulta posterior, si se necesita en Copilot, será otra operación autorizada y limitada al propietario/rol de la misión. Para A2A se validarán los estados de tarea y el artefacto de resultado contra el cliente real. Ninguna de las dos interfaces implica que GitHub Pages pueda consumir datos privados ni que el streaming esté implementado.

## Puertas de seguridad y aceptación

| Puerta | Se considera superada cuando… |
| --- | --- |
| Entorno y coste | Se verifica con el responsable el harness, canal, disponibilidad A2A/REST, reglas de datos, conectividad HTTPS y consumo de Copilot Credits. No se prueba una conexión que pueda facturar sin aprobación previa. |
| Identidad | La API valida firma, caducidad, emisor, audiencia, tenant y el permiso delegado `incident.evaluate`, más una lista de usuarios/roles de demo del backend. Token ausente o inválido: 401. Token válido sin permiso o de un usuario no admitido: 403. No se trata un encabezado, un mensaje de Copilot ni el ID de correlación como autorización. |
| Privacidad | No viajan incidencias reales, transcripciones, tokens ni prompts de usuario a logs o a la proyección. Revisar el payload efectivo de A2A antes de autorizar su uso. Sin secretos, IDs privados ni redirecciones reales en Git; cualquier exportación nativa se sanea y revisa antes de subirla. |
| Límites | Una misión concurrente para el piloto; reintentos limitados, deduplicación, respuesta 429 al saturar y tiempo máximo por misión. Sin acciones de escritura, uso de Foundry, cambios de configuración autónomos ni conexión al host de localhost desde Copilot. |
| Prueba de escenario | Desde el canal que usará Érika, la acción llega a MAF y su recibo se correlaciona con la traza de David; un usuario no autorizado se rechaza; repetir no duplica; la variante de 8 reintentos da DENY sin aprobación ni despliegue; caída o demora permite pasar a 8 local o 7 Replay sin confundir su procedencia. |

**Qué construir después:** (1) ✅ *hecho para REST (8 dic. 2026)*: núcleo de delegación y endpoint `POST /api/integrations/copilot/mission` en `src/MerlinOps.Api/CopilotDelegation.cs`, desactivado por defecto, con 21 pruebas y un doble del cliente en `tests/MerlinOps.Tests/CopilotDelegationTests.cs`; el skill A2A reutilizará el mismo núcleo — adaptador local y pruebas con datos sintéticos y un doble del cliente, sin añadir opciones a la demo pública; (2) preflight de solo lectura del entorno elegido; (3) con aprobación específica, crear o reutilizar conexión OAuth en desarrollo y validar una misión extremo a extremo. Solo entonces usar «Copilot Studio → MAF conectado». La etiqueta «FULL LIVE» sigue reservada a una prueba posterior con Foundry real, telemetría y costes medidos.

Referencias: [autenticación de herramientas por usuario](https://learn.microsoft.com/microsoft-copilot-studio/configure-enduser-authentication), [políticas de datos de Copilot Studio](https://learn.microsoft.com/microsoft-copilot-studio/admin-data-loss-prevention) y [herramientas personalizadas](https://learn.microsoft.com/en-us/microsoft-copilot-studio/add-tools-custom-agent).
