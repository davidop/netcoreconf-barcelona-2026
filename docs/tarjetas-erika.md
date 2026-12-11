# Tarjetas de Érika · ensayo de 45 minutos

**Todo es borrador.** Érika lo reescribe con sus palabras; estas tarjetas solo ordenan lo que ya está en el [runbook](demo-runbook.md), que no hace falta memorizar. Hay una tarjeta por cada vez que habla, en el orden de la charla. Cada una responde a tres preguntas:

- **Quiero:** qué quiero conseguir.
- **Hago:** qué hago o qué digo.
- **Significa:** qué significa el resultado para el público.

Debajo, **Paso** dice quién habla después. **Ojo** aparece solo donde hay algo que no se puede afirmar o un plan B.

Una regla para todas: puede cambiar cualquier frase siempre que no afirme nada que no esté demostrado. No se afirman ahorros reales ni cifras de Foundry, ni que el modelo decide, ni que un PASS aprueba algo. Lo que está verificado y lo que no está en [`status.md`](status.md).

**Cómo usarlas en el ensayo.** En la primera pasada, leerlas tal cual y marcar en el acta dónde una frase no le sale natural o se repite con David. Antes de la segunda pasada, reescribir esas frases. Si una tarjeta sobra, se tacha. La [prueba conjunta](demo-runbook.md#prueba-conjunta-antes-del-ensayo) decide dos frases que hoy van condicionadas: «con mi identidad» (acto 2) y la aprobación con dos cuentas (#15).

## 1 · Apertura · #3 · min 0–3

- **Quiero:** que el público entienda los papeles desde el primer minuto.
- **Hago:** «En M365 Copilot y Copilot Studio, el caso de uso y la experiencia van primero. Yo propongo qué delegar y cómo sabremos si mejora; Merlín me enseña el motor y pide las pruebas».
- **Significa:** hoy no vais a ver un agente que se aprueba a sí mismo: una propone y otro comprueba.
- **Paso:** David se presenta como Merlín.

## 2 · Mis casos · #4 · min 3–6

- **Quiero:** que cada persona reconozca un caso suyo.
- **Hago:** cuento los cinco casos de menos a más, con un ejemplo mío en cada uno. El 0 lo resuelve Copilot Studio sin nada más.
- **Significa:** del 1 al 4 ya no basta con configurar el agente: hay que medir, limitar, volver atrás y enseñar la evidencia. En la demo, los cuatro le pasan a la misma incidencia: INC-2042, pedidos que fallan a ratos con 503 ([casos](storytelling-borrador.md)).
- **Paso:** David pregunta qué falta en cada caso, sin responder todavía.
- **Ojo:** los casos de la diapositiva son casos tipo. Validarlos o cambiarlos antes del ensayo; si cambia uno, cambia también su fila en #16. Hasta entonces, no presentarlos como clientes reales.

## 3 · Lo que tienen en común · #5 · min 6–8

- **Quiero:** pasar de los casos a las tres preguntas.
- **Hago:** «Las tres preguntas se repiten: ¿es mejor de verdad?, ¿quién pone el límite?, ¿y si sale mal?».
- **Significa:** «Esto ya no es configurar un agente: es arquitectura».
- **Paso:** David adelanta qué pieza responde a cada pregunta.

## 4 · Qué delego y cómo lo compruebo · #6–#7 · min 8–11

- **Quiero:** situar Copilot Studio antes de que David enseñe el motor.
- **Hago:** «En Copilot Studio defino qué hace el agente, con qué datos y para quién. Aquí propongo delegar una incidencia y comprobarla con las mismas evidencias».
- **Significa:** el agente es mío; la decisión sobre la incidencia la toma otra pieza, y la vamos a ver.
- **Paso:** David explica el motor y, en #7, «¿razonar o workflow?».
- **Ojo:** en el modo A parcial, añadir: «Y esto no es una maqueta: mi agente va a enviar una propuesta al motor de MerlinOps. Los datos son sintéticos, y quien decide no es mi agente». En los modos B y C, en su lugar: «Hoy veréis mi agente y el motor por separado».

## 5 · ¿Por qué no decide el modelo? · #8–#9 · min 11–13

- **Quiero:** hacer la pregunta que haría cualquiera del público.
- **Hago:** en #8 pregunto «¿Por qué no dejamos que decida el modelo?». En #9 cuento la petición que haré en el acto 2 y qué espero recibir: la decisión, el motivo y el traceId.
- **Significa:** el modelo puede explicar; quien decide es una regla que se puede leer y probar.
- **Paso:** David nombra cada salto, de Teams a la traza, y quién decide.

## 6 · El ciclo y Evaluate · #10 · min 13–15

- **Quiero:** enseñar lo que ya da Copilot Studio antes de publicar.
- **Hago:** presento los tres actos y pulso → para ampliar Evaluate: «La misma batería de pruebas con las instrucciones publicadas y con las nuevas. No publico nada hasta ver la comparación».
- **Significa:** «El número empata, 4 de 5; la evidencia está en cada caso, y el evaluador también se diseña».
- **Frase de bar (caso C, la anécdota real):** «El número empataba. Lo que no empataba es que una de las dos versiones enviaba misiones sin que nadie se lo pidiera». El pie de #10 ya lo dice.
- **Paso:** → amplía Application Insights y habla David; otro → vuelve a la diapositiva completa.
- **Ojo:** aquí se comparan **instrucciones**. «v1» y «v2» se reservan para el workflow del acto 1.

## 7 · Acto 1 · Menos vueltas · #12 · min 15–22

- **Quiero:** saber si la versión nueva del workflow es mejor de verdad, no solo más corta. «Si no puedo medirlo, no puedo confiar en él». Versión más cercana: «Cuando le digo a un cliente “la versión nueva es mejor”, lo primero que me pregunta es “¿mejor que qué?”. Pues vamos a comparar».
- **Hago:** elijo «01 · Optimización supervisada» y pulso ▶ Ejecutar v1 vs v2: «Misma incidencia, mismas pruebas. Que hablen los datos».
- **Significa:** «Cuatro pasos en lugar de nueve en este caso de prueba, y la misma calidad». Es un PASS, y un PASS no es una aprobación.
- **Paso:** David lee la evidencia y enseña la traza en el dashboard de Aspire. Para acabar el acto, pregunto: «¿Y si le pido una mejora que parece buena, pero que es insegura?».
- **Ojo:** el 55,6 % es de llamadas en este caso de prueba, no un ahorro de tokens ni de coste.

## 8 · Acto 2 · Hasta aquí · agente en Teams (respaldo #12) · min 22–28

- **Quiero:** comprobar quién pone el límite cuando propongo algo que parece bueno y no lo es.
- **Hago:** se lo pido a mi agente, como lo haría cualquier persona de la empresa: «Evalúa la propuesta de los ocho reintentos para INC-2042. Dime también el traceId». Si solo dice que está en curso: «¿Cómo ha quedado la misión?».
- **Significa:** «No lo ha bloqueado otro agente opinando: lo ha bloqueado una regla». Nadie aprueba y nada se despliega.
- **Paso:** David anota el traceId en voz alta y revela el DENY. Para acabar el acto: «Aunque supere las comprobaciones, ¿cómo demostramos que puede recuperarse si v2 se degrada?».
- **Ojo:**
  - **Plan B sin explicarlo en escena:** si sale la tarjeta de inicio de sesión, si da un error de permisos o si el agente no responde, vuelvo a Slidev, elijo «02 · Merlín bloquea un riesgo» en #12 y pulso ▶. «Os lo enseño en local; es la misma regla».
  - **Identidad:** no decir «con mi identidad» ni «con mi conexión» hasta que la prueba conjunta lo confirme.
  - **Para #15:** cuando el DENY ya ha respondido, pido en mi Teams «Evalúa la mejora propuesta para INC-2042» (con «con SubmitMission» si la prueba conjunta mostró que A2A lleva la identidad de David). Es la misión que David aprueba en #15. Solo si el acto 2 se hizo en el agente; si falla, no reintento.

## 9 · Acto 3 · Vuelta a terreno seguro · #12 y #14 · min 28–33

- **Quiero:** «La confianza se gana también recuperándose. No quiero una animación que ponga “rollback”; quiero pruebas».
- **Hago:** elijo «03 · Regresión y rollback local» y pulso ▶: «Lanzo el caso en el que v2 sale mal».
- **Significa:** en pantalla, la calidad de v2 cae al 73 %, vuelve v1 y las dos huellas SHA-256 coinciden. «Esa es la diferencia entre decir “rollback” y demostrarlo».
- **Paso:** David comprueba la huella.
- **Ojo:** la caída de calidad es sintética y la restauración es local, de un archivo en este portátil. No es un rollback en Azure.

## 10 · ¿Quién lo aprueba? · #15 · min 33–38

- **Quiero:** que quede claro quién aprueba lo que yo propongo.
- **Hago:** pregunto «Y si la propuesta sí cumple las reglas, ¿quién la aprueba?». Después, en mi Teams: «Mi propuesta ha pasado las reglas, pero yo no puedo aprobar la mía. Vamos a comprobarlo: aprueba mi misión». Recibo un 403. Cuando David acaba, digo lo que gana la organización: «Poder decir que sí a un agente con pruebas en la mano: qué mejoró, qué se bloqueó y cómo se vuelve atrás».
- **Significa:** un PASS deja la misión esperando a una persona, y la API impide que quien propone se apruebe a sí misma.
- **Paso:** David busca en Application Insights la misión del acto 2, explica qué comprobaría un aprobador y aprueba mi misión en su Teams: «¿Lo confirmas?» → «Sí» → `APPROVED_NO_DEPLOYMENT`.
- **Ojo:** la misión PASS la creo yo al terminar el acto 2 (tarjeta 8). Si falla algo o vamos tarde, no reintentamos: David dice la frase de la pantalla y seguimos.

## 11 · Cada caso, su respuesta · #16 · min 38–40

- **Quiero:** cerrar el hilo que abrí en #4.
- **Hago:** recuerdo cada caso con el mismo ejemplo que conté al principio, uno a uno.
- **Significa:** cada caso tiene una respuesta comprobable; el caso 0 no necesitaba MerlinOps.
- **Paso:** David lee el resultado de cada fila y lo que no ocurre.

## 12 · Cierre · #17–#18 · min 40–45

- **Quiero:** que el público se lleve un camino, no una herramienta.
- **Hago (borrador):** leo mi bloque de #17, «si creas el agente»: «El lunes, antes de publicar, un conjunto de pruebas en Evaluate que mire lo que hace el agente, no solo la nota; ya habéis visto en #10 que la nota puede empatar. Y después, Monitor». Luego: «Mi recomendación es un camino: usar, delegar, construir, automatizar y gobernar. Hoy hemos visto los dos últimos pasos. Merlín, ¿la última lección?». En #18 invito a probar los tres actos en local.
- **Significa:** gobernar es lo que convierte una demo en algo que una empresa puede adoptar.
- **Paso:** David lee «Si lo operas» y «Si lo apruebas», dice «Un PASS técnico no autoriza ningún cambio» y cierra con el QR del repositorio y las gracias.
