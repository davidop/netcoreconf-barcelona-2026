# NetCoreConf Barcelona 2026 — Runbook de ensayo (45 minutos)

**Título:** «El aprendiz de agente: magia, telemetría y gobernanza bajo control 🪄». **Érika:** Microsoft MVP · M365 Copilot Specialist. **David:** Microsoft MVP · Microsoft Specialist.

Este guion ejecuta el [Conference Mode y las 10 decisiones del 7 de diciembre](conference-mode.md), con reparto orientado al perfil público de Érika.

**Reparto claro:** Érika es especialista en Copilot Studio, experiencia del usuario, adopción, privacidad y valor de negocio. Su papel como «aprendiz» se refiere a aprender el **motor de ingeniería** de MerlinOps, no a ser principiante en su producto. **Érika ejecuta la demo en Slidev**: propone cada mejora y pulsa ▶ en el panel #8 en los tres actos, sin aprobar nunca su propia propuesta. **David (Merlín)** prepara el entorno (API y preflight), lee la evidencia, explica arquitectura y seguridad, revela el `DENY` y toma el control solo para pasar a Replay. Érika inicia la incidencia desde Copilot Studio únicamente si se ha validado un agente real.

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

Abrir Slidev en `http://localhost:3030`. Portada oficial **#1**, patrocinadores **#2**, introducción dual **#3**, arquitectura **#5**, tres actos **#6**, Replay de reserva **#7**, comparador MAF real local **#8**, gobernanza **#9**, rollback **#10**, métricas **#11**, conclusión/limitaciones **#12** y gracias **#13**.

## Frases de Érika: estado

Las frases marcadas **(borrador)** se añadieron el 9/12/2026 para completar el guion y están **pendientes de que Érika las revise y las haga suyas**. Son orientativas: puede cambiarlas siempre que no afirme nada que no esté demostrado (ahorros, conexión Copilot Studio→MAF, cifras de Foundry).

## Apertura (0–11 min) · #1–#6

**Érika, apertura en #3 (borrador, 30–45 s):**

> «Llevo tiempo ayudando a empresas a adoptar Microsoft 365 Copilot y a crear agentes en Copilot Studio. Y siempre llega la misma pregunta: el agente funciona, pero ¿cómo sé que lo que cambia, lo cambia a mejor? Hoy vengo como aprendiz: no de Copilot Studio, sino del motor que hay detrás. Y mi maestro es muy exigente».

**David:** se presenta como Merlín y explica las reglas de la magia.

**Érika, Copilot Studio y delegación en #4–#6 (borrador, 30–45 s):**

> «En Copilot Studio defino qué hace el agente, con qué datos y para quién. Lo que quiero ahora es delegar: que una incidencia pase a un motor que la resuelva con menos pasos. Pero pongo tres condiciones: que no pierda calidad, que no toque datos que no debe y que me explique qué ha hecho».

**Solo en los modos B y C, Érika añade (borrador):** «Hoy veréis mi agente y el motor por separado: la conexión entre los dos todavía no está lista».

**David:** MAF, los cuatro Guardianes, gobernanza y fronteras LIVE/LOCAL.

## Acto 1 — ¿mejora realmente? (11–24 min) · `incident-improvement`

**Érika, voz de negocio (30–45 s):**

> «En Copilot Studio quiero que un agente se encargue de una incidencia, pero no me basta que diga que es más inteligente. Necesito que pueda delegar, dar menos pasos, preservar la calidad y explicar qué hizo. Si no puedo medirlo, no puedo confiar en él».

**Érika:** selecciona **01 · Optimización supervisada** en Slidev #8 y pulsa **▶ Ejecutar v1 vs v2**.

**Érika, al pulsar ▶ (borrador):** «Misma incidencia, mismas pruebas. Lanzo la versión actual y la mejorada, y que hablen los datos».

**David:** lee la evidencia y enseña la correlación y la calidad con el mismo incidente `INC-2042`.

**Resultado que se puede decir:** v1 9 llamadas de herramienta local, v2 4, un 55,6 % de reducción **de ese fixture**, cuatro Guardianes en un grafo MAF real, duraciones del proceso local, estado de evaluación y trazabilidad. **No** afirmar reducción de tokens/coste Azure; Foundry no conectado. **v2 está predefinido**: la modificación autónoma elegida como meta no existe todavía.

**Érika, ante el resultado (borrador):** «Cuatro pasos en lugar de nueve en este caso de prueba, y la misma calidad. Eso sí lo puedo defender ante negocio».

**Érika pregunta:** «¿Y si le pido una mejora que parece buena, pero que es insegura?».

## Acto 2 — El hechizo que se bloquea (24–31 min) · `incident-policy-block`

**Érika:** «Propongo ocho reintentos para cerrar más rápido. ¿Quién se ocupa de que ese agente no incumpla las reglas? ¿Y qué pasaría con nuestros datos?».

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

**David:** evidencias y limitaciones; costes de Foundry N/D sin inferencia verificada.

**Érika, cierre en #12 (borrador, 20–30 s):**

> «Mi recomendación es un camino: usar, delegar, construir, automatizar y gobernar. Hoy hemos visto los dos últimos pasos, los que convierten una demo en algo que una empresa puede adoptar. Merlín, ¿la última lección?».

**David:** «Un `PASS` técnico no autoriza ningún cambio»; QR al repositorio y gracias (#13).

## Minutaje y turnos

| Min | Contenido | Érika | David |
|---|---|---|---|
| 0–5 | #1, #2, #3 | Problema de negocio, adopción M365 Copilot | Introduce Merlín y las reglas de magia |
| 5–11 | #4–#6 | Experiencia Copilot Studio y delegación deseada | MAF, Guardianes, gobernanza, fronteras LIVE/LOCAL |
| 11–24 | #8 | Define valor y calidad; ejecuta v1 vs v2; interactúa con Copilot si verificado | Lee la mejora y enseña medición local |
| 24–31 | #8 + #9 | Propone ocho reintentos y lanza el caso | Revela el DENY |
| 31–37 | #8 + #10 | Pide prueba de recuperación y lanza el rollback | Comprueba la restauración local + SHA |
| 37–42 | #11, Replay #7 solo si conviene | Qué gana la organización y qué no es aceptable | Evidencias, limitaciones, costes N/D en Foundry |
| 42–45 | #12, #13 | Cierre: usar → delegar → construir → automatizar → gobernar | PASS no autoriza cambios, QR y repo |

## Cuatro modos de puesta en escena

| Nivel | Condición verificable | Guion |
|---|---|---|
| **A · FULL LIVE** | Copilot→MAF→Foundry autenticado, inferencia real con métricas, eventos mientras se ejecutan, permisos, controles, calidad y ensayos completados. **Aún pendiente.** | Érika inicia en Copilot Studio y David muestra correlación real de extremo a extremo. |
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
