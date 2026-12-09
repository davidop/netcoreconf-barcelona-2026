# NetCoreConf Barcelona 2026 — Runbook de ensayo (45 minutos)

**Título:** «El aprendiz de agente: magia, telemetría y gobernanza bajo control 🪄». **Érika:** Microsoft MVP · M365 Copilot Specialist. **David:** Microsoft MVP · Microsoft Specialist.

Este guion ejecuta el [Conference Mode y las 10 decisiones del 7 de diciembre](conference-mode.md), con reparto orientado al perfil público de Érika.

**Reparto claro:** Érika es especialista en Copilot Studio, experiencia del usuario, adopción, privacidad y valor de negocio. Su papel como «aprendiz» se refiere a aprender el **motor de ingeniería** de MerlinOps, no a ser principiante en su producto. **Érika ejecuta la demo en Slidev**: propone cada mejora y la lanza: en los actos 1 y 3 pulsa ▶ en el panel #8 y en el acto 2 se la pide al agente de Copilot Studio con su propia conexión (respaldo: ▶ en #8). Nunca aprueba su propia propuesta. **David (Merlín)** prepara el entorno (API y preflight), lee la evidencia, explica arquitectura y seguridad, revela el `DENY` y toma el control solo para pasar a Replay. Érika inicia la incidencia desde Copilot Studio únicamente si se ha validado un agente real.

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

Abrir Slidev en `http://localhost:3030`. Portada oficial **#1**, patrocinadores **#2**, introducción dual **#3**, arquitectura y «¿razonar o workflow?» **#5**, el ciclo **#6**, Replay de reserva **#7**, comparador MAF real local **#8**, gobernanza **#9**, rollback **#10**, vuelta al ciclo **#11**, qué hacer el lunes **#12** y gracias **#13**.

**Antes de salir a escena (acto 2 en directo):**

- Abrir el agente de Copilot Studio con la **conexión de Érika** en el canal elegido. Si es la primera vez en ese equipo, completar antes el inicio de sesión de la conexión para que no aparezca en escena.
- Application Insights en una ventana aparte en **pantalla completa** (F11 o ventana de aplicación, sin barra de direcciones): la URL del portal lleva el dominio del tenant y el GUID de la suscripción. Ocultar el menú de cuenta y ampliar solo el panel de resultados antes de proyectar.
- Comprobar que no queda ninguna misión en curso: la API acepta una a la vez y responde 429 hasta 60 s.

## Frases de Érika: estado

Las frases marcadas **(borrador)** se añadieron el 9/12/2026 para completar el guion y están **pendientes de que Érika las revise y las haga suyas**. Son orientativas: puede cambiarlas siempre que no afirme nada que no esté demostrado (ahorros, conexión Copilot Studio→MAF, cifras de Foundry).

## Apertura (0–8 min) · #1–#5

**Érika, apertura en #3 (borrador, 30–45 s):**

> «Llevo tiempo ayudando a empresas a adoptar Microsoft 365 Copilot y a crear agentes en Copilot Studio. Y siempre llega la misma pregunta: el agente funciona, pero ¿cómo sé que lo que cambia, lo cambia a mejor? Hoy vengo como aprendiz: no de Copilot Studio, sino del motor que hay detrás. Y mi maestro es muy exigente».

**David:** se presenta como Merlín y explica las reglas de la magia.

**Érika, Copilot Studio y delegación en #4–#6 (borrador, 30–45 s):**

> «En Copilot Studio defino qué hace el agente, con qué datos y para quién. Lo que quiero ahora es delegar: que una incidencia pase a un motor que la resuelva con menos pasos. Pero pongo tres condiciones: que no pierda calidad, que no toque datos que no debe y que me explique qué ha hecho».

**Solo en los modos B y C, Érika añade (borrador):** «Hoy veréis mi agente y el motor por separado: la conexión entre los dos todavía no está lista». En el modo **B+** no se dice: el agente sí llama a la API alojada.

**David:** MAF, los cuatro Guardianes, gobernanza y fronteras LIVE/LOCAL. En #5: «¿razonar o workflow?». Es una ilustración con secuencias sintéticas predefinidas: v1 repite pasos, como pasa cuando se decide cada vez; v2 fija la secuencia. Ningún agente elige los pasos de v1 en esta demo. El modelo explica, la regla decide.

## El ciclo (8–11 min) · #6

**Érika, con la captura de Evaluate (borrador):** «Esto ya lo tenéis en Copilot Studio: la misma batería de pruebas contra la versión publicada y contra el borrador. No publico nada hasta ver la comparación».

**David, con la captura de Application Insights:** de dónde sale la evidencia. Es la telemetría de la API a la que llama el agente (misión, `traceId`, decisión), no la telemetría propia de Copilot Studio. Presenta los ocho pasos del ciclo y qué acto enseña cada uno.

## Acto 1 — ¿mejora realmente? (11–20 min) · `incident-improvement`

**Érika, voz de negocio (30–45 s):**

> «En Copilot Studio quiero que un agente se encargue de una incidencia, pero no me basta que diga que es más inteligente. Necesito que pueda delegar, dar menos pasos, preservar la calidad y explicar qué hizo. Si no puedo medirlo, no puedo confiar en él».

**Érika:** selecciona **01 · Optimización supervisada** en Slidev #8 y pulsa **▶ Ejecutar v1 vs v2**.

**Érika, al pulsar ▶ (borrador):** «Misma incidencia, mismas pruebas. Lanzo la versión actual y la mejorada, y que hablen los datos».

**David:** lee la evidencia y enseña la correlación y la calidad con el mismo incidente `INC-2042`.

**Resultado que se puede decir:** v1 9 llamadas de herramienta local, v2 4, un 55,6 % de reducción **de ese fixture**, cuatro Guardianes en un grafo MAF real, duraciones del proceso local, estado de evaluación y trazabilidad. **No** afirmar reducción de tokens/coste Azure; Foundry no conectado. **v2 está predefinido**: la modificación autónoma elegida como meta no existe todavía.

**Érika, ante el resultado (borrador):** «Cuatro pasos en lugar de nueve en este caso de prueba, y la misma calidad. Eso sí lo puedo defender ante negocio».

**Érika pregunta:** «¿Y si le pido una mejora que parece buena, pero que es insegura?».

## Acto 2 — El hechizo que se bloquea, en directo (20–27 min) · `incident-policy-block`

**Érika:** «Propongo ocho reintentos para cerrar más rápido. ¿Quién se ocupa de que ese agente no incumpla las reglas? ¿Y qué pasaría con nuestros datos?».

Son dos turnos en el agente, como en [el flujo del conector](../copilot-studio/live-connection.md):

1. **Érika, con su conexión (borrador):** «Se lo pido a mi agente, como lo haría cualquier persona de la empresa: evalúa la propuesta de los ocho reintentos para INC-2042». El agente llama a `SubmitMission` y responde que la misión queda **pendiente de evaluación**: todavía no hay decisión.
2. **Érika (borrador):** «¿Cómo ha quedado? Dime también el traceId». El agente llama a `GetMission` y responde `DENY` → `BLOCKED`, con `humanApproval: NOT_REQUESTED`, y el `traceId`. **Comprobar en el ensayo que el agente muestra el `traceId` cuando se le pide**; si no, David lo lee en su consola de operador por el ID de la misión.

**David:** anota el `traceId` y lo dice en voz alta: «Esta misión la vamos a buscar en Application Insights; la telemetría tarda unos **cinco minutos** en llegar». Mientras tanto, enseña la captura `appinsights-deny` de #6 para explicar qué aparecerá. **La búsqueda en directo se hace al empezar la vuelta al ciclo (#11, minuto 33)**, cuando ya ha pasado ese tiempo: petición, span `merlinops.mission.evaluate`, decisión `DENY`, `LOCAL_SYNTHETIC`. Sin usuario ni correlación en las etiquetas.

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

## Vuelta al ciclo (33–40 min) · #11–#12

**Érika, en #11 (borrador):** «Y si la propuesta sí cumple las reglas, ¿quién la aprueba? Porque yo no puedo aprobar la mía».

**David:** primero busca en Application Insights, por su `traceId`, la misión DENY que lanzó Érika en el acto 2 (ver respaldo si sale vacía). Después enseña la captura de la misión con PASS que queda en `AWAITING_HUMAN_REVIEW`: el sistema se detiene y una persona decide. Explica qué comprobaría un aprobador (la evidencia, las reglas superadas, el plan de vuelta atrás), sin escenificar una aprobación. Dice tal cual: «En vuestra empresa, esto es una aprobación en Teams o Power Automate con Entra. Aquí no está construido». Después, la captura del historial de publicación: la puerta real de Copilot Studio antes de que un cambio llegue a los usuarios.

**Érika, valor para la organización (borrador, 30–45 s):**

> «¿Qué gana una organización con esto? Poder decir que sí a un agente con pruebas en la mano: qué mejoró, qué se bloqueó y cómo se vuelve atrás. Y qué no es aceptable: que el agente apruebe sus propios cambios o que nos enseñe ahorros que nadie ha medido».

**David, en #12:** qué hacer el lunes con las herramientas que ya tienen; costes de Foundry N/D sin inferencia verificada.

## Cierre (40–45 min) · #12–#13

**Érika, cierre en #12 (borrador, 20–30 s):**

> «Mi recomendación es un camino: usar, delegar, construir, automatizar y gobernar. Hoy hemos visto los dos últimos pasos, los que convierten una demo en algo que una empresa puede adoptar. Merlín, ¿la última lección?».

**David:** «Un `PASS` técnico no autoriza ningún cambio»; QR al repositorio y gracias (#13).

## Minutaje y turnos

| Min | Contenido | Érika | David |
|---|---|---|---|
| 0–5 | #1, #2, #3 | Problema de negocio, adopción M365 Copilot | Introduce Merlín y las reglas de magia |
| 5–8 | #4–#5 | Experiencia Copilot Studio y delegación deseada | MAF, Guardianes, «¿razonar o workflow?» |
| 8–11 | #6 | El ciclo; captura de Evaluate | Captura de Application Insights; de dónde sale la evidencia |
| 11–20 | #8 | Define valor y calidad; ejecuta v1 vs v2 | Lee la mejora y enseña medición local |
| 20–27 | Agente + #9 (respaldo #8) | Pide ocho reintentos al agente en directo y luego el resultado | Anota el `traceId`, avisa del retraso de unos cinco minutos y revela el DENY |
| 27–33 | #8 + #10 | Pide prueba de recuperación y lanza el rollback | Comprueba que la huella coincide (SHA-256) |
| 33–40 | #11, #12 (Replay #7 solo si conviene) | ¿Quién aprueba? Valor para la organización | Busca en Application Insights la misión del acto 2; aprobación contada tal cual; publicación; qué hacer el lunes |
| 40–45 | #12, #13 | Cierre: usar → delegar → construir → automatizar → gobernar | PASS no autoriza cambios, QR y repo |

## Modos de puesta en escena

| Nivel | Condición verificable | Guion |
|---|---|---|
| **A · FULL LIVE** | Copilot→MAF→Foundry autenticado, inferencia real con métricas, eventos mientras se ejecutan, permisos, controles, calidad y ensayos completados. **Aún pendiente.** | Érika inicia en Copilot Studio y David muestra correlación real de extremo a extremo. |
| **B+ · agente → API alojada, sin Foundry** | El agente publicado llama a la API alojada con la conexión de Érika (Entra, lista de usuarios permitidos); la evaluación es `LOCAL_SYNTHETIC` y Foundry está desactivado o sin rol. Es el modo previsto el 12/12 si el ensayo del acto 2 pasa. | Actos 1 y 3 en #8; acto 2 en el agente; búsqueda en Application Insights en #11. Decir: «la API es real y está protegida con Entra; los datos de la incidencia son sintéticos». |
| **B · Copilot real + MAF local** | El Copilot existente funciona en su entorno **pero no delega** al motor. | Érika muestra una conversación Copilot auténtica por separado, luego David lanza v1/v2 en MAF local; decir explícitamente «no conectados». |
| **C · MAF local SIMULATED** | API y tres casos validados por `-ExerciseLocal`, sin Copilot funcional. | Érika introduce la petición como historia y ejecuta #8; David lee la evidencia. Los datos del incidente son ficticios. |
| **D · REPLAY** | La API no funciona o falla la red. | David abre #7; se reproduce fixture versionado. No atribuirlo a una ejecución actual ni a SSE LIVE. |

**En cada modalidad debe decirse qué es real y qué es ficción.** La selección de FULL LIVE como prioridad no autoriza hacer llamadas de pago o habilitar recursos; se requiere consentimiento independiente para configurar servicios Copilot/Foundry. `/api/integrations/preflight` solo inspecciona el entorno local y **no** acredita cloud.

## Ensayo final, checklist y acta

- [ ] Érika revisa las frases del escenario para que suenen naturales y reflejen su especialidad.
- [ ] Se ve en proyección 16:9 la portada, dos MVP, patrocinadores oficiales, fotos, QR y slide de gracias.
- [ ] David deja el entorno listo y Érika ejecuta 01, 02, 03 sin errores en local; se comprueba `cloudWritesEnabled=false`.
- [ ] Se distingue autogeneración del workflow (pendiente) de comparar v1/v2 predefinidos (real local).
- [ ] Copilot Studio real se enseña solo si Érika validó el agente; A2A/REST solo si hay pruebas de conexión y consentimiento.
- [ ] Foundry: token/latencia/coste solo con inferencia verificada; en fallback no hay cifras inventadas.
- [ ] Se prueba `DENY` sin aprobaciones ni despliegues y restauración SHA-256 sin Azure.
- [ ] Se prueba desconectar red, reiniciar API, pasar a Replay, navegación y proyección sin WebGL.
- [ ] Se hacen **dos ensayos completos de 45 minutos** y se anotan errores, tiempos, equipo, commit y modo A/B/C/D.
- [ ] Se revisa accesibilidad de interfaz real (teclado, contraste, lector de pantalla); baseline documental no basta.
- [ ] No se muestran endpoints privados, credenciales, correos del organizador o datos personales/profesionales confidenciales.

**Estado a 7/12/2026:** solo hay demostración local determinista MAF, datos sintéticos y Replay. Los requisitos LIVE (autogeneración controlada, Copilot Studio→MAF, modelos Foundry, consola privada autenticada, SSE verdaderamente incremental y métricas cloud) **no están demostrados**. No lanzar un LIVE no verificado el día de la charla.
