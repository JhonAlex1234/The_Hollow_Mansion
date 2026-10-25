# Puzle 3 - jardín y minigolf

La escena de ejemplo está en `Assets/Scenes/Jardin_Puzle3_Integrado.unity`. Para integrar el puzle en otra escena, se arrastra `Assets/JardinPuzle3/Prefabs/Jardin_Puzle3.prefab` a la jerarquía. El prefab reúne la fuente, la mesa, el laberinto, la campana, el armario y el minigolf.

## Recorrido previsto

1. La bola real del minigolf reposa en el fondo de la fuente. Al girar la válvula, baja el agua y se puede recoger.
2. La taza que falta encaja en el platillo vacío. El cajón se abre y deja accesible la cabeza real del palo.
3. El badajo está en un callejón sin salida del laberinto. El jugador lo coge y toca con él la campana situada junto a la entrada. La puerta del armario se abre y permite recoger la varilla real.
4. Al acercar la cabeza a la zona inferior de la varilla se produce el snap y el palo montado queda listo para jugar.
5. La bola puede golpearse tantas veces como haga falta. Al embocar aparece el cartel de final y se invoca el evento `FinalJardinMinigolf.alCompletar` para enlazar el final real de la experiencia.

La escena es un prototipo funcional con geometría sencilla. El badajo se utiliza sosteniéndolo y tocando la campana; todavía no hay una acción separada para encajarlo en ella.

## Integración

- Copiar `Assets/JardinPuzle3`, `Assets/FuenteOrnamental`, `Assets/TazasCajon`, `Assets/CampanaArmario` y `Assets/MiniGolf` con sus archivos `.meta`, además de la escena de ejemplo y su `.meta`. Conservar los GUID originales de Unity.
- Mantener los paquetes de Meta XR, Oculus Interaction y el sistema XR que ya usa el proyecto de destino.
- Abrir la escena de ejemplo para una prueba aislada. En el escenario definitivo, usar una sola instancia de `Jardin_Puzle3.prefab` y un único rig de jugador. No sustituir la escena principal del compañero.
- Desde `IRV > Validar jardín del puzle 3` se comprueban las referencias principales. En Play hay opciones de prueba para fuente, tazas, campana, varilla, snap y final.
- En el inspector del componente `Final Jardin Minigolf`, conectar `Al Completar` a la acción final deseada. El cartel integrado sirve como señal provisional.

## Si el minigolf anterior ya está en la escena

Este paquete incluye un minigolf completo dentro del prefab del jardín. **No reutiliza automáticamente el objeto de minigolf que ya se colocó en otra escena.** Para integrar el conjunto sin duplicar pista, palo y bola:

1. Guardar una copia del proyecto y de la escena actual. Anotar o copiar antes cualquier ajuste propio del minigolf que se quiera conservar.
2. Revisar los cambios locales en `Assets/MiniGolf` antes de fusionar la carpeta del paquete. La versión incluida añade la cabeza y varilla físicas y permite ubicarlas en el cajón y el armario.
3. En la escena final, eliminar de la **Hierarchy** el objeto raíz del minigolf anterior con su pista, palo y bola. No borrar la carpeta `Assets/MiniGolf` desde **Project**.
4. Añadir una sola instancia de `Jardin_Puzle3.prefab` a la escena y colocarla en el jardín. Reaplicar los ajustes que se quieran conservar y ejecutar la validación.
5. Probar el recorrido completo con Quest 2 antes de guardar los cambios definitivos en el proyecto compartido.

En la instancia nueva, la bola de la fuente es la misma `GolfBall` de la pista y cada pieza del palo existe una sola vez. La integración no modifica por sí sola la escena principal del compañero.
