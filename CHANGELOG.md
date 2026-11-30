# Changelog

## 0.2.0

Eventos: conectar la interfaz, las animaciones y el código del juego sin escribir código.

- Etiqueta `<ux:On event="..." targets="..." do="...">`.
- Eventos: `click`, `pointerenter` (`hover`), `pointerleave`, `pointerdown`, `pointerup`, `focus`, `blur`, `submit`, `cancel` (mando), `attach`, y `started` / `finished` de una `<ux:Animation>` para encadenarlas.
- Acciones: `play`, `stop`, `pause`, `resume`, `addClass`, `removeClass`, `toggleClass` y `emit` (avisa al código con `UXEvents.Emitted`).
- `to` para elegir sobre qué elementos actúan las acciones; por defecto, el elemento que lanzó el evento.
- Los `targets` de `<ux:On>` son dinámicos: lo que aparece después se engancha solo.
- `Animation.PlayOn(elemento)` y `StopOn(elemento)` para animar un solo elemento con la misma animación.
- Si dos animaciones tocan la misma propiedad del mismo elemento, manda la última que arrancó (hover con `grow`/`shrink` sin parpadeos).
- Corrección: un handler de `Finished` que reinicia la animación ya no la deja parada.

## 0.1.0

Sistema de animaciones en UXML.

- Etiquetas `<ux:Animation>`, `<ux:Keyframe>` y `<ux:Property>`.
- Propiedades animables: `opacity`, `scale`, `rotate`, `translate`, `width`, `height`, `borderRadius`, `backgroundColor`, `color`, `borderColor`.
- Configuración: `duration`, `delay`, `stagger`, `easing` (incluido `cubic-bezier`), `iterations` (`infinite`), `direction`, `fillMode`.
- `play="auto"` y `play="manual"`; `Play()`, `Pause()`, `Resume()`, `Stop()`, `IsPlaying`, eventos `Started` y `Finished`.
- `targets` con selectores: `#id`, `.clase`, `Tipo`, `*`, combinaciones, descendiente, hijo directo, `:first-child`, `:last-child` y listas con comas. Pseudo-clases ampliables con `SelectorList.Pseudos`.
- Targets dinámicos: se reevalúan mientras la animación corre; `watch="true"` anima también lo que aparezca después.
- Animaciones con nombre reutilizables con `use`.
- Diagnóstico con `debug="true"`.
