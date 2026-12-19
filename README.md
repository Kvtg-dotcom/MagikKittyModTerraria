# MagikKittyMod (tModLoader)

Mod inspirado en dos mutantes de los X-Men: **Illyana Rasputin (Magik)**
y **Kitty Pryde**, más el dragón **Lockheed**. Todo el código está listo para compilar;
el arte de la armadura lo pones tú, siguiendo la lista de archivos de más abajo.

## Contenido implementado

| Elemento | Clase | Cómo se consigue |
|---|---|---|
| Accesorio de Magik (Amuleto del Limbo) | `Content/Items/Accessories/MagikPortalAccessory.cs` | Yunque: 20x Hellstone Bar + 2x Esencia del Limbo |
| Accesorio de Kitty (Colgante Fantasma) | `Content/Items/Accessories/KittyPhaseAccessory.cs` | Yunque: 1x Cross Necklace + 1x Estrella Espectral |
| Esencia del Limbo | `Content/Items/Materials/EsenciaDelLimbo.cs` | Hellforge: 5x Potion of Return + 3x Alma del Infierno |
| Estrella Espectral | `Content/Items/Materials/EstrellaEspectral.cs` | Yunque: 20x Meteorite Bar + 5x Mana Crystal + 5x Shadow Scale (o Tissue Sample en mundos con Carmesí) |
| Alma del Infierno | `Content/Items/Materials/AlmaDelInfierno.cs` | 10% de los enemigos del Inframundo, solo en Hardmode (ver `Common/GlobalNPCs/AlmaDelInfiernoDrops.cs`) |
| Espada (Alma-Espada / Soulsword) | `Content/Items/Weapons/Soulsword.cs` | Hellforge: 12x Hellstone Bar + 5x Souls of Night |
| Colmillo de Shadowcat (arma de Kitty) | `Content/Items/Weapons/ShadowcatFang.cs` | Consulta su receta en el propio archivo |
| Mascota Lockheed | `Content/Items/Pets/LockheedItem.cs` | Cofres de la mazmorra, 10% de probabilidad (no se fabrica) |
| Set de vanidad Magik (Cuernos / Túnica / Botas) | `Content/Items/Armor/Magik/*.cs` | Telar (Loom): 25x Silk cada pieza exeptuando 5x Silk de la cabeza |
| Set de vanidad Kitty (Camisa y capa / Botas) | `Content/Items/Armor/Kitty/*.cs` | Telar (Loom): 25x Silk los pantalones y 27x Silk + 1x Red Dye para la camisa y sus botas |



La Cruz (Cross Necklace) solo la sueltan los Mímicos de Hardmode, y las Almas del Infierno
solo caen en Hardmode, así que **los dos accesorios son contenido de Hardmode**.

## Controles

Todas las teclas se cambian en **Configuración → Controles → Controles de mods**.

| Atajo | Tecla por defecto | Qué hace |
|---|---|---|
| Portal de Magik | `J` | Abre el portal (ver más abajo) |
| Discos de paso | `Q` | Salto de 10 bloques con portales |
| Guardar lugar | `N` | Guarda tu posición como destino propio |
| Intangibilidad de Kitty | `K` | Activa (y cancela) la fase |
| Menú del portal 1 a 9 | `1` a `9` | Elegir destino en el menú del portal |
| Menú del portal 0 | `0` | "Volver al origen" |

Las teclas de Discos de paso y Guardar lugar son las que se propusieron al crearlas; si
en tu `MagikKittyMod.cs` pusiste otras, son las que mandan.

## Cómo funcionan las habilidades

### Magik

Se necesita llevar equipado el accesorio.

**Portal (1 minuto de enfriamiento, desde que lo abres):**
1. Pulsa el atajo **"Portal de Magik"** y haz clic izquierdo en cualquier punto visible del
   mundo: ahí se abre un portal, y en el Inframundo aparece su portal gemelo.
2. Cualquier jugador que se acerque al portal de la superficie viaja al Inframundo. Dura 20 segundos.
3. En el Inframundo, al acercarte al portal gemelo se abre el **menú de destinos**.
4. **Si usas la habilidad estando ya en el Inframundo**, no hay que elegir punto: el portal que
   lleva a la superficie aparece directamente a unos 7 bloques de ti.

**Menú de destinos** (panel dorado en pantalla; se elige con clic o con las teclas 1-9 y 0):

| Tecla | Destino |
|---|---|
| 1 | Bosque / Spawn (tu cama o el punto de aparición del mundo) |
| 2 | Jungla |
| 3 | Nieve |
| 4 | Desierto |
| 5 | Océano |
| 6 | Corrupción o Cremisí (el que tenga el mundo) |
| 7 | Mazmorra |
| 8 | Sagrado (solo existe tras derrotar al Muro de Carne) |
| 9 | Mi lugar (el punto que hayas guardado en ese mundo) |
| 0 | Volver al origen (el sitio desde el que entraste al portal o usaste la habilidad) |

- Los destinos de bioma te dejan **siempre en la superficie**: se busca el primer bloque sólido
  de cada columna dentro de la franja de superficie, así se ignoran las bolsas subterráneas y las
  islas flotantes del cielo o del espacio (por ejemplo, las de Calamity). El bioma más cercano
  a ti es el que se elige. Ajustable con `SkyFraction` en `MagikPortalHelper.cs`.
- El portal del Inframundo se coloca en un sitio con suelo firme (3 bloques de ancho y 3 de grosor,
  sin lava a los lados) y, si no lo hay, se va relajando el requisito.
- Al llegar, queda un **portal decorativo de 2 segundos** (dorado en la superficie, rojo si
  llegas al Inframundo).
- El menú se cierra solo si el portal caduca, si te alejas de él o si mueres.
- Los botones de "Mi lugar" y "Volver" indican en su nombre si todavía no hay un lugar guardado.

**Discos de paso (5 segundos de enfriamiento):**
- Salta **10 bloques** en la dirección en la que pulses (W, A, S, D y sus combinaciones; en
  diagonal también son 10). Sin dirección, hacia donde mira el personaje.
- Deja un portal de **2 segundos** donde estabas y otro donde apareces.
- Se detiene antes de una pared, de la lava o del borde del mundo, y sube escalones de hasta
  2 bloques. Con la fase de Kitty activa puede atravesar bloques.
- Da una inmunidad muy breve (20 ticks) y evita el daño por caída tras el salto.

**Guardar lugar:**
- Marca tu posición actual como destino "Mi lugar" (uno **por mundo**, se guarda con el personaje).
- Si ya hay uno guardado, la primera pulsación solo avisa; hay que **pulsar otra vez en 5 segundos**
  para reemplazarlo (por si se pulsó sin querer).

### Kitty

Se necesita llevar equipado el accesorio.

1. Pulsa el atajo **"Intangibilidad de Kitty"**.
2. Durante **7 segundos** eres intangible y semitransparente: no recibes daño ni efectos negativos
   y puedes moverte a través de bloques (el mod desactiva el movimiento normal de Terraria y te
   mueve él mismo; te quedas de pie sobre el primer bloque que pisas, y mantener "abajo" te deja
   atravesarlo).
3. **Los enemigos que atraviesas** quedan desorientados (3 s) y con fuego sombrío (2 s).
4. **Vuelve a pulsar el atajo para cancelarla**: el enfriamiento es proporcional al tiempo usado
   (con un mínimo de 3 segundos).
5. Enfriamiento: **30 segundos**, que empiezan cuando termina la fase.
6. Al llevar puesta la chaqueta de Kitty (vanidad), se coloca sola la Capa del Príncipe con su tinte.

### Lockheed (mascota con niveles)

- **Ataque**: detecta enemigos a **25 bloques**, vuela hasta ponerse a **3 bloques** de su borde,
  los mira (el sprite se voltea hacia ellos) y les escupe una **llamarada** de 10 llamas que los
  deja ardiendo. Después descansa 2 segundos. Cuando el enemigo muere o se aleja, vuelve contigo.
- **Experiencia**: cada enemigo que muere por sus llamas (o ardiendo, poco después) suma una muerte.
  Subir del nivel 1 al 2 pide **20 muertes**, y cada nivel siguiente pide **2 más** que el anterior
  (20, 22, 24...).
- **Daño**: cada nivel hace un **15% más** que el anterior (se acumula), sobre un daño base de 9 por
  llama que se multiplica por tu daño de invocación.
- **Tope de nivel según el progreso del mundo**:

| Progreso | Nivel máximo | Muertes para llegar |
|---|---|---|
| Antes del Hardmode | 15 | 462 |
| Hardmode, antes de vencer a Moon Lord | 32 | 1.550 |
| Tras vencer a Moon Lord | 60 | 4.602 |

  Al llegar a un tope aparece un aviso en el chat; después, encima de Lockheed sale
  "Tope: Hardmode" o "Tope: Moon Lord". La experiencia no se acumula por encima del tope.
- **Pantalla**: al matar, el contador ("3/22") sale encima de Lockheed durante 2 segundos y el
  nivel ("lv.3") aparece bajo el icono de su buff. Al subir de nivel sale "¡Nivel X!".
- La experiencia se guarda con el personaje; el tope depende del mundo en el que estés.

## Barras de enfriamiento

Sobre el personaje, mientras lleves el accesorio correspondiente:

- **Magik**: barra con marco (naranja, de claro a oscuro).
- **Discos de paso**: barra fina amarilla, sin marco, justo debajo de la de Magik.
- **Kitty**: barra con marco (morada). Se **vacía** mientras la fase está activa y se llena con el
  enfriamiento.
- Siguen el zoom de la cámara y se ocultan mientras el menú de destinos está abierto.

## Configuración

**Configuración → Configuración de mods → MagikKittyMod → Barras de enfriamiento**

- *Tamaño de las barras de habilidad*: de 1 a 4, en pasos de 0,25 (por defecto 2).

## Multijugador

- **Solo el dueño del portal elige el destino.** Los demás jugadores no ven el menú: al entrar en
  el portal del Inframundo viajan al destino que haya elegido el dueño (y si todavía no lo ha
  elegido, esperan con un aviso en el chat). El destino viaja en los datos del propio portal.
- **Las búsquedas las hace el servidor**, que tiene el mundo entero (un cliente solo tiene
  cargado lo que le rodea): la posición del portal en el Inframundo y los destinos del menú.
- **Antes de teletransportar, el servidor manda al jugador el terreno del destino**, y solo
  entonces se viaja. Si el servidor no responde en 5 segundos, se viaja igualmente.
- **Importante para compilar:** `MagikKittyMod.HandlePacket` debe llamar a `MagikNet.HandlePacket`
  al principio, justo después de leer el tipo de mensaje:

```csharp
if (MagikNet.HandlePacket(messageType, reader, whoAmI))
	return;
```

  (con `using MagikKittyMod.Common.Systems;`). Los mensajes de los portales usan los números
  200 a 205.
- La experiencia y el nivel de Lockheed son del jugador y no se sincronizan: cada uno ve el suyo.

## Estructura del código

| Carpeta | Archivos |
|---|---|
| `Common/Players/` | `MagikKittyPlayer.cs` (habilidades y atajos), `MagikSpotsPlayer.cs` (lugar guardado, origen y avisos de red), `LockheedPlayer.cs` (experiencia), `LockheedStats.cs` (cifras y topes de nivel) |
| `Common/Systems/` | `CooldownUISystem.cs` (barras), `MagikBiomeMenuSystem.cs` (menú de destinos), `MagikNet.cs` (red), `DungeonLootSystem.cs` (cofres) |
| `Common/GlobalProjectiles/` | `LockheedAttack.cs` (ataque, movimiento y contador de Lockheed) |
| `Common/GlobalNPCs/` | `AlmaDelInfiernoDrops.cs` |
| `Common/GlobalBuffs/` | `LockheedBuffLevelDisplay.cs` ("lv.X" bajo el icono del buff) |
| `Common/Configs/` | `CooldownConfig.cs` |
| `Content/Projectiles/` | `MagikOverworldPortal.cs`, `MagikHellPortal.cs`, `MagikDashPortal.cs`, `MagikArrivalPortal.cs`, `MagikPortalHelper.cs`, `SoulswordProjectile.cs`, `ShadowcatFangProjectile.cs`, `LockheedPet.cs`, `LockheedFlame.cs` |
| `Content/Items/Materials/` | `AlmaDelInfierno`, `EsenciaDelLimbo`, `EstrellaEspectral` (cada uno con su `.cs` y su `.png`) |

Si un archivo vive en otra carpeta no pasa nada: tModLoader compila todos los `.cs` del mod.

## Cómo compilar el mod

1. Instala Terraria + tModLoader (Steam).
2. Localiza tu carpeta `ModSources` (normalmente
   `Documents/My Games/Terraria/tModLoader/ModSources`).
3. Copia toda esta carpeta `MagikKittyMod` dentro de `ModSources`.
4. Abre tModLoader → pestaña **Mod Sources** → pulsa **Build + Reload** sobre
   "MagikKittyMod".
5. Actívalo en la lista de mods.

Si algo no compila, revisa primero el mensaje de error de tModLoader: casi siempre es
por una textura que falta (ver lista de abajo), por una versión de tModLoader distinta
a la usada para escribir este código (1.4.4, C# / .NET actual) o porque falta el cambio
de `HandlePacket` descrito en la sección de multijugador.

## Texturas

Las rutas son relativas a la carpeta del mod. Sustituye cada archivo por tu arte
**manteniendo el mismo nombre y la misma ruta**. Si falta una de las texturas de las barras,
esa barra simplemente no se dibuja.

**Iconos de objetos (32x32 aprox., no es estricto):**
- `Content/Items/Accessories/MagikPortalAccessory.png`
- `Content/Items/Accessories/KittyPhaseAccessory.png`
- `Content/Items/Weapons/Soulsword.png`
- `Content/Items/Weapons/ShadowcatFang.png`
- `Content/Items/Pets/LockheedItem.png`
- `Content/Items/Armor/Magik/MagikHead.png`, `MagikBody.png`, `MagikLegs.png`
- `Content/Items/Armor/Kitty/KittyBody.png`, `KittyLegs.png`
- `Content/Items/Materials/AlmaDelInfierno.png` (22x28), `EsenciaDelLimbo.png` (26x28),
  `EstrellaEspectral.png` (30x30)

**Barras de enfriamiento** (`Content/UI/`; el relleno se recorta de izquierda a derecha según
el progreso, y su posición dentro del marco se ajusta en `CooldownUISystem.cs`):
- `MagikMarco.png` (marco amarillo con detalles negros, p. ej. 46x13)
- `MagikRelleno.png` (naranja claro a la izquierda, más oscuro a la derecha, p. ej. 40x7)
- `KittyMarco.png` y `KittyRelleno.png` (igual, pero el relleno es morado)

**Proyectiles** (todos son hojas de fotogramas apilados en vertical, del mismo alto):
- `Content/Projectiles/MagikOverworldPortal.png` y `MagikHellPortal.png`: 8 fotogramas de 64x64
  (64x512). Los portales de paso y de llegada reutilizan estos mismos sprites.
- `Content/Projectiles/SoulswordProjectile.png`: 4 fotogramas de 192x256 (192x1024), dibujado
  mirando a la **derecha**, con el brillo "horneado" (se dibuja con suma de luz).
- `Content/Projectiles/ShadowcatFangProjectile.png`: 4 fotogramas de 48x56 (48x224), mirando a la
  derecha.
- `Content/Projectiles/LockheedPet.png`: 4 fotogramas apilados (el número se cambia con
  `FrameCount` en `LockheedPet.cs`), con el dragón mirando a la **derecha**.
- La llama de Lockheed (`LockheedFlame`) no tiene sprite propio: se dibuja con partículas.

**Buff:**
- `Content/Buffs/LockheedBuff.png` (icono del buff en la barra superior)

**Texturas "puestas" de la armadura de vanidad** (las que se ven sobre el personaje):

- `Content/Items/Armor/Magik/MagikHead_Head.png` (Kitty no tiene cabeza, solo Magik).
  **Es un único fotograma** (no una tira de animación), de forma similar a un casco: el juego lo
  rota automáticamente con la cabeza del personaje. Tamaño aproximado: 40×40 px. Dibuja **solo los
  cuernos/tocado**, dejando el resto transparente — como ya está activado `DrawFullHair` en el
  código, el pelo del personaje se seguirá viendo debajo y por detrás.
- `Content/Items/Armor/Magik/MagikBody_Body.png` y
  `Content/Items/Armor/Kitty/KittyBody_Body.png`: **tira de animación**, en el formato moderno
  de tModLoader 1.4+. El lienzo completo debe medir **360×224 px**. Ya NO existe un archivo
  `_Arms` aparte: los brazos van incluidos dentro de este mismo archivo.
- `Content/Items/Armor/Magik/MagikLegs_Legs.png` y
  `Content/Items/Armor/Kitty/KittyLegs_Legs.png`: también es una tira de animación, pero **no
  he podido confirmar sus medidas exactas** en la documentación disponible.

Para el cuerpo y las piernas, el método más fiable es:

1. Instala **TExtract** (herramienta para extraer los sprites vanilla de Terraria, enlazada desde
   la wiki de tModLoader) y extrae las texturas de `Images/Armor` de una armadura vanilla parecida
   a lo que quieres dibujar (por ejemplo, una túnica para Magik).
2. Abre esa textura en tu editor de pixel art como capa de referencia, del mismo tamaño que el
   archivo final.
3. Dibuja tu ropa **encima de cada silueta existente**, fotograma a fotograma, para que cada pose
   (caminar, saltar, usar el arma...) quede en el sitio correcto.
4. Borra la referencia vanilla al terminar y guarda con el mismo nombre de archivo.

Si prefieres no animar todo eso de entrada, el mod seguirá compilando y funcionando igualmente
con una textura más simple.

## Decisiones de diseño (revisa si te sirven)

- **Estadísticas y receta de la espada**: valores de nivel medio/alto pre-Hardmode (55 de daño
  melee) y una receta temática (Hellstone Bar + Souls of Night en el Hellforge). Se cambian en
  `Soulsword.cs`.
- **El portal de la superficie es para todos**, pero solo el dueño elige el destino de vuelta.
- **Daño de Lockheed**: el nivel máximo (60) lo marca la constante `MaxLevel` de `LockheedStats.cs`;
  el daño base, el 15% por nivel y los 2 puntos extra por nivel (`BaseFlameDamage`,
  `DamageGainPerLevel`, `XpIncreasePerLevel`) están en el mismo archivo.
- **Kitty en multijugador**: su movimiento se sincroniza con paquetes propios (posición exacta en
  cada tick de la fase).

## Referencias usadas

- [tModLoader ExampleMod (rama 1.4.4)](https://github.com/tModLoader/tModLoader/tree/1.4.4/ExampleMod)
- [Player/NPC damage hooks rework (HurtModifiers)](https://github.com/tModLoader/tModLoader/pull/3212)
- [tModLoader — World Generation (wiki)](https://github.com/tModLoader/tModLoader/wiki/World-Generation)
- [tModLoader — Vanilla Tile IDs (wiki)](https://github.com/tModLoader/tModLoader/wiki/Vanilla-Tile-IDs)
- [tModLoader — Localization (wiki)](https://github.com/tModLoader/tModLoader/wiki/Localization/)
- [Terraria Wiki — Item IDs](https://terraria.wiki.gg/wiki/Item_IDs)
- [Terraria Wiki — Potion of Return](https://terraria.wiki.gg/wiki/Potion_of_Return)
- [Terraria Wiki — Cross Necklace](https://terraria.wiki.gg/wiki/Cross_Necklace)
- [Terraria Wiki — Moon Lord](https://terraria.wiki.gg/wiki/Moon_Lord)