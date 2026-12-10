# Storytelling · casos de Érika (BORRADOR para revisión)

> **Borrador.** Estos casos los ha redactado Claude como punto de partida. **No son casos reales** hasta que Érika los valide, los cambie o los sustituya por los suyos. No pasan a las diapositivas sin su visto bueno. Lo que hace el repo en cada caso sigue [status.md](status.md); si algo choca, manda `status.md`.

[← Runbook](demo-runbook.md) · [Escenarios](scenarios.md) · [Estado](status.md)

## La idea

Érika abre la charla con lo que se encuentra en su día a día como especialista en Microsoft 365 Copilot. Los casos van de menos a más:

1. El primero se resuelve con el producto tal cual.
2. Los siguientes piden algo que ya no es solo configurar un agente: medir si una mejora es mejor, poner límites que el modelo no pueda saltarse, volver atrás y enseñar la evidencia.
3. Ahí entra MerlinOps. El último caso es el que llevamos a la demo.

Cada caso enlaza con uno de los cuatro escenarios sintéticos que ya existen («Cada caso, su respuesta», #16). Así la demo responde a los casos sin inventar nada nuevo.

**Un solo hilo (10/12, [revisión de la charla](superpowers/presentation-review-2026-12.md)):** los casos 1–4 son **cuatro momentos de la misma incidencia sintética**, INC-2042. En `src/MerlinOps.Api/IncidentImprovementEngine.cs`, `order-processing` da 503 intermitentes y repite comprobaciones de dependencias. El agente de soporte da vueltas (caso 1), alguien propone subir los reintentos para cerrar antes (caso 2), la versión nueva sale peor (caso 3) y auditoría pregunta por qué (caso 4). En #4 y #9 se ve como «pedidos que fallan a ratos (503)». Hay además un **caso C**, el único real: sale de la captura de Evaluate de #10 (ver abajo).

## Los casos

Para cada caso, Érika revisa tres cosas: si le ha pasado algo parecido, si cambiaría el ejemplo y qué haría hoy sin MerlinOps.

### Caso 0 · «Quiero un agente que responda con nuestra intranet»

- **Situación (borrador):** un departamento quiere un agente que conteste preguntas frecuentes con sus documentos de SharePoint.
- **Para qué sirve en la charla:** demuestra que Érika conoce el producto y que no todo necesita MerlinOps. Esto se monta en Copilot Studio sin backend propio.
- **Qué aporta el repo:** nada, y lo decimos. Es el contraste.
- **Érika completa:** ¿qué ejemplo real usarías? ¿Cuánto se tarda en montarlo?

### Caso 1 · «El agente funciona, pero da vueltas»

- **Situación (borrador):** el agente de soporte resuelve la incidencia, pero en cada conversación vuelve a llamar a las mismas herramientas para reunir datos. El cliente pregunta por qué tarda y cuánto le va a costar.
- **Qué falta:** comparar la versión actual con una mejorada sobre los mismos datos y con un criterio de calidad. Que «parece más rápido» no sirve como prueba.
- **Qué aporta el repo:** compara v1 y v2 sobre el mismo snapshot: 9 frente a 4 llamadas locales, con calidad ≥ 90 %. El resultado es PASS → espera revisión, y nadie lo aprueba solo.
- **Estado:** real en local (.NET 10 + Microsoft Agent Framework), con datos **sintéticos**. No mide coste ni latencia reales.
- **Escenario:** 01 · Optimización supervisada.
- **Érika completa:** ¿cómo lo detectas hoy y qué le enseñas al cliente?

### Caso 2 · «Súbele los reintentos y cerramos antes»

- **Por qué es mala idea, con fuente pública (para notas, no para pantalla):** reintentar a menudo contra un servicio ocupado le impide recuperarse y empeora el problema ([Retry Storm antipattern](https://learn.microsoft.com/azure/architecture/antipatterns/retry-storm/)). Un 503 puede indicar que el servicio no responderá a más intentos ([transient fault handling](https://learn.microsoft.com/azure/architecture/best-practices/transient-faults#general-guidelines)). Consultado el 10/12/2026. Hasta el 10/12 este caso se llamaba «El flujo que reintenta sin parar».

- **Situación (borrador):** una acción del agente falla y se reintenta una y otra vez, por ejemplo al reabrir o escalar una incidencia. Nadie ha puesto un límite que el agente no pueda saltarse.
- **Qué falta:** una regla fuera del modelo que diga «hasta aquí», y que ante la duda bloquee.
- **Qué aporta el repo:** una política YAML fail-closed con un máximo de 3 reintentos. Con 8 reintentos el resultado es DENY → BLOCKED, sin aprobación ni despliegue. El modelo de Foundry explica el bloqueo, pero no lo decide.
- **Estado:** la política y el bloqueo son reales en local y en la API desplegada en el entorno de desarrollo. Los datos son **sintéticos**.
- **Escenario:** 02 · Ocho reintentos.
- **Érika completa:** ¿dónde pondrías hoy ese límite: en el flujo, en el agente o en ningún sitio?

### Caso 3 · «Funcionaba el martes»

- **Situación (borrador):** alguien mejora las instrucciones o un tema del agente. Las respuestas empeoran y nadie se entera hasta que se quejan los usuarios.
- **Qué falta:** una puerta de calidad antes y después del cambio, y una forma comprobable de volver a la versión buena.
- **Qué aporta el repo:** si la calidad de v2 cae a 0,73, se vuelve a v1 con comprobación de huella (SHA-256) y versión activa. El resultado es ROLLED_BACK_LOCAL.
- **Estado:** vuelta atrás **solo local**, en un manifiesto de sandbox. No hay rollback en Azure ni en Copilot Studio.
- **Pista para Érika:** el 9/12 ya comparamos dos versiones de las instrucciones con Evaluate de Copilot Studio. Puede contar qué le da el producto y qué le falta: un límite que bloquee y una vuelta atrás comprobable.
- **Escenario:** 03 · Regresión.
- **Érika completa:** ¿cómo versionas y vuelves atrás hoy un agente en un cliente?

### Caso 4 · «Enséñame con qué datos lo decidió» → caso de la demo

- **Situación (borrador):** seguridad o auditoría pregunta por qué el agente propuso un cambio y con qué evidencia. Si falta un dato, nadie puede responder.
- **Qué falta:** una traza por decisión y la regla de que sin evidencia no se decide.
- **Qué aporta el repo:** cada misión lleva su traceId y su procedencia (LIVE, REPLAY o SIMULATED). Si falta la traza de correlación, el resultado es DENY → BLOCKED. En la API desplegada, la traza llega a Application Insights.
- **Estado:** el bloqueo por evidencia ausente es real en local, con datos **sintéticos**. En la API desplegada, cada misión llega a Application Insights con su traceId (verificado el 9/12). La aprobación humana con Power Automate **no está implementada**.
- **Escenario:** 04 · Evidencia ausente. La demo recorre también 01–03 sobre INC-2042.
- **Érika completa:** ¿te lo han pedido alguna vez? ¿Qué entregaste?

### Caso C · «El cambio de instrucciones que nadie revisó» → real, en #10

- **Situación (real, entorno de desarrollo, 9/12):** en Evaluate de Copilot Studio, las instrucciones publicadas y las nuevas empatan a 4 de 5 en «Comparar significado». Pero con las publicadas, el agente **enviaba misiones que nadie le había pedido**. El número global no lo enseña; cada caso sí.
- **Para qué sirve en la charla:** es la única anécdota real y la encontró la herramienta del producto, que es el terreno de Érika. Responde al «¿y a mí qué?» de quien publica agentes: retocar instrucciones sin una batería es publicar a ciegas.
- **Qué aporta el repo:** la captura `evaluate-compare` y los CSV saneados en [`copilot-studio/evaluation/`](../copilot-studio/evaluation/README.md). Después, en #15: quien propone no aprueba, y la puerta de publicación.
- **Estado:** Evaluate es real. La revisión humana está construida y publicada, y verificada solo en el panel de prueba; Teams con las dos cuentas queda para la prueba conjunta ([status](status.md)).
- **No es una diapositiva nueva:** va en el pie de #10, en su nota y en la tarjeta de Érika.
- **Érika completa:** ¿te ha pasado en un cliente? Si encaja, el método «Capability use» de Evaluate comprueba si el agente usó una herramienta concreta ([Learn](https://learn.microsoft.com/microsoft-copilot-studio/agents-experience/analytics-agent-evaluation-overview#capability-use)); no lo hemos probado en este repo.

## Lo que tienen en común (diapositiva puente)

Los casos 1–4 comparten tres carencias. Esta diapositiva cierra el bloque del problema y abre MerlinOps:

| Hace falta | Pieza del repo |
|---|---|
| Probar que la mejora es mejor | Comparación v1/v2 y puerta de calidad |
| Un límite que el modelo no puede saltarse | Política YAML fail-closed |
| Volver atrás y enseñar la evidencia | Vuelta local a v1 y traza por traceId |

## Estructura propuesta (45 min)

| Bloque | Quién | Diapositivas | Tiempo |
|---|---|---|---|
| Apertura | ambos | Portada · Patrocinadores | 1 min |
| **1. El problema** | Érika cuenta y David pregunta | Casos 0–4 (1–2 diapositivas) · Lo que tienen en común | ~6 min |
| **2. La solución** | David explica y Érika lo aterriza | La aprendiz propone, Merlín comprueba · Presentamos a MerlinOps · Arquitectura · El modelo explica, la política decide · El ciclo | ~7 min |
| **3. La demo** | Érika ejecuta y David lee la evidencia | Mission Control · ¿De verdad ha mejorado? · El escudo · El hechizo que salió mal · Vuelta al ciclo | ~25 min |
| **4. Cierre** | ambos | Qué hacer el lunes (cada caso → su pieza) · Gracias | ~4 min |

Los roles no cambian: Érika propone y ejecuta, y nunca aprueba su propia propuesta. David pide la evidencia y revela el DENY.

## Ya en las diapositivas (10/12, a petición de David)

- #4 «Lo que me encuentro, de menos a más» lleva los casos 0–4 como **casos tipo**. La nota del presentador los marca como BORRADOR.
- #5 «Tres preguntas que el agente no responde solo» es la diapositiva puente.
- El anexo pasa a la charla: #8 «El modelo explica, la política decide», #9 «Una incidencia, de Teams a la traza» y #16 «Cada caso, su respuesta», que cierra cada caso con su escenario.
- #18 «Pruébalo: demos y código» lleva las demos y el QR al repositorio. #19 «Gracias» lleva el QR de valoración de la sesión.
- El runbook y `conference-mode.md` siguen la nueva numeración y el minutaje.

## Pendiente de Érika

- Validar o sustituir los casos de #4. Si cambia alguno, hay que cambiar también su fila en #16.
- Escribir con sus palabras las frases marcadas como borrador en el runbook. Para escena le bastan sus [tarjetas](tarjetas-erika.md): una por intervención, con tres frases cada una.
