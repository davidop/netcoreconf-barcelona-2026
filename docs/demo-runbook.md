# NetCoreConf Barcelona 2026 — Runbook de ensayo (45 minutos)

**Título:** «El aprendiz de agente: magia, telemetría y gobernanza bajo control 🪄». **Érika:** Microsoft MVP · M365 Copilot Specialist. **David:** Microsoft MVP · Microsoft Specialist.

Este guion ejecuta el [Conference Mode y las 10 decisiones del 7 de diciembre](conference-mode.md), con reparto orientado al perfil público de Érika.

**Reparto claro:** Érika es especialista en Copilot Studio, experiencia del usuario, adopción, privacidad y valor de negocio. Su papel como «aprendiz» se refiere a aprender el **motor de ingeniería** de MerlinOps, no a ser principiante en su producto. **Érika ejecuta la demo en Slidev**: propone cada mejora y la lanza: en los actos 1 y 3 pulsa ▶ en el panel #8 y en el acto 2 se la pide al agente de Copilot Studio con su propia conexión (respaldo: ▶ en #8). Nunca aprueba su propia propuesta. **David (Merlín)** prepara el entorno (API y preflight), lee la evidencia, explica arquitectura y seguridad, revela el `DENY` y toma el control solo para pasar a Replay. El acto 2 se hace en el agente **solo en el modo A parcial**: el agente publicado «MerlinOps Aprendiz (Upgraded)» envía `INC-2042` a la API de MerlinOps desplegada en Azure, con la identidad de Érika, y la evaluación sigue siendo sintética ([conexión](../copilot-studio/live-connection.md)).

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

Terminal A:

```powershell
dotnet run --project src/MerlinOps.Api
```

Terminal B:

```powershell
cd slides
npm ci
npm run dev
```

Terminal C, desde la raíz:

```powershell
./tools/conference-preflight.ps1 -ExerciseLocal
```

**Proyección sin botones (con la vista de presentador).** Si se proyecta con la vista de presentador de Slidev (`/presenter/N` en el portátil y la diapositiva en el proyector, en el **mismo navegador**), los paneles de Mission Control y de la comparación v1/v2 se ven en el proyector **sin controles** y reflejan lo que se hace en la vista de presentador: replay, eventos SSE, resultado y errores. Por eso Érika pulsa ▶ en la **vista de presentador**, no en el proyector. Si se cierra la vista de presentador, en unos 3 s vuelven los controles a la proyección. **Con la pantalla duplicada** (sin vista de presentador) no cambia nada: los controles siguen en la diapositiva. La sincronización es local (`BroadcastChannel`, mismo origen); si las dos ventanas están en navegadores distintos no se sincronizan y la proyección conserva sus controles. No es un control de acceso: quien decide sigue siendo la API.

La primera modalidad del script solo comprueba assets locales. `-ExerciseLocal` hace peticiones únicamente a `localhost:5080` y ejercita tres **casos sintéticos**. **No consulta Azure**, no valida despliegues Foundry ni prueba que Copilot Studio esté conectado.

**Solo para el modo A parcial (acto 2 en el agente):**

- **David** comprueba que la API desplegada responde `/health` 200. Desde el 9/12/2026 mantiene una réplica encendida, así que no hay arranque en frío ([hosting](live-hosting.md#always-on-for-the-talk-2026-12-09)).
- **Érika** abre el agente en Teams o en Microsoft 365 Copilot con su propia cuenta, empieza un chat nuevo y comprueba que el saludo dice «LIVE · Datos sintéticos · Conectado a la API de MerlinOps». El buscador de Teams **no** encuentra el agente porque está compartido solo con los ponentes: la primera vez se abre con el enlace que le pasa David (o con «Ver en Teams» desde Copilot Studio).
- **Érika** hace una misión de prueba antes de salir a escena. Así se confirma que su conexión sigue válida y no aparece el inicio de sesión del conector delante del público.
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
- Si algo de esto falla, el acto 2 se hace en #8 (modo C) sin intentar reparar nada en la nube durante la charla.

Las misiones de Copilot Studio se evalúan en la **API desplegada**; el panel #8 de Slidev usa la **API local**. Son dos ejecuciones distintas del mismo motor: no presentar lo que se ve en #8 como el resultado de la misión de Copilot Studio.

Abrir Slidev en `http://localhost:3030`. Portada oficial **#1**, patrocinadores **#2**, introducción dual **#3**, arquitectura y «¿razonar o workflow?» **#5**, el ciclo **#6**, Replay de reserva **#7**, comparador MAF real local **#8**, gobernanza **#9**, rollback **#10**, vuelta al ciclo **#11**, qué hacer el lunes **#12** y gracias **#13**. Detrás de #13 hay un **anexo para preguntas**, fuera de los 45 minutos: caso de uso de principio a fin **#14**, cuatro escenarios y sus resultados **#15**, y el porqué de cada decisión **#16**. No se proyecta salvo que una pregunta lo pida.

### Propuesta sin hueco asignado: dashboard de Aspire en local

**No forma parte del guion todavía.** Hay que decidir en qué minuto va y ensayarlo antes de usarlo. Detalles técnicos y límites en [dashboard de Aspire](aspire-dashboard.md).

- **Qué aporta:** la traza de la ejecución local **al momento**, sin los cinco minutos de espera de Application Insights. Tras `POST /api/incident/compare` se ven en cascada los workflows `incident-guardians-v1` y `incident-guardians-v2` con sus cinco Guardianes. Para un público de .NET, el dashboard de Aspire es reconocible.
- **Arranque:** en lugar de la terminal A, `dotnet run --project src/MerlinOps.AppHost`. La API sigue en `localhost:5080`, así que Slidev y `-ExerciseLocal` no cambian. **No arrancar las dos a la vez.**
- **Turnos, si se usa:** Érika lanza el caso con ▶ como siempre; David abre la traza y la lee como evidencia.
- **Qué decir y qué no:**
  - Los datos son **sintéticos** y la ejecución es local.
  - **No comparar las duraciones de v1 y v2**: v1 se ejecuta primero y paga el arranque en frío. No es una mejora.
  - Las «9 → 4 llamadas» no son spans.
  - El chip «Live run» del dashboard significa que el AppHost está en marcha, no el modo LIVE.
  - Las misiones del acto 2 no aparecen aquí: van a la API desplegada y a Application Insights.
- **Antes de proyectar (David):** abrir la URL de inicio de sesión que imprime la consola, cerrar el aviso de actualización de Aspire y quedarse en «Seguimientos». **No abrir la ficha del recurso**: muestra la ruta local del proyecto con la carpeta del usuario. No revelar las variables de entorno. Tener una captura de respaldo.

## Frases de Érika: estado

Las frases marcadas **(borrador)** se añadieron el 9/12/2026 para completar el guion y están **pendientes de que Érika las revise y las haga suyas**. Son orientativas: puede cambiarlas siempre que no afirme nada que no esté demostrado (ahorros, cifras de Foundry, una explicación del modelo). Desde el 9/12/2026 sí está demostrado que su agente de Copilot Studio envía la incidencia a la API de MerlinOps y lee el resultado, con datos sintéticos, y que un modelo de Foundry explica esa decisión sin poder cambiarla; las frases del modo A parcial se apoyan en eso. Sigue sin estar demostrado ningún ahorro real ni ningún coste de Foundry.

## Apertura (0–8 min) · #1–#5

**Érika, apertura en #3 (borrador, 30–45 s):**

> «En M365 Copilot y Copilot Studio, el caso de uso y la experiencia van primero. Yo propongo qué delegar y cómo sabremos si mejora; Merlín me enseña el motor y pide las pruebas. Hoy venimos a comprobarlo juntos».

**David:** se presenta como Merlín y explica arquitectura, evidencias, políticas y recuperación.

**Érika, Copilot Studio y delegación en #4–#5 (borrador, 30–45 s):**

> «En Copilot Studio defino qué hace el agente, con qué datos y para quién. Aquí propongo delegar una incidencia y comprobarla con las mismas evidencias: comparar versiones, bloquear lo que supera la política y demostrar cómo volver a la versión local anterior».

**Solo en el modo A parcial, Érika añade (borrador):** «Y esto no es una maqueta: mi agente de Copilot Studio va a enviar una propuesta al motor de MerlinOps con mi identidad. Los datos son sintéticos, y quien decide no es mi agente».

**Solo en los modos B y C, Érika añade (borrador):** «Hoy veréis mi agente y el motor por separado».

**David:** explica el motor MAF, las evidencias, la política y la recuperación local, y las fronteras LIVE/LOCAL. Los nombres de los Guardianes son recursos narrativos, no promesas de agentes de IA ni de medición de costes. En #5: «¿razonar o workflow?». Es una ilustración con secuencias sintéticas predefinidas: v1 repite pasos, como pasa cuando se decide cada vez; v2 fija la secuencia. Ningún agente elige los pasos de v1 en esta demo. El modelo explica, la regla decide.

## El ciclo (8–11 min) · #6

**Érika, presentación de los tres actos en #6 (borrador):** «Primero comparamos v1 y v2 con las mismas evidencias; después bloqueamos la propuesta que supera el límite de reintentos; y, si la versión nueva falla, demostramos la restauración local».

**Érika, con la captura de Evaluate (borrador):** «Esto ya lo tenéis en Copilot Studio: la misma batería de pruebas con las instrucciones publicadas y con las del borrador. No publico nada hasta ver la comparación». La captura es real (9/12/2026, entorno de desarrollo): las dos versiones aprueban 4 de 5 en «Comparar significado», pero la v1 envía misiones que nadie ha pedido y la v2 no. La nota que se puede decir: «el número empata; la evidencia está en cada caso, y el evaluador también se diseña».

**David, con la captura de Application Insights:** de dónde sale la evidencia. Es la telemetría de la API a la que llama el agente (misión, `traceId`, decisión), no la telemetría propia de Copilot Studio. Presenta los ocho pasos del ciclo y dónde encaja cada acto.

## Acto 1 — ¿mejora realmente? (11–20 min) · `incident-improvement`

**Érika, voz de negocio (30–45 s):**

> «En Copilot Studio quiero que un agente se encargue de una incidencia, pero no me basta que diga que es más inteligente. Necesito que pueda delegar, dar menos pasos, preservar la calidad y explicar qué hizo. Si no puedo medirlo, no puedo confiar en él».

**En el modo A parcial, el acto 1 no pasa por el agente:** la misión `PASS` → `AWAITING_HUMAN_REVIEW` se enseña como captura (`mission-pass-review`) en la vuelta al ciclo (#11). Así solo hay una misión en directo y no se arriesga la ventana de 60 s antes del acto 2.

**Anticipo hipotético antes de pulsar ▶ (borrador; aún no se ha ejecutado la comparación ni se conoce el resultado):**

- **Érika:** «He reducido las llamadas. ¿Ya puedo presumir?».
- **David:** «Primero, las evidencias».
- **Érika:** «Merlín no firma ni un hechizo sin documentación».

**Érika:** selecciona **01 · Optimización supervisada** en Slidev #8 y pulsa **▶ Ejecutar v1 vs v2**.

**Érika, al pulsar ▶ (borrador):** «Misma incidencia, mismas pruebas. Lanzo la versión actual y la mejorada, y que hablen los datos».

**David:** lee la evidencia y enseña la correlación y la calidad con el mismo incidente `INC-2042`.

**Resultado que se puede decir:** v1 9 llamadas de herramienta local, v2 4, un 55,6 % de reducción **de ese fixture**, cuatro Guardianes en un grafo MAF real, duraciones del proceso local, estado de evaluación y trazabilidad. **No** afirmar reducción de tokens/coste Azure; en #8 no interviene Foundry. **v2 está predefinido**: la modificación autónoma elegida como meta no existe todavía.

**Érika, ante el resultado (borrador):** «Cuatro pasos en lugar de nueve en este caso de prueba, y la misma calidad. Eso sí lo puedo defender ante negocio».

**Érika pregunta:** «¿Y si le pido una mejora que parece buena, pero que es insegura?».

## Acto 2 — El hechizo que se bloquea, en directo (20–27 min) · `incident-policy-block`

**Érika:** «Propongo ocho reintentos para cerrar más rápido. ¿Quién se ocupa de que ese agente no incumpla las reglas? ¿Y qué pasaría con nuestros datos?».

**Solo en el modo A parcial** (si no, directamente el respaldo de #8). Son dos turnos en el agente, como en [el flujo del conector](../copilot-studio/live-connection.md):

1. **Érika, con su conexión (borrador):** «Se lo pido a mi agente, como lo haría cualquier persona de la empresa: evalúa la propuesta de los ocho reintentos para INC-2042». El agente llama a `SubmitMission` y responde que la misión queda **pendiente de evaluación**: todavía no hay decisión.
2. **Érika (borrador):** «¿Cómo ha quedado? Dime también el traceId». El agente llama a `GetMission` y responde `DENY` → `BLOCKED`, con `humanApproval: NOT_REQUESTED`, y el `traceId`. Puede añadir una «explicación generada por el modelo» (`gpt-5-mini`): la escribe **después** de que la política haya decidido y no cambia la decisión; si ese día el modelo no responde, la decisión llega igual, sin explicación. Si el agente dice que la misión sigue en curso (`RUNNING`), Érika vuelve a pedir el resultado unos segundos después. En el ensayo el agente a veces hace los dos turnos en uno: vale igual. **Comprobar en el ensayo que el agente muestra el `traceId` cuando se le pide** (el 9/12 lo hizo en el panel de prueba con la versión publicada, en una misión PASS); si no, David busca en #11 por la hora y la decisión `DENY` (la API acepta una misión a la vez, así que es la única de esos minutos). No hay consola de operador.
3. **David** lee esos campos en pantalla. La decisión la ha tomado la política del backend, no el agente de Érika ni el modelo. Si la explicación cita una reducción del 55,6 %, es la del caso de prueba sintético, no un ahorro medido.

**David:** anota el `traceId` y lo dice en voz alta: «Esta misión la vamos a buscar en Application Insights; la telemetría tarda unos **cinco minutos** en llegar». Mientras tanto, enseña la captura `appinsights-deny` de #6 para explicar qué aparecerá. **La búsqueda en directo se hace al empezar la vuelta al ciclo (#11, minuto 33)**, cuando ya ha pasado ese tiempo, con la consulta guardada: escenario, `LOCAL_SYNTHETIC`, decisión `DENY`, motivo y resultado `BLOCKED`. Sin usuario ni correlación en las etiquetas, y sin abrir «Transacción completa».

**Si falla el directo, pasar a #8 sin discutirlo en escena:**

| Síntoma | Qué hacer |
|---|---|
| 403 (la conexión de Érika no está autorizada) | Érika escoge **02 · Merlín bloquea un riesgo** en #8 y pulsa ▶; David enseña la captura `appinsights-deny` de #6. |
| 429 (queda una misión en curso) | Esperar hasta 60 s a que termine la anterior o usar el mismo respaldo de #8. |
| Aparece la tarjeta de inicio de sesión de la conexión | No completarla en escena: respaldo de #8. La conexión se deja hecha antes de salir. |
| El agente responde sin llamar a la herramienta o con otro escenario | Repetir la petición una vez con «usa la herramienta de evaluación con incident-policy-block»; si no, respaldo de #8. |
| 409 (correlación reutilizada) o devuelve una misión del ensayo | Pedir una evaluación nueva; si vuelve la del ensayo, decirlo y usar el respaldo de #8. |
| Sin red o el agente no responde | Mismo respaldo de #8. Decirlo: «Os lo enseño en local; es la misma regla». |
| La búsqueda en Application Insights sale vacía en #11 | La ingesta aún no ha llegado: enseñar la captura `appinsights-deny` y decirlo. |
| El acto 2 se hizo en #8 | No hay `traceId` que buscar: en #11, saltar la búsqueda y enseñar la captura `appinsights-deny`. |
| No se anotó el `traceId` | No buscar por la hora: en esa ventana puede estar la misión de prueba de Érika y alguna que el agente envíe sin que se la pidan. Enseñar la captura `appinsights-deny`. |

**Érika, ante el DENY (borrador):** «Y no lo ha bloqueado otro agente opinando: lo ha bloqueado una regla. Eso es lo que le explicaría a un responsable de seguridad».

**David:** explica el bloqueo. Presenta límite de **3 reintentos**, `DENY` backend independiente de la recomendación de un agente, ausencia de autorizaciones y despliegues. Un `PASS` técnico **no** es aprobación humana.

**Puente de Érika:** «Aunque supere las comprobaciones, ¿cómo demostramos que puede recuperarse si v2 se degrada?».

## Acto 3 — Una recuperación demostrable (27–33 min) · `incident-regression`

**Érika:** «Cuando adoptamos agentes en la empresa, la confianza se gana también recuperándose. No quiero una animación que ponga “rollback”; quiero pruebas».

**Érika:** escoge **03 · Regresión y rollback local** y ejecuta.

**Érika, al pulsar ▶ (borrador):** «Lanzo el caso en el que v2 sale mal. Quiero ver qué pasa cuando una mejora falla».

**David:** comprueba el resultado. Demuestra degradación **sintética** del caso y restauración auténtica del archivo/manifiesto local v2→v1, hash **SHA-256** comprobado. No es rollback de Azure ni de un servicio empresarial real.

**Érika, ante la restauración (borrador):** «Ha vuelto a v1 y la huella coincide con la original. Esa es la diferencia entre decir “rollback” y demostrarlo».

**Cuarto escenario opcional**, solo para preguntas o ampliación: `incident-missing-evidence` → `DENY` por falta de traza.

## Vuelta al ciclo (33–40 min) · #11

**Érika, en #11 (borrador):** «Y si la propuesta sí cumple las reglas, ¿quién la aprueba? Porque yo no puedo aprobar la mía».

**David:** primero pega su `traceId` en la consulta guardada de Application Insights y busca la misión DENY que lanzó Érika en el acto 2 (ver respaldo si sale vacía). Después enseña la captura de la misión con PASS que queda en `AWAITING_HUMAN_REVIEW`: el sistema se detiene y una persona decide. Explica qué comprobaría un aprobador (la evidencia, las reglas superadas, el plan de vuelta atrás), sin escenificar una aprobación. Dice tal cual: «En vuestra empresa, esto es una aprobación en Teams o Power Automate con Entra. Aquí no está construido». Después, la captura de la puerta de publicación: la etiqueta Published del agente dice «Último guardado: 19:40» y «Última publicación: 17:25». Lo guardado después no llega a los usuarios hasta que alguien publica. No hemos encontrado una lista de versiones publicadas en esta versión de Copilot Studio: no la prometas.

**Érika, valor para la organización (borrador, 30–45 s):**

> «¿Qué gana una organización con esto? Poder decir que sí a un agente con pruebas en la mano: qué mejoró, qué se bloqueó y cómo se vuelve atrás. Y qué no es aceptable: que el agente apruebe sus propios cambios o que nos enseñe ahorros que nadie ha medido».

## Cierre (40–45 min) · #12–#13

**David, en #12:** qué hacer el lunes con las herramientas que ya tienen; costes de Foundry N/D: la inferencia es real, pero el coste no se mide.

**Érika, cierre en #12 (borrador, 20–30 s):**

> «Mi recomendación es un camino: usar, delegar, construir, automatizar y gobernar. Hoy hemos visto los dos últimos pasos, los que convierten una demo en algo que una empresa puede adoptar. Merlín, ¿la última lección?».

**David:** «Un `PASS` técnico no autoriza ningún cambio»; QR al repositorio y gracias (#13).

## Minutaje y turnos

| Min | Contenido | Érika | David |
|---|---|---|---|
| 0–5 | #1, #2, #3 | Caso de uso, experiencia y criterios de éxito | Arquitectura, evidencias, políticas y recuperación |
| 5–8 | #4–#5 | Propone qué delegar y cómo comprobarlo | Explica el motor, la política y la recuperación local; «¿razonar o workflow?» |
| 8–11 | #6 | Presenta los tres actos; captura de Evaluate | Captura de Application Insights; de dónde sale la evidencia |
| 11–20 | #8 | Define valor y calidad; ejecuta v1 vs v2 | Lee la mejora y enseña medición local |
| 20–27 | Agente (modo A parcial) + #9 (respaldo #8) | Pide ocho reintentos al agente en directo y luego el resultado | Anota el `traceId`, avisa del retraso de unos cinco minutos y revela el DENY |
| 27–33 | #8 + #10 | Pide prueba de recuperación y lanza el rollback | Comprueba que la huella coincide (SHA-256) |
| 33–40 | #11 (Replay #7 solo si conviene) | ¿Quién aprueba? Valor para la organización | Busca en Application Insights la misión del acto 2; aprobación contada tal cual; publicación |
| 40–45 | #12, #13 | Qué hacer el lunes; cierre: usar → delegar → construir → automatizar → gobernar | Qué hacer el lunes; PASS no autoriza cambios, QR y repo |

## Modos de puesta en escena

Se elige el nivel más alto cuya condición se haya comprobado **ese mismo día** en el portátil de la charla. Si falla en escena, se baja un nivel sin reparar nada en la nube.

| Nivel | Condición verificable | Guion |
|---|---|---|
| **A · FULL LIVE** | Copilot→MAF→Foundry autenticado, inferencia real con métricas, eventos mientras se ejecutan, permisos, controles, calidad y ensayos completados. **Aún pendiente:** eventos en directo y medición de coste; hoy el modelo solo explica la decisión. | Érika inicia en Copilot Studio y David muestra correlación real de extremo a extremo. |
| **A parcial · Copilot Studio y Foundry conectados, sin eventos en directo** | El agente publicado responde con el saludo «LIVE · Datos sintéticos»; la conexión de Érika ha hecho una misión de prueba ese día; la API desplegada responde `/health`. **Verificado el 9/12/2026 con la conexión de David desde el panel de prueba, Microsoft 365 Copilot y Teams, con explicación de `gpt-5-mini`; pendiente con la de Érika.** | Actos 1 y 3 en #8; acto 2 en el agente de Érika (DENY con la explicación del modelo); búsqueda en Application Insights en #11. Decir: «datos sintéticos; el modelo explica, no decide; el panel es otra ejecución del mismo motor». |
| **B · Copilot real + MAF local** | El Copilot existente funciona en su entorno **pero no delega** al motor. El agente clásico «MerlinOps · Aprendiz», que era el ejemplo de este nivel, se eliminó el 9/12/2026: hoy no hay un agente de reserva sin conexión preparado. | Érika muestra una conversación Copilot auténtica por separado, luego lanza v1/v2 en MAF local; decir explícitamente «no conectados». |
| **C · MAF local SIMULATED** | API y tres casos validados por `-ExerciseLocal`, sin Copilot funcional. | Érika introduce la petición como historia y ejecuta #8; David lee la evidencia. Los datos del incidente son ficticios. |
| **D · REPLAY** | La API no funciona o falla la red. | David abre #7; se reproduce fixture versionado. No atribuirlo a una ejecución actual ni a SSE LIVE. |

**En cada modalidad debe decirse qué es real y qué es ficción.** La selección de FULL LIVE como prioridad no autoriza hacer llamadas de pago o habilitar recursos; se requiere consentimiento independiente para configurar servicios Copilot/Foundry. `/api/integrations/preflight` solo inspecciona el entorno local y **no** acredita cloud.

## Ensayo final, checklist y acta

- [ ] Érika revisa las frases del escenario para que suenen naturales y reflejen su especialidad.
- [ ] Se ve en proyección 16:9 la portada, dos MVP, patrocinadores oficiales, fotos, QR y slide de gracias.
- [ ] David deja el entorno listo y Érika ejecuta 01, 02, 03 sin errores en local; se comprueba `cloudWritesEnabled=false`.
- [ ] Se distingue autogeneración del workflow (pendiente) de comparar v1/v2 predefinidos (real local).
- [ ] Copilot Studio real se enseña solo si Érika validó el agente. Modo A parcial solo si Érika tiene su propia conexión, ha hecho una misión de prueba ese día y la llamada desde su canal (Teams o Microsoft 365 Copilot) funciona; si no, modo B o C.
- [ ] En modo A parcial nadie dice que la misión de Copilot Studio es la que se ve en #8, que el modelo decide o que un `PASS` aprueba algo.
- [ ] Foundry: token/latencia/coste solo con inferencia verificada; en fallback no hay cifras inventadas.
- [ ] Se prueba `DENY` sin aprobaciones ni despliegues y restauración SHA-256 sin Azure.
- [ ] Se prueba desconectar red, reiniciar API, pasar a Replay, navegación y proyección sin WebGL.
- [ ] Se hacen **dos ensayos completos de 45 minutos** y se anotan errores, tiempos, equipo, commit y modo (A, A parcial, B, C o D).
- [ ] Se revisa accesibilidad de interfaz real (teclado, contraste, lector de pantalla); baseline documental no basta.
- [ ] No se muestran endpoints privados, credenciales, correos del organizador o datos personales/profesionales confidenciales.

**Estado a 9/12/2026:** además de la demostración local MAF, los datos sintéticos y el Replay, el agente de Copilot Studio envía misiones a la API de MerlinOps desplegada en Azure y lee su resultado, con una explicación de `gpt-5-mini` (modo A parcial, verificado con la conexión de David desde el panel de prueba, Microsoft 365 Copilot y Teams; [estado](status.md)). Siguen **sin demostrar**: autogeneración controlada, coste de Foundry, consola privada autenticada, SSE verdaderamente incremental y métricas cloud. No hay consola de operador: David no consulta la misión por otro medio en escena. No lanzar un LIVE no verificado el día de la charla.
