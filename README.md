# Campo de Golf Valdeencinas

Práctica de Sistemas Interactivos (Máster, UPM), curso 2026-27. Grupo 1.

Es un pitch & putt pequeño con dos hoyos, una casa club y un bar de madera entre los dos hoyos. Se recorre en primera persona y lo que más se hace es **golpear**: la bola, pero también los refrescos, las puertas y los interruptores responden a la misma idea de "apuntar y actuar".

- **Jugar en el navegador:** https://mdiaz-ai.github.io/campo-golf-valdeencinas/
- **Repositorio:** https://github.com/Mdiaz-ai/campo-golf-valdeencinas
- **Plano (PDF):** `Assets/Docs/plano_campo_golf.pdf`

## Autores

| Nombre | Qué ha hecho sobre todo |
|---|---|
| Miguel Díaz | Diseño del espacio, plano, golf (bola, hoyos, marcador) |
| Juan Esteban de la Iglesia | *(por completar)* |
| Germán Ruiz Cabello | *(por completar)* |

## Versión de Unity

- Unity **6000.6.3f1**, Built-in Render Pipeline.
- Input System 1.20.0 (las acciones se crean por código en `GameInput.cs`).
- uGUI 2.6.0 para el HUD.
- Plataforma de entrega: **WebGL**, publicada en GitHub Pages (compresión Gzip con *decompression fallback* para que funcione aunque el servidor no mande la cabecera).

## El espacio

| | |
|---|---|
| Superficie vallada | 88 × 66 m ≈ **5.800 m²** (dentro del límite de 500–6.000 m²) |
| Escala | 1 unidad = 1 m, módulo de construcción de 2 × 2 m |
| Hoyo 1 «El Encinar» | par 3, ~35 m, green elevado con bunker a la derecha |
| Hoyo 2 «La Fuente» | par 3, ~43 m, se juega por encima del lago (o por el puente) |
| Casa club | 20 × 12 m: recepción, tienda, secretaría, vestuarios y bar «Hoyo 19» |
| La Cabaña | 8 × 6 m, bar de madera con terraza entre los dos hoyos |
| Extra | putting green de prácticas con tres banderas y cesta de bolas |

Recorrerlo andando de punta a punta lleva unos 2-3 minutos; jugar los dos hoyos, entre 5 y 8.

Para diseñarlo seguimos lo que vimos en clase de diseño de niveles:

- **Llegada:** se entra por el arco de la entrada y lo primero que se ve es la casa club con el mástil, que hace de hito.
- **Hub:** la casa club. Desde la terraza (espacio de *prospect*) se ve todo el campo y el chorro de la fuente.
- **Hitos:** el chorro de la fuente del lago y el mástil del club se ven desde casi cualquier punto, así que es difícil perderse.
- **Atajo (punto de Steiner):** el puente de madera cruza el lago y une el tee del hoyo 2 con la zona del green sin rodear.
- **Bordes:** valla perimetral y un talud de tierra; fuera no hay nada que hacer y el jugador lo nota.
- **Pasillos de vista:** al colocar los árboles dejamos libres la línea terraza → fuente y cabaña → tee del hoyo 2.

El plano completo (zonificación, recorridos, puntos de interacción y lista de prefabs) está en el PDF. Las plantas de los dos edificios están en `Assets/Docs/planta_casa_club.svg` y `planta_cabana.svg`.

## Locomoción y por qué

Primera persona con `CharacterController`, andar con WASD/flechas y ratón para mirar. La elegimos porque:

- Un campo de golf se entiende "estando" en él: las distancias al green y la altura de los taludes se notan mejor a la altura de los ojos.
- Es lo más cómodo en pantalla: nada de cámara que gire sola ni movimientos que no controle el jugador.

Detalles que hemos cuidado para que se sienta bien (apuntes de *game feel* de clase):

- **Aceleración y frenada cortas** (envolvente tipo ADSR: 0,15 s para arrancar y 0,1 s para parar). No es instantáneo, pero tampoco "patina".
- **Coyote time y jump buffer** de 0,12 s: si saltas un pelín tarde al borde de un escalón, salta igual.
- Control en el aire reducido (35 %).
- Sensibilidad del ratón ajustable en el menú de pausa y **sacudida de cámara desactivable** (por si a alguien le marea).
- **Viaje rápido** con las teclas 1-7 para no tener que cruzar el campo andando cada vez. Es un corte limpio a otro punto, sin animación de cámara, que es lo que menos marea.
- La tecla B te lleva junto a tu bola.

## Verbo principal: GOLPEAR

Todo gira alrededor de golpear la bola y el contexto cambia el golpe:

| Dónde está la bola | Palo | Qué pasa |
|---|---|---|
| Tee | Hierro 9 | sale alta y larga |
| Calle / camino | hierro corto | vuelo medio |
| Rough | wedge | sale más corta, rueda poco |
| Bunker | sand wedge | sale muy alta, apenas rueda |
| Antegreen / green | putter | rueda por el suelo |

Se mantiene el clic izquierdo para cargar la barra de potencia (sube y baja como en los juegos de golf de siempre) y al soltar se golpea hacia donde miras.

Lo que devuelve el juego al golpear (*feedback/juice*):

- sonido distinto para el golpe y para el putt;
- un mini *hitstop*, sacudida de cámara y retroceso;
- partículas al golpear y estela detrás de la bola;
- sonido de bote y de "plof" en el agua;
- un mensaje con el resultado (par, birdie…) y la bandera salta al meterla.

Si la bola cae al agua o sale de la valla, cuenta un golpe de penalización y vuelve al sitio anterior.

Verbos secundarios: casi todo lo que hay en el club hace algo.

- **Sentarse** en sillas, taburetes y bancos (E). Sentado puedes mirar, beber y hablar. Para levantarte: Espacio o andar.
- **Conducir el carrito de golf**: te subes con E y conduces con WASD. Si choca, se para, y se inclina con el terreno.
- **Beber**: café, caña, refresco o agua. Con la bebida en la mano, F o clic derecho da un sorbo. El vaso se va vaciando y luego se tira a la papelera.
- **Papeleras**: E para tirar lo que llevas, o lánzalo desde lejos y si entra cuenta como canasta.
- **Conversación con opciones** (teclas 1-N): todos los NPC tienen varios temas. A los camareros se les pide la bebida: Paco la prepara en la cafetera o en el grifo y te la deja en la barra. Lo que pides se apunta en la cuenta y se paga en la caja registradora.
- **Tele** del bar con cuatro canales, **cafetera** y **grifo de cerveza** que puedes usar tú, **grifos** de agua, **timbre** de recepción y **sombrillas** que se abren y se cierran.
- Además: abrir puertas y taquillas, encender luces, leer carteles, pizarra y cuadros, y cambiar la canción de la gramola.

**Personajes.** Los seis NPC (Lucía, Paco, Marta, Andrés, Clara y Ramón) están hechos con mallas torneadas generadas por código, en `GolfCourseBuilder.Personajes.cs`, y llevan ropa con textura de tela. Tienen esqueleto propio, y `NpcAnimator` los anima sin clips:

- respiran y parpadean;
- mueven la boca al hablar;
- te siguen con la cabeza;
- cada uno hace su postura: el camarero saca brillo a un vaso, los clientes están sentados y el golfista hace swings de práctica.

Como guiño a los juegos *sandbox*, si les tiras una bola o una lata se tambalean (un muelle amortiguado) y se quejan. Los que están de pie también bailan si se lo pides.

**Misión:** al terminar los dos hoyos, entrega la tarjeta en recepción y te dan el trofeo.

## Interfaz: dónde estoy / qué puedo hacer

- **Retícula que cambia** según lo que miras: un punto si no hay nada, anillo verde si se puede usar algo, anillo amarillo más grande si puedes golpear la bola y anillo azul pequeño si llevas algo en la mano.
- **Resaltado** del objeto al que apuntas (se aclara y "late").
- **Texto de acción** abajo en el centro ("E: abrir puerta", "Clic: golpear con el putter"…).
- **Recuadro "ESTÁS EN"**: nombre de la zona y tipo de terreno que pisas (calle, rough, bunker…).
- **Minimapa** con tu posición y orientación, la bola y los puntos de interés. Con la tecla M se abre el mapa grande.
- **Panel del hoyo**: número, par, golpes, en qué terreno está la bola y a cuántos metros de la bandera.
- **Tarjeta de resultados** mientras mantienes Tab.
- **Ayuda** (H) y **menú de pausa** (Esc) con los ajustes.

## Controles

| Tecla | Acción |
|---|---|
| WASD / flechas | andar |
| Ratón | mirar |
| Shift | correr |
| Espacio | saltar |
| E | usar / coger / soltar / hablar / sentarse / subir al carrito |
| 1-N (en una conversación) | elegir respuesta |
| F o clic derecho | beber lo que llevas en la mano |
| Espacio (sentado) | levantarse / bajar del carrito |
| WASD (en el carrito) | acelerar, frenar y girar |
| Clic izquierdo (mantener y soltar) | golpear la bola · lanzar lo que llevas |
| B | ir a tu bola |
| 1-7 | viaje rápido (entrada, recepción, terraza, salida H1, cabaña, salida H2, putting green) |
| M | mapa grande |
| Tab (mantener) | tarjeta de resultados |
| H | ayuda |
| Esc | pausa / soltar el ratón |

Para empezar un hoyo, acércate a la placa de salida y pulsa E.

## Organización del proyecto

```
Assets/
  Scenes/CampoDeGolf.unity
  Prefabs/Arquitectura   suelos, paredes (lisa, ventana, puerta, hueco), pilares, techos, escalones, rampa
  Prefabs/Mobiliario     mesas, sillas, barra, botellero, cafetera, caja registradora, tele, taquillas, lámparas, gramola…
  Prefabs/Campo          árboles, banderas, tees, valla, fuente, puente, carrito, papeleras…
  Prefabs/Juego          bola, palo, bebidas, trofeo, NPC (6), jugador
  Scripts/Core | Player | Interaccion | Golf | UI | Audio | Render
  Shaders/               triplanar, follaje, agua y etalonado
  Editor/                constructor de la escena, plano SVG y build WebGL
  Docs/                  plano, plantas, lista de prefabs y capturas
```

La escena se genera desde `Golf > Construir todo`. Así el plano, las plantas y la escena salen de los mismos datos (`Editor/CourseLayout.cs`) y no se desincronizan. La build se hace con `Golf > Build WebGL`.

## Créditos y licencias

- **Modelos 3D / prefabs:** todos hechos por el grupo. Los edificios, muebles y objetos son primitivas de Unity sobre un módulo de 2 m. Los personajes, la vajilla, las botellas, las sombrillas, las lámparas colgantes, las papeleras, el lavabo y la fuente de piedra son mallas torneadas generadas por código. Los árboles (encinas y pinos piñoneros) se generan por código en `GolfCourseBuilder.Realismo.cs`: el tronco y las ramas son tubos y la copa está hecha de "tarjetas" de hojas.
- **Shaders y postproceso:** propios, en `Assets/Shaders`.
  - Triplanar, para que las texturas no se estiren en las primitivas.
  - Follaje, con viento y contraluz.
  - Agua del lago y de la fuente: dos capas de ondas que se mueven en direcciones distintas (el mapa de normales se genera por código) y Fresnel, así que desde arriba se ve el fondo y en ángulo rasante refleja el cielo.
  - Etalonado: tone mapping ACES, contraste y viñeta.
- **Iluminación:** la luz rebotada del cielo y del sol está precalculada (lightmaps con oclusión ambiental) en los edificios y el terreno. El sol es una luz mixta: solo se hornea su luz indirecta y sus sombras siguen en tiempo real. Las lámparas son de tiempo real (sin sombras), porque se encienden y se apagan con el interruptor. Los NPC y los objetos que se mueven toman la luz de una red de sondas de luz. Cada sala tiene su propia sonda de reflejo, para que el metal y el cristal reflejen el interior y no el cielo. Todo se configura en `Editor/GolfCourseBuilder.Iluminacion.cs`.
- **Texturas de hojas, hierba y setos:** generadas por código.
- **Texturas fotográficas y cielo:** [Poly Haven](https://polyhaven.com), licencia **CC0**. El autor y el uso de cada una están en `Assets/ThirdParty/PolyHaven/CREDITOS.md`.
  - Césped, arena, albero, paredes encaladas, baldosas, madera, tejas y cortezas.
  - Telas de la ropa de los personajes (piqué, lino, vaquero y rizo de toalla), cuero y el mármol de la barra.
  - El cielo panorámico es *Kloofendal 48d Partly Cloudy*, de Greg Zaal y Jarod Guest.
  - Se descargan con `python Documentacion/descargar_texturas.py`.
- **Sonidos y música:** sintetizados por código en `GameAudio.cs`: golpe, putt, agua, pájaros, ambiente del bar, las dos canciones de la gramola, cafetera, trago, chorro, timbre, caja registradora, tele y motor del carrito. No hay audio de terceros.
- **Fuente tipográfica:** LegacyRuntime (Arial), incluida con Unity.

## Uso de IA generativa

Lo declaramos tal como pide el enunciado:

- Usamos **Claude** (Anthropic) como asistente de programación: nos ayudó a escribir y depurar scripts (sobre todo el constructor de la escena desde el editor, el HUD por código y el audio procedural) y a montar el plano en SVG.
- También usamos **Claude Code** para la iluminación precalculada (lightmaps, sondas de luz y de reflejo), el shader del agua, la fuente torneada, los seis NPC (mallas, `NpcAnimator` y diálogos) y el mobiliario y las máquinas del bar.
- Las decisiones de diseño las tomamos nosotros (qué campo, cuántos hoyos, qué edificios, el verbo, la distribución y los recorridos) y revisamos y probamos todo el código.
- No hay modelos 3D generados por IA ni descargados: todas las mallas salen del código del grupo.
