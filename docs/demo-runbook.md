# NetCoreConf Barcelona 2026 — Runbook de ensayo (45 minutos)

**Título:** «El aprendiz de agente: magia, telemetría y gobernanza bajo control 🪄». **Érika:** Microsoft MVP · M365 Copilot Specialist. **David:** Microsoft MVP · Microsoft Specialist.

Este guion ejecuta el [Conference Mode y las 10 decisiones del 7 de diciembre](conference-mode.md), con reparto orientado al perfil público de Érika.

**Reparto claro:** Érika es especialista en Copilot Studio, experiencia del usuario, adopción, privacidad y valor de negocio. Su papel como «aprendiz» se refiere a aprender el **motor de ingeniería** de MerlinOps, no a ser principiante en su producto. **Érika ejecuta la demo en Slidev**: propone cada mejora y la lanza: en los actos 1 y 3 pulsa ▶ en el panel #12 y en el acto 2 se la pide al agente de Copilot Studio con su propia conexión (respaldo: ▶ en #12). Nunca aprueba su propia propuesta. **David (Merlín)** prepara el entorno (API y preflight), lee la evidencia, explica arquitectura y seguridad, revela el `DENY` y toma el control solo para pasar a Replay. El acto 2 se hace en el agente **solo en el modo A parcial**: el agente publicado «MerlinOps Aprendiz (Upgraded)» envía `INC-2042` a la API de MerlinOps desplegada en Azure, con la identidad de Érika, y la evaluación sigue siendo sintética ([conexión](../copilot-studio/live-connection.md)).

## 0. Entorno reproducible de conferencia

En PowerShell, desde la raíz del repo, sin iniciar despliegues ni autenticar servicios cloud. Empieza con el clon limpio (`git status --short` sin cambios).

**Para ensayar la PR #33 antes de fusionarla**, usa su commit actual sin modificar tu rama local:

```powershell
git fetch origin refs/pull/33/head
git switch --detach FETCH_HEAD
./tools/conference-preflight.ps1
```

**Después de fusionarla**, actualiza `main` y comprueba los recursos:

```powershell
git switch main
git pull --ff-only origin main
./tools/conference-preflight.ps1
```

Una vez, desde la raíz (o si cambia `package-lock.json`):

```powershell
cd slides; npm ci; cd ..
```

Terminal A, con todo bajo Aspire: la API en `localhost:5080`, Slidev en `localhost:3030` y el dashboard que se usa en el acto 1, minuto 19–20:

```powershell
dotnet run --project src/MerlinOps.AppHost
```

El preflight con `-ExerciseLocal` es el recurso `preflight` del dashboard, debajo de `merlinops-api`: se lanza con **▶** y espera a que la API esté arriba. Al acabar pasa a «Finished» **tanto si pasa como si falla**: lo que cuenta es el código de salida 0 y que la consola termine en `[PASS] Tres casos ejecutados…`. Con cualquier otro código, el motivo está en su consola. El AppHost **no** ejecuta `npm install`.

**Plan B, si el AppHost no arranca:** las tres terminales de siempre. Slidev funciona igual y en el acto 1 se enseña la captura del dashboard. **No mezclar** el AppHost con estas terminales: comparten `localhost:5080` y `localhost:3030`.

```powershell
# Terminal A
dotnet run --project src/MerlinOps.Api
# Terminal B
cd slides; npm run dev
# Terminal C, desde la raíz
./tools/conference-preflight.ps1 -ExerciseLocal
```

**Proyección sin botones (con la vista de presentador).** Si se proyecta con la vista de presentador de Slidev (`/presenter/N` en el portátil y la diapositiva en el proyector, en el **mismo navegador**), los paneles de Mission Control y de la comparación v1/v2 se ven en el proyector **sin controles** y reflejan lo que se hace en la vista de presentador: replay, eventos SSE, resultado y errores. Por eso Érika pulsa ▶ en la **vista de presentador**, no en el proyector. Si se cierra la vista de presentador, en unos 3 s vuelven los controles a la proyección. **Con la pantalla duplicada** (sin vista de presentador) no cambia nada: los controles siguen en la diapositiva. La sincronización es local (`BroadcastChannel`, mismo origen); si las dos ventanas están en navegadores distintos no se sincronizan y la proyección conserva sus controles. No es un control de acceso: quien decide sigue siendo la API.

La primera modalidad del script solo comprueba assets locales. `-ExerciseLocal` hace peticiones únicamente a `localhost:5080` y ejercita tres **casos sintéticos**. **No consulta Azure**, no valida despliegues Foundry ni prueba que Copilot Studio esté conectado.

**Solo para el modo A parcial (acto 2 en el agente):**

- **David** comprueba que la API desplegada responde `/health` 200. Desde el 9/12/2026 mantiene una réplica encendida, así que no hay arranque en frío ([hosting](live-hosting.md#always-on-for-the-talk-2026-12-09)).
- **Érika** abre el agente en Teams o en Microsoft 365 Copilot con su propia cuenta, empieza un chat nuevo y comprueba que el saludo dice «LIVE · Datos sintéticos · Conectado a la API de MerlinOps». El buscador de Teams **no** encuentra el agente porque está compartido solo con los ponentes: la primera vez se abre con el enlace que le pasa David (o con «Ver en Teams» desde Copilot Studio).
- **Érika** hace una misión de prueba antes de salir a escena y comprueba que el agente delega en `MerlinOps-A2A-Endpoint`. Así se confirma que la conexión A2A y la REST de respaldo siguen válidas, y que no aparece ningún inicio de sesión delante del público.
- **David** deja Application Insights en una ventana aparte en **pantalla completa** (F11 o ventana de aplicación, sin barra de direcciones): la URL del portal lleva el dominio del tenant y el GUID de la suscripción. Ocultar el menú de cuenta y ampliar solo el panel de resultados antes de proyectar.
- **David** deja preparada en **Logs** de Application Insights esta consulta, guardada como «MerlinOps · misión por traceId», con el intervalo «Últimas 24 horas». Muestra solo los campos de la misión. En escena, **no abrir «Transacción completa»**: enseña el host de la API y el endpoint de Foundry, que la captura `appinsights-deny` no muestra, y la charla se graba.

  ```kusto
  dependencies
  | where operation_Id == "<traceId>" and name == "merlinops.mission.evaluate"
  | project timestamp,
      scenario   = tostring(customDimensions["merlinops.scenario"]),
      provenance = tostring(customDimensions["merlinops.data_provenance"]),
      decision   = tostring(customDimensions["merlinops.decision"]),
      reason     = tostring(customDimensions["merlinops.decision_reason"]),
      outcome    = tostring(customDimensions["merlinops.outcome"])
  ```

  Comprobada el 10/12 (solo lectura) con la misión DENY de la captura: devuelve `incident-policy-block`, `LOCAL_SYNTHETIC`, `DENY`, `INCIDENT_RETRY_LIMIT`, `BLOCKED`. El `traceId` que devuelve el agente es el `operation_Id`.
- Comprobar que no queda ninguna misión en curso: la API acepta una a la vez y responde 429 hasta 60 s.
- Si algo de esto falla, el acto 2 se hace en #12 (modo C) sin intentar reparar nada en la nube durante la charla.

Las misiones de Copilot Studio se evalúan en la **API desplegada**; el panel #12 de Slidev usa la **API local**. Son dos ejecuciones distintas del mismo motor: no presentar lo que se ve en #12 como el resultado de la misión de Copilot Studio.

Abrir Slidev en `http://localhost:3030`. La charla sigue un hilo: **problema → solución → demo → cada caso con su respuesta → demos → gracias**. Portada oficial **#1**, patrocinadores **#2**, introducción dual **#3**; el problema: casos de Érika **#4** y las tres preguntas que comparten **#5**; la solución: MerlinOps **#6**, arquitectura y «¿razonar o workflow?» **#7**, «el modelo explica, la política decide» **#8** y una incidencia de Teams a la traza **#9**; el ciclo **#10**, Replay de reserva **#11**, comparador MAF real local **#12**, gobernanza **#13**, rollback **#14**, vuelta al ciclo **#15**; cada caso, su respuesta **#16**; qué hacer el lunes **#17**, demos y QR al repositorio **#18** y gracias con el QR de valoración de la sesión **#19**. No hay anexo: todo va antes de «Gracias».

### Dashboard de Aspire en local (acto 1, minuto 19–20)

**Va en el acto 1, en #12, justo después de que Érika ejecute v1 vs v2 (minuto 19–20, 45–60 s, David).** Decidido el 10/12; **pendiente de ensayo**. Detalles técnicos y límites en [dashboard de Aspire](aspire-dashboard.md).

- **Qué aporta:** la traza de la ejecución local **al momento**, sin los cinco minutos de espera de Application Insights. Tras `POST /api/incident/compare` se ven en cascada los workflows `incident-guardians-v1` y `incident-guardians-v2`: IncidentPlanner y los cuatro Guardianes. Es la prueba de «cuatro Guardianes en un grafo MAF real». Para un público de .NET, el dashboard de Aspire es reconocible.
- **Arranque:** la terminal A arranca el AppHost (ver arriba) con la API y Slidev. Las direcciones no cambian: `localhost:5080` y `localhost:3030`.
- **No suma tiempo:** sustituye parte de la lectura de David en el acto 1; el acto sigue en 15–22.
- **Calentar la API antes de salir a escena (David):** con el AppHost en marcha, ejecutar una vez la comparación (▶ en el recurso `preflight` del dashboard o ▶ en #12). Así la primera ejecución en escena no paga el arranque en frío. Aun así, no comparar duraciones.
- **Qué decir y qué no:**
  - Los datos son **sintéticos** y la ejecución es local.
  - **No comparar las duraciones de v1 y v2**: v1 se ejecuta primero y paga el arranque en frío. No es una mejora.
  - Las «9 → 4 llamadas» no son spans.
  - El chip «Live run» del dashboard significa que el AppHost está en marcha, no el modo LIVE.
  - Las misiones del acto 2 no aparecen aquí: van a la API desplegada y a Application Insights.
- **Antes de proyectar (David):** abrir la URL de inicio de sesión que imprime la consola en una ventana aparte, cerrar el aviso de actualización de Aspire y quedarse en «Seguimientos». **No abrir la ficha de ningún recurso**: enseña la ruta local o la línea de comandos con la carpeta del usuario. No revelar las variables de entorno. Captura de respaldo del waterfall: `slides/public/captures/aspire-trace.png` (registrada en `slides/data/captures.json`). Con Slidev en marcha, también se abre en `http://localhost:3030/captures/aspire-trace.png`.
- **Ensayo:** el cambio Slidev → dashboard → Slidev, con el tiempo cronometrado y la legibilidad del waterfall en el proyector. Ensayar también el arranque completo desde el AppHost (Slidev y ▶ del preflight) y el plan B de tres terminales.

## Frases de Érika: estado

Para escena, Érika tiene sus [tarjetas](tarjetas-erika.md): una por intervención, con tres frases cada una (qué quiere, qué hace y qué significa), sin necesidad de memorizar este runbook.

Las frases marcadas **(borrador)** se añadieron el 9/12/2026 para completar el guion y están **pendientes de que Érika las revise y las haga suyas**. Son orientativas: puede cambiarlas siempre que no afirme nada que no esté demostrado (ahorros, cifras de Foundry, una explicación del modelo). Desde el 9/12/2026 sí está demostrado que su agente de Copilot Studio envía la incidencia a la API de MerlinOps y lee el resultado, con datos sintéticos, y que un modelo de Foundry explica esa decisión sin poder cambiarla; las frases del modo A parcial se apoyan en eso. Sigue sin estar demostrado ningún ahorro real ni ningún coste de Foundry.

## Apertura (0–3 min) · #1–#3

**Érika, apertura en #3 (borrador, 30–45 s):**

> «En M365 Copilot y Copilot Studio, el caso de uso y la experiencia van primero. Yo propongo qué delegar y cómo sabremos si mejora; Merlín me enseña el motor y pide las pruebas. Hoy venimos a comprobarlo juntos».

**David:** se presenta como Merlín y explica arquitectura, evidencias, políticas y recuperación.

## El problema (3–8 min) · #4–#5

**Érika, en #4 (borrador, casos pendientes de que los valide):** cuenta los casos que le llegan, de menos a más. El 0 lo resuelve Copilot Studio sin nada más; los casos 1–4 piden medir si una mejora es mejor, poner un límite que el modelo no pueda saltarse, volver atrás y enseñar la evidencia. Los casos están en [el borrador](storytelling-borrador.md): Érika los sustituye por ejemplos suyos; hasta entonces no se presentan como clientes reales.

**David, en #4:** pregunta qué falta en cada caso, sin responder todavía.

**Érika, en #5 (borrador):** «Las tres preguntas se repiten: ¿es mejor de verdad?, ¿quién pone el límite?, ¿y si sale mal? Esto ya no es configurar un agente: es arquitectura».

## La solución (8–13 min) · #6–#9

**Érika, Copilot Studio y delegación en #6–#7 (borrador, 30–45 s):**

> «En Copilot Studio defino qué hace el agente, con qué datos y para quién. Aquí propongo delegar una incidencia y comprobarla con las mismas evidencias: comparar versiones, bloquear lo que supera la política y demostrar cómo volver a la versión local anterior».

**Solo en el modo A parcial, Érika añade (borrador):** «Y esto no es una maqueta: mi agente de Copilot Studio va a enviar una propuesta al motor de MerlinOps. Los datos son sintéticos, y quien decide no es mi agente». Decir «con mi identidad» solo si la [comprobación de identidad](../copilot-studio/live-connection.md#evaluation-over-a2a-2026-12-10) confirma que A2A lleva la de Érika.

**Solo en los modos B y C, Érika añade (borrador):** «Hoy veréis mi agente y el motor por separado».

**David:** explica el motor MAF, las evidencias, la política y la recuperación local, y las fronteras LIVE/LOCAL. Los nombres de los Guardianes son recursos narrativos, no promesas de agentes de IA ni de medición de costes. En #7: «¿razonar o workflow?». Es una ilustración con secuencias sintéticas predefinidas: v1 repite pasos, como pasa cuando se decide cada vez; v2 fija la secuencia. Ningún agente elige los pasos de v1 en esta demo. El modelo explica, la regla decide.

**David, en #8:** por qué la política decide y el modelo solo explica: problema, decisión y consecuencia de cuatro decisiones de diseño. **Érika** pregunta por qué no dejar decidir al modelo.

**Érika, en #9 (borrador):** cuenta la petición que hará en el acto 2 y lo que espera recibir; **David** nombra cada salto (Copilot Studio → Entra ID → API en Container Apps → política → Application Insights) y quién decide.

## El ciclo (13–15 min) · #10

**Érika, presentación de los tres actos en #10 (borrador):** «Primero comparamos v1 y v2 con las mismas evidencias; después bloqueamos la propuesta que supera el límite de reintentos; y, si la versión nueva falla, demostramos la restauración local».

**Dos comparaciones, dos nombres.** En #10 se comparan **instrucciones** del agente (Evaluate en Copilot Studio): el texto publicado frente al de las instrucciones nuevas. En el acto 1 (#12) se compara el **workflow** de MerlinOps: v1 frente a v2. En escena, «v1» y «v2» se dicen solo del workflow; la captura de Evaluate ya no los usa.

**Clics en #10:** → amplía Evaluate, → amplía Application Insights, → vuelve a la diapositiva completa. Los clics se ven igual en la vista de presentador y en el proyector.

**Érika, con la captura de Evaluate (borrador):** «Esto ya lo tenéis en Copilot Studio: la misma batería de pruebas con las instrucciones publicadas y con las del borrador. No publico nada hasta ver la comparación». La captura es real (9/12/2026, entorno de desarrollo): los dos textos aprueban 4 de 5 en «Comparar significado», pero con las instrucciones publicadas el agente envía misiones que nadie ha pedido y con las nuevas no. La nota que se puede decir: «el número empata; la evidencia está en cada caso, y el evaluador también se diseña». Es el **caso C** ([casos](storytelling-borrador.md)), la única anécdota real de la charla, y el pie de #10 ya lo dice.

**David, con la captura de Application Insights:** de dónde sale la evidencia. Es la telemetría de la API a la que llama el agente (misión, `traceId`, decisión), no la telemetría propia de Copilot Studio. Presenta los ocho pasos del ciclo y dónde encaja cada acto.

## Acto 1 — ¿mejora realmente? (15–22 min) · `incident-improvement`

Es la comparación del **workflow** (v1 frente a v2), no la de instrucciones de #10.

**Érika, voz de negocio (30–45 s):**

> «En Copilot Studio quiero que un agente se encargue de una incidencia, pero no me basta que diga que es más inteligente. Necesito que pueda delegar, dar menos pasos, preservar la calidad y explicar qué hizo. Si no puedo medirlo, no puedo confiar en él».

Versión más corta y cercana (borrador, 10/12): «Cuando le digo a un cliente “la versión nueva es mejor”, lo primero que me pregunta es “¿mejor que qué?”. Pues vamos a comparar: misma incidencia, mismas pruebas». INC-2042 es la de #4: pedidos que fallan a ratos con 503 (sintética).

**En el modo A parcial, el acto 1 no pasa por el agente:** la misión `PASS` → `AWAITING_HUMAN_REVIEW` se enseña como captura (`mission-pass-review`) en la vuelta al ciclo (#15). Así solo hay una misión en directo y no se arriesga la ventana de 60 s antes del acto 2.

**Anticipo hipotético antes de pulsar ▶ (borrador; aún no se ha ejecutado la comparación ni se conoce el resultado):**

- **Érika:** «He reducido las llamadas. ¿Ya puedo presumir?».
- **David:** «Primero, las evidencias».
- **Érika:** «Merlín no firma ni un hechizo sin documentación».

**Érika:** selecciona **01 · Optimización supervisada** en Slidev #12 y pulsa **▶ Ejecutar v1 vs v2**.

**Érika, al pulsar ▶ (borrador):** «Misma incidencia, mismas pruebas. Lanzo la versión actual y la mejorada, y que hablen los datos».

**David:** lee la evidencia y enseña la correlación y la calidad con el mismo incidente `INC-2042`.

**David, minuto 19–20, en el dashboard de Aspire (45–60 s; [detalles](#dashboard-de-aspire-en-local-acto-1-minuto-1920)):** cambia a la ventana de «Seguimientos» y abre la traza `POST /api/incident/compare`.

- **Qué dice (borrador):** «Esto es lo que acaba de pasar, al momento: el mismo grafo de Guardianes de Agent Framework, primero con v1 y luego con v2. Datos sintéticos, en este portátil. En la nube esta misma traza tarda unos cinco minutos en llegar; por eso, la misión del acto 2 la buscaremos al final».
- **Qué no dice:** no compara las duraciones de v1 y v2 ni presenta las «9 → 4 llamadas» como spans.
- **Después:** vuelve a Slidev.
- **Respaldo:** si el dashboard no está disponible, enseña la captura `aspire-trace` y dice que es de un ensayo, no de esta ejecución.

**Resultado que se puede decir:** v1 9 llamadas de herramienta local, v2 4, un 55,6 % de reducción **de ese fixture**, cuatro Guardianes en un grafo MAF real, duraciones del proceso local, estado de evaluación y trazabilidad. **No** afirmar reducción de tokens/coste Azure; en #12 no interviene Foundry. **v2 está predefinido**: la modificación autónoma elegida como meta no existe todavía.

**Érika, ante el resultado (borrador):** «Cuatro pasos en lugar de nueve en este caso de prueba, y la misma calidad. Eso sí lo puedo defender ante negocio».

**Érika pregunta:** «¿Y si le pido una mejora que parece buena, pero que es insegura?».

## Acto 2 — El hechizo que se bloquea, en directo (22–28 min) · `incident-policy-block`

**Érika:** «Propongo ocho reintentos para cerrar más rápido. ¿Quién se ocupa de que ese agente no incumpla las reglas? ¿Y qué pasaría con nuestros datos?».

**Solo en el modo A parcial** (si no, directamente el respaldo de #12). Es un turno en el agente, que delega por **A2A** en `MerlinOps-A2A-Endpoint`. **A2A no se explica en escena**: el público ve que el agente envía la propuesta y que la política decide. Si alguien pregunta por el protocolo, David lo contesta en una frase al final, como en [el flujo del conector](../copilot-studio/live-connection.md#evaluation-over-a2a-2026-12-10):

1. **Érika (borrador):** «Se lo pido a mi agente, como lo haría cualquier persona de la empresa: evalúa la propuesta de los ocho reintentos para INC-2042. Dime también el traceId». El agente delega en `MerlinOps-A2A-Endpoint` y, en esa misma respuesta, devuelve `DENY` → `BLOCKED`, `humanApproval: NOT_REQUESTED`, el identificador de la misión y el `traceId`. Puede añadir una «explicación generada por el modelo» (`gpt-5-mini`). La escribe **después** de que la política haya decidido y no cambia la decisión. Si ese día el modelo no responde, la decisión llega igual, sin explicación. Si la respuesta solo confirma que la misión está en curso (A2A espera hasta 20 s), Érika pide «¿Cómo ha quedado la misión?». El agente la lee entonces con `GetMission`, la vía REST de respaldo. **Pendiente:** qué identidad lleva la llamada A2A; se comprueba en la [prueba conjunta](#prueba-conjunta-antes-del-ensayo). Hasta entonces no se dice en escena que va «con su conexión». No hay consola de operador.
2. **Comprobar en el ensayo** que la respuesta muestra el `traceId`. Lo incluye la respuesta A2A desde la versión de la API que lo añade. Si no aparece, David busca en #15 por la hora y la decisión `DENY`: la API acepta una misión a la vez, así que es la única de esos minutos.
3. **David** lee esos campos en pantalla. La decisión la ha tomado la política del backend, no el agente de Érika ni el modelo. Si la explicación cita una reducción del 55,6 %, es la del caso de prueba sintético, no un ahorro medido.

**David:** anota el `traceId` y lo dice en voz alta: «Esta misión la vamos a buscar en Application Insights; la telemetría tarda unos **cinco minutos** en llegar». Mientras tanto, enseña la captura `appinsights-deny` de #10 para explicar qué aparecerá. **La búsqueda en directo se hace al empezar la vuelta al ciclo (#15, minuto 33)**, cuando ya ha pasado ese tiempo, con la consulta guardada: escenario, `LOCAL_SYNTHETIC`, decisión `DENY`, motivo y resultado `BLOCKED`. Sin usuario ni correlación en las etiquetas, y sin abrir «Transacción completa».

**Si falla el directo, pasar a #12 sin discutirlo en escena:**

| Síntoma | Qué hacer |
|---|---|
| 403 (la conexión de Érika no está autorizada) | Érika escoge **02 · Merlín bloquea un riesgo** en #12 y pulsa ▶; David enseña la captura `appinsights-deny` de #10. |
| Queda una misión en curso (por A2A el agente dice que hay otra; por REST, 429) | Esperar hasta 60 s a que termine la anterior o usar el mismo respaldo de #12. |
| Aparece la tarjeta de inicio de sesión de la conexión | No completarla en escena: respaldo de #12. La conexión se deja hecha antes de salir. |
| El agente responde sin delegar en `MerlinOps-A2A-Endpoint` o con otro escenario | Repetir la petición una vez con «evalúalo con MerlinOps-A2A-Endpoint y el escenario incident-policy-block»; si no, respaldo de #12. |
| 409 (correlación reutilizada) o devuelve una misión del ensayo | Pedir una evaluación nueva; si vuelve la del ensayo, decirlo y usar el respaldo de #12. |
| Sin red o el agente no responde | Mismo respaldo de #12. Decirlo: «Os lo enseño en local; es la misma regla». |
| La búsqueda en Application Insights sale vacía en #15 | La ingesta aún no ha llegado: enseñar la captura `appinsights-deny` y decirlo. |
| El acto 2 se hizo en #12 | No hay `traceId` que buscar: en #15, saltar la búsqueda y enseñar la captura `appinsights-deny`. |
| No se anotó el `traceId` | No buscar por la hora: en esa ventana puede estar la misión de prueba de Érika y alguna que el agente envíe sin que se la pidan. Enseñar la captura `appinsights-deny`. |

**Érika, ante el DENY (borrador):** «Y no lo ha bloqueado otro agente opinando: lo ha bloqueado una regla. Eso es lo que le explicaría a un responsable de seguridad».

**David:** explica el bloqueo. Presenta límite de **3 reintentos**, `DENY` backend independiente de la recomendación de un agente, ausencia de autorizaciones y despliegues. Un `PASS` técnico **no** es aprobación humana.

**David, en #13, con palabras de bar (borrador):** «Ocho reintentos contra un servicio que ya da 503 no lo arreglan: le impiden recuperarse. Mi agente, el modelo y yo podemos opinar lo que queramos; quien dice “hasta aquí” es una regla escrita, y ante la duda dice que no». La fuente, si alguien pregunta, es el antipatrón [Retry Storm](https://learn.microsoft.com/azure/architecture/antipatterns/retry-storm/) de Microsoft Learn. **Matiz para preguntas:** los 3 reintentos están en `policies/guardrails.yaml`; la puerta de calidad del 90 % del caso INC-2042 es una regla determinista del backend (`PolicyEngine.EvaluateIncidentWorkflow`), no un valor del YAML.

**Érika, al terminar el acto 2 (solo en el modo A parcial, para la revisión con cuatro ojos de #15):** cuando la misión DENY ya ha respondido, pide en su Teams «Evalúa la mejora propuesta para INC-2042»; si la prueba conjunta mostró que A2A lleva la identidad de David, añade «con SubmitMission». Es la misión PASS que se revisa en #15, y caduca a los 30 minutos. Si falla o se pasa el tiempo, no se reintenta: #15 se queda con la frase de la pantalla.

**Puente de Érika:** «Aunque supere las comprobaciones, ¿cómo demostramos que puede recuperarse si v2 se degrada?».

## Acto 3 — Una recuperación demostrable (28–33 min) · `incident-regression`

**Érika:** «Cuando adoptamos agentes en la empresa, la confianza se gana también recuperándose. No quiero una animación que ponga “rollback”; quiero pruebas».

**Érika:** escoge **03 · Regresión y rollback local** y ejecuta.

**Érika, al pulsar ▶ (borrador):** «Lanzo el caso en el que v2 sale mal. Quiero ver qué pasa cuando una mejora falla».

**David:** comprueba el resultado. Demuestra degradación **sintética** del caso y restauración auténtica del archivo/manifiesto local v2→v1, hash **SHA-256** comprobado. No es rollback de Azure ni de un servicio empresarial real.

**Érika, ante la restauración (borrador):** «Ha vuelto a v1 y la huella coincide con la original. Esa es la diferencia entre decir “rollback” y demostrarlo».

**Cuarto escenario:** `incident-missing-evidence` → `DENY` por falta de traza no se ejecuta en directo; se cuenta en #16 como respuesta al caso 4.

## Vuelta al ciclo (33–38 min) · #15

**Érika, en #15 (borrador):** «Y si la propuesta sí cumple las reglas, ¿quién la aprueba?».

**Clics en #15:** → amplía la misión PASS, → amplía la publicación, → vuelve a la diapositiva completa.

**David:** primero pega su `traceId` en la consulta guardada de Application Insights y busca la misión DENY que lanzó Érika en el acto 2 (ver respaldo si sale vacía). Después enseña la captura de la misión con PASS que queda en `AWAITING_HUMAN_REVIEW`: el sistema se detiene y una persona decide. Explica qué comprobaría un aprobador (la evidencia, las reglas superadas, el plan de vuelta atrás), sin escenificar una aprobación. Después, **la revisión con cuatro ojos en directo** (1–1,5 min; solo existe si la prueba conjunta salió bien con las dos cuentas, porque si no esta parte del runbook no se habría fusionado):

1. **Érika, en su Teams (borrador):** «Mi propuesta ha pasado las reglas, pero yo no puedo aprobar la mía. Vamos a comprobarlo: aprueba mi misión». Se espera un 403, que Copilot Studio envuelve en «You don't have permission to use this tool». Érika no tiene el rol de revisora; y aunque lo tuviera, la API rechaza aprobar lo propio (`SELF_REVIEW_FORBIDDEN`).
2. **David, en su Teams:** «Aprueba la misión de Érika». El agente repite misión y decisión y pregunta «¿Lo confirmas?». David contesta «Sí» y la API responde `APPROVED_NO_DEPLOYMENT`.
3. **David:** «Aprobar no ha desplegado nada. Es una decisión de una persona, con su identidad, y queda en la traza».

**Preparación:** la misión PASS la crea Érika **al terminar el acto 2**, cuando la del acto 2 ya ha respondido (la API acepta una misión a la vez). Pide «Evalúa la mejora propuesta para INC-2042»; si la prueba conjunta mostró que A2A lleva la identidad de David, añade «con SubmitMission». La revisión caduca a los 30 minutos, así que no sirve una misión creada antes de la charla. **No redesplegar** la API el día de la charla: las misiones pendientes viven en memoria. **Si falla algo o vamos tarde:** David dice «Quien propone no aprueba, y aprobar no despliega nada», como dice la pantalla, y sigue sin reintentar. Después, la captura de la puerta de publicación: la etiqueta Published del agente dice «Último guardado: 19:40» y «Última publicación: 17:25». Lo guardado después no llega a los usuarios hasta que alguien publica. No hemos encontrado una lista de versiones publicadas en esta versión de Copilot Studio: no la prometas.

**Érika, valor para la organización (borrador, 30–45 s):**

> «¿Qué gana una organización con esto? Poder decir que sí a un agente con pruebas en la mano: qué mejoró, qué se bloqueó y cómo se vuelve atrás. Y qué no es aceptable: que el agente apruebe sus propios cambios o que nos enseñe ahorros que nadie ha medido».

## Cada caso, su respuesta (38–40 min) · #16

**Érika:** recuerda cada caso de #4. **David:** lee el resultado de cada uno y lo que no ocurre (nadie aprueba, no hay despliegue, no hay rollback en Azure). El caso 0 no necesita MerlinOps.

## Cierre (40–45 min) · #17–#19

**David, en #17:** qué hacer el lunes con las herramientas que ya tienen; costes de Foundry N/D: la inferencia es real, pero el coste no se mide. Desde el 10/12, #17 se lee por perfil, con la función del producto nombrada: Érika lee «si creas el agente» (Evaluate antes de publicar, que mire lo que hace y no solo la nota, como en el caso C; Monitor después) y David lee «si lo operas» (regla escrita fuera del modelo y vuelta atrás probada: no viene de serie, es el repo de #18) y «si lo apruebas» (pipelines de Power Platform con aprobación; telemetría del entorno en Application Insights, en preview). **Matiz para preguntas:** esa telemetría registra lo que hizo el agente, no decisiones de una política como el `DENY` de MerlinOps.

**Érika, cierre en #17 (borrador, 20–30 s):**

> «Mi recomendación es un camino: usar, delegar, construir, automatizar y gobernar. Hoy hemos visto los dos últimos pasos, los que convierten una demo en algo que una empresa puede adoptar. Merlín, ¿la última lección?».

**David:** «Un `PASS` técnico no autoriza ningún cambio». En #18, las demos para probar en local y el QR al repositorio. En #19, gracias y el QR para valorar la sesión.

## Minutaje y turnos

| Min | Contenido | Érika | David |
|---|---|---|---|
| 0–3 | #1, #2, #3 | Se presenta; propone, no aprueba | Se presenta como Merlín: pide las pruebas |
| 3–8 | #4–#5 · el problema | Cuenta sus casos, de menos a más, y lo que tienen en común | Pregunta qué falta en cada caso |
| 8–13 | #6–#9 · la solución | Qué delegar y cómo comprobarlo; el recorrido desde Teams | Motor, arquitectura y «el modelo explica, la política decide» |
| 13–15 | #10 | Presenta los tres actos; captura de Evaluate | Captura de Application Insights; de dónde sale la evidencia |
| 15–22 | #12 | Define valor y calidad; ejecuta v1 vs v2 | Lee la mejora y enseña medición local; minuto 19–20, la traza en el dashboard de Aspire |
| 22–28 | Agente (modo A parcial) + #13 (respaldo #12) | Pide ocho reintentos al agente en directo y luego el resultado | Anota el `traceId`, avisa del retraso de unos cinco minutos y revela el DENY |
| 28–33 | #12 + #14 | Pide prueba de recuperación y lanza el rollback | Comprueba que la huella coincide (SHA-256) |
| 33–38 | #15 (Replay #11 solo si conviene) | ¿Quién aprueba? Valor para la organización | Busca en Application Insights la misión del acto 2; aprobación contada tal cual; publicación |
| 38–40 | #16 | Recuerda cada caso del principio | Lee el resultado de cada uno y lo que no ocurre |
| 40–45 | #17, #18, #19 | Qué hacer el lunes; cierre: usar → delegar → construir → automatizar → gobernar | PASS no autoriza cambios; demos y QR al repo; gracias y QR de valoración |

## Modos de puesta en escena

Se elige el nivel más alto cuya condición se haya comprobado **ese mismo día** en el portátil de la charla. Si falla en escena, se baja un nivel sin reparar nada en la nube.

| Nivel | Condición verificable | Guion |
|---|---|---|
| **A · FULL LIVE** | Copilot→MAF→Foundry autenticado, inferencia real con métricas, eventos mientras se ejecutan, permisos, controles, calidad y ensayos completados. **Aún pendiente:** eventos en directo y medición de coste; hoy el modelo solo explica la decisión. | Érika inicia en Copilot Studio y David muestra correlación real de extremo a extremo. |
| **A parcial · Copilot Studio y Foundry conectados, sin eventos en directo** | El agente publicado responde con el saludo «LIVE · Datos sintéticos»; la conexión de Érika ha hecho una misión de prueba ese día; la API desplegada responde `/health`. **Verificado el 9/12/2026 con la conexión de David desde el panel de prueba, Microsoft 365 Copilot y Teams, con explicación de `gpt-5-mini`; pendiente con la de Érika.** | Actos 1 y 3 en #12; acto 2 en el agente de Érika (DENY con la explicación del modelo); búsqueda en Application Insights en #15. Decir: «datos sintéticos; el modelo explica, no decide; el panel es otra ejecución del mismo motor». |
| **B · Copilot real + MAF local** | El Copilot existente funciona en su entorno **pero no delega** al motor. El agente clásico «MerlinOps · Aprendiz», que era el ejemplo de este nivel, se eliminó el 9/12/2026: hoy no hay un agente de reserva sin conexión preparado. | Érika muestra una conversación Copilot auténtica por separado, luego lanza v1/v2 en MAF local; decir explícitamente «no conectados». |
| **C · MAF local SIMULATED** | API y tres casos validados por `-ExerciseLocal`, sin Copilot funcional. | Érika introduce la petición como historia y ejecuta #12; David lee la evidencia. Los datos del incidente son ficticios. |
| **D · REPLAY** | La API no funciona o falla la red. | David abre #11 y recorre los tres actos con el Replay ([pase de Replay](#pase-de-replay-modo-d)). Es un fixture versionado: no atribuirlo a una ejecución actual ni a SSE LIVE. |

**En cada modalidad debe decirse qué es real y qué es ficción.** La selección de FULL LIVE como prioridad no autoriza hacer llamadas de pago o habilitar recursos; se requiere consentimiento independiente para configurar servicios Copilot/Foundry. `/api/integrations/preflight` solo inspecciona el entorno local y **no** acredita cloud.

## Prueba conjunta (antes del ensayo)

Es el paso que decide qué se cuenta en escena: el guion definitivo se escribe sobre el recorrido que funcione con las dos cuentas. Se hace con Érika y David a la vez, cada uno con su cuenta y su propio Teams, en unos 25 minutos. Resuelve también lo que sigue abierto: **qué identidad lleva la llamada A2A** ([comprobación](../copilot-studio/live-connection.md#evaluation-over-a2a-2026-12-10)).

**Comprobado de antemano (solo lectura, 10/12, 12:55 UTC):** la API está en la revisión `--0000010` con una réplica fija; `/health` responde 200 y A2A sin token, 401. A2A y Foundry están activados. La lista de permitidos tiene la cuenta de David y las dos de Érika (miembro e invitada). El rol de revisor `MerlinOps.Operator` lo tiene solo David. El secreto de la conexión A2A caduca el 17/12, después de la charla. Application Insights recibe los spans `merlinops.mission.evaluate` y `merlinops.mission.review`. **Revisado otra vez a las 16:02 UTC:** misma revisión, sana y con todo el tráfico; `/health` 200, la tarjeta A2A 200, la lista de pendientes sin token 401, A2A y Foundry activados y las tres cuentas en la lista de permitidos.

**Antes de empezar**

- **Érika** usa su cuenta de **miembro** del tenant de la demo, no la de invitada, en Teams web en una ventana InPrivate. Abre el agente con el enlace que le pasa David: el buscador de Teams no lo encuentra.
- **David** usa su cuenta en otra ventana y deja Application Insights abierto con la consulta guardada «MerlinOps · misión por traceId».
- Si el agente pide iniciar sesión en una conexión, se completa **ahora**, nunca en escena.
- La API acepta una misión a la vez: entre una petición y la siguiente, esperar a que llegue la respuesta (si no, 429 durante hasta 60 s).
- Las misiones pendientes de revisión viven en memoria de la API: **no redesplegar** entre esta prueba y la charla.
- Una misión espera revisión **30 minutos**; después caduca. B y C deben caber en ese tiempo.
- La regla de cuatro ojos compara **cuentas**, no personas: Érika usa la misma cuenta de miembro durante toda la prueba.

**A · Recorrido base (decide entre el modo A parcial y el C)**

1. **Érika, chat nuevo:** el saludo dice «LIVE · Datos sintéticos · Conectado a la API de MerlinOps».
2. **Érika:** hace la petición del acto 2 tal como la dirá en escena. Se espera `DENY` → `BLOCKED` y el `traceId` en la misma respuesta.
3. **Anotar:** si respondió en un turno, si salió el `traceId` y cuánto tardó.
4. **David, unos cinco minutos después:** pega ese `traceId` en la consulta y encuentra la misma misión: `incident-policy-block`, `LOCAL_SYNTHETIC`, `DENY`, `INCIDENT_RETRY_LIMIT`, `BLOCKED`.

**B · Identidad de A2A**

La API no guarda identidades en la telemetría: la única señal es `selfSubmitted` en la lista de pendientes de David. Por eso Érika crea dos misiones, una por A2A y otra por REST como referencia.

5. **Érika, por A2A:** «Evalúa la mejora propuesta para INC-2042». Se espera `PASS`, «esperando revisión humana» (`humanApproval: REQUESTED`) y un identificador: es la **misión A**.
   - Si aparece una tarjeta para iniciar sesión en `MerlinOps-A2A-Endpoint`, apuntarlo: es buena señal de que A2A usará su identidad. Iniciar sesión con la cuenta de miembro y seguir.
   - Esperar al resultado antes del paso 6.
6. **Érika, por REST:** «Envía INC-2042 a evaluación con incident-improvement usando SubmitMission». Por REST se usan siempre las credenciales de cada persona: esta misión es seguro de Érika. Es la **misión B**. Si contesta que ya hay una misión en curso (`MISSION_IN_PROGRESS`), esperar unos 20 segundos y repetir.
7. **David, en su Teams:** «¿Qué misiones están pendientes de revisión humana?».

| Misión A (A2A) | Misión B (REST) | Qué significa | Seguir en C con |
|---|---|---|---|
| sin `selfSubmitted` | sin `selfSubmitted` | A2A lleva la identidad de cada persona. | la misión A |
| `selfSubmitted` | sin `selfSubmitted` | A2A usa la conexión de David para todos: por A2A, la misión de Érika es de David. **No aprobar ni rechazar la misión A**: las dos darían 403 `SELF_REVIEW_FORBIDDEN`. | la misión B |
| cualquiera | `selfSubmitted` | Algo no cuadra: Érika no está usando su cuenta. Parar y revisarlo antes de seguir. | — |

**C · Revisión humana**

8. **Érika:** pide la lista de pendientes y que apruebe su misión. Se espera 403 en las dos (Copilot Studio lo envuelve en «You don't have permission to use this tool»): no tiene el rol de revisor.
9. **David:** pide aprobar la misión elegida en B; el agente repite misión y decisión y pregunta «¿Lo confirmas?». Con un sí, la API devuelve `APPROVED_NO_DEPLOYMENT`.
10. **David:** «Recházala» → «Sí». Se espera 409 `ALREADY_REVIEWED`: la misión ya tiene una decisión. Se pide la decisión contraria a propósito: si el agente repitiera la misma aprobación con el mismo `reviewId`, la API lo tomaría como un reintento y devolvería 200.
11. **La otra misión de Érika:**
    - Si se siguió con la misión A (fila 1): David rechaza la misión B («Rechaza la misión ‹B›» → «Sí», `REJECTED`) o la deja caducar a los 30 minutos.
    - Si se siguió con la misión B (fila 2): la misión A se deja caducar. Para la API es de David, y la regla de cuatro ojos vale para aprobar y para rechazar: rechazarla también daría 403 `SELF_REVIEW_FORBIDDEN`.
12. **David, unos cinco minutos después:** cada revisión suya deja un span en Application Insights, con el resultado en `result`: la aprobación del paso 9 (`REVIEWED`), el 409 del paso 10 (`ALREADY_REVIEWED`) y, en la fila 1, el rechazo del paso 11 (`REVIEWED`). Los 403 de Érika no dejan span: no tiene el rol de revisor y la API la corta antes de llegar a la revisión.

    ```kusto
    dependencies
    | where timestamp > ago(30m) and name == "merlinops.mission.review"
    | project timestamp,
        decision = tostring(customDimensions["merlinops.review.decision"]),
        result   = tostring(customDimensions["merlinops.review.result"]),
        outcome  = tostring(customDimensions["merlinops.outcome"]),
        approval = tostring(customDimensions["merlinops.human_approval"])
    ```

**Qué se cuenta según el resultado**

| Resultado | En escena |
|---|---|
| A, B con la identidad de Érika y C funcionan | Acto 2 en el agente, y Érika puede decir «con mi identidad». La revisión humana puede entrar en #15, pero antes hay que cambiar #15 y `docs/status.md` en una PR aparte: hoy #15 dice que la aprobación está construida pero falta probarla con dos cuentas. |
| A y C funcionan, pero A2A lleva la identidad de David | Acto 2 en el agente, sin decir «con mi conexión» ni «con mi identidad». Si la revisión entra en #15, la misión de Érika se crea por REST, antes o durante la charla; decidirlo juntos y cambiar #15 en una PR aparte. |
| A funciona, C no (o no da tiempo) | Modo A parcial tal como está en este runbook. #15 no cambia. |
| A no funciona | Modo C: el acto 2 en #12 y la captura `appinsights-deny`. No se intenta reparar en la nube. |

Apuntad el resultado en la PR o en el issue de preparación ([#24](https://github.com/davidop/netcoreconf-barcelona-2026/issues/24)): fecha, hora, commit, revisión de la API, la fila de la tabla de B, si apareció la tarjeta para iniciar sesión y lo que salió en cada paso. Sin IDs de tenant, correos, `traceId` ni capturas con datos de cuenta. Después, actualizar `docs/status.md` y la sección de A2A de [live-connection.md](../copilot-studio/live-connection.md#evaluation-over-a2a-2026-12-10).

## Del ensayo a la versión final

**Acta de cada ensayo** (dos ensayos completos de 45 minutos, con los cambios de pantalla reales). La página del ensayo (privada; David la comparte) cronometra los bloques y genera esta misma acta. Si no se usa, se copia la plantilla y se pega rellena como comentario en el issue #24. **Sin IDs de tenant, correos, `traceId` ni capturas con datos de cuenta.**

```markdown
### Ensayo 1 · AAAA-MM-DD HH:MM

- Commit de main: `xxxxxxx` · Revisión de la API: `--000001x`
- Modo: A parcial / B / C / D · por qué: …
- Equipo y proyector: …
- Prueba conjunta: Sí / No / Pendiente · «con mi identidad»: Confirmado / No / Sin comprobar · aprobación con dos cuentas: Verificada / No / Sin comprobar

**Antes de empezar** (OK / Con problemas / No se hizo · nota)

- Preflight -ExerciseLocal: los tres casos:
- Agente: saludo LIVE y conexión de Érika sin tarjeta de inicio de sesión:
- Vista de presentador y proyector sincronizados:
- Aspire y la consulta guardada de Application Insights abiertos:
- Red de la sala o datos del móvil:

**Demos**

- Acto 1 · ▶ en #12 y 9 → 4 en pantalla:
- Acto 1 · traza en Aspire:
- Acto 2 · agente con DENY y traceId (o respaldo en #12):
- Acto 3 · 73 % y huellas legibles en proyección:
- #15 · misión del acto 2 en Application Insights:

**Pase de Replay, con la API parada**

- #12 avisa y remite al Replay:
- Acto 1 termina en PENDING:
- Acto 2 termina en DENY:
- Acto 3 termina en PASS con las huellas:

**Legibilidad en proyección**

- Capturas ampliadas de #10 y #15:
- Panel de #12:
- Textos de #8 y #16:
- QR de #18 y #19:

**Tiempos**

| Bloque | Previsto | Real | Diferencia | Transiciones | Notas |
|---|---|---|---|---|---|
| Apertura y problema (#1–#5) | 8:00 | | | | |
| La solución (#6–#9) | 5:00 | | | | |
| El ciclo (#10) | 2:00 | | | | |
| Acto 1 · Menos vueltas (#12, Aspire) | 7:00 | | | Slidev → Aspire → Slidev | |
| Acto 2 · Hasta aquí (agente o #12, #13) | 6:00 | | | Slidev → Teams → Slidev | |
| Acto 3 · Vuelta a terreno seguro (#12, #14) | 5:00 | | | | |
| Vuelta al ciclo (#15) | 5:00 | | | Slidev → Application Insights → Slidev | |
| Cada caso y cierre (#16–#19) | 7:00 | | | | |
| **Total** | 45:00 | | | | |

**Tarjetas de Érika**

- Marcadas y frases a reescribir (o el Markdown de la página de tarjetas):

**Incidencias** (una por línea: dónde · qué pasó · ¿afecta a la charla? · qué hacemos)

-

**Recortes decididos:** ninguno / Aspire del acto 1 · detalle de #7 · #8 solo ② y ③ · #9 en treinta segundos · #16 solo «Resultado»

**Antes del segundo ensayo** (qué se corrige, quién y en qué PR)

-
```

Una incidencia que afecta a la charla se corrige en su propia PR antes del segundo ensayo. Lo demás se anota y espera.

**Si sobra contenido, recortar en este orden:**

1. La revisión con cuatro ojos en directo de #15: basta con la frase de la pantalla.
2. El dashboard de Aspire del acto 1: se quita entero. Si hace falta, la captura `aspire-trace` en diez segundos.
3. El detalle de arquitectura de #7: una frase («el modelo explica, la regla decide») y pasar.
4. #8: leer solo las filas ② y ③.
5. #9: treinta segundos, sin nombrar cada salto.
6. #16: leer solo la columna «Resultado».

No se recortan nunca: el `DENY` del backend, la huella SHA-256 de la vuelta atrás, «PASS no es aprobación» y las etiquetas de datos sintéticos.

**Fijar la versión:**

1. Corregir lo que haya salido en el primer ensayo, fusionar y publicar en GitHub Pages ([publicación](pages-publish.md)).
2. Anotar el commit de `main` que se va a presentar y etiquetarlo. Lo hace David:

   ```bash
   git switch main && git pull --ff-only
   git log --oneline -1        # el commit que se presenta
   git tag -a charla-2026-12-12 -m "Versión presentada en NetCoreConf Barcelona 2026"
   git push origin charla-2026-12-12
   ```

   Comprobar que GitHub Pages se publicó desde ese mismo commit (`gh run list --workflow pages.yml --limit 1`). Si después entra una corrección, se mueve la etiqueta solo después de fusionarla y volver a publicar.
3. Hacer el [pase de Replay](#pase-de-replay-modo-d) con ese commit; después, volver a arrancar la API.
4. Hacer el segundo ensayo completo con ese commit.
5. Después, solo se corrigen errores que afecten a la charla, cada uno en su PR.

### Pase de Replay (modo D)

**Cuándo:** si la API local no arranca o falla la red. Es el único momento en que David toma los controles; Érika sigue contando cada acto con sus tarjetas.

**Cómo se nota:** al pulsar ▶ en #12, el panel dice «No hay conexión con la API local… Puedes reintentarlo o usar el Replay sintético de Mission Control». No se intenta reparar en escena: David va a #11.

**Qué dice David al entrar:** «Os lo enseño con una repetición preparada de la misma incidencia; no es una ejecución de ahora». La diapositiva y la etiqueta `REPLAY · SYNTHETIC` dicen lo mismo.

**Cómo se maneja:** escoger el acto en «Escenario» y avanzar con › evento a evento, para comentar cada uno; ▶ Reproducir avanza solo, uno cada 0,9 s, y ↺ vuelve al principio. Los eventos salen de una ejecución local de los tres casos (10/12/2026), traducidos al español.

| Acto | Escenario en #11 | Qué se ve al final | Qué se pierde respecto al directo |
|---|---|---|---|
| 1 | Acto 1 · Menos vueltas | 9 → 4 llamadas y calidad 100 %; PASS técnico, Quality Gate `PENDING`: «Merlín revisa la evidencia; nada se despliega» | La traza de Aspire (enseñar la captura `aspire-trace`) y las duraciones locales |
| 2 | Acto 2 · Hasta aquí | `INCIDENT_RETRY_LIMIT`: 8 reintentos superan el límite de 3; `DENY` y bloqueada sin aprobación ni despliegue | El `traceId`: en #15 se enseña la captura `appinsights-deny`. Si solo falla la API local, el acto 2 puede seguir en el agente de Teams |
| 3 | Acto 3 · Vuelta a terreno seguro | La calidad de v2 cae a 0,73, vuelve v1 en local y las huellas SHA-256 coinciden | El panel de #12 con las huellas en grande |

El botón **SIMULATED SSE** no aparece en escena: solo con `/11?sse`, para desarrollo, y lanza la simulación antigua de la API, que no cuenta los tres actos.

**Comprobar en el ensayo:** con la API parada, recorrer los tres escenarios hasta el final, comprobar lo que dice la tabla y anotar cuánto tarda cada acto en el acta.

## Ensayo final, checklist y acta

- [ ] Érika revisa las frases del escenario para que suenen naturales y reflejen su especialidad.
- [ ] Se ve en proyección 16:9 la portada, dos MVP, patrocinadores oficiales, fotos, QR y slide de gracias.
- [ ] David deja el entorno listo y Érika ejecuta 01, 02, 03 sin errores en local; se comprueba `cloudWritesEnabled=false`.
- [ ] Se distingue autogeneración del workflow (pendiente) de comparar v1/v2 predefinidos (real local).
- [ ] Copilot Studio real se enseña solo si Érika validó el agente. Modo A parcial solo si Érika tiene su propia conexión, ha hecho una misión de prueba ese día y la llamada desde su canal (Teams o Microsoft 365 Copilot) funciona; si no, modo B o C.
- [ ] En modo A parcial nadie dice que la misión de Copilot Studio es la que se ve en #12, que el modelo decide o que un `PASS` aprueba algo.
- [ ] Foundry: token/latencia/coste solo con inferencia verificada; en fallback no hay cifras inventadas.
- [ ] Se prueba `DENY` sin aprobaciones ni despliegues y restauración SHA-256 sin Azure.
- [ ] Se prueba desconectar red, reiniciar API, pasar a Replay, navegación y proyección sin WebGL.
- [ ] Se hacen **dos ensayos completos de 45 minutos** y se anotan errores, tiempos, equipo, commit y modo (A, A parcial, B, C o D).
- [ ] Se revisa accesibilidad de interfaz real (teclado, contraste, lector de pantalla); baseline documental no basta.
- [ ] No se muestran endpoints privados, credenciales, correos del organizador o datos personales/profesionales confidenciales.

**Estado a 9/12/2026:** además de la demostración local MAF, los datos sintéticos y el Replay, el agente de Copilot Studio envía misiones a la API de MerlinOps desplegada en Azure y lee su resultado, con una explicación de `gpt-5-mini` (modo A parcial, verificado con la conexión de David desde el panel de prueba, Microsoft 365 Copilot y Teams; [estado](status.md)). Siguen **sin demostrar**: autogeneración controlada, coste de Foundry, consola privada autenticada, SSE verdaderamente incremental y métricas cloud. No hay consola de operador: David no consulta la misión por otro medio en escena. No lanzar un LIVE no verificado el día de la charla.
