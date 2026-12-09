# Luxación de codo · Unity y Meta Quest

## Escena y versión del proyecto

- Abre la raíz del repositorio en Unity Hub con la versión de `ProjectSettings/ProjectVersion.txt` (`6000.6.2f1` al redactar esta guía). Las versiones de Meta XR y OpenXR están en `Packages/manifest.json` y `Packages/packages-lock.json`. El proyecto usa Meta XR SDK 207.0.0 y tiene Voice SDK 85.0.1 integrado en `Packages/com.meta.xr.sdk.voice/`.
- Trabaja en `Assets/Luxacion.unity`, la escena habilitada en `ProjectSettings/EditorBuildSettings.asset`. `Assets/EscenaConfig.unity` contiene ejemplos de interacción XR. Consulta `Assets/_Recovery/` si necesitas comparar una versión recuperada.
- Antes de compilar para el visor, confirma que el Build Profile activo incluya `Assets/Luxacion.unity`. El perfil `Assets/Settings/Build Profiles/Meta Quest.asset` tiene habilitada la lista de escenas propia y, en el archivo actual, esa lista está vacía.

## Editar Meta XR Building Blocks

Busca los nombres con prefijo `[BuildingBlock]` en la jerarquía de `Luxacion`.

| Objeto | Qué revisar al editarlo |
| --- | --- |
| `Camera Rig` | La cámara asignada a los paneles está en `Camera Rig → TrackingSpace → CenterEyeAnchor`. Revisa esa referencia si sustituyes el rig o la cámara. |
| `OVRComprehensiveInteractionRig` | Es una instancia de prefab. Comprueba sus referencias al rig y a los interactores si modifica el seguimiento o la interacción. |
| `Hand Tracking left` y `Hand Tracking right` | Identifica la instancia de la mano solicitada antes de cambiarla y prueba ambas manos si el ajuste afecta al rig compartido. |
| `Controller Tracking Left` y `Controller Tracking Right` | Comprueba el lado y las referencias a los anchors del rig antes de cambiar el modelo o el seguimiento. |
| `Passthrough Camera Access` | Contiene `PassthroughCameraAccess`. Si el cambio afecta a la captura, revisa también `OVRManager`, el permiso de cámara y la capa de passthrough `OVRPassthroughLayer` de la escena. |
| `Object Detection` | Está desactivado y su `providerAsset` está vacío. Para habilitarlo como parte de una tarea, asigna el proveedor y su modelo compatibles con Unity Inference Engine y prueba la detección en el visor. |

1. Para ajustar un bloque existente, selecciona su instancia en la jerarquía y edita sus campos en el Inspector. Si viene de un prefab del SDK, guarda el ajuste como override en la instancia o conecta un componente propio de `Assets/Scripts/`.
2. Para instalar o sustituir un bloque, usa el catálogo **Building Blocks** de Meta XR en Unity. Deja que el instalador cree las dependencias y comprueba si la escena ya tiene el rig o servicio requerido. Si cambias el rig, revisa la cámara de `GazeVoiceInstructions`, los anchors y los componentes de interacción existentes.
3. Guarda la escena y revisa el diff. Conserva los `.meta`, las referencias `guid` y `fileID` y los metadatos del bloque (`blockId`, `instanceId`, `version`, `installationRoutineCheckpoint`) en los ajustes de campos. Si trabajas desde archivos, limita la edición directa de YAML a valores identificados por el componente y deja la instalación de bloques, los cambios de jerarquía y el cableado de prefabs al editor de Unity.

`QR Tracking` es el objeto de la escena para QR impresos. Usa MRUK con `Assets/Scripts/PrintedQRTracker.cs`. Para cambiar el contenido que aparece sobre un QR, asigna `Content Prefab` y configura `Expected Payload` y `Local Offset` en el Inspector. Con el prefab vacío se crea un cubo verde de prueba y con el payload vacío se acepta cualquier QR.

## Editar los canvas de información

En `Assets/Luxacion.unity`, selecciona `Voice Manager → Gaze Voice Instructions`. En Play se crea un Canvas **World Space** por entrada de `Instructions`, con nombres `Instrucciones 1`, `Instrucciones 2`, etc. Los objetos generados se pueden inspeccionar durante Play. Guarda los cambios persistentes en la escena o en el script según corresponda.

| Cambio | Dónde editar |
| --- | --- |
| Texto, orden o cantidad de pasos | Edita `Instructions` en el Inspector. La escena serializa los valores de esa instancia del componente y actualmente contiene dos textos de ejemplo. |
| Tiempo, distancia o acción al terminar | En el mismo componente, usa `Dwell Seconds` (3 s), `Voice Timeout` (10 s), `Distance` (1,5 m) y `On Completed`. Asigna allí `Gaze Camera` y el `App Voice Experience` del `Voice Manager` en `Voice Service`. |
| Tamaño, color, tipografía o distribución | Edita `CreatePage`, `Element<T>` y `Label` en `Assets/Scripts/GazeVoiceInstructions.cs`. El canvas base mide 800 × 480 con escala 0,0015 y usa componentes uGUI (`Text`, `Image`, `Button`). Ajusta `RectTransform` y comprueba que el texto quepa con los pasos reales. |
| Posición y orientación | `CreatePage` coloca cada panel frente a la cámara al arrancar y lo deja fijo en el mundo. Para un Canvas World Space que deba girar horizontalmente hacia el usuario, existe `Assets/Scripts/CanvasHorizontalBillboard.cs`. Asigna `Xr Camera` y ajusta `Yaw Offset` si hace falta corregir la cara visible. Hay un ejemplo de ese componente en `Assets/_Recovery/0.unity`. |

- La mirada usa el centro de la cámara del visor (dirección de la cabeza). El `GraphicRaycaster` del canvas debe detectar primero el botón `Siguiente`. Conserva la cámara del canvas y el `EventSystem` de la escena, desactiva `Raycast Target` en textos y elementos decorativos y revisa si algún collider bloquea el raycast. Si renombras `Estado` o `Progreso`, actualiza sus búsquedas en `ShowPage`.
- `GazeVoiceInstructions` abre la escucha tras completar la mirada y avanza al recibir la transcripción final «siguiente». Mantén configurado el `App Voice Experience` para español, con acceso al micrófono y al servicio Wit. `VoiceKeywordDetector.cs` es un componente de prueba separado que registra coincidencias en la consola. Consulta `Assets/Scripts/Instrucciones-gaze-voz.md` para los pasos de comprobación de la experiencia.

## Verificación de cambios

- En Unity, abre `Luxacion`, revisa la consola y comprueba las referencias de la escena y los overrides del prefab tocado. Para cambios visuales, entra en Play y recorre los paneles con los textos y el orden guardados en el Inspector.
- Para cambios de interacción, comprueba que apartar la mirada antes de tiempo reinicie la barra, que completar la mirada abra la escucha, que «siguiente» avance un solo paso y que el silencio o una frase distinta mantengan el paso actual. Al terminar, los paneles se ocultan y `On Completed` se ejecuta una vez.
- En Meta Quest, comprueba la legibilidad y la orientación a la distancia prevista, la voz y las funciones XR afectadas por el cambio. Indica cuáles comprobaste en el visor y cuáles revisaste en el editor o mediante inspección de archivos.
