# Primer hoyo para Quest 2

Abre `Assets/Scenes/MiniGolfHole01.unity`. Es la escena habilitada para la siguiente build; `SampleScene` conserva el experimento original del cubo. El APK existente no se ha reemplazado.

- Pista de 2,4 × 6,3 metros, con bordes y una abertura real de 16 cm.
- Bola de 5 cm, masa de 45,9 g, detección continua y resistencia a la rodadura.
- Putter a la derecha del punto de salida: apunta al grip y mantén Grip usando la interacción existente. También incluye agarre cercano con mandos.
- Mueve la cabeza del putter contra la bola para golpear. La empuñadura es el punto de agarre; el palo mide aproximadamente 85 cm hasta la cabeza.
- A del mando derecho reinicia la bola y el contador. Si el putter está suelto, también vuelve a su posición inicial. Al soltarlo queda suspendido para facilitar recuperarlo en este prototipo.
- El marcador confirma la entrada en el hoyo. Una bola que cae fuera del suelo se reinicia.

`MiniGolf > Validar primer hoyo` comprueba referencias y física básica en el editor. La prueba abre la escena y descarta su estado temporal al terminar. La comodidad del agarre, orientación del palo y sensibilidad del golpe necesitan comprobación con los mandos reales de Quest 2.

Los objetos son editables desde la jerarquía `Hoyo 01`. `GolfPutter` usa un barrido aproximado de la cabeza entre pasos de física y limita la velocidad de salida de la bola a 4 m/s. Es una primera mecánica de golpe, no una simulación exacta de contacto de toda la cara del palo. Para repetir desde la salida utiliza A.

## Preparación para integrarlo en el escenario compartido

En la escena de pruebas, el objeto `Hoyo 01` reúne la pista, la bola, el putter, la bandera y el marcador. La bola tiene un punto llamado `Salida bola`: al pulsar A, vuelve a ese punto aunque se haya desplazado el hoyo entero. Así se puede colocar el conjunto en el escenario final sin dejar el reinicio atado a las coordenadas de esta escena.

El menú **MiniGolf > Preparar prefabs para integración** guarda tres prefabs en `Assets/MiniGolf/Prefabs`: `MiniGolfHole01` (el conjunto listo para colocar), `GolfBall` y `GolfPutter`. Los dos últimos permiten editar o reutilizar las piezas, pero para integrar el puzle se debe arrastrar **MiniGolfHole01** a la escena. Comprobad allí que la bola, el putter y el marcador siguen asociados entre sí.

El menú **MiniGolf > Añadir suelo seguro de pruebas** coloca cuatro piezas de suelo alrededor de la pista en `MiniGolfHole01.unity`. Evitan que el jugador caiga al vacío al caminar fuera del green durante las pruebas. Ese suelo pertenece solo a la escena de pruebas: **no forma parte del prefab**. En el escenario final, el suelo y los límites de la habitación deberán cubrir la zona por la que pueda desplazarse el jugador.

Para transferirlo al repositorio compartido, copiad la carpeta **`Assets/MiniGolf` completa, con sus archivos `.meta`**, a `Assets/` del otro proyecto. Conservad la estructura de carpetas y usad la misma versión de Unity y los paquetes de interacción Meta que emplea el proyecto. El prefab utiliza componentes de **Meta XR Interaction SDK 205.0.0**; el proyecto de destino debe tener ese paquete y un rig con interactores de agarre configurados. Abrid el proyecto compartido, esperad a que Unity importe los archivos, arrastrad `Assets/MiniGolf/Prefabs/MiniGolfHole01.prefab` a la escena final y probad en Quest Link el agarre, el golpe, el hoyo, el contador y el reinicio con A. Si todo funciona, guardad y subid los cambios a GitHub.

El 20 de octubre de 2026 se verificaron los tres prefabs y el resultado de **MiniGolf > Validar primer hoyo**. En Quest Link se comprobó que el suelo de pruebas permite salir y regresar a la pista sin caer al vacío, y que funcionan el agarre, el golpe, la entrada en el hoyo y el marcador. Falta comprobar el conjunto dentro del escenario compartido.
