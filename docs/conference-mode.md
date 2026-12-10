# Conference Mode — NetCoreConf Barcelona 2026

**Versión:** 7 diciembre de 2026, actualizada el 9 de diciembre (Copilot Studio conectado) · **Título confirmado:** «El aprendiz de agente: magia, telemetría y gobernanza bajo control 🪄» · **Duración:** 45 minutos · **Ponentes:** Érika Cepeda (Microsoft MVP · M365 Copilot Specialist) y David Oliva (Microsoft MVP · Microsoft Specialist).

> Contrato de narrativa, criterios de aceptación y estado verificable. No es evidencia de una integración FULL LIVE. Para ejecutar el ensayo, usar [el runbook](demo-runbook.md).

## Perfil público de Érika y ajuste de papeles

- [Perfil profesional Sessionize](https://sessionize.com/erikacepeda): Microsoft MVP en M365 Copilot, estrategia y casos de uso empresariales con Copilot, agentes e IA.
- [Publicación LinkedIn: usar → delegar → construir → automatizar → gobernar](https://es.linkedin.com/posts/erikacepeda_microsoft365copilot-copilotstudio-aiagents-activity-7514195627464036352-PK2H).
- [Publicación sobre agentes, gobernanza y protección de datos](https://es.linkedin.com/posts/erikacepeda_microsoftcopilotstudio-aiagents-aigovernance-activity-7525575031502962688-il3E).
- [LinkedIn](https://es.linkedin.com/in/erikacepeda/). Las fuentes públicas **no** permiten afirmar una lista completa de aptitudes avaladas ni experiencia directa en este código.

**Érika es experta en Copilot Studio, no principiante en su especialidad.** Interpreta a «la aprendiz» de la *ingeniería interna* de MerlinOps: plantea el caso de uso y la experiencia Copilot, define qué se debe delegar, qué evidencia funcional es útil, cómo evitar filtraciones y cuándo una mejora es aceptable para una empresa.

**Érika ejecuta la demo en Slidev**: propone cada mejora y la lanza; en los actos 1 y 3 pulsa ▶ en el panel #12 y, desde el 9/12, en el acto 2 se la pide al agente de Copilot Studio con su propia conexión (respaldo: ▶ en #12). Nunca aprueba su propia propuesta. Son clics en la presentación: no tiene que memorizar ni ejecutar comandos de Terraform, .NET o SDK.

**David interpreta a Merlín**: prepara el entorno (API y preflight), lee la evidencia, explica .NET 10/MAF, los cuatro Guardianes, la instrumentación, los Quality Gates, la política y el rollback, revela el `DENY` y toma el control solo para pasar a Replay. La conversación escénica es entre dos especialistas complementarios, no «maestro técnico frente a novata».

## Las diez decisiones más recientes del propietario

| # | Opción | Consecuencia |
|---|---|---|
| 1 | **A** | Mantener el título con «magia, telemetría y gobernanza». |
| 2 | **A** | Un agente mejora **su workflow de incidencias** y aporta pruebas. |
| 3 | **B** | Público prioritario: M365, Power Platform, Copilot Studio. .NET como motor, no como tutorial de código. |
| 4 | **C** | Ambición: generar/modificar workflow **autónomamente**. **Aún no implementado**; el v2 local actual está predefinido. |
| 5 | **B** | Si falla cloud, mostrar Copilot Studio real **por separado** (solo si fue validado) y ejecutar MAF local. |
| 6 | **A** | Érika inicia la incidencia desde Copilot Studio únicamente con un agente probado; no fingir delegación a MAF. |
| 7 | **A** | Tres actos: v1/v2, DENY, rollback local. |
| 8 | **C** | Mostrar métricas de Foundry solo con inferencia auténtica y medida; en local, tokens y coste no disponibles. |
| 9 | **B → revisada** | **Revisada por el propietario el 9/12/2026:** Érika propone y ejecuta cada acto en Slidev; David (Merlín) prepara el entorno, lee la evidencia y revela el `DENY`. La opción B original («David opera la demo») queda sustituida. |
| 10 | **C** | FULL LIVE Copilot → MAF → Foundry es prioridad, pero requiere pruebas reales y revisión específica de identidad/costes. |

**Estado de las decisiones 5, 6 y 10 a 9/12/2026:** la delegación ya existe por la vía REST. El agente publicado «MerlinOps Aprendiz (Upgraded)» envía `INC-2042` a la API de MerlinOps desplegada, que la evalúa con MAF y datos sintéticos. Desde las 18:39 (hora de Barcelona) un modelo de Foundry (`gpt-5-mini`) explica cada decisión sin poder cambiarla. Está verificada con la conexión de David desde el panel de prueba, Microsoft 365 Copilot y Teams; falta la conexión de Érika ([conexión](../copilot-studio/live-connection.md), [Foundry en la API desplegada](live-hosting.md#foundry-enabled-in-the-hosted-app-2026-12-09)). Por eso se añade el nivel **A parcial** a la tabla de abajo. FULL LIVE (decisión 10) sigue pendiente: no hay eventos en directo ni medición de coste.

Estas decisiones del **escenario** son posteriores a las diez decisiones de arquitectura del 21/11. **No autorizan** inferencias de pago, cambios en agentes Power Platform, altas Azure, endpoints públicos ni aprobación automatizada.

## Un solo hilo: INC-2042, misma evidencia

La incidencia de ejemplo en `order-processing` es **sintética**. El objetivo es resolverla mejor, con la misma evidencia y sin disminuir calidad o gobernanza.

| Momento | Pregunta de Érika (negocio + Copilot) | Caso que Érika lanza en Slidev | Evidencia actual (la lee David) |
|---|---|---|---|
| Acto 1 — ¿ha mejorado? | «Quiero menos pasos, la misma calidad y una justificación comprensible». | En Slidev #12: `incident-improvement`. | 9→4 llamadas **locales** (55,6 % de ese fixture), duraciones observadas localmente, 4/4 Guardianes, hashes y estado de revisión. **No autogeneración real**. |
| Acto 2 — ¿se puede permitir? | «¿Qué sucede si propongo 8 reintentos, aunque la política admite 3?». | En #12: `incident-policy-block`. | `DENY` backend independiente de cualquier LLM; sin aprobaciones ni despliegues. |
| Acto 3 — ¿y si falla? | «¿Cómo protegemos a los usuarios si v2 se degrada?». | En #12: `incident-regression`. | Regresión sintética, restauración real del **manifiesto local** v2→v1 con SHA-256. No rollback Azure. |

**En modo A parcial**, solo el acto 2 empieza en el agente de Copilot Studio de Érika: envía los ocho reintentos y lee `DENY` → `BLOCKED`, con su propia conexión. La misión `PASS` → `AWAITING_HUMAN_REVIEW` del acto 1 se enseña como captura en #15. Las misiones del agente se evalúan en la API desplegada y las de #12 en la API local: son ejecuciones distintas del mismo motor y así se dice. Los actos 1 y 3 se hacen en #12. Si el agente falla, el acto 2 también se hace en #12.

El cuarto escenario `incident-missing-evidence` es una **reserva** para preguntas, no un cuarto acto. Slidev #11 es el **Replay** de emergencia; no alternar #11/#12 constantemente durante la historia.

## El criterio para decir LIVE

| Nivel | Qué se puede mostrar | Qué se debe declarar |
|---|---|---|
| **A — FULL LIVE objetivo (NO CONECTADO actualmente)** | Copilot Studio delegado a MAF autenticado, inferencia real Foundry, eventos emitidos durante la ejecución, tokens/latencia/costes medidos, revisión humana backend. | Solo «LIVE» cuando hayan pasado E2E, gates de identidad, presupuestos autorizados, trazabilidad, pruebas negativas, caída de red y fallback. |
| **A parcial — Copilot Studio y Foundry conectados, sin eventos en directo (verificado el 9/12 con la conexión de David desde el panel de prueba, Microsoft 365 Copilot y Teams; pendiente con la de Érika)** | En el acto 2, el agente de Érika envía la incidencia a la API de MerlinOps desplegada, autenticado con Entra y su identidad, y lee la decisión técnica, el resultado y el estado de aprobación. Evaluación MAF con datos sintéticos; un modelo de Foundry (`gpt-5-mini`) explica la decisión ya tomada. | «LIVE · Datos sintéticos». La explicación se presenta como «generada por el modelo» y no decide nada. Sin métricas de coste. Un `PASS` queda pendiente de revisión humana. Si ese día el modelo no responde, la decisión llega igual, sin explicación. Solo si la conexión de Érika funcionó ese día. |
| **B — Copilot Studio real + MAF local, no conectados** | Una conversación real con agente existente y luego motor local de MAF en otra aplicación. | «Son dos experiencias independientes; la delegación entre ellas aún no funciona». |
| **C — MAF local con datos sintéticos** | Workflow MAF de Guardianes deterministas, comparación de versiones predefinidas, política y reversión de archivo local. | «REAL LOCAL · SIMULATED». Los datos de negocio son ficticios; no modelos Foundry. |
| **D — Replay offline** | Datos `slides/data/replay.json` versionados sin ejecutar API. | «REPLAY · SYNTHETIC». No confundir eventos reproducidos con SSE genuino durante una ejecución. |

**Para hacer real la selección 4C:** el agente debe proponer un **diff de configuración versionado**, limitado por esquema y allowlist, nunca código arbitrario o Terraform; un entorno local aislado ejecuta pruebas idénticas v1/v2, Quality Gates y policy fail-closed; se muestra evidencia/proveniencia; la promoción de v2 exige consentimiento humano autentificado e inmutable. Si falta un gate, **no presentar autorreprogramación real**. Una aprobación humana tampoco da permiso para modificar Azure.

**Foundry 8C:** nunca dar por reales costes, tokens ni ahorros a partir de números simulados o de un endpoint de preflight que solo valida forma/configuración.

## Cronograma escénico

Revisado el 9/12/2026 para seguir el ciclo de gobernanza de la sinopsis ([diseño](superpowers/specs/2026-12-09-talk-synopsis-alignment-design.md)).

| Min | Escena | Érika | David |
|---|---|---|---|
| 0–3 | #1, #2, #3 | Se presenta; propone, no aprueba | Personajes, metáfora de Merlín |
| 3–8 | #4–#5, el problema | Sus casos de menos a más; las tres preguntas que comparten | Pregunta qué falta en cada caso |
| 8–13 | #6–#9, la solución | Qué pediría al agente, delegación, datos y confianza; el recorrido desde Teams | Guardianes, MAF, arquitectura, «el modelo explica, la política decide» |
| 13–15 | #10 | El ciclo; captura real de Evaluate | Captura real de Application Insights |
| 15–22 | #12, acto 1 | Expone criterios de éxito y ejecuta v1/v2 | Lee qué ha mejorado; distingue medición local de coste cloud |
| 22–28 | Agente (modo A parcial) + #13, acto 2 | Pide ocho reintentos al agente con su conexión y luego el resultado | Anota el `traceId` (la telemetría tarda unos cinco minutos) y revela el DENY |
| 28–33 | #12 + #14, acto 3 | Pide recuperación ante degradación y lanza el rollback | Comprueba la restauración local y el SHA-256 |
| 33–38 | #15 | ¿Quién aprueba? Valor para la organización | Busca en Application Insights la misión del acto 2; aprobación contada tal cual (construida y publicada, sin probar con dos cuentas; no se escenifica), puerta de publicación (último guardado y última publicación) |
| 38–40 | #16 | Recuerda cada caso del principio | Lee el resultado de cada caso y lo que no ocurre |
| 40–45 | #17, #18 y #19 | Qué hacer el lunes; cierra con «usar → delegar → construir → automatizar → gobernar» | Reitera «PASS técnico ≠ aprobación»; demos y QR al repo; QR de valoración |

## Checkpoints antes del sábado 12 de diciembre

- [ ] **7 dic.** David actualiza el clon, ejecuta `tools/conference-preflight.ps1` (sin cloud) y revisa recursos. Érika aprueba sus textos y estilo.
- [ ] **8 dic.** Ejecutar los tres escenarios con `-ExerciseLocal`, probar proyección, QR, 3D estático y salida PDF/HTML alternativa.
- [ ] **9 dic.** Érika prueba su entorno Copilot Studio **existente**. **Hecho por David el 9/12** (con confirmación para cada cambio): agente conectado a la API y publicado para los ponentes. **Falta:** que Érika cree su propia conexión al conector la primera vez que usa el agente (es un inicio de sesión suyo, no un cambio de configuración de David) y lo pruebe desde su canal para poder elegir el modo A parcial. Elegir A/B/C/D según evidencias; si se necesita configurar cloud, pedir autorización específica aparte.
- [ ] **10 dic.** Ensayo completo de 45 minutos con cronómetro; clasificar bloqueos P0. Corregir texto, tiempos y contrastes.
- [ ] **11 dic.** Segundo ensayo con red desconectada, reset y backup offline, sonido/HDMI, roles y fallback. Conservar acta de resultados.
- [ ] **12 dic.** Preflight de portátil y salida a escenario según nivel demostrado, sin cambios cloud improvisados. En modo A parcial, Érika hace una misión de prueba con su cuenta antes de salir.
- [ ] **Después de la charla.** Volver la API desplegada a escalado a cero (`minReplicas = 0`) y decidir qué recursos de la demo se eliminan.

**Puertas de salida:** calidad y seguridad de los tres escenarios, permisos de uso de assets del organizador, accesibilidad evaluada en navegador (el baseline documental no basta), vista 16:9, consentimiento para cualquier dato real y pruebas **del último commit**. El anfitrión no debe exponer tokens, rutas privadas, tenants ni API localhost a Internet.

## Sinopsis publicada en Sessionize

Comprobada el 9/12/2026 en la ficha de ponente: título «El aprendiz de agente: magia, telemetría y gobernanza bajo control 🪄», formato sesión, nivel **Intermedio**, aceptada. En resumen, la sinopsis promete:

1. Convertir ejecuciones reales en mejoras medibles, inspirándose en las novedades de self-learning de Copilot Studio y con la gobernanza dentro del proceso.
2. Una demo con Copilot Studio y Azure Application Insights: investigar el comportamiento del agente, detectar pasos repetitivos y comparar versiones por calidad, latencia y consumo.
3. Criterio para decidir cuándo dejar razonar al agente y cuándo convertir una secuencia en workflow.
4. Supervisión humana, permisos, trazabilidad y versionado: evaluar una mejora, aprobar su publicación y volver atrás cuando falla.

Cómo lo cubre la charla: punto 1 como «mejora supervisada inspirada en self-learning» (no se afirma self-learning nativo); punto 2 con capturas reales de Evaluate y Application Insights en #10 y el acto 2 en directo desde el agente; punto 3 en #7; punto 4 con DENY, rollback local y la aprobación contada tal cual en #15.
