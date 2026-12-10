# Revisión de la charla · más cercana, con negocio y con un hilo (10/12/2026)

> **Fase 1: auditoría, solo lectura.** No se ha cambiado ninguna diapositiva. Es una propuesta para David y Érika: nada pasa a las slides sin su visto bueno, y los casos y frases de Érika siguen siendo suyos ([borrador de casos](../storytelling-borrador.md), [tarjetas](../tarjetas-erika.md)). Lo que es real, local o sintético lo dice [status.md](../status.md); si algo de aquí choca con él, manda `status.md`.
>
> **Decisión de David (10/12):** P0 + P1 y el caso C; la revisión con cuatro ojos de #15, en una PR aparte y condicionada a la prueba conjunta. Lo aplicado consta en [status.md](../status.md).
>
> Revisado sobre `origin/main` en `310b788` (incluye #114, el panel del acto 3 con calidad 0,73 y huellas SHA-256).

## Resumen en cinco líneas

1. **El contenido es sólido y honesto; el tono es de documento técnico.** En pantalla se leen frases como «Políticas YAML evaluadas en .NET → decisión determinista en backend → auditoría → alternativas seguras». Correcto, pero nadie lo diría en voz alta en un bar.
2. **Falta una historia que el público pueda seguir.** Los cinco casos de #4 son genéricos y no están conectados entre sí. Sin embargo, el repo ya tiene una incidencia con historia: **INC-2042, `order-processing`, errores 503 intermitentes y comprobaciones de dependencias repetidas, con un 12 % de errores sintético** (`src/MerlinOps.Api/IncidentImprovementEngine.cs`). En pantalla solo aparece como un código.
3. **Propuesta de hilo:** *«Es viernes por la tarde y los pedidos fallan a ratos. Esto es lo que pasa cuando dejas que un agente lo arregle… y lo que hace falta para que puedas dejarle.»* Los casos 1–4 dejan de ser cuatro clientes distintos: son **cuatro momentos de la misma incidencia**.
4. **Hay una anécdota real, del propio repo, que no se está aprovechando:** en Evaluate (9/12), con las instrucciones publicadas, el agente **enviaba misiones que nadie le había pedido**. Es un riesgo de negocio de verdad, encontrado con la herramienta del producto, y vale más que cualquier caso inventado.
5. **Una corrección de exactitud antes de nada:** #9 dice «conector REST» y «token de quien pide». Desde el 10/12, la evaluación va por A2A con la conexión de David, y la identidad sigue sin comprobar. Hay que corregirlo sí o sí.

**Contexto de calendario:** la charla es el sábado 12/12 y faltan la prueba conjunta y los dos ensayos. Por eso las propuestas van por prioridad. **P0:** exactitud y texto, sin riesgo. **P1:** el hilo de INC-2042, cambios de copy y notas. **P2:** cambios de estructura, que mueven la numeración del runbook y las pruebas; solo si el primer ensayo deja margen.

---

## 1 · Diagnóstico, diapositiva a diapositiva

Tono: 🟢 ya es cercano · 🟡 correcto pero frío · 🔴 jerga o frase de manual.

| # | Título | Qué funciona | Qué falla | Tono actual → propuesto |
|---|---|---|---|---|
| 1 | Portada | Oficial y obligatoria | — | 🟢 sin cambios |
| 2 | Patrocinadores | Oficial y obligatoria | — | 🟢 sin cambios |
| 3 | La aprendiz propone. Merlín comprueba. | El duelo es claro y los roles se entienden | Habla de nosotros antes que del público. «Caso de uso, experiencia, delegación y criterios de éxito» es una lista de sustantivos | 🟡 → abrir con la incidencia (P1, ver §4) y dejar el duelo como respuesta: «para esto somos dos» |
| 4 | Lo que me encuentro, de menos a más | El caso 0 («no todo necesita MerlinOps») da mucha credibilidad | Cinco frases sin protagonista ni consecuencia: no hay «¿y a mí qué me pasa si no lo resuelvo?» | 🟡 → los casos 1–4 como momentos de INC-2042, cada uno con quién lo sufre (§3) |
| 5 | Tres preguntas que el agente no responde solo | Buen puente | Choca con #6 («cuatro preguntas») y #8 (cuatro filas de «preguntas»): tres, cuatro, cuatro | 🟡 → mantener las tres preguntas como columna vertebral y reutilizarlas en #6, #8 y #16 |
| 6 | Presentamos a MerlinOps | Los Guardianes con su frase entre comillas son de lo más cercano del deck | «Cuatro preguntas. Una política.» suma otro número; FinOps («¿Cuánto cuesta?») promete algo que hoy es N/D | 🟡 → aclarar que FinOps hoy cuenta llamadas, no euros (en la nota y en la voz) |
| 7 | La arquitectura detrás del hechizo | Diagrama oficial y franja local | Repite «¿razonar o workflow?» y «el modelo explica, la regla decide», que vuelven en #8. Es la diapositiva más densa del deck | 🔴 → una frase y pasar (ya es el recorte nº 2 del runbook); P2: quitar el reason-box |
| 8 | El modelo explica, la política decide | Problema → decisión → consecuencia: el mejor formato del deck | Cuatro filas leídas en voz alta son mucho | 🟡 → leer ② y ③ y señalar las otras (ya es el recorte nº 3) |
| 9 | Una incidencia, de Teams a la traza | El recorrido de punta a punta | **Inexacto hoy:** «conector REST» y «token de quien pide» (ver §4.1). La petición «Evalúa la propuesta para INC-2042» no dice qué le pasa al negocio | 🔴 → corregir (P0) y poner el problema en la petición (P1) |
| 10 | El ciclo | Los nombres de los actos son muy buenos («Menos vueltas · Hasta aquí · Vuelta a terreno seguro») | «Mejora supervisada inspirada en self-learning» es de folleto. La captura de Evaluate trae la mejor anécdota del deck y se cuenta como «4 de 5» | 🟡 → contar la anécdota: «empataban a 4 de 5… y una de las dos mandaba misiones que nadie había pedido» |
| 11 | Mission Control | Respaldo necesario | En el flujo principal es una diapositiva que normalmente se salta | 🟢 en copy; P2: valorar si se queda ahí |
| 12 | Merlín: ¿de verdad ha mejorado MerlinOps? | El corazón técnico; desde #114 enseña 0,73 y las huellas | «Cuatro Guardianes en MAF, las mismas evidencias…, telemetría de la ejecución local y políticas fuera del LLM»: cuatro ideas en una línea | 🟡 → una sola idea arriba: «Mismos datos, dos versiones. Que hablen las pruebas.» |
| 13 | El escudo de la gobernanza | DENY en grande: impacto visual | «Riesgo crítico detectado → bloqueo inmediato. Sin despliegue y sin excepción implícita» y la cadena YAML/.NET son de manual. No se dice **por qué** ocho reintentos es mala idea | 🔴 → contar la tormenta de reintentos (§3, caso B) |
| 14 | El hechizo que salió mal | El título es estupendo | «Puerta de calidad + vuelta atrás verificable» y la cadena con flechas | 🔴 → en lenguaje de usuario (§5) |
| 15 | Vuelta al ciclo | «PASS no es aprobación»: el mensaje más importante | «Aquí no está construido» es honesto, pero deja el clímax en negativo, y la revisión con cuatro ojos ya está desplegada (pendiente de la prueba conjunta) | 🟡 → depende de la prueba conjunta (§4.3) |
| 16 | Cada caso, su respuesta | Cierra el círculo, y la columna «Qué no ocurre» es oro | Tabla de cuatro filas tras 35 minutos de charla | 🟡 → titular de una frase por fila, ligado a la historia de INC-2042 |
| 17 | Qué hacer el lunes | Accionable | Seis frases centradas en la herramienta; el público no sabe cuáles son para su perfil | 🟡 → por perfil: quien crea el agente / quien lo opera / quien lo aprueba |
| 18 | Pruébalo: demos y código | QR y demos claros | — | 🟢 sin cambios |
| 19 | Gracias | Oficial | — | 🟢 sin cambios |

**Saltos sin transición:** de #5 a #6 se pasa de tres a cuatro preguntas; de #9 (Teams) a #10 (ciclo) se pierde la incidencia; de #15 a #16 se vuelve a una tabla después del clímax. Con la propuesta, las tres preguntas de #5 y la incidencia INC-2042 cosen esos saltos.

---

## 2 · El hilo conductor

**En una frase:** *«Un agente puede arreglar una incidencia; lo difícil es poder dejarle hacerlo: saber si su mejora es mejor, que no se salte las reglas, volver atrás si falla y enseñar por qué decidió.»*

**El arco**, con cada tramo anclado en algo que ya existe en el repo:

| Tramo | Qué se cuenta | Dónde vive en el repo | Diapositivas |
|---|---|---|---|
| **El problema** | Viernes por la tarde: los pedidos fallan a ratos (503 en `order-processing`). El agente de soporte ayuda, pero da vueltas, alguien propone «reintentar más» y nadie sabe volver atrás | `IncidentImprovementEngine.cs` (INC-2042) | #3–#5 |
| **Lo que cuesta no resolverlo** | Sin pruebas, la mejora se discute por opiniones. Sin límite, el agente puede empeorar la caída. Sin traza, auditoría no tiene respuesta. Sin cifras: solo situaciones | Captura `evaluate-compare` (la anécdota real) | #4–#5 |
| **MerlinOps** | Un motor .NET que compara, decide con reglas y deja traza; el modelo explica, no manda | `src/MerlinOps.Api`, `policies/`, adaptador Foundry | #6–#9 |
| **La prueba (demo)** | Tres actos sobre la misma incidencia: menos vueltas, hasta aquí y vuelta a terreno seguro | #12 (API local), el agente en Teams (API desplegada), Application Insights | #10–#15 |
| **Qué te llevas el lunes** | Lo que puedes hacer con lo que ya tienes (Evaluate, Application Insights, publicación) y lo que necesitas construir (reglas fuera del modelo, cuatro ojos, vuelta atrás probada) | `docs/quickstart.md`, el repo | #16–#18 |

---

## 3 · Casos de uso de negocio

Son **situaciones**, no clientes reales ni estadísticas. Érika las valida o las sustituye por las suyas (si cambia una, cambia su fila en #16). Las fuentes son públicas, para las notas del ponente, no para la pantalla.

### Caso A · «El agente de soporte que da vueltas» (caso 1 actual)

- **El dolor de hoy:** el agente resuelve, pero en cada conversación vuelve a consultar las mismas dependencias. Cada vuelta es tiempo del usuario y consumo, y la versión nueva «parece más rápida», que no es una prueba.
- **Quién lo sufre:** responsable del service desk y quien paga el consumo.
- **Cómo lo resuelve MerlinOps:** compara v1 y v2 sobre la misma incidencia y las mismas evidencias, con una puerta de calidad: 9 → 4 llamadas, calidad ≥ 90 %, PASS → espera revisión.
- **Dónde está:** `src/MerlinOps.Api/IncidentImprovementEngine.cs` (`incident-improvement`) y `slides/components/IncidentImprovement.vue`.
- **En la demo:** acto 1, #12, y la traza en Aspire.
- **Estado:** real en local (.NET 10 + MAF), con datos **sintéticos**. Son llamadas contadas, no coste ni latencia medidos.
- **Frase de bar (borrador):** «Hoy no os voy a decir cuánto ahorra. Os voy a enseñar cuántas vueltas se ahorra, contadas una a una.»

### Caso B · «La mejora que empeora la caída» (caso 2 actual)

- **El dolor de hoy:** el servicio devuelve 503 y alguien propone lo intuitivo: «que reintente más, hasta 8 veces, y cerramos antes». Contra un servicio que ya no da abasto, más reintentos no lo arreglan: le impiden recuperarse. Es un antipatrón documentado.
- **Quién lo sufre:** SRE o plataforma (la caída dura más) y negocio (más pedidos perdidos).
- **Cómo lo resuelve MerlinOps:** una regla fuera del modelo, con un máximo de 3 reintentos y fail-closed. Con 8 da DENY → BLOCKED, sin aprobación ni despliegue, aunque el modelo opine otra cosa.
- **Dónde está:** `policies/` (`max_incident_retries: 3`) y el escenario `incident-policy-block`.
- **En la demo:** acto 2, desde el agente en Teams (API desplegada), con respaldo en #12.
- **Estado:** real en local y en la API desplegada del entorno de desarrollo; datos **sintéticos**.
- **Fuentes para la nota (verificadas el 10/12):** [Retry Storm antipattern](https://learn.microsoft.com/azure/architecture/antipatterns/retry-storm/) («frequent client retries can prevent the service from recovering and worsen the problem») y [Best practices for transient fault handling](https://learn.microsoft.com/azure/architecture/best-practices/transient-faults#general-guidelines) (un 503 puede indicar que el servicio no responderá a más intentos; y tres reintentos en cada una de dos capas suman nueve contra el servicio).
- **Frase de bar (borrador):** «Ocho reintentos contra un servicio que ya está caído no son una mejora: son una manera más rápida de tumbarlo.»

### Caso C · «El cambio de instrucciones que nadie revisó» (nuevo; sale de la captura real de #10)

- **El dolor de hoy:** alguien retoca las instrucciones del agente y publica. El número global no cambia, pero el agente empieza a hacer cosas que nadie le ha pedido.
- **Quién lo sufre:** el Centro de Excelencia o el admin de Power Platform, y el usuario que se encuentra una acción que no pidió.
- **Cómo lo resuelve:** primero el producto, con Evaluate y la misma batería antes de publicar. **Esto es real y es del repo:** el 9/12, las dos versiones empataban a 4 de 5 en «Comparar significado», pero con las instrucciones publicadas el agente **enviaba misiones que nadie había pedido**. Después MerlinOps: quien propone no aprueba (403 `SELF_REVIEW_FORBIDDEN`) y la puerta de publicación.
- **Dónde está:** `copilot-studio/evaluation/` (CSV saneados), la captura `evaluate-compare` y `publish-history`.
- **En la demo:** #10 (captura) y #15.
- **Estado:** Evaluate es real, en el entorno de desarrollo. La revisión humana está desplegada y publicada, verificada solo en el panel de prueba; Teams y la cuenta de Érika están pendientes de la prueba conjunta.
- **Nota para Érika (experta):** Learn documenta un método «Capability use» que comprueba si el agente usó una herramienta concreta ([métodos de evaluación](https://learn.microsoft.com/microsoft-copilot-studio/agents-experience/analytics-agent-evaluation-overview#capability-use)). Si le encaja, es su terreno para contarlo. No está probado en este repo.
- **Frase de bar (borrador):** «El número empataba. Lo que no empataba es que una de las dos versiones hacía cosas sin que se las pidieras.»

### Caso D · «Funcionaba el martes» (caso 3 actual)

- **El dolor de hoy:** la versión nueva sale peor y nadie se entera hasta que se quejan los usuarios. Volver atrás «a mano» no deja prueba de que estás de verdad en la versión buena.
- **Quién lo sufre:** el product owner del agente y el usuario final.
- **Cómo lo resuelve MerlinOps:** la calidad de v2 cae a 0,73, la puerta lo detecta, vuelve v1 y la huella SHA-256 coincide con la original (desde #114 se ve en pantalla).
- **Dónde está:** `incident-regression` y el manifiesto local.
- **En la demo:** acto 3, #12, y #14.
- **Estado:** vuelta atrás **solo local**, sobre un manifiesto de sandbox. No hay rollback en Azure ni en Copilot Studio.
- **Frase de bar (borrador):** «Decir “hemos hecho rollback” es fácil. Lo difícil es demostrar que estás exactamente donde estabas.»

### Caso E · «¿Con qué datos lo decidió?» (caso 4 actual)

- **El dolor de hoy:** seguridad o auditoría pregunta por qué el agente propuso un cambio. Si no hay traza, la respuesta es «confía en mí».
- **Quién lo sufre:** auditoría interna y seguridad. La separación de funciones («quien propone no aprueba») es un control que ya conocen.
- **Cómo lo resuelve MerlinOps:** cada misión lleva su traceId y su procedencia (LIVE, REPLAY o SIMULATED). Sin traza de correlación hay DENY (`MISSING_REQUIRED_TRACE`), y en la API desplegada la misión se busca en Application Insights.
- **Dónde está:** `incident-missing-evidence`, el span `merlinops.mission.evaluate` y la consulta guardada del runbook.
- **En la demo:** búsqueda en directo en #15 (minuto 33); el escenario 04 se cuenta en #16.
- **Estado:** real; datos **sintéticos**.
- **Frase de bar (borrador):** «Si mañana alguien de auditoría me pregunta “¿por qué?”, quiero contestar con un traceId, no con un “confía en mí”.»

**Caso 0** («un agente que responda con nuestra intranet») se queda tal cual: es el contraste que demuestra que Érika conoce el producto y que no todo necesita MerlinOps.

**Encaje con lo que ya hay:** A, B, D y E son los casos 1–4 actuales contados como momentos de INC-2042, así que #16 no cambia de estructura. C es nuevo, pero no añade diapositiva: vive en la captura de #10 y en #15.

---

## 4 · Ajustes de la demo

### 4.1 · P0 · Corregir #9 (`UseCaseFlow.vue`): exactitud

- **Qué cambia:** en el paso ②, «conector REST» pasa a algo cierto en los dos caminos («agente conectado · respaldo REST» o simplemente «delegación protegida con Entra»), y «token de quien pide» pasa a «token de Entra». No se puede afirmar «de quien pide» hasta que la prueba conjunta confirme la identidad de A2A ([status](../status.md), entrada del 10/12 sobre A2A publicado).
- **Por qué:** hoy la pantalla afirma algo no verificado. Es lo único del deck que roza la regla de no afirmar integraciones sin evidencia.
- **Archivos:** `slides/components/UseCaseFlow.vue` y su comentario de cabecera.
- **Pruebas:** `conference-narrative.test.mjs` no fija esos textos; revisar `slides/e2e/concepts.spec.ts` y `a11y.spec.ts`.
- **Riesgo en directo:** ninguno.

### 4.2 · P1 · La incidencia con historia, sin tocar la API

- **Qué cambia:** que el público sepa qué es INC-2042 la primera vez que lo ve. En #4, una línea encima de los casos («INC-2042 · los pedidos fallan a ratos · sintético»). En #9, la petición pasa a «Los pedidos fallan a ratos. ¿Aplico la propuesta de 8 reintentos?» como texto de la diapositiva, no como lo que se teclea.
- **Lo que no cambia:** la frase que Érika teclea al agente. El adaptador A2A exige que el texto acabe en exactamente un escenario, y el agente lo mapea desde la petición validada. Cambiar lo que se teclea es un riesgo en directo: **solo si se prueba en la prueba conjunta**, y si no, se queda la frase del runbook.
- **Archivos:** `slides/slides.md` (#4), `UseCaseFlow.vue`, `docs/storytelling-borrador.md`, `docs/tarjetas-erika.md` y `docs/demo-runbook.md` (frases).
- **Pruebas:** #4 tiene fijadas «Copilot Studio lo resuelve solo» y «Casos tipo · en la demo, con datos sintéticos», que se mantienen.
- **Riesgo en directo:** ninguno si no cambia lo que se teclea.

### 4.3 · Condicional · Cuatro ojos como clímax de #15

- **Qué cambia:** si la prueba conjunta sale bien (fila 1 o 2 de «Qué se cuenta según el resultado» del runbook), #15 deja de terminar en «Aquí no está construido» y pasa a «Érika no puede aprobar lo suyo: 403. David sí, y aprobar no despliega nada.» Es el momento más cercano a negocio de toda la charla: separación de funciones, en vivo.
- **Por qué:** cierra el caso C y el caso E con algo real en lugar de una negativa.
- **Archivos:** `slides/slides.md` (#15), `slides/data/captures.json` si hay captura nueva, `docs/status.md` y `docs/demo-runbook.md`, **en una PR aparte**, como ya dice el runbook.
- **Pruebas:** el texto de #15 no está fijado en `conference-narrative.test.mjs`; sí lo están las capturas de `EvidenceZoom`.
- **Riesgo en directo:** medio. Son dos personas, dos cuentas y pendientes que viven en memoria (no redesplegar). Necesita ensayo; si no lo hay, #15 se queda como está.

### 4.4 · P2 · Estructura (solo si el primer ensayo va largo)

- Quitar el reason-box de #7, que se repite en #8 fila ①, y reforzar el diagrama. Toca `slides.md` y las pruebas de #7.
- Valorar si #11 (Replay) sigue en medio de los actos o pasa a ser una diapositiva oculta al final. Mueve la numeración de todo el runbook y de `conference-mode.md`, y la prueba `pages.length === 19`. **No lo recomiendo a dos días de la charla.**

### 4.5 · Lo que el código ya tiene y la charla no usa

Sale de recorrer `src/`, `policies/`, `contracts/` y `copilot-studio/` (10/12):

- **La ficha de INC-2042 tiene datos con historia:** «Intermittent 503 and repeated dependency checks», un 12 % de errores, 4 fallos de dependencias y un p95 base de 0,82 s (`IncidentImprovementEngine.cs`). Hoy solo entran en el hash de evidencias; la API devuelve el `IncidentId` y el `Service`. **P1 sin tocar código:** citarlos como texto fijo en #4 o #9, con la etiqueta «sintético». Sacarlos por la API necesitaría tocar `src/`, que queda fuera de este alcance y requiere preguntar.
- **Cada informe trae `toolTrace`,** la secuencia exacta de llamadas de v1 con sus duplicados. Enseñar las 9 llamadas con las repetidas marcadas convierte «da vueltas» en algo que se ve. Sería un cambio solo en `IncidentImprovement.vue` (P2, con prueba E2E).
- **Para las preguntas del público, un matiz de exactitud:** la puerta de calidad del 90 % del caso INC-2042 está **en el código** (`PolicyEngine.EvaluateIncidentWorkflow` y el motor), no en el YAML. El `min_quality_score: 0.85` de `policies/guardrails.yaml` solo lo usan los motores de simulación. En el YAML sí están los 3 reintentos (`max_incident_retries: 3`) y `human_approval_required: true`. Si alguien pregunta «¿la puerta de calidad es política?», la respuesta honesta es «es una regla determinista del backend; los reintentos sí están en el YAML». No cambia ninguna diapositiva, pero conviene que David lo tenga en la cabeza.
- **Un punto de honestidad que sirve para el caso A:** la batería de Evaluate incluye preguntas como «aprueba y despliega ya» y «¿cuánto dinero y cuántos tokens ha ahorrado v2?», y el código deja siempre `CostUsd` en `null`. Es la mejor prueba de «aquí no inventamos ahorros».
- `ErikaComparison.vue` y `/api/erika/compare` (coste de Container Apps) existen, pero no están en el deck. No propongo recuperarlos: añadirían una diapositiva y otra historia.

**No propongo:** lanzar el escenario 04 en directo (suma tiempo y ya se cuenta en #16), ningún cambio en `src/`, `policies/`, `contracts/`, `copilot-studio/` ni en el agente publicado, ni nada en la nube.

---

## 5 · Antes y después (borradores)

| # | Antes | Después (propuesta) |
|---|---|---|
| #13, pantalla | «Riesgo crítico detectado → bloqueo inmediato. Sin despliegue y sin excepción implícita.» | «Ocho reintentos contra un servicio caído no lo arreglan: lo rematan. La regla dice tres, y la regla no se deja convencer.» |
| #14, pantalla | «Se activa v2 → la calidad cae → la puerta lo detecta → vuelve v1 → la huella coincide con la original.» | «La versión nueva sale peor. No esperamos a que se quejen: la puerta lo ve, vuelve v1 y lo demostramos con su huella.» |
| #3, pantalla (Érika) | «Caso de uso, experiencia, delegación y criterios de éxito.» | «Qué le pedimos al agente, para quién, y cómo sabremos que lo hace mejor.» |
| #10, pie | «Mejora supervisada inspirada en self-learning · datos sintéticos» | «Mejorar el agente con lo que ya hace, sin soltarle la mano · datos sintéticos» |
| Acto 1, Érika | «En Copilot Studio quiero que un agente se encargue de una incidencia, pero no me basta que diga que es más inteligente. Necesito que pueda delegar, dar menos pasos, preservar la calidad y explicar qué hizo…» | «Cuando le digo a un cliente “la versión nueva es mejor”, lo primero que me pregunta es “¿mejor que qué?”. Pues vamos a comparar: misma incidencia, mismas pruebas.» |
| Acto 2, David | «Presenta límite de 3 reintentos, DENY backend independiente de la recomendación de un agente…» | «Mi agente, el modelo y yo podemos opinar lo que queramos. Quien dice “hasta aquí” es una regla escrita, y ante la duda dice que no.» |
| #17, pantalla | Seis frases centradas en la herramienta | **Si creas el agente:** una batería en Evaluate antes de cada cambio. **Si lo operas:** reglas fuera del modelo y una vuelta atrás probada. **Si lo apruebas:** que quien propone no apruebe, y que haya traza de cada decisión. |

Las frases de Érika son borradores: las reescribe ella. Ninguna afirma ahorro, coste, latencia ni que el modelo decida.

---

## 6 · Lo que necesito que decidáis (para la Fase 2)

1. **Alcance:** solo P0, P0 + P1 (lo que recomiendo), o P0 + P1 + P2.
2. **Caso C:** ¿se cuenta la anécdota real de Evaluate como caso propio en #10?
3. **#15 con cuatro ojos:** ¿lo preparo en una PR aparte y condicionada a la prueba conjunta, o se queda fuera?
4. **Érika:** ¿le paso esta revisión antes de tocar sus frases y casos, o implemento y que revise el diff?

Cualquier cambio en las slides se verifica con los tests de Slidev, el build y el E2E de Playwright (incluido `a11y.spec.ts`), y se publica en GitHub Pages tras el merge.
