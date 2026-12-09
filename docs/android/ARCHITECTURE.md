# PKHeX Android: arquitectura inicial y traducción del concepto

## Estado de la revisión

- Fork revisado: `synndras/PKHeX`, rama `master`, HEAD `cd20cbed02fb817663cd52ee711418a5d4563a4c` (`Small updates`, 2026-12-05).
- Al comparar `master` con `kwsch/PKHeX` en la revisión local: mismo commit, sin commits propios del fork en esa punta.
- No hay una app Android, proyecto MAUI ni capa móvil en el árbol actual. La solución contiene `PKHeX.Core`, proyectos de dibujo y `PKHeX.WinForms`.
- `PKHeX.Core` es una biblioteca C# con `TargetFramework` `net10.0`; WinForms apunta a `net10.0-windows` y depende de las bibliotecas de dibujo de escritorio.
- El entorno de trabajo no tiene `dotnet` disponible, así que no se pudo confirmar una compilación local.
- El prompt adjunto recibido acaba en mitad de la sección 13 ("Caché"). Esta nota registra únicamente las decisiones respaldadas por el repositorio y las dos referencias recibidas.

## Decisión tecnológica inicial

**Elegir .NET MAUI con C# para la primera aplicación Android y referenciar directamente `PKHeX.Core`.** Mantener interfaz, adaptadores Android y flujo de archivos en un proyecto separado. No referenciar `PKHeX.WinForms`, `PKHeX.Drawing` ni controles de escritorio desde la app.

Motivos:

1. El motor existente y su modelo de datos están escritos en C#, por lo que MAUI evita una capa JNI/binding y duplicación de lógica que requeriría Kotlin/Compose.
2. `PKHeX.Core` ya está separado de WinForms y declara `net10.0`, lo que permite evaluar una referencia desde el target Android sin alterar el motor.
3. La interfaz móvil puede construirse con controles MAUI y adaptadores Android para Android Storage Access Framework.

Esta decisión es provisional hasta validar en una máquina con .NET 10 y la carga Android que la referencia real a Core compila y arranca. Si dependencias o APIs del motor impiden ese target, reevaluar un binding dedicado antes de reescribir lógica.

## Límites de integración

- **Motor:** consumir `PKHeX.Core` como biblioteca; los cambios necesarios deben ser pequeños, portables y reutilizables en escritorio.
- **Aplicación:** añadir un proyecto móvil separado, con servicios de sesión, presentación y operaciones de caja/editor.
- **Sistema de archivos:** definir una abstracción de apertura/guardado y conectar SAF; nunca persistir cambios a una partida hasta que la persona guarde explícitamente.
- **Dibujo y sprites:** revisar el origen, formato, licencia y dependencias de `PKHeX.Drawing.PokeSprite` antes de reutilizarlo. Sus recursos existen en el fork, pero su API puede estar acoplada a tipos gráficos de escritorio; no asumir que funciona en Android.
- **Compatibilidad:** identificar formatos con el motor y hacer que cajas/campos dependan de la partida cargada; no modelar un tamaño universal.

## Lectura de las referencias visuales

La captura de escritorio aporta el inventario funcional que debe conservarse: datos generales del Pokémon, pestañas General/Encuentro/Estadísticas/Movimientos/Cosmética/EO-Misc y vista de cajas. El concepto móvil reorganiza ese contenido para teléfono: navegación inferior de cinco destinos, ficha seleccionada, cuadrícula táctil y acciones de caja agrupadas; campos de edición accesibles en un panel inferior.

Para una primera composición móvil, conservar la jerarquía del concepto: barra superior para partida y caja; ficha resumida del Pokémon seleccionado; caja con selección claramente marcada; panel editable desplazable; navegación Inicio/Cajas/Editor/Herramientas/Ajustes. En pantallas estrechas, priorizar la caja y abrir el editor como vista/panel de pantalla completa, evitando comprimir todas las pestañas de escritorio en una sola fila.

## Siguiente corte de implementación

1. Validar el target Android de `PKHeX.Core` en un entorno con .NET 10 y Android workload.
2. Crear `PKHeX.Android` sin modificar WinForms y con un primer flujo de abrir una partida mediante SAF.
3. Construir la composición de caja y editor sobre modelos reales del motor; mantener estados vacíos/errores claros mientras no haya partida.
4. Incorporar guardado con confirmación y respaldo antes de reemplazar el archivo elegido.
