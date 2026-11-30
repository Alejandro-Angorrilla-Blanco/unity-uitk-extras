# Changelog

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
