# UI Toolkit Extras

Etiquetas UXML para hacer juegos con UI Toolkit escribiendo menos código.

**v0.1.0: `<Animation>`**. Animaciones con keyframes escritas directamente en UXML.

- Unity 6 o superior
- Licencia MIT

## Instalación

Package Manager → **Add package from git URL**:

```
https://github.com/Alejandro-Angorrilla-Blanco/unity-uitk-extras.git#v0.1.0
```

Para trabajar sobre el paquete o hacer un fork, clónalo dentro de `Packages/` de un proyecto Unity (paquete embebido).

## Uso

Declara el espacio de nombres `ux` y escribe la animación en tu UXML:

```xml
<ui:UXML xmlns:ui="UnityEngine.UIElements" xmlns:ux="UITKExtras">
    <ui:VisualElement name="panel" />

    <ux:Animation targets="#panel" duration="300ms" fillMode="forwards" easing="ease">
        <ux:Keyframe time="0">
            <ux:Property name="opacity" value="0" />
            <ux:Property name="scale" value="0.8" />
        </ux:Keyframe>
        <ux:Keyframe time="1">
            <ux:Property name="opacity" value="1" />
            <ux:Property name="scale" value="1" />
        </ux:Keyframe>
    </ux:Animation>
</ui:UXML>
```

Importa el sample **Animation demo** desde Package Manager para ver más casos. Las animaciones solo corren en **Play Mode**.

## Atributos de `<ux:Animation>`

| Atributo | Valores | Por defecto |
|---|---|---|
| `targets` | selector (ver abajo); vacío = el elemento padre | vacío |
| `play` | `auto`, `manual` | `auto` |
| `use` | nombre de otra `<ux:Animation name="...">` de la que heredar keyframes y tiempos | |
| `duration` | `300ms`, `0.3s` | `300ms` |
| `delay` | `0ms` | `0ms` |
| `stagger` | retraso extra entre targets consecutivos | `0ms` |
| `iterations` | número o `infinite` | `1` |
| `direction` | `normal`, `reverse`, `alternate`, `alternate-reverse` | `normal` |
| `fillMode` | `none`, `forwards`, `backwards`, `both` | `none` |
| `easing` | `linear`, `ease`, `ease-in`, `ease-out`, `ease-in-out`, `cubic-bezier(a,b,c,d)` | `ease` |
| `watch` | `true` anima también los targets que aparezcan más tarde | `false` |
| `debug` | `true` escribe en consola targets, propiedades y reproducción | `false` |

`<ux:Keyframe>`: `time` (`0`..`1` o `50%`) y `easing` opcional para el tramo que empieza ahí.

## Propiedades (`<ux:Property name="..." value="..." />`)

| name | value |
|---|---|
| `opacity` | `0.5` |
| `scale` | `1.2` o `1.2 0.8` |
| `rotate` | `45` (grados) |
| `translate` | `10 20` (px) |
| `width`, `height` | `200` (px; animar layout cuesta más) |
| `borderRadius` | `12` (px) |
| `backgroundColor`, `color`, `borderColor` | `#RRGGBB`, `#RRGGBBAA` o nombre |

Si falta el keyframe `0` o `1`, se usa el valor que tenía el elemento al empezar.

## Selectores

`#id`, `.clase`, `Tipo`, `*`, combinaciones (`Button.primary#ok`), descendiente (`.a .b`), hijo directo (`.a > .b`), `:first-child`, `:last-child` y listas con comas (`.a, #b`).
Para añadir pseudo-clases propias:

```csharp
SelectorList.Pseudos["even"] = n => n.Index % 2 == 0;   // ".item:even"
```

## Animaciones con nombre

```xml
<ux:Animation name="fadeUp" play="manual" duration="400ms"> ...keyframes... </ux:Animation>
<ux:Animation use="fadeUp" targets=".card" stagger="120ms" />
```

Lo que escribas en la animación que usa `use` manda sobre la definición.

## Control desde C#

```csharp
var anim = root.Q<UITKExtras.Animation>("intro");   // <ux:Animation name="intro" play="manual" ...>
anim.Started  += () => Debug.Log("empezó");
anim.Finished += () => Debug.Log("terminó");
anim.Play(); anim.Pause(); anim.Resume(); anim.Stop();
```

## Pruebas

La lógica de tiempo, interpolación y selectores no depende de Unity y se puede probar con Mono:

```
mcs -out:t1.exe Runtime/Animation/AnimCore.cs Tests~/AnimCoreTest.cs && mono t1.exe
mcs -out:t2.exe Runtime/Animation/Selectors.cs Tests~/SelectorTest.cs && mono t2.exe
```

## Licencia

MIT
