# Integrar los puzles VR en otro proyecto de Unity

Este paquete contiene **dos prefabs alternativos** con el estado actual de los prototipos: reloj de las 05:00, linterna especial, dos espejos reveladores, caja fuerte de cuatro diales y cajón deslizante. Los espejos tercero y cuarto todavía no existen; el segundo es un señuelo. La combinación de la caja fuerte sigue siendo provisional: **1-2-3-4**.

## Requisitos antes de importar

- Unity **6000.6.1f1** o una versión compatible de Unity 6. Conviene abrir primero una copia del proyecto receptor.
- Meta XR SDK All **205.0.0** con Interaction SDK, OpenXR **1.18.0**, Input System **1.20.0**, Universal Render Pipeline **17.6.0** y TextMeshPro. Son las versiones usadas en el proyecto de origen; otras versiones pueden requerir ajustes.
- Para probar con Quest 2 mediante Link, el proyecto receptor debe tener XR habilitado para el escritorio y un runtime OpenXR funcional.

## Importación

1. Copia el archivo `.unitypackage` al PC del compañero. En su proyecto, abre **Assets > Import Package > Custom Package**, selecciona el archivo e importa todos sus elementos. Espera a que Unity termine de compilar.
2. En `Assets/TransferenciaPuzlesVR/Prefabs` hay dos opciones. Usa **solo una** en la escena:
   - `PuzlesVR_Solo.prefab`: reloj, espejos, linterna, caja fuerte y cajón. Recomendado si el escenario ya tiene un jugador VR con interactores de agarre compatibles con Meta XR.
   - `PuzlesVR_ConJugador.prefab`: lo mismo más el Camera Rig y el rig de interacciones de este proyecto. Úsalo para reproducir la prueba tal como funcionó en Quest 2. Desactiva o elimina el jugador VR previo de la escena receptora para evitar dos cámaras y dos rigs activos.
3. Arrastra el prefab elegido a la **Hierarchy** de la escena del compañero. El conjunto se coloca cerca del origen. Mueve `KitPuzlesVR_Solo` o `KitPuzlesVR_ConJugador` para situarlo en el escenario; después ajusta cada mecanismo por su objeto padre.
4. Comprueba en el Inspector que los componentes de los espejos (`EspejoRevelador`) conservan la referencia a la `Linterna_Prueba` incluida en el mismo prefab. No se debe sustituir la linterna sin reasignar esas referencias.
5. Guarda la escena receptora y entra en Play. Prueba el agarre del reloj, la revelación de las horas con la linterna, los diales y la puerta de la caja, y la apertura del cajón. La prueba original se realizó con Quest 2 mediante Link.

## Qué se puede mover y qué debe conservarse

- Mueve `Reloj_Prueba`, `Espejo_01`, `Espejo_02`, `Linterna_Prueba`, `CajaFuerte_Prueba` y `Cajon_Prueba` como unidades. Sus hijos contienen pivotes, textos, colisionadores y referencias de interacción.
- No borres los hijos de agarre de los ejes, diales, linterna o cajón si deseas conservar la interacción.
- Si se cambia de proyecto o se sustituye el jugador VR, comprueba que el rig nuevo tenga interactores de agarre compatibles. El prefab `PuzlesVR_Solo` aporta los objetos manipulables, pero el jugador receptor debe aportar las manos o mandos interactores.
- El aspecto es provisional. Se pueden cambiar mallas y materiales conservando los objetos que contienen la lógica.

## Archivos del paquete

El `.unitypackage` incluye los prefabs, sus scripts C#, materiales y demás dependencias bajo `Assets`. Los paquetes de Unity instalados mediante Package Manager **no** se incluyen; se preparan en el proyecto receptor antes de importar. El paquete tampoco modifica automáticamente las opciones XR, Input System o URP del proyecto receptor.

Los documentos Word que acompañan esta entrega explican el funcionamiento y el motivo de cada paso. Conserva también una copia del `.unitypackage` antes de modificar los prefabs.
