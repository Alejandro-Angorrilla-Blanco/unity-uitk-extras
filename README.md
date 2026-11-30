# UI Toolkit Extras

Etiquetas UXML para hacer juegos con UI Toolkit escribiendo menos código.

- **`<Animation>`**: animaciones con keyframes escritas directamente en UXML.
- **`<On>`**: conecta eventos de la interfaz con animaciones, clases y tu código.

- Unity 6 o superior
- Licencia MIT

## Instalación

Package Manager → **Add package from git URL**:

```
https://github.com/Alejandro-Angorrilla-Blanco/unity-uitk-extras.git#v0.2.0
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

## Eventos: `<ux:On>`

```xml
<!-- las animaciones que dispara un evento van con play="manual" -->
<ux:Animation name="grow"   play="manual" duration="150ms" fillMode="forwards">
    <ux:Keyframe time="1"><ux:Property name="scale" value="1.06" /></ux:Keyframe>
</ux:Animation>
<ux:Animation name="shrink" play="manual" duration="150ms">
    <ux:Keyframe time="1"><ux:Property name="scale" value="1" /></ux:Keyframe>
</ux:Animation>

<ux:On event="pointerenter" targets=".btn"  do="play:grow" />
<ux:On event="pointerleave" targets=".btn"  do="play:shrink" />
<ux:On event="click"        targets="#play" do="play:press; emit:start-game" />
<ux:On event="finished"     targets="#press" do="play:panelOut" />   <!-- encadenar -->
```

| Atributo | Valores |
|---|---|
| `event` | `click`, `pointerenter` (`hover`), `pointerleave`, `pointerdown`, `pointerup`, `focus`, `blur`, `submit`, `cancel`, `attach`, `started`, `finished` |
| `targets` | selector (igual que en `<ux:Animation>`); con `started`/`finished`, el nombre de la animación (`#nombre`) |
| `do` | acciones separadas por `;` (ver abajo) |
| `to` | sobre qué elementos actúan las acciones. Vacío = el elemento que lanzó el evento; un selector = esos elementos; `@own` = los `targets` de la propia animación |
| `debug` | `true` escribe en consola qué se engancha y qué se dispara |

Acciones: `play:nombre`, `stop:nombre`, `pause:nombre`, `resume:nombre`, `addClass:x`, `removeClass:x`, `toggleClass:x`, `emit:nombre`.

- `play:nombre` anima **el elemento que lanzó el evento**. Con `started`/`finished` (que no tienen elemento) o con `to="@own"`, usa los `targets` de esa animación.
- Si dos animaciones tocan la misma propiedad del mismo elemento, manda la última que arrancó.
- `emit` llega a tu código:

```csharp
UXEvents.Emitted += (nombre, origen) =>
{
    if (nombre == "start-game") StartGame();
};
```

Desde C# también puedes animar un solo elemento: `anim.PlayOn(elemento)` y `anim.StopOn(elemento)`.

## Pruebas

La lógica de tiempo, interpolación y selectores no depende de Unity y se puede probar con Mono:

```
mcs -out:t1.exe Runtime/Animation/AnimCore.cs Tests~/AnimCoreTest.cs && mono t1.exe
mcs -out:t2.exe Runtime/Animation/Selectors.cs Tests~/SelectorTest.cs && mono t2.exe
mcs -out:t3.exe Runtime/Events/OnCore.cs Runtime/Animation/OwnerMap.cs Tests~/EventsTest.cs && mono t3.exe
```

## Licencia

MIT
