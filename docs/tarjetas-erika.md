# Tarjetas de Érika · tres frases por acto

**Todo es borrador.** Érika lo reescribe con sus palabras; estas frases solo ordenan lo que ya está en el [runbook](demo-runbook.md). Cada tarjeta responde a tres preguntas: qué quiero conseguir, qué hago y qué significa el resultado. No hace falta memorizar el runbook.

Una regla para todas: puede cambiar cualquier frase siempre que no afirme nada que no esté demostrado (ahorros reales, cifras de Foundry, que el modelo decide o que un PASS aprueba algo). Lo que está verificado y lo que no está en [`status.md`](status.md).

## Antes de la charla: los casos de #4

Validar o sustituir los cinco casos tipo de #4 por ejemplos suyos ([borrador de los casos](storytelling-borrador.md)). Si cambia alguno, cambia también su fila en #16.

## #10 · El ciclo y Evaluate

- **Quiero:** enseñar lo que ya da Copilot Studio antes de publicar una versión nueva de las instrucciones.
- **Hago:** presento los tres actos y amplío la captura de Evaluate: la misma batería con las instrucciones publicadas y con las nuevas.
- **Significa:** el número empata, 4 de 5; la diferencia está en los casos, y el evaluador también se diseña.
- **Frase de bar (borrador, caso C):** «El número empataba. Lo que no empataba es que una de las dos versiones enviaba misiones sin que nadie se lo pidiera».

## Acto 1 · Menos vueltas (#12)

- **Quiero:** saber si la versión nueva del workflow es mejor de verdad, no solo más corta. (Borrador: «Cuando le digo a un cliente “la versión nueva es mejor”, lo primero que me pregunta es “¿mejor que qué?”. Pues vamos a comparar: misma incidencia, mismas pruebas».)
- **Hago:** elijo «01 · Optimización supervisada» y pulso ▶ Ejecutar v1 vs v2.
- **Significa:** cuatro llamadas en lugar de nueve en este caso de prueba, con la misma calidad. Es un PASS, y un PASS no es una aprobación.

## Acto 2 · Hasta aquí (agente en Teams, o #12)

- **Quiero:** comprobar quién pone el límite cuando propongo algo que parece bueno y no lo es.
- **Hago:** pido a mi agente que evalúe la propuesta de los ocho reintentos para INC-2042 y que me dé el traceId. Si falla, elijo «02 · Merlín bloquea un riesgo» en #12 y pulso ▶.
- **Significa:** el DENY lo decide una regla del backend, no mi agente ni el modelo. Nadie aprueba y nada se despliega.

## Acto 3 · Vuelta a terreno seguro (#12)

- **Quiero:** ver qué pasa cuando una mejora sale mal.
- **Hago:** elijo «03 · Regresión y rollback local» y pulso ▶.
- **Significa:** la calidad cae, vuelve v1 y la huella coincide con la original. Es una restauración local, no en Azure.

## #15 · Vuelta al ciclo

- **Quiero:** que quede claro quién aprueba lo que yo propongo.
- **Hago:** pregunto «¿Y si cumple las reglas, quién la aprueba? Porque yo no puedo aprobar la mía».
- **Significa:** un PASS deja la misión esperando a una persona. La decisión de aprobar no es técnica.

## Cierre (#17)

- **Quiero:** que el público se lleve un camino, no una herramienta.
- **Hago:** resumo usar, delegar, construir, automatizar y gobernar, y paso la palabra a Merlín.
- **Significa:** hoy hemos visto los dos últimos pasos, los que convierten una demo en algo que una empresa puede adoptar.
