using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using MagikKittyMod.Common.Players;
using MagikKittyMod.Common.Systems;
using Terraria.Localization;
namespace MagikKittyMod.Content.Projectiles
{
	// Funciones compartidas para la habilidad de portales de Magik:
	// crear los portales, buscar sitios seguros y teletransportar al jugador.
	//
	// MULTIJUGADOR: las busquedas que recorren el mundo (el Inframundo, los biomas, la
	// Mazmorra) las hace el SERVIDOR, que tiene el mundo entero; un cliente solo tiene
	// cargado lo que le rodea. Ver MagikNet.
	public static class MagikPortalHelper
	{
		// Altura del jugador en pixeles (la de vanilla). Se usa para dejarlo de pie
		// justo encima del suelo, sin enterrarlo ni soltarlo desde el aire.
		private const float PlayerHeight = 42f;

		// Baldosas de margen a cada lado del mundo que cuentan como playa/oceano.
		// La arena dentro de este margen no se considera desierto.
		private const int BeachMargin = 380;

		// La "superficie" es la franja de altura entre la capa del cielo/espacio y
		// Main.worldSurface. Todo lo que queda por encima (islas flotantes, incluidas las
		// de otros mods como Calamity) se ignora. 0.45 es la misma proporcion que usa el
		// juego para decidir que algo es "capa del cielo". Si aun te deja en una isla alta,
		// sube este numero; si no encuentra montanas muy altas, bajalo.
		private const double SkyFraction = 0.45;

		// ------------------------------------------------------------------
		// Abrir portales
		// ------------------------------------------------------------------

		// Abre un portal en "worldTarget" (el punto elegido por el jugador) y su
		// gemelo en el Inframundo, en la misma columna X aproximadamente.
		public static void OpenPortalPair(Player player, Vector2 worldTarget)
		{
			// Evitamos que el punto elegido caiga fuera del mundo.
			float minX = 16 * 42;
			float maxX = (Main.maxTilesX - 42) * 16;
			worldTarget.X = MathHelper.Clamp(worldTarget.X, minX, maxX);
			worldTarget.Y = MathHelper.Clamp(worldTarget.Y, 16 * 42, (Main.maxTilesY - 42) * 16);

			// En multijugador, el cliente no tiene cargado el Inframundo: se lo pide al servidor,
			// y los portales se crean cuando llega la respuesta (SpawnPortalPair).
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				MagikNet.SendHellPositionRequest(worldTarget);
				return;
			}

			SpawnPortalPair(player, worldTarget, FindHellPosition(worldTarget.X));
		}

		// Crea de verdad el par de portales (portal normal + portal del Inframundo).
		public static void SpawnPortalPair(Player player, Vector2 worldTarget, Vector2 hellPosition)
		{
			var source = player.GetSource_Misc("MagikKittyMod:MagikPortal");

			// NewProjectile ya sincroniza el proyectil con el servidor cuando lo crea
			// el propio jugador (Owner == Main.myPlayer).
			Projectile.NewProjectile(
				source,
				worldTarget,
				Vector2.Zero,
				ModContent.ProjectileType<MagikOverworldPortal>(),
				0,
				0f,
				player.whoAmI,
				hellPosition.X,
				hellPosition.Y);

			// El portal del Inframundo nace con ai[0] = ai[1] = 0: significa "destino aun sin elegir".
			Projectile.NewProjectile(
				source,
				hellPosition,
				Vector2.Zero,
				ModContent.ProjectileType<MagikHellPortal>(),
				0,
				0f,
				player.whoAmI,
				0f,
				0f);

			Main.NewText(Language.GetTextValue("Mods.MagikKittyMod.Messages.PortalOpenedUnderworld"), 150, 100, 255);
		}

		// Habilidad usada dentro del Inframundo: sin elegir punto ni portal gemelo, aparece
		// directamente el portal que abre el selector de biomas de la superficie.
		public static void OpenSurfacePortal(Player player)
		{
			Vector2 spot = FindPortalSpotNear(player);

			// "Volver al origen" te devolvera al sitio desde el que has usado la habilidad.
			player.GetModPlayer<MagikSpotsPlayer>().RememberReturnPoint(player.Center);

			var source = player.GetSource_Misc("MagikKittyMod:MagikPortal");
			Projectile.NewProjectile(source, spot, Vector2.Zero, ModContent.ProjectileType<MagikHellPortal>(),
				0, 0f, player.whoAmI, 0f, 0f);

			Main.NewText(Language.GetTextValue("Mods.MagikKittyMod.Messages.PortalOpenedSurface"), 150, 100, 255);
		}

		// Un sitio libre (sin bloques ni lava) a unos 7 bloques del jugador, justo fuera del
		// radio de activacion para que se vea abrirse y el jugador decida cuando entrar.
		private static Vector2 FindPortalSpotNear(Player player)
		{
			const float distance = 110f;

			Vector2[] offsets =
			{
				new Vector2(player.direction * distance, 0f),
				new Vector2(-player.direction * distance, 0f),
				new Vector2(player.direction * distance, -60f),
				new Vector2(-player.direction * distance, -60f),
				new Vector2(0f, -distance),
			};

			foreach (Vector2 offset in offsets)
			{
				Vector2 center = player.Center + offset;
				Vector2 topLeft = center - new Vector2(18f, 28f);

				if (!Collision.SolidCollision(topLeft, 36, 56) && !Collision.LavaCollision(topLeft, 36, 56))
					return center;
			}

			return player.Center;
		}

		// ------------------------------------------------------------------
		// Utilidades para colocar al jugador de pie sin enterrarlo
		// ------------------------------------------------------------------

		// Centro del jugador cuando esta de pie justo encima de la baldosa (x, groundY).
		private static Vector2 StandOn(int x, int groundY)
		{
			return new Vector2(x * 16 + 8, groundY * 16 - PlayerHeight / 2f - 1f);
		}

		private static bool HasLava(int x, int y)
		{
			if (x < 0 || y < 0 || x >= Main.maxTilesX || y >= Main.maxTilesY)
				return false;

			Tile tile = Main.tile[x, y];
			return tile.LiquidAmount > 0 && tile.LiquidType == LiquidID.Lava;
		}

		// Una baldosa "libre" no tiene un bloque solido ni lava. Las cosas que no son
		// solidas (hierba, flores, troncos de arbol, antorchas) no cuentan como obstaculo.
		private static bool IsFree(int x, int y)
		{
			if (x < 0 || y < 0 || x >= Main.maxTilesX || y >= Main.maxTilesY)
				return false;

			Tile tile = Main.tile[x, y];
			bool blocks = tile.HasTile && Main.tileSolid[tile.TileType];
			return !blocks && !HasLava(x, y);
		}

		// Una baldosa sobre la que se puede estar de pie: bloque solido o plataforma, sin lava.
		private static bool IsStandable(int x, int y)
		{
			if (x < 0 || y < 0 || x >= Main.maxTilesX || y >= Main.maxTilesY)
				return false;

			Tile tile = Main.tile[x, y];
			if (!tile.HasTile)
				return false;

			return !HasLava(x, y) && (Main.tileSolid[tile.TileType] || Main.tileSolidTop[tile.TileType]);
		}

		// ------------------------------------------------------------------
		// Inframundo: lugar seguro con suelo firme
		// ------------------------------------------------------------------

		// Busca un hueco seguro en el Inframundo, en la columna dada o en las cercanas.
		// Prueba primero con el suelo mas exigente y, si no encuentra nada, va relajando
		// los requisitos para no quedarse sin portal:
		//   1) suelo de 3 bloques de ancho y 3 de grosor
		//   2) suelo de 3 bloques de ancho
		//   3) cualquier suelo solido
		// Es publico porque lo llama el servidor (MagikNet) en multijugador.
		public static Vector2 FindHellPosition(float worldX)
		{
			int centerTileX = (int)(worldX / 16f);

			int startY = Main.maxTilesY - 190;
			int endY = Main.maxTilesY - 15;

			int[,] passes = { { 3, 3 }, { 3, 1 }, { 1, 1 } };

			for (int p = 0; p < passes.GetLength(0); p++)
			{
				int floorWidth = passes[p, 0];
				int floorDepth = passes[p, 1];

				// El Inframundo es muy irregular y esta lleno de lava, asi que
				// probamos tambien columnas cercanas, no solo la exacta.
				for (int offset = 0; offset <= 100; offset++)
				{
					for (int s = 0; s < 2; s++)
					{
						int sign = s == 0 ? -1 : 1;

						if (offset == 0 && sign == 1)
							continue;

						int x = centerTileX + offset * sign;
						if (x < 1 || x >= Main.maxTilesX - 1)
							continue;

						Vector2? spot = FindSafeSpotInColumn(x, startY, endY, floorWidth, floorDepth);
						if (spot.HasValue)
							return spot.Value;
					}
				}
			}

			// Si de verdad no se encuentra ningun hueco seguro (muy raro), se usa
			// una posicion bien arriba; es preferible eso a aparecer dentro de
			// un bloque o justo encima de lava.
			int fallbackY = Main.maxTilesY - 200;
			return new Vector2(centerTileX * 16 + 8, fallbackY * 16 + 8);
		}

		// Busca, dentro de una columna, un hueco de aire (sin lava) de al menos 4 bloques
		// justo encima de un suelo solido que cumpla el ancho y el grosor pedidos.
		private static Vector2? FindSafeSpotInColumn(int x, int startY, int endY, int floorWidth, int floorDepth)
		{
			const int MinOpenSpace = 4;
			int openRun = 0;

			for (int y = startY; y < endY; y++)
			{
				Tile tile = Main.tile[x, y];
				bool isOpen = !tile.HasTile && !HasLava(x, y);

				if (isOpen)
				{
					openRun++;
					continue;
				}

				if (openRun >= MinOpenSpace
					&& IsStandable(x, y)
					&& HasSolidFloor(x, y, floorWidth, floorDepth)
					&& !LavaBeside(x, y))
				{
					return StandOn(x, y);
				}

				openRun = 0;
			}

			return null;
		}

		// El suelo debajo del jugador: "width" baldosas de ancho (centradas en x) y
		// "depth" de grosor en la columna del medio, todas solidas y sin lava.
		private static bool HasSolidFloor(int x, int groundY, int width, int depth)
		{
			int half = width / 2;

			for (int dx = -half; dx <= half; dx++)
			{
				if (!IsStandable(x + dx, groundY))
					return false;
			}

			for (int dy = 1; dy < depth; dy++)
			{
				if (!IsStandable(x, groundY + dy))
					return false;
			}

			return true;
		}

		// Que no haya lava justo a los lados del hueco donde aparece el jugador.
		private static bool LavaBeside(int x, int groundY)
		{
			for (int dy = 1; dy <= 3; dy++)
			{
				if (HasLava(x - 1, groundY - dy) || HasLava(x + 1, groundY - dy))
					return true;
			}

			return false;
		}

		// ------------------------------------------------------------------
		// Menu de biomas (teclas 1 a 9 y 0)
		// ------------------------------------------------------------------

		// Lo llama el menu del dueno del portal cuando elige un destino. En un solo jugador
		// busca el sitio aqui mismo; en multijugador se lo pide al servidor y el viaje se
		// hace cuando llega la respuesta (AcceptBiomeDestination).
		public static void TeleportToBiome(Player player, int biomeIndex)
		{
			MagikSpotsPlayer spots = player.GetModPlayer<MagikSpotsPlayer>();

			// Los destinos 9 y 10 salen de datos que solo tiene el propio jugador.
			Vector2 savedSpot = Vector2.Zero;

			if (biomeIndex == 9)
			{
				if (!spots.TryGetCustomSpot(out savedSpot))
				{
					Main.NewText(Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeNoCustomSpot"), 255, 180, 60);
					return;
				}
			}
			else if (biomeIndex == 10)
			{
				if (!spots.HasReturnPoint)
				{
					Main.NewText(Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeNoReturnPoint"), 255, 180, 60);
					return;
				}

				savedSpot = spots.ReturnPoint;
			}

			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				// El servidor busca el sitio (tiene el mundo entero) y responde con el destino.
				spots.biomeRequestPendingTicks = 3 * 60;
				MagikNet.SendBiomeRequest(biomeIndex, savedSpot, player.SpawnX, player.SpawnY);
				return;
			}

			Vector2? destination = ResolveDestination(player, biomeIndex, savedSpot, player.SpawnX, player.SpawnY, out string error);
			if (!destination.HasValue)
			{
				Main.NewText(error, 255, 90, 90);
				return;
			}

			AcceptBiomeDestination(player, destination.Value);
		}

		// Calcula el sitio de llegada de un destino del menu. Se ejecuta en el servidor en
		// multijugador (o en el propio juego en un solo jugador). No escribe nada en el chat:
		// si falla, devuelve null y el motivo en "error".
		public static Vector2? ResolveDestination(Player player, int biomeIndex, Vector2 savedSpot, int spawnX, int spawnY, out string error)
		{
			error = null;
			Vector2? destination = null;

			switch (biomeIndex)
			{
				case 1:
					destination = GetSpawnDestination(spawnX, spawnY);
					break;
				case 2:
					destination = FindBiomeSpot(player, TileID.JungleGrass, TileID.JungleGrass);
					break;
				case 3:
					destination = FindBiomeSpot(player, TileID.SnowBlock, TileID.IceBlock);
					break;
				case 4:
					// Desierto: ignora la arena de las playas de los extremos del mundo.
					destination = FindBiomeSpot(player, TileID.Sand, TileID.Sand, skipBeaches: true);
					break;
				case 5:
					destination = GetOceanDestination(player);
					break;
				case 6:
					destination = WorldGen.crimson
						? FindBiomeSpot(player, TileID.CrimsonGrass, TileID.Crimstone)
						: FindBiomeSpot(player, TileID.CorruptGrass, TileID.Ebonstone);
					break;
				case 7:
					destination = GetDungeonDestination();
					break;
				case 8:
					// Sagrado: solo existe en Hardmode.
					if (!Main.hardMode)
					{
						error = "El bioma Sagrado todavía no existe en este mundo: derrota al Muro de Carne.";
						return null;
					}
					destination = FindBiomeSpot(player, TileID.HallowedGrass, TileID.Pearlstone);
					break;
				case 9:
				case 10:
					// Lugar guardado / regreso: la posicion la manda el propio jugador.
					destination = MakeSafe(player, savedSpot);
					break;
			}

			if (!destination.HasValue && error == null)
				error = "No se ha encontrado un sitio seguro en la superficie para ese bioma.";

			return destination;
		}

		// El dueno del portal ya tiene su destino. Lo guarda en sus portales del Inframundo
		// (el proyectil se sincroniza, asi los demas jugadores lo reciben y viajan ahi al
		// entrar) y viaja el.
		public static void AcceptBiomeDestination(Player player, Vector2 destination)
		{
			int portalType = ModContent.ProjectileType<MagikHellPortal>();

			for (int i = 0; i < Main.maxProjectiles; i++)
			{
				Projectile projectile = Main.projectile[i];

				if (projectile.active && projectile.type == portalType && projectile.owner == player.whoAmI)
				{
					projectile.ai[0] = destination.X;
					projectile.ai[1] = destination.Y;
					projectile.netUpdate = true;
				}
			}

			TeleportFromMenu(player, destination);
		}

		// Si el lugar guardado ha quedado dentro de bloques (porque se ha construido o excavado
		// despues), busca un hueco libre justo encima.
		private static Vector2 MakeSafe(Player player, Vector2 spot)
		{
			Vector2 topLeft = spot - new Vector2(player.width, player.height) / 2f;
			if (!Collision.SolidCollision(topLeft, player.width, player.height))
				return spot;

			Vector2? safe = FindSafeSpotAbove((int)(spot.X / 16f), (int)(spot.Y / 16f) + 3);
			return safe ?? spot;
		}

		// Punto de aparicion del jugador: su cama, si tiene una puesta y
		// valida (>= 0), o si no, el punto de aparicion del mundo. El juego coloca
		// los pies del jugador en el borde superior de esa baldosa, asi que hacemos
		// lo mismo para no dejarlo enterrado.
		private static Vector2 GetSpawnDestination(int spawnX, int spawnY)
		{
			int x = spawnX >= 0 ? spawnX : Main.spawnTileX;
			int y = spawnY >= 0 ? spawnY : Main.spawnTileY;
			return new Vector2(x * 16 + 8, y * 16 - PlayerHeight / 2f);
		}

		// Busca la orilla mas cercana (oeste o este, segun en que mitad del
		// mundo este el jugador) y baja desde el cielo hasta lo primero que
		// aparezca: la superficie del agua o un bloque solido.
		private static Vector2 GetOceanDestination(Player player)
		{
			int oceanTileX = player.Center.X < Main.maxTilesX * 16f / 2f ? 60 : Main.maxTilesX - 60;
			int maxY = Main.maxTilesY - 200;

			for (int y = 0; y < maxY; y++)
			{
				Tile tile = Main.tile[oceanTileX, y];

				// Superficie del mar: aparece un par de baldosas por encima y cae al agua.
				if (tile.LiquidAmount > 0 && tile.LiquidType == LiquidID.Water)
					return new Vector2(oceanTileX * 16 + 8, (y - 2) * 16);

				// Orilla: bloque solido (de pie sobre el).
				if (IsStandable(oceanTileX, y) && Main.tileSolid[tile.TileType])
					return StandOn(oceanTileX, y);
			}

			// Si no se encuentra nada (muy raro), al menos se queda cerca
			// de la superficie en vez de caer al Inframundo.
			return new Vector2(oceanTileX * 16 + 8, (int)(Main.maxTilesY * 0.3f) * 16);
		}

		// La Mazmorra ya tiene una posicion fija guardada por el propio
		// juego (la entrada). Buscamos un hueco de aire justo encima por si
		// acaso, y si no se encuentra, usamos esa posicion tal cual.
		private static Vector2? GetDungeonDestination()
		{
			return FindSafeSpotAbove(Main.dungeonX, Main.dungeonY + 10)
				?? new Vector2(Main.dungeonX * 16 + 8, Main.dungeonY * 16 + 8);
		}

		// ------------------------------------------------------------------
		// Biomas en la SUPERFICIE
		// ------------------------------------------------------------------

		// Busca la superficie del bioma empezando por las columnas mas cercanas al
		// jugador y alejandose hacia los dos lados, de modo que viaje al bioma mas
		// proximo. En cada columna solo cuenta el PRIMER bloque solido de la franja de
		// superficie: asi se ignoran las bolsas de arena o de hierba que haya bajo tierra
		// y las islas flotantes del cielo o del espacio (por ejemplo, las de Calamity).
		private static Vector2? FindBiomeSpot(Player player, int tileTypeA, int tileTypeB, bool skipBeaches = false)
		{
			const int stepX = 4;

			int topY = (int)(Main.worldSurface * SkyFraction);
			int bottomY = (int)Main.worldSurface;
			int startX = (int)(player.Center.X / 16f);

			for (int offset = 0; offset < Main.maxTilesX; offset += stepX)
			{
				for (int s = 0; s < 2; s++)
				{
					int sign = s == 0 ? -1 : 1;

					if (offset == 0 && sign == 1)
						continue;

					int x = startX + offset * sign;
					if (x < 1 || x >= Main.maxTilesX - 1)
						continue;

					if (skipBeaches && (x < BeachMargin || x > Main.maxTilesX - BeachMargin))
						continue;

					Vector2? spot = FindSurfaceSpotInColumn(x, topY, bottomY, tileTypeA, tileTypeB);
					if (spot.HasValue)
						return spot.Value;
				}
			}

			return null;
		}

		// Recorre la columna de arriba abajo dentro de la franja de superficie. El primer
		// bloque solido que encuentra es el suelo de esa columna: tiene que ser del bioma
		// buscado y tener espacio libre encima (3 baldosas) para poder aparecer de pie.
		private static Vector2? FindSurfaceSpotInColumn(int x, int topY, int bottomY, int tileTypeA, int tileTypeB)
		{
			for (int y = topY; y < bottomY; y++)
			{
				Tile tile = Main.tile[x, y];

				if (!tile.HasTile || !Main.tileSolid[tile.TileType])
					continue;

				// Este es el suelo de la columna. Si no es del bioma, esta columna no sirve.
				if (tile.TileType != tileTypeA && tile.TileType != tileTypeB)
					return null;

				if (!IsStandable(x, y))
					return null;

				if (IsFree(x, y - 1) && IsFree(x, y - 2) && IsFree(x, y - 3))
					return StandOn(x, y);

				return null;
			}

			return null;
		}

		// Sube desde un bloque conocido (x, groundY) buscando tres baldosas de
		// aire libres seguidas (sin lava), que es lo que mide de alto el jugador,
		// y que justo debajo haya suelo firme donde ponerse de pie.
		private static Vector2? FindSafeSpotAbove(int x, int groundY)
		{
			if (x < 0 || x >= Main.maxTilesX)
				return null;

			int minY = System.Math.Max(3, groundY - 30);

			for (int y = groundY - 1; y > minY; y--)
			{
				if (IsFree(x, y) && IsFree(x, y - 1) && IsFree(x, y - 2) && IsStandable(x, y + 1))
					return StandOn(x, y + 1);
			}

			return null;
		}

		// ------------------------------------------------------------------
		// Teletransporte
		// ------------------------------------------------------------------
		// Viaja a un destino. En un solo jugador, al instante. En multijugador, primero pide
		// al servidor que le mande al jugador el terreno de ese sitio, y viaja cuando llega
		// la respuesta (CompletePendingTravel). Asi no se cae al vacio mientras carga.
		public static void TravelTo(Player player, Vector2 destination, bool fromMenu)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
			{
				Arrive(player, destination, fromMenu);
				return;
			}

			MagikSpotsPlayer spots = player.GetModPlayer<MagikSpotsPlayer>();
			if (spots.pendingTravelTicks > 0)
				return; // ya hay un viaje en marcha

			spots.pendingTravelTicks = 5 * 60;
			spots.pendingTravelDestination = destination;
			spots.pendingTravelFromMenu = fromMenu;

			MagikNet.SendPreloadRequest(destination);
		}

		public static void Arrive(Player player, Vector2 destination, bool fromMenu)
		{
			if (fromMenu)
				TeleportFromMenu(player, destination);
			else
				TeleportPlayer(player, destination);
		}

		// El servidor ya ha mandado el terreno del destino: se viaja.
		public static void CompletePendingTravel(Player player)
		{
			MagikSpotsPlayer spots = player.GetModPlayer<MagikSpotsPlayer>();
			if (spots.pendingTravelTicks <= 0)
				return;

			spots.pendingTravelTicks = 0;
			Arrive(player, spots.pendingTravelDestination, spots.pendingTravelFromMenu);
		}

		// Teletransporte desde el menu del portal: igual que TeleportPlayer, y deja un portal
		// decorativo de 2 segundos en el sitio de llegada (rojo si llegas al Inframundo,
		// dorado en cualquier otro sitio). Lo usan tanto el dueno del portal como los demas
		// jugadores que entran en el.

		
		public static void TeleportFromMenu(Player player, Vector2 destination)
		{
			TeleportPlayer(player, destination);

			bool toHell = destination.Y > (Main.maxTilesY - 200) * 16f;
			int portalType = toHell
				? ModContent.ProjectileType<MagikDashPortal>()
				: ModContent.ProjectileType<MagikArrivalPortal>();

			Projectile.NewProjectile(
				player.GetSource_Misc("MagikKittyMod:MagikArrival"),
				player.Center,
				Vector2.Zero,
				portalType,
				0,
				0f,
				player.whoAmI);
		}

		public static void TeleportPlayer(Player player, Vector2 destination)
		{
			player.position = destination - new Vector2(player.width, player.height) / 2f;
			player.oldPosition = player.position;
			player.velocity = Vector2.Zero;
			player.fallStart = (int)(player.position.Y / 16f);
			player.immune = true;
			player.immuneTime = System.Math.Max(player.immuneTime, 30);

			// Evita que el portal gemelo (al que quedas pegado nada mas llegar)
			// se active de inmediato y te devuelva al sitio de partida.
			player.GetModPlayer<MagikKittyPlayer>().magikPortalImmunity = 3 * 60;

			// Pausa corta de seguridad al llegar a un sitio lejano en multijugador.
			if (Main.netMode == NetmodeID.MultiplayerClient)
				player.GetModPlayer<MagikSpotsPlayer>().arrivalHoldTicks = 30;

			// Si aun asi se aparece dentro de bloques, sube hasta el primer hueco libre.
			for (int i = 0; i < 40 && Collision.SolidCollision(player.position, player.width, player.height); i++)
			{
				player.position.Y -= 16f;
				player.oldPosition = player.position;
			}
			// Particulas del color del destino: rojas si llegas al Inframundo,
			// doradas en cualquier otro sitio (como los portales).
			bool toHell = destination.Y > (Main.maxTilesY - 200) * 16f;
			int dustType = toHell ? DustID.RedTorch : DustID.YellowTorch;

			for (int i = 0; i < 24; i++)
			{
				int d = Dust.NewDust(player.position, player.width, player.height, dustType, 0f, 0f, 0, default, 1.8f);
				Main.dust[d].noGravity = true;
			}
		}
	}
}