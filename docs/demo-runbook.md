# NetCoreConf Barcelona 2026 — Runbook de ensayo (45 minutos)

**Título:** «El aprendiz de agente: magia, telemetría y gobernanza bajo control 🪄». **Érika:** Microsoft MVP · M365 Copilot Specialist. **David:** Microsoft MVP · Microsoft Specialist.

Este guion ejecuta el [Conference Mode y las 10 decisiones del 7 de diciembre](conference-mode.md), con reparto orientado al perfil público de Érika.

**Reparto claro:** Érika es especialista en Copilot Studio, experiencia del usuario, adopción, privacidad y valor de negocio. Su papel como «aprendiz» se refiere a aprender el **motor de ingeniería** de MerlinOps, no a ser principiante en su producto. **Érika ejecuta la demo en Slidev**: propone cada mejora y pulsa ▶ en el panel #8 en los tres actos, sin aprobar nunca su propia propuesta. **David (Merlín)** prepara el entorno (API y preflight), lee la evidencia, explica arquitectura y seguridad, revela el `DENY` y toma el control solo para pasar a Replay. Érika inicia la incidencia desde Copilot Studio **solo en el modo A parcial**: el agente publicado «MerlinOps Aprendiz (Upgraded)» envía `INC-2042` a la API de MerlinOps desplegada en Azure, con la identidad de Érika, y la evaluación sigue siendo sintética ([conexión](../copilot-studio/live-connection.md)).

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

La primera modalidad del script solo comprueba assets locales. `-ExerciseLocal` hace peticiones únicamente a `localhost:5080` y ejercita tres **casos sintéticos**. **No consulta Azure**, no valida despliegues Foundry ni prueba que Copilot Studio esté conectado.

**Solo para el modo A parcial (Copilot Studio conectado):**

- **David** comprueba que la API desplegada responde `/health` 200. Desde el 9/12/2026 mantiene una réplica encendida, así que no hay arranque en frío ([hosting](live-hosting.md#always-on-for-the-talk-2026-12-09)).
- **Érika** abre el agente en Teams o en Microsoft 365 Copilot con su propia cuenta, empieza un chat nuevo y comprueba que el saludo dice «LIVE · Datos sintéticos · Conectado a la API de MerlinOps». El buscador de Teams **no** encuentra el agente porque está compartido solo con los ponentes: la primera vez se abre con el enlace que le pasa David (o con «Ver en Teams» desde Copilot Studio) y después queda en su lista de chats. Teams o el navegador tienen que tener abierta la sesión de su cuenta del tenant de la demo. En Microsoft 365 Copilot el saludo no aparece; en Teams sí, así que en escena mejor Teams.
- **Érika** hace una misión de prueba antes de salir a escena. Así se confirma que su conexión sigue válida y no aparece el inicio de sesión del conector delante del público.
- Si algo de esto falla, se baja al modo B o C sin intentar reparar nada en la nube durante la charla.

Las misiones de Copilot Studio se evalúan en la **API desplegada**; el panel #8 de Slidev usa la **API local**. Son dos ejecuciones distintas del mismo motor: no presentar lo que se ve en #8 como el resultado de la misión de Copilot Studio.

Abrir Slidev en `http://localhost:3030`. Portada oficial **#1**, patrocinadores **#2**, introducción dual **#3**, arquitectura **#5**, tres actos **#6**, Replay de reserva **#7**, comparador MAF real local **#8**, gobernanza **#9**, rollback **#10**, métricas **#11**, conclusión/limitaciones **#12** y gracias **#13**.

## Frases de Érika: estado

Las frases marcadas **(borrador)** se añadieron el 9/12/2026 para completar el guion y están **pendientes de que Érika las revise y las haga suyas**. Son orientativas: puede cambiarlas siempre que no afirme nada que no esté demostrado (ahorros, cifras de Foundry, una explicación del modelo). Desde el 9/12/2026 sí está demostrado que su agente de Copilot Studio envía la incidencia a la API de MerlinOps y lee el resultado, con datos sintéticos, y que un modelo de Foundry explica esa decisión sin poder cambiarla; las frases del modo A parcial se apoyan en eso. Sigue sin estar demostrado ningún ahorro real ni ningún coste de Foundry.

## Apertura (0–11 min) · #1–#6

**Érika, apertura en #3 (borrador, 30–45 s):**

> «En M365 Copilot y Copilot Studio, el caso de uso y la experiencia van primero. Yo propongo qué delegar y cómo sabremos si mejora; Merlín me enseña el motor y pide las pruebas. Hoy venimos a comprobarlo juntos».

**David:** se presenta como Merlín y explica arquitectura, evidencias, políticas y recuperación.

**Érika, Copilot Studio y delegación en #4–#6 (borrador, 30–45 s):**

> «En Copilot Studio defino qué hace el agente, con qué datos y para quién. Aquí propongo delegar una incidencia y comprobarla con las mismas evidencias: comparar versiones, bloquear lo que supera la política y demostrar cómo volver a la versión local anterior».

**Érika, presentación de los tres actos en #6 (borrador):** «Primero comparamos v1 y v2 con las mismas evidencias; después bloqueamos la propuesta que supera el límite de reintentos; y, si la versión nueva falla, demostramos la restauración local».

**Solo en el modo A parcial, Érika añade (borrador):** «Y esto no es una maqueta: mi agente de Copilot Studio va a enviar la incidencia al motor de MerlinOps con mi identidad. Los datos son sintéticos, y quien decide no es mi agente».

**Solo en los modos B y C, Érika añade (borrador):** «Hoy veréis mi agente y el motor por separado».

**David:** explica el motor MAF, las evidencias, la política y la recuperación local. Los nombres de los Guardianes son recursos narrativos, no promesas de agentes de IA ni de medición de costes.

## Acto 1 — ¿mejora realmente? (11–24 min) · `incident-improvement`

**Érika, voz de negocio (30–45 s):**

> «En Copilot Studio quiero que un agente se encargue de una incidencia, pero no me basta que diga que es más inteligente. Necesito que pueda delegar, dar menos pasos, preservar la calidad y explicar qué hizo. Si no puedo medirlo, no puedo confiar en él».

**Anticipo hipotético antes de pulsar ▶ (borrador; aún no se ha ejecutado la comparación ni se conoce el resultado):**

- **Érika:** «He reducido las llamadas. ¿Ya puedo presumir?».
- **David:** «Primero, las evidencias».
- **Érika:** «Merlín no firma ni un hechizo sin documentación».

**Solo en el modo A parcial (1–2 min):**

1. **Érika** escribe en el agente: «Envía la mejora de INC-2042 a evaluación». La respuesta esperada es un identificador de misión y `PENDING_EVALUATION`, «no es una aprobación».
2. **Érika** escribe: «Lee el resultado de esa misión». La respuesta esperada es `PASS` → `AWAITING_HUMAN_REVIEW`, con aprobación humana `NOT_REQUESTED`, y una «explicación generada por el modelo» (`gpt-5-mini`). Si el agente dice que la misión sigue en curso (`RUNNING`), es que el modelo todavía está escribiendo: Érika vuelve a pedir el resultado unos segundos después.
3. **David** lee esos campos en pantalla. Un `PASS` solo dice que pasó los controles automáticos y queda esperando a una persona. La explicación la escribe el modelo **después** de que la política haya decidido; no cambia la decisión. Si cita una reducción del 55,6 %, es la del caso de prueba sintético (9 frente a 4 llamadas), no un ahorro medido. Si ese día el modelo no responde, la decisión llega igual, sin explicación, y el agente lo dice.
4. **Érika** pasa a Slidev: «Ahora quiero ver por qué ha mejorado».

**Érika:** selecciona **01 · Optimización supervisada** en Slidev #8 y pulsa **▶ Ejecutar v1 vs v2**.

**Érika, al pulsar ▶ (borrador):** «Misma incidencia, mismas pruebas. Lanzo la versión actual y la mejorada, y que hablen los datos».

**David:** lee la evidencia y enseña la correlación y la calidad con el mismo incidente `INC-2042`.

**Resultado que se puede decir:** v1 9 llamadas de herramienta local, v2 4, un 55,6 % de reducción **de ese fixture**, cuatro Guardianes en un grafo MAF real, duraciones del proceso local, estado de evaluación y trazabilidad. **No** afirmar reducción de tokens/coste Azure; en #8 no interviene Foundry. **v2 está predefinido**: la modificación autónoma elegida como meta no existe todavía.

**Érika, ante el resultado (borrador):** «Cuatro pasos en lugar de nueve en este caso de prueba, y la misma calidad. Eso sí lo puedo defender ante negocio».

**Érika pregunta:** «¿Y si le pido una mejora que parece buena, pero que es insegura?».

## Acto 2 — El hechizo que se bloquea (24–31 min) · `incident-policy-block`

**Érika:** «Propongo ocho reintentos para cerrar más rápido. ¿Quién se ocupa de que ese agente no incumpla las reglas? ¿Y qué pasaría con nuestros datos?».

**Solo en el modo A parcial (1–2 min):** **Érika** escribe en el agente «Ahora evalúa la propuesta de los ocho reintentos» y después «Lee el resultado». La respuesta esperada es `DENY` → `BLOCKED`, motivo `INCIDENT_RETRY_LIMIT`, aprobación `NOT_REQUESTED`. **David** remarca que la decisión la ha tomado la política del backend, no el agente de Érika ni el modelo, que solo la explica. Después, el mismo caso en #8 enseña los Guardianes y la política.

**Érika:** escoge **02 · Merlín bloquea un riesgo** y ejecuta el mismo panel #8.

**Érika, al pulsar ▶ (borrador):** «Lo lanzo. Si es tan buena idea, que pase las reglas».

**David:** revela el bloqueo. Presenta límite de **3 reintentos**, `DENY` backend independiente de la recomendación de un agente, ausencia de autorizaciones y despliegues. Un `PASS` técnico **no** es aprobación humana.

**Érika, ante el DENY (borrador):** «Y no lo ha bloqueado otro agente opinando: lo ha bloqueado una regla. Eso es lo que le explicaría a un responsable de seguridad».

**Puente de Érika:** «Aunque supere las comprobaciones, ¿cómo demostramos que puede recuperarse si v2 se degrada?».

## Acto 3 — Una recuperación demostrable (31–37 min) · `incident-regression`

**Érika:** «Cuando adoptamos agentes en la empresa, la confianza se gana también recuperándose. No quiero una animación que ponga “rollback”; quiero pruebas».

**Érika:** escoge **03 · Regresión y rollback local** y ejecuta.

**Érika, al pulsar ▶ (borrador):** «Lanzo el caso en el que v2 sale mal. Quiero ver qué pasa cuando una mejora falla».

**David:** comprueba el resultado. Demuestra degradación **sintética** del caso y restauración auténtica del archivo/manifiesto local v2→v1, hash **SHA-256** comprobado. No es rollback de Azure ni de un servicio empresarial real.

**Érika, ante la restauración (borrador):** «Ha vuelto a v1 y la huella coincide con la original. Esa es la diferencia entre decir “rollback” y demostrarlo».

**Cuarto escenario opcional**, solo para preguntas o ampliación: `incident-missing-evidence` → `DENY` por falta de traza.

## Valor y cierre (37–45 min) · #11–#13

**Érika, valor para la organización en #11 (borrador, 30–45 s):**

> «¿Qué gana una organización con esto? Poder decir que sí a un agente con pruebas en la mano: qué mejoró, qué se bloqueó y cómo se vuelve atrás. Y qué no es aceptable: que el agente apruebe sus propios cambios o que nos enseñe ahorros que nadie ha medido».

**David:** evidencias y limitaciones; costes de Foundry N/D: la inferencia es real, pero el coste no se mide.

**Érika, cierre en #12 (borrador, 20–30 s):**

> «Mi recomendación es un camino: usar, delegar, construir, automatizar y gobernar. Hoy hemos visto los dos últimos pasos, los que convierten una demo en algo que una empresa puede adoptar. Merlín, ¿la última lección?».

**David:** «Un `PASS` técnico no autoriza ningún cambio»; QR al repositorio y gracias (#13).

## Minutaje y turnos

| Min | Contenido | Érika | David |
|---|---|---|---|
| 0–5 | #1, #2, #3 | Caso de uso, experiencia y criterios de éxito | Arquitectura, evidencias, políticas y recuperación |
| 5–11 | #4–#6 | Propone qué delegar y cómo comprobarlo | Explica el motor, la política y la recuperación local |
| 11–24 | Copilot Studio (modo A parcial) + #8 | Define valor y calidad; envía la mejora desde su agente si está en modo A parcial; ejecuta v1 vs v2 | Lee el PASS pendiente de revisión, la mejora y la medición local |
| 24–31 | Copilot Studio (modo A parcial) + #8 + #9 | Propone ocho reintentos desde su agente o en #8 y lanza el caso | Revela el DENY |
| 31–37 | #8 + #10 | Pide prueba de recuperación y lanza el rollback | Comprueba la restauración local + SHA |
| 37–42 | #11, Replay #7 solo si conviene | Qué gana la organización y qué no es aceptable | Evidencias, limitaciones, costes N/D en Foundry |
| 42–45 | #12, #13 | Cierre: usar → delegar → construir → automatizar → gobernar | PASS no autoriza cambios, QR y repo |

## Modos de puesta en escena

Se elige el nivel más alto cuya condición se haya comprobado **ese mismo día** en el portátil de la charla. Si falla en escena, se baja un nivel sin reparar nada en la nube.

| Nivel | Condición verificable | Guion |
|---|---|---|
| **A · FULL LIVE** | Copilot→MAF→Foundry autenticado, inferencia real con métricas, eventos mientras se ejecutan, permisos, controles, calidad y ensayos completados. **Aún pendiente:** eventos en directo y medición de coste; hoy el modelo solo explica la decisión. | Érika inicia en Copilot Studio y David muestra correlación real de extremo a extremo. |
| **A parcial · Copilot Studio y Foundry conectados, sin eventos en directo** | El agente publicado responde con el saludo «LIVE · Datos sintéticos»; la conexión de Érika ha hecho una misión de prueba ese día; la API desplegada responde `/health`. **Verificado el 9/12/2026 con la conexión de David desde el panel de prueba, Microsoft 365 Copilot y Teams, con explicación de `gpt-5-mini`; pendiente con la de Érika.** | Actos 1 y 2 empiezan en el agente de Érika (PASS pendiente de revisión, DENY) y siguen en #8 con la API local. Decir: «datos sintéticos; el modelo explica, no decide; el panel es otra ejecución del mismo motor». |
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
