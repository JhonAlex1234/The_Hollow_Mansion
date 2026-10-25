# Mesa de tazas y cajón

Abre `Assets/Scenes/MesaTazas_Prueba.unity` para probarlo en Quest Link. Tres tazas están en sus marcas y `Taza_04_Fuera_de_sitio` está apartada sobre la mesa. Acércate a ella, mantén pulsado Grip y colócala erguida sobre la cuarta marca. Al soltarla dentro del margen de 10 cm, encaja y el cajón se abre automáticamente.

Cada taza tiene una forma sencilla: un cilindro de porcelana y un asa curva. No hay varillas ni piezas decorativas en el borde.

El conjunto reutilizable está en `Assets/TazasCajon/Prefabs/MesaTazas_Cajon.prefab`. No contiene la cabeza del palo. `Cajon_automatico/Punto_Cabeza_Palo` marca el lugar donde deberá colocarse la cabeza existente en el escenario final. Al integrar el puzle del palo, ese Transform puede asignarse como `Head Spawn` en el componente `Putter Assembly Bootstrap` del minigolf. La cabeza y su movimiento con el cajón deberán comprobarse en esa integración posterior.

La escena de prueba conserva el rig Quest y el suelo de la escena de libros, pero no modifica ni sustituye esa escena original. Para usar el puzle en el escenario compartido, copia `Assets/TazasCajon` con sus `.meta` y arrastra el prefab a la escena final. Ajusta la posición de la mesa, guarda la escena y prueba con Quest Link antes de subirlo al repositorio.

El menú `IRV > Validar puzle de tazas y cajón` comprueba la estructura. En Play, `IRV > Probar apertura de tazas en Play` simula el encaje y comprueba que el cajón se abre. Ambas comprobaciones pasaron en el editor el 24 de octubre de 2026. Falta la prueba manual del agarre con Quest 2.
