# MagikKittyMod (tModLoader)

Mod inspirado en dos mutantes de los X-Men: **Illyana Rasputin (Magik)**
y **Kitty Pryde**, más el dragón **Lockheed**. 

**Aviso:** MagikKittyMod es un mod creado por fans para Terraria, inspirado en personajes de Marvel. Este proyecto no está afiliado por Marvel, Disney o Re-Logic. Todos los personajes y marcas comerciales relacionados con Marvel pertenecen a sus respectivos propietarios. Este mod es un proyecto sin fines comerciales.

## Cómo instalar el mod

**Workshop**
1. Instala Terraria + tModLoader (Steam).
2. Abre la workshop de tModLoader y busca `Magik y Kitty Pryde Mod` dandole a suscribirse. 
3. Abre tModloader y actívalo en la lista de mods.

**Manualmente**
1. Localiza tu carpeta ModSources (normalmente Documents/My Games/Terraria/tModLoader/ModSources).
2. Copia toda esta carpeta MagikKittyMod dentro de ModSources.
3. Abre tModLoader → pestaña Mod Sources → pulsa Build + Reload sobre "MagikKittyMod".
4. Actívalo en la lista de mods.

Si algo no compila, revisa primero el mensaje de error de tModLoader: casi siempre es por una versión de tModLoader distinta
a la usada para escribir este código (1.4.4, C# / .NET actual).

## Contenido implementado

| Elemento | Clase | Cómo se consigue |
|---|---|---|
| Accesorio de Magik (Amuleto del Limbo) | `Content/Items/Accessories/MagikPortalAccessory.cs` | Yunque: 20x Lingotes de piedra infernal + 2x Esencia del Limbo(original) |
| Accesorio de Kitty (Colgante Fantasma) | `Content/Items/Accessories/KittyPhaseAccessory.cs` | Yunque: 1x Collar con cruz + 1x Estrella Espectral(original) |
| Esencia del Limbo | `Content/Items/Materials/EsenciaDelLimbo.cs` | Forja infernal: 5x Potion of Return + 3x Alma del Infierno(original) |
| Estrella Espectral | `Content/Items/Materials/EstrellaEspectral.cs` | Yunque: 20x Lingotes de meteorito + 5x Cristales de maná + 5x Escamas de las sombras (o Muestras de tejido en mundos con Carmesí) |
| Alma del Infierno | `Content/Items/Materials/AlmaDelInfierno.cs` | 10% de los enemigos del Inframundo, solo en Hardmode (ver `Common/GlobalNPCs/AlmaDelInfiernoDrops.cs`) |
| Espada (Alma-Espada / Soulsword) | `Content/Items/Weapons/Soulsword.cs` | Forja infernal: 12x Lingotes de piedra infernal + 5x Almas de noche |
| Colmillo de Shadowcat (arma de Kitty) | `Content/Items/Weapons/ShadowcatFang.cs` | Yunque: 6x Almas de luz + 1x Estella Espectral(original) + 12x Lingotes de cobalto (o Paladio) |
| Mascota Lockheed | `Content/Items/Pets/LockheedItem.cs` | Cofres de la mazmorra, 10% de probabilidad |
| Set de vanidad Magik (Cuernos / Túnica / Botas) | `Content/Items/Armor/Magik/*.cs` | Telar: 25x Seda **Cuernos** y **túnica**, 5x Seda **Cuernos** |
| Set de vanidad Kitty (Camisa y capa / Botas) | `Content/Items/Armor/Kitty/*.cs` | Telar (Loom): 25x Seda **Botas**, 27x Seda + 1x Red Dye **Camisa** y su **Capa roja** |



**los dos accesorios son contenido de Hardmode**.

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


## Cómo funcionan las habilidades

### Magik

**Portal (1 minuto de enfriamiento, desde que lo abres):**
1. Pulsa el atajo **"Portal de Magik"** y haz clic izquierdo en cualquier punto visible del
   mundo: ahí se abre un portal, y en el Inframundo aparece su portal gemelo.
2. Cualquier jugador que se acerque al portal de la superficie viaja al Inframundo. (Dura 20 segundos)
3. En el Inframundo, al permanecer en el portal durante unos segundos, se abre el **menú de destinos**.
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
  de cada columna dentro de la franja de superficie, así se ignoran las bolsas subterráneas. El bioma más cercano
  a ti es el que se elige.
- El portal del Inframundo se coloca en un sitio con suelo firme (3 bloques de ancho y 3 de grosor,
  sin lava a los lados).
- Al llegar, queda un **portal decorativo de 2 segundos** (dorado en la superficie, rojo si
  llegas al Inframundo).
- El menú se cierra solo si el portal caduca (hay una barra en la parte superior del menú que indica cuánto falta para que el portal caduque), si te alejas de él o si mueres.
- Los botones de "Mi lugar" y "Volver" indican en su nombre si todavía no hay un lugar guardado.

**Discos de paso (5 segundos de enfriamiento):**
- Salta **10 bloques** en la dirección en la que pulses (W, A, S, D y sus combinaciones; en
  diagonal también son 10). Sin dirección, hacia donde mira el personaje.
- Deja un portal de **2 segundos** donde estabas y otro donde apareces (puramente decorativo).
- Se detiene antes de una pared, de la lava o del borde del mundo, y sube escalones de hasta
  2 bloques.
- Da una inmunidad muy breve (20 ticks) y evita el daño por caída tras el salto.

**Guardar lugar:**
- Marca tu posición actual como destino "Mi lugar" (uno **por mundo**, se guarda con el personaje).
- Si ya hay uno guardado, la primera pulsación solo avisa; hay que **pulsar otra vez en 5 segundos**
  para reemplazarlo (por si se pulsó sin querer).

### Kitty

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
  Subir del nivel 1 al 2 pide **20 muertes**, y cada nivel siguiente pide **3 más** que el anterior
  (20, 23, 26...).
- **Daño**: cada nivel hace un **15% más** que el anterior (se acumula), sobre un daño base de 9 por
  llama que se multiplica por tu daño de invocación.
- **Tope de nivel según el progreso del mundo**:

| Progreso | Nivel máximo | Muertes para llegar |
|---|---|---|
| Antes del Hardmode | 13 | 444 |
| Hardmode, antes de vencer a Moon Lord | 30 | 1.827 |
| Tras vencer a Moon Lord | 60 | 6.460 |

  Al llegar a un tope aparece un aviso en el chat; después, encima de Lockheed sale
  "Tope: Hardmode" o "Tope: Moon Lord". La experiencia no se acumula por encima del tope.
- **Pantalla**: al matar, el contador ("3/22") sale encima de Lockheed durante 2 segundos y el
  nivel ("lv.3") aparece bajo el icono de su buff. Al subir de nivel sale "¡Nivel X!".
- La experiencia se guarda con el personaje; el tope depende del mundo en el que estés.

## Barras de enfriamiento

Sobre el personaje, mientras lleves el accesorio correspondiente:

- **Magik**: barra con marco (`Content/UI/MagikMarco.png` y `Content/UI/MagikRelleno.png`).
- **Discos de paso**: barra fina amarilla, sin marco, justo debajo de la de Magik.
- **Kitty**: barra con marco (`Content/UI/KittyMarco.png` y `Content/UI/KittyRelleno.png`). Se **vacía** mientras la fase está activa y se llena con el
  enfriamiento.
- Siguen el zoom de la cámara y se ocultan mientras el menú de destinos está abierto.

## Configuración

**Configuración → Configuración de mods → MagikKittyMod → Barras de enfriamiento**

- *Tamaño de las barras de habilidad*: de 1 a 4, en pasos de 0,25 (por defecto 1,25).

## Multijugador

- **Solo el dueño del portal elige el destino.** Los demás jugadores no ven el menú: al entrar en
  el portal del Inframundo viajan al destino que haya elegido el dueño (y si todavía no lo ha
  elegido, esperan con un aviso en el chat). El destino viaja en los datos del propio portal.
- **Las búsquedas las hace el servidor**, que tiene el mundo entero (un cliente solo tiene
  cargado lo que le rodea): la posición del portal en el Inframundo y los destinos del menú.
- **Antes de teletransportar, el servidor manda al jugador el terreno del destino**, y solo
  entonces se viaja. Si el servidor no responde en 5 segundos, se viaja igualmente.
- La experiencia y el nivel de Lockheed son del jugador y no se sincronizan: cada uno ve el suyo.

## Estructura del código

| Carpeta | Archivos |
|---|---|
| `Common/Players/` | `MagikKittyPlayer.cs` (habilidades y atajos), `MagikSpotsPlayer.cs` (lugar guardado, origen y avisos de red), `LockheedPlayer.cs` (experiencia), `LockheedStats.cs` (cifras y topes de nivel) |
| `Common/Systems/` | `CooldownUISystem.cs` (barras), `MagikBiomeMenuSystem.cs` (menú de destinos), `MagikNet.cs` (red), `DungeonLootSystem.cs` (cofres) `LockheedAttack.cs` (ataque, movimiento y contador de Lockheed) `LockheedBuffLevelDisplay.cs` ("lv.X" bajo el icono del buff) |
| `Common/GlobalNPCs/` | `AlmaDelInfiernoDrops.cs` |
| `Content/Projectiles/` | `MagikOverworldPortal.cs`, `MagikHellPortal.cs`, `MagikDashPortal.cs`, `MagikArrivalPortal.cs`, `MagikPortalHelper.cs`, `SoulswordProjectile.cs`, `ShadowcatFangProjectile.cs`, `LockheedPet.cs`, `LockheedFlame.cs` |
| `Content/Configs/` | `CooldownConfig.cs` |
| `Content/Buffs/` | `LockheedBuff.cs` y su repsectivo icono `.png` |
|`Content/UI` | Todos los `.png` que contiene las barras de cooldown de las habilidades. | 
| `Content/Items` | Lo dice en el apartado **Contenido implementado** |
|`Localization` | `es-ES_Mods.MagikKittyMod.hjson` (Traducción del mod al español), `en-US_Mods.MagikKittyMod.hjson` (Traducción del mod al ingles) |

## Referencias usadas para la creaciion del mod (IA)

- [tModLoader ExampleMod (rama 1.4.4)](https://github.com/tModLoader/tModLoader/tree/1.4.4/ExampleMod)
- [Player/NPC damage hooks rework (HurtModifiers)](https://github.com/tModLoader/tModLoader/pull/3212)
- [tModLoader — World Generation (wiki)](https://github.com/tModLoader/tModLoader/wiki/World-Generation)
- [tModLoader — Vanilla Tile IDs (wiki)](https://github.com/tModLoader/tModLoader/wiki/Vanilla-Tile-IDs)
- [tModLoader — Localization (wiki)](https://github.com/tModLoader/tModLoader/wiki/Localization/)
- [Terraria Wiki — Item IDs](https://terraria.wiki.gg/wiki/Item_IDs)
- [Terraria Wiki — Potion of Return](https://terraria.wiki.gg/wiki/Potion_of_Return)
- [Terraria Wiki — Cross Necklace](https://terraria.wiki.gg/wiki/Cross_Necklace)
- [tModLoader — Basic tModLoader Modding Guide (wiki)](https://github.com/tModLoader/tModLoader/wiki/Basic-tModLoader-Modding-Guide)
- [tModLoader — Intermediate Prerequisites (wiki)](https://github.com/tModLoader/tModLoader/wiki/Intermediate-Prerequisites)
- [tModLoader — Intermediate netcode (wiki)](https://github.com/tModLoader/tModLoader/wiki/Intermediate-netcode)
- [tModLoader — UI Guide (wiki)](https://github.com/tModLoader/tModLoader/wiki/UI-Guide)
- [tModLoader — Localization: Adding Content (wiki)](https://github.com/tModLoader/tModLoader/wiki/Localization:-Adding-Content)
- [tModLoader — Workshop (wiki)](https://github.com/tModLoader/tModLoader/wiki/Workshop)
- [tModLoader — build.txt (wiki)](https://github.com/tModLoader/tModLoader/wiki/build.txt)
- [tModLoader — ModItem Class Reference](https://tmodloader.github.io/tModLoader/html/class_terraria_1_1_mod_loader_1_1_mod_item.html)
- [tModLoader — ModPlayer Member List](https://tmodloader.github.io/tModLoader/html/class_terraria_1_1_mod_loader_1_1_mod_player.html)
- [tModLoader — ModSystem Class Reference](https://tmodloader.github.io/tModLoader/html/class_terraria_1_1_mod_loader_1_1_mod_item.html)
- [tModLoader — Projectile Class Reference](https://tmodloader.github.io/tModLoader/html/class_terraria_1_1_projectile.html)
- [tModLoader — UIState Class Reference](https://tmodloader.github.io/tModLoader/html/class_terraria_1_1_mod_loader_1_1_u_i_1_1_u_i_state.html)
- [tModLoader — ModKeybind Member List](https://tmodloader.github.io/tModLoader/html/class_terraria_1_1_mod_loader_1_1_mod_keybind.html)
- [tModLoader — ModConfig Class Reference](https://tmodloader.github.io/tModLoader/html/class_terraria_1_1_mod_loader_1_1_config_1_1_mod_config.html)
- [tModLoader — ModNPC Class Reference](https://tmodloader.github.io/tModLoader/html/class_terraria_1_1_mod_loader_1_1_mod_n_p_c.html)
- [Terraria Wiki — NPC IDs](https://terraria.wiki.gg/wiki/NPC_IDs)

## Nota

Este proyecto fue creado a mediados de agosto, pero se quedó estancado hasta inicios de Diciembre que vi un video de youtube sobre un mod de Cíclope ([este](https://youtube.com/short/GlippqbX95w?is=h1PIJE60qRObi301))y eso me hizo retomar el mod. Me inspiré en su barra de cooldown para hacer la mía propia, aunque, si los comparas, obviamente su mod es mejor.

Luego, quería decir que el código del mod estuvo fuertemente apoyado por la IA, ya que mi conocimiento del lenguaje de programación `C#` es casi nulo; sin embargo, al progresar con el mod he empezado a comprender mejor su estructura. En cambio, lo que casi no ha hecho la IA es el pixel art (excepto los sprites del portal y el ataque del arma de Kitty). Sin nada más que decir, espero que disfrutes del mod tanto como yo.