# Instrucciones con gaze y voz

En `Assets/Luxacion.unity`, selecciona **Voice Manager → Gaze Voice Instructions**.

- **Instructions**: textos de los pasos; se crea un Canvas World Space por elemento al entrar en Play. Los dos textos iniciales son ejemplos editables.
- **Gaze Camera**: cámara del visor. Si queda vacío se utiliza `Camera.main`.
- **Dwell Seconds**: 3 segundos de mirada continua sobre Siguiente.
- **Voice Timeout**: 10 segundos para recibir la transcripción final.
- **Distance**: distancia inicial del panel respecto a la cámara, en metros.
- **On Completed**: evento al terminar el último paso.

La mirada usa el centro de la cámara (dirección de la cabeza), no seguimiento ocular. Los paneles se colocan frente a la cámara al iniciar y conservan esa posición en el mundo.

Mirar el botón llena una barra. Apartar la mirada antes de completar el tiempo reinicia el progreso. Al completarlo se activa el Voice Service asignado y se muestra «Di siguiente». Solo la transcripción final «siguiente» avanza un paso. La escucha permanece habilitada aunque se aparte la mirada durante la confirmación. Un error, otra frase o el tiempo agotado requieren apartar la mirada y volver a mirar el botón. Cada nuevo paso exige apartar la mirada para evitar activaciones sucesivas involuntarias.

Se utiliza el App Voice Experience existente: debe tener configuración Wit válida para español, acceso al micrófono y conexión al servicio. No requiere configurar intenciones en Wit. El detector de palabras anterior sigue independiente.

## Comprobación en el visor

1. Entra en Play o ejecuta la aplicación y verifica que aparece el primer panel.
2. Mira Siguiente menos de 3 segundos y aparta la mirada: la barra debe volver a cero sin activar voz.
3. Mira 3 segundos: debe aparecer la indicación de hablar sin cambiar de paso.
4. Di «siguiente»: debe aparecer únicamente el próximo paso.
5. Prueba silencio y una frase diferente: no deben avanzar; aparta la mirada y reintenta.
6. Termina el último paso: los paneles se ocultan y se ejecuta On Completed una sola vez.

La compilación del componente se comprueba contra las bibliotecas locales de Unity y Meta. El micrófono, la transcripción y la disposición visual requieren esta comprobación en Unity/visor.
