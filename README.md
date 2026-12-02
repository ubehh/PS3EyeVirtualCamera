# PS3 Eye Virtual Camera

PS3 Eye Virtual Camera convierte una cámara PlayStation 3 Eye conectada por USB
en una cámara virtual de Windows para aplicaciones como Cámara, Microsoft Teams,
OBS, Discord, navegadores y otros programas compatibles con Media Foundation.

No requiere OBS ni crea una fuente de vídeo dentro de una aplicación específica:
Windows recibe el vídeo mediante una fuente Media Foundation estándar.

## Cómo funciona

El proyecto usa tres componentes:

1. **Productor de 32 bits**: captura vídeo desde el filtro DirectShow registrado
   por el controlador CL-Eye.
2. **Host de cámara de 64 bits**: carga la fuente Media Foundation nativa.
3. **Fuente Media Foundation de 64 bits**: publica la cámara ante Windows y
   comparte los fotogramas con el producto.

Se necesitan procesos separados porque el controlador CL-Eye disponible para
esta implementación expone un filtro DirectShow de 32 bits, mientras que
Windows 11 carga la cámara virtual como una fuente Media Foundation de 64 bits.

## Requisitos

### Requisitos obligatorios

- Windows 11, compilación 22000 o posterior.
- Una cámara PS3 Eye físicamente conectada por USB.
- El controlador de usuario **Code Laboratories CL-Eye** instalado.
- El dispositivo DirectShow llamado `PS3Eye Camera` registrado para aplicaciones
  de 32 bits.
- Permisos de administrador para registrar o eliminar la cámara virtual.
- El productor debe seguir ejecutándose mientras otra aplicación usa la cámara.

### Requisitos para compilar

- .NET SDK 10.
- Visual Studio 2022 con herramientas de compilación C++.
- Windows SDK compatible con Windows 10/11.
- Visual C++ para aplicaciones NativeAOT cuando corresponda.

## Escenarios compatibles

| Situación | Resultado |
| --- | --- |
| Cámara PS3 Eye conectada y controlador CL-Eye instalado | Captura posible |
| Productor detenido | La cámara virtual no está disponible |
| Productor ejecutándose sin aplicación cliente | Cámara publicada, sin consumo activo |
| Cámara abierta por otra aplicación | El productor puede perder el acceso; cierre esa aplicación |
| Aplicación de 32 bits seleccionando la cámara | Compatible mediante Media Foundation |
| Aplicación de 64 bits seleccionando la cámara | Compatible mediante Media Foundation |
| Inicio automático activado | El productor se inicia al iniciar sesión |
| Inicio automático desactivado | Debe iniciarse manualmente |
| Windows iniciándose sin ejecutar el productor | La cámara virtual no aparece |

## Instalación

1. Instala el controlador CL-Eye y verifica que **PS3Eye Camera** aparece como
   dispositivo de video.
2. Abre una consola en la carpeta del proyecto.
3. Ejecuta:

   ```bat
   build.cmd
   ```

4. Ejecuta `install-camera.cmd` desde una consola con permisos de administrador.
5. Ejecuta `run-camera.cmd`.
6. Selecciona **PS3 Eye Virtual Camera** en la aplicación de cámara o videollamada.

Para ejecutar el productor oculto en segundo plano, usa:

```bat
run-camera-hidden.vbs
```

## Ejecución normal

`run-camera.cmd` inicia el productor y mantiene una consola disponible para ver
errores y mensajes diagnósticos.

`run-camera-hidden.vbs` inicia el productor sin mostrar una ventana de consola.

El icono de la bandeja representa el estado de captura:

- Verde: el productor está recibiendo fotogramas de la PS3 Eye.
- Rojo: se ha perdido la señal de captura.
- Sin icono: el productor no está ejecutándose.

El estado verde significa que el productor recibe vídeo; no indica que una
aplicación concreta haya abierto actualmente la cámara virtual.

Haz clic con el botón derecho en el icono y elige **Salir** para detener el
productor.

## Inicio automático

Para iniciar la cámara ocultamente al iniciar sesión:

```bat
enable-startup.cmd
```

Para eliminar el acceso directo de inicio:

```bat
disable-startup.cmd
```

El inicio automático no instala ni registra la cámara. Debes ejecutar
`install-camera.cmd` al menos una vez antes de activarlo.

## Diagnóstico

### Enumerar dispositivos DirectShow

```bat
run-camera.cmd --list-devices
```

Muestra los dispositivos de video registrados por DirectShow. Si no aparece
`PS3Eye Camera`, revisa la instalación del controlador CL-Eye.

### Ejecutar la prueba interna

```bat
run-camera.cmd --self-test
```

Comprueba la conversión de píxeles y la orientación de los fotogramas sin
depender de que otra aplicación abra la cámara.

### Si la cámara no aparece

1. Confirma que estás ejecutando Windows 11.
2. Ejecuta `install-camera.cmd` como administrador.
3. Ejecuta `build.cmd` de nuevo si cambió el código o la instalación.
4. Comprueba que `PS3Eye Camera` aparece en `run-camera.cmd --list-devices`.
5. Cierra aplicaciones que puedan tener abierta la PS3 Eye.
6. Reinicia `run-camera.cmd`.
7. Reinicia la aplicación cliente si no actualizó su lista de cámaras.

### Si aparece el icono rojo

1. Comprueba que la PS3 Eye sigue conectada.
2. Comprueba que ningún otro programa mantiene exclusivo el dispositivo.
3. Desconecta y vuelve a conectar la cámara.
4. Reinicia el productor.

### Si la imagen se congela o queda negra

- Detén el productor y ciérralo completamente.
- Comprueba el estado de la aplicación cliente.
- Cierra OBS, Teams, Zoom, navegadores y otras herramientas que podrían haber
  abierto la cámara.
- Reinicia `run-camera.cmd` y vuelve a seleccionar la cámara.

## Desinstalación

Para detener el inicio automático:

```bat
disable-startup.cmd
```

Para dejar de detener el productor, usa **Salir** en el icono de la bandeja.

Para eliminar el registro de la fuente Media Foundation, ejecuta como
administrador:

```bat
uninstall-camera.cmd
```

Esta operación no desinstala el controlador CL-Eye ni elimina el proyecto.

## Arquitectura

```text
PS3 Eye
  -> filtro DirectShow CL-Eye (32 bits)
  -> productor PS3EyeVirtualCamera
  -> memoria compartida
  -> host de cámara PS3EyeCameraHost (64 bits)
  -> fuente Media Foundation NativeAOT (64 bits)
  -> Windows y aplicaciones
```

Los fotogramas se convierten y comparten mediante el protocolo ubicado en
`src/Shared`.

## Limitaciones

- Es una cámara virtual de modo usuario, no un controlador UVC de nivel de
  kernel.
- La cámara no puede sustituir al dispositivo USB cuando el productor está
  detenido.
- El controlador CL-Eye original debe permanecer instalado.
- Otra aplicación puede bloquear temporalmente el acceso al dispositivo.
- El programa está diseñado para Windows 11; no se garantiza Windows 10.
- La resolución, frecuencia y funciones disponibles dependen del filtro
  CL-Eye y de la implementación de captura.

## Distribución de las fuentes

```text
src/CameraHost/     Host COM de 64 bits
src/MediaSource/    Fuente Media Foundation NativeAOT
src/Producer/       Captura DirectShow y productor de 32 bits
src/Shared/         Memoria compartida y conversión de fotogramas
```

## Componentes incluidos

La fuente Media Foundation y el protocolo de memoria compartida derivan de
[`bj-rn/VL.Video.VirtualCamera`](https://github.com/bj-rn/VL.Video.VirtualCamera),
bajo licencia MIT. Los textos de copyright y licencia se conservan en
`third_party/VL.Video.VirtualCamera/LICENSE`.

Este proyecto usa su propio GUID COM, nombres de memoria compartida y nombre
visible de cámara.

El productor utiliza `DirectShowLib.Net` bajo LGPL-2.1; su licencia está en
`third_party/DirectShowLib.Net/LICENSE.txt`.
