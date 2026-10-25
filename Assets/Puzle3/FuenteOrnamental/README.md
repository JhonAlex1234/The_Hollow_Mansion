# Fuente cilíndrica con bola de golf

La escena de prueba es `Assets/Scenes/FuenteOrnamental_Prueba.unity`. Se creó como copia independiente de `SampleScene`, con el rig de Quest y un suelo. Las escenas de los puzles y del minigolf no se han modificado.

## Qué hace

- La pica es un cilindro sencillo, abierto por arriba y cerrado por un fondo plano, sobre un pedestal cilíndrico. El agua queda dentro de la pica.
- El jugador agarra una única palanca de latón de la llave de paso. Gira entre 0 y 90 grados; al llegar a unos 80 grados, el agua baja durante 2,5 segundos.
- La bola está colocada junto a un lado del fondo de la pica, separada del grifo. Cuando termina el vaciado queda visible allí, apoyada sobre el fondo plano. Tiene agarre cercano y colisión.
- La fuente solo se vacía una vez por partida. Al salir de Play y volver a entrar, empieza llena de nuevo.

## Cómo probarlo

1. Abre `FuenteOrnamental_Prueba.unity` y entra en Play con Quest Link.
2. Acerca el mando al grifo de la parte frontal y mantén Grip para girarlo.
3. Comprueba que el nivel del agua baja, la bola se ve reposando en el fondo y puedes cogerla sin que atraviese la pica.

Para comprobar el vaciado sin gafas, usa `IRV > Probar vaciado de fuente` durante Play. Esa prueba espera a que el agua desaparezca y comprueba que la bola siga a la altura del fondo. No comprueba el agarre de Quest.

## Integración posterior

Arrastra `Assets/FuenteOrnamental/Prefabs/FuenteOrnamental.prefab` a la escena definitiva. El prefab contiene todas las piezas, los materiales y las referencias entre grifo, agua y una bola de prueba. El proyecto de destino necesita Meta XR Interaction SDK 205.0.0, el minigolf ensamblable ya integrado y un rig con interacción de agarre.

En la escena final debe haber una sola `GolfBall` de juego: la que ya viene con `MiniGolfHole01_Ensamblable`. Con la fuente y el hoyo en la misma escena, ejecuta `IRV > Vincular fuente con bola del minigolf` y guarda la escena. La herramienta asigna esa misma `GolfBall` al campo **Bola Del Minigolf** de la fuente; no crea otra bola ni cambia las referencias del palo, el marcador o la salida. Al iniciar Play, la fuente la oculta y la coloca en el fondo de la pica. Tras vaciarse el agua, la revela y se puede llevar al green. La bola de prueba interna queda inactiva durante esta integración. Usa `IRV > Validar vínculo fuente y minigolf` para comprobar las referencias.

En el proyecto de origen existe `Assets/Scenes/FuenteMinigolf_Integracion.unity`, un ejemplo de escena con fuente y hoyo vinculados. El paquete de integración no necesita copiar esa escena: el compañero debe conectar los dos prefabs en su propia escena final.

El constructor `IRV > Crear fuente ornamental de prueba` genera una vez la escena y el prefab. Se detiene si ya existen para proteger cambios hechos a mano. Para actualizar un prefab anterior, `IRV > Simplificar fuente y recolocar bola` aplica el nuevo diseño. `IRV > Validar fuente simplificada` comprueba la geometría y el giro de la llave.

**Comprobación en el editor:** validación del vínculo y prueba de vaciado en Play con la `GolfBall` real, que permanece apoyada dentro de la pica. El fondo usa una colisión de malla plana; el collider de cápsula del cilindro original dejaba caer la bola al estar desplazada hacia un lado. Falta confirmar en Quest 2 el agarre de esa bola en el escenario definitivo.
